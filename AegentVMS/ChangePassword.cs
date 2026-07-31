using AegentCamApp;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace AegentVMS
{
    public partial class ChangePassword : Form
    {
        public ChangePassword()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "UpdatePassword");
            string headervalue = ClsCommon.LoadFormHeaderValue("UpdatePassword", 39, "FormUpdatePassword", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(txtCurrentPwd.Text) || string.IsNullOrWhiteSpace(txtNewPassword.Text) || string.IsNullOrWhiteSpace(txtRetypeNewPassword.Text))
            {
                AlertMessage = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "UpdateRequired", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
         
            if (txtNewPassword.Text != txtRetypeNewPassword.Text)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "PasswordsMismatch", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LoginRequest loginRequest = new LoginRequest
            {
                Password = txtCurrentPwd.Text,
            };
            var userLoginDetails = commonService.ValidateUserByID(loginRequest);

            if (userLoginDetails != null)
            {


                UpdateUserPassword UserDetails = new UpdateUserPassword
                {
                    UserID = UserSession.UserID,
                    PassWord= txtNewPassword.Text
                };

                var isUpdated = commonService.UpdateUserPasswordByID(UserDetails);
                if (isUpdated)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "PasswordUpdate", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    this.Hide();
                    // Close HomeForm (main window)
                    foreach (Form form in Application.OpenForms)
                    {
                        if (form is HomeForm)
                        {
                            form.Close();
                            form.Dispose();
                            break;
                        }
                    }

                    Login loginForm = new Login();
                    loginForm.Show();
                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "PasswordUpdateFail", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            else
            {
                AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                AlertMessage = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "InvalidCredentials", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            try
            {
                this.Hide();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while hiding the form: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("UpdatePassword", 28, "HidingForms", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
