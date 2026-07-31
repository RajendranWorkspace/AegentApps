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
    public partial class CustomerRegistration : KryptonForm
    {
        private string unformattedPhoneNumber = "";
        public bool IsSuperAdmin { get; set; }
        public CustomerRegistration()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "DeviceRegistration");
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

                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCreation", 28, "ContactControlsError", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Information);
                //MessageBox.Show("An error occurred while adjusting contact controls: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnRegister_Click(object sender, EventArgs e)
        {
            if (rdoCompany.Checked == false && rdoIndividual.Checked == false)
            {
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCreation", 28, "CustomerType", UserSession.UserCaptions), "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                //MessageBox.Show("Please choose the customer type to proceed.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }


            bool isCompanySelected = rdoCompany.Checked;
            // Validate required fields
            if ((isCompanySelected && string.IsNullOrWhiteSpace(txtCompany.Text)) ||
                    string.IsNullOrWhiteSpace(txtFirstname.Text) ||
                    (string.IsNullOrWhiteSpace(txtLastname.Text)) ||
                    string.IsNullOrWhiteSpace(txtEmail.Text) ||
                    string.IsNullOrWhiteSpace(txtUsername.Text) ||
                     string.IsNullOrWhiteSpace(txtRetypePass.Text) ||
                    string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCreation", 28, "ValidFields", UserSession.UserCaptions), "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                //MessageBox.Show("All fields are required. Please fill in all the fields.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Check if the username already exists
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            bool usernameExists = commonService.CheckIfUsernameExists(txtUsername.Text);

            if (usernameExists)
            {
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCreation", 28, "UsernameExists", UserSession.UserCaptions), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //MessageBox.Show("This username is already taken. Please choose a different one.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return; // Stop the registration process
            }

            string password = txtPassword.Text.Trim();
            string retypePass = txtRetypePass.Text.Trim();

            if (password != retypePass)
            {
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCreation", 28, "PasswordsMismatch", UserSession.UserCaptions), "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                //MessageBox.Show("Passwords do not match. Please try again.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool isAdminSelected = rdoAdmin.Checked;
            string strStreetAddress = txtStreetAddress.Text;
            string strCity = txtCity.Text;
            string strState = txtState.Text;
            string strZip = txtZip.Text;
            string strDesignation = txtDesignation.Text;

            if (string.IsNullOrWhiteSpace(unformattedPhoneNumber))
            {
                unformattedPhoneNumber = "";
            }
            if (string.IsNullOrWhiteSpace(txtStreetAddress.Text))
            {
                strStreetAddress = "";
            }
            if (string.IsNullOrWhiteSpace(txtCity.Text))
            {
                strCity = "";
            }
            if (string.IsNullOrWhiteSpace(txtState.Text))
            {
                strState = "";
            }
            if (string.IsNullOrWhiteSpace(txtZip.Text))
            {
                strZip = "";
            }
            if (string.IsNullOrWhiteSpace(txtDesignation.Text))
            {
                strDesignation = "";
            }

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
                FirstName = rdoCompany.Checked ? txtCompany.Text : txtFirstname.Text,
                LastName = rdoCompany.Checked ? string.Empty : txtLastname.Text,
                Email = txtEmail.Text,
                Phone = unformattedPhoneNumber,
                StreetAddress = strStreetAddress,
                City = strCity,
                State = strState,
                Zip = strZip,
                TypeID = isCompanySelected ? 1 : 2,
                JobTitle = strDesignation,
                //SecurityPhrase = "",
                CreateDate = DateTime.Now,
                LastUpdate = DateTime.Now
            };

            var userDetails = new UserDetails
            {
                FirstName = txtFirstname.Text,
                LastName = txtLastname.Text,
                JobTitle = strDesignation,
                Phone = unformattedPhoneNumber,
                Email = txtEmail.Text,
                StreetAddress = strStreetAddress,
                City = strCity,
                State = strState,
                Zip = strZip,
                InternalNumber = "",
                Username = txtUsername.Text,
                Password = txtPassword.Text,
                HashSalt = String.Empty,
                UserType = UserType,
                CreateDate = DateTime.Now,
                LastUpdate = DateTime.Now
            };

            var userLogin = new UserLogin
            {
                SaltGuid = String.Empty,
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

                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCreation", 28, "Registered", UserSession.UserCaptions), "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                //MessageBox.Show("Registration successful!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearAllTextboxes();
                this.Hide();

                if (IsSuperAdmin)
                {
                    var home = new HomeForm();
                    home.ShowDialog();
                }
                else
                {
                    var login = new Login();
                    login.ShowDialog();
                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                _commonService.LogError("Failed to register customer: " + ex.Message);
                MessageBox.Show(ClsCommon.LoadAlertMessage("UserCreation", 28, "Error", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Information);
                //MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearAllTextboxes()
        {
            txtCompany.Clear();
            txtFirstname.Clear();
            txtLastname.Clear();
            txtEmail.Clear();
            txtUsername.Clear();
            txtRetypePass.Clear();
            txtPassword.Clear();
            txtStreetAddress.Clear();
            txtCity.Clear();
            txtState.Clear();
            txtZip.Clear();
            txtDesignation.Clear();
        }

        private void rdoAdmin_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void rdoCompany_CheckedChanged(object sender, EventArgs e)
        {

        }
    }
}
