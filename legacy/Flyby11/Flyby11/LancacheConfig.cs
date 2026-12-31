using System.Net;
using Flyby11.Properties;

namespace Flyby11
{
    /// <summary>
    /// Which Lancache server to use: the user's setting, else the default baked in at build time, else none.
    /// </summary>
    public static class LancacheConfig
    {
        /// <summary>User setting value that turns Lancache off even when a build default exists.</summary>
        public const string DisabledValue = "off";

        /// <summary>The build-time default, or null when there is none (or it is not a valid IPv4 address).</summary>
        public static IPAddress BuiltInIp
        {
            get
            {
                IPAddress ip;
                return TryParseIPv4(LancacheDefaults.BuiltInIp, out ip) ? ip : null;
            }
        }

        public static bool IsDisabledByUser
        {
            get { return string.Equals(UserValue, DisabledValue, System.StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>The address to use, or null when the feature is off.</summary>
        public static IPAddress EffectiveIp
        {
            get
            {
                if (IsDisabledByUser) return null;

                IPAddress ip;
                return TryParseIPv4(UserValue, out ip) ? ip : BuiltInIp;
            }
        }

        private static string UserValue
        {
            get { return (Settings.Default.LancacheIp ?? "").Trim(); }
        }

        /// <summary>Stores "" (use the build default), "off" or an IPv4 address.</summary>
        public static void Save(string value)
        {
            Settings.Default.LancacheIp = (value ?? "").Trim();
            Settings.Default.Save();
        }

        /// <summary>
        /// Strict dotted-quad IPv4. Rejects shorthand such as "12345" or "1.2.3", 0.0.0.0 and 255.255.255.255.
        /// </summary>
        public static bool TryParseIPv4(string text, out IPAddress ip)
        {
            ip = null;
            string[] parts = (text ?? "").Trim().Split('.');
            if (parts.Length != 4) return false;

            var bytes = new byte[4];
            for (int i = 0; i < 4; i++)
            {
                string part = parts[i];
                if (part.Length == 0 || part.Length > 3) return false;

                int number = 0;
                foreach (char c in part)
                {
                    if (c < '0' || c > '9') return false;
                    number = number * 10 + (c - '0');
                }
                if (number > 255) return false;
                bytes[i] = (byte)number;
            }

            var parsed = new IPAddress(bytes);
            if (parsed.Equals(IPAddress.Any) || parsed.Equals(IPAddress.Broadcast)) return false;

            ip = parsed;
            return true;
        }

        /// <summary>True for 10/8, 172.16/12 and 192.168/16.</summary>
        public static bool IsPrivateIPv4(IPAddress ip)
        {
            if (ip == null) return false;

            byte[] b = ip.GetAddressBytes();
            if (b.Length != 4) return false;

            return b[0] == 10
                || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                || (b[0] == 192 && b[1] == 168);
        }
    }
}
