using AegentCamApp;
using AegentCamApp.DAL;
using AegentDataLibrary.DataModels;
using AegentVMSCamApp.BAL;
using AegentVMSCamApp.Common;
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

namespace AegentVMSCamApp
{
    public partial class UserCustomerCreation : KryptonForm
    {
        public bool IsSuperAdmin { get; set; }
        private string unformattedPhoneNumber = "";
        public UserCustomerCreation()
        {
          
            InitializeComponent();
            //ClsCommon.LoadCaption(this, UserSession.UserCaptions, "UserCreation");
            this.Size = new Size(1350, 620);
            txtPassword.PasswordChar = '*';
            txtRetypePass.PasswordChar = '*';
            txtEmail.Leave += txtEmail_Leave;
            txtPhone.Leave += txtPhone_Leave;
            rdoIndividual.CheckedChanged += new EventHandler(RadioButton_CheckedChanged);
            rdoCompany.CheckedChanged += new EventHandler(RadioButton_CheckedChanged);
            IsSuperAdmin = UserSession.UserType == 3 ? true : false;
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
            if (!IsValidEmail(txtEmail.Text))
            {
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCreation", 28, "ValidEmail", UserSession.UserCaptions), "Invalid Email", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //MessageBox.Show("Please enter a valid email address.", "Invalid Email", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtEmail.Focus(); // Set focus back to the txtEmail textbox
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
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCreation", 28, "ValidPhone", UserSession.UserCaptions), "Invalid Phone Number", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                //MessageBox.Show("Please enter a 10-digit phone number.", "Invalid Phone Number", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "LoadingFormError", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
               // MessageBox.Show("An error occurred while loading the form: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "AdjustingContactControls", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
              //  MessageBox.Show("An error occurred while adjusting contact controls: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void btnRegister_Click(object sender, EventArgs e)
        {

            try
            {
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
                    MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "PasswordNotMatch", UserSession.UserCaptions), "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                 //   MessageBox.Show("Passwords do not match. Please try again.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(firstName) ||
                    (!rdoCompany.Checked && string.IsNullOrWhiteSpace(lastName)) ||
                    string.IsNullOrWhiteSpace(email) ||
                    string.IsNullOrWhiteSpace(username) ||
                    string.IsNullOrWhiteSpace(password))
                {
                    MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "AllRequiredFields", UserSession.UserCaptions), "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                  //  MessageBox.Show("Please fill in all the required fields.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Check if the username already exists
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                bool usernameExists = commonService.CheckIfUsernameExists(txtUsername.Text);

                if (usernameExists)
                {
                    MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "ChooseDifferentUsername", UserSession.UserCaptions), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                 //   MessageBox.Show("This username is already taken. Please choose a different one.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return; // Stop the registration process
                }

                int customerType = rdoAdmin.Checked ? 4 : 5;

                bool isAdminSelected = rdoAdmin.Checked;
                bool isCompanySelected = rdoCompany.Checked;

                // UserType = 3 for SuperAdmin, 4 for Admin, 5 for regular users
                Int32 UserType = 5;
                Int32 customerID = 0;
                if (IsSuperAdmin)
                {
                    UserType = isAdminSelected ? 4 : 5;
                    customerID = 0;
                }
                else
                {
                    if (UserSession.isLocalServer)
                    {
                        UserType = 4;
                    }
                    else
                    {
                        UserType = 3;
                    }

                    customerID = UserSession.CustomerID;
                }

                var customer = new Customer
                {
                    CustomerID = customerID,
                    FirstName = firstName,
                    LastName = lastName,
                    Email = email,
                    Phone = unformattedPhoneNumber,
                    StreetAddress = streetAddress,
                    City = city,
                    State = state,
                    Zip = zip,
                    TypeID = isCompanySelected ? 1 : 2,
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
                    UserType = UserType,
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
                    MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "RegistrationSuccess", UserSession.UserCaptions), "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                   // MessageBox.Show("Registration successful!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    ClearFormFields();

                    this.Hide();
                    //var login = new Login();
                    //login.ShowDialog();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "RegistrationError", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //    MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "CreatingUserError", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //  commonService.LogError("Error occurred while creating user: " + ex.Message);

                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "ClearingFormFieldError", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                // MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCustomerCreation", 28, "ClosingFormError", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
              //  MessageBox.Show("An error occurred while closing the form: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

      

      
    }
}
