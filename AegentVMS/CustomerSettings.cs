using AegentCamApp;
using AegentVMS.DAL;
using AegentDataLibrary.DataModels;

using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;

namespace AegentVMS
{
    public partial class CustomerSettings : Form
    {
        public CustomerSettings()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "CustomerSettings");
            string headervalue = ClsCommon.LoadFormHeaderValue("CustomerSettings", 39, "FormCustomerSettings", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            chkAlterbackup.CheckedChanged += chkAlterbackup_CheckedChanged;
            this.AutoScroll = true; 
        }
        private void CustomerSettings_Load(object sender, EventArgs e)
        {
            dtpKeyDate.MinDate = DateTime.Today;  // Set MinDate to the current date
            dtpKeyDate.MaxDate = DateTime.Today.AddYears(2);  // Max date set to 3 months from today
            dtpKeyDate.Value = DateTime.Today.AddMonths(6);// Date set to 6 months from today

            cbServerType.DataSource = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Local", "Local"),
                new KeyValuePair<string, string>("Remote", "Remote"),
                  new KeyValuePair<string, string>("Hybrid", "Hybrid")
            };
            cbServerType.DisplayMember = "Key";
            cbServerType.ValueMember = "Value";

            cbDBType.DataSource = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("SQL SERVER", "SQL SERVER"),
                 new KeyValuePair<string, string>("POSTGRESQL", "POSTGRESQL"),
                new KeyValuePair<string, string>("MYSQL", "MYSQL")
            };
            cbDBType.DisplayMember = "Key";
            cbDBType.ValueMember = "Value";

            AdjustFormHeight();
        }

        private void AdjustFormHeight()
        {
            try
            {
                int yOffset = 40; // Start a bit lower from the top

                // pnlDB should always be at the top
                pnlDB.Visible = true;
                pnlDB.Location = new Point(10, yOffset);
                yOffset = pnlDB.Bottom + 10; // Adjust position for next panel

                if (cbServerType.SelectedValue.ToString() == "Local")
                {
                    pnl_LocalConfig.Visible = true;
                    pnl_LocalConfig.Location = new Point(10, yOffset);
                    yOffset = pnl_LocalConfig.Bottom + 10;

                    pnl_FileConfig.Visible = true; // Show File Config for Local
                    pnl_FileConfig.Location = new Point(10, yOffset);

                    pnl_VideoConfig.Visible = false;
                    pnl_BackupSetting.Visible = false;
                    lblStaging.Visible = false;
                    txtStagingDays.Visible = false;
                }
                else if (cbServerType.SelectedValue.ToString() == "Remote" || cbServerType.SelectedValue.ToString() == "Hybrid")
                {
                    pnl_LocalConfig.Visible = false;

                    pnl_VideoConfig.Visible = true;
                    pnl_VideoConfig.Location = new Point(10, yOffset);
                    yOffset = pnl_VideoConfig.Bottom + 10;

                    pnl_BackupSetting.Visible = true;
                    pnl_BackupSetting.Location = new Point(10, yOffset);
                    yOffset = pnl_BackupSetting.Bottom + 10;

                    pnl_FileConfig.Visible = true;
                    pnl_FileConfig.Location = new Point(10, yOffset);
                    yOffset = pnl_BackupSetting.Bottom + 10;
                    // Hybrid-specific changes
                    if (cbServerType.SelectedValue.ToString() == "Hybrid")
                    {
                        lblStaging.Visible = true;
                        txtStagingDays.Visible = true;
                    }
                    else
                    {
                        lblStaging.Visible = false;
                        txtStagingDays.Visible = false;
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to adjust form height: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "HeightAdjustFailed", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void cbServerType_SelectedIndexChanged(object sender, EventArgs e)
        {
            AdjustFormHeight();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                if (ValidateSettings())
                {
                    Guid CustomerKey = Guid.NewGuid();
                    string xmlContent = SaveSettings(CustomerKey);
                    //string encryptedContent = Encrypt(xmlContent);
                    string encryptedContent = ClsCommon.DeGenerateContent(xmlContent);

                    //string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
                    //File.WriteAllText(settingsFilePath, encryptedContent);
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    CustomerSettingsKey keyDetails = new CustomerSettingsKey
                    {
                        CustomerID = UserSession.CustomerID,
                        CustomerKey = CustomerKey.ToString(),
                        CustomerKeyData = encryptedContent,
                        CustomerLanguage = UserSession.Language
                    };
                    bool isSaved = commonService.SaveCustomerSettings(keyDetails);

                    if (isSaved)
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "SettingsSaved", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "SettingsFailed", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }

                    this.Hide();
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to Save settings: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "ValidateSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string SaveSettings(Guid CustomerKey)
        {
            try
            {
                var settingsXml = new XmlDocument();
                var rootElement = settingsXml.CreateElement("AegentCamSettings");
                settingsXml.AppendChild(rootElement);

                //DB Details
                //var serverElement = settingsXml.CreateElement("ServerDetails");
                //string serverType = cbServerType.SelectedValue.ToString();
                //UpdateOrCreateChildElement(settingsXml, serverElement, "ServerType", serverType);
                //string dbType = cbDBType.SelectedValue.ToString();
                //UpdateOrCreateChildElement(settingsXml, serverElement, "DBType", dbType);
                //DateTime? keyDate = dtpKeyDate.Checked ? (DateTime?)dtpKeyDate.Value : null;
                //UpdateOrCreateChildElement(settingsXml, serverElement, "CustomerKey", CustomerKey.ToString());
                //UpdateOrCreateChildElement(settingsXml, serverElement, "KeyExpiryDate", keyDate.ToString());
                //rootElement.AppendChild(serverElement);

                var localConfignElement = settingsXml.CreateElement("LocalSettings");
                UpdateOrCreateChildElement(settingsXml, localConfignElement, "RootFolderPath", txtFolderPath.Text);
                rootElement.AppendChild(localConfignElement);

                // Create the CustomFields element
                var videoConfignElement = settingsXml.CreateElement("ServerSettings");
                UpdateOrCreateChildElement(settingsXml, videoConfignElement, "RootFolderPath", txtLocalPathServer.Text);
                //UpdateOrCreateChildElement(settingsXml, videoConfignElement, "APIURL", txtApiUrl.Text);
                //UpdateOrCreateChildElement(settingsXml, videoConfignElement, "APIKeyword", txtAPIKeyword.Text);
                UpdateOrCreateChildElement(settingsXml, videoConfignElement, "PurgeFileDays", txtDaysToKeepFileServer.Text);
                rootElement.AppendChild(videoConfignElement);

                var alternateBackupElement = settingsXml.CreateElement("AlternateBackupSettings");
                UpdateOrCreateChildElement(settingsXml, alternateBackupElement, "URL", txtURL.Text);
                UpdateOrCreateChildElement(settingsXml, alternateBackupElement, "UserName", txtUsername.Text);
                UpdateOrCreateChildElement(settingsXml, alternateBackupElement, "Password", txtPassword.Text);
                UpdateOrCreateChildElement(settingsXml, alternateBackupElement, "PortNo", txtPortNo.Text);
                rootElement.AppendChild(alternateBackupElement);

                var FileConfigurationElement = settingsXml.CreateElement("FileConfigurationSettings");
                var deleteAfterCopyValue = chkDeleteAfterCopy.Checked ? "true" : "false";
                UpdateOrCreateChildElement(settingsXml, FileConfigurationElement, "DeleteAfterCopy", deleteAfterCopyValue);
                UpdateOrCreateChildElement(settingsXml, FileConfigurationElement, "StagingDays", txtStagingDays.Text);

                rootElement.AppendChild(FileConfigurationElement);
                // ================= AI SETTINGS =================
                var aiSettingsElement = settingsXml.CreateElement("AISettings");

                // Enable flag
                UpdateOrCreateChildElement(settingsXml, aiSettingsElement, "Enable", UserSession.EnableAI ? "true" : "false");

                // Selected AI Objects
                if (UserSession.EnableAI && UserSession.SelectedAIObjects != null && UserSession.SelectedAIObjects.Count > 0)
                {
                    var searchObjectsElement = settingsXml.CreateElement("SearchObjects");

                    foreach (var obj in UserSession.SelectedAIObjects)
                    {
                        var searchObjectElement = settingsXml.CreateElement("SearchObject");
                        searchObjectElement.InnerText = obj;
                        searchObjectsElement.AppendChild(searchObjectElement);
                    }

                    aiSettingsElement.AppendChild(searchObjectsElement);
                }

                // Add AISettings to root
                rootElement.AppendChild(aiSettingsElement);
                // =================================================


                return settingsXml.OuterXml;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to Savesettings: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return string.Empty;
            }
        }
        private bool ValidateSettings()
        {
            try
            {


                if (cbServerType.SelectedValue.ToString() == "Local")
                {
                    if (string.IsNullOrWhiteSpace(txtFolderPath.Text))
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "LocalPath", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }

                }
                else if (cbServerType.SelectedValue.ToString() == "Remote" || cbServerType.SelectedValue.ToString() == "Hybrid")
                {
                    if (string.IsNullOrWhiteSpace(txtLocalPathServer.Text) || string.IsNullOrWhiteSpace(txtApiUrl.Text) ||
                        string.IsNullOrWhiteSpace(txtAPIKeyword.Text) || string.IsNullOrWhiteSpace(txtDaysToKeepFileServer.Text))
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "ConfigFields", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                    if (!string.IsNullOrEmpty(txtApiUrl.Text))
                    {
                        var uri = new Uri(txtApiUrl.Text);
                        var apiUrl = uri.Host;
                    }

                    if (chkAlterbackup.Checked)
                    {
                        if (string.IsNullOrWhiteSpace(txtURL.Text) || string.IsNullOrWhiteSpace(txtUsername.Text) ||
                            string.IsNullOrWhiteSpace(txtPassword.Text) || string.IsNullOrWhiteSpace(txtPortNo.Text))
                        {
                            string AlertCaption = string.Empty;
                            string AlertMessage = string.Empty;
                            AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "AltBackupSettings", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return false;
                        }
                    }

                }
                else if (cbServerType.SelectedValue.ToString() == "Hybrid")
                {
                    if (string.IsNullOrWhiteSpace(txtStagingDays.Text))
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "StagingDays", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to validate local settings: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "Localsettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
        private void UpdateOrCreateChildElement(XmlDocument doc, XmlElement parent, string name, string value)
        {
            try
            {
                var element = doc.CreateElement(name);
                element.InnerText = value;
                parent.AppendChild(element);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to update or create child element: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "UpdateChildElement", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void chkAlterbackup_CheckedChanged(object sender, EventArgs e)
        {
            bool isChecked = chkAlterbackup.Checked;
            txtURL.Enabled = isChecked;
            txtUsername.Enabled = isChecked;
            txtPassword.Enabled = isChecked;
            txtPortNo.Enabled = isChecked;
        }
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Hide();
        }
        public void DisableServerDetails()
        {
            cbServerType.Enabled = false;
            cbDBType.Enabled = false;
        }
        //public string Encrypt(string value)
        //{
        //    try
        //    {
        //        var objEncrypt = new TnetEncrypt.ClsEncrypt();
        //        return objEncrypt.Encrypt(value);
        //    }
        //    catch (Exception ex)
        //    {
        //        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        //        commonService.LogError("Failed to encrypt value: " + ex.Message);
        //        string AlertCaption = string.Empty;
        //        string AlertMessage = string.Empty;
        //        AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "EncryptError", UserSession.UserCaptions, ref AlertCaption);
        //        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        return string.Empty;
        //    }
        //}
        //public string Decrypt(string value)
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
        //        AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
        //        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        return string.Empty;
        //    }
        //}

        private void btnlocalfolder_Click(object sender, EventArgs e)
        {
            try
            {
                FolderBrowserDialog folderDlg = new FolderBrowserDialog();
                folderDlg.ShowNewFolderButton = true;
                // Show the FolderBrowserDialog.
                DialogResult result = folderDlg.ShowDialog();
                if (result == DialogResult.OK)
                {
                    txtFolderPath.Text = folderDlg.SelectedPath;
                    Environment.SpecialFolder root = folderDlg.RootFolder;
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed at button localfolder click: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "LocalFolderClick", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnServerFolder_Click(object sender, EventArgs e)
        {
            try
            {
                FolderBrowserDialog folderDlg = new FolderBrowserDialog();
                folderDlg.ShowNewFolderButton = true;
                // Show the FolderBrowserDialog.
                DialogResult result = folderDlg.ShowDialog();
                if (result == DialogResult.OK)
                {
                    txtLocalPathServer.Text = folderDlg.SelectedPath;
                    Environment.SpecialFolder root = folderDlg.RootFolder;
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed at Server Folder btn click: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "ServerFolderClick", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void cbDBType_SelectedIndexChanged(object sender, EventArgs e)
        {
            AdjustFormHeight();
        }
    }
}
