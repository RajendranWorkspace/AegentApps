using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace AegentVMS.WPF.Windows
{
    public partial class ChangePasswordDialog : Window
    {
        private readonly AegentBusinessAccess _biz;

        public ChangePasswordDialog()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            LoadCaptions();
        }

        // ── Caption loading ───────────────────────────────────────────────────
        // Mirrors WinForms ChangePassword constructor:
        //   ClsCommon.LoadCaption(this, UserSession.UserCaptions, "UpdatePassword");
        //   this.Text = ClsCommon.LoadFormHeaderValue("UpdatePassword", 39, "FormUpdatePassword", ...);
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — labels/buttons found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "UpdatePassword");

                // CaptionType=39 — window/header title
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "UpdatePassword", "FormUpdatePassword", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header))
                //{
                //    Title = header;
                //    if (lblHeaderChangePassword != null) lblHeaderChangePassword.Text = header;
                //}
            }
            catch (Exception ex)
            {
                _biz.LogError("ChangePasswordDialog LoadCaptions: " + ex.Message);
            }
        }

        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        // Mirrors WinForms btnCancel_Click — Hide() wrapped in try/catch with the
        // "HidingForms" caption alert on failure.
        private void Close_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Close();
            }
            catch (Exception ex)
            {
                _biz.LogError("Error occurred while hiding the form: " + ex.Message);
                string alertCap = string.Empty;
                string alertMsg = ClsCommon.LoadAlertMessage(
                    "UpdatePassword", 28, "HidingForms", UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Error occurred while hiding the form.";
                ModernAlert.Show(alertMsg + " " + ex.Message, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            string alertCap = string.Empty;
            string alertMsg = string.Empty;

            // Validate — all fields required
            if (string.IsNullOrWhiteSpace(txtCurrent.Password) ||
                string.IsNullOrWhiteSpace(txtNew.Password) ||
                string.IsNullOrWhiteSpace(txtConfirm.Password))
            {
                alertMsg = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "UpdateRequired",
                    UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "All fields are required.";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Validate — passwords match
            if (txtNew.Password != txtConfirm.Password)
            {
                alertMsg = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "PasswordsMismatch",
                    UserSession.UserCaptions, ref alertCap);
                if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "New passwords do not not match.";
                ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Step 1: verify current password
                var loginRequest = new LoginRequest { Password = txtCurrent.Password };
                var userDetails = await Task.Run(() => _biz.ValidateUserByID(loginRequest));

                if (userDetails == null)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "InvalidCredentials",
                        UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Current password is incorrect.";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Step 2: update the password
                var updateRequest = new UpdateUserPassword
                {
                    UserID   = UserSession.UserID,
                    PassWord = txtNew.Password
                };
                bool isUpdated = await Task.Run(() => _biz.UpdateUserPasswordByID(updateRequest));

                if (isUpdated)
                {
                    alertMsg = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "PasswordUpdate",
                        UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Password updated successfully.";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Information);

                    Close();

                    // Logout: close MainWindow, show LoginWindow
                    foreach (Window w in Application.Current.Windows)
                    {
                        if (w is MainWindow main)
                        {
                            new LoginWindow().Show();
                            main.Close();
                            break;
                        }
                    }
                }
                else
                {
                    alertMsg = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "PasswordUpdateFail",
                        UserSession.UserCaptions, ref alertCap);
                    if (string.IsNullOrWhiteSpace(alertMsg)) alertMsg = "Failed to update password. Please try again.";
                    ModernAlert.Show(alertMsg, alertCap, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("ChangePassword: " + ex.Message);
                ModernAlert.Show("Error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
