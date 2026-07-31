using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.Remoting.Channels;
using System.Text.RegularExpressions;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Rebar;


namespace AegentVMS
{
    public class GatewayWiFiScanner
    {
        public class WiFiNetwork
        {
            public string SSID { get; set; }
            public string Band { get; set; } // "2.4GHz" or "5GHz"
            public int Channel { get; set; }
            public int SignalStrength { get; set; } // Percentage
            public string BSSID { get; set; } // MAC address
        }

        public static List<WiFiNetwork> GetAvailableNetworksForGateway(string gatewayIP)
        {
            // Normalize IP formats for comparison
            gatewayIP = NormalizeIp(gatewayIP);

            // Get current wireless gateway and interface info
            string currentGateway = GetCurrentWirelessGateway();
            var currentIface = GetCurrentWirelessInterfaceInfo();

            // Validate gateway match
            if (string.IsNullOrEmpty(currentGateway) || currentGateway != gatewayIP || string.IsNullOrEmpty(currentIface.SSID))
                return new List<WiFiNetwork>();

            // Scan networks using netsh
            string scanOutput = RunNetshCommand("wlan show networks mode=bssid");
            var allNetworks = ParseNetworks(scanOutput);

            // Filter networks belonging to same router
            return FilterNetworksByRouter(allNetworks, currentIface.SSID, currentIface.BSSID);
        }

        private static string NormalizeIp(string ip)
        {
            return ip?.Trim().ToLower();
        }

