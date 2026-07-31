using AegentCamApp;
using AegentCommonLibrary;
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
using System.Xml;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace AegentVMS
{
    public partial class Settings : Form
    {
        private short DBModelType;
        private short ServerType;
        public Settings()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "Settings");
            string headervalue = ClsCommon.LoadFormHeaderValue("Settings", 39, "FormSettings", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            txtGridPageSize.KeyPress += new KeyPressEventHandler(NumericKeyPress);
            txtSubGridPageSize.KeyPress += new KeyPressEventHandler(NumericKeyPress);
            this.AutoScroll = true;
        }

        private void Settings_Load(object sender, EventArgs e)
        {

            var dbModelTypes = new Dictionary<short, string>
            {
                { 24, "SQL SERVER" },
                { 25, "POSTGRESQL" },
                { 26, "MYSQL" }
            };

            var serverTypes = new Dictionary<short, string>
            {
                { 21, "Local" },
                { 22, "Remote" },
                { 23, "Hybrid" }
            };

            DBModelType = Convert.ToInt16(ConfigurationManager.AppSettings["DBModelType"]);
            ServerType = Convert.ToInt16(ConfigurationManager.AppSettings["ServerType"]);

            txtDBModelType.Text = dbModelTypes.ContainsKey(DBModelType) ? dbModelTypes[DBModelType] : "Unknown";
            txtServerType.Text = serverTypes.ContainsKey(ServerType) ? serverTypes[ServerType] : "Unknown";
            //cbServerType.DataSource = new List<KeyValuePair<string, string>>
            //{
            //    new KeyValuePair<string, string>("Local", "Local"),
            //    new KeyValuePair<string, string>("Remote", "Remote"),
            //      new KeyValuePair<string, string>("Hybrid", "Hybrid")
            //};
            //cbServerType.DisplayMember = "Key";
            //cbServerType.ValueMember = "Value";

            //cbDBType.DataSource = new List<KeyValuePair<string, string>>
            //{
            //    new KeyValuePair<string, string>("SQL SERVER", "SQL SERVER"),
            //     new KeyValuePair<string, string>("POSTGRESQL", "POSTGRESQL"),
            //    new KeyValuePair<string, string>("MYSQL", "MYSQL")
            //};
            //cbDBType.DisplayMember = "Key";
            //cbDBType.ValueMember = "Value";



            pnlDB.Visible = false;
            pnl_LocalConfig.Visible = false;
            pnl_FileConfig.Visible = false;
            pnl_BackupSetting.Visible = false;
            pnl_VideoConfig.Visible = false;
            lblkey.Visible = false;
            txtCustomerKey.Visible = false;
            lblDriveLabel.Visible = false;
            txtDriveLabel.Visible = false;

            // string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
            //   if (File.Exists(settingsFilePath))
            string settingsFileData = UserSession.CustomerKeyData;
            string serverdetailsFileData = UserSession.Data1;
            if (!string.IsNullOrWhiteSpace(serverdetailsFileData))
            {
                string decryptedContent = GenerateContent(serverdetailsFileData);
                LoadServerDetailsFromXml(decryptedContent);
            }
            if (!string.IsNullOrWhiteSpace(settingsFileData))
            {
                // string encryptedContent = File.ReadAllText(settingsFilePath);
                string decryptedContent = GenerateContent(settingsFileData);
                LoadSettingsFromXml(decryptedContent);
                AdjustFormHeight();
                DisableServerDetails();
            }
            AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer); // Ensure it's correctly instantiated

            string LanguageType = AegentConstants.LanguageType;
            var dictionaryEntries = commonService.GetDictionaryEntryByCategory(LanguageType);
            //var dictionaryEntries = commonService.GetLanguageType();

            if (dictionaryEntries != null)
            {
                var userDeviceDetailsList = dictionaryEntries.Select(entry => new DictionaryEntry
                {
                    DictionaryEntryID = entry.DictionaryEntryID, // Directly access properties
                    DictionaryEntryName = entry.DictionaryEntryName
                }).ToList();

                cbLanguage.DisplayMember = "DictionaryEntryName"; // Make sure this matches your property name
                cbLanguage.ValueMember = "DictionaryEntryID"; // Make sure this matches your property name
                cbLanguage.DataSource = userDeviceDetailsList;
                //cbLanguage.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                //cbLanguage.AutoCompleteSource = AutoCompleteSource.ListItems;
                // Set default selection to the placeholder
                cbLanguage.SelectedIndex = 0;
                DataTable dtCaptions = UserSession.UserCaptions;
                if (dtCaptions != null)
                {
                    if (dtCaptions.Rows.Count > 0)
                    {
                        if (Int32.TryParse(dtCaptions.Rows[0]["captionlanguage"].ToString(), out int captionLanguage))
                        {
                            cbLanguage.SelectedValue = captionLanguage;
                        }

                    }
                }


            }
            else
            {
                cbLanguage.DataSource = null; // Clear the Device dropdown if no data
            }
            if (UserSession.UserType == 5)
            {
                btnSubmit.Visible = false;
            }
            if (UserSession.isLocalServer)
            {
                lblHeaderAPIConfig.Visible = false;
                lblAPIKeyword.Visible = false;
                lblAPIUrl.Visible = false;
                txtApiUrl.Visible = false;
                txtAPIKeyword.Visible = false;
            }
            else
            {
                lblHeaderAPIConfig.Visible = true;
                lblAPIKeyword.Visible = true;
                lblAPIUrl.Visible = true;
                txtApiUrl.Visible = true;
                txtAPIKeyword.Visible = true;
            }


        }

        private void AdjustFormHeight()
        {
            try
            {
                int yOffset = 40; // Start a bit lower from the top
                pnlDB.Visible = true;
                pnlDB.Location = new Point(10, yOffset);
                yOffset = pnlDB.Bottom + 10; // Adjust position for next panel
                if (ServerType == 21)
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
                else
                {
                    //pnl_LocalConfig.Visible = false;

                    //pnl_VideoConfig.Visible = true;
                    //pnl_VideoConfig.Location = new Point(10, yOffset);
                    //yOffset = pnl_VideoConfig.Bottom + 10;

                    //pnl_BackupSetting.Visible = true;
                    //pnl_BackupSetting.Location = new Point(10, yOffset);
                    //yOffset = pnl_BackupSetting.Bottom + 10;

                    //pnl_FileConfig.Visible = true;
                    //pnl_FileConfig.Location = new Point(10, yOffset);
                    //yOffset = pnl_BackupSetting.Bottom + 10;

                    pnl_LocalConfig.Visible = true;
                    pnl_LocalConfig.Location = new Point(10, yOffset);
                    yOffset = pnl_LocalConfig.Bottom + 10;

                    pnl_FileConfig.Visible = true; // Show File Config for Local
                    pnl_FileConfig.Location = new Point(10, yOffset);

                    pnl_VideoConfig.Visible = false;
                    pnl_BackupSetting.Visible = false;
                    lblStaging.Visible = false;
                    txtStagingDays.Visible = false;
                    // Hybrid-specific changes
                    if (ServerType == 23)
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
                AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "AdjustFormHeight", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Hide();
        }
        public void DisableServerDetails()
        {
            txtServerType.Enabled = false;

             
            txtServerType.StateDisabled.Content.Color1 = Color.Black;

            //this.Refresh();
            txtDBModelType.ReadOnly = true;
            //txtDBModelType.StateCommon.Content.Font = boldFont;
            //txtDBModelType.TextBox.Font = boldFont;
            txtDBModelType.StateDisabled.Content.Color1 = Color.Black;
            //txtServerType.ReadOnly = true;
            //txtFolderPath.ReadOnly = true;
            txtLocalPathServer.ReadOnly = true;
            txtApiUrl.ReadOnly = true;
            txtAPIKeyword.ReadOnly = true;
            txtDaysToKeepFileServer.ReadOnly = true;
            txtURL.ReadOnly = true;
            txtUsername.ReadOnly = true;
            txtPassword.ReadOnly = true;
            txtPortNo.ReadOnly = true;
            txtStagingDays.ReadOnly = true;
            chkDeleteAfterCopy.Enabled = false;
            dtpKeyDate.Enabled = false;
            dtpKeyDate.StateDisabled.Content.Color1 = Color.Black;
            txtNoofDevices.ReadOnly = true;
            txtNoofDevices.StateDisabled.Content.Color1 = Color.Black;
            txtNoofUsers.ReadOnly = true;
            txtNoofUsers.StateDisabled.Content.Color1 = Color.Black;










            //if (!UserSession.isLocalServer)
            //{
            //    txtApiUrl.ReadOnly = false;
            //    txtAPIKeyword.ReadOnly = false;
            //}
        }
        public string GenerateContent(string value)
        {
            try
            {
                //var objDecrypt = new TnetEncrypt.ClsEncrypt();
                //return objDecrypt.Decrypt(value);

                return ClsAegentCommon.GenerateLogo(value, 2);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to decrypt value: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return string.Empty;
            }
        }
        public void LoadSettingsFromXml(string xmlContent)
        {
            try
            {
                var settingsXml = new XmlDocument();
                settingsXml.LoadXml(xmlContent);


                var serverDetailsNode = settingsXml.SelectSingleNode("/AegentCamSettings/ServerDetails");
                if (serverDetailsNode != null)
                {
                    //txtDBModelType.Text = serverDetailsNode.SelectSingleNode("DBType")?.InnerText?.Trim();
                    //txtServerType.Text = serverDetailsNode.SelectSingleNode("ServerType")?.InnerText?.Trim();
                    //txtCustomerKey.Text = serverDetailsNode.SelectSingleNode("CustomerKey")?.InnerText;
                    //string KeyExpiryDate = string.Empty;
                    //KeyExpiryDate = serverDetailsNode.SelectSingleNode("KeyExpiryDate")?.InnerText?.Trim();
                    //dtpKeyDate.Value = Convert.ToDateTime(KeyExpiryDate);
                    //txtNoofDevices.Text = serverDetailsNode.SelectSingleNode("NoofDevices")?.InnerText;
                    //txtNoofUsers.Text = serverDetailsNode.SelectSingleNode("NoofUsers")?.InnerText;
                    txtGridPageSize.Text = serverDetailsNode.SelectSingleNode("GridPageSize")?.InnerText;
                    txtSubGridPageSize.Text = serverDetailsNode.SelectSingleNode("SubGridPageSize")?.InnerText;
                }

                var localConfigurationNode = settingsXml.SelectSingleNode("/AegentCamSettings/RootFolderSettings");
                if (localConfigurationNode != null)
                {
                    var UseDriveLabel = localConfigurationNode.SelectSingleNode("UseDriveLabel")?.InnerText;
                    chkDriveLabel.Checked = UseDriveLabel == "true";

                    txtDriveLabel.Text = localConfigurationNode.SelectSingleNode("DriveLabelName")?.InnerText;
                    txtFolderPath.Text = localConfigurationNode.SelectSingleNode("RootFolderPath")?.InnerText;
                    txtRootDocPath.Text = localConfigurationNode.SelectSingleNode("DocPath")?.InnerText;
                    txtRootNetworkUsername.Text = localConfigurationNode.SelectSingleNode("NetworkUserName")?.InnerText;
                    txtRootNetworkPassword.Text = localConfigurationNode.SelectSingleNode("NetworkPassword")?.InnerText;
                }

                //var videoConfigurationNode = settingsXml.SelectSingleNode("/AegentCamSettings/ServerSettings");
                //if (videoConfigurationNode != null)
                //{
                //    txtAPIKeyword.Text = videoConfigurationNode.SelectSingleNode("APIKeyword")?.InnerText;
                //    txtDaysToKeepFileServer.Text = videoConfigurationNode.SelectSingleNode("PurgeFileDays")?.InnerText;
                //    txtLocalPathServer.Text = videoConfigurationNode.SelectSingleNode("RootFolderPath")?.InnerText;
                //    txtApiUrl.Text = videoConfigurationNode.SelectSingleNode("APIURL")?.InnerText;
                //}
                //var videoConfigurationNode = settingsXml.SelectSingleNode("/AegentCamSettings/ServerSettings");
                //if (videoConfigurationNode != null)
                //{
                //    txtAPIKeyword.Text = videoConfigurationNode.SelectSingleNode("APIKeyword")?.InnerText;
                //    txtApiUrl.Text = videoConfigurationNode.SelectSingleNode("APIURL")?.InnerText;
                //}
                var alternateBackupNode = settingsXml.SelectSingleNode("/AegentCamSettings/AlternateBackupSettings");
                if (alternateBackupNode != null)
                {
                    txtURL.Text = alternateBackupNode.SelectSingleNode("URL")?.InnerText;
                    txtUsername.Text = alternateBackupNode.SelectSingleNode("UserName")?.InnerText;
                    txtPassword.Text = alternateBackupNode.SelectSingleNode("Password")?.InnerText;
                    txtPortNo.Text = alternateBackupNode.SelectSingleNode("PortNo")?.InnerText;
                }

                var fileConfigurationNode = settingsXml.SelectSingleNode("/AegentCamSettings/FileConfigurationSettings");
                if (fileConfigurationNode != null)
                {
                    var deleteAfterCopyValue = fileConfigurationNode.SelectSingleNode("DeleteAfterCopy")?.InnerText;
                    chkDeleteAfterCopy.Checked = deleteAfterCopyValue == "true";
                    txtStagingDays.Text = fileConfigurationNode.SelectSingleNode("StagingDays")?.InnerText;
                    var enableFaceRedactionValue = fileConfigurationNode.SelectSingleNode("FaceRedact")?.InnerText;
                    chkEnableFaceRedaction.Checked = enableFaceRedactionValue == "true";
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while initializing the progress dialog: " + ex.Message);
            }
        }

        public void LoadServerDetailsFromXml(string xmlContent)
        {
            try
            {
                var settingsXml = new XmlDocument();
                settingsXml.LoadXml(xmlContent);


                var serverDetailsNode = settingsXml.SelectSingleNode("/AegentVMS/ServerDetails");
                if (serverDetailsNode != null)
                {
                    //txtDBModelType.Text = serverDetailsNode.SelectSingleNode("DBType")?.InnerText?.Trim();
                    //txtServerType.Text = serverDetailsNode.SelectSingleNode("ServerType")?.InnerText?.Trim();
                    txtCustomerKey.Text = serverDetailsNode.SelectSingleNode("CustomerKey")?.InnerText;
                    string KeyExpiryDate = string.Empty;
                    KeyExpiryDate = serverDetailsNode.SelectSingleNode("KeyExpiryDate")?.InnerText?.Trim();
                    dtpKeyDate.Value = Convert.ToDateTime(KeyExpiryDate);
                    txtNoofDevices.Text = serverDetailsNode.SelectSingleNode("NoofDevices")?.InnerText;
                    txtNoofUsers.Text = serverDetailsNode.SelectSingleNode("NoofUsers")?.InnerText;
                    txtAPIKeyword.Text = serverDetailsNode.SelectSingleNode("APIKey")?.InnerText;
                    txtApiUrl.Text = serverDetailsNode.SelectSingleNode("APIURL")?.InnerText;
                    //txtGridPageSize.Text = serverDetailsNode.SelectSingleNode("GridPageSize")?.InnerText;
                    //txtSubGridPageSize.Text = serverDetailsNode.SelectSingleNode("SubGridPageSize")?.InnerText;
                }

               
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while initializing the progress dialog: " + ex.Message);
            }
        }
        private void btnSave_Click(object sender, EventArgs e)
        {
            Application.Run(new Login());
        }

        private void NumericKeyPress(object sender, KeyPressEventArgs e)
        {
            // Check if the pressed key is a control key (like backspace)
            if (!char.IsControl(e.KeyChar))
            {
                // Check if the pressed key is a digit
                if (!char.IsDigit(e.KeyChar))
                {
                    // If it's not a digit, suppress the key press
                    e.Handled = true;
                }
            }
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            try
            {
                if (ValidateSettings())
                {
                    string xmlContent = SaveSettings(UserSession.CustomerKey);

                    if (string.IsNullOrWhiteSpace(xmlContent))
                    {
                        return;
                    }

                    string encryptedContent = ClsCommon.DeGenerateContent(xmlContent);
                    int languageVal = (int)cbLanguage.SelectedValue;
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    CustomerSettingsKey keyDetails = new CustomerSettingsKey
                    {
                        CustomerID = UserSession.CustomerID,
                        CustomerKey = "",
                        CustomerKeyData = encryptedContent,
                        CustomerLanguage = languageVal,
                        Data1 = "",
                        Data2 = "",
                        Data3 = "",
                        Data4 = "",
                        Data5 = ""
                    };
                    bool isSaved = commonService.SaveCustomerSettings(keyDetails);

                    if (isSaved)
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "SettingsSaved", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                        // Close HomeForm (main window)
                        foreach (Form form in Application.OpenForms)
                        {
                            if (form is HomeForm)
                            {
                                form.Close();
                                form.Dispose();
                                break;
                            }
                        }

                        //this.Hide();

                        // Show Login
                        Login loginForm = new Login();
                        loginForm.Show();
                    }
                    else
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "SettingsFailed", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                //this.Hide();}
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to Save settings: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "ValidateSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateSettings()
        {
            try
            {


                if (ServerType == 21)
                {
                    if (string.IsNullOrWhiteSpace(txtGridPageSize.Text) || string.IsNullOrWhiteSpace(txtSubGridPageSize.Text))
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "ServerDetailsAlert", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }

                    if (string.IsNullOrWhiteSpace(txtFolderPath.Text) || string.IsNullOrWhiteSpace(txtRootDocPath.Text))
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "RootFolderSettingsAlert", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }

                    if (!string.IsNullOrWhiteSpace(txtRootNetworkUsername.Text) && string.IsNullOrWhiteSpace(txtRootNetworkPassword.Text))
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "RootPasswordMissingAlert", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                    if (string.IsNullOrWhiteSpace(txtDriveLabel.Text) && chkDriveLabel.Checked)
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = "Drive Label Name cannot be blank.";
                        //AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "RootPasswordMissingAlert", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }

                }
                else if (ServerType == 22 || ServerType == 23)
                {
                    //if (string.IsNullOrWhiteSpace(txtLocalPathServer.Text) || string.IsNullOrWhiteSpace(txtApiUrl.Text) ||
                    //    string.IsNullOrWhiteSpace(txtAPIKeyword.Text) || string.IsNullOrWhiteSpace(txtDaysToKeepFileServer.Text))
                    if (string.IsNullOrWhiteSpace(txtApiUrl.Text) || string.IsNullOrWhiteSpace(txtAPIKeyword.Text))
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "ConfigFieldsAlert", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                    if (!string.IsNullOrEmpty(txtApiUrl.Text))
                    {
                        var uri = new Uri(txtApiUrl.Text);
                        var apiUrl = uri.Host;
                    }

                    //if (chkAlterbackup.Checked)
                    //{
                    //    if (string.IsNullOrWhiteSpace(txtURL.Text) || string.IsNullOrWhiteSpace(txtUsername.Text) ||
                    //        string.IsNullOrWhiteSpace(txtPassword.Text) || string.IsNullOrWhiteSpace(txtPortNo.Text))
                    //    {
                    //        string AlertCaption = string.Empty;
                    //        string AlertMessage = string.Empty;
                    //        AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "AltBackupSettingsAlert", UserSession.UserCaptions, ref AlertCaption);
                    //        MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    //        return false;
                    //    }
                    //}

                }
                else if (ServerType == 23)
                {
                    if (string.IsNullOrWhiteSpace(txtStagingDays.Text))
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "StagingDaysAlert", UserSession.UserCaptions, ref AlertCaption);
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
                AlertMessage = ClsCommon.LoadAlertMessage("Settings", 28, "ExceptionAlert", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }
        private string SaveSettings(string CustomerKey)
        {
            try
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                string settingsFileData = UserSession.CustomerKeyData;
                string decryptedContent = ClsCommon.GenerateContent(settingsFileData);
                var settingsXml = new XmlDocument();
                settingsXml.LoadXml(decryptedContent);

                var rootElement = settingsXml.DocumentElement ?? settingsXml.CreateElement("AegentCamSettings");
                if (settingsXml.DocumentElement == null)
                {
                    settingsXml.AppendChild(rootElement);
                }

                var serverSettings = rootElement.SelectSingleNode("ServerDetails");
                XmlElement parentNode = serverSettings as XmlElement;
                if (parentNode == null)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "InvalidSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return "";
                }

                // Ensure ServerDetails node exists
                var ServerDetails = parentNode.SelectSingleNode("GridPageSize") as XmlElement ?? settingsXml.CreateElement("GridPageSize");
                if (parentNode.SelectSingleNode("GridPageSize") == null)
                {
                    parentNode.AppendChild(ServerDetails);
                }

                // Save GridPageSize fields
                string GridPageSize = Convert.ToString(txtGridPageSize.Text);
                SetXmlElementValue(settingsXml, parentNode, "GridPageSize", GridPageSize);
                string SubGridPageSize = Convert.ToString(txtSubGridPageSize.Text);
                SetXmlElementValue(settingsXml, parentNode, "SubGridPageSize", SubGridPageSize);


                // Ensure RootFolderSettings node exists
                var RootFolderSettings = rootElement.SelectSingleNode("RootFolderSettings");
                XmlElement RootFolderSettingsParentNode = RootFolderSettings as XmlElement;

                if (RootFolderSettingsParentNode == null)
                {
                    // Guard: if the node doesn't exist at all, create and append it
                    RootFolderSettingsParentNode = settingsXml.CreateElement("RootFolderSettings");
                    rootElement.AppendChild(RootFolderSettingsParentNode);
                }

                var UseDriveLabelDetails = RootFolderSettingsParentNode.SelectSingleNode("UseDriveLabel") as XmlElement
                    ?? settingsXml.CreateElement("UseDriveLabel");
                if (RootFolderSettingsParentNode.SelectSingleNode("UseDriveLabel") == null)
                {
                    RootFolderSettingsParentNode.AppendChild(UseDriveLabelDetails);  // ✅ correct parent
                }

                var DriveLabelNameDetails = RootFolderSettingsParentNode.SelectSingleNode("DriveLabelName") as XmlElement
                    ?? settingsXml.CreateElement("DriveLabelName");
                if (RootFolderSettingsParentNode.SelectSingleNode("DriveLabelName") == null)
                {
                    RootFolderSettingsParentNode.AppendChild(DriveLabelNameDetails);  // ✅
                }

                var RootFolderDetails = RootFolderSettingsParentNode.SelectSingleNode("RootFolderPath") as XmlElement
                    ?? settingsXml.CreateElement("RootFolderPath");
                if (RootFolderSettingsParentNode.SelectSingleNode("RootFolderPath") == null)
                {
                    RootFolderSettingsParentNode.AppendChild(RootFolderDetails);  // ✅
                }

                var DocPathDetails = RootFolderSettingsParentNode.SelectSingleNode("DocPath") as XmlElement
                    ?? settingsXml.CreateElement("DocPath");
                if (RootFolderSettingsParentNode.SelectSingleNode("DocPath") == null)
                {
                    RootFolderSettingsParentNode.AppendChild(DocPathDetails);  // ✅
                }

                var NetworkUserNameDetails = RootFolderSettingsParentNode.SelectSingleNode("NetworkUserName") as XmlElement
                    ?? settingsXml.CreateElement("NetworkUserName");
                if (RootFolderSettingsParentNode.SelectSingleNode("NetworkUserName") == null)
                {
                    RootFolderSettingsParentNode.AppendChild(NetworkUserNameDetails);  // ✅
                }

                var NetworkPasswordDetails = RootFolderSettingsParentNode.SelectSingleNode("NetworkPassword") as XmlElement
                    ?? settingsXml.CreateElement("NetworkPassword");
                if (RootFolderSettingsParentNode.SelectSingleNode("NetworkPassword") == null)
                {
                    RootFolderSettingsParentNode.AppendChild(NetworkPasswordDetails);  // ✅
                }

                SetXmlElementValue(settingsXml, RootFolderSettingsParentNode, "UseDriveLabel", chkDriveLabel.Checked ? "true" : "false");
                SetXmlElementValue(settingsXml, RootFolderSettingsParentNode, "DriveLabelName", string.IsNullOrWhiteSpace(txtDriveLabel.Text) ? "" : txtDriveLabel.Text);

                SetXmlElementValue(settingsXml, RootFolderSettingsParentNode, "RootFolderPath", txtFolderPath.Text);
                SetXmlElementValue(settingsXml, RootFolderSettingsParentNode, "DocPath", txtRootDocPath.Text);
                if (!string.IsNullOrEmpty(txtRootNetworkUsername.Text))
                {
                    SetXmlElementValue(settingsXml, RootFolderSettingsParentNode, "NetworkUserName", txtRootNetworkUsername.Text);
                    SetXmlElementValue(settingsXml, RootFolderSettingsParentNode, "NetworkPassword", txtRootNetworkPassword.Text);
                }
                else
                {
                    SetXmlElementValue(settingsXml, RootFolderSettingsParentNode, "NetworkUserName", "");
                    SetXmlElementValue(settingsXml, RootFolderSettingsParentNode, "NetworkPassword", "");
                }

                    var videoConfignElement = settingsXml.CreateElement("ServerSettings");

                //if (!UserSession.isLocalServer)
                //{
                //    var ServerSettings = rootElement.SelectSingleNode("ServerSettings");
                //    XmlElement ServerSettingsParentNode = ServerSettings as XmlElement;
                //    SetXmlElementValue(settingsXml, ServerSettingsParentNode, "APIURL", txtApiUrl.Text);
                //    SetXmlElementValue(settingsXml, ServerSettingsParentNode, "APIKey", txtAPIKeyword.Text);
                //}

                //// Create the CustomFields element
                //var videoConfignElement = settingsXml.CreateElement("ServerSettings");
                //UpdateOrCreateChildElement(settingsXml, videoConfignElement, "RootFolderPath", txtLocalPathServer.Text);
                //UpdateOrCreateChildElement(settingsXml, videoConfignElement, "APIURL", txtApiUrl.Text);
                //UpdateOrCreateChildElement(settingsXml, videoConfignElement, "APIKeyword", txtAPIKeyword.Text);
                //UpdateOrCreateChildElement(settingsXml, videoConfignElement, "PurgeFileDays", txtDaysToKeepFileServer.Text);
                //rootElement.AppendChild(videoConfignElement);

                //var alternateBackupElement = settingsXml.CreateElement("AlternateBackupSettings");
                //UpdateOrCreateChildElement(settingsXml, alternateBackupElement, "URL", txtURL.Text);
                //UpdateOrCreateChildElement(settingsXml, alternateBackupElement, "UserName", txtUsername.Text);
                //UpdateOrCreateChildElement(settingsXml, alternateBackupElement, "Password", txtPassword.Text);
                //UpdateOrCreateChildElement(settingsXml, alternateBackupElement, "PortNo", txtPortNo.Text);
                //rootElement.AppendChild(alternateBackupElement);

                //var FileConfigurationElement = settingsXml.CreateElement("FileConfigurationSettings");
                //var deleteAfterCopyValue = chkDeleteAfterCopy.Checked ? "true" : "false";
                //UpdateOrCreateChildElement(settingsXml, FileConfigurationElement, "DeleteAfterCopy", deleteAfterCopyValue);
                //UpdateOrCreateChildElement(settingsXml, FileConfigurationElement, "StagingDays", txtStagingDays.Text);

                //rootElement.AppendChild(FileConfigurationElement);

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
        private void SaveXMLField(XmlDocument settingsXml, XmlNode customFieldsNode, string fieldName, KryptonCheckBox enableCheckbox, KryptonCheckBox includeInSearchCheckbox, KryptonTextBox captionTextbox)
        {
            var fieldNode = customFieldsNode.SelectSingleNode(fieldName) as XmlElement ?? settingsXml.CreateElement(fieldName);
            if (customFieldsNode.SelectSingleNode(fieldName) == null)
            {
                customFieldsNode.AppendChild(fieldNode);
            }

            SetXmlElementValue(settingsXml, fieldNode, fieldName + "Enable", enableCheckbox.Checked.ToString());
            SetXmlElementValue(settingsXml, fieldNode, fieldName + "IncludeInSearch", includeInSearchCheckbox.Checked.ToString());
            SetXmlElementValue(settingsXml, fieldNode, fieldName + "Caption", captionTextbox.Text);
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

        private void SetXmlElementValue(XmlDocument doc, XmlNode parent, string elementName, string value)
        {
            var element = parent.SelectSingleNode(elementName) as XmlElement ?? doc.CreateElement(elementName);
            element.InnerText = value;

            if (parent.SelectSingleNode(elementName) == null)
            {
                parent.AppendChild(element);
            }
        }

        private void chkDriveLabel_CheckedChanged(object sender, EventArgs e)
        {
            if (chkDriveLabel.Checked)
            {
                lblDriveLabel.Visible = true;
                txtDriveLabel.Visible = true;
                txtDriveLabel.Text = "";

            }
            else {
                lblDriveLabel.Visible = false;
                txtDriveLabel.Visible = false;
                txtDriveLabel.Text = "";
            }
           
        }
    }
}
