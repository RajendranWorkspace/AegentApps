using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using ComponentFactory.Krypton.Toolkit;
using PortableDevices;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Management;
using PortableDeviceApiLib;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ToolTip;
using NAudio.CoreAudioApi;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using ProgressBar = System.Windows.Forms.ProgressBar;
using System.Xml.Linq;
using AegentVMS.BAL;
using AegentVMS.Common;
using System.Reflection;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ProgressBar;

namespace AegentVMS
{
    public partial class DeviceRegistration : KryptonForm
    {
        public string FormMode { get; set; }
        public DataSet dsCamera = null;
        public String DeviceSerial;
        Form progressDialog;
        ProgressBar progressBar;
        HomeForm objhomeForm;
        private int _deviceItemID;
        private string _formName;
        private Boolean _formP3000 = false;
        public string CameraDeviceName { get; set; }
        public bool IsLoading { get; set; }
        private bool _protocolLoaded = false;


        public DeviceRegistration(string formName, int deviceItemID, string deviceName, string deviceID)
        {
            InitializeComponent();
            IsLoading = true;
            string headervalue = string.Empty;
            _formName = formName;
            _deviceItemID = deviceItemID;
            ClearForm();
            cbDeviceType.Items.Clear();
            pnl_P300.Visible = false;
            pnl_autoimport.Visible = false;
            lblAutoImport.Visible = false;
            int liveFeedTop = pnlLiveFeed.Top;



            FillGroupComboBox();
            LoadProtocolTypes();
            LoadDeviceTypes();
            FillVehicleComboBox();
            if (formName == "DeviceRegistration")
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "DeviceRegistration");
                headervalue = ClsCommon.LoadFormHeaderValue("DeviceRegistration", 39, "FormDeviceRegistration", UserSession.UserCaptions);
                rdoImportNo.Checked = true;
                rdoPortableNo.Checked = true;
                rdoLivefeedNo.Checked = true;
                pnlIsPortable.Visible = false;
                //lblVideoPath.Visible = false;
                //txtVideoFolder.Visible = false;
                rdoIsvehicleno.Checked = true;
            }
            else if (formName == "EditDevice")
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "EditDevice");
                headervalue = ClsCommon.LoadFormHeaderValue("EditDevice", 39, "FormEditDevice", UserSession.UserCaptions);
                GetDeviceItemInfo(_deviceItemID);
                this.Width = 1450;
                if (UserSession.UserType == 5)
                {
                    btnAddGroup.Visible = false;
                }
            }
            else if (formName == "P3000Setup")
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "DeviceRegistration");
                headervalue = ClsCommon.LoadFormHeaderValue("DeviceRegistration", 39, "FormDeviceRegistration", UserSession.UserCaptions);
                //GetDeviceItemInfo(_deviceItemID);
                this.Width = 1450;
                if (UserSession.UserType == 5)
                {
                    btnAddGroup.Visible = false;
                }
                cbDeviceType.Enabled = false;
                cbDeviceType.SelectedValue = 13;
                txtDeviceName.Text = deviceName;
                txtDeviceID.Text = deviceID;
                txtDisplayDeviceID.Text = deviceID;
                //txtDeviceName.ReadOnly = true;
                //txtDeviceID.ReadOnly = true;
                //txtDisplayDeviceID.ReadOnly = true;
                rdoLivefeedNo.Checked = true;
                rdoIsvehicleno.Checked = true;
                _formName = "DeviceRegistration";
                _formP3000 = true;
            }
            else if (formName == "E1000Setup")
            {
                ClsCommon.LoadCaption(this, UserSession.UserCaptions, "DeviceRegistration");
                headervalue = ClsCommon.LoadFormHeaderValue("DeviceRegistration", 39, "FormDeviceRegistration", UserSession.UserCaptions);
                //GetDeviceItemInfo(_deviceItemID);
                this.Width = 1450;
                if (UserSession.UserType == 5)
                {
                    btnAddGroup.Visible = false;
                }
                txtDeviceName.Text = deviceName;
                txtDeviceID.Text = deviceID;
                txtDisplayDeviceID.Text = deviceID;
                //txtDeviceName.ReadOnly = true;
                //txtDeviceID.ReadOnly = true;
                //txtDisplayDeviceID.ReadOnly = true;

                cbDeviceType.Enabled = false;
                cbDeviceType.SelectedValue = 83;
                rdoLivefeedNo.Checked = true;
                _formName = "DeviceRegistration";
                _formP3000 = true;
            }

            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            IsLoading = false;
            this.AutoScroll = true;
        }
        public DeviceRegistration(HomeForm objmain) : this("DeviceRegistration", UserSession.DeviceItemID, string.Empty, string.Empty)
        {
            objhomeForm = objmain;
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
                    txtDeviceID.StateDisabled.Content.Color1 = Color.Black;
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
                if (!string.IsNullOrWhiteSpace(deviceItemInfo.VideoScanFolder))
                {
                    txtVideoScanFolder.Text = deviceItemInfo.VideoScanFolder;
                }
                if (deviceItemInfo.IsVehicleDevice.HasValue)
                {
                    rdoIsvehicleyes.Checked = deviceItemInfo.IsVehicleDevice.Value;
                    rdoIsvehicleno.Checked = !deviceItemInfo.IsVehicleDevice.Value;
                }
                else
                {
                    rdoIsvehicleyes.Checked = false;
                    rdoIsvehicleno.Checked = true;
                }

                if (deviceItemInfo.VehicleTypeID.HasValue)
                {
                    cbVehicle.SelectedValue = deviceItemInfo.VehicleTypeID.Value;
                }
                else
                {
                    cbVehicle.SelectedIndex = -1; // Clear selection if no group found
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
                            ApplyProtocolUI();
                        }
                        else
                        {
                            cbProtocolType.SelectedIndex = 0;
                        }

                        if (Convert.ToInt16(protocolTypeValue) == 90)
                        {
                            txtSignalServer.Text = liveDetailsXml.Element("SignalServer")?.Value ?? string.Empty;
                            txtTurnServer.Text = liveDetailsXml.Element("TurnServer")?.Value ?? string.Empty;
                            txtStreamId.Text = liveDetailsXml.Element("StreamId")?.Value ?? string.Empty;
                            txtWebRTCPassword.Text = liveDetailsXml.Element("Password")?.Value ?? string.Empty;
                        }
                        else
                        {

                            txtURL.Text = liveDetailsXml.Element("URL")?.Value ?? string.Empty;
                            txtUsername.Text = liveDetailsXml.Element("Username")?.Value ?? string.Empty;
                            txtPassword.Text = liveDetailsXml.Element("Password")?.Value ?? string.Empty;
                        }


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
        private void InitializeProgressDialog()
        {
            try
            {
                string ProgressDialogtxt = ClsCommon.LoadDropDownDefaultValue("ImportVideos", 38, "ProgressDialog", UserSession.UserCaptions);
                progressDialog = new Form()
                {
                    Width = 500,
                    Height = 100,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    Text = ProgressDialogtxt,
                    StartPosition = FormStartPosition.CenterScreen
                };

                progressBar = new ProgressBar()
                {
                    Width = 400,
                    Height = 10,
                    Visible = true,
                    Style = ProgressBarStyle.Continuous
                };

                progressDialog.Controls.Add(progressBar);

                // Center the ProgressBar both horizontally and vertically
                progressBar.Left = (progressDialog.Width - progressBar.Width) / 2;
                progressBar.Top = (progressDialog.Height - progressBar.Height) / 2 - 20; // Adjusted for top margin
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while initializing the progress dialog: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "ProgressDialogError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        //public DeviceRegistration(HomeForm objmain)
        //{

        //    InitializeComponent();
        //   // objhomeForm = objmain;
        //    //cbDeviceType.SelectedIndexChanged += new EventHandler(cbDeviceType_SelectedIndexChanged);
        //    //rdoImportNo.Checked = true;
        //    //rdoPortableNo.Checked = true;
        //    //rdoLivefeedNo.Checked = true;
        //    //pnlIsPortable.Visible = false;
        //    //lblVideoPath.Visible = false;
        //    //txtVideoFolder.Visible = false;
        //    //Gthis.Move += DeviceRegistration_Move;
        //}

        private void cbDeviceType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if ((int)cbDeviceType.SelectedValue == 0)
            {
                txtDeviceID.Text = "";
            }

            if ((int)cbDeviceType.SelectedValue == 11) //"FITT360PB"    
            {

                btnDetect.Visible = true;
                txtDeviceID.Enabled = false;
                txtDeviceID.StateDisabled.Content.Color1 = Color.Black;

                lblAutoImport.Visible = true;
                pnl_autoimport.Visible = true;
                pnl_P300.Visible = false;
                rdoImportNo.Checked = true;
                rdoPortableYes.Checked = true;
                if (_formName != "EditDevice")
                {
                    txtDeviceID.Text = "";
                    txtVideoFolder.Text = "record";
                    txtVideoScanFolder.Text = "";
                }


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
                if (_formName != "EditDevice")
                {
                    txtVideoFolder.Text = "";
                    txtVideoScanFolder.Text = "";
                }

            }
            else if ((int)cbDeviceType.SelectedValue == 13 || (int)cbDeviceType.SelectedValue == 83) //"P3000" & "BOLD"
            {
                btnDetect.Visible = false;
                txtDeviceID.Enabled = true;
                pnl_autoimport.Visible = true;
                lblAutoImport.Visible = true;
                pnl_P300.Visible = false;
                rdoImportNo.Checked = true;
                rdoPortableYes.Checked = true;

                if (_formName != "EditDevice")
                {
                    txtVideoFolder.Text = "DCIM";
                    txtVideoScanFolder.Text = "video";
                }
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
                //lblVideoPath.Visible = false;

                if (_formName != "EditDevice")
                {
                    txtVideoFolder.Text = "";
                    txtVideoScanFolder.Text = "";
                }
            }
        }

        private void DeviceRegistration_Load(object sender, EventArgs e)
        {
            try
            {
                if (_formName == "DeviceRegistration")
                {
                    bool isValid = ValidateDeviceLimit();
                    if (!isValid)
                    {
                        this.BeginInvoke(new Action(() =>
                        {
                            this.Hide();
                        }));
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService =
                    new AegentBusinessAccess(
                        UserSession.isLocalServer,
                        UserSession.isRemoteServer,
                        UserSession.isHybridServer);

                commonService.LogError(
                    "Error occurred while loading the Device Registration form: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = ClsCommon.LoadAlertMessage(
                    "DeviceRegistration", 28, "LoadError",
                    UserSession.UserCaptions, ref AlertCaption);

                MessageBox.Show(
                    AlertMessage + " " + ex.Message,
                    AlertCaption,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LoadDeviceTypes()
        {
            // Add the other items to the ComboBox
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer); // Ensure it's correctly instantiated
                                                                                                                                                              //var dictionaryEntries = commonService.GetAllCameraType();
            string DeviceType = AegentConstants.DeviceType;
            var dictionaryEntries = commonService.GetDictionaryEntryByCategory(DeviceType);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "DeviceType", UserSession.UserCaptions);

            if (dictionaryEntries != null)
            {
                var userDeviceDetailsList = dictionaryEntries.Select(entry => new DictionaryEntry
                {
                    DictionaryEntryID = entry.DictionaryEntryID, // Directly access properties
                    DictionaryEntryName = entry.DictionaryEntryName
                }).ToList();

                // Insert a "Select Device" placeholder
                userDeviceDetailsList.Insert(0, new DictionaryEntry
                {
                    DictionaryEntryID = 0, // Use 0 or -1 for a placeholder item
                    DictionaryEntryName = dropdowndefault //"-- Select Device --"
                });

                // Bind the list to the Device dropdown
                cbDeviceType.DisplayMember = "DictionaryEntryName"; // Make sure this matches your property name
                cbDeviceType.ValueMember = "DictionaryEntryID"; // Make sure this matches your property name
                cbDeviceType.DataSource = userDeviceDetailsList;
                cbDeviceType.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbDeviceType.AutoCompleteSource = AutoCompleteSource.ListItems;
                // Set default selection to the placeholder




            }
            else
            {
                cbDeviceType.DataSource = null; // Clear the Device dropdown if no data
            }
        }
        private void LoadProtocolTypes()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //var dictionaryEntries = commonService.GetAllProtocolTypes();
            string ProtocolType = AegentConstants.ProtocolType;
            var dictionaryEntries = commonService.GetDictionaryEntryByCategory(ProtocolType);

            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "Protocol", UserSession.UserCaptions);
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
                _protocolLoaded = true;
                ApplyProtocolUI();
            }
            else
            {
                cbProtocolType.DataSource = null; // Clear dropdown if no data
            }
        }
        public void FillGroupComboBox()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int DeviceGroup = Convert.ToInt32(ConfigurationManager.AppSettings["DeviceGroup"]);
            int DeviceGroup = Convert.ToInt32(AegentConstants.DeviceGroup);
            int CustomerID = UserSession.CustomerID;
            var group = commonService.GetGroupsByType(DeviceGroup, CustomerID);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "DeviceGroup", UserSession.UserCaptions);

            if (group != null)
            {

                var groupList = group.Select(groups => new Groups
                {
                    GroupID = groups.GroupID, // Directly access properties
                    GroupName = groups.GroupName
                }).ToList();

                // Insert a "Select Device" placeholder
                groupList.Insert(0, new Groups
                {
                    GroupID = 0, // Use 0 or -1 for a placeholder item
                    GroupName = dropdowndefault //"-- Select Group --"
                });

                // Bind the list to the Device dropdown
                cbGroup.DisplayMember = "GroupName"; // Make sure this matches your property name
                cbGroup.ValueMember = "GroupID"; // Make sure this matches your property name
                cbGroup.DataSource = groupList;

                // Set default selection to the placeholder
                cbGroup.SelectedIndex = 0;
                cbGroup.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbGroup.AutoCompleteSource = AutoCompleteSource.ListItems;


            }
            else
            {
                cbGroup.DataSource = null; // Clear the Device dropdown if no data
            }


        }
        public void FillVehicleComboBox()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int DeviceGroup = Convert.ToInt32(ConfigurationManager.AppSettings["DeviceGroup"]);
            int VehicleType = Convert.ToInt32(AegentConstants.VehicleType);
            int CustomerID = UserSession.CustomerID;
            var group = commonService.GetGroupsByType(VehicleType, CustomerID);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "Vehicle", UserSession.UserCaptions);

            if (group != null)
            {

                var groupList = group.Select(groups => new Groups
                {
                    GroupID = groups.GroupID, // Directly access properties
                    GroupName = groups.GroupName
                }).ToList();

                // Insert a "Select Device" placeholder
                groupList.Insert(0, new Groups
                {
                    GroupID = 0, // Use 0 or -1 for a placeholder item
                    GroupName = dropdowndefault //"-- Select Group --"
                });

                // Bind the list to the Device dropdown
                cbVehicle.DisplayMember = "GroupName"; // Make sure this matches your property name
                cbVehicle.ValueMember = "GroupID"; // Make sure this matches your property name
                cbVehicle.DataSource = groupList;

                // Set default selection to the placeholder
                cbVehicle.SelectedIndex = 0;
                cbVehicle.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbVehicle.AutoCompleteSource = AutoCompleteSource.ListItems;
            }
            else
            {
                cbVehicle.DataSource = null; // Clear the Device dropdown if no data
            }


        }
        private bool ValidateDeviceLimit()
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                DataTable dtDeviceUserLimit = commonService.ValidateDeviceUserLimit(UserSession.CustomerID);
                int NoofDevices = 0;
                int AvailableDevices = UserSession.NoofDevices;
                if (dtDeviceUserLimit != null)
                {
                    if (dtDeviceUserLimit.Rows.Count > 0)
                    {
                        if (dtDeviceUserLimit.Rows[0]["NoofDevices"] != null)
                        {
                            NoofDevices = Convert.ToInt16(dtDeviceUserLimit.Rows[0]["NoofDevices"]);
                        }
                        if (AvailableDevices <= NoofDevices)
                        {
                            string AlertCaption = string.Empty;
                            string AlertMessage = string.Empty;
                            AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "ValidateNoofDevice", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "CancelError", UserSession.UserCaptions, ref AlertCaption);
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
                        //commonService.LogError("deviceId: " + deviceId + "deviceName:" + deviceName);
                        //if (!string.IsNullOrEmpty(deviceName) && (deviceName.Contains("LF") || deviceName.Contains("MTP") || deviceName.Contains("StandardPS/2Keyboard")))
                        if (!string.IsNullOrEmpty(deviceName) && (deviceName.Contains("LF") || deviceName.Contains("PB")))
                        {
                            string[] deviceIdParts = deviceId.Split('\\');
                            string lastPartOfDeviceId = deviceIdParts.Length > 0 ? deviceIdParts[deviceIdParts.Length - 1] : string.Empty;

                            txtDeviceName.Text = deviceName;
                            //txtDeviceID.Text = deviceId.Replace("\\", "\\\\");
                            txtDeviceID.Text = lastPartOfDeviceId;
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
                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "ValidDeviceConnectivity", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while detecting the device: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "DetectingDevice", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            string liveDetails = string.Empty;
            var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                if (_formName == "DeviceRegistration")
                {
                    bool IsValidDevice = ValidateDeviceLimit();
                    if (IsValidDevice == false)
                    {
                        return;
                    }
                }


                if (rdoPortableYes.Checked && String.IsNullOrWhiteSpace(txtVideoFolder.Text))
                {

                    AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidVideoFolderPath", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if ((int)cbDeviceType.SelectedValue == 13 || (int)cbDeviceType.SelectedValue == 83) //P3000 & BOLD CAMERAS
                {
                    if (rdoPortableYes.Checked && string.IsNullOrWhiteSpace(txtVideoScanFolder.Text))
                    {

                        AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidVideoScanFolderPath", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }


                if (rdoImportYes.Checked && String.IsNullOrWhiteSpace(txtRootServer.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidRootServerFolderPath", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (rdoImportYes.Checked && String.IsNullOrWhiteSpace(txtDeviceFolderName.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidDeviceFolderPath", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (rdoIsvehicleyes.Checked && (int)cbVehicle.SelectedValue == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidVehicleType", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }



                if (rdoLivefeedyes.Checked)
                {
                    XElement liveDetailsObj;

                    int protocolId = (int)cbProtocolType.SelectedValue;

                    if (protocolId == 0)

                    {

                        AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidProtocolType", UserSession.UserCaptions, ref AlertCaption);

                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        return;

                    }

                    if (protocolId == 90)

                    {
                        if (string.IsNullOrWhiteSpace(txtSignalServer.Text))

                        {
                            //AlertMessage = "Please enter the signal server.";
                            AlertMessage = ClsCommon.LoadAlertMessage(_formName,28,"ValidSignalServer",UserSession.UserCaptions,ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            txtSignalServer.Show();
                            return;
                        }

                        if (string.IsNullOrWhiteSpace(txtStreamId.Text))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage(_formName,28, "ValidStreamId", UserSession.UserCaptions,ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            txtStreamId.Show();
                            return;
                        }

                        if (string.IsNullOrWhiteSpace(txtWebRTCPassword.Text))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidWebRTCPassword", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            txtWebRTCPassword.Show();
                            return;

                        }

                        liveDetailsObj = new XElement("LiveDetails",

                          new XElement("ProtocolType", protocolId),

                          new XElement("SignalServer", txtSignalServer.Text.Trim()),

                          new XElement("TurnServer", txtTurnServer.Text.Trim()),

                          new XElement("StreamId", txtStreamId.Text.Trim()),

                          new XElement("Password", txtWebRTCPassword.Text.Trim())

                         );

                    }

                    else

                    {

                        if (string.IsNullOrWhiteSpace(txtURL.Text))

                        {

                            AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidLiveFeedURL", UserSession.UserCaptions, ref AlertCaption);

                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                            return;

                        }

                        if (string.IsNullOrWhiteSpace(txtUsername.Text) && !string.IsNullOrWhiteSpace(txtPassword.Text))

                        {

                            AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidUsername", UserSession.UserCaptions, ref AlertCaption);

                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                            return;

                        }

                        if (string.IsNullOrWhiteSpace(txtPassword.Text) && !string.IsNullOrWhiteSpace(txtUsername.Text))

                        {

                            AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidPassword", UserSession.UserCaptions, ref AlertCaption);

                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                            return;

                        }

                        liveDetailsObj = new XElement("LiveDetails",

                          new XElement("ProtocolType", protocolId),

                          new XElement("URL", txtURL.Text.Trim()),

                          new XElement("Username", txtUsername.Text.Trim()),

                          new XElement("Password", txtPassword.Text.Trim())

                      );

                    }

                    liveDetails = liveDetailsObj.ToString(SaveOptions.DisableFormatting);

                }



                if ((int)cbGroup.SelectedValue == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidGroupType", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if ((int)cbDeviceType.SelectedValue == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidDeviceType", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int deviceTypeVal = (int)cbDeviceType.SelectedValue;

                if (string.IsNullOrWhiteSpace(txtDeviceName.Text) ||
                string.IsNullOrWhiteSpace(txtDeviceID.Text) ||
                string.IsNullOrWhiteSpace(txtDisplayDeviceID.Text) ||
                string.IsNullOrWhiteSpace(txtSerialNumber.Text))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "ValidFields", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                try
                {

                    if (_formName == "DeviceRegistration")
                    {
                        //  Check if the deviceid, displaydeviceid and devicename already exists
                        int DeviceDetailsExist = common.ValidateDeviceDetails(txtDeviceID.Text, txtDisplayDeviceID.Text, txtDeviceName.Text, UserSession.CustomerID);
                        if (DeviceDetailsExist != 0)
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, DeviceDetailsExist.ToString(), UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }
                    else if (_formName == "EditDevice")
                    {
                        //  Check if the devicename already exists
                        int DeviceDetailsExist = common.ValidateDeviceNameByID(_deviceItemID, txtDeviceName.Text, txtDeviceID.Text, txtDisplayDeviceID.Text, UserSession.CustomerID);
                        if (DeviceDetailsExist != 0)
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, DeviceDetailsExist.ToString(), UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }
                    //else if (_formName == "")
                    //{

                    //}                    
                    if (_formName == "DeviceRegistration")
                    {
                        _deviceItemID = 0;
                    }

                    var device = new Device
                    {
                        DeviceItemID = _deviceItemID,
                        DeviceTypeID = (int)cbDeviceType.SelectedValue,
                        DeviceID = txtDeviceID.Text,
                        DisplayDeviceID = txtDisplayDeviceID.Text,
                        DeviceName = txtDeviceName.Text,
                        InternalID = txtInternalID.Text,
                        SerialNumber = txtSerialNumber.Text,
                        IsActive = true,
                        RootFolder = txtRootServer.Text,
                        DeviceFolder = txtDeviceFolderName.Text,
                        IsAutoImport = rdoImportYes.Checked ? true : false,
                        IsPortable = rdoPortableYes.Checked ? true : false,
                        VideoFolder = rdoPortableYes.Checked ? txtVideoFolder.Text : "",
                        VideoScanFolder = rdoPortableYes.Checked ? txtVideoScanFolder.Text : "",
                        IsLiveFeed = rdoLivefeedyes.Checked ? true : false,
                        DeviceGroupID = (int)cbGroup.SelectedValue,
                        LiveDetails = liveDetails,
                        AddedByID = UserSession.UserID,
                        IsVehicleDevice = rdoIsvehicleyes.Checked ? true : false,
                        VehicleTypeID = (int)cbVehicle.SelectedValue,

                    };
                    int deviceItemId = common.RegisterDevice(device);
                    if (deviceItemId != -1)
                    {
                        var deviceLog = new DeviceLog
                        {
                            UserID = UserSession.UserID,
                            LogType = 8, // LogType 8 for Device Registration
                            LogDate = DateTime.Now,
                            LogNotes = "Device:" + txtDeviceName.Text + "| DeviceID: " + txtDeviceID.Text,
                            LogAction = _formName,
                            FilePath = "",
                            FileID = 0
                        };

                        common.InsertDeviceLog(deviceLog);

                        UserSession.DeviceItemID = deviceItemId;
                        UserSession.DeviceID = txtDisplayDeviceID.Text;
                        UserSession.DeviceTypeID = deviceTypeVal;
                        CameraDeviceName = txtDeviceName.Text;

                        if (_formName == "DeviceRegistration")
                        {

                            AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "DeviceRegister", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                            if (_formP3000)
                            {
                                this.DialogResult = DialogResult.OK;
                                this.Close();
                            }
                        }
                        else if (_formName == "EditDevice")
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "DeviceUpdate", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else if (_formName == "")
                        {

                        }


                        ClearForm();
                        this.Hide();
                    }
                    else
                    {
                        var errorMsg = "Failed to register the device. Please check the error log for more details.";
                        common.LogError(errorMsg);
                        AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "RegError", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    common.LogError("Error occurred while registering device: " + ex.Message);
                    AlertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "RegistrationError", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

            }
            catch (Exception ex)
            {
                common.LogError("Error occurred while registering device: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "LogError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

            }

        }
        public async void CopyFilesFromSourceToDestination(string sourceFolderPath, string destinationFolderPath, bool IsMappedDrive)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            try
            {


                if (string.IsNullOrEmpty(sourceFolderPath))
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "DestFolderEmpty", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                InitializeProgressDialog();


                string[] sourceFiles = Directory.GetFiles(sourceFolderPath);
                string[] videoExtensions = { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv", ".webm" };

                string[] videoFiles = sourceFiles
                    .Where(file => videoExtensions.Contains(Path.GetExtension(file).ToLower()))
                    .ToArray();


                int totalFiles = sourceFiles.Length;

                if (totalFiles == 0)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "SourceFolder", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    return;
                }

                HashSet<string> existingFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                List<string> duplicateFilesInDb = new List<string>();
                int copiedFilesCount = 0;
                int errorFilesCount = 0;

                var commons = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                var deviceRequest = new DeviceFileRequest
                {
                    DeviceItemID = UserSession.DeviceItemID,
                    CustomerID = UserSession.CustomerID,
                    UserID = UserSession.UserID
                };

                var fileNames = await commons.GetDeviceFileNamesAsync(deviceRequest);

                if (fileNames.Count > 0)
                {
                    foreach (var file in fileNames)
                    {
                        existingFiles.Add(file.ToString());
                    }
                }

                // Define the video file extensions you want to filter
                //    HashSet<string> videoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                //{
                //    ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv", ".webm"
                //};

                // Filter the source files to only include video files
                HashSet<string> sourceFileNames = new HashSet<string>(
                    sourceFiles
                        .Where(file => videoExtensions.Contains(Path.GetExtension(file)))
                        .Select(file => Path.GetFileName(file)),
                    StringComparer.OrdinalIgnoreCase
                );

                foreach (string fileName in sourceFileNames)
                {
                    if (existingFiles.Contains(fileName))
                    {
                        sourceFiles = sourceFiles.Where(file => !Path.GetFileName(file).Equals(fileName, StringComparison.OrdinalIgnoreCase)).ToArray();
                    }
                }

                progressBar.Minimum = 0;
                progressBar.Maximum = totalFiles;
                progressBar.Value = 0;
                progressDialog.Show();


                for (int i = 0; i < videoFiles.Length; i++)
                {
                    string sourceFile = videoFiles[i];
                    string fileName = Path.GetFileName(sourceFile);

                    string currentDate = DateTime.Now.ToString("yyyyMMdd");
                    string dateWiseFolderPath = Path.Combine(destinationFolderPath, currentDate);

                    // Create the date-wise folder if it doesn't exist
                    if (!Directory.Exists(dateWiseFolderPath))
                    {
                        Directory.CreateDirectory(dateWiseFolderPath);
                    }

                    // Create the destination path for the file
                    string destinationFilePath = Path.Combine(dateWiseFolderPath, fileName);

                    string destinationFile = Path.Combine(dateWiseFolderPath, fileName);

                    var filedata = new FileInfo(sourceFile);
                    string strFileType = Path.GetExtension(fileName);

                    try
                    {
                        if (existingFiles.Contains(fileName))
                        {
                            duplicateFilesInDb.Add(fileName);
                            continue;
                        }

                        if (File.Exists(destinationFile))
                        {
                            duplicateFilesInDb.Add(fileName);
                            continue;
                        }

                        // Get CreationTime and LastWriteTime
                        DateTime creationTime = filedata.CreationTime;
                        DateTime lastWriteTime = filedata.LastWriteTime;

                        // Compare the two times and take the least
                        DateTime leastTime = (creationTime < lastWriteTime) ? creationTime : lastWriteTime;

                        string strFilePath = dateWiseFolderPath.Replace(destinationFolderPath + "\\", "");

                        bool isDateTimeError = false;
                        DateTime VideoFileCreationDate = ClsCommon.GetFileCreationTime(sourceFile, UserSession.DeviceTypeID, ref isDateTimeError);

                        if (!isDateTimeError)
                        {
                            var fileDetails = new DeviceFiles
                            {
                                FileName = fileName,
                                FilePath = strFilePath, //UserSession.LocalPath,
                                FileDate = VideoFileCreationDate, //leastTime,
                                FileType = strFileType.TrimStart('.'),
                                FileLength = filedata.Length,
                                CustomerID = UserSession.CustomerID,
                                UserID = UserSession.UserID,
                                DeviceItemID = UserSession.DeviceItemID,
                                RestoreDate = null,
                                IsReserve = false,
                                ReserveDate = null,
                                IsActive = true
                            };

                            var fileStream = new FileStream(sourceFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                            fileStream.Close();

                            if (UserSession.DeleteAfterCopy)
                            {
                                File.Move(sourceFile, destinationFile);
                            }
                            else
                            {
                                File.Copy(sourceFile, destinationFile);
                            }
                            copiedFilesCount++;
                            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                            commonService.InsertDeviceFile(fileDetails);


                        }
                        else
                        {
                            errorFilesCount++;
                        }



                    }


                    catch (Exception ex)
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FilesCopied", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }

                    progressBar.Value = i + 1;
                }

                progressDialog.Close();


                string alertmsg = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FilesCopied", UserSession.UserCaptions, ref AlertCaption);
                alertmsg = alertmsg.Replace("{copiedFilesCount}", Convert.ToString(copiedFilesCount) + " " + "\n").Replace("{duplicateFilesCount}", Convert.ToString(duplicateFilesInDb.Count) + " " + "\n").Replace("{totalErrorFilesCount}", Convert.ToString(errorFilesCount)); ;
                MessageBox.Show(alertmsg, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (IsMappedDrive)
                {
                    // Optionally, disconnect the network drive
                    ClsCommon.DisconnectNetworkDrive(destinationFolderPath);
                }
                duplicateFilesInDb.Clear();
                this.Close(); // Close the DeviceRegistration form
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while importing the videos: " + ex.Message);
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "ImportVideoError", UserSession.UserCaptions, ref AlertCaption);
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
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FormClearing", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while clearing the form: " + ex.Message);
            }
        }

        //public void CopyDeviceFiles(PortableDeviceCollection devices)
        //{
        //    try
        //    {
        //        string BackupFolder = ConfigurationManager.AppSettings["BackUpFolder"];
        //        string TransferFolderPath = UserSession.LocalPath;

        //        int copiedFilesCount = 0;
        //        int duplicateFilesCount = 0;
        //        int totalErrorFilesCount = 0;
        //        InitializeProgressDialog();


        //        HashSet<string> existingFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        //        var deviceRequest = new DeviceFileRequest
        //        {
        //            DeviceItemID = UserSession.DeviceItemID,
        //            CustomerID = UserSession.CustomerID,
        //            UserID = UserSession.UserID
        //        };

        //        var commons = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        //        var fileNamesTask = commons.GetDeviceFileNamesAsync(deviceRequest);

        //        var fileNames = fileNamesTask.GetAwaiter().GetResult();
        //        if (fileNames != null && fileNames.Count > 0)
        //        {
        //            foreach (var file in fileNames)
        //            {
        //                existingFiles.Add(file);
        //            }
        //        }

        //        BackgroundWorker worker = new BackgroundWorker();
        //        worker.WorkerReportsProgress = true;
        //        worker.WorkerSupportsCancellation = true;

        //        worker.DoWork += (s, eArgs) =>
        //        {
        //            int totalFiles = 0;

        //            // First pass: Count total files
        //            foreach (var device in devices)
        //            {
        //                string deviceID = Convert.ToString(device.DeviceId).ToLower();
        //                if (deviceID != null && deviceID.Contains("u"))
        //                {
        //                    device.Connect();
        //                    var rootfolder = device.Root;
        //                    IPortableDeviceContent content = device.getContents();
        //                    PortableDeviceFolder.EnumerateContents(ref content, rootfolder);

        //                    foreach (var fileItem in rootfolder.Files)
        //                    {
        //                        if (fileItem is PortableDeviceFolder childFolder)
        //                        {
        //                            PortableDeviceFolder.EnumerateContents(ref content, childFolder);
        //                            totalFiles += childFolder.Files.Count;
        //                        }
        //                    }

        //                    device.Disconnect();
        //                }
        //            }

        //            // Second pass: Copy files
        //            foreach (var device in devices)
        //            {
        //                string deviceID = Convert.ToString(device.DeviceId).ToLower();
        //                if (deviceID != null && deviceID.Contains("u"))
        //                {
        //                    device.Connect();
        //                    var rootfolder = device.Root;
        //                    IPortableDeviceContent content = device.getContents();
        //                    PortableDeviceFolder.EnumerateContents(ref content, rootfolder);

        //                    foreach (var fileItem in rootfolder.Files)
        //                    {
        //                        if (fileItem is PortableDeviceFolder childFolder)
        //                        {
        //                            PortableDeviceFolder.EnumerateContents(ref content, childFolder);
        //                            foreach (var childFile in childFolder.Files)
        //                            {
        //                                if (childFile.Name == BackupFolder)
        //                                {
        //                                    if (childFile is PortableDeviceFolder configFolder)
        //                                    {
        //                                        PortableDeviceFolder.EnumerateContents(ref content, configFolder);
        //                                        var filesToCopy = configFolder.Files
        //                                        .OfType<PortableDeviceFile>() // Filters and casts to PortableDeviceFile
        //                                        .Where(file => !existingFiles.Contains(file.Name)) // Only copy non-duplicate files
        //                                        .ToList();

        //                                        ((PortableDeviceFolder)configFolder).CopyFolderToPC(device, TransferFolderPath, filesToCopy, worker, totalFiles, ref totalErrorFilesCount);

        //                                        foreach (var file in filesToCopy)
        //                                        {
        //                                            copiedFilesCount++;
        //                                        }

        //                                        // Track duplicate files that were skipped
        //                                        foreach (var file in configFolder.Files.OfType<PortableDeviceFile>())
        //                                        {
        //                                            if (existingFiles.Contains(file.Name))
        //                                            {
        //                                                duplicateFilesCount++;
        //                                            }
        //                                        }
        //                                    }
        //                                }
        //                            }
        //                        }
        //                    }

        //                    device.Disconnect();
        //                }
        //            }
        //        };

        //        worker.ProgressChanged += (s, pArgs) =>
        //        {
        //            if (progressBar != null)
        //            {
        //                if (pArgs.ProgressPercentage > 100)
        //                {
        //                    progressBar.Value = 100;
        //                }
        //                else
        //                {
        //                    progressBar.Value = pArgs.ProgressPercentage;
        //                }

        //            }
        //        };

        //        worker.RunWorkerCompleted += (s, eArgs) =>
        //        {
        //            progressDialog.Close();
        //            string AlertCaption = string.Empty;
        //            string alertmsg = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FilesCopied", UserSession.UserCaptions, ref AlertCaption);
        //            alertmsg = alertmsg.Replace("{copiedFilesCount}", Convert.ToString(copiedFilesCount) + " " + "\n").Replace("{duplicateFilesCount}", Convert.ToString(duplicateFilesCount) + " " + "\n").Replace("{totalErrorFilesCount}", Convert.ToString(totalErrorFilesCount)); ;
        //            MessageBox.Show(
        //            alertmsg,
        //            AlertCaption,
        //            MessageBoxButtons.OK,
        //            MessageBoxIcon.Information);
        //            this.Hide();  // Hide the form during the copying process
        //        };

        //        progressDialog.Show();
        //        worker.RunWorkerAsync();
        //    }
        //    catch (Exception ex)
        //    {
        //        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        //        commonService.LogError("Error occurred during file copy operation: " + ex.Message);

        //        string AlertCaption = string.Empty;
        //        string AlertMessage = string.Empty;
        //        AlertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "FileCopy", UserSession.UserCaptions, ref AlertCaption);
        //        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        //    }

        //}

        private void DeviceRegistration_Move(object sender, EventArgs e)
        {
            if (this.MdiParent == null)
                return;

            Form parent = this.MdiParent;

            if (this.Left < 0)
                this.Left = 0;
            if (this.Top < 0)
                this.Top = 0;

            if (this.Right > parent.ClientSize.Width)
                this.Left = parent.ClientSize.Width - this.Width;

            if (this.Bottom > parent.ClientSize.Height)
                this.Top = parent.ClientSize.Height - this.Height;
        }



        //private void rdoImportYes_CheckedChanged(object sender, EventArgs e)
        //{
        //    pnl_P300.Visible = true;
        //}

        //private void rdoImportNo_CheckedChanged(object sender, EventArgs e)
        //{
        //    pnl_P300.Visible = false;
        //    if (rdoImportNo.Checked = true)
        //    {
        //        txtRootServer.Text = "";
        //        txtDeviceFolderName.Text = "";
        //    }

        //}
        private void ImportOption_CheckedChanged(object sender, EventArgs e)
        {
            if (rdoImportYes.Checked)
            {
                pnl_P300.Visible = true;
            }
            else if (rdoImportNo.Checked)
            {
                pnl_P300.Visible = false;
                txtRootServer.Text = "";
                txtDeviceFolderName.Text = "";
            }
        }
        private void rdoPortableYes_CheckedChanged(object sender, EventArgs e)
        {
            pnlIsPortable.Visible = true;
            //lblVideoPath.Visible = true;
            //txtVideoFolder.Visible = true;
        }

        private void rdoPortableNo_CheckedChanged(object sender, EventArgs e)
        {
            pnlIsPortable.Visible = false;
            //lblVideoPath.Visible = false;
            //txtVideoFolder.Visible = false;

        }

        private void btnAddGroup_Click(object sender, EventArgs e)
        {
            string DeviceGroup = AegentConstants.DeviceGroup;
            using (var form = new AddTypePopup(DeviceGroup))
            {
                form.ShowDialog(this);
            }
            FillGroupComboBox();
        }

        //private void rdoLivefeedyes_CheckedChanged(object sender, EventArgs e)
        //{
        //    pnlLiveFeed.Visible = true;
        //}

        //private void rdoLivefeedNo_CheckedChanged(object sender, EventArgs e)
        //{
        //    pnlLiveFeed.Visible = false;
        //    //cbProtocolType.SelectedIndex = 0;
        //    //txtURL.Text = "";
        //    //txtUsername.Text = "";
        //    //txtPassword.Text = "";
        //}       
        private void LiveFeedOption_CheckedChanged(object sender, EventArgs e)
        {
            if (rdoLivefeedyes.Checked)
            {
                pnlLiveFeed.Visible = true;
                ApplyProtocolUI();
            }
            else
            {
                pnlLiveFeed.Visible = false;
                pnlRTSPConfig.Visible = false;
                pnlWebRTSPConfig.Visible = false;

                cbProtocolType.SelectedIndex = 0;

                txtURL.Clear();
                txtUsername.Clear();
                txtPassword.Clear();
                txtWebRTCPassword.Clear();
            }
        }


        private void rdoIsvehicleyes_CheckedChanged(object sender, EventArgs e)
        {
            pnlVehicle.Visible = true;
        }
        private void rdoIsvehicleno_CheckedChanged(object sender, EventArgs e)
        {
            pnlVehicle.Visible = false;
        }
        private void btnAddVehicle_Click(object sender, EventArgs e)
        {
            string VehicleType = AegentConstants.VehicleType;
            using (var form = new AddTypePopup(VehicleType))
            {
                form.ShowDialog(this);
            }
            FillVehicleComboBox();
        }


        private void cbProtocolType_DropDownClosed(object sender, EventArgs e)
        {
            if (rdoLivefeedyes.Checked)
            {
                ApplyProtocolUI();
            }
        }

        private void ApplyProtocolUI()
        {
            if (!_protocolLoaded || !rdoLivefeedyes.Checked)
            {
                pnlRTSPConfig.Visible = false;
                pnlWebRTSPConfig.Visible = false;
                return;
            }

            pnlLiveFeed.Visible = true;

            int protocolId = Convert.ToInt32(cbProtocolType.SelectedValue);

            if (protocolId == 90) // Web RTC
            {
                pnlWebRTSPConfig.Visible = true;
                pnlRTSPConfig.Visible = false;
            }
            else
            {
                pnlRTSPConfig.Visible = true;
                pnlWebRTSPConfig.Visible = false;
            }
        }


    }
}
