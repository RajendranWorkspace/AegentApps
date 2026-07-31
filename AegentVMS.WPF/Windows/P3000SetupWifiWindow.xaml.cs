using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;

namespace AegentVMS.WPF.Windows
{
    public partial class P3000SetupWifiWindow : Window
    {
        // ── Row model for the DataGrid ─────────────────────────────────────
        public class WifiDeviceRow : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler? PropertyChanged;
            private void OnPropertyChanged([CallerMemberName] string? name = null)
                => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

            public string Model       { get; set; } = string.Empty;
            public string DeviceID    { get; set; } = string.Empty;
            public string DeviceName  { get; set; } = string.Empty;
            public string IPAddress   { get; set; } = string.Empty;
            public string LiveAddress { get; set; } = string.Empty;
            public string Status      { get; set; } = string.Empty;

            private string _wifiAddress = string.Empty;
            public string WifiAddress   // editable — notifies grid on change
            {
                get => _wifiAddress;
                set { if (_wifiAddress != value) { _wifiAddress = value; OnPropertyChanged(); } }
            }
        }

        // ── Public input property — set by caller ─────────────────────────
        public DataTable SelectedCameras { get; set; } = new DataTable();

        private readonly ObservableCollection<WifiDeviceRow> _rows = new();
        private readonly AegentBusinessAccess _biz;

        public P3000SetupWifiWindow()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            CameraListdataGridView.ItemsSource = _rows;

