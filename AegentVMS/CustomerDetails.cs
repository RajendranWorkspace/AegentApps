using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Ribbon;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlTypes;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace AegentVMS
{
    public partial class CustomerDetails : Form
    {
        private string unformattedPhoneNumber = "";
        public CustomerDetails()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "CustomerDetails");
            string headervalue = ClsCommon.LoadFormHeaderValue("CustomerDetails", 39, "FormCustomerDetails", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            txtEmail.Leave += txtEmail_Leave;
            txtPhone.Leave += txtPhone_Leave;
            this.AutoScroll = true;
          
        }
        private void CustomerDetails_Load(object sender, EventArgs e)
        {
            try
            {

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                Customer objCustomer = new Customer();
                objCustomer = commonService.GetCustomerDetailsByID(UserSession.CustomerID);

                if (objCustomer != null)
                {
                    txtCompany.Text = objCustomer.FirstName;
                    txtDesignation.Text = objCustomer.JobTitle;
                    txtEmail.Text = objCustomer.Email;
                    //txtPhone.Text = objCustomer.Phone;
                    string phoneNumber = objCustomer.Phone;
                    if (!string.IsNullOrWhiteSpace(phoneNumber))
                    {
                        txtPhone.Text = phoneNumber;
                        //if (phoneNumber.Length == 10)
                        //{
                        //    txtPhone.Text = $"({phoneNumber.Substring(0, 3)})-{phoneNumber.Substring(3, 3)}-{phoneNumber.Substring(6, 4)}";
                        //}
                    }
                    txtStreetAddress.Text = objCustomer.StreetAddress;
                    txtCity.Text = objCustomer.City;
                    txtState.Text = objCustomer.State;
                    txtZip.Text = objCustomer.Zip;
                }

            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "LoadingFormError", UserSession.UserCaptions, ref AlertCaption);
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
                    AlertMessage = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "ValidEmail", UserSession.UserCaptions, ref AlertCaption);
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
                //    AlertMessage = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "ValidPhone", UserSession.UserCaptions, ref AlertCaption);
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
        private void btnUpdate_Click(object sender, EventArgs e)
        {
            string firstName = txtCompany.Text.Trim();
            string jobTitle = txtDesignation.Text.Trim();
            string email = txtEmail.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string streetAddress = txtStreetAddress.Text.Trim();
            string city = txtCity.Text.Trim();
            string state = txtState.Text.Trim();
            string zip = txtZip.Text.Trim();
            if (string.IsNullOrWhiteSpace(unformattedPhoneNumber))
            {
                unformattedPhoneNumber = phone;
            }
            if (string.IsNullOrWhiteSpace(firstName) ||
                   string.IsNullOrWhiteSpace(email))
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "AllRequiredFields", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var customer = new Customer
            {
                CustomerID = UserSession.CustomerID,
                FirstName = firstName,
                Email = email,
                Phone = unformattedPhoneNumber,
                StreetAddress = streetAddress,
                City = city,
                State = state,
                Zip = zip,
                JobTitle = jobTitle,
                CreateDate = DateTime.Now,
                LastUpdate = DateTime.Now
            };
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.UpdateCustomerData(customer);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "UpdateSuccess", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Hide();
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "UpdateError", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("UserRegistration", 28, "ClosingFormError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

       
    }
}
