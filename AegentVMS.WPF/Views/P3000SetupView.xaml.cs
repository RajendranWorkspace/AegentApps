using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using SysIPAddress = System.Net.IPAddress;

namespace AegentVMS.WPF.Views
{
    public partial class P3000SetupView : UserControl, INotifyPropertyChanged
    {
        // ── INotifyPropertyChanged ────────────────────────────────────────────
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(name);
            return true;
        }

        // ── Backing fields ────────────────────────────────────────────────────
        private readonly AegentBusinessAccess _biz;
        private readonly object _lock = new();
        private DataTable _dtCameraList = new();

        // ── IsScanning (progress bar visibility) ──────────────────────────────
        private bool _isScanning;
        public bool IsScanning { get => _isScanning; set => Set(ref _isScanning, value); }

        // ── Timeout combo ─────────────────────────────────────────────────────
        public ObservableCollection<string> TimeoutItems { get; } =
            new ObservableCollection<string> { "100", "200", "300", "400", "500" };

        private string _selectedTimeout = "200";
        public string SelectedTimeout
        {
            get => _selectedTimeout;
            set
            {
                if (Set(ref _selectedTimeout, value) && int.TryParse(value, out int ms))
                    _timeoutMs = ms;
            }
        }
        private int _timeoutMs = 200;

        // ── Device filter combo ───────────────────────────────────────────────
        public ObservableCollection<string> FilterItems { get; } =
            new ObservableCollection<string> { "All", "Registered", "Un-Registered" };

        private string _selectedFilter = "All";
        public string SelectedFilter
        {
            get => _selectedFilter;
            set { if (Set(ref _selectedFilter, value)) ApplyFilter(); }
        }

        // ── Device collections ────────────────────────────────────────────────
        private readonly ObservableCollection<DiscoveredDevice> _allDevices = new();
        public ObservableCollection<DiscoveredDevice> DiscoveredDevices { get; } = new();

        // ── Status text ───────────────────────────────────────────────────────
        private string _statusText = "Ready.";
        public string StatusText { get => _statusText; set => Set(ref _statusText, value); }

        // ── Select-all header checkbox ────────────────────────────────────────
        private bool _selectAll;
        public bool SelectAll
        {
            get => _selectAll;
            set
            {
                if (Set(ref _selectAll, value))
                    foreach (var d in DiscoveredDevices) d.IsSelected = value;
            }
        }

        // ── Commands ──────────────────────────────────────────────────────────
        public RelayCommand RefreshCommand      { get; }
        public RelayCommand QRSetupCommand      { get; }
        public RelayCommand SetupWifiIPCommand  { get; }
        public RelayCommand SetupFeatureCommand { get; }
        public RelayCommand RegisterCommand     { get; }
        public RelayCommand EditCommand         { get; }

        // ── Constructor ───────────────────────────────────────────────────────
        public P3000SetupView()
        {
            InitializeComponent();

            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            InitializeCameraTable();

            RefreshCommand      = new RelayCommand(_ => RefreshDevices(),                _ => !IsScanning);
            QRSetupCommand      = new RelayCommand(_ => OpenQRSetup(),                   _ => !IsScanning && ClsRoleAccessControl.CanUpdate("P3000Setup"));
            SetupWifiIPCommand  = new RelayCommand(_ => OpenSetupWifiIP(),               _ => !IsScanning && ClsRoleAccessControl.CanUpdate("P3000Setup"));
            SetupFeatureCommand = new RelayCommand(_ => OpenSetupFeature(),              _ => !IsScanning && ClsRoleAccessControl.CanUpdate("P3000Setup"));
            RegisterCommand     = new RelayCommand(d  => RegisterDevice(d as DiscoveredDevice), _ => ClsRoleAccessControl.CanCreate("DeviceRegistration"));
            EditCommand         = new RelayCommand(d  => EditDevice(d as DiscoveredDevice),     _ => ClsRoleAccessControl.CanUpdate("DeviceRegistration"));

            DataContext = this;
            Loaded += P3000SetupView_Loaded;
        }

        // ── Startup ───────────────────────────────────────────────────────────

        private void P3000SetupView_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();

                // Role-based action visibility (single source: ClsRoleAccessControl)
                ClsRoleAccessControl.ApplyActionVisibility(btnSetupQR, "P3000Setup", RoleAction.Update);
                ClsRoleAccessControl.ApplyActionVisibility(btnSetWIFIIP, "P3000Setup", RoleAction.Update);
                ClsRoleAccessControl.ApplyActionVisibility(btnFeature, "P3000Setup", RoleAction.Update);