        private static string GetCurrentWirelessGateway()
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 &&
                    ni.OperationalStatus == OperationalStatus.Up)
                {
                    var gateway = ni.GetIPProperties()?.GatewayAddresses
                        .FirstOrDefault(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                        ?.Address.ToString();

                    if (!string.IsNullOrEmpty(gateway))
                        return NormalizeIp(gateway);
                }
            }
            return null;
        }

        private static (string SSID, string BSSID) GetCurrentWirelessInterfaceInfo()
        {
            string output = RunNetshCommand("wlan show interfaces");
            if (string.IsNullOrEmpty(output)) return (null, null);

            // Parse SSID
            var ssidMatch = Regex.Match(output, @"SSID\s*:\s*(.+)");
            string ssid = ssidMatch.Success ? ssidMatch.Groups[1].Value.Trim() : null;

            // Parse BSSID
            var bssidMatch = Regex.Match(output, @"BSSID\s*:\s*([0-9a-fA-F:]{17})");
            string bssid = bssidMatch.Success ? bssidMatch.Groups[1].Value.Trim().ToUpper() : null;

            return (ssid, bssid);
        }

        private static string RunNetshCommand(string arguments)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };

                using (Process process = Process.Start(psi))
                {
                    return process.StandardOutput.ReadToEnd();
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static List<WiFiNetwork> ParseNetworks(string output)
        {
            var networks = new List<WiFiNetwork>();
            string[] lines = output.Split('\n');
            string currentSSID = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();

                // Detect new network section
                if (line.StartsWith("SSID", StringComparison.OrdinalIgnoreCase))
                {
                    var match = Regex.Match(line, @"SSID\s\d+\s*:\s*(.+)");
                    if (match.Success)
                    {
                        currentSSID = match.Groups[1].Value.Trim();
                        networks.Add(new WiFiNetwork
                        {
                            SSID = currentSSID
                        });
                    }
                }

                //// Parse BSSID entries
                //if (line.StartsWith("BSSID", StringComparison.OrdinalIgnoreCase) &&
                //   !string.IsNullOrEmpty(currentSSID))
                //{
                //    // Extract BSSID
                //    var bssidMatch = Regex.Match(line, @"BSSID\s\d+\s*:\s*([0-9a-fA-F:]{17})");
                //    if (!bssidMatch.Success) continue;
                //    string bssid = bssidMatch.Groups[1].Value.Trim().ToUpper();

                //    // Extract Signal (next line)
                //    int signalLineIndex = i + 1;
                //    if (signalLineIndex >= lines.Length) continue;
                //    var signalMatch = Regex.Match(lines[signalLineIndex], @"Signal\s*:\s*(\d+)%");
                //    if (!signalMatch.Success) continue;
                //    int signal = int.Parse(signalMatch.Groups[1].Value);

                //    // Extract Channel (2 lines after BSSID)
                //    int channelLineIndex = i + 2;
                //    if (channelLineIndex >= lines.Length) continue;
                //    var channelMatch = Regex.Match(lines[channelLineIndex], @"Channel\s*:\s*(\d+)");
                //    if (!channelMatch.Success) continue;
                //    int channel = int.Parse(channelMatch.Groups[1].Value);

                //    // Determine band from channel
                //    string band = Is24GHzChannel(channel) ? "2.4GHz" :
                //                 Is5GHzChannel(channel) ? "5GHz" : "Unknown";

                //    networks.Add(new WiFiNetwork
                //    {
                //        SSID = currentSSID,
                //        BSSID = bssid,
                //        SignalStrength = signal,
                //        Channel = channel,
                //        Band = band
                //    });
                //}
            }

            return networks;
        }

        private static bool Is24GHzChannel(int channel)
        {
            return channel >= 1 && channel <= 14;
        }

        private static bool Is5GHzChannel(int channel)
        {
            return channel >= 36 && channel <= 165;
        }

        private static List<WiFiNetwork> FilterNetworksByRouter(
            List<WiFiNetwork> networks,
            string currentSSID,
            string currentBSSID)
        {
            if (string.IsNullOrEmpty(currentSSID))
                return new List<WiFiNetwork>();

            // Extract base SSID and OUI
            string baseSSID = ExtractBaseSSID(currentSSID);
            string currentOUI = ExtractOUI(currentBSSID);

            return networks.Where(network =>
            {
                // Match by SSID pattern
                if (IsSameRouterName(network.SSID, currentSSID, baseSSID))
                    return true;

                // Match by OUI if available
                if (!string.IsNullOrEmpty(currentOUI))
                {
                    string networkOUI = ExtractOUI(network.BSSID);
                    return networkOUI == currentOUI;
                }

                return false;
            }).ToList();
        }

        private static string ExtractBaseSSID(string ssid)
        {
            string[] suffixes = { "_2.4G", "_5G", "_2G", "_5",
                             "-2.4GHz", "-5GHz", "-2.4G", "-5G",
                             " 2.4G", " 5G", " (2.4G)", " (5G)" };

            foreach (string suffix in suffixes)
            {
                if (ssid.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    return ssid.Substring(0, ssid.Length - suffix.Length);
            }

            return ssid;
        }

        private static bool IsSameRouterName(string testSSID, string currentSSID, string baseSSID)
        {
            // Exact match
            if (testSSID.Equals(currentSSID, StringComparison.OrdinalIgnoreCase))
                return true;

            // Base SSID match
            if (testSSID.Equals(baseSSID, StringComparison.OrdinalIgnoreCase))
                return true;

            // Suffixed variations
            string[] dualBandSuffixes = {
            "_2.4G", "_5G", "_2G", "_5",
            "-2.4GHz", "-5GHz", "-2.4G", "-5G",
            " 2.4G", " 5G", " (2.4G)", " (5G)"
        };

            foreach (string suffix in dualBandSuffixes)
            {
                if (testSSID.Equals(baseSSID + suffix, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static string ExtractOUI(string bssid)
        {
            if (string.IsNullOrEmpty(bssid) || bssid.Length < 8)
                return null;

            // Extract first 8 characters (MAC OUI is first 3 bytes = 6 hex chars, but we'll use 8 for safety)
            return bssid.Substring(0, 8).Replace(':', '-').ToUpper();
        }
    }
}
