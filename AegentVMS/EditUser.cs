using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;

namespace AegentVMS
{
    public partial class EditUser : Form
    {
        private string unformattedPhoneNumber = "";
        public int UserID { get; set; }
        public string HashSalt { get; set; }
        public string SaltGuid { get; set; }

        public bool IsUserDeactivated { get; set; }
        public EditUser()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "EditUser");
            string headervalue = ClsCommon.LoadFormHeaderValue("EditUser", 39, "FormEditUser", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.Size = new Size(1500, 630);
            txtPassword.PasswordChar = '*';
            txtRetypePass.PasswordChar = '*';
            txtEmail.Leave += txtEmail_Leave;
            txtPhone.Leave += txtPhone_Leave;
            rdoIndividual.Checked = true;
            this.AutoScroll = true;
        }

        private void EditUser_Load(object sender, EventArgs e)
        {
            try
            {

                int UserID = Convert.ToInt32(this.UserID);
                UserDetails userDetails = new UserDetails
                {
                    UserID = UserID
                };

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                userDetails = commonService.GetUserDetails(UserID);
                txtFirstname.Text = userDetails.FirstName;
                txtLastname.Text = userDetails.LastName;
                txtDesignation.Text = userDetails.JobTitle;
                txtEmail.Text = userDetails.Email;
                txtStreetAddress.Text = userDetails.StreetAddress;
                txtCity.Text = userDetails.City;
                txtState.Text = userDetails.State;
                txtZip.Text = userDetails.Zip;
                //txtPhone.Text = userDetails.Phone;
                string phoneNumber = userDetails.Phone;
                if (!string.IsNullOrWhiteSpace(phoneNumber))
                {
                    txtPhone.Text = phoneNumber;

                    //if (phoneNumber.Length == 10)
                    //{
                    //    txtPhone.Text = $"({phoneNumber.Substring(0, 3)})-{phoneNumber.Substring(3, 3)}-{phoneNumber.Substring(6, 4)}";
                    //}
                }
                

                txtUsername.Text = userDetails.Username;
                if (userDetails.UserType == 4)
                {
                    rdoAdmin.Checked = true;
                }
                else
                {
                    rdoUser.Checked = true;
                }

                if (UserID == 1)
                {
                    rdoAdmin.Checked = true;
                    rdoUser.Checked = false;
                    rdoUser.Visible = false;
                }
                txtPassword.Enabled = false;
                txtRetypePass.Enabled = false;
                txtUsername.Enabled = false;
                txtUsername.StateDisabled.Content.Color1 = Color.Black;
                chkIsPassword.Enabled = true;
                SaltGuid= userDetails.SaltGuid.ToString();
                HashSalt = userDetails.HashSalt;
                chkDeActivate.Checked = userDetails.IsActive ? false : true;
                IsUserDeactivated = chkDeActivate.Checked;

            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "LoadingEditUserDetails", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Email validation on txtEmail Leave
        private void txtEmail_Leave(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                if (!IsValidEmail(txtEmail.Text))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "ValidEmail", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtEmail.Focus(); // Set focus back to the txtEmail textbox
                }
            }

        }

        // Phone validation and formatting on txtPhone Leave
        private void txtPhone_Leave(object sender, EventArgs e)
        {
            string phoneNumber = txtPhone.Text;
            if (!string.IsNullOrWhiteSpace(txtPhone.Text))
            {
                //if (Regex.IsMatch(phoneNumber, @"^\d{10}$"))
                //{
                //    unformattedPhoneNumber = phoneNumber;

                //    txtPhone.Text = $"({phoneNumber.Substring(0, 3)})-{phoneNumber.Substring(3, 3)}-{phoneNumber.Substring(6, 4)}";
                //}
                //else
                //{
                //    string AlertCaption = string.Empty;
                //    string AlertMessage = string.Empty;
                //    AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "ValidPhone", UserSession.UserCaptions, ref AlertCaption);
                //    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                //    txtPhone.Focus(); // Set focus back to the txtPhone textbox
                //}

            }

        }

