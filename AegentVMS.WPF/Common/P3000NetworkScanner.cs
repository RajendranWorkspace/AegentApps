using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using SysIPAddress = System.Net.IPAddress;

namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// P3000-style subnet discovery for the Device Discovery popup — the same workflow
    /// P3000SetupView uses: ping every host on each gateway's /24 subnet, then query the
    /// P3000 HTTP API (:8080/info) on the hosts that answered. P3000 body cameras do not
    /// speak ONVIF, so WS-Discovery alone never finds them. Hosts that answer the ping
    /// but not the P3000 API are optionally reported as generic network devices.
    /// </summary>
    public class P3000NetworkScanner
    {
        /// <summary>
        /// Scans every gateway subnet. Callbacks are invoked from background threads —
        /// marshal to the UI thread in the caller.
        /// </summary>
        public async Task ScanAsync(
            int pingTimeoutMs,
            Action<OnvifAdapterScan>      scanStarted,
            Action<OnvifDiscoveredDevice> deviceFound,
            bool includeGenericDevices,
            CancellationToken ct)
        {
            var baseIps = GetDefaultGateways()
                .Select(gw =>
                {
                    string[] p = gw.ToString().Split('.');
                    return $"{p[0]}.{p[1]}.{p[2]}";
                })
                .Distinct()
                .ToList();
            if (baseIps.Count == 0) return;

            var tasks = baseIps
                .Select(b => ScanSubnetAsync(b, pingTimeoutMs, scanStarted, deviceFound, includeGenericDevices, ct))
                .ToList();
            await Task.WhenAll(tasks);
        }

        private static async Task ScanSubnetAsync(
            string baseIp, int pingTimeoutMs,
            Action<OnvifAdapterScan> scanStarted,
            Action<OnvifDiscoveredDevice> deviceFound,
            bool includeGenericDevices,
            CancellationToken ct)
        {
            string SubnetScan = ClsCommon.LoadDropDownDefaultValue(
                   "DeviceDiscovery", 38, "SubnetScan", UserSession.UserCaptions);

            var scan = new OnvifAdapterScan
            {
                AdapterName = SubnetScan,
                IPAddress   = baseIp + ".*"
            };
            scanStarted(scan);

            int found = 0;
            string foundText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Found", UserSession.UserCaptions);
            string doneText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Done", UserSession.UserCaptions);
            string errorText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Error", UserSession.UserCaptions);
            try
            {
                List<string> activeIps = await PingSweepAsync(baseIp, pingTimeoutMs, 30, ct);
              
                using var sem = new SemaphoreSlim(6);
                var probeTasks = activeIps.Select(async ip =>
                {
                    await sem.WaitAsync(ct);
                    try
                    {
                        OnvifDiscoveredDevice? dev = await ProbeP3000Async(ip, pingTimeoutMs);
                        if (dev == null && includeGenericDevices)
                            dev = await BuildGenericDeviceAsync(ip);
                        if (dev != null)
                        {
                            int n = Interlocked.Increment(ref found);
                            scan.StatusText = $"{n} {foundText}…";
                            deviceFound(dev);
                        }
                    }
                    finally { sem.Release(); }
                }).ToList();
                await Task.WhenAll(probeTasks);
            }
            catch (OperationCanceledException) { /* stopped by user */ }
            catch { scan.StatusText = errorText; }
            finally
            {
                scan.FoundCount = found;
                scan.StatusText = found > 0 ? $"✓ {found} {foundText}" : $"✓ {doneText}";
                scan.IsDone = true;
            }
        }

        // ── Network helpers (mirrors P3000SetupView) ──────────────────────────

        private static List<SysIPAddress> GetDefaultGateways()
        {
            try
            {
                var gateways = new List<SysIPAddress>();
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var gw in ni.GetIPProperties().GatewayAddresses)
                    {
                        var addr = gw.Address;
                        if (addr.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) continue;
                        string s = addr.ToString();
                        if (s == "0.0.0.0" || s == "::") continue;
                        if (!gateways.Contains(addr)) gateways.Add(addr);
                    }
                }
                return gateways;
            }
            catch { return new List<SysIPAddress>(); }
        }

        private static async Task<List<string>> PingSweepAsync(
            string baseIp, int timeoutMs, int maxConcurrency, CancellationToken ct)
        {
            var active = new System.Collections.Concurrent.ConcurrentBag<string>();
            var tasks  = new List<Task>();
            using var sem = new SemaphoreSlim(maxConcurrency);

            for (int i = 1; i <= 254; i++)
            {
                string target = $"{baseIp}.{i}";
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync(ct);
                    try
                    {
                        if (await PingAsync(target, timeoutMs))
                            active.Add(target);
                    }
                    finally { sem.Release(); }
                }, ct));
            }
            await Task.WhenAll(tasks);

            var list = active.ToList();
            list.Sort((a, b) =>
            {
                int la = int.Parse(a.Split('.')[3]);
                int lb = int.Parse(b.Split('.')[3]);
                return la.CompareTo(lb);
            });
            return list;
        }

        private static async Task<bool> PingAsync(string host, int timeout)
        {
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(host, timeout);
                return reply.Status == IPStatus.Success;
            }
            catch { return false; }
        }

        // ── P3000 HTTP API probe (mirrors P3000SetupView.GetCameraInfoByIPAsync) ──

        internal static Task<OnvifDiscoveredDevice?> ProbeP3000Async(string ip, int connectTimeoutMs)
        {
            return Task.Run<OnvifDiscoveredDevice?>(() =>
            {
                try
                {
                    // Use InvariantCulture so the decimal separator is always '.'
                    // (a locale with comma separator would produce "0,5" which curl rejects)
                    string timeoutArg = (Math.Max(connectTimeoutMs, 500) / 1000.0)
                        .ToString(CultureInfo.InvariantCulture);
                    string token = UserSession.P3000AccessToken ?? string.Empty;

                    var psi = new ProcessStartInfo
                    {
                        FileName               = "curl",
                        Arguments              = $"-d \"{{\\\"accessToken\\\":\\\"{token}\\\"}}\" " +
                                                 $"-H \"Content-Type: application/json\" -X POST " +
                                                 $"--connect-timeout {timeoutArg} http://{ip}:8080/info",
                        RedirectStandardOutput = true,
                        RedirectStandardError  = true,
                        UseShellExecute        = false,
                        CreateNoWindow         = true
                    };

                    string output;
                    int exitCode;
                    using (var proc = new Process { StartInfo = psi })
                    {
                        proc.Start();
                        // Read stdout then stderr synchronously — same pattern as
                        // P3000SetupView; reading stderr prevents the pipe from filling
                        // and hanging the process.
                        output   = proc.StandardOutput.ReadToEnd();
                        string _ = proc.StandardError.ReadToEnd();
                        exitCode = proc.ExitCode;
                    }

                    if (exitCode != 0 || string.IsNullOrWhiteSpace(output)) return null;

                    var (isCamera, model, user) = ParseCameraResponse(output);
                    if (!isCamera || string.IsNullOrWhiteSpace(model)) return null;

                    string[] modelParts = model.Split('-');
                    string deviceId = modelParts.Length > 1 ? modelParts[1].Trim() : model;

                    var dev = new OnvifDiscoveredDevice
                    {
                        DeviceKind    = "P3000",
                        IPAddress     = ip,
                        Manufacturer  = "Linkflow",
                        Model         = model,
                        DeviceID      = deviceId,
                        UserOnDevice  = user ?? string.Empty,
                        ScopeName     = model,
                        HardwareScope = deviceId,
                        HardwareId    = deviceId,
                        PrimaryXAddr  = $"http://{ip}:8080/info",
                        XAddrs        = new List<string> { $"http://{ip}:8080/info" },
                        DetailsLoaded = true,
                        Status        = "Connected",
                        DiscoveredVia = "P3000 HTTP API (TCP 8080)"
                    };
                    dev.RefreshDisplayFields();
                    if (!string.IsNullOrWhiteSpace(user))
                        dev.SubTitle += $"  •  {user}";
                    return dev;
                }
                catch { return null; }
            });
        }

        private static (bool IsCamera, string Model, string User) ParseCameraResponse(string json)
        {
            try
            {
                string clean = json.Replace("\\\"", "\"").Trim();
                if (clean.StartsWith("\"") && clean.EndsWith("\""))
                    clean = clean[1..^1];

                using var doc = JsonDocument.Parse(clean);
                var root = doc.RootElement;
                if (!root.TryGetProperty("result", out var result)) return (false, "", "");

                string model = result.TryGetProperty("model", out var m) ? m.GetString() ?? "" : "";
                string user  = result.TryGetProperty("user",  out var u) ? u.GetString() ?? "" : "";
                return (true, model, user);
            }
            catch { return (false, "", ""); }
        }

        // ── Generic (non-ONVIF, non-P3000) network host ───────────────────────

        private static async Task<OnvifDiscoveredDevice> BuildGenericDeviceAsync(string ip)
        {
            string host = string.Empty;
            try
            {
                Task<IPHostEntry> lookup = Dns.GetHostEntryAsync(ip);
                if (await Task.WhenAny(lookup, Task.Delay(800)) == lookup)
                    host = lookup.Result.HostName ?? string.Empty;
                else
                    _ = lookup.ContinueWith(t => { _ = t.Exception; },
                            TaskContinuationOptions.OnlyOnFaulted);
            }
            catch { /* no reverse DNS entry */ }

            if (!string.IsNullOrEmpty(host))
            {
                int dot = host.IndexOf('.');
                if (dot > 0) host = host.Substring(0, dot);
            }

            var dev = new OnvifDiscoveredDevice
            {
                DeviceKind    = "Network",
                IPAddress     = ip,
                HardwareScope = host,
                Status        = "Discovered",
                DiscoveredVia = "Ping sweep (ICMP)"
            };
            dev.RefreshDisplayFields();
            return dev;
        }
    }
}
