using AegentCamApp;
using AegentDataLibrary.DataModels;
using AegentVMSCamApp.BAL;
using AegentVMSCamApp.Common;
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
using System.Xml;

namespace AegentVMSCamApp
{
    public partial class SearchCustomerSettings : Form
    {
        public SearchCustomerSettings()
        {
            InitializeComponent();
        }

        private void SearchCustomerSettings_Load(object sender, EventArgs e)
        {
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
            pnlDB.Visible = false;
            pnl_LocalConfig.Visible = false;
            pnl_FileConfig.Visible = false;
            pnl_BackupSetting.Visible = false;
            pnl_VideoConfig.Visible = false;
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
                //if (cbDBType.SelectedValue == "POSTGRE SQL")
                //{
                //    txtPSQLport.Visible = true;
                //    lblPort.Visible = true;
                //}
                //else
                //{
                //    txtPSQLport.Visible = false;
                //    lblPort.Visible = false;
                //}
                if (cbServerType.SelectedValue == "Local")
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
                else if (cbServerType.SelectedValue == "Remote" || cbServerType.SelectedValue == "Hybrid")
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
                    if (cbServerType.SelectedValue == "Hybrid")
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
                MessageBox.Show(ClsCommon.LoadAlertMessage("SearchCustomerSettings", 28, "AdjustFormHeight", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //MessageBox.Show("An error occurred while adjusting form height: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Hide();
        }
        public void DisableServerDetails()
        {
            //txtDBName.ReadOnly = true;
            //txtHost.ReadOnly = true;
            //txtDBUsername.ReadOnly = true;
            //txtDBPassword.ReadOnly = true;
            cbServerType.Enabled = false;
            cbDBType.Enabled = false;
            txtFolderPath.ReadOnly = true;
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
            //btnTestConn.Enabled = false;
        }
        public string Decrypt(string value)
        {
            try
            {
                var objDecrypt = new TnetEncrypt.ClsEncrypt();
                return objDecrypt.Decrypt(value);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to decrypt value: " + ex.Message);
                MessageBox.Show(ClsCommon.LoadAlertMessage("SearchCustomerSettings", 28, "DecryptError", UserSession.UserCaptions) + " " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //MessageBox.Show("An error occurred while decrypt: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return string.Empty;
            }
        }

        private void btnSearchKey_Click(object sender, EventArgs e)
        {
            if (ValidateCustomerKey())
            {
                string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
                if (File.Exists(settingsFilePath))
                {
                    string encryptedContent = File.ReadAllText(settingsFilePath);
                    string decryptedContent = Decrypt(encryptedContent);

                    if (ValidateSettings(decryptedContent))
                    {
                        LoadSettingsFromXml(decryptedContent);
                        AdjustFormHeight();
                        DisableServerDetails();
                    }

                }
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
                    cbDBType.SelectedValue = serverDetailsNode.SelectSingleNode("DBType")?.InnerText?.Trim();
                    cbServerType.SelectedValue = serverDetailsNode.SelectSingleNode("ServerType")?.InnerText?.Trim();

                    //txtDBName.Text = serverDetailsNode.SelectSingleNode("DBName")?.InnerText;
                    //txtHost.Text = serverDetailsNode.SelectSingleNode("Host")?.InnerText;
                    //txtDBUsername.Text = serverDetailsNode.SelectSingleNode("UserName")?.InnerText;
                    //txtDBPassword.Text = serverDetailsNode.SelectSingleNode("Password")?.InnerText;
                    txtCustomerKey.Text = serverDetailsNode.SelectSingleNode("CustomerKey")?.InnerText;
                    //txtPSQLport.Text = serverDetailsNode.SelectSingleNode("Port")?.InnerText;
                }

                var localConfigurationNode = settingsXml.SelectSingleNode("/AegentCamSettings/LocalSettings");
                if (localConfigurationNode != null)
                {
                    txtFolderPath.Text = localConfigurationNode.SelectSingleNode("FolderPath")?.InnerText;
                }

                var videoConfigurationNode = settingsXml.SelectSingleNode("/AegentCamSettings/ServerSettings");
                if (videoConfigurationNode != null)
                {
                    txtAPIKeyword.Text = videoConfigurationNode.SelectSingleNode("APIKeyword")?.InnerText;
                    txtDaysToKeepFileServer.Text = videoConfigurationNode.SelectSingleNode("PurgeFileDays")?.InnerText;
                    txtLocalPathServer.Text = videoConfigurationNode.SelectSingleNode("LocalFilePath")?.InnerText;
                    txtApiUrl.Text = videoConfigurationNode.SelectSingleNode("APIURL")?.InnerText;
                }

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
                }
            }
            catch (Exception ex)
            {
            }
        }

        private bool ValidateCustomerKey()
        {
            if (string.IsNullOrWhiteSpace(txtkey.Text))
            {
                MessageBox.Show(ClsCommon.LoadAlertMessage("SearchCustomerSettings", 28, "FillKeyValue", UserSession.UserCaptions), "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //MessageBox.Show("Please fill the key value.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            return true;
        }
        private bool ValidateSettings(string xmlContent)
        {
            try
            {
                var settingsXml = new XmlDocument();
                settingsXml.LoadXml(xmlContent);

                var serverDetailsNode = settingsXml.SelectSingleNode("/AegentCamSettings/ServerDetails");
                if (serverDetailsNode != null)
                {
                    string CustomerKey = serverDetailsNode.SelectSingleNode("CustomerKey")?.InnerText.ToUpper();
                    string Key = txtkey.Text.ToUpper();
                    if (CustomerKey != Key)
                    {
                        MessageBox.Show(ClsCommon.LoadAlertMessage("SearchCustomerSettings", 28, "ValidKeyValue", UserSession.UserCaptions), "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        //MessageBox.Show("Please enter the valid key value.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
            }
            return true;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            Application.Run(new Login());
        }
    }
}