        // Helper method for email validation
        private bool IsValidEmail(string email)
        {
            string emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(email, emailPattern);
        }
        private void btnCancel_Click(object sender, EventArgs e)
        {
            try
            {
                this.Close();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while closing the form in btnCancel_Click: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "ClosingFormError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateUsersLimit()
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                DataTable dtDeviceUserLimit = commonService.ValidateDeviceUserLimit(UserSession.CustomerID);
                int NoofUsers = 0;
                int AvailableUsers = UserSession.NoofUsers;
                if (dtDeviceUserLimit != null)
                {
                    if (dtDeviceUserLimit.Rows.Count > 0)
                    {
                        if (dtDeviceUserLimit.Rows[0]["NoofUsers"] != null)
                        {
                            NoofUsers = Convert.ToInt16(dtDeviceUserLimit.Rows[0]["NoofUsers"]);
                        }
                        if (AvailableUsers <= NoofUsers)
                        {
                            string AlertCaption = string.Empty;
                            string AlertMessage = string.Empty;
                            AlertMessage = ClsCommon.LoadAlertMessage("UserRegistration", 28, "ValidateNoofUsers", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return false;
                        }
                    }
                }
            }
            catch (Exception)
            {

                throw;
            }
            return true;

        }
        private void btnCreateUser_Click(object sender, EventArgs e)
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (IsUserDeactivated)
                {
                    bool IsValidDevice = ValidateUsersLimit();
                    if (IsValidDevice == false)
                    {
                        this.BeginInvoke(new Action(() =>
                        {
                            this.Hide();
                        }));
                        return;
                    }
                }
               

                string firstName = txtFirstname.Text.Trim();
                string lastName = txtLastname.Text.Trim();
                string jobTitle = txtDesignation.Text.Trim();
                string email = txtEmail.Text.Trim();
                string phone = txtPhone.Text.Trim();
                string streetAddress = txtStreetAddress.Text.Trim();
                string city = txtCity.Text.Trim();
                string state = txtState.Text.Trim();
                string zip = txtZip.Text.Trim();
                string username = txtUsername.Text.Trim();
                string password = txtPassword.Text.Trim();
                string retypePass = txtRetypePass.Text.Trim();
                if (string.IsNullOrWhiteSpace(unformattedPhoneNumber))
                {
                    unformattedPhoneNumber = phone;
                }

                if (string.IsNullOrWhiteSpace(firstName) ||
                   (string.IsNullOrWhiteSpace(lastName)) ||
                   string.IsNullOrWhiteSpace(email))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "AllRequiredFields", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
               
                if (chkIsPassword.Checked)
                {
                    if (password != retypePass)
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "PasswordNotMatch", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (string.IsNullOrWhiteSpace(username) || (string.IsNullOrWhiteSpace(password)))
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "AllRequiredFields", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    // Check if the username already exists
                 
                    //bool usernameExists = commonService.CheckIfUsernameExists(txtUsername.Text);
                    //if (usernameExists)
                    //{
                    //    AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "ChooseDifferentUsername", UserSession.UserCaptions, ref AlertCaption);
                    //    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    //    return;
                    //}
                }

                int customerType = rdoIndividual.Checked ? 2 : 1;

                var userDetails = new UpdateUserDetail
                {
                    UserID=this.UserID,
                    FirstName = txtFirstname.Text.Trim(),
                    LastName = txtLastname.Text.Trim(),
                    Username = username,
                    JobTitle = jobTitle,
                    Email = email,
                    StreetAddress = streetAddress,
                    City = city,
                    State = state,
                    Zip = zip,
                    Phone = unformattedPhoneNumber,
                    UserType = rdoAdmin.Checked ? 4 : 5,
                    HashSalt = HashSalt,
                    SaltGuid = SaltGuid,
                    Password= password,
                    IsPassword= chkIsPassword.Checked,
                    IsActive = chkDeActivate.Checked ? false : true
                };

                try
                {
                    //commonService.UpdateUserDetails(userDetails, password, chkIsPassword.Checked);
                    commonService.UpdateUserDetails(userDetails);

                    AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "EditUserSuccess", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    this.Hide();

                }
                catch (Exception ex)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "UpdateUserDataError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                commonService.LogError("Error occurred while creating user: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("EditUser", 28, "UpdateUserError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void chkIsPassword_CheckedChanged(object sender, EventArgs e)
        {
            if (sender is KryptonCheckBox checkBox)
            {
                var isChecked = checkBox.Checked;
                if (isChecked)
                {
                    txtPassword.Enabled = true;
                    txtRetypePass.Enabled = true;
                    txtUsername.Enabled = false;
                    //txtUsername.StateDisabled.Content.Color1 = Color.Black;
                }
                else
                {
                    txtPassword.Enabled = false;
                    txtRetypePass.Enabled = false;
                    txtUsername.Enabled = false;
                   // txtUsername.StateDisabled.Content.Color1 = Color.Black;

                }
            }
        }
    }
}
