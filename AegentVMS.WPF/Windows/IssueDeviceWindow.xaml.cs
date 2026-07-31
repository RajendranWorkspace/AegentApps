using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using System;
using System.Linq;
using System.Windows;

namespace AegentVMS.WPF.Windows
{
    /// <summary>
    /// WPF equivalent of WinForms IssueDevice.
    /// Camera combo + User combo + Start DateTimePicker → InsertUpdateDeviceUser.
    /// </summary>
    public partial class IssueDeviceWindow : Window
    {
        private readonly AegentBusinessAccess _biz;
        public bool WasIssued { get; private set; }

        public IssueDeviceWindow()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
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

                // Default start date = now (mirrors WinForms DTPStartdate.Value = DateTime.Now)
                dtpStartDate.SelectedDateTime = DateTime.Now;

                LoadCameraCombo();
                LoadUserCombo();
            }
            catch (Exception ex)
            {
                _biz.LogError("IssueDeviceWindow Load: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("IssueDevice", 28, "LoadingDeviceDetails",
                    UserSession.UserCaptions, ref cap);
                ModernAlert.Show(
                    (string.IsNullOrWhiteSpace(msg) ? "Error loading form: " : msg + " ") + ex.Message,
                    cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Captions ─────────────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "IssueDevice");
                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "IssueDevice", "FormIssueDevice", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header))
                {
                    Title = header;
                }
            }
            catch { /* non-fatal */ }
        }

        // ── Camera ComboBox ───────────────────────────────────────────────────

        private void LoadCameraCombo()
        {
            var devices = _biz.GetDevices(UserSession.CustomerID, UserSession.UserID);
            var list = (devices ?? Enumerable.Empty<DeviceDetails>())
                .Select(d => new { d.DeviceItemID, d.DeviceName })
                .GroupBy(d => d.DeviceItemID)
                .Select(g => g.First())
                .ToList();

            cbCamera.ItemsSource       = list;
            cbCamera.SelectedValuePath = "DeviceItemID";
            if (list.Any()) cbCamera.SelectedIndex = 0;
        }

        // ── User ComboBox ─────────────────────────────────────────────────────

        private void LoadUserCombo()
        {
            var users = _biz.GetUsers(UserSession.CustomerID);
            cbUser.ItemsSource       = users;
            cbUser.SelectedValuePath = "UserID";
            if (users != null && users.Any()) cbUser.SelectedIndex = 0;
        }

        // ── Issue Device ──────────────────────────────────────────────────────

        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;
            try
            {
                // Role gate re-checked here too — this window's only current opener
                // (btnIssueDevice on SearchDeviceView) is already gated on Create, but
                // check again so a future caller can't reach this without permission.
                if (!ClsRoleAccessControl.CanCreate("SearchDevice")) return;

                // Validate selections
                if (cbCamera.SelectedItem == null || cbUser.SelectedItem == null)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("IssueDevice", 28, "ValidDeviceUser",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg)
                            ? "Please select a Camera and a User." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                dynamic selectedDevice = cbCamera.SelectedItem;
                dynamic selectedUser   = cbUser.SelectedItem;

                var request = new DeviceUserRequest
                {
                    DeviceItemID = Convert.ToInt32(selectedDevice.DeviceItemID),
                    UserID       = Convert.ToInt32(selectedUser.UserID),
                    StartDate    = dtpStartDate.SelectedDateTime ?? DateTime.Now,
                    EndDate      = null,
                    IsActive     = true
                };

                int result = _biz.InsertUpdateDeviceUser(request, out string errorMessage);

                if (result == 1)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("IssueDevice", 28, "DeviceIssued",
                        UserSession.UserCaptions, ref alertCap);
                    ModernAlert.Show(
                        string.IsNullOrWhiteSpace(alertMsg) ? "Device issued successfully." : alertMsg,
                        alertCap, MessageBoxButton.OK, MessageBoxImage.Information);

                    WasIssued    = true;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    if (errorMessage == "DeviceAlreadyIssued")
                    {
                        alertMsg = ClsCommon.LoadAlertMessage("IssueDevice", 28, "DeviceAlreadyIssued",
                            UserSession.UserCaptions, ref alertCap);
                        ModernAlert.Show(
                            string.IsNullOrWhiteSpace(alertMsg)
                                ? "This device is already issued." : alertMsg,
                            alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    else
                    {
                        ModernAlert.Show(
                            string.IsNullOrWhiteSpace(errorMessage)
                                ? "Failed to issue device." : errorMessage,
                            "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("IssueDeviceWindow Submit: " + ex.Message);
                alertMsg = ClsCommon.LoadAlertMessage("IssueDevice", 28, "ErrorOccured",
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
            catch (Exception ex) { _biz.LogError("IssueDeviceWindow Cancel: " + ex.Message); }
        }
    }
}