            // Load captions
            try
            {
                if (UserSession.UserCaptions != null)
                {
                    ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "P3000SetupIPForm");
                    string header = ClsCommon.LoadFormHeaderValueWPF(
                        "P3000SetupIPForm", "P3000SetupIPForm", UserSession.UserCaptions);
                    if (!string.IsNullOrWhiteSpace(header))
                    {
                        Title = header;
                    }
                    ClsCommon.LoadDataGridViewHeadersWPF(CameraListdataGridView, "P3000SetupIPForm", 32, "SearchDevice", UserSession.UserCaptions);
                }
            }
            catch { /* captions not critical */ }
        }

        // ── Window loaded ─────────────────────────────────────────────────

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadGatewayAndSSID();
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupWifiWindow.Window_Loaded: " + ex.Message);
            }
        }

        // ── Load gateways and available SSIDs ─────────────────────────────

        private void LoadGatewayAndSSID()
        {
            try
            {
                var gateways = new List<string>();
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
                        if (!gateways.Contains(s)) gateways.Add(s);
                    }
                }

                GatewaycomboBox.ItemsSource = gateways;

                if (gateways.Count > 0)
                {
                    GatewaycomboBox.SelectedIndex = 0;
                    AutoFillIPRange(gateways[0]);
                    LoadSSIDs(gateways[0]);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupWifiWindow.LoadGatewayAndSSID: " + ex.Message);
            }
        }

        private void LoadSSIDs(string gatewayIP)
        {
            try
            {
                var ssids = GetAvailableSSIDs();
                SSIDcomboBox.ItemsSource = ssids;
                if (ssids.Count > 0) SSIDcomboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupWifiWindow.LoadSSIDs: " + ex.Message);
            }
        }

        private static List<string> GetAvailableSSIDs()
        {
            // Mirror WinForms GatewayWiFiScanner: return only the currently connected SSID.
            var ssids = new List<string>();
            try
            {
                string current = GetCurrentSSID();
                if (!string.IsNullOrWhiteSpace(current))
                    ssids.Add(current);
            }
            catch { /* netsh not available — return empty */ }
            return ssids;
        }

        private static string GetCurrentSSID()
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName               = "netsh",
                    Arguments              = "wlan show interfaces",
                    UseShellExecute        = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow         = true
                };
                using var proc = Process.Start(psi)!;
                string output = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();
                var m = Regex.Match(output, @"^\s*SSID\s*:\s*(.+)$", RegexOptions.Multiline);
                return m.Success ? m.Groups[1].Value.Trim() : string.Empty;
            }
            catch { return string.Empty; }
        }

        // ── Auto-fill IP range from gateway ───────────────────────────────

        private void AutoFillIPRange(string gateway)
        {
            try
            {
                var ip = IPAddress.Parse(gateway);
                byte[] b = ip.GetAddressBytes();
                b[3] = 1;
                txtStartIP.Text = new IPAddress(b).ToString();

                int camCount = _rows.Count > 0 ? _rows.Count
                             : SelectedCameras?.Rows.Count ?? 1;
                b[3] = (byte)camCount;
                txtEndIP.Text = new IPAddress(b).ToString();
            }
            catch { /* bad gateway — skip */ }
        }

        // ── Gateway selection changed ──────────────────────────────────────

        private void GatewaycomboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (GatewaycomboBox.SelectedItem is string gw)
            {
                AutoFillIPRange(gw);
                LoadSSIDs(gw);
            }
        }

        // ── Generate IP ───────────────────────────────────────────────────

        private void btnGenerateIP_Click(object sender, RoutedEventArgs e)
        {
            string alertCaption = string.Empty;
            string alertMessage;
            try
            {
                if (GatewaycomboBox.SelectedItem == null)
                {
                    alertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28, "SelectGateway", UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please select a gateway first.";
                    ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string gateway = GatewaycomboBox.SelectedItem.ToString()!;

                // Parse start/end last octet
                int startOctet = ParseLastOctet(txtStartIP.Text);
                int endOctet   = ParseLastOctet(txtEndIP.Text);

                if (startOctet < 0 || endOctet < 0 || startOctet > endOctet)
                {
                    alertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28, "InvalidIPRange", UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Invalid IP range. Please check Start and End IP.";
                    ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Build generated IP list
                byte[] baseBytes = IPAddress.Parse(gateway).GetAddressBytes();
                var ips = new List<string>();
                for (int i = startOctet; i <= endOctet; i++)
                {
                    byte[] b = (byte[])baseBytes.Clone();
                    b[3] = (byte)i;
                    ips.Add(new IPAddress(b).ToString());
                }

                // Populate grid from selected cameras
                _rows.Clear();
                if (SelectedCameras != null)
                {
                    int idx = 0;
                    foreach (DataRow dr in SelectedCameras.Rows)
                    {
                        _rows.Add(new WifiDeviceRow
                        {
                            Model       = dr["Model"]?.ToString()       ?? string.Empty,
                            DeviceID    = dr["DeviceID"]?.ToString()    ?? string.Empty,
                            DeviceName  = dr["DeviceName"]?.ToString()  ?? string.Empty,
                            IPAddress   = dr["IPAddress"]?.ToString()   ?? string.Empty,
                            LiveAddress = dr["LiveAddress"]?.ToString() ?? string.Empty,
                            Status      = dr["Status"]?.ToString()      ?? string.Empty,
                            WifiAddress = idx < ips.Count ? ips[idx] : string.Empty
                        });
                        idx++;
                    }
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupWifiWindow.btnGenerateIP_Click: " + ex.Message);
                string alertCaption2 = string.Empty;
                string alertMessage2 = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28, "ErrorReadingGrid", UserSession.UserCaptions, ref alertCaption2);
                if (string.IsNullOrWhiteSpace(alertMessage2)) alertMessage2 = "Error generating IPs: ";
                ModernAlert.Show(alertMessage2 + ex.Message, alertCaption2, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static int ParseLastOctet(string ipText)
        {
            if (string.IsNullOrWhiteSpace(ipText)) return -1;
            int dot = ipText.LastIndexOf('.');
            string part = dot >= 0 ? ipText.Substring(dot + 1) : ipText;
            return int.TryParse(part, out int v) ? v : -1;
        }

        // ── Save Wifi Address — mirrors WinForms btnSubmit_Click exactly ────

        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            // Role gate re-checked here too — this window's opener (btnSetWIFIIP on
            // P3000SetupView) is already gated on Update via its RelayCommand, but check
            // again so a future caller can't reach this without permission.
            if (!ClsRoleAccessControl.CanUpdate("P3000Setup")) return;

            string alertCaption = string.Empty;
            string alertMessage = string.Empty;
            bool isSuccess = false;
            string result  = string.Empty;   // shared like WinForms — persists across steps

            try
            {
                // Commit any in-progress DataGrid cell edit
                CameraListdataGridView.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);

                // ── Validate WiFi password ────────────────────────────────
                if (string.IsNullOrWhiteSpace(txtWifiPassword.Text))
                {
                    alertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28,
                        "ValidateWifiPassword", UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage))
                        alertMessage = "Wi-Fi Password cannot be empty.";
                    ModernAlert.Show(alertMessage, alertCaption,
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtWifiPassword.Focus();
                    return;
                }

                // ── Validate all rows have a WifiAddress ──────────────────
                foreach (var row in _rows)
                {
                    if (string.IsNullOrEmpty(row.WifiAddress))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28,
                            "ValidateWifiAddress", UserSession.UserCaptions, ref alertCaption);
                        if (string.IsNullOrWhiteSpace(alertMessage))
                            alertMessage = "WifiAddress cannot be empty.";
                        ModernAlert.Show(alertMessage, alertCaption,
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                string ssid    = SSIDcomboBox.SelectedItem?.ToString() ?? SSIDcomboBox.Text;
                string gateway = GatewaycomboBox.SelectedItem?.ToString() ?? string.Empty;

                // ── Process each camera row ───────────────────────────────
                foreach (var row in _rows)
                {
                    int statuscode = 0;

                    var objclscamera    = new ClsCameraSettings();
                    var objsettingsinfo = new CameraSettings();
                    objsettingsinfo.AccessToken = UserSession.P3000AccessToken;

                    // Step 1: admin-set (over existing ethernet IP)
                    objsettingsinfo.SettingType = "admin-set";
                    objsettingsinfo.Enable      = "true";
                    objsettingsinfo.IPAddress   = row.IPAddress;
                    isSuccess = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                    if (isSuccess)
                    {
                        result = string.Empty; statuscode = 0;

                        // Step 2: wifi-setstatic
                        objsettingsinfo.SettingType = "wifi-setstatic";
                        objsettingsinfo.ssid        = ssid;
                        objsettingsinfo.password    = txtWifiPassword.Text;
                        objsettingsinfo.ip          = row.WifiAddress;
                        objsettingsinfo.gateway     = gateway;
                        objsettingsinfo.dns         = string.Empty;
                        objsettingsinfo.Enable      = "true";
                        isSuccess = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                        if (isSuccess)
                        {
                            result = string.Empty; statuscode = 0;

                            // Step 3: RTSP enable
                            objsettingsinfo.SettingType = "RTSP";
                            objsettingsinfo.Enable      = "true";
                            isSuccess = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                            if (isSuccess)
                            {
                                // Step 4: Update LiveDetails in DB
                                string rtspUrl    = "rtsp://" + row.WifiAddress + ":8551/all";
                                var liveDetailsObj = new XElement("LiveDetails",
                                    new XElement("ProtocolType", 19),
                                    new XElement("URL",      rtspUrl),
                                    new XElement("Username", string.Empty),
                                    new XElement("Password", string.Empty));
                                string liveDetails = liveDetailsObj.ToString(SaveOptions.DisableFormatting);
                                _biz.UpdateDeviceLiveDetails(UserSession.CustomerID, row.DeviceID, liveDetails);
                            }
                            else
                            {
                                if (statuscode == 500)
                                {
                                    // Retry RTSP: disable then re-enable
                                    result = string.Empty; statuscode = 0;
                                    objsettingsinfo.SettingType = "RTSP";
                                    objsettingsinfo.Enable      = "false";
                                    objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                                    result = string.Empty; statuscode = 0;
                                    objsettingsinfo.SettingType = "RTSP";
                                    objsettingsinfo.Enable      = "true";
                                    isSuccess = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                                    if (isSuccess)
                                    {
                                        string rtspUrl    = "rtsp://" + row.WifiAddress + ":8551/all";
                                        var liveDetailsObj = new XElement("LiveDetails",
                                            new XElement("ProtocolType", 19),
                                            new XElement("URL",      rtspUrl),
                                            new XElement("Username", string.Empty),
                                            new XElement("Password", string.Empty));
                                        string liveDetails = liveDetailsObj.ToString(SaveOptions.DisableFormatting);
                                        _biz.UpdateDeviceLiveDetails(UserSession.CustomerID, row.DeviceID, liveDetails);
                                    }
                                }
                            }
                        }
                    }
                }

                // ── Result ────────────────────────────────────────────────
                if (isSuccess)
                {
                    alertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28,
                        "CameralistSuccess", UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage))
                        alertMessage = "Camera list processed successfully!";
                    ModernAlert.Show(alertMessage, alertCaption,
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    alertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28,
                        "CameralistError", UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage))
                        alertMessage = "Failed to set the WIFI settings for the Camera list. Error:";
                    // Append result string exactly as WinForms does
                    ModernAlert.Show(alertMessage + result, alertCaption,
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupWifiWindow.btnSubmit_Click: " + ex.Message);
                alertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28,
                    "ErrorReadingGrid", UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(alertMessage))
                    alertMessage = "Error reading grid: ";
                ModernAlert.Show(alertMessage + ex.Message, alertCaption,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // ── WifiAddress TextBox lost-focus validation ─────────────────────
        // Called by each WifiAddress TextBox inside the DataGrid CellTemplate.

        internal void WifiAddressTextBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is not System.Windows.Controls.TextBox tb) return;
            if (!string.IsNullOrWhiteSpace(tb.Text)) return;

            string alertCaption = string.Empty;
            string alertMessage = ClsCommon.LoadAlertMessage("P3000SetupIPForm", 28,
                "ValidateWifiAddress", UserSession.UserCaptions, ref alertCaption);
            if (string.IsNullOrWhiteSpace(alertMessage))
                alertMessage = "WifiAddress cannot be empty.";
            ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
            tb.Focus();   // return focus to the offending field
        }

        // ── Cancel ────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
