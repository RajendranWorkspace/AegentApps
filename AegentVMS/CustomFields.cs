using AegentVMS.DAL;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Ribbon;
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
using System.Xml;

namespace AegentVMS
{
    public partial class CustomFields : KryptonForm
    {
        // string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");

        public CustomFields()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "CustomFields");
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "DeviceFields");
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "ReserveFields");
            string headervalue = ClsCommon.LoadFormHeaderValue("CustomFields", 39, "FormCustomFields", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            //chkDeviceSearch1.Enabled = false;
            //chkDeviceCustomField1.CheckedChanged += (sender, e) =>
            //{
            //    chkDeviceSearch1.Enabled = chkDeviceCustomField1.Checked;
            //};

            //chkDeviceSearch2.Enabled = false;
            //chkDeviceCustomField2.CheckedChanged += (sender, e) =>
            //{
            //    chkDeviceSearch2.Enabled = chkDeviceCustomField2.Checked;
            //};

            //chkDeviceSearch3.Enabled = false;
            //chkDeviceCustomField3.CheckedChanged += (sender, e) =>
            //{
            //    chkDeviceSearch3.Enabled = chkDeviceCustomField3.Checked;
            //};

            //chkReserveSearch1.Enabled = false;
            //chkReserveCustomField1.CheckedChanged += (sender, e) =>
            //{
            //    chkReserveSearch1.Enabled = chkReserveCustomField1.Checked;
            //};

            //chkReserveSearch2.Enabled = false;
            //chkReserveCustomField2.CheckedChanged += (sender, e) =>
            //{
            //    chkReserveSearch2.Enabled = chkReserveCustomField2.Checked;
            //};

            //chkReserveSearch3.Enabled = false;
            //chkReserveCustomField3.CheckedChanged += (sender, e) =>
            //{
            //    chkReserveSearch3.Enabled = chkReserveCustomField3.Checked;
            //};
            string settingsFileData = UserSession.CustomerKeyData;
            if (!string.IsNullOrWhiteSpace(settingsFileData))
            {
                string decryptedContent = ClsCommon.GenerateContent(settingsFileData);
                LoadSettingsFromXml(decryptedContent);
            }
            this.AutoScroll = true;

        }

        private bool ValidateCustomFields()
        {
            var fields = new (KryptonCheckBox, KryptonTextBox, string)[]
            {
                (chkDeviceCustomField1, txtDeviceCustomField1, "DeviceCustomField1"),
                (chkDeviceCustomField2, txtDeviceCustomField2, "DeviceCustomField2"),
                (chkDeviceCustomField3, txtDeviceCustomField3, "DeviceCustomField3"),
                (chkReserveCustomField1, txtReserveCustomField1, "CustomField1"),
                (chkReserveCustomField2, txtReserveCustomField2, "CustomField2"),
                (chkReserveCustomField3, txtReserveCustomField3, "CustomField3")
            };

            foreach (var (checkBox, textBox, fieldName) in fields)
            {
                if (checkBox.Checked && string.IsNullOrWhiteSpace(textBox.Text))
                {
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "EmptyCaption", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage + " " + fieldName, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }


            return true;
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        //public string Encrypt(string value)
        //{
        //    try
        //    {
        //        var objEncrypt = new TnetEncrypt.ClsEncrypt();
        //        return objEncrypt.Encrypt(value);
        //    }
        //    catch
        //    {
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
        //    catch
        //    {
        //        return string.Empty;
        //    }
        //}

        public void LoadSettingsFromXml(string xmlContent)
        {
            try
            {
                var settingsXml = new XmlDocument();
                settingsXml.LoadXml(xmlContent);

                //var localSettingsNode = settingsXml.SelectSingleNode("/AegentCamSettings/LocalSettings");
                //if (localSettingsNode != null)
                //{
                //    LoadCustomFieldsFromSection(localSettingsNode);
                //}

                var serverSettingsNode = settingsXml.SelectSingleNode("/AegentCamSettings/ServerDetails");
                if (serverSettingsNode != null)
                {
                    LoadCustomFieldsFromSection(serverSettingsNode);
                }
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "LoadingXML", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadCustomFieldsFromSection(XmlNode settingsNode)
        {
            var customFieldsNode = settingsNode.SelectSingleNode("CustomFields");
            if (customFieldsNode != null)
            {
                LoadCustomField(customFieldsNode.SelectSingleNode("ReserveCustomField1"), chkReserveCustomField1, chkReserveSearch1, txtReserveCustomField1);
                LoadCustomField(customFieldsNode.SelectSingleNode("ReserveCustomField2"), chkReserveCustomField2, chkReserveSearch2, txtReserveCustomField2);
                LoadCustomField(customFieldsNode.SelectSingleNode("ReserveCustomField3"), chkReserveCustomField3, chkReserveSearch3, txtReserveCustomField3);
                LoadCustomField(customFieldsNode.SelectSingleNode("DeviceCustomField1"), chkDeviceCustomField1, chkDeviceSearch1, txtDeviceCustomField1);
                LoadCustomField(customFieldsNode.SelectSingleNode("DeviceCustomField2"), chkDeviceCustomField2, chkDeviceSearch2, txtDeviceCustomField2);
                LoadCustomField(customFieldsNode.SelectSingleNode("DeviceCustomField3"), chkDeviceCustomField3, chkDeviceSearch3, txtDeviceCustomField3);
            }
        }
        private void LoadCustomField(XmlNode customFieldNode, KryptonCheckBox enableCheckbox, KryptonCheckBox includeInSearchCheckbox, KryptonTextBox captionTextbox)
        {
            if (customFieldNode != null)
            {
                string nodeName = customFieldNode.Name;

                enableCheckbox.Checked = bool.TryParse(customFieldNode.SelectSingleNode($"{nodeName}Enable")?.InnerText, out bool enable) && enable;
                includeInSearchCheckbox.Checked = bool.TryParse(customFieldNode.SelectSingleNode($"{nodeName}IncludeInSearch")?.InnerText, out bool search) && search;
                captionTextbox.Text = customFieldNode.SelectSingleNode($"{nodeName}Caption")?.InnerText ?? string.Empty;
            }
        }


        private void btnDeviceSave_Click(object sender, EventArgs e)
        {

            if (txtDeviceCustomField1.Text == "" && txtDeviceCustomField2.Text != "" && txtDeviceCustomField3.Text != "")
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "DeviceCaption", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (txtDeviceCustomField2.Text == "" && txtDeviceCustomField3.Text != "")
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "DeviceCaption", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (ValidateCustomFields())
            {
                SaveCustomFields(false);
            }
        }

        private void btnReserveSave_Click(object sender, EventArgs e)
        {
            if (txtReserveCustomField1.Text == "" && txtReserveCustomField2.Text != "" && txtReserveCustomField3.Text != "")
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "ReserveCaption", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (txtReserveCustomField2.Text == "" && txtReserveCustomField3.Text != "")
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "ReserveCaption", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (ValidateCustomFields())
            {
                SaveCustomFields(true);
            }
        }
        private void SaveCustomFields(bool isReserve)
        {
            try
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                string settingsFileData = UserSession.CustomerKeyData;
                if (string.IsNullOrWhiteSpace(settingsFileData))
                // if (!File.Exists(settingsFilePath))
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "SaveCustomFields", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                    return;
                }

                //   string encryptedContent = File.ReadAllText(settingsFileData);
                string decryptedContent = ClsCommon.GenerateContent(settingsFileData);

                var settingsXml = new XmlDocument();
                settingsXml.LoadXml(decryptedContent);

                var rootElement = settingsXml.DocumentElement ?? settingsXml.CreateElement("AegentCamSettings");
                if (settingsXml.DocumentElement == null)
                {
                    settingsXml.AppendChild(rootElement);
                }

                //var localSettings = rootElement.SelectSingleNode("LocalSettings");
                var serverSettings = rootElement.SelectSingleNode("ServerDetails");

                XmlElement parentNode = serverSettings as XmlElement;
                if (parentNode == null)
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "InvalidSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                    return;
                }

                // Ensure CustomFields node exists
                var customFieldsNode = parentNode.SelectSingleNode("CustomFields") as XmlElement ?? settingsXml.CreateElement("CustomFields");
                if (parentNode.SelectSingleNode("CustomFields") == null)
                {
                    parentNode.AppendChild(customFieldsNode);
                }

                // Save custom fields
                SaveCustomField(settingsXml, customFieldsNode, "ReserveCustomField1", chkReserveCustomField1, chkReserveSearch1, txtReserveCustomField1);
                SaveCustomField(settingsXml, customFieldsNode, "ReserveCustomField2", chkReserveCustomField2, chkReserveSearch2, txtReserveCustomField2);
                SaveCustomField(settingsXml, customFieldsNode, "ReserveCustomField3", chkReserveCustomField3, chkReserveSearch3, txtReserveCustomField3);
                SaveCustomField(settingsXml, customFieldsNode, "DeviceCustomField1", chkDeviceCustomField1, chkDeviceSearch1, txtDeviceCustomField1);
                SaveCustomField(settingsXml, customFieldsNode, "DeviceCustomField2", chkDeviceCustomField2, chkDeviceSearch2, txtDeviceCustomField2);
                SaveCustomField(settingsXml, customFieldsNode, "DeviceCustomField3", chkDeviceCustomField3, chkDeviceSearch3, txtDeviceCustomField3);

                string updatedContent = ClsCommon.DeGenerateContent(settingsXml.OuterXml);

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                CustomerSettingsKey keyDetails = new CustomerSettingsKey
                {
                    CustomerID = UserSession.CustomerID,
                    CustomerKey = "",
                    CustomerKeyData = updatedContent,
                    CustomerLanguage = UserSession.Language
                };
                bool isSaved = commonService.SaveCustomerSettings(keyDetails);
                if (isSaved)
                {
                    UserSession.CustomerKeyData = updatedContent;
                }
                //   Need to update base
                //  File.WriteAllText(settingsFilePath, updatedContent);

                AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "SettingsUpdated", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "SettingsUpdateError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveCustomField(XmlDocument settingsXml, XmlNode customFieldsNode, string fieldName, KryptonCheckBox enableCheckbox, KryptonCheckBox includeInSearchCheckbox, KryptonTextBox captionTextbox)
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

        private void SetXmlElementValue(XmlDocument doc, XmlNode parent, string elementName, string value)
        {
            var element = parent.SelectSingleNode(elementName) as XmlElement ?? doc.CreateElement(elementName);
            element.InnerText = value;

            if (parent.SelectSingleNode(elementName) == null)
            {
                parent.AppendChild(element);
            }
        }

        private void btnReserveCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnDeviceCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void CustomFields_Load(object sender, EventArgs e)
        {
            if (UserSession.UserType == 5)
            {
                btnDeviceSave.Visible = false;
                btnReserveSave.Visible = false;
            }
        }

        private void chkDeviceCustomField1_CheckedChanged(object sender, EventArgs e)
        {

            txtDeviceCustomField1.Enabled = chkDeviceCustomField1.Checked;
            chkDeviceSearch1.Enabled = chkDeviceCustomField1.Checked;
            if (!chkDeviceCustomField1.Checked)
            {
                chkDeviceSearch1.Checked = false;
            }

        }

        private void chkDeviceCustomField2_CheckedChanged(object sender, EventArgs e)
        {

            txtDeviceCustomField2.Enabled = chkDeviceCustomField2.Checked;
            chkDeviceSearch2.Enabled = chkDeviceCustomField2.Checked;
            if (!chkDeviceCustomField2.Checked)
            {
                chkDeviceSearch2.Checked = false;
            }
        }

        private void chkDeviceCustomField3_CheckedChanged(object sender, EventArgs e)
        {

            txtDeviceCustomField3.Enabled = chkDeviceCustomField3.Checked;
            chkDeviceSearch3.Enabled = chkDeviceCustomField3.Checked;
            if (!chkDeviceCustomField3.Checked)
            {
                chkDeviceSearch3.Checked = false;
            }
        }

        private void chkReserveCustomField1_CheckedChanged(object sender, EventArgs e)
        {
            txtReserveCustomField1.Enabled = chkReserveCustomField1.Checked;
            chkReserveSearch1.Enabled = chkReserveCustomField1.Checked;
            if (!chkReserveCustomField1.Checked)
            {
                chkReserveSearch1.Checked = false;
            }
        }

        private void chkReserveCustomField2_CheckedChanged(object sender, EventArgs e)
        {
            txtReserveCustomField2.Enabled = chkReserveCustomField2.Checked;
            chkReserveSearch2.Enabled = chkReserveCustomField2.Checked;
            if (!chkReserveCustomField2.Checked)
            {
                chkReserveSearch2.Checked = false;
            }
        }

        private void chkReserveCustomField3_CheckedChanged(object sender, EventArgs e)
        {
            txtReserveCustomField3.Enabled = chkReserveCustomField3.Checked;
            chkReserveSearch3.Enabled = chkReserveCustomField3.Checked;
            if (!chkReserveCustomField3.Checked)
            {
                chkReserveSearch3.Checked = false;
            }
        }
    }
}
