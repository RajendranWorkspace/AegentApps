using AegentCamApp;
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
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;

namespace AegentVMS
{
    public partial class frmReserveVideo : KryptonForm
    {
        public ReserveGroupRequest ReserveDetails { get; set; }
        public frmReserveVideo(ReserveGroupRequest details)
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "SearchVideosAddReserve");
            string headervalue = ClsCommon.LoadFormHeaderValue("SearchVideosAddReserve", 39, "FormSearchVideosAddReserve", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            ReserveDetails = details;
            this.AutoScroll = true; 
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                ReserveDetails.ReserveGroupID = (int)cbGroup.SelectedValue;

                if (ReserveDetails.ReserveGroupID == 0)
                {
                    var group = common.Get_AllReserveGroup(UserSession.CustomerID);
                    if (group != null && group.Count > 0)
                    {
                        var GroupName = group.Any(d => d.ReserveGroupName.Equals(txtGroupName1.Text, StringComparison.OrdinalIgnoreCase));
                        if (GroupName)
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "GroupExists", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                }
                ReserveDetails.ReserveGroupName = txtGroupName1.Text;
                ReserveDetails.Reason = txtReason.Text;
                ReserveDetails.ReferenceNo = txtReference.Text;
                ReserveDetails.Category = (int)cbCategory.SelectedValue;
                ReserveDetails.Location = txtLocation.Text;
                ReserveDetails.CustomField1 = txtCustomField1.Text;
                ReserveDetails.CustomField2 = txtCustomField2.Text;
                ReserveDetails.CustomField3 = txtCustomField3.Text;
                ReserveDetails.UserID = UserSession.UserID;
                ReserveDetails.CustomerID = UserSession.CustomerID;
                //ReserveDetails.FileID = ReserveDetails.FileID;

                if (string.IsNullOrWhiteSpace(ReserveDetails.ReserveGroupName) || string.IsNullOrWhiteSpace(ReserveDetails.Reason) ||
                     string.IsNullOrWhiteSpace(ReserveDetails.ReferenceNo) ||
                        string.IsNullOrWhiteSpace(ReserveDetails.Location) || (ReserveDetails.Category == 0))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "AllRequiredFields", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }


                bool issaved = common.SaveReserveGroup(ReserveDetails);
                if (issaved)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "ReserveGroupsaved", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                var deviceLog = new DeviceLog
                {
                    UserID = UserSession.UserID,
                    LogType = 34, // "Reserve Video"
                    LogDate = DateTime.Now,
                    LogNotes = "FileID: " + Convert.ToString(Convert.ToInt32(ReserveDetails.FileID)) + " | FilePath:" + ReserveDetails.FilePath,
                    LogAction = "Reserve Group Added",
                    FilePath = ReserveDetails.FilePath,
                    FileID = Convert.ToInt32(ReserveDetails.FileID)
                };

                common.InsertDeviceLog(deviceLog);

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while reserving the file: " + ex.Message);

                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "ReservingFileError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            try
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while closing the form: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "ClosingFormError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ReserveVideo_Load(object sender, EventArgs e)
        {

            if (UserSession.UserType == 5)
            {
                btnAddCategory.Visible = false;
                IsEnableGroupDetails();
            }
            FillGroupComboBox();
            FillCategoryComboBox();
            LoadSettings();
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            ReserveGroupResponse objGroup = new ReserveGroupResponse();
            btnAddGroup.Visible = false;
        }
        private void LoadSettings()
        {
            try
            {
                lblField1.Visible = false;
                lblField2.Visible = false;
                lblField3.Visible = false;
                txtCustomField1.Visible = false;
                txtCustomField2.Visible = false;
                txtCustomField3.Visible = false;

                //string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
                //string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");

                //if (File.Exists(settingsFilePath))
                string settingsFileData = UserSession.CustomerKeyData;
                if (!string.IsNullOrWhiteSpace(settingsFileData))
                {
                    //  string encryptedContent = File.ReadAllText(settingsFileData);
                    //string decryptedContent = Decrypt(settingsFileData);
                    string decryptedContent = ClsCommon.GenerateContent(settingsFileData);
                    XDocument xmlDoc = XDocument.Parse(decryptedContent);

                    // Try to fetch from ServerSettings first
                    var serverSettings = xmlDoc.Root.Element("ServerDetails")?.Element("CustomFields");
                    // var localSettings = xmlDoc.Root.Element("LocalSettings")?.Element("CustomFields");

                    // Load from ServerSettings if available
                    if (serverSettings != null)
                    {
                        LoadCustomField(serverSettings, "ReserveCustomField1", lblField1, txtCustomField1);
                        LoadCustomField(serverSettings, "ReserveCustomField2", lblField2, txtCustomField2);
                        LoadCustomField(serverSettings, "ReserveCustomField3", lblField3, txtCustomField3);
                    }

                    // If ServerSettings does not contain the values, load from LocalSettings
                    //if (localSettings != null)
                    //{
                    //    LoadCustomField(localSettings, "ReserveCustomField1", lblField1, txtCustomField1);
                    //    LoadCustomField(localSettings, "ReserveCustomField2", lblField2, txtCustomField2);
                    //    LoadCustomField(localSettings, "ReserveCustomField3", lblField3, txtCustomField3);
                    //}
                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading search video data: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "LoadingDataError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadCustomField(XElement customFields, string fieldName, Label label, KryptonTextBox textBox)
        {
            var fieldElement = customFields.Element(fieldName);
            if (fieldElement != null)
            {
                string IsEnable = fieldName + "Enable";
                string captionTag = fieldName + "Caption";

                bool IsEnableField = bool.TryParse(fieldElement.Element(IsEnable)?.Value, out bool include) && include;

                if (IsEnableField)
                {
                    label.Visible = true;
                    textBox.Visible = true;
                    label.Text = fieldElement.Element(captionTag)?.Value ?? fieldName;
                }
            }
        }
        public void FillCategoryComboBox()
        {
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            //int Category = Convert.ToInt32(ConfigurationManager.AppSettings["Category"]);
            int Category = Convert.ToInt32(AegentConstants.Category);
            int CustomerID = UserSession.CustomerID;
            var group = commonService.GetGroupsByType(Category, CustomerID);
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("SearchVideosAddReserve", 38, "Category", UserSession.UserCaptions);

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
                    GroupName = dropdowndefault //"-- Select Category --"
                });

                // Bind the list to the Device dropdown
                cbCategory.DisplayMember = "GroupName"; // Make sure this matches your property name
                cbCategory.ValueMember = "GroupID"; // Make sure this matches your property name
                cbCategory.DataSource = groupList;

                // Set default selection to the placeholder
                cbCategory.SelectedIndex = 0;
                cbCategory.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cbCategory.AutoCompleteSource = AutoCompleteSource.ListItems;
            }
            else
            {
                cbCategory.DataSource = null; // Clear the Device dropdown if no data
            }


        }
        public void FillGroupComboBox()
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var group = commonService.Get_AllReserveGroup(UserSession.CustomerID);
                string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("SearchVideosAddReserve", 38, "Group", UserSession.UserCaptions);

                if (group != null || group.Count != 0)
                {

                    var groupList = group.Select(groups => new ReserveGroup
                    {
                        ReserveGroupID = groups.ReserveGroupID, // Directly access properties
                        ReserveGroupName = groups.ReserveGroupName
                    }).ToList();

                    // Insert a "Select Device" placeholder
                    groupList.Insert(0, new ReserveGroup
                    {
                        ReserveGroupID = 0, // Use 0 or -1 for a placeholder item
                        ReserveGroupName = dropdowndefault //"-- Select Group --"
                    });

                    // Bind the list to the Device dropdown
                    cbGroup.DisplayMember = "ReserveGroupName"; // Make sure this matches your property name
                    cbGroup.ValueMember = "ReserveGroupID"; // Make sure this matches your property name
                    cbGroup.DataSource = groupList;

                    // Set default selection to the placeholder
                    cbGroup.SelectedIndex = 0;

                }
                else
                {
                    cbGroup.DataSource = null; // Clear the Device dropdown if no data
                }
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SearchVideosAddReserve", 28, "LoadingGroupError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnAddGroup_Click(object sender, EventArgs e)
        {
            btnAddCategory.Visible = true;
            FillCategoryComboBox();
            cbGroup.SelectedValue = 0;
            ClearGroupDetails();

            txtGroupName1.Enabled = true;
            txtReason.Enabled = true;
            txtReference.Enabled = true;
            cbCategory.Enabled = true;
            txtLocation.Enabled = true;
            txtCustomField1.Enabled = true;
            txtCustomField2.Enabled = true;
            txtCustomField3.Enabled = true;

            txtGroupName1.ReadOnly = false;
            txtGroupName1.StateCommon.Back.Color1 = System.Drawing.Color.White;
            txtReason.ReadOnly = false;
            txtReason.StateCommon.Back.Color1 = System.Drawing.Color.White;
            txtReference.ReadOnly = false;
            txtReference.StateCommon.Back.Color1 = System.Drawing.Color.White;
            cbCategory.Enabled = true;
            txtLocation.ReadOnly = false;
            txtLocation.StateCommon.Back.Color1 = System.Drawing.Color.White;
            txtCustomField1.ReadOnly = false;
            txtCustomField1.StateCommon.Back.Color1 = System.Drawing.Color.White;
            txtCustomField2.ReadOnly = false;
            txtCustomField2.StateCommon.Back.Color1 = System.Drawing.Color.White;
            txtCustomField3.ReadOnly = false;
            txtCustomField3.StateCommon.Back.Color1 = System.Drawing.Color.White;
        }
        public void IsEnableGroupDetails()
        {

            txtGroupName1.ReadOnly = true;
            txtGroupName1.StateCommon.Back.Color1 = System.Drawing.Color.WhiteSmoke;
            txtReason.ReadOnly = true;
            txtReason.StateCommon.Back.Color1 = System.Drawing.Color.WhiteSmoke;
            txtReference.ReadOnly = true;
            txtReference.StateCommon.Back.Color1 = System.Drawing.Color.WhiteSmoke;
            cbCategory.Enabled = false;
            cbCategory.StateDisabled.ComboBox.Content.Color1 = Color.Black;
            txtLocation.ReadOnly = true;
            txtLocation.StateCommon.Back.Color1 = System.Drawing.Color.WhiteSmoke;
            txtCustomField1.ReadOnly = true;
            txtCustomField1.StateCommon.Back.Color1 = System.Drawing.Color.WhiteSmoke;
            txtCustomField2.ReadOnly = true;
            txtCustomField2.StateCommon.Back.Color1 = System.Drawing.Color.WhiteSmoke;
            txtCustomField3.ReadOnly = true;
            txtCustomField3.StateCommon.Back.Color1 = System.Drawing.Color.WhiteSmoke;
        }
        public void ClearGroupDetails()
        {
            txtGroupName1.Text = string.Empty;
            txtGroupName1.ReadOnly = false;
            txtReason.Text = string.Empty;
            txtReason.ReadOnly = false;
            txtReference.Text = string.Empty;
            txtReference.ReadOnly = false;
            cbCategory.SelectedValue = 0;
            cbCategory.Enabled = true;
            txtLocation.Text = string.Empty;
            txtLocation.ReadOnly = false;
            txtCustomField1.Text = string.Empty;
            txtCustomField1.ReadOnly = false;
            txtCustomField2.Text = string.Empty;
            txtCustomField2.ReadOnly = false;
            txtCustomField3.Text = string.Empty;
            txtCustomField3.ReadOnly = false;
            btnAddCategory.Visible = true;
        }
        private void cbGroup_SelectedIndexChanged(object sender, EventArgs e)
        {

            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            int GroupID = (int)cbGroup.SelectedValue;
            ReserveGroupResponse objGroup = new ReserveGroupResponse();
            if (GroupID != 0)
            {
                objGroup = commonService.Get_ReserveGroupByID(GroupID, UserSession.CustomerID);
            }
            else
            {
                if (UserSession.UserType == 5)
                {
                    btnAddCategory.Visible = false;
                    IsEnableGroupDetails();
                }
                else
                {
                    ClearGroupDetails();
                }
            }


            if (objGroup.ReserveGroupName != null)
            {
                txtGroupName1.Text = objGroup.ReserveGroupName;
                txtReason.Text = objGroup.Reason;
                txtReference.Text = objGroup.ReferenceNo;
                cbCategory.SelectedValue = objGroup.Category;
                txtLocation.Text = objGroup.Location;
                txtCustomField1.Text = objGroup.CustomField1;
                txtCustomField2.Text = objGroup.CustomField2;
                txtCustomField3.Text = objGroup.CustomField3;
                btnAddCategory.Visible = false;
                if (!string.IsNullOrEmpty(objGroup.ReserveGroupName))
                {
                    cbGroup.SelectedItem = cbGroup.Items.Cast<ReserveGroup>().FirstOrDefault(group => group.ReserveGroupName == objGroup.ReserveGroupName);
                }
                if (objGroup.Category != 0)
                {
                    cbCategory.SelectedValue = objGroup.Category;
                }
                IsEnableGroupDetails();
            }

        }

        private void btnAddCategory_Click(object sender, EventArgs e)
        {
            string Category = AegentConstants.Category;
            using (var form = new AddTypePopup(Category))
            {
                form.ShowDialog(this);
            }
            FillCategoryComboBox();
        }
    }
}
