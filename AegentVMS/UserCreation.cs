using AegentCamApp;
using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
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

namespace AegentVMS
{
    public partial class UserCreation : KryptonForm
    {
        private string unformattedPhoneNumber = "";
        public UserCreation()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "UserCreation");
            this.Size = new Size(1350, 620);
            txtPassword.PasswordChar = '*';
            txtRetypePass.PasswordChar = '*';
            txtEmail.Leave += txtEmail_Leave;
            txtPhone.Leave += txtPhone_Leave;
            rdoIndividual.CheckedChanged += new EventHandler(RadioButton_CheckedChanged);
            rdoCompany.CheckedChanged += new EventHandler(RadioButton_CheckedChanged);
            if (UserSession.isLocalServer)
            {
                rdoUser.Visible = false;
                rdoAdmin.Visible = true;
                rdoAdmin.Checked = true;
            }
            else
            {
                rdoUser.Visible = true;
                rdoAdmin.Visible = true;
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
                    AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "ValidEmail", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtEmail.Focus(); // Set focus back to the txtEmail textbox
                }
            }
        }

        // Phone validation and formatting on txtPhone Leave
        private void txtPhone_Leave(object sender, EventArgs e)
        {
            string phoneNumber = txtPhone.Text;

            if (Regex.IsMatch(phoneNumber, @"^\d{10}$"))
            {
                unformattedPhoneNumber = phoneNumber;

                txtPhone.Text = $"({phoneNumber.Substring(0, 3)})-{phoneNumber.Substring(3, 3)}-{phoneNumber.Substring(6, 4)}";
            }
            else
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "ValidPhone", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPhone.Focus(); // Set focus back to the txtPhone textbox
            }
        }

        // Helper method for email validation
        private bool IsValidEmail(string email)
        {
            string emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(email, emailPattern);
        }
        private void UserCreation_Load(object sender, EventArgs e)
        {
            try
            {
                rdoCompany.Checked = true;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading UserCreation form: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "LoadingFormError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RadioButton_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                lblCompany.Visible = rdoCompany.Checked;
                txtCompany.Visible = rdoCompany.Checked;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while adjusting contact controls in RadioButton_CheckedChanged: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "AdjustingContactControls", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateDeviceLimit()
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
                        if (AvailableUsers < NoofUsers)
                        {
                            string AlertCaption = string.Empty;
                            string AlertMessage = string.Empty;
                            AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "ValidateNoofUsers", UserSession.UserCaptions, ref AlertCaption);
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
        private void btnRegister_Click(object sender, EventArgs e)
        {

            try
            {
                bool IsValidDevice = ValidateDeviceLimit();
                if (IsValidDevice == false)
                {
                    return;
                }

                string firstName = rdoCompany.Checked ? txtCompany.Text.Trim() : txtFirstname.Text.Trim();
                string lastName = rdoCompany.Checked ? string.Empty : txtLastname.Text.Trim();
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
                    unformattedPhoneNumber = "";
                }


                if (password != retypePass)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "PasswordNotMatch", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(firstName) ||
                    (!rdoCompany.Checked && string.IsNullOrWhiteSpace(lastName)) ||
                    string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(username) ||
                    string.IsNullOrWhiteSpace(password))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "AllRequiredFields", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Check if the username already exists
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                bool usernameExists = commonService.CheckIfUsernameExists(txtUsername.Text);

                if (usernameExists)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "ChooseDifferentUsername", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                int customerType = rdoAdmin.Checked ? 4 : 5;

                var customer = new Customer
                {
                    CustomerID = UserSession.CustomerID,
                    FirstName = firstName,
                    LastName = lastName,
                    Email = email,
                    Phone = unformattedPhoneNumber,
                    StreetAddress = streetAddress,
                    City = city,
                    State = state,
                    Zip = zip,
                    TypeID = customerType,
                    JobTitle = jobTitle,
                    //SecurityPhrase = "",
                    CreateDate = DateTime.Now,
                    LastUpdate = DateTime.Now
                };

                var userDetails = new UserDetails
                {
                    FirstName = txtFirstname.Text.Trim(),
                    LastName = txtLastname.Text.Trim(),
                    JobTitle = jobTitle,
                    Phone = unformattedPhoneNumber,
                    Email = email,
                    StreetAddress = streetAddress,
                    City = city,
                    State = state,
                    Zip = zip,
                    InternalNumber = "",
                    Username = username,
                    Password = password,
                    HashSalt = string.Empty,
                    UserType = rdoAdmin.Checked ? 4 : 5,
                    IsActive = true,
                    CreateDate = DateTime.Now,
                    LastUpdate = DateTime.Now
                };

                var userLogin = new UserLogin
                {
                    SaltGuid = string.Empty,
                    CreateDate = DateTime.Now,
                    LastUpdate = DateTime.Now
                };

                var customerRegister = new CustomerRegister
                {
                    customerDetails = customer,
                    userDetails = userDetails,
                    userLogin = userLogin
                };

                try
                {
                    commonService.InsertCustomerData(customerRegister);
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "RegistrationSuccess", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ClearFormFields();
                    this.Hide();
                }
                catch (Exception ex)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "RegistrationError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while creating user: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "CustomerDataError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }

        private void ClearFormFields()
        {
            try
            {
                txtFirstname.Clear();
                txtLastname.Clear();
                txtStreetAddress.Clear();
                txtCity.Clear();
                txtDesignation.Clear();
                txtEmail.Clear();
                txtPhone.Clear();
                txtCompany.Clear();
                txtStreetAddress.Clear();
                txtCity.Clear();
                txtState.Clear();
                txtZip.Clear();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while clearing form fields: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "ClearingForFields", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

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
                AlertMessage = ClsCommon.LoadAlertMessage("UserCreation", 28, "ClosingFormError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }




    }
}