                _ = ScanAsync();
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupView_Loaded: " + ex.Message);
            }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "P3000Setup");
                ClsCommon.LoadDataGridViewHeadersWPF(CameradataGridView, "P3000Setup", 32, "SearchDevice", UserSession.UserCaptions);
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupView LoadCaptions: " + ex.Message);
            }
        }

        // ── Cancel — navigate back to Home ────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var window = Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow;
                window?.ShowHome();
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupView btnCancel_Click: " + ex.Message);
                string alertCaption = string.Empty;
                string alertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "CancelOperation", UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(alertMessage + " " + ex.Message, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Filter ────────────────────────────────────────────────────────────

        private void ApplyFilter()
        {
            DiscoveredDevices.Clear();
            foreach (var d in _allDevices)
            {
                if (_selectedFilter == "All" ||
                    string.Equals(d.Status, _selectedFilter, StringComparison.OrdinalIgnoreCase))
                    DiscoveredDevices.Add(d);
            }
        }

        // ── Get checked devices ───────────────────────────────────────────────

        private DataTable GetCheckedDevices()
        {
            var dt = new DataTable();
            dt.Columns.Add("Model");
            dt.Columns.Add("DeviceID");
            dt.Columns.Add("DeviceName");
            dt.Columns.Add("IPAddress");
            dt.Columns.Add("WifiAddress");
            dt.Columns.Add("LiveAddress");
            dt.Columns.Add("Status");

            foreach (var d in _allDevices)
            {
                if (!d.IsSelected) continue;
                DataRow dr = dt.NewRow();
                dr["Model"]       = d.Model;
                dr["DeviceID"]    = d.DeviceID;
                dr["DeviceName"]  = d.DeviceName;
                dr["IPAddress"]   = d.IPAddress;
                dr["WifiAddress"] = string.Empty;
                dr["LiveAddress"] = d.LiveAddress;
                dr["Status"]      = d.Status;
                dt.Rows.Add(dr);
            }
            return dt;
        }

        // ── Button command handlers ───────────────────────────────────────────

        private void RefreshDevices()
        {
            _allDevices.Clear();
            DiscoveredDevices.Clear();
            _dtCameraList.Rows.Clear();
            _ = ScanAsync();
        }

        private void OpenQRSetup()
        {
            string alertCaption = string.Empty;
            var dt = GetCheckedDevices();
            if (dt.Rows.Count == 0)
            {
                string alertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "SelectCamera", UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var win = new AegentVMS.WPF.Windows.P3000QRSetupWindow
            {
                SelectedCameras = dt,
                Owner = ModernAlert.GetOwner()
            };
            win.ShowDialog();
        }

        private void OpenSetupWifiIP()
        {
            string alertCaption = string.Empty;
            var dt = GetCheckedDevices();
            if (dt.Rows.Count == 0)
            {
                string alertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "SelectCamera", UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            foreach (DataRow row in dt.Rows)
            {
                if (!string.Equals(row["Status"]?.ToString(), "Registered", StringComparison.OrdinalIgnoreCase))
                {
                    string alertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "SettingWiFi", UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            var win = new AegentVMS.WPF.Windows.P3000SetupWifiWindow
            {
                SelectedCameras = dt,
                Owner = ModernAlert.GetOwner()
            };
            win.ShowDialog();
        }

        private void OpenSetupFeature()
        {
            string alertCaption = string.Empty;
            var dt = GetCheckedDevices();
            if (dt.Rows.Count == 0)
            {
                string alertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "SelectCamera", UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var win = new AegentVMS.WPF.Windows.P3000SetupFeatureWindow
            {
                SelectedCameras = dt,
                Owner = ModernAlert.GetOwner()
            };
            win.ShowDialog();
        }

        private void RegisterDevice(DiscoveredDevice? device)
        {
            if (device == null) return;
            if (device.Status == "Registered")
            {
                StatusText = $"{device.DeviceName} is already registered.";
                return;
            }

            var win = new AegentVMS.WPF.Windows.DeviceRegistrationWindow(
                "P3000Setup", device.DeviceID, device.DeviceName)
            {
                Owner = ModernAlert.GetOwner()
            };
            win.ShowDialog();
            RefreshDevices();
        }

        private void EditDevice(DiscoveredDevice? device)
        {
            if (device == null) return;
            if (!int.TryParse(device.DeviceItemID, out int itemId) || itemId == 0)
            {
                StatusText = "No registered device item to edit.";
                return;
            }

            StatusText = $"Editing {device.DeviceName}…";
            var win = new AegentVMS.WPF.Windows.DeviceRegistrationWindow("EditDevice", itemId)
            {
                Owner = ModernAlert.GetOwner()
            };
            win.ShowDialog();
            RefreshDevices();
        }

        // ── Network scan ──────────────────────────────────────────────────────

        private void InitializeCameraTable()
        {
            _dtCameraList.Columns.Add("Model");
            _dtCameraList.Columns.Add("DeviceID");
            _dtCameraList.Columns.Add("DeviceName");
            _dtCameraList.Columns.Add("UserOnDevice");
            _dtCameraList.Columns.Add("IPAddress");
            _dtCameraList.Columns.Add("LiveAddress");
            _dtCameraList.Columns.Add("Status");
            _dtCameraList.Columns.Add("DeviceItemID");
        }

        public async Task ScanAsync()
        {
            try
            {
                IsScanning = true;
                StatusText = "Scanning network for P3000 devices…";
                _allDevices.Clear();
                DiscoveredDevices.Clear();
                _dtCameraList.Rows.Clear();

                List<SysIPAddress> gateways = GetDefaultGateways();
                if (gateways.Count == 0)
                {
                    StatusText = "No network gateway found.";
                    return;
                }

                await Task.Run(async () =>
                {
                    foreach (var gw in gateways)
                    {
                        try
                        {
                            var activeIPs = await ScanNetworkAsync(gw, _timeoutMs, 30);
                            if (activeIPs.Count > 0)
                                await GetConnectedIPsAsync(activeIPs);
                        }
                        catch (Exception ex)
                        {
                            _biz.LogError("P3000SetupView.ScanAsync gateway loop: " + ex.Message);
                        }
                    }
                });

                if (_dtCameraList.Rows.Count > 0)
                {
                    string[] deviceIds = new string[_dtCameraList.Rows.Count];
                    int idx = 0;
                    foreach (DataRow dr in _dtCameraList.Rows)
                        deviceIds[idx++] = Convert.ToString(dr["DeviceID"]);

                    DataTable dtReg = _biz.GetRegisteredDevices(UserSession.CustomerID, deviceIds);
                    if (dtReg != null && dtReg.Rows.Count > 0)
                    {
                        foreach (DataRow reg in dtReg.Rows)
                        {
                            foreach (DataRow cam in _dtCameraList.Rows)
                            {
                                if (!string.Equals(Convert.ToString(cam["DeviceID"]),
                                                   Convert.ToString(reg["DeviceID"]),
                                                   StringComparison.OrdinalIgnoreCase)) continue;

                                cam["Status"]       = "Registered";
                                cam["DeviceItemID"] = Convert.ToString(reg["DeviceItemID"]);
                                cam["DeviceName"]   = Convert.ToString(reg["DeviceName"]);

                                string liveXml = Convert.ToString(reg["LiveDetails"]);
                                if (!string.IsNullOrWhiteSpace(liveXml))
                                {
                                    try
                                    {
                                        // May contain a sibling <DeviceDiscovery>
                                        // section — extract just <LiveDetails>.
                                        var xml = LiveDetailsXml.TryGetLiveDetails(liveXml);
                                        if (xml != null)
                                        {
                                            string proto = xml.Element("ProtocolType")?.Value ?? "0";
                                            cam["LiveAddress"] = Convert.ToInt16(proto) == 90
                                                ? xml.Element("SignalServer")?.Value ?? string.Empty
                                                : xml.Element("URL")?.Value          ?? string.Empty;
                                        }
                                    }
                                    catch { /* malformed XML – skip */ }
                                }
                            }
                        }
                    }

                    Application.Current?.Dispatcher.Invoke(() =>
                    {
                        _allDevices.Clear();
                        foreach (DataRow dr in _dtCameraList.Rows)
                        {
                            _allDevices.Add(new DiscoveredDevice
                            {
                                Model        = Convert.ToString(dr["Model"]),
                                DeviceID     = Convert.ToString(dr["DeviceID"]),
                                DeviceName   = Convert.ToString(dr["DeviceName"]),
                                UserOnDevice = Convert.ToString(dr["UserOnDevice"]),
                                IPAddress    = Convert.ToString(dr["IPAddress"]),
                                LiveAddress  = Convert.ToString(dr["LiveAddress"]),
                                Status       = Convert.ToString(dr["Status"]),
                                DeviceItemID = Convert.ToString(dr["DeviceItemID"])
                            });
                        }
                        ApplyFilter();
                    });

                    StatusText = $"Scan complete — {_dtCameraList.Rows.Count} device(s) found.";
                }
                else
                {
                    string alertCaption = string.Empty;
                    string alertMessage = ClsCommon.LoadAlertMessage("P3000Setup", 28, "NoCameraDetect", UserSession.UserCaptions, ref alertCaption);
                    Application.Current?.Dispatcher.Invoke(() =>
                        ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information));
                    StatusText = "Scan complete. No P3000 cameras detected on the network.";
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupView.ScanAsync: " + ex.Message);
                StatusText = "Error during scan: " + ex.Message;
            }
            finally
            {
                IsScanning = false;
            }
        }

        // ── Network helpers ───────────────────────────────────────────────────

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

        private async Task<List<SysIPAddress>> ScanNetworkAsync(SysIPAddress gateway, int timeoutMs, int maxConcurrency)
        {
            var active = new ConcurrentBag<SysIPAddress>();
            string[] parts = gateway.ToString().Split('.');
            string baseIp  = $"{parts[0]}.{parts[1]}.{parts[2]}";
            var tasks = new List<Task>();
            using var sem = new SemaphoreSlim(maxConcurrency);

            for (int i = 1; i <= 254; i++)
            {
                string target = $"{baseIp}.{i}";
                tasks.Add(Task.Run(async () =>
                {
                    await sem.WaitAsync();
                    try
                    {
                        if (await PingAsync(target, timeoutMs))
                            active.Add(SysIPAddress.Parse(target));
                    }
                    finally { sem.Release(); }
                }));
            }
            await Task.WhenAll(tasks);

            var list = new List<SysIPAddress>(active);
            list.Sort((a, b) =>
            {
                int la = int.Parse(a.ToString().Split('.')[3]);
                int lb = int.Parse(b.ToString().Split('.')[3]);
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

        private async Task GetConnectedIPsAsync(List<SysIPAddress> ips)
        {
            foreach (var ip in ips)
            {
                try { await GetCameraInfoByIPAsync(ip.ToString()); }
                catch (Exception ex) { _biz.LogError("GetConnectedIPsAsync: " + ex.Message); }
            }
        }

        private Task GetCameraInfoByIPAsync(string ip)
        {
            return Task.Run(() =>
            {
                try
                {
                    // Use InvariantCulture so the decimal separator is always '.'
                    // (a locale with comma separator would produce "0,2" which curl rejects)
                    string timeoutArg = (_timeoutMs / 1000.0)
                        .ToString(System.Globalization.CultureInfo.InvariantCulture);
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
                        // Read stdout then stderr synchronously — same pattern as WinForms.
                        // Must read stderr before WaitForExit; otherwise the stderr pipe buffer
                        // can fill and the process hangs, preventing stdout from being returned.
                        output   = proc.StandardOutput.ReadToEnd();
                        string _ = proc.StandardError.ReadToEnd();
                        exitCode = proc.ExitCode;
                    }

                    if (exitCode != 0 || string.IsNullOrWhiteSpace(output)) return;

                    var (isCamera, model, user) = ParseCameraResponse(output);
                    if (!isCamera) return;

                    lock (_lock)
                    {
                        string[] modelParts = model.Split('-');
                        string deviceId = modelParts.Length > 1 ? modelParts[1].Trim() : model;

                        DataRow dr = _dtCameraList.NewRow();
                        dr["Model"]        = model;
                        dr["DeviceID"]     = deviceId;
                        dr["DeviceName"]   = deviceId;
                        dr["UserOnDevice"] = user ?? string.Empty;
                        dr["IPAddress"]    = ip;
                        dr["LiveAddress"]  = string.Empty;
                        dr["Status"]       = "Un-Registered";
                        dr["DeviceItemID"] = string.Empty;
                        _dtCameraList.Rows.Add(dr);
                    }
                }
                catch (Exception ex)
                {
                    _biz.LogError($"GetCameraInfoByIPAsync {ip}: " + ex.Message);
                }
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
    }

    // ── DiscoveredDevice (moved here from P3000SetupViewModel) ────────────────

    public class DiscoveredDevice : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set { if (_isSelected != value) { _isSelected = value; OnPropertyChanged(); } }
        }

        public string DeviceName   { get; set; } = string.Empty;
        public string IPAddress    { get; set; } = string.Empty;
        public string Status       { get; set; } = string.Empty;
        public string Model        { get; set; } = string.Empty;
        public string DeviceID     { get; set; } = string.Empty;
        public string UserOnDevice { get; set; } = string.Empty;
        public string LiveAddress  { get; set; } = string.Empty;
        public string DeviceItemID { get; set; } = string.Empty;

        public bool IsRegistered   => string.Equals(Status, "Registered", StringComparison.OrdinalIgnoreCase);
        public bool IsUnRegistered => !IsRegistered;
    }
}
