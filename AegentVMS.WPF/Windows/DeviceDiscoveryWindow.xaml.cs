using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;

namespace AegentVMS.WPF.Windows
{
    /// <summary>
    /// The device the user picked in the discovery popup, handed back to
    /// <see cref="AegentVMS.WPF.Views.DeviceRegistrationView"/> to pre-fill the form.
    /// </summary>
    public class DeviceDiscoveryResult
    {
        public string DeviceID { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string IPAddress { get; set; } = string.Empty;
        public string RtspUri { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        /// <summary>"UDP" when the device answered a UDP discovery probe, otherwise "TCP".
        /// Pre-selects the Transport Protocol dropdown on the registration form.</summary>
        public string TransportProtocol { get; set; } = "TCP";
        /// <summary>WS-Discovery endpoint UUID (without the urn:uuid: prefix).</summary>
        public string Uuid { get; set; } = string.Empty;
        /// <summary>MAC from GetNetworkInterfaces or ARP (empty when unresolvable).</summary>
        public string MacAddress { get; set; } = string.Empty;
        /// <summary>True when ONVIF GetCapabilities reported a PTZ service for the device.
        /// Saved as &lt;PTZ&gt; in the LiveDetails XML by Device Registration.</summary>
        public bool HasPtz { get; set; }
        /// <summary>True when the device answered discovery as an ONVIF device
        /// (WS-Discovery probe match or ONVIF device-service HTTP probe).
        /// Device Registration uses this as an already-verified ONVIF status, so
        /// Submit does not need to run another discovery for this device.</summary>
        public bool IsOnvif { get; set; }

        // ── Full discovery details ────────────────────────────────────────────
        // Everything below is carried so Device Registration can write the
        // selected device's <DeviceDiscovery> XML section (see LiveDetailsXml)
        // with a dedicated tag per piece of information.

        /// <summary>Manufacturer from ONVIF GetDeviceInformation.</summary>
        public string Manufacturer { get; set; } = string.Empty;
        /// <summary>Model from ONVIF GetDeviceInformation.</summary>
        public string Model { get; set; } = string.Empty;
        /// <summary>Firmware version from ONVIF GetDeviceInformation.</summary>
        public string FirmwareVersion { get; set; } = string.Empty;
        /// <summary>Hardware id from ONVIF GetDeviceInformation.</summary>
        public string HardwareId { get; set; } = string.Empty;
        /// <summary>Friendly name from the WS-Discovery name scope.</summary>
        public string ScopeName { get; set; } = string.Empty;
        /// <summary>Location from the WS-Discovery location scope.</summary>
        public string Location { get; set; } = string.Empty;
        /// <summary>ONVIF | P3000 | Network — which scanner found the device.</summary>
        public string DeviceKind { get; set; } = string.Empty;
        /// <summary>Method + transport that found the device, e.g.
        /// "WS-Discovery multicast (UDP 3702)".</summary>
        public string DiscoveredVia { get; set; } = string.Empty;
        /// <summary>Primary ONVIF device-service address (XAddr).</summary>
        public string OnvifServiceUri { get; set; } = string.Empty;
        /// <summary>Declared ONVIF profile scopes (Streaming, T, …), comma-joined.</summary>
        public string OnvifProfiles { get; set; } = string.Empty;
        /// <summary>Capabilities reported by ONVIF GetCapabilities.</summary>
        public bool HasMedia { get; set; }
        public bool HasImaging { get; set; }
        public bool HasAnalytics { get; set; }
        public bool HasEvents { get; set; }
        /// <summary>Local time the user selected this device in the popup.</summary>
        public DateTime DiscoveredAt { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// ONVIF Device Discovery popup — WS-Discovery multicast probe on every IPv4 adapter,
    /// with a device list on the left and identification / service URIs / capabilities /
    /// stream profiles on the right (mirrors the P3000Setup discovery workflow).
    /// </summary>
    public partial class DeviceDiscoveryWindow : Window, INotifyPropertyChanged
    {
        private class CapabilityChip
        {
            public string Display { get; set; } = string.Empty;
            public bool Supported { get; set; }
        }

        private readonly AegentBusinessAccess _biz;
        private readonly OnvifDiscoveryService _service = new OnvifDiscoveryService();
        private readonly P3000NetworkScanner _p3000 = new P3000NetworkScanner();
        private readonly IpRangeScanner _range = new IpRangeScanner();

        /// <summary>TCP connect timeout per host/port for the manual IP-range scan —
        /// generous enough for VPN round-trips.</summary>
        private const int RangeConnectTimeoutMs = 1200;

        private CancellationTokenSource? _cts;
        private OnvifDiscoveredDevice? _current;
        /// <summary>IP of the last selected device — used to clear the credential
        /// fields whenever the user switches to a different device in the list.</summary>
        private string _lastSelectedIp = string.Empty;
        private int _timeoutMs = 15000;

        public ObservableCollection<OnvifAdapterScan> Adapters { get; } = new();
        public ObservableCollection<OnvifDiscoveredDevice> Devices { get; } = new();

        /// <summary>Set when the user clicks "Use This Device" (DialogResult is true).</summary>
        public DeviceDiscoveryResult? SelectedResult { get; private set; }

        // ── Stream profile row caption (DB-driven) ───────────────────────────
        // btnPlayStream lives inside icProfiles's ItemTemplate, so it has no
        // name-scope entry on the window and LoadCaptionWPF's FindName-based
        // lookup can never reach it — the rows are also only created later,
        // after the user clicks "Get Streams", well after LoadCaptions() has
        // already run once at Window_Loaded. Binding the row template to this
        // property (RelativeSource AncestorType=Window) sidesteps both problems:
        // the binding re-resolves whenever a row is instantiated, however late.
        private string _playButtonCaption = "▶  Play";
        public string PlayButtonCaption
        {
            get => _playButtonCaption;
            private set { _playButtonCaption = value; OnPropertyChanged(nameof(PlayButtonCaption)); }
        }

        // Tooltip uses the same caption name but CaptionType 38 — the "hint text"
        // bucket also used for the icon-button tooltips on Live Details — while
        // PlayButtonCaption (above) reads CaptionType 27, the button-label bucket.
        private string _playButtonTooltip = "Open a popup and play this stream";
        public string PlayButtonTooltip
        {
            get => _playButtonTooltip;
            private set { _playButtonTooltip = value; OnPropertyChanged(nameof(PlayButtonTooltip)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        private static string Fallback(string caption, string defaultText) =>
            string.IsNullOrWhiteSpace(caption) ? defaultText : caption;

        public DeviceDiscoveryWindow()
        {
            InitializeComponent();

            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            icAdapters.ItemsSource = Adapters;
            lstDevices.ItemsSource = Devices;
        }

        // ── Startup / shutdown ────────────────────────────────────────────────

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadCaptions();
            // Auto-scan on open, same behaviour as P3000SetupView.
            _ = RunDiscoveryAsync();
        }
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "DeviceDiscovery");
                string header = ClsCommon.LoadFormHeaderValueWPF("DeviceDiscovery", "FormDeviceDiscovery", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }

                // Stream profile row's Play button — template-bound (see PlayButtonCaption).
                PlayButtonCaption = Fallback(
                    ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 27, "btnPlayStream", UserSession.UserCaptions),
                    "▶  Play");
                PlayButtonTooltip = Fallback(
                    ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "btnPlayStream", UserSession.UserCaptions),
                    "Open a popup and play this stream");
            }
            catch { /* non-fatal */ }
        }
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try { _cts?.Cancel(); } catch { }
        }

