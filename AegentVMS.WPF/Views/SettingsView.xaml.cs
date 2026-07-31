using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Xml;
using AegentCommonLibrary;
using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;

namespace AegentVMS.WPF.Views
{
    public partial class SettingsView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private short _dbModelType;
        private short _serverType;

        // ── ComboBox item wrapper ─────────────────────────────────────────────────
        private class ComboItem
        {
            public int    Id   { get; set; }
            public string Name { get; set; } = string.Empty;
            public override string ToString() => Name;
        }

        public SettingsView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  LOADED  —  mirrors Settings_Load in WinForms
        // ═════════════════════════════════════════════════════════════════════════
        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Map numeric codes → display strings (same as WinForms)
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

                _dbModelType = Convert.ToInt16(ConfigurationManager.AppSettings["DBModelType"]);
                _serverType  = Convert.ToInt16(ConfigurationManager.AppSettings["ServerType"]);

                txtDBModelType.Text = dbModelTypes.ContainsKey(_dbModelType) ? dbModelTypes[_dbModelType] : "Unknown";
                txtServerType.Text  = serverTypes.ContainsKey(_serverType)   ? serverTypes[_serverType]   : "Unknown";

                // Initial state: all conditional panels hidden (mirrors WinForms pnlDB.Visible = false etc.)
                pnl_LocalConfig.Visibility   = Visibility.Collapsed;
                pnl_FileConfig.Visibility    = Visibility.Collapsed;
                pnl_BackupSetting.Visibility = Visibility.Collapsed;
                pnlDriveLabel.Visibility     = Visibility.Collapsed;
                pnlStaging.Visibility        = Visibility.Collapsed;

                // API section: hidden initially, shown below after server type check
                pnlAPIConfig.Visibility        = Visibility.Collapsed;
                pnlAPIConfigDivider.Visibility = Visibility.Collapsed;

                // ── Load server details (CustomerKey, Devices, Users, Expiry, API) ──
                // mirrors: LoadServerDetailsFromXml (from UserSession.Data1)
                string serverData = UserSession.Data1;
                if (!string.IsNullOrWhiteSpace(serverData))
                {
                    string decrypted = DecryptContent(serverData);
                    if (!string.IsNullOrWhiteSpace(decrypted))
                        LoadServerDetailsFromXml(decrypted);
                }

                // ── Load settings XML (GridPageSize, RootFolder, FileConfig) ──
                // mirrors: LoadSettingsFromXml + AdjustFormHeight + DisableServerDetails
                string settingsData = UserSession.CustomerKeyData;
                if (!string.IsNullOrWhiteSpace(settingsData))
                {
                    string decrypted = DecryptContent(settingsData);
                    if (!string.IsNullOrWhiteSpace(decrypted))
                        LoadSettingsFromXml(decrypted);
                }

                // Always show panels and disable read-only fields,
                // regardless of whether CustomerKeyData exists.
                // mirrors WinForms: AdjustFormHeight always runs after load
                AdjustLayout();
                DisableServerDetails();

                // ── Language combo ────────────────────────────────────────────────
                try
                {
                    string langCategory = AegentConstants.LanguageType;
                    var entries = _biz.GetDictionaryEntryByCategory(langCategory);
                    if (entries != null)
                    {
                        var items = entries.Select(en => new ComboItem
                        {
                            Id   = en.DictionaryEntryID,
                            Name = en.DictionaryEntryName ?? string.Empty
                        }).ToList();

                        cbLanguage.ItemsSource   = items;
                        cbLanguage.SelectedIndex = 0;

                        var captions = UserSession.UserCaptions;
                        if (captions != null && captions.Rows.Count > 0)
                        {
                            if (int.TryParse(captions.Rows[0]["captionlanguage"].ToString(), out int captionLang))
                            {
                                var match = items.FirstOrDefault(i => i.Id == captionLang);
                                if (match != null) cbLanguage.SelectedItem = match;
                            }
                        }
                    }
                    else
                    {
                        cbLanguage.ItemsSource = null;
                    }
                }
                catch (Exception ex)
                {
                    _biz.LogError("SettingsView – language load: " + ex.Message);
                }

