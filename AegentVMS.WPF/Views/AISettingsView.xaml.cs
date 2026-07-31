using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Xml;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using UserSession = AegentDataLibrary.DataModels.UserSession;

namespace AegentVMS.WPF.Views
{
    public partial class AISettingsView : UserControl
    {
        // ── ComboItem helper — no DisplayMemberPath needed ──────────────────────
        private class ComboItem
        {
            public int    Id   { get; set; }
            public string Name { get; set; } = "";
            public override string ToString() => Name;
        }

        private readonly AegentBusinessAccess _biz;

        public AISettingsView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);
        }

        // ── Startup ────────────────────────────────────────────────────────────

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadAIObjectTypes();
                LoadAISettingsFromXml();
                //SetStatus("Ready");
                LoadCaptions();

                // Role-based action visibility (single source: ClsRoleAccessControl).
                // Previously this screen had no gate at all — Save persists AI detection
                // settings, so it follows Update.
                ClsRoleAccessControl.ApplyActionVisibility(btnPopupSave, "AISettings", RoleAction.Update);
            }
            catch (Exception ex)
            {
                string alertCaption = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("AISettings", 28, "Error",
                                 UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Load error: " + ex.Message;
                _biz.LogError("AISettingsView Loaded: " + ex.Message);
                SetStatus(msg);
            }
        }

        // ── Caption loading ────────────────────────────────────────────────────

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                // CaptionType=27 — all label TextBlocks found by x:Name
                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "AISettings");

                // CaptionType=39 — page title
                string header = ClsCommon.LoadFormHeaderValueWPF(
                    "AISettings", "AISettings", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(header) && lblHeader != null)
                    lblHeader.Text = header;
            }
            catch (Exception ex)
            {
                _biz.LogError("AISettingsView.LoadCaptions: " + ex.Message);
            }
        }

        // ── Data loading ─────────────────────────────────────────────────────────

        private void LoadAIObjectTypes()
        {
            try
            {
                if (lstAIObjects == null) return;
                lstAIObjects.Items.Clear();

                var entries = _biz.GetDictionaryEntryByCategory(AegentConstants.AIObjectType);
                if (entries != null)
                {
                    foreach (var entry in entries.OrderBy(x => x.DictionaryEntrySort))
                        lstAIObjects.Items.Add(entry.DictionaryEntryName ?? "");
                }

                lstAIObjects.IsEnabled = chkEnableAI?.IsChecked == true;
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadAIObjectTypes: " + ex.Message);
                string alertCaption = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("AISettings", 28, "Error",
                                 UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error loading AI object types: " + ex.Message;
                if (string.IsNullOrWhiteSpace(alertCaption)) alertCaption = "Error";
                ModernAlert.Show(msg, alertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadAISettingsFromXml()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(UserSession.CustomerKeyData)) return;

                string decrypted = ClsCommon.GenerateContent(UserSession.CustomerKeyData);
                if (string.IsNullOrWhiteSpace(decrypted)) return;

                var doc = new XmlDocument();
                doc.LoadXml(decrypted);

                var aiNode = doc.SelectSingleNode("/AegentCamSettings/AISettings");
                if (aiNode == null) return;

                bool enable = bool.TryParse(aiNode.SelectSingleNode("Enable")?.InnerText, out bool en) && en;

                if (chkEnableAI != null)  chkEnableAI.IsChecked  = enable;
                if (lstAIObjects != null) lstAIObjects.IsEnabled  = enable;

                var selected = aiNode.SelectNodes("SearchObjects/SearchObject")
                    ?.Cast<XmlNode>()
                    .Select(x => x.InnerText)
                    .ToList() ?? new List<string>();

                if (lstAIObjects != null)
                {
                    lstAIObjects.SelectedItems.Clear();
                    foreach (var item in lstAIObjects.Items)
                    {
                        if (item is string name && selected.Contains(name))
                            lstAIObjects.SelectedItems.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadAISettingsFromXml: " + ex.Message);
                //SetStatus("Error loading XML settings: " + ex.Message);
            }
        }

        // ── UI Events ────────────────────────────────────────────────────────────

        private void chkEnableAI_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (lstAIObjects == null) return;
            lstAIObjects.IsEnabled = chkEnableAI?.IsChecked == true;
        }

        //private void btnPopupCancel_Click(object sender, RoutedEventArgs e)
        //{
        //    try
        //    {
        //        // Reload from persisted XML to discard any uncommitted changes
        //        LoadAISettingsFromXml();
        //        SetStatus("Changes discarded.");
        //    }
        //    catch (Exception ex)
        //    {
        //        _biz.LogError("btnPopupCancel_Click: " + ex.Message);
        //        SetStatus("Cancel error: " + ex.Message);
        //    }
        //}

        private void btnPopupSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Role gate re-checked here too, not just the button's visibility.
                if (!ClsRoleAccessControl.CanUpdate("AISettings")) return;

                if (string.IsNullOrWhiteSpace(UserSession.CustomerKeyData))
                {
                    //SetStatus("No customer key data available.");
                    return;
                }

                string decrypted = ClsCommon.GenerateContent(UserSession.CustomerKeyData);
                if (string.IsNullOrWhiteSpace(decrypted)) return;

                var doc  = new XmlDocument();
                doc.LoadXml(decrypted);

                var root = doc.DocumentElement ?? doc.CreateElement("AegentCamSettings");
                if (doc.DocumentElement == null) doc.AppendChild(root);

                var aiNode = root.SelectSingleNode("AISettings") as XmlElement
                             ?? doc.CreateElement("AISettings");
                if (root.SelectSingleNode("AISettings") == null)
                    root.AppendChild(aiNode);

                SetXmlElement(doc, aiNode, "Enable",
                    chkEnableAI?.IsChecked == true ? "true" : "false");

                // Rebuild SearchObjects
                var soNode = aiNode.SelectSingleNode("SearchObjects") as XmlElement
                             ?? doc.CreateElement("SearchObjects");
                soNode.RemoveAll();

                if (lstAIObjects != null)
                {
                    foreach (var item in lstAIObjects.SelectedItems)
                    {
                        var el = doc.CreateElement("SearchObject");
                        el.InnerText = item?.ToString() ?? "";
                        soNode.AppendChild(el);
                    }
                }

                if (aiNode.SelectSingleNode("SearchObjects") == null)
                    aiNode.AppendChild(soNode);

                string encrypted = ClsCommon.DeGenerateContent(doc.OuterXml);

                var keyDetails = new CustomerSettingsKey
                {
                    CustomerID       = UserSession.CustomerID,
                    CustomerKeyData  = encrypted,
                    CustomerLanguage = UserSession.Language
                };

                bool saved = _biz.SaveCustomerSettings(keyDetails);
                if (saved)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("AISettings", 28, "AISettingSave",
                                     UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "AI settings saved successfully.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Success";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("AISettings", 28, "AISettingFailed",
                                     UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Failed to save AI settings.";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("AISettings Save: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("AISettings", 28, "Error",
                                 UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error: " + ex.Message;
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnPopupCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        private void ClearForm()
        {
            if (lstAIObjects != null) lstAIObjects.SelectedItems.Clear();
            if (chkEnableAI    != null) chkEnableAI.IsChecked = false;
        }
        private void SetStatus(string msg) { if (lblStatus != null) lblStatus.Text = msg; }

        private static void SetXmlElement(System.Xml.XmlDocument doc, System.Xml.XmlElement parent,
            string tagName, string value)
        {
            var node = parent.SelectSingleNode(tagName) as System.Xml.XmlElement
                       ?? doc.CreateElement(tagName);
            node.InnerText = value;
            if (node.ParentNode == null) parent.AppendChild(node);
        }
    }
}
