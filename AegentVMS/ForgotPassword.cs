using AegentVMS.DAL;
using AegentCamApp;
using AegentDataLibrary.DataModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;
using AegentVMS.BAL;
using AegentVMS.Common;
using System.IO;


namespace AegentVMS
{
    public partial class ForgotPassword : Form
    {
        //private bool _isProcessingEmailUnfocus = false;
        public ForgotPassword()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "ForgotPassword");
            string headervalue = ClsCommon.LoadFormHeaderValue("ForgotPassword", 39, "FormForgotPassword", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            txtEmail.Leave += txtEmail_Leave;
            this.AutoScroll = true;
        }
        private void txtEmail_Leave(object sender, EventArgs e)
        {
            if (!IsValidEmail(txtEmail.Text))
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ForgotPassword", 28, "ValidEmail", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                 txtEmail.Focus(); // Set focus back to the txtEmail textbox
            }
        }
        // Email validation method
        private bool IsValidEmail(string email)
        {
            string emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(email, emailPattern);
        }
        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                AlertMessage = ClsCommon.LoadAlertMessage("ForgotPassword", 28, "UserNameRequired", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                 return;
            }
            if (string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                AlertMessage = ClsCommon.LoadAlertMessage("ForgotPassword", 28, "EmailRequired", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                 return;
            }

            if (txtPassword.Text != lblRetypePassword.Text)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("ForgotPassword", 28, "PasswordsMismatch", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                  return;
            }

            string strUserName = txtUserName.Text;
            string strUserEmail = txtEmail.Text;
            string strPassword = txtPassword.Text;
            string strRetypePassword = txtRetypePassword.Text;

            // Check if username already exists
              AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            bool IsValidateUser = commonService.ValidateUserNameEmail(strUserName, strUserEmail);

            if (IsValidateUser)
            {
                UpdateUserPassword UserDetails = new UpdateUserPassword
                {
                    UserName = strUserName,
                    UserEmail = strUserEmail,
                    PassWord = strPassword
                };

                var isUpdated = commonService.UpdateUserPassword(UserDetails);
                if (isUpdated)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ForgotPassword", 28, "PasswordUpdate", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                     
                    this.Hide();
                    Login loginForm = new Login();
                    loginForm.Show();
                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ForgotPassword", 28, "PasswordUpdateFail", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                //try
                //{
                //    // Define the SMTP client
                //    SmtpClient smtpClient = new SmtpClient("smtp.gmail.com")
                //    {
                //        Port = 587, // SMTP port for Gmail
                //        Credentials = new NetworkCredential("alagarbcs@gmail.com", ""),
                //        EnableSsl = true // Enable SSL
                //    };

                //    // Define the email message
                //    MailMessage mail = new MailMessage
                //    {
                //        From = new MailAddress("alagarsamy@triton.com"), // Sender's email
                //        Subject = "Password Details",
                //        Body = "Password :" + strPassword,
                //        IsBodyHtml = false // Set to true if the email body contains HTML
                //    };
                //    mail.To.Add("alagarsamy_rajendren@outlook.com"); // Recipient's email

                //    // Send the email
                //    smtpClient.Send(mail);
                //    DisplayAlert("Alert", "Email sent successfully.", "OK");
                //    return; 
                //}
                //catch (Exception ex)
                //{
                //    Console.WriteLine($"Error sending email: {ex.Message}");
                //}
            }
            else
            {
                AlertMessage = ClsCommon.LoadAlertMessage("ForgotPassword", 28, "ValidUsernameEmail", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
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
                AlertMessage = ClsCommon.LoadAlertMessage("ForgotPassword", 28, "HidingForms", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
