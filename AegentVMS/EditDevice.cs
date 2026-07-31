using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Management;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static Azure.Core.HttpHeader;
using System.IO;

namespace AegentVMS
{
    public partial class EditDevice : KryptonForm
    {
        private int deviceItemID;

        public EditDevice(int deviceItemID)
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "EditDevice");
            string headervalue = ClsCommon.LoadFormHeaderValue("EditDevice", 39, "FormEditDevice", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.deviceItemID = deviceItemID;
            // Load dropdown data first
            LoadDeviceTypes();
            LoadGroups();
            LoadProtocolTypes();
            GetDeviceItemInfo(deviceItemID);
            this.Width = 1400;
            if (UserSession.UserType == 5)
            {
                btnAddGroup.Visible = false;
            }
        }
        private void LoadDeviceTypes()
        {
            AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //var dictionaryEntries = _commonService.GetAllCameraType();
            string DeviceType = AegentConstants.DeviceType;
            var dictionaryEntries = _commonService.GetDictionaryEntryByCategory(DeviceType);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("EditDevice", 38, "Device Group", UserSession.UserCaptions);

            if (dictionaryEntries != null)
            {
                var userDeviceDetailsList = dictionaryEntries.Select(entry => new DictionaryEntry
                {
                    DictionaryEntryID = entry.DictionaryEntryID,
                    DictionaryEntryName = entry.DictionaryEntryName
                }).ToList();

                userDeviceDetailsList.Insert(0, new DictionaryEntry
                {
                    DictionaryEntryID = 0, // Placeholder for "-- Select Device --"
                    DictionaryEntryName = dropdowndefault //"-- Select Device --"
                });

                cbDeviceType.DisplayMember = "DictionaryEntryName";
                cbDeviceType.ValueMember = "DictionaryEntryID";
                cbDeviceType.DataSource = userDeviceDetailsList;
            }
        }
        private void LoadGroups()
        {
            AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int DeviceGroup = Convert.ToInt32(ConfigurationManager.AppSettings["DeviceGroup"]);
            int DeviceGroup = Convert.ToInt32(AegentConstants.DeviceGroup);
            int CustomerID = UserSession.CustomerID;
            var group = _commonService.GetGroupsByType(DeviceGroup, CustomerID);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("EditDevice", 38, "Device Type", UserSession.UserCaptions);
            if (group != null)
            {
                var groupList = group.Select(groups => new Groups
                {
                    GroupID = groups.GroupID,
                    GroupName = groups.GroupName
                }).ToList();

                groupList.Insert(0, new Groups
                {
                    GroupID = 0, // Placeholder for "-- Select Group --"
                    GroupName = dropdowndefault //"-- Select Group --"
                });

                cbGroup.DisplayMember = "GroupName";
                cbGroup.ValueMember = "GroupID";
                cbGroup.DataSource = groupList;
            }
        }
        private void LoadProtocolTypes()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            var dictionaryEntries = commonService.GetAllProtocolTypes();
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("EditDevice", 38, "Protocol", UserSession.UserCaptions);
            if (dictionaryEntries != null)
            {
                var protocolTypeList = dictionaryEntries.Select(entry => new DictionaryEntry
                {
                    DictionaryEntryID = entry.DictionaryEntryID,
                    DictionaryEntryName = entry.DictionaryEntryName
                }).ToList();

                // Insert a "Select Protocol" placeholder
                protocolTypeList.Insert(0, new DictionaryEntry
                {
                    DictionaryEntryID = 0, // Use 0 or -1 for a placeholder item
                    DictionaryEntryName = dropdowndefault // "-- Select Protocol --"
                });

                // Bind the list to the Protocol dropdown
                cbProtocolType.DisplayMember = "DictionaryEntryName"; // Ensure this matches your property name
                cbProtocolType.ValueMember = "DictionaryEntryID"; // Ensure this matches your property name
                cbProtocolType.DataSource = protocolTypeList;
                cbProtocolType.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbProtocolType.AutoCompleteSource = AutoCompleteSource.ListItems;
                cbProtocolType.SelectedIndex = 0; // Set default selection to the placeholder
            }
            else
            {
                cbProtocolType.DataSource = null; // Clear dropdown if no data
            }
        }
        private void cbDeviceType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if ((int)cbDeviceType.SelectedValue == 11) //"FITT360PB"    
            {
                btnDetect.Visible = true;
                txtDeviceID.Enabled = false;
                txtDeviceID.ReadOnly = true;
                txtDeviceID.StateDisabled.Content.Color1 = Color.Black;
                


                lblAutoImport.Visible = true;
                pnl_autoimport.Visible = true;
                pnl_P300.Visible = false;
                rdoImportNo.Checked = true;
                rdoPortableYes.Checked = true;
                txtVideoFolder.Text = "record";
            }
            else if ((int)cbDeviceType.SelectedValue == 14)//"Other"
            {
                btnDetect.Visible = false;
                txtDeviceID.Enabled = true;
                pnl_autoimport.Visible = true;
                lblAutoImport.Visible = true;
                pnl_P300.Visible = false;
                rdoImportNo.Checked = true;
                rdoPortableNo.Checked = true;
                lblVideoFolder.Visible = false;
                txtVideoFolder.Text = "";
            }
            else if ((int)cbDeviceType.SelectedValue == 13)//"P3000"
            {
                btnDetect.Visible = false;
                txtDeviceID.Enabled = true;
                pnl_autoimport.Visible = true;
                lblAutoImport.Visible = true;
                pnl_P300.Visible = false;
                rdoImportNo.Checked = true;
                rdoPortableYes.Checked = true;
                txtVideoFolder.Text = "DCIM";
            }
            else
            {
                btnDetect.Visible = false;
                txtDeviceID.Enabled = true;
                pnl_autoimport.Visible = true;
                lblAutoImport.Visible = true;
                pnl_P300.Visible = false;
                rdoImportNo.Checked = true;
                rdoPortableNo.Checked = true;
                lblVideoFolder.Visible = false;
                txtVideoFolder.Text = "";
            }

            //if ((int)cbDeviceType.SelectedValue == 11)
            //{
            //    txtDeviceID.Enabled = false;
            //    rdoImportNo.Checked = true;
            //}
            //else
            //{
            //    txtDeviceID.Enabled = true;
            //}
        }
        private void GetDeviceItemInfo(int deviceItemID)
        {
            AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            var deviceItemInfo = _commonService.GetDeviceItemInfo(deviceItemID);

            if (deviceItemInfo != null)
            {
                txtDeviceID.Text = deviceItemInfo.DeviceID?.ToString();
                txtDisplayDeviceID.Text = deviceItemInfo.DisplayDeviceID ?? string.Empty;
                txtDeviceName.Text = deviceItemInfo.DeviceName ?? string.Empty;
                txtSerialNumber.Text = deviceItemInfo.SerialNumber ?? string.Empty;
                txtInternalID.Text = deviceItemInfo.InternalID ?? string.Empty;
                txtRootServer.Text = deviceItemInfo.RootFolder ?? string.Empty;
                txtDeviceFolderName.Text = deviceItemInfo.DeviceFolder ?? string.Empty;

                //txtDeviceName.Enabled = false;
                if (deviceItemInfo.DeviceGroupID.HasValue)
                {
                    cbGroup.SelectedValue = deviceItemInfo.DeviceGroupID.Value;
                }
                else
                {
                    cbGroup.SelectedIndex = -1; // Clear selection if no group found
                }

                // Select the correct device type in the combo box (assuming cbDeviceType is populated)
                if (deviceItemInfo.DeviceTypeID.HasValue)
                {
                    cbDeviceType.SelectedValue = deviceItemInfo.DeviceTypeID.Value;
                }
                else
                {
                    cbDeviceType.SelectedIndex = -1; // Clear selection if no device type found
                }
                if (deviceItemInfo.DeviceTypeID.Value == 11)
                {
                    txtDeviceID.Enabled = false;
                }

                // Handle the ProvideLiveFeed radio buttons
                if (deviceItemInfo.IsLiveFeed.HasValue)
                {
                    rdoLivefeedyes.Checked = deviceItemInfo.IsLiveFeed.Value;
                    rdoLivefeedNo.Checked = !deviceItemInfo.IsLiveFeed.Value;
                }
                else
                {
                    // If ProvideLiveFeed is null, uncheck both
                    rdoLivefeedyes.Checked = false;
                    rdoLivefeedNo.Checked = false;
                }

                if (deviceItemInfo.IsPortable.HasValue)
                {
                    rdoPortableYes.Checked = deviceItemInfo.IsPortable.Value;
                    rdoPortableNo.Checked = !deviceItemInfo.IsPortable.Value;
                }
                else
                {
                    rdoPortableYes.Checked = false;
                    rdoPortableNo.Checked = true;
                }
                if (!string.IsNullOrEmpty(txtRootServer.Text))
                {
                    rdoImportYes.Checked = true;
                    rdoImportNo.Checked = false;
                }

                if (!string.IsNullOrWhiteSpace(deviceItemInfo.VideoFolder))
                {
                    txtVideoFolder.Text = deviceItemInfo.VideoFolder;
                }

                if (deviceItemInfo.IsLiveFeed.HasValue && deviceItemInfo.IsLiveFeed.Value && !string.IsNullOrWhiteSpace(deviceItemInfo.LiveDetails))
                {
                    try
                    {
                        var liveDetailsXml = XElement.Parse(deviceItemInfo.LiveDetails);

                        var protocolTypeValue = liveDetailsXml.Element("ProtocolType")?.Value;

                        if (!string.IsNullOrWhiteSpace(protocolTypeValue) && int.TryParse(protocolTypeValue, out int protocolId))
                        {
                            cbProtocolType.SelectedValue = protocolId;
                        }
                        else
                        {
                            cbProtocolType.SelectedIndex = 0;
                        }
                        txtURL.Text = liveDetailsXml.Element("URL")?.Value ?? string.Empty;
                        txtUsername.Text = liveDetailsXml.Element("Username")?.Value ?? string.Empty;
                        txtPassword.Text = liveDetailsXml.Element("Password")?.Value ?? string.Empty;
                    }
                    catch (Exception ex)
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "LiveDetailsXML", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                else
                {
                    cbProtocolType.SelectedIndex = 0;
                    txtURL.Clear();
                    txtUsername.Clear();
                    txtPassword.Clear();
                }
            }
            else
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "DeviceInfoError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private void EditDevice_Load(object sender, EventArgs e)
        {
            try
            {

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading the Device Registration form: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "FormLoading", UserSession.UserCaptions, ref AlertCaption);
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
                commonService.LogError("Error occurred while canceling the device registration: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "RegCancel", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDetect_Click(object sender, EventArgs e)
        {
            try
            {
                bool IsDetected = false;
                string query = "SELECT * FROM Win32_PnPEntity";
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(query))
                {
                    foreach (ManagementObject device in searcher.Get())
                    {
                        string deviceName = device["Name"]?.ToString();
                        string deviceId = device["DeviceID"]?.ToString();
                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        commonService.LogError("deviceId: " + deviceId + "deviceName:" + deviceName);
                        if (!string.IsNullOrEmpty(deviceName) && (deviceName.Contains("LF") || deviceName.Contains("MTP") || deviceName.Contains("PB")))
                        {
                            string[] deviceIdParts = deviceId.Split('\\');
                            string lastPartOfDeviceId = deviceIdParts.Length > 0 ? deviceIdParts[deviceIdParts.Length - 1] : string.Empty;

                            txtDeviceName.Text = deviceName;
                            txtDeviceID.Text = deviceId.Replace("\\", "\\\\");
                            txtDisplayDeviceID.Text = lastPartOfDeviceId;
                            IsDetected = true;
                            break; // Stop searching once the device is found
                        }
                    }
                }

                if (IsDetected == false)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ConnectionError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while detecting the device: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "DetectingDeviceError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (rdoPortableYes.Checked && String.IsNullOrWhiteSpace(txtVideoFolder.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidVideoFolderPath", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (rdoImportYes.Checked && String.IsNullOrWhiteSpace(txtRootServer.Text))
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidRootServerFolderPath", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (rdoImportYes.Checked && String.IsNullOrWhiteSpace(txtDeviceFolderName.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidDeviceFolderPath", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if ((int)cbDeviceType.SelectedValue == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidDevice", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if ((int)cbGroup.SelectedValue == 0)
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidGroup", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                if (rdoLivefeedyes.Checked)
                {
                    if ((int)cbProtocolType.SelectedValue == 0)
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidProtocolType", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    if (String.IsNullOrWhiteSpace(txtURL.Text))
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidLiveFeedURL", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    if (String.IsNullOrWhiteSpace(txtUsername.Text))
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidUsername", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    if (String.IsNullOrWhiteSpace(txtPassword.Text))
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidPassword", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                }

                int deviceTypeVal = (int)cbDeviceType.SelectedValue;
                AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);


                if (string.IsNullOrWhiteSpace(txtDeviceName.Text) ||
                string.IsNullOrWhiteSpace(txtDeviceID.Text) ||
                string.IsNullOrWhiteSpace(txtDisplayDeviceID.Text) ||
                string.IsNullOrWhiteSpace(txtSerialNumber.Text) )
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ValidRequiredFields", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                try
                {
                    AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    //  Check if the devicename already exists
                    int DeviceDetailsExist = common.ValidateDeviceNameByID(deviceItemID, txtDeviceName.Text,txtDeviceID.Text, txtDisplayDeviceID.Text, UserSession.CustomerID);
                    if (DeviceDetailsExist != 0)
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "DeviceNameExist", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    string liveDetails = string.Empty;
                    if (rdoLivefeedyes.Checked)
                    {
                        var liveDetailsObj = new XElement("LiveDetails",
                            new XElement("ProtocolType", cbProtocolType.SelectedValue),
                            new XElement("URL", txtURL.Text.Trim()),
                            new XElement("Username", txtUsername.Text.Trim()),
                            new XElement("Password", txtPassword.Text.Trim())
                        );

                        liveDetails = liveDetailsObj.ToString(SaveOptions.DisableFormatting);
                    }
                    Device device = new Device
                    {
                        DeviceItemID = deviceItemID,
                        DeviceID = txtDeviceID.Text,
                        DeviceTypeID = (int)cbDeviceType.SelectedValue,
                        CustomerID = UserSession.CustomerID,
                        UserID = UserSession.UserID,
                        DisplayDeviceID = txtDisplayDeviceID.Text,
                        DeviceName = txtDeviceName.Text.Trim(),
                        SerialNumber = txtSerialNumber.Text.Trim(),
                        InternalID = txtInternalID.Text,
                        IsActive = true,
                        IsPortable = rdoPortableYes.Checked ? true : false,
                        VideoFolder = txtVideoFolder.Text,
                        RootFolder = txtRootServer.Text.Trim(),
                        DeviceFolder = txtDeviceFolderName.Text.Trim(),
                        IsAutoImport = rdoImportYes.Checked,
                        DeviceGroupID = (int)cbGroup.SelectedValue,
                        IsLiveFeed = rdoLivefeedyes.Checked,
                        LiveDetails = liveDetails
                    };

                    int deviceItemId = common.RegisterDevice(device);
                    if (deviceItemId != -1)
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "DeviceUpdate", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        ClearForm();
                        this.Hide();

                        LiveDetails objForm = new LiveDetails();
                        objForm.TopLevel = false;
                        objForm.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
                        objForm.Dock = DockStyle.Fill;
                        objForm.Show();
                    }
                    else
                    {
                        var errorMsg = "Failed to register the device. Please check the error log for more details.";
                        common.LogError(errorMsg);
                        AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "RegError", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    AegentBusinessAccess common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    common.LogError("Error occurred while registering device: " + ex.Message);

                    AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "RegistrationDeviceError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while registering device: " + ex.Message);

                AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "RegistrationLiveDeviceError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }
        private void ClearForm()
        {
            try
            {
                txtDeviceID.Text = string.Empty;
                txtDisplayDeviceID.Text = string.Empty;
                txtDeviceName.Text = string.Empty;
                txtSerialNumber.Text = string.Empty;
                txtInternalID.Text = string.Empty;
                txtRootServer.Text = string.Empty;
                txtDeviceFolderName.Text = string.Empty;
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "ClearingDeviceError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while clearing the form: " + ex.Message);
            }
        }
        private void rdoImportYes_CheckedChanged(object sender, EventArgs e)
        {
            pnl_P300.Visible = true;
        }

        private void rdoImportNo_CheckedChanged(object sender, EventArgs e)
        {
            if (rdoImportNo.Checked)
            {
                pnl_P300.Visible = false;
                txtRootServer.Text = string.Empty;
                txtDeviceFolderName.Text = string.Empty;
            }

        }


        private void rdoPortableYes_CheckedChanged(object sender, EventArgs e)
        {
            lblVideoFolder.Visible = true;
            txtVideoFolder.Visible = true;
        }

        private void rdoPortableNo_CheckedChanged(object sender, EventArgs e)
        {
            lblVideoFolder.Visible = false;
            txtVideoFolder.Visible = false;
        }
        private void rdoLivefeedyes_CheckedChanged(object sender, EventArgs e)
        {
            pnlLiveFeed.Visible = true;
        }

        private void rdoLivefeedNo_CheckedChanged(object sender, EventArgs e)
        {
            pnlLiveFeed.Visible = false;
        }

        private void btnAddGroup_Click(object sender, EventArgs e)
        {

            string DeviceGroup = AegentConstants.DeviceGroup;
            using (var form = new AddTypePopup(DeviceGroup))
            {
                form.ShowDialog(this);
            }
            LoadGroups();
        }
     
    }
}
