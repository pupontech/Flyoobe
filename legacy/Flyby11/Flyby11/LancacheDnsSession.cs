using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Flyby11
{
    /// <summary>Either a running session, or why there is none.</summary>
    public sealed class LancacheStartResult
    {
        public LancacheDnsSession Session { get; set; }
        public string Reason { get; set; }
    }

    /// <summary>
    /// The non-elevated side of a DNS switch: starts the elevated helper and tells it when to
    /// switch back. The helper also switches back on its own if Flyby11 exits.
    /// </summary>
    public sealed class LancacheDnsSession
    {
        private const int ApplyTimeoutMs = 30000;
        private const int RestoreTimeoutMs = 20000;
        private const int ProbeTimeoutMs = 2500;
        private const int ElevationCancelled = 1223;

        private static LancacheDnsSession _active;

        private readonly object _finishLock = new object();
        private readonly Action<string> _status;
        private readonly Process _helper;
        private readonly EventWaitHandle _applied;
        private readonly EventWaitHandle _failed;
        private readonly EventWaitHandle _done;
        private volatile bool _finished;

        /// <summary>Full name of the event that asks the helper to restore DNS.</summary>
        public string DoneEventName { get; }

        public static bool IsActive
        {
            get { return _active != null; }
        }

        private LancacheDnsSession(Action<string> status, Process helper, string sessionId,
            EventWaitHandle applied, EventWaitHandle failed, EventWaitHandle done)
        {
            _status = status;
            _helper = helper;
            _applied = applied;
            _failed = failed;
            _done = done;
            DoneEventName = LancacheDnsHelper.EventName(sessionId, "done");
        }

        /// <summary>Switches DNS to the Lancache server. <paramref name="status"/> must be safe to call from any thread.</summary>
        public static async Task<LancacheStartResult> TryStartAsync(IPAddress ip, Action<string> status)
        {
            if (IsActive)
                return Fail("A Lancache download is already running.");

            status($"Checking the Lancache server at {ip}...");
            if (!await AnswersDnsAsync(ip))
                return Fail($"The Lancache server at {ip} did not answer, so DNS was left alone.");

            string sessionId = Guid.NewGuid().ToString("N");
            EventWaitHandle applied = null, failed = null, done = null;
            LancacheDnsSession session = null;
            try
            {
                applied = CreateEvent(sessionId, "applied");
                failed = CreateEvent(sessionId, "failed");
                done = CreateEvent(sessionId, "done");

                status($"Switching DNS to {ip} (Windows asks for administrator permission)...");
                string arguments = $"{LancacheDnsHelper.SessionArgument} {ip} {Process.GetCurrentProcess().Id} {sessionId}";
                Process helper = await Task.Run(() => StartElevated(arguments));

                session = new LancacheDnsSession(status, helper, sessionId, applied, failed, done);
                _active = session;

                if (await Task.Run(() => session.WaitForApply()))
                    return new LancacheStartResult { Session = session };

                string reason = await Task.Run(() => session.Abandon());
                return Fail(reason);
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ElevationCancelled)
            {
                return Fail("Administrator permission was declined, so DNS was left alone.");
            }
            catch (Exception ex)
            {
                if (session != null) session.Finish();
                return Fail("Could not switch DNS: " + ex.Message);
            }
            finally
            {
                if (session == null)
                {
                    applied?.Dispose();
                    failed?.Dispose();
                    done?.Dispose();
                }
            }
        }

        /// <summary>Returns once the download script says it is done, or its window is closed.</summary>
        public Task WaitForTransferEndAsync(Process downloader)
        {
            return Task.Run(() =>
            {
                while (!downloader.WaitForExit(500))
                {
                    lock (_finishLock)
                    {
                        if (_finished || _done.WaitOne(0) || _helper.HasExited) return;
                    }
                }
            });
        }

        /// <summary>Restores DNS. Safe to call more than once and from any thread.</summary>
        public void Finish()
        {
            lock (_finishLock)
            {
                if (_finished) return;

                _status("Restoring your DNS settings...");
                int? exitCode = StopHelper();
                if (exitCode == LancacheDnsHelper.ExitOk)
                    _status("DNS settings restored.");
                else
                    _status("Your DNS settings may not have been restored. Restart Flyby11 and it will offer to fix them.");
            }
        }

        public static void FinishActive()
        {
            _active?.Finish();
        }

        /// <summary>True when an earlier session left DNS switched and nothing is going to restore it.</summary>
        public static bool RecoveryNeeded()
        {
            if (!File.Exists(LancacheDnsHelper.JournalPath)) return false;

            try
            {
                using (Mutex.OpenExisting(LancacheDnsHelper.MutexName))
                    return false;
            }
            catch (WaitHandleCannotBeOpenedException)
            {
                return true;
            }
            catch (UnauthorizedAccessException)
            {
                return false; // held by the elevated helper
            }
        }

        /// <summary>Runs the elevated restore and describes the outcome.</summary>
        public static async Task<string> RestoreAsync()
        {
            try
            {
                using (Process helper = await Task.Run(() => StartElevated(LancacheDnsHelper.RestoreArgument)))
                {
                    if (!await Task.Run(() => helper.WaitForExit(60000)))
                        return "Restoring DNS is taking too long. Check your network adapter's DNS settings.";

                    return helper.ExitCode == LancacheDnsHelper.ExitOk
                        ? "Your previous DNS settings were restored."
                        : "DNS settings could not be restored. Check your network adapter's DNS settings.";
                }
            }
            catch (Win32Exception ex) when (ex.NativeErrorCode == ElevationCancelled)
            {
                return "Administrator permission was declined. DNS settings were not changed.";
            }
            catch (Exception ex)
            {
                return "Could not restore DNS: " + ex.Message;
            }
        }

        private bool WaitForApply()
        {
            var timer = Stopwatch.StartNew();
            while (timer.ElapsedMilliseconds < ApplyTimeoutMs)
            {
                lock (_finishLock)
                {
                    if (_finished || _failed.WaitOne(0)) return false;
                    if (_applied.WaitOne(0)) return true;
                    if (_helper.HasExited) return false;
                }
                Thread.Sleep(200); // outside the lock, so Finish() can get in
            }
            return false;
        }

        // Gives up on a helper that never reported success, making sure it has nothing left switched.
        private string Abandon()
        {
            lock (_finishLock)
            {
                if (_finished) return "DNS was not switched.";

                int? exitCode = StopHelper();
                if (exitCode == null || exitCode == LancacheDnsHelper.ExitRestoreFailed)
                    return "Switching DNS failed and it may not be restored. Restart Flyby11 and it will offer to fix it.";

                return exitCode == LancacheDnsHelper.ExitAlreadyRunning
                    ? "Another Flyby11 Lancache session is running."
                    : "DNS could not be switched.";
            }
        }

        // Call with _finishLock held. Returns the helper's exit code, or null if it did not exit in time.
        private int? StopHelper()
        {
            _finished = true;
            int? exitCode = null;
            try
            {
                _done.Set();
                if (_helper.WaitForExit(RestoreTimeoutMs)) exitCode = _helper.ExitCode;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
            }

            _helper.Dispose();
            _applied.Dispose();
            _failed.Dispose();
            _done.Dispose();
            if (_active == this) _active = null;
            return exitCode;
        }

        private static LancacheStartResult Fail(string reason)
        {
            return new LancacheStartResult { Reason = reason };
        }

        private static Process StartElevated(string arguments)
        {
            return Process.Start(new ProcessStartInfo
            {
                FileName = Application.ExecutablePath,
                Arguments = arguments,
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            });
        }

        // Administrators are granted access so the helper still works when UAC asks for a different account.
        private static EventWaitHandle CreateEvent(string sessionId, string kind)
        {
            var security = new EventWaitHandleSecurity();
            security.AddAccessRule(new EventWaitHandleAccessRule(WindowsIdentity.GetCurrent().User,
                EventWaitHandleRights.FullControl, AccessControlType.Allow));
            security.AddAccessRule(new EventWaitHandleAccessRule(
                new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                EventWaitHandleRights.Synchronize | EventWaitHandleRights.Modify, AccessControlType.Allow));

            bool createdNew;
            return new EventWaitHandle(false, EventResetMode.ManualReset,
                LancacheDnsHelper.EventName(sessionId, kind), out createdNew, security);
        }

        // Never point the PC at a server that does not answer DNS queries.
        private static async Task<bool> AnswersDnsAsync(IPAddress server)
        {
            try
            {
                using (var udp = new UdpClient(AddressFamily.InterNetwork))
                {
                    var id = (ushort)new Random().Next(1, ushort.MaxValue);
                    byte[] query = BuildDnsQuery(id, "lancache.steamcontent.com");
                    udp.Connect(server, 53);
                    await udp.SendAsync(query, query.Length);

                    Task<UdpReceiveResult> receive = udp.ReceiveAsync();
                    if (await Task.WhenAny(receive, Task.Delay(ProbeTimeoutMs)) != receive)
                        return false;

                    byte[] response = (await receive).Buffer;
                    return response.Length >= 12
                        && ((response[0] << 8) | response[1]) == id
                        && (response[2] & 0x80) != 0;
                }
            }
            catch (SocketException)
            {
                return false;
            }
        }

        // Minimal RFC 1035 query for an A record.
        private static byte[] BuildDnsQuery(ushort id, string hostName)
        {
            using (var packet = new MemoryStream())
            {
                byte[] header = { (byte)(id >> 8), (byte)id, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 };
                packet.Write(header, 0, header.Length);
                foreach (string label in hostName.Split('.'))
                {
                    byte[] bytes = Encoding.ASCII.GetBytes(label);
                    packet.WriteByte((byte)bytes.Length);
                    packet.Write(bytes, 0, bytes.Length);
                }
                byte[] footer = { 0, 0, 1, 0, 1 }; // root label, QTYPE A, QCLASS IN
                packet.Write(footer, 0, footer.Length);
                return packet.ToArray();
            }
        }
    }
}