        // ── Discovery ─────────────────────────────────────────────────────────

        private async Task RunDiscoveryAsync()
        {
            if (_cts != null) return;   // already scanning

            _cts = new CancellationTokenSource();

            Adapters.Clear();
            Devices.Clear();
            ClearDetails();
            string scanPleaseWait = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ScanPleaseWait", UserSession.UserCaptions);
            lblScanningMsg.Text = scanPleaseWait;
            SetScanning(true);
            UpdateDeviceCount();
            string scanONVIF = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ScanONVIF", UserSession.UserCaptions);
            lblStatusText.Text = scanONVIF;

            try
            {
                Action<OnvifAdapterScan> onAdapter = adapter => Dispatcher.Invoke(() =>
                {
                    Adapters.Add(adapter);
                    pnlScanning.Visibility = Visibility.Visible;
                });
                Action<OnvifDiscoveredDevice> onDevice = device => Dispatcher.Invoke(() =>
                    AddDiscoveredDevice(device));

                // ONVIF WS-Discovery and the P3000-style subnet ping sweep run in
                // parallel, feeding the same list — P3000 body cameras do not speak
                // ONVIF, so WS-Discovery alone would never find them.
                var scanTasks = new List<Task>
                {
                    _service.DiscoverAsync(_timeoutMs, onAdapter, onDevice, _cts.Token),
                    _p3000.ScanAsync(300, onAdapter, onDevice, true, _cts.Token)
                };

                // If the user entered an IP range (e.g. a VPN subnet like 10.20.20.*),
                // scan it too — multicast WS-Discovery and the gateway subnet sweep
                // only ever cover the local subnets.
                string rangeText = txtIpRange.Text?.Trim() ?? string.Empty;
                if (rangeText.Length > 0 &&
                    IpRangeScanner.TryParseRange(rangeText, out var rangeHosts, out _))
                {
                    scanTasks.Add(_range.ScanAsync(rangeHosts, rangeText,
                        RangeConnectTimeoutMs, onAdapter, onDevice, _cts.Token));
                }

                await Task.WhenAll(scanTasks);
                string discoverystopped = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Discoverystopped", UserSession.UserCaptions);
                string discoverycomplete = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Discoverycomplete", UserSession.UserCaptions);
                string devicefound = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "DeviceFound", UserSession.UserCaptions);

                lblStatusText.Text = _cts.IsCancellationRequested
                    ? $"{discoverystopped} — {Devices.Count} {devicefound}"
                    : $"{discoverycomplete} — {Devices.Count} {devicefound}";
            }
            catch (Exception ex)
            {
                _biz.LogError("DeviceDiscoveryWindow.RunDiscoveryAsync: " + ex.Message);
                string errordiscovery = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ErrorDiscovery", UserSession.UserCaptions);

                lblStatusText.Text = errordiscovery + ex.Message;
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                SetScanning(false);
            }

