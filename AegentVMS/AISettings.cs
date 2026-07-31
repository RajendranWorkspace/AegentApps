using AegentCamApp;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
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
    public partial class AISettings : Form
    {
        public AISettings()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "AISettings");
            string headervalue = ClsCommon.LoadFormHeaderValue("AISettings", 39, "AISettings", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            chklistAIObjects.Enabled = false;

            this.Load += AISettings_Load;
        }

        private void AISettings_Load(object sender, EventArgs e)
        {
            LoadAIObjectTypes();
            LoadAISettingsFromXml();
        }

        private void LoadAIObjectTypes()
        {
            try
            {
                chklistAIObjects.Items.Clear();

                AegentBusinessAccess commonService =new AegentBusinessAccess(UserSession.isLocalServer,UserSession.isRemoteServer,UserSession.isHybridServer);
                var dictionaryEntries =commonService.GetDictionaryEntryByCategory(AegentConstants.AIObjectType);

                if (dictionaryEntries != null)
                {
                    foreach (var entry in dictionaryEntries
                             .OrderBy(x => x.DictionaryEntrySort))
                    {
                        chklistAIObjects.Items.Add(entry.DictionaryEntryName);
                    }
                }
                chklistAIObjects.Enabled = chkEnableAI.Checked;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error loading AI Object Types. " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("AISettings", 28, "Error", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        public bool IsAIEnabled => chkEnableAI.Checked;

        public List<string> GetSelectedAIObjects()
        {
            return chklistAIObjects.CheckedItems
                .Cast<object>()
                .Select(x => x.ToString())
                .ToList();
        }
        private void LoadAISettingsFromXml()
        {
            if (string.IsNullOrWhiteSpace(UserSession.CustomerKeyData))
                return;

            string decrypted = ClsCommon.GenerateContent(UserSession.CustomerKeyData);

            var xml = new XmlDocument();
            xml.LoadXml(decrypted);

            var aiNode = xml.SelectSingleNode("/AegentCamSettings/AISettings");
            if (aiNode == null) return;

            chkEnableAI.Checked =
                bool.TryParse(aiNode.SelectSingleNode("Enable")?.InnerText, out bool enable)
                && enable;

            var selected = aiNode.SelectNodes("SearchObjects/SearchObject")
                                 ?.Cast<XmlNode>()
                                 .Select(x => x.InnerText)
                                 .ToList() ?? new List<string>();

            for (int i = 0; i < chklistAIObjects.Items.Count; i++)
            {
                chklistAIObjects.SetItemChecked(
                    i,
                    selected.Contains(chklistAIObjects.Items[i].ToString())
                );
            }
        }

        private void chkEnableAI_CheckedChanged(object sender, EventArgs e)
        {
            chklistAIObjects.Enabled = chkEnableAI.Checked;
        }

        private void chklistAIObjects_SelectedIndexChanged(object sender, EventArgs e)
        {
            
        }
        private void btnPopupSave_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (string.IsNullOrWhiteSpace(UserSession.CustomerKeyData))
                    return;

                string decrypted = ClsCommon.GenerateContent(UserSession.CustomerKeyData);

                var xml = new XmlDocument();
                xml.LoadXml(decrypted);

                var root = xml.DocumentElement ?? xml.CreateElement("AegentCamSettings");

                var aiNode = root.SelectSingleNode("AISettings") as XmlElement
                             ?? xml.CreateElement("AISettings");

                if (root.SelectSingleNode("AISettings") == null)
                    root.AppendChild(aiNode);

                SetXmlElementValue(xml, aiNode, "Enable", chkEnableAI.Checked.ToString().ToLower());

                var searchObjectsNode =
                    aiNode.SelectSingleNode("SearchObjects") as XmlElement
                    ?? xml.CreateElement("SearchObjects");

                searchObjectsNode.RemoveAll();

                foreach (var item in chklistAIObjects.CheckedItems)
                {
                    var objNode = xml.CreateElement("SearchObject");
                    objNode.InnerText = item.ToString();
                    searchObjectsNode.AppendChild(objNode);
                }

                if (aiNode.SelectSingleNode("SearchObjects") == null)
                    aiNode.AppendChild(searchObjectsNode);

                string encrypted = ClsCommon.DeGenerateContent(xml.OuterXml);

                AegentBusinessAccess commonService =
                    new AegentBusinessAccess(
                        UserSession.isLocalServer,
                        UserSession.isRemoteServer,
                        UserSession.isHybridServer);

                CustomerSettingsKey keyDetails = new CustomerSettingsKey
                {
                    CustomerID = UserSession.CustomerID,
                    CustomerKeyData = encrypted,
                    CustomerLanguage = UserSession.Language
                };

                if (commonService.SaveCustomerSettings(keyDetails))
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("AISettings", 28, "AISettingSave", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    //UserSession.CustomerKeyData = encrypted;
                    //MessageBox.Show("AI Settings updated successfully.",
                    //    "AI Settings",
                    //    MessageBoxButtons.OK,
                    //    MessageBoxIcon.Information);
                }

                //this.Close();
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
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("AISettings", 28, "AISettingFailed", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);


                //MessageBox.Show("Failed to save AI settings.\n" + ex.Message,
                //    "Error",
                //    MessageBoxButtons.OK,
                //    MessageBoxIcon.Error);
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


        private void btnPopupCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
