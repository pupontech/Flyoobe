using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace Flyoobe3.Services;

//manages reading network adapters, testing a LanCache DNS server, and updating Windows IPv4 DNS resolvers
internal static class LancacheDnsService
{
    public static List<NetworkAdapterInfo> GetAdapters()
    {
        var result = new List<NetworkAdapterInfo>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                continue;

            if (!nic.Supports(NetworkInterfaceComponent.IPv4))
                continue;

            try
            {
                var ipProps = nic.GetIPProperties();
                var ipv4 = ipProps.GetIPv4Properties();
                if (ipv4 == null || ipv4.Index <= 0)
                    continue;

                var dns = ipProps.DnsAddresses
                    .Where(addr => addr.AddressFamily == AddressFamily.InterNetwork)
                    .Select(addr => addr.ToString())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                result.Add(new NetworkAdapterInfo(
                    ipv4.Index,
                    nic.Name,
                    nic.Description,
                    nic.OperationalStatus == OperationalStatus.Up,
                    ipv4.IsDhcpEnabled,
                    dns));
            }
            catch
            {
                //skip adapters whose IPv4 properties cannot be queried
            }
        }

        return result
            .OrderByDescending(adapter => adapter.IsUp)
            .ThenBy(adapter => adapter.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool TryValidateIp(string? raw, out IPAddress? ip, out string? error)
    {
        ip = null;
        error = null;

        var trimmed = (raw ?? "").Trim();
        if (trimmed.Length == 0)
        {
            error = Loc.Get("Network_ErrorEmptyIp");
            return false;
        }

        //require strict dotted-quad IPv4 so shorthand integers like "12345" are rejected
        var parts = trimmed.Split('.');
        if (parts.Length != 4 || parts.Any(part => part.Length == 0 || !byte.TryParse(part, out _)))
        {
            error = Loc.Get("Network_ErrorInvalidIp");
            return false;
        }

        if (!IPAddress.TryParse(trimmed, out var parsed) || parsed.AddressFamily != AddressFamily.InterNetwork)
        {
            error = Loc.Get("Network_ErrorInvalidIp");
            return false;
        }

        if (parsed.Equals(IPAddress.Any) || parsed.Equals(IPAddress.Broadcast))
        {
            error = Loc.Get("Network_ErrorInvalidIp");
            return false;
        }

        ip = parsed;
        return true;
    }

    //returns a short status line for the Overview tree when a saved LanCache IP is active on any up adapter
    public static string GetOverviewSummary()
    {
        var saved = (AppSettings.Instance.LancacheIp ?? "").Trim();
        if (saved.Length == 0) return Loc.Get("Overview_NetworkSettings");

        try
        {
            var activeMatch = GetAdapters()
                .Any(adapter => adapter.IsUp &&
                                adapter.DnsServers.Any(dns => dns.Equals(saved, StringComparison.OrdinalIgnoreCase)));
            if (activeMatch)
                return Loc.Format("Network_OverviewActive", saved);
        }
        catch { }

        return Loc.Get("Overview_NetworkSettings");
    }

    //sends a minimal RFC 1035 UDP DNS A-record query to verify port 53 responds
    public static async Task<(bool Reachable, string Message)> TestDnsAsync(IPAddress serverIp, int timeoutMs = 2500)
    {
        try
        {
            using var udp = new UdpClient(AddressFamily.InterNetwork);
            var endpoint = new IPEndPoint(serverIp, 53);
            var txId = (ushort)new Random().Next(1, ushort.MaxValue);
            var query = BuildDnsQuery(txId, "lancache.steamcontent.com");

            var sw = Stopwatch.StartNew();
            await udp.SendAsync(query, query.Length, endpoint);

            var receiveTask = udp.ReceiveAsync();
            var completed = await Task.WhenAny(receiveTask, Task.Delay(timeoutMs));
            sw.Stop();

            if (completed != receiveTask)
                return (false, Loc.Format("Network_TestTimeout", serverIp));

            var response = receiveTask.Result.Buffer;
            if (response.Length < 12)
                return (false, Loc.Format("Network_TestInvalidResponse", serverIp));

            var responseTxId = (ushort)((response[0] << 8) | response[1]);
            var isResponse = (response[2] & 0x80) != 0;
            if (!isResponse || responseTxId != txId)
                return (false, Loc.Format("Network_TestInvalidResponse", serverIp));

            return (true, Loc.Format("Network_TestSuccess", serverIp, sw.ElapsedMilliseconds));
        }
        catch (Exception ex)
        {
            return (false, Loc.Format("Network_TestFailed", serverIp, ex.Message));
        }
    }

    public static async Task<string?> ApplyDnsAsync(IReadOnlyList<NetworkAdapterInfo> adapters, IPAddress lancacheIp)
    {
        if (adapters.Count == 0)
            return Loc.Get("Network_NoAdaptersSelected");

        var script = new StringBuilder();
        script.AppendLine("$ErrorActionPreference = 'Stop'");
        foreach (var adapter in adapters)
        {
            script.Append("Set-DnsClientServerAddress -InterfaceIndex ")
                .Append(adapter.InterfaceIndex)
                .Append(" -ServerAddresses @('")
                .Append(lancacheIp)
                .AppendLine("')");
        }
        script.AppendLine("Clear-DnsClientCache");

        var error = await RunPowerShellElevatedAsync(script.ToString());
        if (error != null) return error;

        foreach (var adapter in adapters)
            ChangeLog.Add("Network", adapter.Name, ChangeLog.Change(adapter.DnsSummary, lancacheIp.ToString()));

        return null;
    }

    public static async Task<string?> ResetDnsAsync(IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        if (adapters.Count == 0)
            return Loc.Get("Network_NoAdaptersSelected");

        var script = new StringBuilder();
        script.AppendLine("$ErrorActionPreference = 'Stop'");
        foreach (var adapter in adapters)
        {
            script.Append("Set-DnsClientServerAddress -InterfaceIndex ")
                .Append(adapter.InterfaceIndex)
                .AppendLine(" -ResetServerAddresses");
        }
        script.AppendLine("Clear-DnsClientCache");

        var error = await RunPowerShellElevatedAsync(script.ToString());
        if (error != null) return error;

        foreach (var adapter in adapters)
            ChangeLog.Add("Network", adapter.Name, ChangeLog.Change(adapter.DnsSummary, "DHCP (automatic)"));

        return null;
    }

    private static byte[] BuildDnsQuery(ushort transactionId, string hostName)
    {
        var packet = new List<byte>(64)
        {
            (byte)(transactionId >> 8), (byte)(transactionId & 0xFF), // Transaction ID
            0x01, 0x00, // Standard query with recursion desired
            0x00, 0x01, // QDCOUNT = 1
            0x00, 0x00, // ANCOUNT = 0
            0x00, 0x00, // NSCOUNT = 0
            0x00, 0x00  // ARCOUNT = 0
        };

        foreach (var label in hostName.Split('.'))
        {
            var bytes = Encoding.ASCII.GetBytes(label);
            packet.Add((byte)bytes.Length);
            packet.AddRange(bytes);
        }
        packet.Add(0x00); // root label
        packet.Add(0x00); packet.Add(0x01); // QTYPE = A
        packet.Add(0x00); packet.Add(0x01); // QCLASS = IN
        return packet.ToArray();
    }

    private static async Task<string?> RunPowerShellElevatedAsync(string scriptBody)
    {
        if (WindowsActions.IsAdministrator())
            return await RunPowerShellDirectAsync(scriptBody);

        var errorFile = Path.Combine(Path.GetTempPath(), "flyoobe-dns-" + Guid.NewGuid().ToString("N") + ".err");
        var escapedPath = errorFile.Replace("'", "''");
        var wrapped = "try {\r\n" + scriptBody + "\r\n} catch {\r\n" +
                      "  $_.Exception.Message | Out-File -FilePath '" + escapedPath + "' -Encoding UTF8\r\n" +
                      "  exit 1\r\n}";
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(wrapped));

        try
        {
            var info = new ProcessStartInfo("powershell.exe",
                "-NoProfile -NonInteractive -WindowStyle Hidden -EncodedCommand " + encoded)
            {
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            };

            using var process = Process.Start(info);
            if (process == null)
                return Loc.Format("Service_CouldNotStart", "PowerShell");

            await Task.Run(() => process.WaitForExit());
            if (process.ExitCode == 0)
                return null;

            if (File.Exists(errorFile))
            {
                var message = File.ReadAllText(errorFile, Encoding.UTF8).Trim();
                if (message.Length > 0) return message;
            }
            return Loc.Format("Service_ExitCode", "PowerShell", process.ExitCode);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return Loc.Get("Network_ElevationCanceled");
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
        finally
        {
            try { if (File.Exists(errorFile)) File.Delete(errorFile); }
            catch { }
        }
    }

    private static async Task<string?> RunPowerShellDirectAsync(string scriptBody)
    {
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(scriptBody));
        var info = new ProcessStartInfo("powershell.exe",
            "-NoProfile -NonInteractive -EncodedCommand " + encoded)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        try
        {
            using var process = Process.Start(info);
            if (process == null)
                return Loc.Format("Service_CouldNotStart", "PowerShell");

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            await Task.WhenAll(outputTask, errorTask);
            await Task.Run(() => process.WaitForExit());

            if (process.ExitCode == 0)
                return null;

            var error = errorTask.Result.Trim();
            if (error.Length > 0) return error;
            var output = outputTask.Result.Trim();
            if (output.Length > 0) return output;
            return Loc.Format("Service_ExitCode", "PowerShell", process.ExitCode);
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }
}

internal sealed class NetworkAdapterInfo
{
    public int InterfaceIndex { get; }
    public string Name { get; }
    public string Description { get; }
    public bool IsUp { get; }
    public bool IsDhcpEnabled { get; }
    public IReadOnlyList<string> DnsServers { get; }

    public string DnsSummary => DnsServers.Count == 0
        ? Loc.Get("Network_DnsNone")
        : string.Join(", ", DnsServers);

    public NetworkAdapterInfo(int interfaceIndex, string name, string description,
        bool isUp, bool isDhcpEnabled, IReadOnlyList<string> dnsServers)
    {
        InterfaceIndex = interfaceIndex;
        Name = name;
        Description = description;
        IsUp = isUp;
        IsDhcpEnabled = isDhcpEnabled;
        DnsServers = dnsServers;
    }
}