            if (Devices.Count == 0)
            {
                string scancomplete = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ScanComplete", UserSession.UserCaptions);
                lblStatusText.Text = scancomplete;
            }
        }

        /// <summary>
        /// Adds a device from either scanner, merging duplicates found by both:
        /// an ONVIF result replaces a generic ping result for the same IP, and a
        /// P3000 result replaces a generic one, but never the other way around.
        /// </summary>
        private void AddDiscoveredDevice(OnvifDiscoveredDevice dev)
        {
            var existing = Devices.FirstOrDefault(d =>
                !string.IsNullOrEmpty(d.IPAddress) &&
                string.Equals(d.IPAddress, dev.IPAddress, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                bool upgrade =
                    (dev.DeviceKind == "ONVIF" && existing.DeviceKind != "ONVIF") ||
                    (dev.DeviceKind == "P3000" && existing.DeviceKind == "Network");
                if (!upgrade) return;

                bool wasSelected = ReferenceEquals(_current, existing);
                int index = Devices.IndexOf(existing);
                Devices[index] = dev;
                if (wasSelected)
                    lstDevices.SelectedItem = dev;   // SelectionChanged repopulates details
                UpdateDeviceCount();
                return;
            }

            Devices.Add(dev);
            UpdateDeviceCount();
        }

        private void SetScanning(bool scanning)
        {
            btnDiscover.IsEnabled = !scanning;
            btnStop.IsEnabled = scanning;
            cbTimeout.IsEnabled = !scanning;
            txtIpRange.IsEnabled = !scanning;
            btnScanRange.IsEnabled = !scanning;
            // Loader is shown for every scan (Discover Devices and Scan Range alike),
            // even when a device is already selected, and hidden when the scan ends.
            pnlScanOverlay.Visibility = scanning
                ? Visibility.Visible : Visibility.Collapsed;
        }
        string OneDeviceFound = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "OneDeviceFound", UserSession.UserCaptions);
        string DeviceFound = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "DeviceFound", UserSession.UserCaptions);

        private void UpdateDeviceCount()
            =>
            lblDeviceCount.Text = Devices.Count == 1
                ? OneDeviceFound
                : $"{Devices.Count} {DeviceFound}";

        // ── Toolbar ───────────────────────────────────────────────────────────

        private void btnDiscover_Click(object sender, RoutedEventArgs e) => _ = RunDiscoveryAsync();

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            try { _cts?.Cancel(); } catch { }
        }

        private void btnScanRange_Click(object sender, RoutedEventArgs e) => _ = RunRangeScanAsync();

        private void txtIpRange_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                e.Handled = true;
                _ = RunRangeScanAsync();
            }
        }

        // ── IP-range input filtering ──────────────────────────────────────────
        // Only characters that can appear in an IP range are accepted:
        // digits, '.' (octets), '-' (range), '/' (CIDR) and '*' (wildcard subnet).

        private static bool IsIpRangeChar(char c)
            => (c >= '0' && c <= '9') || c == '.' || c == '-' || c == '/' || c == '*';

        private void txtIpRange_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
            => e.Handled = !e.Text.All(IsIpRangeChar);

        private void txtIpRange_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            // Space never fires PreviewTextInput, so it has to be blocked here.
            if (e.Key == System.Windows.Input.Key.Space) e.Handled = true;
        }

        private void txtIpRange_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)))
            {
                e.CancelCommand();
                return;
            }

            // Strip anything invalid from the pasted text (copied ranges often carry
            // spaces or line breaks); block the paste entirely if nothing survives.
            string text = (string)e.DataObject.GetData(typeof(string))!;
            string cleaned = new string(text.Where(IsIpRangeChar).ToArray());
            if (cleaned.Length == 0)
                e.CancelCommand();
            else if (cleaned != text)
                e.DataObject = new DataObject(DataFormats.UnicodeText, cleaned);
        }

        /// <summary>
        /// Scans only the IP range typed by the user (unicast — works across VPN and
        /// routed subnets). Results are appended to whatever is already in the list,
        /// so a normal discovery and a VPN-range scan can be combined.
        /// </summary>
        private async Task RunRangeScanAsync()
        {
            if (_cts != null) return;   // already scanning

            string rangeText = txtIpRange.Text?.Trim() ?? string.Empty;
            if (!IpRangeScanner.TryParseRange(rangeText, out var hosts, out string rangeError))
            {
                lblStatusText.Text = rangeError;
                return;
            }

            _cts = new CancellationTokenSource();
            string scanning = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Scanning", UserSession.UserCaptions);
            string pleaseWait = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "PleaseWait", UserSession.UserCaptions);
            string unicastONVIF = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "UnicastONVIF", UserSession.UserCaptions);

            lblScanningMsg.Text = $"{scanning} {rangeText}, {pleaseWait}";
            SetScanning(true);
            lblStatusText.Text = $"{scanning} {rangeText} ({hosts.Count} {unicastONVIF}";

            // Drop chips left over from a previous range-only scan so repeated
            // scans don't stack identical "IP range" entries.
            for (int i = Adapters.Count - 1; i >= 0; i--)
                if (Adapters[i].AdapterName == "IP range")
                    Adapters.RemoveAt(i);

            try
            {
                Action<OnvifAdapterScan> onAdapter = adapter => Dispatcher.Invoke(() =>
                {
                    Adapters.Add(adapter);
                    pnlScanning.Visibility = Visibility.Visible;
                });
                Action<OnvifDiscoveredDevice> onDevice = device => Dispatcher.Invoke(() =>
                    AddDiscoveredDevice(device));

                await _range.ScanAsync(hosts, rangeText, RangeConnectTimeoutMs,
                    onAdapter, onDevice, _cts.Token);
                string RangeStopped = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "RangeStopped", UserSession.UserCaptions);
                string RangeComplete = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "RangeComplete", UserSession.UserCaptions);
                string DeviceList = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "DeviceList", UserSession.UserCaptions);

                lblStatusText.Text = _cts.IsCancellationRequested
                    ? $"{RangeStopped} {Devices.Count} {DeviceList}"
                    : $"{RangeComplete}{Devices.Count} {DeviceList}";
            }
            catch (Exception ex)
            {
                string ErrorRangeScan = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ErrorRangeScan", UserSession.UserCaptions);

                _biz.LogError("DeviceDiscoveryWindow.RunRangeScanAsync: " + ex.Message);
                lblStatusText.Text = $"{ErrorRangeScan}: {ex.Message}";
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                SetScanning(false);
            }
        }

        private void cbTimeout_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = (cbTimeout.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "15 sec";
            string first = item.Split(' ')[0];
            if (int.TryParse(first, out int seconds) && seconds > 0)
                _timeoutMs = seconds * 1000;
        }

        private void btnClear_Click(object sender, RoutedEventArgs e)
        {
            if (_cts != null) return;   // don't clear mid-scan
            Adapters.Clear();
            Devices.Clear();
            pnlScanning.Visibility = Visibility.Collapsed;
            ClearDetails();
            UpdateDeviceCount();
            string Cleared = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Cleared", UserSession.UserCaptions);

            lblStatusText.Text = Cleared;
        }

        private void btnExportCsv_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Devices.Count == 0)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("DeviceDiscovery", 28, "ExportCSV",
                        UserSession.UserCaptions, ref cap);
                    if (!string.IsNullOrWhiteSpace(msg))
                        ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var dlg = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                    FileName = $"onvif_devices_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                };
                if (dlg.ShowDialog(this) != true) return;

                static string Q(string? s) => "\"" + (s ?? string.Empty).Replace("\"", "\"\"") + "\"";

                var sb = new StringBuilder();
                sb.AppendLine("Name,IPAddress,Manufacturer,Model,Firmware,SerialNumber,HardwareId,Location,PrimaryService,DiscoveredVia,Status");
                foreach (var d in Devices)
                {
                    sb.AppendLine(string.Join(",",
                        Q(d.DisplayName), Q(d.IPAddress), Q(d.Manufacturer), Q(d.Model),
                        Q(d.Firmware), Q(d.SerialNumber), Q(d.HardwareId), Q(d.Location),
                        Q(d.PrimaryXAddr), Q(d.DiscoveredVia), Q(d.Status)));
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
                string Exported = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Exported", UserSession.UserCaptions);
                string DevicesTo = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "DevicesTo", UserSession.UserCaptions);


                lblStatusText.Text = $"{Exported} {Devices.Count} {DevicesTo} {Path.GetFileName(dlg.FileName)}.";
            }
            catch (Exception ex)
            {
                _biz.LogError("DeviceDiscoveryWindow.btnExportCsv_Click: " + ex.Message);

                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("DeviceDiscovery", 28, "ErrorexportingCSV",
                    UserSession.UserCaptions, ref cap);
                if (!string.IsNullOrWhiteSpace(msg))
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Device selection + details ────────────────────────────────────────

        private async void lstDevices_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _current = lstDevices.SelectedItem as OnvifDiscoveredDevice;
            if (_current == null)
            {
                ClearDetails();
                return;
            }

            // Selecting a different device clears the credential fields so camera A's
            // username/password are never accidentally reused for camera B.
            // (Compared by IP: mid-scan upgrades re-select the same device — keep creds then.)
            if (!string.Equals(_current.IPAddress, _lastSelectedIp, StringComparison.OrdinalIgnoreCase))
            {
                _lastSelectedIp = _current.IPAddress;
                txtOnvifUser.Text = string.Empty;
                pwdOnvif.Password = string.Empty;
            }

            lblPlaceholder.Visibility = Visibility.Collapsed;
            svDetails.Visibility = Visibility.Visible;
            PopulateDetails(_current);

            // Only ONVIF devices can be queried over SOAP; P3000 details arrive with
            // the scan itself and generic hosts have nothing further to ask.
            if (!_current.DetailsLoaded && _current.DeviceKind == "ONVIF")
                await LoadDetailsAsync(_current);
        }

        private async Task LoadDetailsAsync(OnvifDiscoveredDevice dev)
        {
            string Querying = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Querying", UserSession.UserCaptions);

            lblStatusText.Text = $"{Querying} {dev.IPAddress}…";
            try
            {
                await OnvifDiscoveryService.LoadDeviceDetailsAsync(
                    dev, txtOnvifUser.Text, pwdOnvif.Password, 8000);
                string Connected = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Connected", UserSession.UserCaptions);
                string ConnectedTo = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ConnectedTo", UserSession.UserCaptions);

                dev.Status = Connected;
                lblStatusText.Text = $"{ConnectedTo} {dev.IPAddress}.";
            }
            catch (OnvifAuthenticationException)
            {
                string AuthRequired = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "AuthRequired", UserSession.UserCaptions);
                string EnterAuth = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "EnterAuth", UserSession.UserCaptions);

                dev.Status = AuthRequired;
                lblStatusText.Text =
                    $"{dev.IPAddress}{EnterAuth}";
            }
            catch (Exception ex)
            {
                string Error = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Error", UserSession.UserCaptions);

                dev.Status = Error;
                _biz.LogError($"DeviceDiscoveryWindow.LoadDetailsAsync {dev.IPAddress}: " + ex.Message);
                lblStatusText.Text = $"{dev.IPAddress}: {ex.Message}";
            }

            if (ReferenceEquals(_current, dev))
                PopulateDetails(dev);
        }

        private void PopulateDetails(OnvifDiscoveredDevice dev)
        {
            static string V(string s) => string.IsNullOrWhiteSpace(s) ? "—" : s;

            txtManufacturer.Text = V(dev.Manufacturer);
            txtModel.Text = V(dev.Model);
            txtFirmware.Text = V(dev.Firmware);
            txtSerial.Text = V(dev.SerialNumber);
            txtHardwareId.Text = V(dev.HardwareId);
            txtScopeName.Text = V(dev.ScopeName);

            // UUID from the WS-Discovery endpoint reference (strip the urn:uuid: prefix)
            string uuid = dev.EndpointUuid ?? string.Empty;
            if (uuid.StartsWith("urn:uuid:", StringComparison.OrdinalIgnoreCase))
                uuid = uuid.Substring("urn:uuid:".Length);
            txtUuid.Text = V(uuid);

            // MAC from GetNetworkInterfaces; ARP fallback for local-subnet devices
            txtMac.Text = V(dev.MacAddress);
            if (string.IsNullOrWhiteSpace(dev.MacAddress) && !string.IsNullOrWhiteSpace(dev.IPAddress))
                _ = ResolveMacAsync(dev);
            string SingleEndpoint = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "SingleEndpoint", UserSession.UserCaptions);
            string Endpoints = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Endpoints", UserSession.UserCaptions);

            txtPrimaryService.Text = V(dev.PrimaryXAddr);
            icEndpoints.ItemsSource = dev.XAddrs.ToList();
            txtEndpointNote.Text = dev.XAddrs.Count <= 1
                ? SingleEndpoint
                : $"({dev.XAddrs.Count} {Endpoints})";
            txtLocation.Text = V(dev.Location);
            txtDiscoveredVia.Text = V(dev.DiscoveredVia);
            string P3000HTTP = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "P3000HTTP", UserSession.UserCaptions);
            string ONVIF = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ONVIF", UserSession.UserCaptions);
            string ONVIFNot = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ONVIFNot", UserSession.UserCaptions);

            if (dev.DeviceKind == "P3000")
            {
                icCapabilities.ItemsSource = new List<CapabilityChip>
                {
                    new CapabilityChip { Display = P3000HTTP, Supported = true },
                    new CapabilityChip { Display = ONVIF,          Supported = false }
                };
            }
            else if (dev.DeviceKind == "Network")
            {
                icCapabilities.ItemsSource = new List<CapabilityChip>
                {
                    new CapabilityChip { Display = ONVIFNot, Supported = false }
                };
            }
            else if (dev.DetailsLoaded)
            {
                string Media = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Media", UserSession.UserCaptions);
                string PTZ = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "PTZ", UserSession.UserCaptions);
                string Imaging = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Imaging", UserSession.UserCaptions);
                string Analytics = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Analytics", UserSession.UserCaptions);
                string Events = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Events", UserSession.UserCaptions);

                icCapabilities.ItemsSource = new List<CapabilityChip>
                {
                    new CapabilityChip { Display = (dev.HasMedia     ? "✓" : "✗") + Media,     Supported = dev.HasMedia     },
                    new CapabilityChip { Display = (dev.HasPtz       ? "✓" : "✗") + PTZ,       Supported = dev.HasPtz       },
                    new CapabilityChip { Display = (dev.HasImaging   ? "✓" : "✗") + Imaging,   Supported = dev.HasImaging   },
                    new CapabilityChip { Display = (dev.HasAnalytics ? "✓" : "✗") + Analytics, Supported = dev.HasAnalytics },
                    new CapabilityChip { Display = (dev.HasEvents    ? "✓" : "✗") + Events,    Supported = dev.HasEvents    }
                };
            }
            else
            {
                string Notqueriedyet = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Notqueriedyet", UserSession.UserCaptions);

                icCapabilities.ItemsSource = new List<CapabilityChip>
                {

                    new CapabilityChip { Display = Notqueriedyet, Supported = false }
                };
            }
            string ONVIFStream = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ONVIFStream", UserSession.UserCaptions);
            string ProfileRetrieved = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ProfileRetrieved", UserSession.UserCaptions);
            string GetRTSPStreams = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "GetRTSPStreams", UserSession.UserCaptions);

            icProfiles.ItemsSource = dev.Profiles.ToList();
            if (dev.DeviceKind != "ONVIF")
                lblProfilesStatus.Text = ONVIFStream;
            else
                lblProfilesStatus.Text = dev.Profiles.Count > 0
                    ? $"{dev.Profiles.Count} {ProfileRetrieved}"
                    : GetRTSPStreams;
        }

        /// <summary>ARP lookup off the UI thread; updates the label if the device is still selected.</summary>
        private async Task ResolveMacAsync(OnvifDiscoveredDevice dev)
        {
            string mac = await Task.Run(() => OnvifDiscoveryService.TryGetMacFromArp(dev.IPAddress));
            if (string.IsNullOrEmpty(mac)) return;
            dev.MacAddress = mac;
            if (ReferenceEquals(_current, dev))
                txtMac.Text = mac;
        }

        private void ClearDetails()
        {
            _current = null;
            lstDevices.SelectedItem = null;
            lblPlaceholder.Visibility = Visibility.Visible;
            svDetails.Visibility = Visibility.Collapsed;
        }

        // ── Stream profiles ───────────────────────────────────────────────────

        private async void btnGetStreams_Click(object sender, RoutedEventArgs e)
        {
            var dev = _current;
            if (dev == null) return;
            string ONVIFStream = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "ONVIFStream", UserSession.UserCaptions);
            string RetrievingStream = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "RetrievingStream", UserSession.UserCaptions);
            string Connected = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Connected", UserSession.UserCaptions);
            string StreamProfile = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "StreamProfile", UserSession.UserCaptions);

            if (dev.DeviceKind != "ONVIF")
            {
                lblProfilesStatus.Text = ONVIFStream;
                return;
            }

            btnGetStreams.IsEnabled = false;
            lblProfilesStatus.Text = RetrievingStream;
            try
            {
                // Re-query details with the entered credentials if the first
                // (anonymous) attempt was rejected or incomplete.
                if (!dev.DetailsLoaded)
                {
                    await OnvifDiscoveryService.LoadDeviceDetailsAsync(
                        dev, txtOnvifUser.Text, pwdOnvif.Password, 8000);
                    dev.Status = Connected;
                }

                var profiles = await OnvifDiscoveryService.LoadStreamProfilesAsync(
                    dev, txtOnvifUser.Text, pwdOnvif.Password, 10000);

                dev.Profiles.Clear();
                dev.Profiles.AddRange(profiles);
                dev.Status = Connected;

                if (ReferenceEquals(_current, dev)) PopulateDetails(dev);
                lblStatusText.Text = $"{dev.IPAddress}: {profiles.Count} {StreamProfile}";
            }
            catch (OnvifAuthenticationException)
            {
                string AuthRequired = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "AuthRequired", UserSession.UserCaptions);
                string AuthenticationFailed = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "AuthenticationFailed", UserSession.UserCaptions);
                string MissingCredentials = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "MissingCredentials", UserSession.UserCaptions);

                dev.Status = AuthRequired;
                lblProfilesStatus.Text = AuthenticationFailed;
                lblStatusText.Text = $"{dev.IPAddress}{MissingCredentials}";
                if (ReferenceEquals(_current, dev)) PopulateDetails(dev);
            }
            catch (Exception ex)
            {
                string Error = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Error", UserSession.UserCaptions);

                _biz.LogError($"DeviceDiscoveryWindow.btnGetStreams_Click {dev.IPAddress}: " + ex.Message);
                lblProfilesStatus.Text = Error + " : " + ex.Message;
                lblStatusText.Text = $"{dev.IPAddress}: {ex.Message}";
            }
            finally
            {
                btnGetStreams.IsEnabled = true;
            }
        }

        // ── Stream preview ────────────────────────────────────────────────────

        /// <summary>Opens a popup that plays the clicked profile's RTSP stream.</summary>
        private void btnPlayStream_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is not OnvifStreamProfile profile)
                return;

            if (string.IsNullOrWhiteSpace(profile.StreamUri))
            {
                string NoStreamURI = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "NoStreamURI", UserSession.UserCaptions);

                lblStatusText.Text = NoStreamURI;
                return;
            }

            try
            {
                var dev = _current;
                StreamPreviewWindow preview;
                if (dev != null)
                {
                    // Rich Live View: profile selector + PTZ pad/presets for PTZ cameras.
                    preview = new StreamPreviewWindow(
                        dev, profile, txtOnvifUser.Text, pwdOnvif.Password)
                    { Owner = this };
                    string LiveViewOpened = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "LiveViewOpened", UserSession.UserCaptions);

                    lblStatusText.Text = $"{LiveViewOpened} {dev.IPAddress}.";
                }
                else
                {
                    string Camera = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Camera", UserSession.UserCaptions);

                    string title = string.IsNullOrWhiteSpace(profile.Name) ? Camera : profile.Name;
                    preview = new StreamPreviewWindow(
                        profile.StreamUri, title, txtOnvifUser.Text, pwdOnvif.Password)
                    { Owner = this };
                }
                preview.ShowDialog();   // modal — blocks the discovery window while previewing
            }
            catch (Exception ex)
            {
                _biz.LogError("DeviceDiscoveryWindow.btnPlayStream_Click: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("DeviceDiscovery", 28, "StreamPreview",
                    UserSession.UserCaptions, ref cap);
                if (!string.IsNullOrWhiteSpace(msg))
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Use This Device / Close ───────────────────────────────────────────

        private async void btnUseDevice_Click(object sender, RoutedEventArgs e)
        {
            var dev = _current;
            if (dev == null)
            {
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("DeviceDiscovery", 28, "ValidateDevice",
                    UserSession.UserCaptions, ref cap);
                if (!string.IsNullOrWhiteSpace(msg))
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
          
                return;
            }

            // Auto-retrieve the stream profiles so the RTSP URL pre-fills on the
            // registration form even when the user never clicked "Get Streams".
            if (dev.DeviceKind == "ONVIF" &&
                !dev.Profiles.Any(p => !string.IsNullOrWhiteSpace(p.StreamUri)))
            {
                string RetrievingStream = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "RetrievingStream", UserSession.UserCaptions);
                string Connected = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Connected", UserSession.UserCaptions);
                string AuthRequired = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "AuthRequired", UserSession.UserCaptions);

                btnUseDevice.IsEnabled = false;
                lblStatusText.Text = $"{dev.IPAddress}: {RetrievingStream}";
                try
                {
                    if (!dev.DetailsLoaded)
                    {
                        await OnvifDiscoveryService.LoadDeviceDetailsAsync(
                            dev, txtOnvifUser.Text, pwdOnvif.Password, 8000);
                        dev.Status = Connected;
                    }
                    var profiles = await OnvifDiscoveryService.LoadStreamProfilesAsync(
                        dev, txtOnvifUser.Text, pwdOnvif.Password, 10000);
                    dev.Profiles.Clear();
                    dev.Profiles.AddRange(profiles);
                    dev.Status = Connected;
                }
                catch (OnvifAuthenticationException)
                {
                    string CredentialsRequired = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "CredentialsRequired", UserSession.UserCaptions);

                    dev.Status = AuthRequired;
                    lblStatusText.Text =
                        $"{dev.IPAddress}: {CredentialsRequired}";
                }
                catch (Exception ex)
                {
                    _biz.LogError($"DeviceDiscoveryWindow.btnUseDevice_Click {dev.IPAddress}: " + ex.Message);
                }
                finally { btnUseDevice.IsEnabled = true; }
            }
            string Camera = ClsCommon.LoadDropDownDefaultValue("DeviceDiscovery", 38, "Camera", UserSession.UserCaptions);

            string deviceId = !string.IsNullOrWhiteSpace(dev.DeviceID) ? dev.DeviceID       // P3000: "LF0134"
                            : !string.IsNullOrWhiteSpace(dev.SerialNumber) ? dev.SerialNumber
                            : dev.IPAddress;
            string deviceName = dev.DeviceKind == "P3000" && !string.IsNullOrWhiteSpace(dev.DeviceID)
                                ? dev.DeviceID   // mirrors P3000Setup: DeviceName = device id
                              : !string.IsNullOrWhiteSpace(dev.ScopeName) ? dev.ScopeName
                              : !string.IsNullOrWhiteSpace(dev.Model) ? $"{dev.Manufacturer} {dev.Model}".Trim()
                              : $"{Camera} @ {dev.IPAddress}";

            // A device that answered a UDP discovery probe (WS-Discovery) is reachable
            // over UDP on this network path; devices only found by TCP scans get TCP.
            string transport = (dev.DiscoveredVia ?? string.Empty)
                                   .IndexOf("UDP", StringComparison.OrdinalIgnoreCase) >= 0
                               ? "UDP" : "TCP";

            // MAC: GetNetworkInterfaces may have filled it during detail loading;
            // fall back to an ARP lookup for devices on a directly attached subnet.
            if (string.IsNullOrWhiteSpace(dev.MacAddress) && !string.IsNullOrWhiteSpace(dev.IPAddress))
            {
                string ipForArp = dev.IPAddress;
                string mac = await Task.Run(() => OnvifDiscoveryService.TryGetMacFromArp(ipForArp));
                if (!string.IsNullOrEmpty(mac)) dev.MacAddress = mac;
            }

            string uuid = dev.EndpointUuid ?? string.Empty;
            if (uuid.StartsWith("urn:uuid:", StringComparison.OrdinalIgnoreCase))
                uuid = uuid.Substring("urn:uuid:".Length);

            SelectedResult = new DeviceDiscoveryResult
            {
                DeviceID = deviceId,
                DeviceName = deviceName,
                SerialNumber = dev.SerialNumber,
                IPAddress = dev.IPAddress,
                RtspUri = dev.Profiles.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.StreamUri))?.StreamUri ?? string.Empty,
                Username = txtOnvifUser.Text,
                Password = pwdOnvif.Password,
                TransportProtocol = transport,
                Uuid = uuid,
                MacAddress = dev.MacAddress,
                HasPtz = dev.HasPtz,
                IsOnvif = dev.DeviceKind == "ONVIF",

                // Full discovery details for the <DeviceDiscovery> XML section
                // written by Device Registration (selected device only).
                Manufacturer    = dev.Manufacturer,
                Model           = dev.Model,
                FirmwareVersion = dev.Firmware,
                HardwareId      = dev.HardwareId,
                ScopeName       = dev.ScopeName,
                Location        = dev.Location,
                DeviceKind      = dev.DeviceKind,
                DiscoveredVia   = dev.DiscoveredVia,
                OnvifServiceUri = dev.PrimaryXAddr,
                OnvifProfiles   = string.Join(",", dev.OnvifProfiles ?? new List<string>()),
                HasMedia        = dev.HasMedia,
                HasImaging      = dev.HasImaging,
                HasAnalytics    = dev.HasAnalytics,
                HasEvents       = dev.HasEvents,
                DiscoveredAt    = DateTime.Now
            };

            try { DialogResult = true; }
            catch { Close(); }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; }
            catch { Close(); }
        }
    }
}
