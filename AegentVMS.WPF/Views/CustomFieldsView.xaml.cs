using System;
using System.Windows;
using System.Windows.Controls;
using System.Xml;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
namespace AegentVMS.WPF.Views
{
    public partial class CustomFieldsView : UserControl
    {
        private readonly AegentBusinessAccess _biz;

        public CustomFieldsView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadCaptions();

                // Load saved values from XML (same as constructor in existing app)
                string settingsFileData = UserSession.CustomerKeyData;
                if (!string.IsNullOrWhiteSpace(settingsFileData))
                {
                    string decryptedContent = ClsCommon.GenerateContent(settingsFileData);
                    LoadSettingsFromXml(decryptedContent);
                }

                // Role-based: Save buttons (single source: ClsRoleAccessControl)
                ClsRoleAccessControl.ApplyActionVisibility(btnDeviceSave, "CustomFields", RoleAction.Update);
                ClsRoleAccessControl.ApplyActionVisibility(btnReserveSave, "CustomFields", RoleAction.Update);

                //SetStatus("Ready");
            }
            catch (Exception ex)
            {
                _biz.LogError("CustomFieldsView Load: " + ex.Message);
                //SetStatus("Load error: " + ex.Message);
            }
        }

        // ── Caption loading ───────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "CustomFields");
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "DeviceFields");
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "ReserveFields");

                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "CustomFields", "FormCustomFields", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderCustomFields != null)
                //    lblHeaderCustomFields.Text = header;
            }
            catch (Exception ex) { _biz.LogError("CustomFieldsView.LoadCaptions: " + ex.Message); }
        }

        // ── Load from XML ─────────────────────────────────────────────────────
        // Mirrors: LoadSettingsFromXml → LoadCustomFieldsFromSection → LoadCustomField

        public void LoadSettingsFromXml(string xmlContent)
        {
            try
            {
                var settingsXml = new XmlDocument();
                settingsXml.LoadXml(xmlContent);

                var serverSettingsNode = settingsXml.SelectSingleNode("/AegentCamSettings/ServerDetails");
                if (serverSettingsNode != null)
                    LoadCustomFieldsFromSection(serverSettingsNode);
            }
            catch (Exception ex)
            {
                string alertCaption = string.Empty;
                string alertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "LoadingXML", UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(alertMessage + " " + ex.Message, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadCustomFieldsFromSection(XmlNode settingsNode)
        {
            var customFieldsNode = settingsNode.SelectSingleNode("CustomFields");
            if (customFieldsNode == null) return;

            LoadCustomField(customFieldsNode.SelectSingleNode("ReserveCustomField1"), lblResCustomField1, chkReserveSearch1, txtReserveCustomField1);
            LoadCustomField(customFieldsNode.SelectSingleNode("ReserveCustomField2"), lblResCustomField2, chkReserveSearch2, txtReserveCustomField2);
            LoadCustomField(customFieldsNode.SelectSingleNode("ReserveCustomField3"), lblResCustomField3, chkReserveSearch3, txtReserveCustomField3);
            LoadCustomField(customFieldsNode.SelectSingleNode("DeviceCustomField1"), lblCustomField1,  chkDeviceSearch1,  txtDeviceCustomField1);
            LoadCustomField(customFieldsNode.SelectSingleNode("DeviceCustomField2"), lblCustomField2,  chkDeviceSearch2,  txtDeviceCustomField2);
            LoadCustomField(customFieldsNode.SelectSingleNode("DeviceCustomField3"), lblCustomField3,  chkDeviceSearch3,  txtDeviceCustomField3);
        }

        private void LoadCustomField(XmlNode? customFieldNode,
            CheckBox? enableCheckbox, CheckBox? includeInSearchCheckbox, TextBox? captionTextbox)
        {
            if (customFieldNode == null || enableCheckbox == null || captionTextbox == null) return;

            string nodeName = customFieldNode.Name;

            bool enabled = bool.TryParse(
                customFieldNode.SelectSingleNode($"{nodeName}Enable")?.InnerText, out bool e) && e;

            bool inSearch = bool.TryParse(
                customFieldNode.SelectSingleNode($"{nodeName}IncludeInSearch")?.InnerText, out bool s) && s;

            enableCheckbox.IsChecked = enabled;
            captionTextbox.Text      = customFieldNode.SelectSingleNode($"{nodeName}Caption")?.InnerText ?? string.Empty;

            // Enable/disable dependent controls (same as CheckedChanged handlers)
            captionTextbox.IsEnabled = enabled;
            if (includeInSearchCheckbox != null)
            {
                includeInSearchCheckbox.IsChecked = inSearch;
                includeInSearchCheckbox.IsEnabled  = enabled;
            }
        }

        // ── Validation — checks ALL 6 fields (same as existing ValidateCustomFields) ──

        private bool ValidateCustomFields()
        {
            var fields = new (CheckBox? chk, TextBox? txt, string name)[]
            {
                (lblCustomField1,  txtDeviceCustomField1,  "DeviceCustomField1"),
                (lblCustomField2,  txtDeviceCustomField2,  "DeviceCustomField2"),
                (lblCustomField3,  txtDeviceCustomField3,  "DeviceCustomField3"),
                (lblResCustomField1, txtReserveCustomField1, "CustomField1"),
                (lblResCustomField2, txtReserveCustomField2, "CustomField2"),
                (lblResCustomField3, txtReserveCustomField3, "CustomField3"),
            };

            foreach (var (chk, txt, name) in fields)
            {
                if (chk?.IsChecked == true && string.IsNullOrWhiteSpace(txt?.Text))
                {
                    string alertCaption = string.Empty;
                    string alertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "EmptyCaption", UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(alertMessage + " " + name, alertCaption, MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }
            return true;
        }

        // ── Checkbox toggles ──────────────────────────────────────────────────

        private void chkDeviceCustomField1_CheckedChanged(object sender, RoutedEventArgs e)
        {
            txtDeviceCustomField1.IsEnabled  = lblCustomField1.IsChecked == true;
            chkDeviceSearch1.IsEnabled       = lblCustomField1.IsChecked == true;
            if (lblCustomField1.IsChecked != true) chkDeviceSearch1.IsChecked = false;
        }

        private void chkDeviceCustomField2_CheckedChanged(object sender, RoutedEventArgs e)
        {
            txtDeviceCustomField2.IsEnabled  = lblCustomField2.IsChecked == true;
            chkDeviceSearch2.IsEnabled       = lblCustomField2.IsChecked == true;
            if (lblCustomField2.IsChecked != true) chkDeviceSearch2.IsChecked = false;
        }

        private void chkDeviceCustomField3_CheckedChanged(object sender, RoutedEventArgs e)
        {
            txtDeviceCustomField3.IsEnabled  = lblCustomField3.IsChecked == true;
            chkDeviceSearch3.IsEnabled       = lblCustomField3.IsChecked == true;
            if (lblCustomField3.IsChecked != true) chkDeviceSearch3.IsChecked = false;
        }

        private void chkReserveCustomField1_CheckedChanged(object sender, RoutedEventArgs e)
        {
            txtReserveCustomField1.IsEnabled = lblResCustomField1.IsChecked == true;
            chkReserveSearch1.IsEnabled      = lblResCustomField1.IsChecked == true;
            if (lblResCustomField1.IsChecked != true) chkReserveSearch1.IsChecked = false;
        }

        private void chkReserveCustomField2_CheckedChanged(object sender, RoutedEventArgs e)
        {
            txtReserveCustomField2.IsEnabled = lblResCustomField2.IsChecked == true;
            chkReserveSearch2.IsEnabled      = lblResCustomField2.IsChecked == true;
            if (lblResCustomField2.IsChecked != true) chkReserveSearch2.IsChecked = false;
        }

        private void chkReserveCustomField3_CheckedChanged(object sender, RoutedEventArgs e)
        {
            txtReserveCustomField3.IsEnabled = lblResCustomField3.IsChecked == true;
            chkReserveSearch3.IsEnabled      = lblResCustomField3.IsChecked == true;
            if (lblResCustomField3.IsChecked != true) chkReserveSearch3.IsChecked = false;
        }

        // ── Save / Cancel buttons ─────────────────────────────────────────────

        private void btnDeviceSave_Click(object sender, RoutedEventArgs e)
        {
            // Sequential validation: cannot have Field2/3 without Field1/2
            if (txtDeviceCustomField1.Text == "" && txtDeviceCustomField2.Text != "" && txtDeviceCustomField3.Text != "")
            { ShowAlert("DeviceCaption"); return; }
            if (txtDeviceCustomField2.Text == "" && txtDeviceCustomField3.Text != "")
            { ShowAlert("DeviceCaption"); return; }

            if (ValidateCustomFields())
                SaveCustomFields(false);
        }

        private void btnReserveSave_Click(object sender, RoutedEventArgs e)
        {
            // Sequential validation
            if (txtReserveCustomField1.Text == "" && txtReserveCustomField2.Text != "" && txtReserveCustomField3.Text != "")
            { ShowAlert("ReserveCaption"); return; }
            if (txtReserveCustomField2.Text == "" && txtReserveCustomField3.Text != "")
            { ShowAlert("ReserveCaption"); return; }

            if (ValidateCustomFields())
                SaveCustomFields(true);
        }

        private void btnDeviceCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        private void btnReserveCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        private void ReloadFields()
        {
            string settingsFileData = UserSession.CustomerKeyData;
            if (!string.IsNullOrWhiteSpace(settingsFileData))
            {
                string decryptedContent = ClsCommon.GenerateContent(settingsFileData);
                LoadSettingsFromXml(decryptedContent);
            }
        }

        // ── Core save — saves ALL 6 fields every time (matches existing behavior) ──

        private void SaveCustomFields(bool isReserve)
        {
            try
            {
                string alertCaption = string.Empty;
                string alertMessage = string.Empty;

                string settingsFileData = UserSession.CustomerKeyData;
                if (string.IsNullOrWhiteSpace(settingsFileData))
                {
                    alertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "SaveCustomFields", UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // GenerateContent = decrypt
                string decryptedContent = ClsCommon.GenerateContent(settingsFileData);

                var settingsXml = new XmlDocument();
                settingsXml.LoadXml(decryptedContent);

                var rootElement = settingsXml.DocumentElement ?? settingsXml.CreateElement("AegentCamSettings");
                if (settingsXml.DocumentElement == null)
                    settingsXml.AppendChild(rootElement);

                var serverSettings = rootElement.SelectSingleNode("ServerDetails");
                if (serverSettings is not XmlElement parentNode)
                {
                    alertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "InvalidSettings", UserSession.UserCaptions, ref alertCaption);
                    ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Ensure CustomFields node exists
                var customFieldsNode = parentNode.SelectSingleNode("CustomFields") as XmlElement
                                       ?? settingsXml.CreateElement("CustomFields");
                if (parentNode.SelectSingleNode("CustomFields") == null)
                    parentNode.AppendChild(customFieldsNode);

                // Save ALL 6 fields (both Reserve and Device) — same as existing
                SaveCustomField(settingsXml, customFieldsNode, "ReserveCustomField1", lblResCustomField1, chkReserveSearch1, txtReserveCustomField1);
                SaveCustomField(settingsXml, customFieldsNode, "ReserveCustomField2", lblResCustomField2, chkReserveSearch2, txtReserveCustomField2);
                SaveCustomField(settingsXml, customFieldsNode, "ReserveCustomField3", lblResCustomField3, chkReserveSearch3, txtReserveCustomField3);
                SaveCustomField(settingsXml, customFieldsNode, "DeviceCustomField1", lblCustomField1,  chkDeviceSearch1,  txtDeviceCustomField1);
                SaveCustomField(settingsXml, customFieldsNode, "DeviceCustomField2", lblCustomField2,  chkDeviceSearch2,  txtDeviceCustomField2);
                SaveCustomField(settingsXml, customFieldsNode, "DeviceCustomField3", lblCustomField3,  chkDeviceSearch3,  txtDeviceCustomField3);

                // DeGenerateContent = encrypt
                string updatedContent = ClsCommon.DeGenerateContent(settingsXml.OuterXml);

                var keyDetails = new CustomerSettingsKey
                {
                    CustomerID       = UserSession.CustomerID,
                    CustomerKey      = "",
                    CustomerKeyData  = updatedContent,
                    CustomerLanguage = UserSession.Language
                };

                bool isSaved = _biz.SaveCustomerSettings(keyDetails);
                if (isSaved)
                    UserSession.CustomerKeyData = updatedContent;

                alertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "SettingsUpdated", UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(alertMessage, alertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                string alertCaption = string.Empty;
                string alertMessage = ClsCommon.LoadAlertMessage("CustomFields", 28, "SettingsUpdateError", UserSession.UserCaptions, ref alertCaption);
                ModernAlert.Show(alertMessage + " " + ex.Message, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Saves using child elements — {fieldName}Enable, {fieldName}IncludeInSearch, {fieldName}Caption
        private void SaveCustomField(XmlDocument settingsXml, XmlNode customFieldsNode, string fieldName,
            CheckBox? enableCheckbox, CheckBox? includeInSearchCheckbox, TextBox? captionTextbox)
        {
            var fieldNode = customFieldsNode.SelectSingleNode(fieldName) as XmlElement
                            ?? settingsXml.CreateElement(fieldName);
            if (customFieldsNode.SelectSingleNode(fieldName) == null)
                customFieldsNode.AppendChild(fieldNode);

            SetXmlElementValue(settingsXml, fieldNode, fieldName + "Enable",          (enableCheckbox?.IsChecked == true).ToString());
            SetXmlElementValue(settingsXml, fieldNode, fieldName + "IncludeInSearch", (includeInSearchCheckbox?.IsChecked == true).ToString());
            SetXmlElementValue(settingsXml, fieldNode, fieldName + "Caption",         captionTextbox?.Text ?? string.Empty);
        }

        private static void SetXmlElementValue(XmlDocument doc, XmlNode parent, string elementName, string value)
        {
            var element = parent.SelectSingleNode(elementName) as XmlElement ?? doc.CreateElement(elementName);
            element.InnerText = value;
            if (parent.SelectSingleNode(elementName) == null)
                parent.AppendChild(element);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private void ShowAlert(string key, MessageBoxImage icon = MessageBoxImage.Warning)
        {
            string cap = string.Empty;
            string msg = ClsCommon.LoadAlertMessage("CustomFields", 28, key, UserSession.UserCaptions, ref cap);
            ModernAlert.Show(msg, cap, MessageBoxButton.OK, icon);
        }

        private void SetStatus(string msg) { if (lblStatus != null) lblStatus.Text = msg; }
    }
}