                // ── Role-based: Submit button (single source: ClsRoleAccessControl) ─
                ClsRoleAccessControl.ApplyActionVisibility(btnSubmit, "Settings", RoleAction.Update);

                // ── API config visibility ─────────────────────────────────────────
                // mirrors: if (UserSession.isLocalServer) { hide API } else { show API }
                if (!UserSession.isLocalServer)
                {
                    pnlAPIConfig.Visibility        = Visibility.Visible;
                    pnlAPIConfigDivider.Visibility = Visibility.Visible;
                }

                // ── Caption loading from database ─────────────────────────────────
                LoadCaptions();

                //SetStatus("Ready");
            }
            catch (Exception ex)
            {
                _biz.LogError("SettingsView_Loaded: " + ex.Message);
                //SetStatus("Load error: " + ex.Message);
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  CAPTION LOADING  —  mirrors ClsCommon.LoadCaption + LoadFormHeaderValue
        // ═════════════════════════════════════════════════════════════════════════
        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "Settings");

                //string header = ClsCommon.LoadFormHeaderValueWPF(
                //    "Settings", "FormSettings", UserSession.UserCaptions);
                //if (!string.IsNullOrWhiteSpace(header) && lblHeaderSettings != null)
                //    lblHeaderSettings.Text = header;
            }
            catch (Exception ex)
            {
                _biz.LogError("SettingsView LoadCaptions: " + ex.Message);
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  ADJUST LAYOUT  —  mirrors AdjustFormHeight in WinForms
        //  Shows pnl_LocalConfig (Root Folder) and pnl_FileConfig (File/API config)
        //  for ALL server types. Staging Days only for Hybrid (ServerType == 23).
        // ═════════════════════════════════════════════════════════════════════════
        private void AdjustLayout()
        {
            try
            {
                // Show Root Folder Configuration (all server types)
                pnl_LocalConfig.Visibility = Visibility.Visible;

                // Show File Configuration (all server types)
                pnl_FileConfig.Visibility = Visibility.Visible;

                // pnl_VideoConfig and pnl_BackupSetting always hidden (same as WinForms)
                pnl_BackupSetting.Visibility = Visibility.Collapsed;

                // Staging Days: Hybrid only
                // mirrors: if (ServerType == 23) { lblStaging.Visible = true; txtStagingDays.Visible = true; }
                pnlStaging.Visibility = (_serverType == 23) ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                _biz.LogError("AdjustLayout: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("Settings", 28, "AdjustFormHeight",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Layout adjustment error: " + ex.Message;
                if (string.IsNullOrWhiteSpace(cap)) cap = "Error";
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  DISABLE SERVER DETAILS  —  mirrors DisableServerDetails in WinForms
        //  Makes server-side / read-only fields non-editable.
        //  NOTE: txtFolderPath, txtRootDocPath, txtRootNetworkUsername,
        //        txtRootNetworkPassword remain EDITABLE (same as WinForms).
        // ═════════════════════════════════════════════════════════════════════════
        private void DisableServerDetails()
        {
            txtServerType.IsReadOnly           = true;
            txtDBModelType.IsReadOnly          = true;
            txtCustomerKey.IsReadOnly          = true;
            txtNoofDevices.IsReadOnly          = true;
            txtNoofUsers.IsReadOnly            = true;
            txtApiUrl.IsReadOnly               = true;
            txtAPIKeyword.IsReadOnly           = true;
            txtLocalPathServer.IsReadOnly      = true;
            txtDaysToKeepFileServer.IsReadOnly = true;
            txtURL.IsReadOnly                  = true;
            txtUsername.IsReadOnly             = true;
            txtPassword.IsReadOnly             = true;
            txtPortNo.IsReadOnly               = true;
            txtStagingDays.IsReadOnly          = true;
            chkDeleteAfterCopy.IsEnabled       = false;
            dtpKeyDate.IsEnabled               = false;
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  DECRYPT  —  mirrors GenerateContent in WinForms
        // ═════════════════════════════════════════════════════════════════════════
        private string DecryptContent(string value)
        {
            try   { return ClsAegentCommon.GenerateLogo(value, 2); }
            catch { return string.Empty; }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  LOAD SETTINGS FROM XML  —  mirrors LoadSettingsFromXml in WinForms
        //  Source: /AegentCamSettings XML (UserSession.CustomerKeyData)
        // ═════════════════════════════════════════════════════════════════════════
        private void LoadSettingsFromXml(string xmlContent)
        {
            try
            {
                var doc = new XmlDocument();
                doc.LoadXml(xmlContent);

                // ServerDetails → GridPageSize, SubGridPageSize
                var serverNode = doc.SelectSingleNode("/AegentCamSettings/ServerDetails");
                if (serverNode != null)
                {
                    txtGridPageSize.Text    = serverNode.SelectSingleNode("GridPageSize")?.InnerText    ?? string.Empty;
                    txtSubGridPageSize.Text = serverNode.SelectSingleNode("SubGridPageSize")?.InnerText ?? string.Empty;
                }

                // RootFolderSettings → folder paths, network creds, drive label
                var rfsNode = doc.SelectSingleNode("/AegentCamSettings/RootFolderSettings");
                if (rfsNode != null)
                {
                    string useDriveLabel = rfsNode.SelectSingleNode("UseDriveLabel")?.InnerText ?? string.Empty;
                    chkDriveLabel.IsChecked = useDriveLabel == "true";

                    txtDriveLabel.Text                  = rfsNode.SelectSingleNode("DriveLabelName")?.InnerText  ?? string.Empty;
                    txtFolderPath.Text                  = rfsNode.SelectSingleNode("RootFolderPath")?.InnerText  ?? string.Empty;
                    txtRootDocPath.Text                 = rfsNode.SelectSingleNode("DocPath")?.InnerText         ?? string.Empty;
                    txtRootNetworkUsername.Text         = rfsNode.SelectSingleNode("NetworkUserName")?.InnerText ?? string.Empty;
                    txtRootNetworkPassword.Password     = rfsNode.SelectSingleNode("NetworkPassword")?.InnerText ?? string.Empty;
                }

                // AlternateBackupSettings
                var backupNode = doc.SelectSingleNode("/AegentCamSettings/AlternateBackupSettings");
                if (backupNode != null)
                {
                    txtURL.Text      = backupNode.SelectSingleNode("URL")?.InnerText      ?? string.Empty;
                    txtUsername.Text = backupNode.SelectSingleNode("UserName")?.InnerText ?? string.Empty;
                    txtPassword.Text = backupNode.SelectSingleNode("Password")?.InnerText ?? string.Empty;
                    txtPortNo.Text   = backupNode.SelectSingleNode("PortNo")?.InnerText   ?? string.Empty;
                }

                // FileConfigurationSettings → DeleteAfterCopy, StagingDays, FaceRedact
                var fileNode = doc.SelectSingleNode("/AegentCamSettings/FileConfigurationSettings");
                if (fileNode != null)
                {
                    string delVal = fileNode.SelectSingleNode("DeleteAfterCopy")?.InnerText ?? string.Empty;
                    chkDeleteAfterCopy.IsChecked = delVal == "true";
                    txtStagingDays.Text          = fileNode.SelectSingleNode("StagingDays")?.InnerText ?? string.Empty;

                    string faceRedactVal = fileNode.SelectSingleNode("FaceRedact")?.InnerText ?? string.Empty;
                    chkEnableFaceRedaction.IsChecked = faceRedactVal == "true";
                }

                // Show Drive Label panel if checked
                pnlDriveLabel.Visibility = (chkDriveLabel.IsChecked == true)
                    ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadSettingsFromXml: " + ex.Message);
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  LOAD SERVER DETAILS FROM XML  —  mirrors LoadServerDetailsFromXml
        //  Source: /AegentVMS XML (UserSession.Data1)
        // ═════════════════════════════════════════════════════════════════════════
        private void LoadServerDetailsFromXml(string xmlContent)
        {
            try
            {
                var doc = new XmlDocument();
                doc.LoadXml(xmlContent);

                var node = doc.SelectSingleNode("/AegentVMS/ServerDetails");
                if (node != null)
                {
                    txtCustomerKey.Text = node.SelectSingleNode("CustomerKey")?.InnerText  ?? string.Empty;
                    txtNoofDevices.Text = node.SelectSingleNode("NoofDevices")?.InnerText  ?? string.Empty;
                    txtNoofUsers.Text   = node.SelectSingleNode("NoofUsers")?.InnerText    ?? string.Empty;
                    txtAPIKeyword.Text  = node.SelectSingleNode("APIKey")?.InnerText       ?? string.Empty;
                    txtApiUrl.Text      = node.SelectSingleNode("APIURL")?.InnerText       ?? string.Empty;

                    string expiryStr = node.SelectSingleNode("KeyExpiryDate")?.InnerText?.Trim() ?? string.Empty;
                    if (DateTime.TryParse(expiryStr, out DateTime expiry))
                        dtpKeyDate.SelectedDate = expiry;
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadServerDetailsFromXml: " + ex.Message);
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  VALIDATE SETTINGS  —  mirrors ValidateSettings in WinForms
        // ═════════════════════════════════════════════════════════════════════════
        private bool ValidateSettings()
        {
            try
            {
                if (_serverType == 21) // Local
                {
                    // Grid page sizes required
                    if (string.IsNullOrWhiteSpace(txtGridPageSize.Text) ||
                        string.IsNullOrWhiteSpace(txtSubGridPageSize.Text))
                    {
                        string cap = string.Empty;
                        string msg = ClsCommon.LoadAlertMessage("Settings", 28, "ServerDetailsAlert",
                            UserSession.UserCaptions, ref cap);
                        ShowWarn(msg, cap);
                        return false;
                    }

                    // Root folder paths required
                    if (string.IsNullOrWhiteSpace(txtFolderPath.Text) ||
                        string.IsNullOrWhiteSpace(txtRootDocPath.Text))
                    {
                        string cap = string.Empty;
                        string msg = ClsCommon.LoadAlertMessage("Settings", 28, "RootFolderSettingsAlert",
                            UserSession.UserCaptions, ref cap);
                        ShowWarn(msg, cap);
                        return false;
                    }

                    // Password required when username provided
                    if (!string.IsNullOrWhiteSpace(txtRootNetworkUsername.Text) &&
                        string.IsNullOrWhiteSpace(txtRootNetworkPassword.Password))
                    {
                        string cap = string.Empty;
                        string msg = ClsCommon.LoadAlertMessage("Settings", 28, "RootPasswordMissingAlert",
                            UserSession.UserCaptions, ref cap);
                        ShowWarn(msg, cap);
                        return false;
                    }

                    // Drive label name required when checkbox checked
                    if (chkDriveLabel.IsChecked == true &&
                        string.IsNullOrWhiteSpace(txtDriveLabel.Text))
                    {
                        string cap = string.Empty;
                        string msg = ClsCommon.LoadAlertMessage("Settings", 28, "ValidDriveLabelName",
                            UserSession.UserCaptions, ref cap);
                        ShowWarn(msg, cap);
                        return false;
                    }
                }
                else if (_serverType == 22 || _serverType == 23) // Remote / Hybrid
                {
                    // API URL and Keyword required
                    if (string.IsNullOrWhiteSpace(txtApiUrl.Text) ||
                        string.IsNullOrWhiteSpace(txtAPIKeyword.Text))
                    {
                        string cap = string.Empty;
                        string msg = ClsCommon.LoadAlertMessage("Settings", 28, "ConfigFieldsAlert",
                            UserSession.UserCaptions, ref cap);
                        ShowWarn(msg, cap);
                        return false;
                    }

                    // Validate API URL format
                    if (!string.IsNullOrEmpty(txtApiUrl.Text))
                    {
                        try { var _ = new Uri(txtApiUrl.Text); }
                        catch
                        {
                            ShowWarn("API URL is not a valid URL.", string.Empty);
                            return false;
                        }
                    }

                    // Staging days required for Hybrid
                    if (_serverType == 23 && string.IsNullOrWhiteSpace(txtStagingDays.Text))
                    {
                        string cap = string.Empty;
                        string msg = ClsCommon.LoadAlertMessage("Settings", 28, "StagingDaysAlert",
                            UserSession.UserCaptions, ref cap);
                        ShowWarn(msg, cap);
                        return false;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                _biz.LogError("ValidateSettings: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("Settings", 28, "ExceptionAlert",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Validation error: " + ex.Message;
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  BUILD SETTINGS XML  —  mirrors SaveSettings in WinForms
        //  Saves: GridPageSize, SubGridPageSize, RootFolderSettings,
        //         FileConfigurationSettings (DeleteAfterCopy, StagingDays)
        // ═════════════════════════════════════════════════════════════════════════
        private string BuildSettingsXml()
        {
            try
            {
                string settingsData = UserSession.CustomerKeyData;
                string decrypted    = ClsCommon.GenerateContent(settingsData);

                var doc = new XmlDocument();
                doc.LoadXml(decrypted);

                var root = doc.DocumentElement ?? doc.CreateElement("AegentCamSettings");
                if (doc.DocumentElement == null) doc.AppendChild(root);

                // ── ServerDetails → GridPageSize, SubGridPageSize ──────────────────
                var serverNode = root.SelectSingleNode("ServerDetails") as XmlElement;
                if (serverNode == null)
                {
                    ModernAlert.Show("Invalid settings: ServerDetails node missing.", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return string.Empty;
                }
                SetXml(doc, serverNode, "GridPageSize",    txtGridPageSize.Text    ?? string.Empty);
                SetXml(doc, serverNode, "SubGridPageSize", txtSubGridPageSize.Text ?? string.Empty);

                // ── RootFolderSettings ────────────────────────────────────────────
                var rfsNode = root.SelectSingleNode("RootFolderSettings") as XmlElement
                              ?? doc.CreateElement("RootFolderSettings");
                if (root.SelectSingleNode("RootFolderSettings") == null)
                    root.AppendChild(rfsNode);

                SetXml(doc, rfsNode, "UseDriveLabel",   chkDriveLabel.IsChecked == true ? "true" : "false");
                SetXml(doc, rfsNode, "DriveLabelName",  txtDriveLabel.Text ?? string.Empty);
                SetXml(doc, rfsNode, "RootFolderPath",  txtFolderPath.Text ?? string.Empty);
                SetXml(doc, rfsNode, "DocPath",         txtRootDocPath.Text ?? string.Empty);

                if (!string.IsNullOrEmpty(txtRootNetworkUsername.Text))
                {
                    SetXml(doc, rfsNode, "NetworkUserName", txtRootNetworkUsername.Text);
                    SetXml(doc, rfsNode, "NetworkPassword", txtRootNetworkPassword.Password ?? string.Empty);
                }
                else
                {
                    SetXml(doc, rfsNode, "NetworkUserName", string.Empty);
                    SetXml(doc, rfsNode, "NetworkPassword", string.Empty);
                }

                // ── FileConfigurationSettings → DeleteAfterCopy, StagingDays ──────
                var fileNode = root.SelectSingleNode("FileConfigurationSettings") as XmlElement
                               ?? doc.CreateElement("FileConfigurationSettings");
                if (root.SelectSingleNode("FileConfigurationSettings") == null)
                    root.AppendChild(fileNode);

                SetXml(doc, fileNode, "DeleteAfterCopy",
                    chkDeleteAfterCopy.IsChecked == true ? "true" : "false");
                SetXml(doc, fileNode, "StagingDays", txtStagingDays.Text ?? string.Empty);

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                _biz.LogError("BuildSettingsXml: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "SaveSettings",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error building settings XML: " + ex.Message;
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
                return string.Empty;
            }
        }

        // ── XML helper — create/update a named child element ──────────────────────
        private static void SetXml(XmlDocument doc, XmlNode parent, string name, string value)
        {
            var el = parent.SelectSingleNode(name) as XmlElement ?? doc.CreateElement(name);
            el.InnerText = value;
            if (parent.SelectSingleNode(name) == null) parent.AppendChild(el);
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  SUBMIT BUTTON  —  mirrors btnSubmit_Click in WinForms
        //  Validate → Build XML → Encrypt → SaveCustomerSettings → show result
        // ═════════════════════════════════════════════════════════════════════════
        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateSettings()) return;

                string xml = BuildSettingsXml();
                if (string.IsNullOrWhiteSpace(xml)) return;

                string encrypted = ClsCommon.DeGenerateContent(xml);

                int languageVal = 0;
                if (cbLanguage.SelectedItem is ComboItem ci) languageVal = ci.Id;

                var keyDetails = new CustomerSettingsKey
                {
                    CustomerID       = UserSession.CustomerID,
                    CustomerKey      = string.Empty,
                    CustomerKeyData  = encrypted,
                    CustomerLanguage = languageVal,
                    Data1 = string.Empty,
                    Data2 = string.Empty,
                    Data3 = string.Empty,
                    Data4 = string.Empty,
                    Data5 = string.Empty
                };

                bool saved = _biz.SaveCustomerSettings(keyDetails);

                if (saved)
                {
                    // Update session so the reloaded app sees the new data
                    UserSession.CustomerKeyData = encrypted;
                    //SetStatus("Settings saved.");

                    string savedCap = string.Empty;
                    string savedMsg = ClsCommon.LoadAlertMessage("Settings", 28, "SettingsSaved",
                        UserSession.UserCaptions, ref savedCap);
                    if (string.IsNullOrWhiteSpace(savedMsg)) savedMsg = "Settings saved successfully.";
                    if (string.IsNullOrWhiteSpace(savedCap)) savedCap = "Information";
                    ModernAlert.Show(savedMsg, savedCap, MessageBoxButton.OK, MessageBoxImage.Information);

                    // mirrors WinForms: close HomeForm, show Login
                    var mainWindow = Window.GetWindow(this);
                    var login = new AegentVMS.WPF.Windows.LoginWindow();
                    Application.Current.MainWindow = login;
                    login.Show();
                    mainWindow?.Close();
                }
                else
                {
                    //SetStatus("Failed to save settings.");
                    string failCap = string.Empty;
                    string failMsg = ClsCommon.LoadAlertMessage("Settings", 28, "SettingsFailed",
                        UserSession.UserCaptions, ref failCap);
                    if (string.IsNullOrWhiteSpace(failMsg)) failMsg = "Failed to save settings.";
                    ModernAlert.Show(failMsg, failCap, MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("Settings Submit: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("Settings", 28, "ValidateSettings",
                    UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error saving settings: " + ex.Message;
                ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Error);
                //SetStatus("Error: " + ex.Message);
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  CANCEL BUTTON  —  mirrors btnCancel_Click in WinForms (reload/revert)
        //  WinForms hides the form; WPF reloads settings from session to revert.
        // ═════════════════════════════════════════════════════════════════════════
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            (System.Windows.Window.GetWindow(this) as AegentVMS.WPF.Windows.MainWindow)?.ShowHome();
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  DRIVE LABEL CHECKBOX  —  mirrors chkDriveLabel_CheckedChanged in WinForms
        //  Shows/hides the Drive Label Name field.
        // ═════════════════════════════════════════════════════════════════════════
        private void chkDriveLabel_CheckedChanged(object sender, RoutedEventArgs e)
        {
            bool on = chkDriveLabel?.IsChecked == true;
            if (pnlDriveLabel != null)
            {
                pnlDriveLabel.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
                if (!on && txtDriveLabel != null)
                    txtDriveLabel.Text = string.Empty;   // clear when unchecked (mirrors WinForms)
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  NUMERIC ONLY INPUT  —  mirrors NumericKeyPress in WinForms
        //  Prevents non-digit input in Grid Page Size and Sub-Grid Page Size.
        // ═════════════════════════════════════════════════════════════════════════
        private void NumericOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        // ── Helpers ───────────────────────────────────────────────────────────────
        private void SetStatus(string msg)
        {
            if (lblStatus != null) lblStatus.Text = msg;
        }

        private static void ShowWarn(string msg, string caption)
        {
            if (string.IsNullOrWhiteSpace(caption)) caption = "Validation";
            ModernAlert.Show(msg, caption, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
