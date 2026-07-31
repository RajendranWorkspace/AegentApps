using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// Unicast IP-range discovery for subnets that multicast WS-Discovery cannot reach —
    /// typically camera subnets behind a VPN or a router (e.g. 10.20.20.*). Multicast
    /// probes (239.255.255.250:3702) are never forwarded through a VPN tunnel, and the
    /// gateway-based subnet sweep only covers the *local* adapter subnets, so a camera
    /// that streams fine over RTSP can still be invisible to normal discovery.
    ///
    /// Accepts "10.20.20.175", "10.20.20.*", "10.20.20.0/24" or "10.20.20.1-254" style
    /// input, TCP-probes the common camera ports on every host (ICMP ping is often
    /// blocked over VPN, so a ping sweep is unreliable there), then identifies each
    /// responder via unicast WS-Discovery, the ONVIF device-service endpoint and the
    /// P3000 HTTP API.
    /// </summary>
    public class IpRangeScanner
    {
        /// <summary>RTSP + the HTTP ports ONVIF/P3000 devices commonly listen on.</summary>
        private static readonly int[] ProbePorts = { 554, 80, 8080, 2020, 8000 };

        private const int MaxHosts = 1024;

        private static readonly HttpClient _http = new HttpClient
        {
            Timeout = System.Threading.Timeout.InfiniteTimeSpan
        };

        // ── Range parsing ─────────────────────────────────────────────────────

        /// <summary>
        /// Parses "10.20.20.175", "10.20.20.*", "10.20.20.0/24", "10.20.20.1-254" or
        /// "10.20.20.10-10.20.20.50" into the list of host addresses to scan.
        /// </summary>
        public static bool TryParseRange(string? input, out List<IPAddress> hosts, out string error)
        {
            hosts = new List<IPAddress>();
            error = string.Empty;
           
            string s = (input ?? string.Empty).Trim();
            if (s.Length == 0)
            {
                string IPRangeError = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "IPRangeError", UserSession.UserCaptions);

                error = IPRangeError;
                return false;
            }

            try
            {
                string errorText = string.Empty;
                // "a.b.c.*" — whole /24
                if (s.EndsWith(".*", StringComparison.Ordinal))
                {
                    string basePart = s.Substring(0, s.Length - 2);
                    if (!IsDottedOctets(basePart, 3))
                    {
                       string ValidSubnet = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ValidSubnet ", UserSession.UserCaptions);

                        error = $"\"{s}\" {ValidSubnet}";
                        return false;
                    }
                    for (int i = 1; i <= 254; i++)
                        hosts.Add(IPAddress.Parse($"{basePart}.{i}"));
                    return true;
                }

                // "a.b.c.d/nn" — CIDR
                int slash = s.IndexOf('/');
                if (slash > 0)
                {
                    string ipPart = s.Substring(0, slash).Trim();
                    string lenPart = s.Substring(slash + 1).Trim();
                    if (!IsDottedOctets(ipPart, 4) ||
                        !IPAddress.TryParse(ipPart, out IPAddress? network) ||
                        network.AddressFamily != AddressFamily.InterNetwork ||
                        !int.TryParse(lenPart, out int prefix) || prefix < 8 || prefix > 32)
                    {
                        string CIDRRange = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "CIDRRange ", UserSession.UserCaptions);

                        error = $"\"{s}\" {CIDRRange}";
                        return false;
                    }

                    uint mask  = prefix == 0 ? 0u : uint.MaxValue << (32 - prefix);
                    uint netIp = ToUInt(network) & mask;
                    uint first = prefix >= 31 ? netIp : netIp + 1;                       // skip network addr
                    uint last  = prefix >= 31 ? netIp + (uint)((1 << (32 - prefix)) - 1)
                                              : netIp + (uint)((1L << (32 - prefix)) - 2); // skip broadcast

                    if (last - first + 1 > MaxHosts)
                    {
                         string RangeTooLarge = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "RangeTooLarge ", UserSession.UserCaptions);
                        error = $"\"{s}\" {RangeTooLarge}";
                        //error = $"Range is too large ({last - first + 1} addresses) — the limit is {MaxHosts}. Use /22 or smaller.";
                        return false;
                    }
                    for (uint ip = first; ip <= last; ip++)
                        hosts.Add(FromUInt(ip));
                    return true;
                }

                // "a.b.c.d-e" or "a.b.c.d-a.b.c.e"
                int dash = s.IndexOf('-');
                if (dash > 0)
                {
                    string left  = s.Substring(0, dash).Trim();
                    string right = s.Substring(dash + 1).Trim();

                    if (!IsDottedOctets(left, 4) ||
                        !IPAddress.TryParse(left, out IPAddress? start) ||
                        start.AddressFamily != AddressFamily.InterNetwork)
                    {
                        string ValidIPv4 = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ValidIPv4 ", UserSession.UserCaptions);

                        error = $"\"{left}\" {ValidIPv4}";
                        return false;
                    }

                    uint from = ToUInt(start);
                    uint to;
                    if (IsDottedOctets(right, 4) &&
                        IPAddress.TryParse(right, out IPAddress? end) &&
                        end.AddressFamily == AddressFamily.InterNetwork)
                    {
                        to = ToUInt(end);
                    }
                    else if (int.TryParse(right, out int lastOctet) && lastOctet >= 0 && lastOctet <= 255)
                    {
                        to = (from & 0xFFFFFF00u) | (uint)lastOctet;
                    }
                    else
                    {
                        string ValidRangeEnd = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ValidRangeEnd ", UserSession.UserCaptions);

                        error = $"\"{right}\" {ValidRangeEnd}";
                        return false;
                    }

                    if (to < from)
                    {
                        string RangeStart = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "RangeStart ", UserSession.UserCaptions);

                        error = RangeStart;
                        return false;
                    }
                    if (to - from + 1 > MaxHosts)
                    {
                        string RangeTooLarge = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "RangeTooLarge ", UserSession.UserCaptions);
                        error = $"\"{s}\" {RangeTooLarge}";
                        return false;
                    }
                    for (uint ip = from; ip <= to; ip++)
                        hosts.Add(FromUInt(ip));
                    return true;
                }

                // single address
                if (IsDottedOctets(s, 4) &&
                    IPAddress.TryParse(s, out IPAddress? single) &&
                    single.AddressFamily == AddressFamily.InterNetwork)
                {
                    hosts.Add(single);
                    return true;
                }
                string VaildIPAddRange = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "VaildIPAddRange ", UserSession.UserCaptions);

                error = $"\"{s}\" {VaildIPAddRange}";
                return false;
            }
            catch (Exception ex)
            {
                string errorText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "CouldNotParse ", UserSession.UserCaptions);

                error = $"\"{s}\" {errorText}: {ex.Message}";
                return false;
            }
        }

        /// <summary>True when <paramref name="s"/> is exactly <paramref name="count"/> dot-separated octets (0–255).</summary>
        private static bool IsDottedOctets(string s, int count)
        {
            string[] parts = s.Split('.');
            if (parts.Length != count) return false;
            foreach (string p in parts)
                if (!int.TryParse(p, out int v) || v < 0 || v > 255 || p.Length == 0)
                    return false;
            return true;
        }

        private static uint ToUInt(IPAddress ip)
        {
            byte[] b = ip.GetAddressBytes();
            return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
        }

        private static IPAddress FromUInt(uint v)
            => new IPAddress(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v });

        // ── Scan ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Scans every host in the range. Callbacks are invoked from background
        /// threads — marshal to the UI thread in the caller.
        /// </summary>
        public async Task ScanAsync(
            IReadOnlyList<IPAddress> hosts,
            string rangeLabel,
            int connectTimeoutMs,
            Action<OnvifAdapterScan>      scanStarted,
            Action<OnvifDiscoveredDevice> deviceFound,
            CancellationToken ct)
        {
            var scan = new OnvifAdapterScan { AdapterName = "IP range", IPAddress = rangeLabel };
            scanStarted(scan);
            string foundText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Found", UserSession.UserCaptions);
            string doneText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Done", UserSession.UserCaptions);
            string errorText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Error", UserSession.UserCaptions);

            int found   = 0;
            int scanned = 0;
            try
            {
                using var sem = new SemaphoreSlim(32);
                var tasks = hosts.Select(async ip =>
                {
                    await sem.WaitAsync(ct);
                    try
                    {
                        OnvifDiscoveredDevice? dev = await ProbeHostAsync(ip, connectTimeoutMs, ct);
                        int done = Interlocked.Increment(ref scanned);
                        if (dev != null)
                        {
                            int n = Interlocked.Increment(ref found);
                            scan.StatusText = $"{n} {foundText}…";
                            deviceFound(dev);
                        }
                        else if (Volatile.Read(ref found) == 0)
                        {
                            scan.StatusText = $"{done}/{hosts.Count}…";
                        }
                    }
                    finally { sem.Release(); }
                }).ToList();
                await Task.WhenAll(tasks);
            }
            catch (OperationCanceledException) { /* stopped by user */ }
            catch { scan.StatusText = $"{errorText}"; }
            finally
            {
                scan.FoundCount = found;
                scan.StatusText = found > 0 ? $"✓ {found} {foundText}" : $"✓ {doneText} ";
                scan.IsDone = true;
            }
        }

        private static async Task<OnvifDiscoveredDevice?> ProbeHostAsync(
            IPAddress ip, int connectTimeoutMs, CancellationToken ct)
        {
            List<int> open = await ProbeTcpPortsAsync(ip, ProbePorts, connectTimeoutMs, ct);
            if (open.Count == 0) return null;

            // 1) Unicast WS-Discovery — most cameras answer a probe sent straight to
            //    their IP even though the multicast one can never cross the VPN.
            OnvifDiscoveredDevice? dev = await UnicastWsProbeAsync(ip, 900, ct);

            // 2) ONVIF device service on the open HTTP ports.
            if (dev == null)
            {
                List<int> httpPorts = open.Where(p => p != 554).ToList();
                if (httpPorts.Count > 0)
                    dev = await ProbeOnvifDeviceServiceAsync(ip, httpPorts, ct);
            }

            // 3) P3000 HTTP API.
            if (dev == null && open.Contains(8080))
                dev = await P3000NetworkScanner.ProbeP3000Async(ip.ToString(), Math.Max(connectTimeoutMs, 500));

            // 4) Reachable host with camera-typical ports open, but no protocol matched.
            return dev ?? BuildGenericDevice(ip, open);
        }

        // ── TCP port probe (ping-free host detection; ICMP is often blocked over VPN) ──

        private static async Task<List<int>> ProbeTcpPortsAsync(
            IPAddress ip, int[] ports, int timeoutMs, CancellationToken ct)
        {
            var open = new System.Collections.Concurrent.ConcurrentBag<int>();
            var tasks = ports.Select(async port =>
            {
                try
                {
                    using var client = new TcpClient(AddressFamily.InterNetwork);
                    Task connect = client.ConnectAsync(ip, port);
                    Task done = await Task.WhenAny(connect, Task.Delay(timeoutMs, ct));
                    if (done == connect && connect.IsCompletedSuccessfully && client.Connected)
                        open.Add(port);
                    else if (done != connect)
                        _ = connect.ContinueWith(t => { _ = t.Exception; },
                                TaskContinuationOptions.OnlyOnFaulted);
                }
                catch { /* refused / unreachable */ }
            }).ToList();
            await Task.WhenAll(tasks);
            return open.OrderBy(p => p).ToList();
        }

        // ── Unicast WS-Discovery ──────────────────────────────────────────────

        private static async Task<OnvifDiscoveredDevice?> UnicastWsProbeAsync(
            IPAddress ip, int timeoutMs, CancellationToken ct)
        {
            UdpClient? udp = null;
            try
            {
                udp = new UdpClient(AddressFamily.InterNetwork);
                var target = new IPEndPoint(ip, 3702);
                foreach (string probeXml in OnvifDiscoveryService.BuildProbeMessages())
                {
                    byte[] buf = Encoding.UTF8.GetBytes(probeXml);
                    await udp.SendAsync(buf, buf.Length, target);
                }

                var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
                while (DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
                {
                    TimeSpan remaining = deadline - DateTime.UtcNow;
                    if (remaining <= TimeSpan.Zero) break;

                    Task<UdpReceiveResult> receiveTask = udp.ReceiveAsync();
                    Task completed = await Task.WhenAny(receiveTask, Task.Delay(remaining, ct));
                    if (completed != receiveTask)
                    {
                        _ = receiveTask.ContinueWith(t => { _ = t.Exception; },
                                TaskContinuationOptions.OnlyOnFaulted);
                        break;
                    }

                    UdpReceiveResult dgram;
                    try { dgram = await receiveTask; }
                    catch { break; }

                    string xml;
                    try { xml = Encoding.UTF8.GetString(dgram.Buffer); }
                    catch { continue; }

                    OnvifDiscoveredDevice? dev = OnvifDiscoveryService.ParseProbeMatches(xml).FirstOrDefault();
                    if (dev != null)
                    {
                        // The camera may advertise XAddrs on another of its interfaces —
                        // pin everything to the address we actually reached it on.
                        dev.DiscoveredVia = "WS-Discovery unicast (UDP 3702)";
                        dev.IPAddress    = ip.ToString();
                        dev.PrimaryXAddr = OnvifDiscoveryService.FixupHost(dev.PrimaryXAddr, dev.IPAddress);
                        dev.XAddrs       = dev.XAddrs
                            .Select(x => OnvifDiscoveryService.FixupHost(x, dev.IPAddress))
                            .Distinct()
                            .ToList();
                        dev.RefreshDisplayFields();
                        return dev;
                    }
                }
            }
            catch (OperationCanceledException) { /* stopped by user */ }
            catch { /* no unicast WS-Discovery on this host */ }
            finally
            {
                try { udp?.Close(); udp?.Dispose(); } catch { }
            }
            return null;
        }

        // ── ONVIF device-service HTTP probe ───────────────────────────────────

        private static async Task<OnvifDiscoveredDevice?> ProbeOnvifDeviceServiceAsync(
            IPAddress ip, IEnumerable<int> httpPorts, CancellationToken ct)
        {
            // GetSystemDateAndTime is answerable without credentials per the ONVIF spec,
            // so any SOAP reply (even a Fault) or an HTTP 401 marks an ONVIF endpoint.
            const string body =
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<s:Envelope xmlns:s=\"http://www.w3.org/2003/05/soap-envelope\"><s:Body>" +
                "<tds:GetSystemDateAndTime xmlns:tds=\"http://www.onvif.org/ver10/device/wsdl\"/>" +
                "</s:Body></s:Envelope>";

            foreach (int port in httpPorts)
            {
                if (ct.IsCancellationRequested) break;
                string url = port == 80
                    ? $"http://{ip}/onvif/device_service"
                    : $"http://{ip}:{port}/onvif/device_service";
                try
                {
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    cts.CancelAfter(2500);
                    using var content = new StringContent(body, Encoding.UTF8, "application/soap+xml");
                    using HttpResponseMessage resp = await _http.PostAsync(url, content, cts.Token);
                    string text = await resp.Content.ReadAsStringAsync(cts.Token);

                    bool looksOnvif =
                        resp.StatusCode == HttpStatusCode.Unauthorized ||
                        text.IndexOf(":Envelope", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        text.IndexOf("<Envelope", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!looksOnvif) continue;

                    var dev = new OnvifDiscoveredDevice
                    {
                        DeviceKind    = "ONVIF",
                        IPAddress     = ip.ToString(),
                        PrimaryXAddr  = url,
                        XAddrs        = new List<string> { url },
                        DiscoveredVia = $"ONVIF HTTP probe (TCP {port})"
                    };
                    dev.RefreshDisplayFields();
                    return dev;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
                catch { /* not an ONVIF endpoint on this port */ }
            }
            return null;
        }

        // ── Generic host fallback ─────────────────────────────────────────────

        private static OnvifDiscoveredDevice BuildGenericDevice(IPAddress ip, List<int> openPorts)
        {
            string ports = string.Join(", ", openPorts.Select(p => p switch
            {
                554  => "554 RTSP",
                80   => "80 HTTP",
                8080 => "8080 HTTP",
                _    => p.ToString()
            }));

            var dev = new OnvifDiscoveredDevice
            {
                DeviceKind    = "Network",
                IPAddress     = ip.ToString(),
                HardwareScope = "open: " + ports,
                DiscoveredVia = "TCP port scan (" + string.Join(", ", openPorts) + ")"
            };
            dev.RefreshDisplayFields();
            return dev;
        }
    }
}
