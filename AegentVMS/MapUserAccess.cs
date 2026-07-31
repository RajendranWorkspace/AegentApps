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
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace AegentVMS
{
    public partial class MapUserAccess : KryptonForm
    {
        public MapUserAccess()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "MapUserAccess");
            string headervalue = ClsCommon.LoadFormHeaderValue("MapUserAccess", 39, "FormMapUserAccess", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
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
                AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "HidingForm", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void MapUserAccess_Load(object sender, EventArgs e)
        {
            try
            {

                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                //var userList = common.GetUsers(UserSession.CustomerID);
                //cbUser.DisplayMember = "FullName";
                //cbUser.ValueMember = "UserID";
                //string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("SearchVideos", 38, "Device", UserSession.UserCaptions);
                //cbUser.Insert(0, new { DeviceItemID = 0, DeviceName = dropdowndefault });
                //cbUser.SelectedIndexChanged += cbUser_SelectedIndexChanged;

                //cbUser.DataSource = userList.Select(ud => new { ud.UserID, ud.FullName }).Distinct().ToList();

                // Step 1: Get list of users and project to a uniform structure
                var userList = common.GetUsers(UserSession.CustomerID)
                                     .Select(ud => new { ud.UserID, ud.FullName })
                                     .Distinct()
                                     .ToList();

                // Step 2: Add a default "Select User" item at the top
                string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("MapUserAccess", 38, "User", UserSession.UserCaptions);
                userList.Insert(0, new { UserID = 0, FullName = dropdowndefault });

                // Step 3: Bind to ComboBox
                cbUser.DisplayMember = "FullName";
                cbUser.ValueMember = "UserID";
                cbUser.DataSource = userList;
                cbUser.SelectedIndexChanged += cbUser_SelectedIndexChanged;

                var userDeviceDetails = common.GetUserDeviceDetails(UserSession.CustomerID, UserSession.UserID);

                var cameras = userDeviceDetails.Select(ud => new { ud.DeviceItemID, ud.DeviceName }).Distinct().ToList();
                listBoxCameras.DisplayMember = "DeviceName";
                listBoxCameras.ValueMember = "DeviceItemID";
                listBoxCameras.DataSource = cameras;

                var userDeviceAccess = common.GetUserDeviceAccess(Convert.ToInt32(cbUser.SelectedValue));
                var accessibleDeviceItemIDs = userDeviceAccess.Select(uda => uda.DeviceItemID).ToList();

                var camerasToMove = cameras.Where(camera => accessibleDeviceItemIDs.Contains(camera.DeviceItemID)).ToList();

                listBoxCameras.DataSource = cameras.Except(camerasToMove).ToList(); // Refresh cameras ListBox with remaining items
                listBoxAccess.DataSource = camerasToMove; // Move accessible cameras to listBoxAccess

                listBoxAccess.DisplayMember = "DeviceName"; // Set DisplayMember for listBoxAccess
                listBoxAccess.ValueMember = "DeviceItemID"; // Set ValueMember for listBoxAccess

                this.Width = Screen.PrimaryScreen.Bounds.Width - 20;
                this.Height = Screen.PrimaryScreen.Bounds.Height - 20;
                this.Size = new Size(this.Width - 250, this.Height - 100);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading the MapUserAccess form: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "MapUserAccessForm", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void cbUser_SelectedIndexChanged(object sender, EventArgs e)
        {
            var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            //if (cbUser.SelectedValue == null || Convert.ToInt32(cbUser.SelectedValue) == 0)

            //{
            //    string AlertCaption = string.Empty;
            //    string AlertMessage = string.Empty;
            //    AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "NoUserSelected", UserSession.UserCaptions, ref AlertCaption);
            //    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            //    return;
            //}
            var camerasDataSource = listBoxCameras.Items.Cast<object>().ToList();
            var accessDataSource = listBoxAccess.Items.Cast<object>().ToList();
            accessDataSource.Clear();

            camerasDataSource.Clear();
            List<UserDeviceDto> userDeviceDetails = new List<UserDeviceDto>();
            //var userDeviceDetails = common.GetUserDeviceDetails(UserSession.CustomerID, Convert.ToInt32(cbUser.SelectedValue));
            if (cbUser.SelectedValue == null || Convert.ToInt32(cbUser.SelectedValue) == 0)
            {
                userDeviceDetails = common.GetUserDeviceDetails(UserSession.CustomerID, UserSession.UserID);
            }
            else
            {
                userDeviceDetails = common.GetUserDeviceDetails(UserSession.CustomerID, Convert.ToInt32(cbUser.SelectedValue));
            }
            var cameras = userDeviceDetails.Select(ud => new { ud.DeviceItemID, ud.DeviceName }).Distinct().ToList();
            listBoxCameras.DisplayMember = "DeviceName";
            listBoxCameras.ValueMember = "DeviceItemID";
            listBoxCameras.DataSource = cameras;

            var userDeviceAccess = common.GetUserDeviceAccess(Convert.ToInt32(cbUser.SelectedValue));
            var accessibleDeviceItemIDs = userDeviceAccess.Select(uda => uda.DeviceItemID).ToList();

            var camerasToMove = cameras.Where(camera => accessibleDeviceItemIDs.Contains(camera.DeviceItemID)).ToList();

            listBoxCameras.DataSource = cameras.Except(camerasToMove).ToList(); // Refresh cameras ListBox with remaining items
            listBoxAccess.DataSource = camerasToMove; // Move accessible cameras to listBoxAccess

            listBoxAccess.DisplayMember = "DeviceName"; // Set DisplayMember for listBoxAccess
            listBoxAccess.ValueMember = "DeviceItemID"; // Set ValueMember for listBoxAccess


        }
        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;


                if (cbUser.SelectedValue == null || Convert.ToInt32(cbUser.SelectedValue) == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "SelectUser", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int selectedUserID = (int)cbUser.SelectedValue;

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                // **Step 1: Delete existing access for devices in listBoxCameras**
                //var devicesToRemove = listBoxCameras.Items.Cast<dynamic>().Select(item => (int)item.DeviceItemID).ToList();
                //if (devicesToRemove.Any())
                //{
                //    //Need to clarify

                //}

                DeviceUserAccessParams objaccessParams = new DeviceUserAccessParams
                {
                    UserID = selectedUserID
                };
                commonService.DeleteUserDeviceAccess(objaccessParams);

                // **Step 2: Insert new access for devices in listBoxAccess**
                if (listBoxAccess.Items.Count != 0)
                {
                    //AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "SelectDevice", UserSession.UserCaptions, ref AlertCaption);
                    //MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    //return;

                    foreach (var item in listBoxAccess.Items)
                    {
                        int selectedDeviceItemID = (int)((dynamic)item).DeviceItemID;

                        DeviceUserAccessParams accessParams = new DeviceUserAccessParams
                        {
                            UserID = selectedUserID,
                            DeviceItemID = selectedDeviceItemID,
                            IsActive = true
                        };

                        commonService.InsertDeviceUserAccess(accessParams);
                    }
                }



                AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "DeviceAccessUpdated", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while updating device access: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "UpdateDeviceAccessError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnMoveSelecedDevice_Click(object sender, EventArgs e)
        {
            try
            {
                if (cbUser.SelectedValue == null || Convert.ToInt32(cbUser.SelectedValue) == 0)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "NoUserSelected", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                var camerasDataSource = listBoxCameras.Items.Cast<object>().ToList();
                var accessDataSource = listBoxAccess.Items.Cast<object>().ToList();

                if (listBoxCameras.Items.Count == 1)
                {
                    listBoxCameras.SelectedIndex = 0; // Automatically select the only device
                }

                if (listBoxCameras.SelectedItem != null)
                {
                    var selectedDevice = listBoxCameras.SelectedItem;

                    accessDataSource.Add(selectedDevice);

                    camerasDataSource.Remove(selectedDevice);

                    listBoxCameras.DataSource = null; // Clear binding temporarily
                    listBoxCameras.DataSource = camerasDataSource;
                    listBoxCameras.DisplayMember = "DeviceName";
                    listBoxCameras.ValueMember = "DeviceItemID";

                    listBoxAccess.DataSource = null; // Clear binding temporarily
                    listBoxAccess.DataSource = accessDataSource;
                    listBoxAccess.DisplayMember = "DeviceName";
                    listBoxAccess.ValueMember = "DeviceItemID";
                }
                else
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "SelectDeviceFromList", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "SelectDeviceFromListError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnMoveDeviceToCamList_Click(object sender, EventArgs e)
        {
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
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "DeviceFromAccessList", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "DeviceFromAccessListError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnMoveAllToAccessList_Click(object sender, EventArgs e)
        {
            try
            {
                if (cbUser.SelectedValue == null || Convert.ToInt32(cbUser.SelectedValue) == 0)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "NoUserSelected", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var camerasDataSource = listBoxCameras.Items.Cast<object>().ToList();
                var accessDataSource = listBoxAccess.Items.Cast<object>().ToList();

                accessDataSource.AddRange(camerasDataSource);

                camerasDataSource.Clear();

                listBoxCameras.DataSource = null; // Clear binding temporarily
                listBoxCameras.DataSource = camerasDataSource;
                listBoxCameras.DisplayMember = "DeviceName";
                listBoxCameras.ValueMember = "DeviceItemID";

                listBoxAccess.DataSource = null; // Clear binding temporarily
                listBoxAccess.DataSource = accessDataSource;
                listBoxAccess.DisplayMember = "DeviceName";
                listBoxAccess.ValueMember = "DeviceItemID";
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "MoveAllToAccessList", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnMoveAlltoCameraList_Click(object sender, EventArgs e)
        {
            try
            {
                var accessDataSource = listBoxAccess.Items.Cast<object>().ToList();
                var camerasDataSource = listBoxCameras.Items.Cast<object>().ToList();

                camerasDataSource.AddRange(accessDataSource);

                accessDataSource.Clear();

                listBoxAccess.DataSource = null; // Clear binding temporarily
                listBoxAccess.DataSource = accessDataSource;
                listBoxAccess.DisplayMember = "DeviceName";
                listBoxAccess.ValueMember = "DeviceItemID";

                listBoxCameras.DataSource = null; // Clear binding temporarily
                listBoxCameras.DataSource = camerasDataSource;
                listBoxCameras.DisplayMember = "DeviceName";
                listBoxCameras.ValueMember = "DeviceItemID";
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("MapUserAccess", 28, "ErrorOccured", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


    }
}
