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

namespace AegentVMS
{
    public partial class PnlReserveGroupAdd : Form
    {

        public PnlReserveGroupAdd()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "ReserveGroupAdd");
            string headervalue = ClsCommon.LoadFormHeaderValue("ReserveGroupAdd", 39, "FormReserveGroupAdd", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
        }
        private void btnSubmit_Click(object sender, EventArgs e)
        {
            try
            {
                var ReserveDetails = new ReserveGroupRequest();
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var group = commonService.Get_AllReserveGroup(UserSession.CustomerID);
                var groupNameExists = group.Any(d => d.ReserveGroupName.Equals(txtGroupName.Text, StringComparison.OrdinalIgnoreCase));

                if (groupNameExists)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "GroupNameExists", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);

                    //MessageBox.Show(ClsCommon.LoadAlertMessage("AddReserveGroup", 28, "GroupNameExists", UserSession.UserCaptions), "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                ReserveDetails.ReserveGroupID = 0;
                ReserveDetails.ReserveGroupName = txtGroupName.Text;
                ReserveDetails.Reason = txtReason.Text;
                ReserveDetails.ReferenceNo = txtReference.Text;
                ReserveDetails.Category = (int)cbCategory.SelectedValue;
                ReserveDetails.Location = txtLocation.Text;
                ReserveDetails.CustomField1 = txtCustomField1.Text;
                ReserveDetails.CustomField2 = txtCustomField2.Text;
                ReserveDetails.CustomField3 = txtCustomField3.Text;
                ReserveDetails.UserID = UserSession.UserID;
                ReserveDetails.CustomerID = UserSession.CustomerID;
                ReserveDetails.FileID = 0;

                if (string.IsNullOrWhiteSpace(ReserveDetails.ReserveGroupName) || string.IsNullOrWhiteSpace(ReserveDetails.Reason) ||
                     string.IsNullOrWhiteSpace(ReserveDetails.ReferenceNo) ||
                        string.IsNullOrWhiteSpace(ReserveDetails.Location) || (ReserveDetails.Category == 0))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "FillRequiredFields", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
               
                var common = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                bool issaved = common.SaveReserveGroup(ReserveDetails);
                if (issaved)
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "ReserveGroupSaved", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                var deviceLog = new DeviceLog
                {
                    UserID = UserSession.UserID,
                    LogType = 34, // "Reserve Video"
                    LogDate = DateTime.Now,
                    LogNotes = "Reserve Group Added",
                    LogAction = "Reserve Group Added",
                    FilePath = "",
                    FileID = 0
                };

                common.InsertDeviceLog(deviceLog);

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while reserving the file: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "ReservingFileError", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "ClosingFormError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ReserveGroupAdd_Load(object sender, EventArgs e)
        {
            FillCategoryComboBox();
            LoadSettings();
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

                // string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");

                //if (File.Exists(settingsFilePath))
                string settingsFileData = UserSession.CustomerKeyData;
                if (!string.IsNullOrWhiteSpace(settingsFileData))
                {
                    //  string encryptedContent = File.ReadAllText(settingsFilePath);
                    //string decryptedContent = Decrypt(settingsFileData);
                    string decryptedContent = ClsCommon.GenerateContent(settingsFileData);
                    XDocument xmlDoc = XDocument.Parse(decryptedContent);

                    // Try to fetch from ServerSettings first
                    var serverSettings = xmlDoc.Root.Element("ServerDetails")?.Element("CustomFields");
                 //   var localSettings = xmlDoc.Root.Element("LocalSettings")?.Element("CustomFields");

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
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveGroupAdd", 28, "LoadingVideoError", UserSession.UserCaptions, ref AlertCaption);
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
            string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("ReserveGroupAdd", 38, "Category", UserSession.UserCaptions);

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
