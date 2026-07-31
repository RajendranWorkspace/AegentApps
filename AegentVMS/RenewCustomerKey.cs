using AegentCamApp;
using AegentCommonLibrary;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace AegentVMS
{
    public partial class RenewCustomerKey : Form
    {
        private int keyCustomerID;
        public RenewCustomerKey()
        {
            InitializeComponent();
            //this.ControlBox = false;  // Disable close
            //this.StartPosition = FormStartPosition.CenterParent;
            this.ControlBox = true;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.TopMost = true;
            this.ShowInTaskbar = false;

            string customerkey = Convert.ToString(ConfigurationManager.AppSettings["CustomerKey"]);
            Int16 captionlanguage = 35;
            AegentBusinessAccess _commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            DataTable dtsettings = _commonService.Get_SettingsByCustomerKey(customerkey);
            if (dtsettings != null)
            {
                if (dtsettings.Rows.Count > 0)
                {
                    keyCustomerID = Convert.ToInt16(dtsettings.Rows[0]["CustomerID"]);
                    captionlanguage = Convert.ToInt16(dtsettings.Rows[0]["CaptionLanguage"]);
                }
            }
            DataTable dtCap = _commonService.Get_CaptionsByCustomerID(keyCustomerID, captionlanguage);
            if (dtCap != null)
            {
                if (dtCap.Rows.Count > 0)
                {
                    UserSession.UserCaptions = dtCap;
                    ClsCommon.LoadCaption(this, UserSession.UserCaptions, "RenewCustomerKey");
                    string headervalue = ClsCommon.LoadFormHeaderValue("RenewCustomerKey", 39, "RenewCustomerKey", UserSession.UserCaptions);
                    this.Text = headervalue;
                }
            }
            this.AutoScroll = true;    
        }
        public string GenerateContent(string value)
        {
            try
            {
                return ClsAegentCommon.GenerateLogo(value, 2);
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to decrypt value: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return string.Empty;
            }
        }
        private void btnRenew_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txt_LicenseKey.Text))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "NoLicenseKey", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else {

                    string LicenseKeyContent = GenerateContent(txt_LicenseKey.Text);
                    var settingsXml = new XmlDocument();
                    settingsXml.LoadXml(LicenseKeyContent);


                    var serverDetailsNode = settingsXml.SelectSingleNode("/AegentVMS/ServerDetails");
                    if (serverDetailsNode != null)
                    {
                        string AlertCaption = string.Empty;
                        string AlertMessage = string.Empty;
                        int KeyCustomerID = Convert.ToInt16(serverDetailsNode.SelectSingleNode("CustomerID")?.InnerText);
                        string ApplicationCustomerKey = serverDetailsNode.SelectSingleNode("CustomerKey")?.InnerText;
                        if (string.IsNullOrEmpty(ApplicationCustomerKey))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "CustomerKeyNotFound", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            Application.Exit();
                            return;
                        }
                        string KeyExpiryDate = string.Empty;
                        DateTime ExpiryKeyDateTime = DateTime.MinValue;
                        KeyExpiryDate = serverDetailsNode.SelectSingleNode("KeyExpiryDate")?.InnerText?.Trim();
                        ExpiryKeyDateTime = Convert.ToDateTime(KeyExpiryDate);

                        string NoofDevices = serverDetailsNode.SelectSingleNode("NoofDevices")?.InnerText;
                        string NoofUsers = serverDetailsNode.SelectSingleNode("NoofUsers")?.InnerText;
                        string APIKeyword  = serverDetailsNode.SelectSingleNode("APIKey")?.InnerText;
                        string ApiUrl  = serverDetailsNode.SelectSingleNode("APIURL")?.InnerText;
                        DateTime ExpiryDate;
                        DateTime CurrentDate = DateTime.Today;  // Set MinDate to the current date

                        if (!DateTime.TryParse(KeyExpiryDate, out ExpiryDate))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "Invalidexpirydate", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            Application.Exit();
                            return;
                        }

                        // Compare only the date parts to avoid time component mismatches
                        if (CurrentDate > ExpiryDate.Date)
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "ProductkeyExpired", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            Application.Exit();
                        }

                        if (string.IsNullOrEmpty(NoofDevices))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "NoofDevicesNotFound", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            Application.Exit();
                            return;
                        }

                        if (string.IsNullOrEmpty(NoofUsers))
                        {
                            AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "NoofUsersNotFound", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                            Application.Exit();
                            return;
                        }
                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        
                        int CustomerID = 0;
                        if (UserSession.CustomerID == 0) {
                            CustomerID = KeyCustomerID;
                        } else {
                            CustomerID = UserSession.CustomerID;
                        }

                            CustomerSettingsKey keyDetails = new CustomerSettingsKey
                            {
                                CustomerID = CustomerID,
                                CustomerKey = ApplicationCustomerKey,
                                CustomerKeyData = "",
                                CustomerLanguage = 0,
                                Data1 = txt_LicenseKey.Text,
                                Data2 = "",
                                Data3 = "",
                                Data4 = "",
                                Data5 = ""
                            };
                        bool isSaved = commonService.SaveCustomerSettings(keyDetails);

                        if (isSaved)
                        {
                            UpdateAppSetting("CustomerKey", ApplicationCustomerKey);
                            AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "RenewSuccess", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                            this.Hide();
                            //Application.Exit();
                            // Restart
                            Application.Restart();
                            Environment.Exit(0);
                        }
                        else
                        { 
                            AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "RenewFailed", UserSession.UserCaptions, ref AlertCaption);
                            MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
        public void UpdateAppSetting(string key, string value)
        {
            try
            {
                System.Configuration.Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var settings = config.AppSettings.Settings;
                if (settings[key] != null)
                    settings.Remove(key);
                settings.Add(key, value);
                config.Save(ConfigurationSaveMode.Full, true);
                ConfigurationManager.RefreshSection("appSettings");
            }
            catch (ConfigurationErrorsException ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to decrypt value: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("RenewCustomerKey", 28, "UpdateAppSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
