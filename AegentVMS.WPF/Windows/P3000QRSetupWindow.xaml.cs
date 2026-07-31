using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Windows;
using AegentVMS.BAL;
using AegentVMS.WPF.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.Common;
using AegentDataLibrary.DataModels;

namespace AegentVMS.WPF.Windows
{
    public partial class P3000QRSetupWindow : Window
    {
        // ── Row model for the DataGrid ─────────────────────────────────────
        public class QRDeviceRow
        {
            public string Model       { get; set; } = string.Empty;
            public string DeviceID    { get; set; } = string.Empty;
            public string DeviceName  { get; set; } = string.Empty;
            public string IPAddress   { get; set; } = string.Empty;
            public string Name        { get; set; } = string.Empty;   // editable
            public string FTPUrl      { get; set; } = string.Empty;
            public string FTPUserID   { get; set; } = string.Empty;
            public string FTPPassword { get; set; } = string.Empty;
        }

        // ── Public input property — set by caller ─────────────────────────
        public DataTable SelectedCameras { get; set; } = new DataTable();

        private readonly ObservableCollection<QRDeviceRow> _rows = new();
        private readonly AegentBusinessAccess _biz;

        public P3000QRSetupWindow()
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
                    ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "P3000QRSetup");
                    string header = ClsCommon.LoadFormHeaderValueWPF(
                        "P3000QRSetup", "FormP3000QRSetup", UserSession.UserCaptions);
                    if (!string.IsNullOrWhiteSpace(header))
                    {
                        Title = header;
                    }
                    ClsCommon.LoadDataGridViewHeadersWPF(CameraListdataGridView, "P3000QRSetup", 32, "SearchDevice", UserSession.UserCaptions);
                }
            }
            catch { /* captions not critical */ }
        }

        // ── Generate ──────────────────────────────────────────────────────

        private void btnGenerate_Click(object sender, RoutedEventArgs e)
        {
            string cap = string.Empty;

            if (string.IsNullOrWhiteSpace(txtQRName.Text))
            {
                string msg = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankDeviceName",
                                 UserSession.UserCaptions, ref cap);
                MessageBox.Show(string.IsNullOrWhiteSpace(msg) ? "Device Name cannot be blank." : msg,
                    cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtQRURL.Text))
            {
                string msg = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankFTPURL",
                                 UserSession.UserCaptions, ref cap);
                MessageBox.Show(string.IsNullOrWhiteSpace(msg) ? "FTP URL cannot be blank." : msg,
                    cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtFTPID.Text))
            {
                string msg = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankUserID",
                                 UserSession.UserCaptions, ref cap);
                MessageBox.Show(string.IsNullOrWhiteSpace(msg) ? "User ID cannot be blank." : msg,
                    cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtFTPPassword.Text))
            {
                string msg = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankPassword",
                                 UserSession.UserCaptions, ref cap);
                MessageBox.Show(string.IsNullOrWhiteSpace(msg) ? "Password cannot be blank." : msg,
                    cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Populate grid from selected cameras
            _rows.Clear();
            if (SelectedCameras != null)
            {
                foreach (DataRow dr in SelectedCameras.Rows)
                {
                    _rows.Add(new QRDeviceRow
                    {
                        Model       = dr["Model"]?.ToString()      ?? string.Empty,
                        DeviceID    = dr["DeviceID"]?.ToString()   ?? string.Empty,
                        DeviceName  = dr["DeviceName"]?.ToString() ?? string.Empty,
                        IPAddress   = dr["IPAddress"]?.ToString()  ?? string.Empty,
                        Name        = txtQRName.Text.Trim(),
                        FTPUrl      = txtQRURL.Text.Trim(),
                        FTPUserID   = txtFTPID.Text.Trim(),
                        FTPPassword = txtFTPPassword.Text.Trim()
                    });
                }
            }
        }

        // ── Save ──────────────────────────────────────────────────────────

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            // Role gate re-checked here too — this window's opener (btnSetupQR on
            // P3000SetupView) is already gated on Update via its RelayCommand, but check
            // again so a future caller can't reach this without permission.
            if (!ClsRoleAccessControl.CanUpdate("P3000Setup")) return;

            string cap = string.Empty;

            // Validate: no blank or duplicate names
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in _rows)
            {
                if (string.IsNullOrWhiteSpace(row.Name))
                {
                    string msg = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "BlankDeviceName",
                                     UserSession.UserCaptions, ref cap);
                    MessageBox.Show(string.IsNullOrWhiteSpace(msg) ? "Device Name cannot be blank." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                if (!names.Add(row.Name))
                {
                    string msg = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "ValidDuplicateName",
                                     UserSession.UserCaptions, ref cap);
                    MessageBox.Show(string.IsNullOrWhiteSpace(msg) ? "Duplicate device names are not allowed." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }

            if (_rows.Count == 0)
            {
                MessageBox.Show("Please click Generate to populate the device list first.",
                    "No Devices", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                bool allOk = SetQRCodeSettings();
                if (allOk)
                {
                    string msg = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "SaveSettingsSuccess",
                                     UserSession.UserCaptions, ref cap);
                    MessageBox.Show(string.IsNullOrWhiteSpace(msg) ? "QR settings saved successfully." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    string msg = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "SaveSettingsFail",
                                     UserSession.UserCaptions, ref cap);
                    MessageBox.Show(string.IsNullOrWhiteSpace(msg) ? "Failed to save QR settings." : msg,
                        cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000QRSetupWindow.btnSave_Click: " + ex.Message);
                string msg = ClsCommon.LoadAlertMessage("P3000QRSetup", 28, "SaveSettingsException",
                                 UserSession.UserCaptions, ref cap);
                MessageBox.Show((string.IsNullOrWhiteSpace(msg) ? "Error: " : msg) + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ── Cancel ────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // ── Core QR settings logic (mirrors WinForms SetQRCodeSettings) ──

        private bool SetQRCodeSettings()
        {
            bool isUpdated = false;
            foreach (var row in _rows)
            {
                int statusCode = 0;
                string strResult = string.Empty;

                var cam = new ClsCameraSettings();
                var info = new CameraSettings
                {
                    AccessToken = UserSession.P3000AccessToken,
                    SettingType = "admin-set",
                    Enable      = "true",
                    IPAddress   = row.IPAddress
                };

                isUpdated = cam.Configuresettings(info, ref strResult, ref statusCode);

                if (isUpdated)
                {
                    info.SettingType = "qrcode-set";
                    info.Enable      = "true";
                    info.name        = row.Name;
                    info.url         = row.FTPUrl;
                    info.id          = row.FTPUserID;
                    info.password    = row.FTPPassword;

                    isUpdated = cam.Configuresettings(info, ref strResult, ref statusCode);
                }
            }
            return isUpdated;
        }
    }
}
