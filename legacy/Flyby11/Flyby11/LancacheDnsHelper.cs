using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace Flyby11
{
    /// <summary>One adapter's DNS setting as it was before Flyby11 changed it.</summary>
    public sealed class LancacheJournalEntry
    {
        public Guid AdapterId { get; set; }
        public int InterfaceIndex { get; set; }
        public string Name { get; set; }

        /// <summary>Static DNS servers to put back. Empty means automatic (DHCP).</summary>
        public string[] Servers { get; set; }
    }

    /// <summary>
    /// The on-disk record of the original DNS settings:
    /// a header "lancache|ip" and one "{guid}|ifIndex|name|server,server" line per adapter.
    /// </summary>
    public sealed class LancacheJournal
    {
        private const string Header = "lancache";

        public string LancacheIp { get; set; }
        public List<LancacheJournalEntry> Entries { get; } = new List<LancacheJournalEntry>();

        public static string Serialize(LancacheJournal journal)
        {
            var text = new StringBuilder();
            text.Append(Header).Append('|').Append(journal.LancacheIp).Append("\r\n");
            foreach (var entry in journal.Entries)
            {
                text.Append(entry.AdapterId.ToString("B")).Append('|')
                    .Append(entry.InterfaceIndex).Append('|')
                    .Append(Escape(entry.Name)).Append('|')
                    .Append(string.Join(",", entry.Servers ?? new string[0])).Append("\r\n");
            }
            return text.ToString();
        }

        /// <summary>Returns null if anything in the text is not exactly what Serialize writes.</summary>
        public static LancacheJournal Parse(string text)
        {
            string[] lines = (text ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 1) return null;

            string[] header = lines[0].Split('|');
            IPAddress ip;
            if (header.Length != 2 || header[0] != Header || !LancacheConfig.TryParseIPv4(header[1], out ip))
                return null;

            var journal = new LancacheJournal { LancacheIp = header[1] };
            for (int i = 1; i < lines.Length; i++)
            {
                string[] fields = lines[i].Split('|');
                Guid id;
                int index;
                if (fields.Length != 4 || !Guid.TryParse(fields[0], out id) || !int.TryParse(fields[1], out index))
                    return null;

                string[] servers = fields[3].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                if (servers.Any(server => { IPAddress parsed; return !LancacheConfig.TryParseIPv4(server, out parsed); }))
                    return null;

                journal.Entries.Add(new LancacheJournalEntry
                {
                    AdapterId = id,
                    InterfaceIndex = index,
                    Name = Unescape(fields[2]),
                    Servers = servers
                });
            }
            return journal;
        }

        private static string Escape(string name)
        {
            return (name ?? "").Replace("%", "%25").Replace("|", "%7C").Replace("\r", "%0D").Replace("\n", "%0A");
        }

        private static string Unescape(string name)
        {
            return name.Replace("%0A", "\n").Replace("%0D", "\r").Replace("%7C", "|").Replace("%25", "%");
        }
    }

    /// <summary>
    /// The elevated half of the Lancache feature. Flyby11.exe runs itself as administrator with
    /// --lancache-dns to switch DNS and switch it back, so the restore does not depend on the
    /// Flyby11 window surviving.
    /// </summary>
    public static class LancacheDnsHelper
    {
        public const string SessionArgument = "--lancache-dns";
        public const string RestoreArgument = "--lancache-restore";
        public const string MutexName = @"Global\Flyby11LancacheDns";

        public const int ExitOk = 0;
        public const int ExitUnexpected = 1;
        public const int ExitBadArguments = 2;
        public const int ExitAlreadyRunning = 3;
        public const int ExitNoEvents = 4;
        public const int ExitNoAdapters = 5;
        public const int ExitApplyFailed = 6;
        public const int ExitRestoreFailed = 7;
        public const int ExitBadJournal = 8;

        // Win32_NetworkAdapterConfiguration: "IP not enabled on adapter" (unplugged or disabled).
        private const uint IpNotEnabled = 84;

        private const string InterfacesKey = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\";

        [DllImport("dnsapi.dll")]
        private static extern uint DnsFlushResolverCache();

        public static string JournalPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "Flyby11", "lancache-dns.journal");
            }
        }

        public static string EventName(string sessionId, string kind)
        {
            return @"Local\Flyby11Lancache-" + sessionId + "-" + kind;
        }

        /// <summary>Splits the registry NameServer value (comma or space separated). Empty means automatic.</summary>
        public static string[] ParseNameServer(string value)
        {
            return (value ?? "").Split(new[] { ',', ' ', '\0' }, StringSplitOptions.RemoveEmptyEntries);
        }

        public static int Run(string[] args)
        {
            try
            {
                if (args[0] == RestoreArgument)
                    return RunRestore();

                IPAddress ip;
                int parentPid;
                Guid session;
                if (args.Length != 4
                    || !LancacheConfig.TryParseIPv4(args[1], out ip)
                    || !int.TryParse(args[2], out parentPid)
                    || !Guid.TryParseExact(args[3], "N", out session))
                    return ExitBadArguments;

                return RunSession(ip, parentPid, args[3]);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                return ExitUnexpected;
            }
        }

        private static int RunRestore()
        {
            if (!File.Exists(JournalPath)) return ExitOk;

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                // A live session owns the journal and will restore from it itself.
                if (!createdNew) return ExitAlreadyRunning;

                LancacheJournal journal = LoadJournal();
                if (journal == null) return ExitBadJournal;

                return Restore(journal) ? ExitOk : ExitRestoreFailed;
            }
        }

        private static int RunSession(IPAddress ip, int parentPid, string sessionId)
        {
            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew) return ExitAlreadyRunning;

                EventWaitHandle applied, failed, done;
                try
                {
                    applied = EventWaitHandle.OpenExisting(EventName(sessionId, "applied"));
                    failed = EventWaitHandle.OpenExisting(EventName(sessionId, "failed"));
                    done = EventWaitHandle.OpenExisting(EventName(sessionId, "done"));
                }
                catch (Exception ex)
                {
                    // The app gave up waiting (or we cannot see its events): change nothing.
                    Debug.WriteLine(ex);
                    return ExitNoEvents;
                }

                using (applied)
                using (failed)
                using (done)
                {
                    Process parent;
                    try
                    {
                        parent = Process.GetProcessById(parentPid);
                        var keepHandle = parent.Handle; // so a reused PID cannot be mistaken for the parent
                    }
                    catch (ArgumentException)
                    {
                        return ExitNoEvents;
                    }

                    var adapters = FindActiveAdapters();
                    if (adapters.Count == 0)
                    {
                        failed.Set();
                        return ExitNoAdapters;
                    }

                    // Nothing is changed unless the originals are safely on disk.
                    LancacheJournal journal = PrepareJournal(ip, adapters);

                    int result = ExitOk;
                    try
                    {
                        foreach (var adapter in adapters)
                        {
                            if (!Apply(adapter.AdapterId, ip))
                            {
                                result = ExitApplyFailed;
                                break;
                            }
                        }

                        if (result == ExitOk)
                        {
                            DnsFlushResolverCache();
                            applied.Set();
                            while (!done.WaitOne(500) && !parent.HasExited) { }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex);
                        result = ExitUnexpected;
                    }

                    if (!Restore(journal)) result = ExitRestoreFailed;
                    if (result != ExitOk) failed.Set();
                    return result;
                }
            }
        }

        private static List<LancacheJournalEntry> FindActiveAdapters()
        {
            var adapters = new List<LancacheJournalEntry>();
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up
                    || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback
                    || nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel
                    || !nic.Supports(NetworkInterfaceComponent.IPv4))
                    continue;

                var properties = nic.GetIPProperties();
                bool hasGateway = properties.GatewayAddresses.Any(g =>
                    g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));

                Guid id;
                if (!hasGateway || !Guid.TryParse(nic.Id, out id))
                    continue;

                using (var key = Registry.LocalMachine.OpenSubKey(InterfacesKey + id.ToString("B")))
                {
                    adapters.Add(new LancacheJournalEntry
                    {
                        AdapterId = id,
                        InterfaceIndex = properties.GetIPv4Properties().Index,
                        Name = nic.Name,
                        Servers = ParseNameServer(key?.GetValue("NameServer") as string)
                    });
                }
            }
            return adapters;
        }

        /// <summary>
        /// Writes the journal. A journal left over from a crash holds the true originals, so its
        /// entries are kept; only adapters it does not mention yet are added.
        /// </summary>
        private static LancacheJournal PrepareJournal(IPAddress ip, List<LancacheJournalEntry> adapters)
        {
            SecureJournalDirectory();

            LancacheJournal journal = LoadJournal();
            bool changed = journal == null;
            if (journal == null)
                journal = new LancacheJournal { LancacheIp = ip.ToString() };

            foreach (var adapter in adapters)
            {
                if (journal.Entries.All(entry => entry.AdapterId != adapter.AdapterId))
                {
                    journal.Entries.Add(adapter);
                    changed = true;
                }
            }

            if (changed) SaveJournal(journal);
            return journal;
        }

        // Only administrators may write here: the elevated restore applies whatever the journal says.
        private static void SecureJournalDirectory()
        {
            var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            var security = new DirectorySecurity();
            security.SetAccessRuleProtection(true, false);
            security.SetOwner(admins);

            const InheritanceFlags inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
            security.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl,
                inherit, PropagationFlags.None, AccessControlType.Allow));
            security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
            security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
                FileSystemRights.ReadAndExecute, inherit, PropagationFlags.None, AccessControlType.Allow));

            var directory = new DirectoryInfo(Path.GetDirectoryName(JournalPath));
            if (!directory.Exists)
                directory.Create(security);
            else if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException(directory.FullName + " is a link.");

            directory.SetAccessControl(security);
        }

        private static void SaveJournal(LancacheJournal journal)
        {
            string temp = JournalPath + ".tmp";
            File.Delete(temp);
            File.WriteAllText(temp, LancacheJournal.Serialize(journal), Encoding.UTF8);

            var security = new FileSecurity();
            security.SetOwner(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null));
            File.SetAccessControl(temp, security);

            if (File.Exists(JournalPath))
                File.Replace(temp, JournalPath, null);
            else
                File.Move(temp, JournalPath);
        }

        /// <summary>
        /// Returns the journal, or null if there is none. A journal that an ordinary user could have
        /// planted is deleted; an unreadable one is set aside as .bad.
        /// </summary>
        private static LancacheJournal LoadJournal()
        {
            if (!File.Exists(JournalPath)) return null;

            var owner = (SecurityIdentifier)File.GetAccessControl(JournalPath).GetOwner(typeof(SecurityIdentifier));
            if (!owner.IsWellKnown(WellKnownSidType.BuiltinAdministratorsSid)
                && !owner.IsWellKnown(WellKnownSidType.LocalSystemSid))
            {
                File.Delete(JournalPath);
                return null;
            }

            LancacheJournal journal = LancacheJournal.Parse(File.ReadAllText(JournalPath, Encoding.UTF8));
            if (journal == null)
            {
                File.Delete(JournalPath + ".bad");
                File.Move(JournalPath, JournalPath + ".bad");
            }
            return journal;
        }

        /// <summary>Puts every adapter back. The journal is deleted only if all of them succeeded.</summary>
        private static bool Restore(LancacheJournal journal)
        {
            bool allRestored = true;
            foreach (var entry in journal.Entries)
            {
                try
                {
                    if (!RestoreAdapter(entry)) allRestored = false;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex);
                    allRestored = false;
                }
            }

            DnsFlushResolverCache();
            if (allRestored) File.Delete(JournalPath);
            return allRestored;
        }

        private static bool Apply(Guid adapterId, IPAddress ip)
        {
            using (var adapter = FindConfiguration(adapterId))
            {
                return adapter != null && SetDns(adapter, new[] { ip.ToString() }) <= 1;
            }
        }

        private static bool RestoreAdapter(LancacheJournalEntry entry)
        {
            using (var adapter = FindConfiguration(entry.AdapterId))
            {
                if (adapter != null)
                {
                    // null = back to automatic. 0 = OK, 1 = OK after reboot.
                    uint result = SetDns(adapter, entry.Servers.Length == 0 ? null : entry.Servers);
                    if (result <= 1) return true;
                    if (result != IpNotEnabled) return false;
                }
            }

            // Unplugged, disabled or removed since the download started: WMI cannot set it, but the
            // Lancache address is still stored and would come back with the adapter.
            using (var key = Registry.LocalMachine.OpenSubKey(InterfacesKey + entry.AdapterId.ToString("B"), true))
            {
                key?.SetValue("NameServer", string.Join(",", entry.Servers), RegistryValueKind.String);
            }
            return true;
        }

        private static ManagementObject FindConfiguration(Guid adapterId)
        {
            string query = "SELECT * FROM Win32_NetworkAdapterConfiguration WHERE SettingID='" + adapterId.ToString("B") + "'";
            using (var searcher = new ManagementObjectSearcher(query))
            using (var results = searcher.Get())
            {
                return results.Cast<ManagementObject>().FirstOrDefault();
            }
        }

        private static uint SetDns(ManagementObject adapter, string[] servers)
        {
            using (var parameters = adapter.GetMethodParameters("SetDNSServerSearchOrder"))
            {
                parameters["DNSServerSearchOrder"] = servers;
                using (var result = adapter.InvokeMethod("SetDNSServerSearchOrder", parameters, null))
                {
                    return Convert.ToUInt32(result["ReturnValue"]);
                }
            }
        }
    }
}
