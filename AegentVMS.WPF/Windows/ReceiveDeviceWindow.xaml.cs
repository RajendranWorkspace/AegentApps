using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using System;
using System.Windows;

namespace AegentVMS.WPF.Windows
{
    /// <summary>
    /// DTO passed from the search grid row to this window.
    /// </summary>
    public class ReceiveDeviceInfo
    {
        public int?     DeviceUserID { get; set; }
        public int      DeviceItemID { get; set; }
        public string   DeviceName   { get; set; } = string.Empty;
        public int      UserID       { get; set; }
        public string   IssuedTo     { get; set; } = string.Empty;
        public string   InternalNo   { get; set; } = string.Empty;
        public DateTime StartDate    { get; set; }
    }

    /// <summary>
    /// WPF equivalent of WinForms ReceiveDevice.
    /// All fields are read-only; Submit sets EndDate = DateTime.Now → InsertUpdateDeviceUser.
    /// </summary>
    public partial class ReceiveDeviceWindow : Window
    {
        private readonly ReceiveDeviceInfo _info;
        private readonly AegentBusinessAccess _biz;

        // The receive time is captured when the window opens (mirrors DTPenddate default = DateTime.Now)
        private readonly DateTime _endDate = DateTime.Now;

        public ReceiveDeviceWindow(ReceiveDeviceInfo info)
        {
            InitializeComponent();
            _info = info;
            _biz  = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);
        }

        // ── Load ─────────────────────────────────────────────────────────────

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();

                // Populate read-only display fields (mirrors WinForms Enabled = false fields)
                txtDeviceName.Text = _info.DeviceName;
                txtUser.Text       = _info.IssuedTo;
                txtStartDate.Text  = _info.StartDate.ToString("MM/dd/yyyy hh:mm tt");
                txtEndDate.Text    = _endDate.ToString("MM/dd/yyyy hh:mm tt");
            }
            catch (Exception ex)
            {
                _biz.LogError("ReceiveDeviceWindow Load: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("ReceiveDevice", 28, "ReceiveDeviceForm",
                    UserSession.UserCaptions, ref cap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error: " : msg + " ") + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Captions ─────────────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ReceiveDevice");
                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "ReceiveDevice", "FormReceiveDevice", UserSession.UserCaptions);

                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }

            }
            catch { /* non-fatal */ }
        }

        // ── Submit ────────────────────────────────────────────────────────────

        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                // Role gate re-checked here too — this window's only current opener
                // (colReceiveDevice on SearchDeviceView) is already gated on Create, but
                // check again so a future caller can't reach this without permission.
                if (!ClsRoleAccessControl.CanCreate("SearchDevice")) return;

                var request = new DeviceUserRequest
                {
                    DeviceItemID = _info.DeviceItemID,
                    DeviceUserID = _info.DeviceUserID,
                    UserID       = _info.UserID,
                    StartDate    = _info.StartDate,
                    EndDate      = _endDate,    // DateTime.Now — mirrors DTPenddate.Value
                    IsActive     = false
                };

                int result = _biz.InsertUpdateDeviceUser(request, out string errorMessage);

                if (result == 1)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("ReceiveDevice", 28, "DeviceReceived",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Device received successfully." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Information);

                    DialogResult = true;
                    Close();
                }
                else
                {
                    alertMsg = ClsCommon.LoadAlertMessage("ReceiveDevice", 28, "Error",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg)
                            ? (string.IsNullOrWhiteSpace(errorMessage) ? "Failed to receive device." : errorMessage)
                            : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("ReceiveDeviceWindow Submit: " + ex.Message);
                alertMsg = ClsCommon.LoadAlertMessage("ReceiveDevice", 28, "SubmitDevice",
                    UserSession.UserCaptions, ref alertCap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(alertMsg) ? "Error: " : alertMsg + " ") + ex.Message,
                    alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Cancel ────────────────────────────────────────────────────────────

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = false; Close(); }
            catch (Exception ex) { _biz.LogError("ReceiveDeviceWindow Cancel: " + ex.Message); }
        }
    }
}
