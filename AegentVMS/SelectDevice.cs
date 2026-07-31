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

namespace AegentVMS
{
    public partial class FormSelectDevice: Form
    {
        public FormSelectDevice()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "SelectDevice");
            string headervalue = ClsCommon.LoadFormHeaderValue("SelectDevice", 39, "FormSelectDevice", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
           
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Hide();
        }

        private void btnMoveSelecedDevice_Click(object sender, EventArgs e)
        {
            string alertCaption = string.Empty;
            string alertMessage = string.Empty;
            try
            {
                var camerasDataSource = listBoxCameras.Items.Cast<object>().ToList();
                var accessDataSource = listBoxAccess.Items.Cast<object>().ToList();

                // Limit check: only allow up to 4 devices in Access list
                if (accessDataSource.Count >= 4)
                {
                
                    alertMessage = ClsCommon.LoadAlertMessage("SelectDevice", 28, "MaxDeviceLimitReached",UserSession.UserCaptions, ref alertCaption);
                    MessageBox.Show(alertMessage,alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (listBoxCameras.Items.Count == 1)
                {
                    listBoxCameras.SelectedIndex = 0; // Automatically select the only device
                }

                if (listBoxCameras.SelectedItem != null)
                {
                    var selectedDevice = listBoxCameras.SelectedItem;

                    // Check if device already exists in access list (avoid duplicates)
                    if (accessDataSource.Contains(selectedDevice))
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("SelectDevice", 28, "ExistingList", UserSession.UserCaptions, ref alertCaption);
                        MessageBox.Show(alertMessage, alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        //MessageBox.Show("This device is already added to Access list.",
                        //    "Duplicate Device", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    accessDataSource.Add(selectedDevice);
                    camerasDataSource.Remove(selectedDevice);

                    listBoxCameras.DataSource = null;
                    listBoxCameras.DataSource = camerasDataSource;
                    listBoxCameras.DisplayMember = "DeviceName";
                    listBoxCameras.ValueMember = "DeviceItemID";

                    listBoxAccess.DataSource = null;
                    listBoxAccess.DataSource = accessDataSource;
                    listBoxAccess.DisplayMember = "DeviceName";
                    listBoxAccess.ValueMember = "DeviceItemID";
                }
                else
                {
                    alertMessage = ClsCommon.LoadAlertMessage("SelectDevice", 28, "SelectDeviceFromList", UserSession.UserCaptions, ref alertCaption);
                    MessageBox.Show(alertMessage, alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                 
                }
            }
            catch (Exception ex)
            {
                alertMessage = ClsCommon.LoadAlertMessage("SelectDevice", 28, "SelectDeviceFromListError", UserSession.UserCaptions, ref alertCaption);
                MessageBox.Show(alertMessage, alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private void btnMoveDeviceToCamList_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                var accessDataSource = listBoxAccess.Items.Cast<object>().ToList();
                var camerasDataSource = listBoxCameras.Items.Cast<object>().ToList();

                if (listBoxAccess.SelectedItem != null)
                {
                    var selectedDevice = listBoxAccess.SelectedItem;

                    camerasDataSource.Add(selectedDevice);

                    accessDataSource.Remove(selectedDevice);

                    listBoxAccess.DataSource = null; // Clear binding temporarily
                    listBoxAccess.DataSource = accessDataSource;
                    listBoxAccess.DisplayMember = "DeviceName";
                    listBoxAccess.ValueMember = "DeviceItemID";

                    listBoxCameras.DataSource = null; // Clear binding temporarily
                    listBoxCameras.DataSource = camerasDataSource;
                    listBoxCameras.DisplayMember = "DeviceName";
                    listBoxCameras.ValueMember = "DeviceItemID";
                }
                else
                {
                  
                    AlertMessage = ClsCommon.LoadAlertMessage("SelectDevice", 28, "DeviceFromAccessList", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
               
                AlertMessage = ClsCommon.LoadAlertMessage("SelectDevice", 28, "DeviceFromAccessListError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        public List<string> SelectedDevices { get; private set; } = new List<string>();
        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            // Must select at least one device
            if (listBoxAccess.Items.Count == 0)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("SelectDevice", 28, "SelectDevice", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Maximum 4 devices allowed
            if (listBoxAccess.Items.Count > 4)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("SelectDevice", 28, "MaximumDevice", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Extract DeviceName list
            SelectedDevices = listBoxAccess.Items
                .Cast<DeviceInfo>()
                .Select(d => d.DeviceName)
                .ToList();

            // --- Submit ---
            this.DialogResult = DialogResult.OK;
            this.Close();
        }



        public class DeviceInfo
        {
            public int DeviceItemID { get; set; }
            public string DeviceName { get; set; }
        }
        private List<DeviceInfo> allCameras;

        private void SelectDevice_Load(object sender, EventArgs e)
        {
            var common = new AegentBusinessAccess(UserSession.isLocalServer,
                                                  UserSession.isRemoteServer,
                                                  UserSession.isHybridServer);

            var userDeviceDetails = common.GetUserDeviceDetails(UserSession.CustomerID, UserSession.UserID);

            // Convert to list of DeviceInfo
            allCameras = userDeviceDetails
                .Select(ud => new DeviceInfo
                {
                    DeviceItemID = ud.DeviceItemID,
                    DeviceName = ud.DeviceName
                })
                .GroupBy(d => new { d.DeviceItemID, d.DeviceName })
                .Select(g => g.First())
                .ToList();

            // Load into list boxes
            listBoxCameras.DisplayMember = "DeviceName";
            listBoxCameras.ValueMember = "DeviceItemID";

            listBoxAccess.DisplayMember = "DeviceName";
            listBoxAccess.ValueMember = "DeviceItemID";

            //Fill listBoxCameras properly
            listBoxCameras.DataSource = allCameras;

            txtSearchCamera.TextChanged += TxtSearchCamera_TextChanged;
        }

        private void TxtSearchCamera_TextChanged(object sender, EventArgs e)
        {
            var searchText = txtSearchCamera.Text.Trim().ToLower();

            // Filter from master list
            var filtered = string.IsNullOrEmpty(searchText)
                ? allCameras
                : allCameras.Where(c => c.DeviceName.ToLower().Contains(searchText)).ToList();

            // Refresh the ListBox
            listBoxCameras.DataSource = null;
            listBoxCameras.DisplayMember = "DeviceName";
            listBoxCameras.ValueMember = "DeviceItemID";
            listBoxCameras.DataSource = filtered;
        }

    }
}
