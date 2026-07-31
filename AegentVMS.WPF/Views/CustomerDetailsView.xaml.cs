using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;

namespace AegentVMS.WPF.Views
{
    public partial class CustomerDetailsView : UserControl
    {
        private readonly AegentBusinessAccess _biz;

        public CustomerDetailsView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        // Called by XAML Loaded="UserControl_Loaded"
        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCustomerDetails();

                // Role-based action visibility (single source: ClsRoleAccessControl)
                ClsRoleAccessControl.ApplyActionVisibility(btnUpdate, "CustomerDetails", RoleAction.Update);

                //SetStatus("Ready");
                LoadCaptions();
            }
            catch (Exception ex)
            {
                string alertCaption = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "LoadingFormError",
                                 UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Load error: " + ex.Message;
                _biz.LogError("CustomerDetailsView Load: " + ex.Message);
                //SetStatus(msg);
            }
        }

        // ── Caption loading ────────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — all label TextBlocks found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "CustomerDetails");

                // CaptionType=39 — page title
                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "CustomerDetails", "FormCustomerDetails", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderCustomer != null)
                //    lblHeaderCustomer.Text = header;
            }
            catch (Exception ex)
            {
                _biz.LogError("CustomerDetailsView.LoadCaptions: " + ex.Message);
            }
        }

        private void LoadCustomerDetails()
        {
            try
            {
                var details = _biz.GetCustomerDetailsByID(UserSession.CustomerID);
                if (details == null) return;

                if (txtCompany       != null) txtCompany.Text       = details.FirstName ?? "";
                if (txtDesignation   != null) txtDesignation.Text   = details.JobTitle ?? "";
                if (txtEmail         != null) txtEmail.Text         = details.Email           ?? "";
                if (txtPhone         != null) txtPhone.Text         = details.Phone           ?? "";
                if (txtStreetAddress != null) txtStreetAddress.Text = details.StreetAddress   ?? "";
                if (txtCity          != null) txtCity.Text          = details.City            ?? "";
                if (txtState         != null) txtState.Text         = details.State           ?? "";
                if (txtZip           != null) txtZip.Text           = details.Zip             ?? "";
            }
            catch (Exception ex) { _biz.LogError("LoadCustomerDetails: " + ex.Message); }
        }

        private void txtEmail_LostFocus(object sender, RoutedEventArgs e)
        {
            if (txtEmail == null || string.IsNullOrWhiteSpace(txtEmail.Text)) return;
            if (!Regex.IsMatch(txtEmail.Text, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                string alertCaption = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "ValidEmail",
                                 UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Please enter a valid email address.";
                if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Validation";
                ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void btnUpdate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate email
                if (string.IsNullOrWhiteSpace(txtEmail?.Text))
                {
                    string alertCaption = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "ValidEmail",
                                     UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Please enter a valid email address.";
                    if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Validation";
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Build customer object and save
                var customer = new AegentDataLibrary.DataModels.Customer
                {
                    CustomerID    = UserSession.CustomerID,
                    FirstName     = txtCompany?.Text       ?? "",
                    JobTitle      = txtDesignation?.Text   ?? "",
                    Email         = txtEmail?.Text         ?? "",
                    Phone         = txtPhone?.Text         ?? "",
                    StreetAddress = txtStreetAddress?.Text ?? "",
                    City          = txtCity?.Text          ?? "",
                    State         = txtState?.Text         ?? "",
                    Zip           = txtZip?.Text           ?? ""
                };

                bool success = _biz.UpdateCustomerData(customer);

                if (success)
                {
                    string alertCaption = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "UpdateSuccess",
                                     UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Customer details updated successfully.";
                    if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Success";
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                    //SetStatus("Customer details updated.");
                }
                else
                {
                    string alertCaption = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("CustomerDetails", 28, "UpdateFailed",
                                     UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Failed to update customer details.";
                    if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Error";
                    ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    //SetStatus("Update failed.");
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("CustomerDetails Update: " + ex.Message);
                //SetStatus("Error: " + ex.Message);
            }
        }
        private void SetStatus(string msg) { if (lblStatus != null) lblStatus.Text = msg; }

        private void btnCancel_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }
    }
}
