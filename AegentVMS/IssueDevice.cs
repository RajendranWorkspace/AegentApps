using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace AegentVMS
{
    public partial class IssueDevice : Form
    {
        public IssueDevice()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "IssueDevice");
            string headervalue = ClsCommon.LoadFormHeaderValue("IssueDevice", 39, "FormIssueDevice", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
        }
        private void IssueDevice_Load(object sender, EventArgs e)
        {
            try
            {
                cbCamera.TabIndex = 0;
                cbUser.TabIndex = 1;
                DTPStartdate.TabIndex = 2;
                btnSubmit.TabIndex = 3;
                btnCancel.TabIndex = 4;
                DTPStartdate.Format = DateTimePickerFormat.Custom;
                DTPStartdate.CustomFormat = "MM/dd/yyyy hh:mm tt"; // or "yyyy-MM-dd HH:mm:ss" for 24-hour format
                DTPStartdate.MinDate = DateTime.Today;
                DTPStartdate.Value = DateTime.Now;
                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                var userList = common.GetUsers(UserSession.CustomerID);

                cbUser.DisplayMember = "FullName";
                cbUser.ValueMember = "UserID";
                cbUser.DataSource = userList.Select(user => new { user.UserID, user.FullName }).ToList();
                cbUser.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbUser.AutoCompleteSource = AutoCompleteSource.ListItems;
                if (userList.Any())
                {
                    cbUser.SelectedIndex = 0;
                }

                var userDeviceDetails = common.GetDevices(UserSession.CustomerID, UserSession.UserID);

                cbCamera.DisplayMember = "DeviceName";
                cbCamera.ValueMember = "DeviceItemID";
                cbCamera.DataSource = userDeviceDetails
                    .Select(ud => new { ud.DeviceItemID, ud.DeviceName })
                    .Distinct()
                    .ToList();
                cbCamera.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbCamera.AutoCompleteSource = AutoCompleteSource.ListItems;
                if (userDeviceDetails.Any())
                {
                    cbCamera.SelectedIndex = 0; // Default to the first device
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading device details in IssueDevice form: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("IssueDevice", 28, "LoadingDeviceDetails", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                commonService.LogError("Error occurred while hiding the IssueDevice form: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("IssueDevice", 28, "HidingForms", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                 
            }
        }
        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            try
            {
                var selectedDevice = cbCamera.SelectedItem as dynamic;
                var selectedUser = cbUser.SelectedItem as dynamic;

                if (selectedDevice == null || selectedUser == null)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("IssueDevice", 28, "ValidDeviceUser", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                     return;
                }
                var request = new DeviceUserRequest
                {
                    DeviceItemID = selectedDevice.DeviceItemID,
                    UserID = selectedUser.UserID,
                    StartDate = DTPStartdate.Value,
                    EndDate = null,
                    IsActive = true
                };

                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                string errorMessage;

                int isSuccess =  common.InsertUpdateDeviceUser(request, out errorMessage);
                if (isSuccess == 1)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("IssueDevice", 28, "DeviceIssued", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                     
                    this.Close();
                }
                else
                {
                    if (errorMessage == "DeviceAlreadyIssued")
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("IssueDevice", 28, errorMessage, UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else
                    {
                        MessageBox.Show(errorMessage, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }

            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while issuing device: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("IssueDevice", 28, "ErrorOccured", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                 
            }
        }

       
    }
}
