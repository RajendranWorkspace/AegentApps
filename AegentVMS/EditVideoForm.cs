using AegentCamApp;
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
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace AegentVMS
{
    public partial class EditVideoForm : KryptonForm
    {
        public int FileID { get; set; }

        public EditVideoForm()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "EditVideoForm");
            string headervalue = ClsCommon.LoadFormHeaderValue("EditVideoForm", 39, "FormEditVideoForm", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            this.AutoScroll = true;
        }
        private void LoadSettings()
        {
            try
            {
                lblCustomField1.Visible = false;
                lblCustomField2.Visible = false;
                lblCustomField3.Visible = false;
                txtCustomField1.Visible = false;
                txtCustomField2.Visible = false;
                txtCustomField3.Visible = false;

                //string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
                string settingsFileData = UserSession.CustomerKeyData;
                if (!string.IsNullOrWhiteSpace(settingsFileData))
                {
                    string encryptedContent = settingsFileData;
                    string decryptedContent = ClsCommon.GenerateContent(encryptedContent);
                    XDocument xmlDoc = XDocument.Parse(decryptedContent);

                    // Try to fetch from ServerSettings first
                    var serverSettings = xmlDoc.Root.Element("ServerDetails")?.Element("CustomFields");
                    //  var localSettings = xmlDoc.Root.Element("LocalSettings")?.Element("CustomFields");

                    // Load from ServerSettings if available
                    if (serverSettings != null)
                    {
                        LoadCustomField(serverSettings, "DeviceCustomField1", lblCustomField1, txtCustomField1);
                        LoadCustomField(serverSettings, "DeviceCustomField2", lblCustomField2, txtCustomField2);
                        LoadCustomField(serverSettings, "DeviceCustomField3", lblCustomField3, txtCustomField3);
                    }

                    // If ServerSettings does not contain the values, load from LocalSettings
                    //if (localSettings != null)
                    //{
                    //    LoadCustomField(localSettings, "DeviceCustomField1", lblCustomField1, txtCustomField1);
                    //    LoadCustomField(localSettings, "DeviceCustomField2", lblCustomField2, txtCustomField2);
                    //    LoadCustomField(localSettings, "DeviceCustomField3", lblCustomField3, txtCustomField3);
                    //}
                }

            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while loading search video data: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "LoadingVideo", UserSession.UserCaptions, ref AlertCaption);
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
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Hide();
        }
        private void btnSubmit_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            VideoDetails videoDetails = new VideoDetails
            {
                FileID = this.FileID,
                CustomField1 = txtCustomField1.Text,
                CustomField2 = txtCustomField2.Text,
                CustomField3 = txtCustomField3.Text,
                //Notes = txtNotes.Text,
                TagID = (int)cbTag.SelectedValue
            };
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            bool isUpdated = commonService.UpdateVideoDetails(videoDetails);
            if (isUpdated)
            {

                AlertMessage = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "VideoUpdated", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            else
            {
                AlertMessage = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "VideoFailed", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FillTagComboBox()
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                int CustomerID = UserSession.CustomerID;
                List<Tag> tags = commonService.GetFileTags(CustomerID);
                string dropdowndefault = ClsCommon.LoadDropDownDefaultValue("EditVideoForm", 38, "Tag", UserSession.UserCaptions);

                // Insert a "Select Device" placeholder
                tags.Insert(0, new Tag
                {
                    TagID = 0, // Use 0 or -1 for a placeholder item
                    TagDesc = dropdowndefault // "-- Select Tag --"
                });
                cbTag.DataSource = tags;
                cbTag.DisplayMember = "TagDesc";
                cbTag.ValueMember = "TagID";

                // Set default selection to the placeholder
                cbTag.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "LoadingTags", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EditVideoForm_Load(object sender, EventArgs e)
        {
            try
            {
                LoadSettings();
                FillTagComboBox();
                int fileId = Convert.ToInt32(this.FileID);
                VideoDetails videoDetails = new VideoDetails
                {
                    FileID = fileId
                };

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                videoDetails = commonService.GetVideoDetails(fileId);
                txtFileName.Text = videoDetails.FileName;
                txtFilePath.Text = videoDetails.FilePath;
                txtCustomField1.Text = videoDetails.CustomField1;
                txtCustomField2.Text = videoDetails.CustomField2;
                txtCustomField3.Text = videoDetails.CustomField3;
                //txtNotes.Text = videoDetails.Notes;
                cbTag.SelectedValue = videoDetails.TagID;
                if (UserSession.UserType == 5)
                {
                    btnAddTag.Visible = false;
                }

            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "LoadingVideoDetails", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void btnAddTag_Click(object sender, EventArgs e)
        {
            string TagType = AegentConstants.TagType;
            using (var form = new AddTypePopup(TagType))
            {
                form.ShowDialog(this);
            }
            FillTagComboBox();
        }
        private void BtnCancel_Click(object sender, EventArgs e)
        {
            // Handle Cancel click
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
        //private static string Decrypt(string value)
        //{
        //    try
        //    {
        //        var objDecrypt = new TnetEncrypt.ClsEncrypt();
        //        return objDecrypt.Decrypt(value);
        //    }
        //    catch (Exception ex)
        //    {
        //        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        //        commonService.LogError("Failed to decrypt value: " + ex.Message);

        //        string AlertCaption = string.Empty;
        //        string AlertMessage = string.Empty;
        //        AlertMessage = ClsCommon.LoadAlertMessage("EditVideoForm", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
        //        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        return string.Empty;
        //    }
        //}


    }
}
