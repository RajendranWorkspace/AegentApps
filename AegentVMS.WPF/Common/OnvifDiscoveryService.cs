using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace AegentVMS.WPF.Common
{
    /// <summary>Thrown when an ONVIF endpoint rejects a request due to missing or invalid credentials.</summary>
    public class OnvifAuthenticationException : Exception
    {
        public OnvifAuthenticationException(string message) : base(message) { }
    }

    /// <summary>Per-network-adapter scan progress shown in the "Scanning:" chip strip.</summary>
    public class OnvifAdapterScan : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
       
        public string AdapterName { get; set; } = string.Empty;
        public string IPAddress   { get; set; } = string.Empty;
        public string _statusText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Scanning", UserSession.UserCaptions);

        //private string _statusText = Scanning;
        public string StatusText { get => _statusText; set { _statusText = value; OnPropertyChanged(); } }

        private bool _isDone;
        public bool IsDone { get => _isDone; set { _isDone = value; OnPropertyChanged(); } }

        public int FoundCount { get; set; }
    }

    /// <summary>A media profile with its resolved RTSP stream URI.</summary>
    public class OnvifStreamProfile
    {
        public string Name      { get; set; } = string.Empty;
        public string Token     { get; set; } = string.Empty;
        public string StreamUri { get; set; } = string.Empty;
        /// <summary>Video encoder resolution (0 when the profile did not report one).</summary>
        public int Width  { get; set; }
        public int Height { get; set; }
        /// <summary>"Profile000_MainStream  3840×2160" — used by profile dropdowns.</summary>
        public string Display => Width > 0 && Height > 0 ? $"{Name}  {Width}×{Height}" : Name;
        /// <summary>The app's ComboBox style renders the selected item via ToString() —
        /// without this override the selection box shows the type name.</summary>
        public override string ToString() => Display;
    }

    /// <summary>A PTZ preset position stored on the camera.</summary>
    public class OnvifPtzPreset
    {
        public string Token { get; set; } = string.Empty;
        public string Name  { get; set; } = string.Empty;
        public override string ToString() => string.IsNullOrWhiteSpace(Name) ? Token : Name;
    }

    /// <summary>An ONVIF device found via WS-Discovery, enriched by SOAP device-service calls.</summary>
    public class OnvifDiscoveredDevice : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        // ── Origin ────────────────────────────────────────────────────────────
        /// <summary>ONVIF | P3000 | Network — which scanner found this device.</summary>
        public string DeviceKind   { get; set; } = "ONVIF";
        /// <summary>P3000 device id parsed from the model (e.g. "LF0134").</summary>
        public string DeviceID     { get; set; } = string.Empty;
        /// <summary>User currently logged on the P3000 device, if any.</summary>
        public string UserOnDevice { get; set; } = string.Empty;
        /// <summary>Method + transport that found this device, e.g.
        /// "WS-Discovery multicast (UDP 3702)" or "ONVIF HTTP probe (TCP 8000)".
        /// Note: the ONVIF service URL itself is always SOAP-over-HTTP (TCP);
        /// UDP only ever appears in the discovery probe, never in the service URI.</summary>
        public string DiscoveredVia { get; set; } = string.Empty;

        // ── From WS-Discovery probe match ─────────────────────────────────────
        public string       IPAddress     { get; set; } = string.Empty;
        public string       EndpointUuid  { get; set; } = string.Empty;
        public List<string> XAddrs        { get; set; } = new();
        public string       PrimaryXAddr  { get; set; } = string.Empty;
        public string       ScopeName     { get; set; } = string.Empty;
        public string       HardwareScope { get; set; } = string.Empty;
        public string       Location      { get; set; } = string.Empty;
        public List<string> OnvifProfiles { get; set; } = new();   // Profile scopes (Streaming, T…)
        public string       RawScopes     { get; set; } = string.Empty;

        // ── From GetDeviceInformation ─────────────────────────────────────────
        public string Manufacturer { get; set; } = string.Empty;
        public string Model        { get; set; } = string.Empty;
        public string Firmware     { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string HardwareId   { get; set; } = string.Empty;
        /// <summary>MAC address from ONVIF GetNetworkInterfaces, or ARP fallback for local devices.</summary>
        public string MacAddress   { get; set; } = string.Empty;

        // ── From GetCapabilities ──────────────────────────────────────────────
        public bool   HasMedia     { get; set; }
        public bool   HasPtz       { get; set; }
        public bool   HasImaging   { get; set; }
        public bool   HasAnalytics { get; set; }
        public bool   HasEvents    { get; set; }
        public string MediaXAddr   { get; set; } = string.Empty;
        /// <summary>PTZ service endpoint from GetCapabilities (empty when the device has no PTZ).</summary>
        public string PtzXAddr     { get; set; } = string.Empty;

        // ── Stream profiles (filled by "Get Streams") ─────────────────────────
        public List<OnvifStreamProfile> Profiles { get; } = new();

        public bool DetailsLoaded { get; set; }

        private string _status = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Discovered", UserSession.UserCaptions);
        /// <summary>Discovered | Connected | Auth Required | Error</summary>
        public string Status
        {
            get => _status;
            set { if (_status != value) { _status = value; OnPropertyChanged(); } }
        }

        private string _displayName = string.Empty;
        public string DisplayName
        {
            get => _displayName;
            set { if (_displayName != value) { _displayName = value; OnPropertyChanged(); } }
        }

        private string _subTitle = string.Empty;
        public string SubTitle
        {
            get => _subTitle;
            set { if (_subTitle != value) { _subTitle = value; OnPropertyChanged(); } }
        }

        public void RefreshDisplayFields()
        {
            string name = !string.IsNullOrWhiteSpace(ScopeName) ? ScopeName
                        : !string.IsNullOrWhiteSpace(Model)     ? $"{Manufacturer} {Model}".Trim()
                        : $"Device @ {IPAddress}";
            DisplayName = name;
            SubTitle = string.IsNullOrWhiteSpace(HardwareScope)
                ? IPAddress
                : $"{IPAddress} ({HardwareScope})";
        }
    }

    /// <summary>
    /// ONVIF device discovery (WS-Discovery multicast probe, per IPv4 adapter) plus the
    /// SOAP calls needed to inspect a device: GetDeviceInformation, GetCapabilities,
    /// GetProfiles and GetStreamUri. Supports WS-UsernameToken (PasswordDigest) auth.
    /// </summary>
    public class OnvifDiscoveryService
    {
        private const string MulticastAddress = "239.255.255.250";
        private const int    MulticastPort    = 3702;

        private static readonly HttpClient _http = new HttpClient
        {
            Timeout = System.Threading.Timeout.InfiniteTimeSpan
        };

        // ── WS-Discovery ──────────────────────────────────────────────────────

        /// <summary>All operational IPv4 unicast addresses, one entry per adapter.</summary>
        public static List<(string Name, IPAddress Address, NetworkInterfaceType Type)> GetIPv4Adapters()
        {
            var result = new List<(string, IPAddress, NetworkInterfaceType)>();
            try
            {
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        if (IPAddress.IsLoopback(ua.Address)) continue;
                        result.Add((ni.Name, ua.Address, ni.NetworkInterfaceType));
                    }
                }
            }
            catch { /* no adapters — caller handles empty list */ }
            return result;
        }

        /// <summary>
        /// Translates the raw OS adapter name (e.g. "Ethernet 2", "Wi-Fi") into the
        /// user's selected language for the "Scanning:" chip strip — mirrors how
        /// P3000NetworkScanner builds its "Subnet scan" chip label from a caption
        /// rather than a hardcoded string. Only the adapter-type word is translated;
        /// any trailing instance number Windows appends (the " 2" in "Ethernet 2")
        /// is preserved so multiple adapters of the same type stay distinguishable.
        /// Unknown adapter types (PPP, generic tunnels not already filtered out, etc.)
        /// keep the raw OS name untouched.
        /// </summary>
        private static string BuildAdapterDisplayName(string rawName, NetworkInterfaceType type)
        {
            string captionKey = type switch
            {
                NetworkInterfaceType.Wireless80211 => "WiFi",
                NetworkInterfaceType.Ethernet
                    or NetworkInterfaceType.Ethernet3Megabit
                    or NetworkInterfaceType.FastEthernetT
                    or NetworkInterfaceType.FastEthernetFx
                    or NetworkInterfaceType.GigabitEthernet => "Ethernet",
                _ => string.Empty
            };
            if (captionKey.Length == 0) return rawName;

            string fallback = captionKey == "WiFi" ? "Wi-Fi" : "Ethernet";
            string translated = ClsCommon.LoadDropDownDefaultValue(
                "DeviceDiscovery", 38, captionKey, UserSession.UserCaptions);
            if (string.IsNullOrWhiteSpace(translated)) translated = fallback;

            // Preserve a trailing " N" instance suffix from the raw OS name, if any.
            int i = rawName.Length;
            while (i > 0 && char.IsDigit(rawName[i - 1])) i--;
            if (i > 0 && i < rawName.Length && rawName[i - 1] == ' ')
            {
                string suffix = rawName.Substring(i - 1); // " 2"
                return translated + suffix;
            }
            return translated;
        }

        /// <summary>
        /// Sends a WS-Discovery probe from every IPv4 adapter and reports devices as they answer.
        /// Callbacks are invoked from background threads — marshal to the UI thread in the caller.
        /// </summary>
        public async Task DiscoverAsync(
            int timeoutMs,
            Action<OnvifAdapterScan>       adapterStarted,
            Action<OnvifDiscoveredDevice>  deviceFound,
            CancellationToken              ct)
        {
            var adapters = GetIPv4Adapters();
            if (adapters.Count == 0) return;

            var seen = new ConcurrentDictionary<string, byte>();
            var tasks = adapters
                .Select(a => ProbeAdapterAsync(a.Name, a.Type, a.Address, timeoutMs, adapterStarted, deviceFound, seen, ct))
                .ToList();
            await Task.WhenAll(tasks);
        }

        private static async Task ProbeAdapterAsync(
            string name, NetworkInterfaceType type, IPAddress localIp, int timeoutMs,
            Action<OnvifAdapterScan> adapterStarted,
            Action<OnvifDiscoveredDevice> deviceFound,
            ConcurrentDictionary<string, byte> seenGlobal,
            CancellationToken ct)
        {
            var scan = new OnvifAdapterScan { AdapterName = BuildAdapterDisplayName(name, type), IPAddress = localIp.ToString() };
            adapterStarted(scan);

            int foundOnAdapter = 0;
            UdpClient? udp = null;
            string multicast = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Multicast", UserSession.UserCaptions);
            string foundText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Found", UserSession.UserCaptions);
            string doneText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Done", UserSession.UserCaptions);
            string errorText = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Error", UserSession.UserCaptions);

            try
            {
                udp = new UdpClient(new IPEndPoint(localIp, 0));
                udp.Client.ReceiveBufferSize = 1 << 16;
                try
                {
                    udp.Client.SetSocketOption(SocketOptionLevel.IP,
                        SocketOptionName.MulticastInterface, localIp.GetAddressBytes());
                    udp.Client.SetSocketOption(SocketOptionLevel.IP,
                        SocketOptionName.MulticastTimeToLive, 4);
                }
                catch { /* best effort — bind alone is usually enough */ }

                var target = new IPEndPoint(IPAddress.Parse(MulticastAddress), MulticastPort);

                // Send every probe variant (NetworkVideoTransmitter, Device, untyped) —
                // devices differ in which Types they answer — and resend once after
                // 300 ms because UDP multicast is lossy.
                foreach (string probeXml in BuildProbeMessages())
                {
                    byte[] buf = Encoding.UTF8.GetBytes(probeXml);
                    await udp.SendAsync(buf, buf.Length, target);
                }
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await Task.Delay(300, ct);
                        foreach (string probeXml in BuildProbeMessages())
                        {
                            byte[] buf = Encoding.UTF8.GetBytes(probeXml);
                            await udp.SendAsync(buf, buf.Length, target);
                        }
                    }
                    catch { /* socket may already be closed */ }
                }, CancellationToken.None);
              
                var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
                while (DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
                {
                    TimeSpan remaining = deadline - DateTime.UtcNow;
                    if (remaining <= TimeSpan.Zero) break;

                    Task<UdpReceiveResult> receiveTask = udp.ReceiveAsync();
                    Task completed = await Task.WhenAny(receiveTask, Task.Delay(remaining, ct));
                    if (completed != receiveTask)
                    {
                        // Timed out or cancelled — observe the abandoned receive so its
                        // ObjectDisposedException (raised when we close the socket below)
                        // never surfaces as an unobserved task exception.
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
                foreach (var dev in ParseProbeMatches(xml))
                    {
                        dev.DiscoveredVia = $"{multicast} (UDP {MulticastPort})";
                        string key = !string.IsNullOrEmpty(dev.EndpointUuid) ? dev.EndpointUuid : dev.PrimaryXAddr;
                        if (string.IsNullOrEmpty(key)) continue;

                        foundOnAdapter++;
                        scan.StatusText = $"{foundOnAdapter} {foundText}…";

                        if (seenGlobal.TryAdd(key, 1))
                            deviceFound(dev);
                    }
                }
            }
            catch (OperationCanceledException) { /* stopped by user */ }
            catch { scan.StatusText = errorText; }
            finally
            {
                try { udp?.Close(); udp?.Dispose(); } catch { }
                scan.FoundCount = foundOnAdapter;
                scan.StatusText = foundOnAdapter > 0 ? $"✓ {foundOnAdapter} {foundText}" : $"✓ {doneText}";
                scan.IsDone = true;
            }
        }

        internal static IEnumerable<string> BuildProbeMessages()
        {
            // ONVIF cameras (Profile S)
            yield return BuildProbeMessage("<d:Types>dn:NetworkVideoTransmitter</d:Types>");
            // ONVIF devices that only answer the generic Device type
            yield return BuildProbeMessage(
                "<d:Types xmlns:tds=\"http://www.onvif.org/ver10/device/wsdl\">tds:Device</d:Types>");
            // Untyped probe — matches any WS-Discovery-capable target
            yield return BuildProbeMessage(string.Empty);
        }

        private static string BuildProbeMessage(string typesXml)
        {
            string messageId = "urn:uuid:" + Guid.NewGuid().ToString();
            return
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                "<e:Envelope xmlns:e=\"http://www.w3.org/2003/05/soap-envelope\" " +
                            "xmlns:w=\"http://schemas.xmlsoap.org/ws/2004/08/addressing\" " +
                            "xmlns:d=\"http://schemas.xmlsoap.org/ws/2005/04/discovery\" " +
                            "xmlns:dn=\"http://www.onvif.org/ver10/network/wsdl\">" +
                "<e:Header>" +
                $"<w:MessageID>{messageId}</w:MessageID>" +
                "<w:To e:mustUnderstand=\"true\">urn:schemas-xmlsoap-org:ws:2005:04:discovery</w:To>" +
                "<w:Action e:mustUnderstand=\"true\">http://schemas.xmlsoap.org/ws/2005/04/discovery/Probe</w:Action>" +
                "</e:Header>" +
                "<e:Body><d:Probe>" + typesXml + "</d:Probe></e:Body>" +
                "</e:Envelope>";
        }

        internal static IEnumerable<OnvifDiscoveredDevice> ParseProbeMatches(string xml)
        {
            var devices = new List<OnvifDiscoveredDevice>();
            XDocument doc;
            try { doc = XDocument.Parse(xml); }
            catch { return devices; }

            foreach (var pm in doc.Descendants().Where(e => e.Name.LocalName == "ProbeMatch"))
            {
                try
                {
                    string xaddrs = pm.Descendants().FirstOrDefault(e => e.Name.LocalName == "XAddrs")?.Value ?? string.Empty;
                    string scopes = pm.Descendants().FirstOrDefault(e => e.Name.LocalName == "Scopes")?.Value ?? string.Empty;
                    string uuid   = pm.Descendants().FirstOrDefault(e => e.Name.LocalName == "Address")?.Value ?? string.Empty;

                    var addrList = xaddrs
                        .Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                        .Distinct()
                        .ToList();
                    if (addrList.Count == 0) continue;

                    var dev = new OnvifDiscoveredDevice
                    {
                        XAddrs       = addrList,
                        PrimaryXAddr = addrList[0],
                        EndpointUuid = uuid.Trim(),
                        RawScopes    = scopes
                    };
                    try { dev.IPAddress = new Uri(addrList[0]).Host; } catch { dev.IPAddress = addrList[0]; }

                    ParseScopes(scopes, dev);
                    dev.RefreshDisplayFields();
                    devices.Add(dev);
                }
                catch { /* skip malformed match */ }
            }
            return devices;
        }

        private static void ParseScopes(string scopes, OnvifDiscoveredDevice dev)
        {
            const string prefix = "onvif://www.onvif.org/";
            foreach (string token in scopes.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (!token.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                string rest = token.Substring(prefix.Length);
                int idx = rest.IndexOf('/');
                if (idx <= 0) continue;

                string key   = rest.Substring(0, idx);
                string value;
                try { value = Uri.UnescapeDataString(rest.Substring(idx + 1)); }
                catch { value = rest.Substring(idx + 1); }
                value = value.Replace('/', ' ').Trim();

                switch (key.ToLowerInvariant())
                {
                    case "name":     dev.ScopeName     = value; break;
                    case "hardware": dev.HardwareScope = value; break;
                    case "location": dev.Location      = value; break;
                    case "profile":
                        if (!dev.OnvifProfiles.Contains(value)) dev.OnvifProfiles.Add(value);
                        break;
                }
            }
        }

        // ── ONVIF SOAP: device information + capabilities ─────────────────────

        /// <summary>
        /// Queries GetDeviceInformation and GetCapabilities on the device service.
        /// Throws <see cref="OnvifAuthenticationException"/> when credentials are required.
        /// </summary>
        public static async Task LoadDeviceDetailsAsync(
            OnvifDiscoveredDevice dev, string? user, string? password, int timeoutMs)
        {
            if (string.IsNullOrWhiteSpace(dev.PrimaryXAddr))
                throw new Exception("Device has no service address (XAddr).");

            OnvifAuthenticationException? authError = null;

            // GetDeviceInformation — often requires credentials.
            try
            {
                var doc = await SendSoapAsync(dev.PrimaryXAddr,
                    "<tds:GetDeviceInformation xmlns:tds=\"http://www.onvif.org/ver10/device/wsdl\"/>",
                    user, password, timeoutMs);

                dev.Manufacturer = FirstValue(doc, "Manufacturer");
                dev.Model        = FirstValue(doc, "Model");
                dev.Firmware     = FirstValue(doc, "FirmwareVersion");
                dev.SerialNumber = FirstValue(doc, "SerialNumber");
                dev.HardwareId   = FirstValue(doc, "HardwareId");
            }
            catch (OnvifAuthenticationException ex) { authError = ex; }

            // GetCapabilities — usually answerable anonymously (pre-auth per ONVIF spec).
            try
            {
                var doc = await SendSoapAsync(dev.PrimaryXAddr,
                    "<tds:GetCapabilities xmlns:tds=\"http://www.onvif.org/ver10/device/wsdl\">" +
                    "<tds:Category>All</tds:Category></tds:GetCapabilities>",
                    user, password, timeoutMs);

                var caps = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Capabilities");
                if (caps != null)
                {
                    string XAddrOf(string category)
                        => caps.Elements().FirstOrDefault(e => e.Name.LocalName == category)?
                               .Elements().FirstOrDefault(e => e.Name.LocalName == "XAddr")?.Value ?? string.Empty;

                    string media = XAddrOf("Media");
                    string ptz   = XAddrOf("PTZ");
                    dev.HasMedia     = !string.IsNullOrEmpty(media);
                    dev.HasPtz       = !string.IsNullOrEmpty(ptz);
                    dev.HasImaging   = !string.IsNullOrEmpty(XAddrOf("Imaging"));
                    dev.HasAnalytics = !string.IsNullOrEmpty(XAddrOf("Analytics"));
                    dev.HasEvents    = !string.IsNullOrEmpty(XAddrOf("Events"));
                    dev.MediaXAddr   = FixupHost(media, dev.IPAddress);
                    dev.PtzXAddr     = FixupHost(ptz,   dev.IPAddress);
                }
            }
            catch (OnvifAuthenticationException ex) { authError ??= ex; }

            // GetNetworkInterfaces — MAC address (often needs credentials; best-effort,
            // the UI falls back to an ARP lookup for devices on the local subnet).
            try
            {
                var doc = await SendSoapAsync(dev.PrimaryXAddr,
                    "<tds:GetNetworkInterfaces xmlns:tds=\"http://www.onvif.org/ver10/device/wsdl\"/>",
                    user, password, timeoutMs);
                string mac = FirstValue(doc, "HwAddress").Trim();
                if (mac.Length > 0)
                    dev.MacAddress = mac.Replace('-', ':').ToUpperInvariant();
            }
            catch { /* keep whatever we have */ }

            if (authError != null) throw authError;

            dev.DetailsLoaded = true;
            dev.RefreshDisplayFields();
        }

        // ── ONVIF direct-host probe (no WS-Discovery) ─────────────────────────
        // Used by Device Registration to detect PTZ support for a camera that is
        // identified only by its RTSP host/IP, and by the Live View PTZ panel to
        // (re)connect to a registered camera.

        /// <summary>Device-service ports tried, in order, when probing a host directly.
        /// 80 is the ONVIF default; 8000/8080 cover the common vendor alternatives.</summary>
        private static readonly int[] OnvifProbePorts = { 80, 8000, 8080 };

        /// <summary>
        /// Builds an <see cref="OnvifDiscoveredDevice"/> for a camera reached directly by
        /// host/IP and loads its details (GetDeviceInformation / GetCapabilities), trying
        /// the standard ONVIF device-service ports in turn. Returns null when the host
        /// does not answer as an ONVIF device on any probed port. A device is still
        /// returned when only the credential-protected calls failed (wrong password),
        /// because GetCapabilities — and therefore PTZ detection — is pre-auth per the
        /// ONVIF spec.
        /// </summary>
        public static async Task<OnvifDiscoveredDevice?> ProbeOnvifHostAsync(
            string host, string? user, string? password, int timeoutMsPerPort = 5000)
        {
            if (string.IsNullOrWhiteSpace(host)) return null;
            host = host.Trim();

            foreach (int port in OnvifProbePorts)
            {
                string xaddr = port == 80
                    ? $"http://{host}/onvif/device_service"
                    : $"http://{host}:{port}/onvif/device_service";

                var dev = new OnvifDiscoveredDevice
                {
                    IPAddress     = host,
                    PrimaryXAddr  = xaddr,
                    DiscoveredVia = $"Direct ONVIF probe (TCP {port})"
                };
                dev.XAddrs.Add(xaddr);

                try
                {
                    await LoadDeviceDetailsAsync(dev, user, password, timeoutMsPerPort);
                    return dev;
                }
                catch (OnvifAuthenticationException)
                {
                    // The ONVIF service answered but rejected the credentials for the
                    // protected calls. GetCapabilities is answerable anonymously, so
                    // HasPtz/PtzXAddr are already filled — the device is usable.
                    return dev;
                }
                catch
                {
                    // Not reachable on this port — try the next one.
                }
            }
            return null;
        }

        /// <summary>
        /// Detects whether the camera at <paramref name="host"/> supports PTZ, via ONVIF
        /// GetCapabilities. Returns null when the device could not be reached as an ONVIF
        /// device at all (unknown), true/false when the capability answer was obtained.
        /// </summary>
        public static async Task<bool?> DetectPtzSupportAsync(
            string host, string? user, string? password, int timeoutMsPerPort = 5000)
        {
            var dev = await ProbeOnvifHostAsync(host, user, password, timeoutMsPerPort);
            return dev?.HasPtz;
        }

        // ── ONVIF SOAP: media profiles + stream URIs ──────────────────────────

        /// <summary>
        /// Queries GetProfiles then GetStreamUri (RTSP / RTP-Unicast) for each profile.
        /// Requires <see cref="OnvifDiscoveredDevice.MediaXAddr"/> — call LoadDeviceDetailsAsync first.
        /// </summary>
        public static async Task<List<OnvifStreamProfile>> LoadStreamProfilesAsync(
            OnvifDiscoveredDevice dev, string? user, string? password, int timeoutMs)
        {
            string mediaXAddr = !string.IsNullOrWhiteSpace(dev.MediaXAddr) ? dev.MediaXAddr : dev.PrimaryXAddr;
            var results = new List<OnvifStreamProfile>();

            var doc = await SendSoapAsync(mediaXAddr,
                "<trt:GetProfiles xmlns:trt=\"http://www.onvif.org/ver10/media/wsdl\"/>",
                user, password, timeoutMs);

            var profiles = doc.Descendants()
                              .Where(e => e.Name.LocalName == "Profiles" && e.Attribute("token") != null)
                              .ToList();

            foreach (var p in profiles)
            {
                string token = p.Attribute("token")?.Value ?? string.Empty;
                if (string.IsNullOrEmpty(token)) continue;
                string pname = p.Elements().FirstOrDefault(e => e.Name.LocalName == "Name")?.Value ?? token;

                var profile = new OnvifStreamProfile { Name = pname, Token = token };

                // Video encoder resolution (shown next to the profile name in dropdowns)
                var res = p.Descendants().FirstOrDefault(e => e.Name.LocalName == "Resolution");
                if (res != null)
                {
                    if (int.TryParse(res.Elements().FirstOrDefault(e => e.Name.LocalName == "Width")?.Value,  out int w)) profile.Width  = w;
                    if (int.TryParse(res.Elements().FirstOrDefault(e => e.Name.LocalName == "Height")?.Value, out int h)) profile.Height = h;
                }

                try
                {
                    var uriDoc = await SendSoapAsync(mediaXAddr,
                        "<trt:GetStreamUri xmlns:trt=\"http://www.onvif.org/ver10/media/wsdl\">" +
                        "<trt:StreamSetup>" +
                        "<tt:Stream xmlns:tt=\"http://www.onvif.org/ver10/schema\">RTP-Unicast</tt:Stream>" +
                        "<tt:Transport xmlns:tt=\"http://www.onvif.org/ver10/schema\"><tt:Protocol>RTSP</tt:Protocol></tt:Transport>" +
                        "</trt:StreamSetup>" +
                        $"<trt:ProfileToken>{System.Security.SecurityElement.Escape(token)}</trt:ProfileToken>" +
                        "</trt:GetStreamUri>",
                        user, password, timeoutMs);

                    profile.StreamUri = uriDoc.Descendants()
                        .FirstOrDefault(e => e.Name.LocalName == "Uri")?.Value ?? string.Empty;
                }
                catch (OnvifAuthenticationException) { throw; }
                catch { profile.StreamUri = string.Empty; }

                results.Add(profile);
            }
            return results;
        }

        // ── ONVIF SOAP: PTZ (ver20) ───────────────────────────────────────────

        private const string PtzNs = "http://www.onvif.org/ver20/ptz/wsdl";
        private const string TtNs  = "http://www.onvif.org/ver10/schema";

        private static string PtzEndpoint(OnvifDiscoveredDevice dev)
            => !string.IsNullOrWhiteSpace(dev.PtzXAddr) ? dev.PtzXAddr : dev.PrimaryXAddr;

        private static string Esc(string s) => System.Security.SecurityElement.Escape(s) ?? string.Empty;

        /// <summary>Starts a continuous PTZ move. Speeds are −1.0 … +1.0
        /// (x: pan right positive, y: tilt up positive, zoom: in positive).
        /// Call <see cref="PtzStopAsync"/> to stop.</summary>
        public static Task PtzContinuousMoveAsync(OnvifDiscoveredDevice dev, string profileToken,
            string? user, string? password, double panSpeed, double tiltSpeed, double zoomSpeed,
            int timeoutMs = 5000)
        {
            static string F(double v) => Math.Clamp(v, -1.0, 1.0).ToString("0.###", CultureInfo.InvariantCulture);
            string body =
                $"<tptz:ContinuousMove xmlns:tptz=\"{PtzNs}\">" +
                $"<tptz:ProfileToken>{Esc(profileToken)}</tptz:ProfileToken>" +
                "<tptz:Velocity>" +
                $"<tt:PanTilt x=\"{F(panSpeed)}\" y=\"{F(tiltSpeed)}\" xmlns:tt=\"{TtNs}\"/>" +
                $"<tt:Zoom x=\"{F(zoomSpeed)}\" xmlns:tt=\"{TtNs}\"/>" +
                "</tptz:Velocity></tptz:ContinuousMove>";
            return SendSoapAsync(PtzEndpoint(dev), body, user, password, timeoutMs);
        }

        /// <summary>Stops any in-progress pan/tilt and zoom movement.</summary>
        public static Task PtzStopAsync(OnvifDiscoveredDevice dev, string profileToken,
            string? user, string? password, int timeoutMs = 5000)
        {
            string body =
                $"<tptz:Stop xmlns:tptz=\"{PtzNs}\">" +
                $"<tptz:ProfileToken>{Esc(profileToken)}</tptz:ProfileToken>" +
                "<tptz:PanTilt>true</tptz:PanTilt><tptz:Zoom>true</tptz:Zoom></tptz:Stop>";
            return SendSoapAsync(PtzEndpoint(dev), body, user, password, timeoutMs);
        }

        /// <summary>Reads the PTZ presets stored on the camera for this profile.</summary>
        public static async Task<List<OnvifPtzPreset>> PtzGetPresetsAsync(OnvifDiscoveredDevice dev,
            string profileToken, string? user, string? password, int timeoutMs = 8000)
        {
            string body =
                $"<tptz:GetPresets xmlns:tptz=\"{PtzNs}\">" +
                $"<tptz:ProfileToken>{Esc(profileToken)}</tptz:ProfileToken></tptz:GetPresets>";
            var doc = await SendSoapAsync(PtzEndpoint(dev), body, user, password, timeoutMs);

            var list = new List<OnvifPtzPreset>();
            foreach (var p in doc.Descendants().Where(e => e.Name.LocalName == "Preset"))
            {
                string token = p.Attribute("token")?.Value ?? string.Empty;
                if (string.IsNullOrEmpty(token)) continue;
                string name = p.Elements().FirstOrDefault(e => e.Name.LocalName == "Name")?.Value ?? token;
                list.Add(new OnvifPtzPreset { Token = token, Name = name });
            }
            return list;
        }

        /// <summary>Moves the camera to a stored preset.</summary>
        public static Task PtzGotoPresetAsync(OnvifDiscoveredDevice dev, string profileToken,
            string presetToken, string? user, string? password, int timeoutMs = 8000)
        {
            string body =
                $"<tptz:GotoPreset xmlns:tptz=\"{PtzNs}\">" +
                $"<tptz:ProfileToken>{Esc(profileToken)}</tptz:ProfileToken>" +
                $"<tptz:PresetToken>{Esc(presetToken)}</tptz:PresetToken></tptz:GotoPreset>";
            return SendSoapAsync(PtzEndpoint(dev), body, user, password, timeoutMs);
        }

        /// <summary>Saves the current position as a named preset; returns the new preset token.</summary>
        public static async Task<string> PtzSetPresetAsync(OnvifDiscoveredDevice dev, string profileToken,
            string presetName, string? user, string? password, int timeoutMs = 8000)
        {
            string body =
                $"<tptz:SetPreset xmlns:tptz=\"{PtzNs}\">" +
                $"<tptz:ProfileToken>{Esc(profileToken)}</tptz:ProfileToken>" +
                $"<tptz:PresetName>{Esc(presetName)}</tptz:PresetName></tptz:SetPreset>";
            var doc = await SendSoapAsync(PtzEndpoint(dev), body, user, password, timeoutMs);
            return doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "PresetToken")?.Value ?? string.Empty;
        }

        // ── SOAP plumbing ─────────────────────────────────────────────────────

        private static async Task<XDocument> SendSoapAsync(
            string endpoint, string body, string? user, string? password, int timeoutMs)
        {
            string envelope = BuildEnvelope(body, user, password);
            using var cts = new CancellationTokenSource(timeoutMs);

            using var content = new StringContent(envelope, Encoding.UTF8, "application/soap+xml");
            HttpResponseMessage resp;
            try
            {
                resp = await _http.PostAsync(endpoint, content, cts.Token);
            }
            catch (TaskCanceledException)
            {
                throw new Exception($"Request to {endpoint} timed out.");
            }

            string text;
            using (resp)
            {
                text = await resp.Content.ReadAsStringAsync(cts.Token);

                if (resp.StatusCode == HttpStatusCode.Unauthorized ||
                    resp.StatusCode == HttpStatusCode.Forbidden)
                    throw new OnvifAuthenticationException("The device requires valid ONVIF credentials.");

                if (string.IsNullOrWhiteSpace(text))
                    throw new Exception($"Empty response from {endpoint} (HTTP {(int)resp.StatusCode}).");
            }

            XDocument doc;
            try { doc = XDocument.Parse(text); }
            catch { throw new Exception($"Invalid SOAP response from {endpoint}."); }

            var fault = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "Fault");
            if (fault != null)
            {
                string faultText = fault.Value ?? string.Empty;
                if (faultText.IndexOf("NotAuthorized", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    faultText.IndexOf("Unauthorized",  StringComparison.OrdinalIgnoreCase) >= 0 ||
                    faultText.IndexOf("Authority failure", StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new OnvifAuthenticationException("The device requires valid ONVIF credentials.");

                string reason = fault.Descendants().FirstOrDefault(e => e.Name.LocalName == "Text")?.Value
                                ?? fault.Descendants().FirstOrDefault(e => e.Name.LocalName == "Reason")?.Value
                                ?? "SOAP fault";
                throw new Exception("Device returned a fault: " + reason.Trim());
            }
            return doc;
        }

        private static string BuildEnvelope(string body, string? user, string? password)
        {
            string header = string.Empty;
            if (!string.IsNullOrEmpty(user))
            {
                byte[] nonceBytes = new byte[16];
                RandomNumberGenerator.Fill(nonceBytes);
                string created = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

                byte[] createdBytes = Encoding.UTF8.GetBytes(created);
                byte[] pwdBytes     = Encoding.UTF8.GetBytes(password ?? string.Empty);
                byte[] concat       = new byte[nonceBytes.Length + createdBytes.Length + pwdBytes.Length];
                Buffer.BlockCopy(nonceBytes,   0, concat, 0, nonceBytes.Length);
                Buffer.BlockCopy(createdBytes, 0, concat, nonceBytes.Length, createdBytes.Length);
                Buffer.BlockCopy(pwdBytes,     0, concat, nonceBytes.Length + createdBytes.Length, pwdBytes.Length);

                string digest;
                using (var sha1 = SHA1.Create())
                    digest = Convert.ToBase64String(sha1.ComputeHash(concat));
                string nonce = Convert.ToBase64String(nonceBytes);
                string safeUser = System.Security.SecurityElement.Escape(user) ?? string.Empty;

                header =
                    "<s:Header>" +
                    "<wsse:Security s:mustUnderstand=\"true\" " +
                    "xmlns:wsse=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-secext-1.0.xsd\" " +
                    "xmlns:wsu=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-wssecurity-utility-1.0.xsd\">" +
                    "<wsse:UsernameToken>" +
                    $"<wsse:Username>{safeUser}</wsse:Username>" +
                    "<wsse:Password Type=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-username-token-profile-1.0#PasswordDigest\">" +
                    digest + "</wsse:Password>" +
                    "<wsse:Nonce EncodingType=\"http://docs.oasis-open.org/wss/2004/01/oasis-200401-wss-soap-message-security-1.0#Base64Binary\">" +
                    nonce + "</wsse:Nonce>" +
                    $"<wsu:Created>{created}</wsu:Created>" +
                    "</wsse:UsernameToken></wsse:Security></s:Header>";
            }

            return "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" +
                   "<s:Envelope xmlns:s=\"http://www.w3.org/2003/05/soap-envelope\">" +
                   header +
                   "<s:Body>" + body + "</s:Body></s:Envelope>";
        }

        private static string FirstValue(XDocument doc, string localName)
            => doc.Descendants().FirstOrDefault(e => e.Name.LocalName == localName)?.Value?.Trim() ?? string.Empty;

        // ── ARP-based MAC lookup (local subnet only) ──────────────────────────

        [System.Runtime.InteropServices.DllImport("iphlpapi.dll", ExactSpelling = true)]
        private static extern int SendARP(uint destIp, uint srcIp, byte[] macAddr, ref uint macAddrLen);

        /// <summary>Resolves a device's MAC via ARP. Works only for IPv4 hosts on a
        /// directly attached subnet — returns empty for routed/VPN addresses.</summary>
        public static string TryGetMacFromArp(string ip)
        {
            try
            {
                if (!IPAddress.TryParse(ip, out var addr) ||
                    addr.AddressFamily != AddressFamily.InterNetwork)
                    return string.Empty;

                uint dest = BitConverter.ToUInt32(addr.GetAddressBytes(), 0);
                byte[] mac = new byte[6];
                uint len = 6;
                if (SendARP(dest, 0, mac, ref len) != 0 || len == 0)
                    return string.Empty;

                return string.Join(":", mac.Take((int)len).Select(x => x.ToString("X2")));
            }
            catch { return string.Empty; }
        }

        /// <summary>
        /// Some cameras report service XAddrs with a stale/internal host — swap in the
        /// address the device actually answered discovery from, keeping port and path.
        /// </summary>
        internal static string FixupHost(string xaddr, string discoveredHost)
        {
            if (string.IsNullOrWhiteSpace(xaddr) || string.IsNullOrWhiteSpace(discoveredHost)) return xaddr;
            try
            {
                var b = new UriBuilder(xaddr);
                if (!string.Equals(b.Host, discoveredHost, StringComparison.OrdinalIgnoreCase))
                    b.Host = discoveredHost;
                return b.Uri.ToString();
            }
            catch { return xaddr; }
        }
    }
}
