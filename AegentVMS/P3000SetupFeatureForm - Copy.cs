using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.Properties;
using ComponentFactory.Krypton.Toolkit;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Drawing;
using System.Linq;
using System.Runtime.Remoting.Channels;
using System.Security.Policy;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace AegentVMS
{
    public partial class P3000SetupFeatureFormbak : Form
    {
        public int DeviceTypeID { get; set; }
        public DataTable dtCameraList { get; set; }

        public int CameraCount { get; set; }

        public XmlDocument xmlSettingsDocument { get; set; }
        public P3000SetupFeatureFormbak()
        {
            InitializeComponent();
            // Attach event here
            RescomboBox.SelectedIndexChanged += (s, e) =>
            {
                UpdateFPSSettings(false);
            };
            //this.StartPosition = FormStartPosition.CenterParent;
            this.Size = new Size(Screen.PrimaryScreen.WorkingArea.Width - 200,
                                 Screen.PrimaryScreen.WorkingArea.Height - 300);
            this.AutoScroll = true;
        }

        private void P3000SetupFeatureForm_Load(object sender, EventArgs e)
        {
            try
            {
                DeviceTypeID = 13;
                LoadSettings();
                LoadDefaultSettings();
            }
            catch (Exception)
            {

                throw;
            }
            //LoadFeaturesData();
        }

        private void LoadSettings()
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                Customer objCustomer = new Customer();
                DataTable dtSettings = commonService.GetCameraSettings(DeviceTypeID);
                if (dtSettings != null)
                {
                    if (dtSettings.Rows.Count > 0)
                    {

                        BindComboBoxByCategory(dtSettings, "RES", RescomboBox);
                        BindComboBoxByCategory(dtSettings, "FPS", FPScomboBox);
                        BindComboBoxByCategory(dtSettings, "BPS", BPScomboBox);
                        BindComboBoxByCategory(dtSettings, "MODE", ModecomboBox);
                        BindComboBoxByCategory(dtSettings, "INTVL", IntervalcomboBox);
                        BindComboBoxByCategory(dtSettings, "PRTIME", PRTimecomboBox);
                        BindComboBoxByCategory(dtSettings, "VOLUME", VolumecomboBox);
                        DataView dvChannelFiltered = new DataView(dtSettings);
                        dvChannelFiltered.RowFilter = "category = 'CHANNELROLE'";
                        DataTable dtChannelFiltered = dvChannelFiltered.ToTable();
                        DataRow newChannelRow = dtChannelFiltered.NewRow();
                        newChannelRow["dictionaryentryid"] = DBNull.Value;
                        newChannelRow["dictionaryentryname"] = "--SELECT--";
                        newChannelRow["category"] = DBNull.Value;
                        dtChannelFiltered.Rows.InsertAt(newChannelRow, 0);

                        BindComboBoxByCategory(dtSettings, "LANGUAGE", LanguagecomboBox);
                        BindComboBoxByCategory(dtSettings, "TIMEZONE", TimeZonecomboBox);
                        BindComboBoxByCategory(dtSettings, "USZONE", ZonecomboBox);


                    }
                }

            }
            catch (Exception)
            {

                throw;
            }
        }

        private void BindComboBoxByCategory(DataTable dtSettings, string category, KryptonComboBox comboBox)
        {
            try
            {
                DataView dvFiltered = new DataView(dtSettings);
                dvFiltered.RowFilter = $"category = '{category}'";
                DataTable dtFiltered = dvFiltered.ToTable();
                // Insert the "--SELECT--" row at the top
                DataRow newRow = dtFiltered.NewRow();
                newRow["dictionaryentryid"] = DBNull.Value;
                newRow["dictionaryentryname"] = "--SELECT--";
                newRow["category"] = DBNull.Value;
                dtFiltered.Rows.InsertAt(newRow, 0);

                comboBox.Items.Clear();
                comboBox.DataSource = dtFiltered;
                comboBox.DisplayMember = "dictionaryentryname";
                comboBox.ValueMember = "dictionaryentryid";
                comboBox.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                throw ex;
            }

        }

        private void LoadDefaultSettings()
        {
            try
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                DataTable dtSettings = commonService.GetDeviceDefaultSettings(UserSession.CustomerID, DeviceTypeID);
                if (dtSettings != null)
                {
                    if (dtSettings.Rows.Count > 0)
                    {
                        string defaultdata = Convert.ToString(dtSettings.Rows[0]["devicedata"]);
                        if (defaultdata != null)
                        {
                            if (!string.IsNullOrEmpty(defaultdata))
                            {
                                XmlDocument objxmlDoc = new XmlDocument();
                                objxmlDoc.LoadXml(defaultdata);
                                xmlSettingsDocument = objxmlDoc;

                                var videoDetailsNode = objxmlDoc.SelectSingleNode("/DeviceSettings/video");
                                if (videoDetailsNode != null)
                                {
                                    SetComboBoxSelectedText(RescomboBox, videoDetailsNode.SelectSingleNode("res"));
                                    SetComboBoxSelectedText(FPScomboBox, videoDetailsNode.SelectSingleNode("fps"));
                                    SetComboBoxSelectedText(BPScomboBox, videoDetailsNode.SelectSingleNode("bps"));
                                    SetComboBoxSelectedText(ModecomboBox, videoDetailsNode.SelectSingleNode("mode"));
                                    UpdateFPSSettings(true);
                                }
                                var recordDetailsNode = objxmlDoc.SelectSingleNode("/DeviceSettings/record");
                                if (recordDetailsNode != null)
                                {
                                    var intvlNode = recordDetailsNode.SelectSingleNode("intvl");
                                    var loopNode = recordDetailsNode.SelectSingleNode("loop");
                                    var muteNode = recordDetailsNode.SelectSingleNode("mute");
                                    var voiceNode = recordDetailsNode.SelectSingleNode("voice");
                                    var beepNode = recordDetailsNode.SelectSingleNode("beep");
                                    var blesyncNode = recordDetailsNode.SelectSingleNode("blesync");
                                    var prerecNode = recordDetailsNode.SelectSingleNode("prerec");
                                    var prtimeNode = recordDetailsNode.SelectSingleNode("prtime");
                                    if (intvlNode != null)
                                        IntervalcomboBox.Text = intvlNode.InnerText.Trim();
                                    LoopcheckBox.Checked = ParseBoolFromZeroOne(loopNode);
                                    MutecheckBox.Checked = ParseBoolFromZeroOne(muteNode);
                                    VoicecheckBox.Checked = ParseBoolFromZeroOne(voiceNode);
                                    BeepCheckBox.Checked = ParseBoolFromZeroOne(beepNode);
                                    BLECheckBox.Checked = ParseBoolFromZeroOne(blesyncNode);
                                    PreRecordcheckBox.Checked = ParseBoolFromZeroOne(prerecNode);
                                    if (PreRecordcheckBox.Checked && prtimeNode != null)
                                    {
                                        PRTimecomboBox.Enabled = true;
                                        PRTimecomboBox.Text = prtimeNode.InnerText.Trim();
                                    }
                                    else
                                    {
                                        PRTimecomboBox.Enabled = false;
                                    }

                                }
                                var firearmDetailsNode = objxmlDoc.SelectSingleNode("/DeviceSettings/firearm");
                                var networkDetailsNode = objxmlDoc.SelectSingleNode("/DeviceSettings/network");
                                var shockNode = objxmlDoc.SelectSingleNode("/DeviceSettings/shock");
                                var volumeNode = objxmlDoc.SelectSingleNode("/DeviceSettings/volume");
                                if (volumeNode != null)
                                    VolumecomboBox.Text = volumeNode.InnerText.Trim();

                                //var channelDetailsNode = objxmlDoc.SelectSingleNode("/DeviceSettings/group/channel");
                                //if (channelDetailsNode != null)
                                //{
                                //    SetComboBoxSelectedText(CH1comboBox, channelDetailsNode.SelectSingleNode("ch1"));
                                //    SetComboBoxSelectedText(CH2comboBox, channelDetailsNode.SelectSingleNode("ch2"));
                                //    SetComboBoxSelectedText(CH3comboBox, channelDetailsNode.SelectSingleNode("ch3"));
                                //    SetComboBoxSelectedText(CH4comboBox, channelDetailsNode.SelectSingleNode("ch4"));
                                //    SetComboBoxSelectedText(CH5comboBox, channelDetailsNode.SelectSingleNode("ch5"));
                                //    SetComboBoxSelectedText(CH6comboBox, channelDetailsNode.SelectSingleNode("ch6"));
                                //    SetComboBoxSelectedText(CH7comboBox, channelDetailsNode.SelectSingleNode("ch7"));
                                //    SetComboBoxSelectedText(CH8comboBox, channelDetailsNode.SelectSingleNode("ch8"));
                                //    SetComboBoxSelectedText(CH9comboBox, channelDetailsNode.SelectSingleNode("ch9"));
                                //}
                                var etcDetailsNode = objxmlDoc.SelectSingleNode("/DeviceSettings/etc");
                                if (etcDetailsNode != null)
                                {
                                    var languageNode = etcDetailsNode.SelectSingleNode("language");
                                    var timezoneNode = etcDetailsNode.SelectSingleNode("timezone");
                                    var silentNode = etcDetailsNode.SelectSingleNode("silent");
                                    var autoqrNode = etcDetailsNode.SelectSingleNode("autoqr");
                                    var autoupNode = etcDetailsNode.SelectSingleNode("autoup");
                                    if (languageNode != null)
                                        LanguagecomboBox.Text = languageNode.InnerText.Trim();
                                    if (timezoneNode != null)
                                        TimeZonecomboBox.Text = timezoneNode.InnerText.Trim();
                                    SetComboBoxSelectedText(TimeZonecomboBox, etcDetailsNode.SelectSingleNode("timezone"));
                                    SetComboBoxSelectedText(ZonecomboBox, etcDetailsNode.SelectSingleNode("subzone"));
                                    if (TimeZonecomboBox.Text == "US")
                                    {
                                        ZonecomboBox.Enabled = true;
                                    }
                                    else
                                    {
                                        ZonecomboBox.Enabled = false;
                                    }


                                    SilentCheckBox.Checked = ParseBoolFromZeroOne(silentNode);
                                    AutoQRcheckBox.Checked = ParseBoolFromZeroOne(autoqrNode);
                                    AutoUpcheckBox.Checked = ParseBoolFromZeroOne(autoupNode);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {

                throw ex;
            }
        }

        // Helper method to parse "0"/"1" or "true"/"false" strings to bool safely
        private bool ParseBoolFromZeroOne(XmlNode node)
        {
            try
            {
                if (node == null)
                    return false;
                string val = node.InnerText.Trim().ToLower();
                if (val == "1" || val == "true")
                    return true;
                if (val == "0" || val == "false")
                    return false;
                // fallback: try parsing as bool
                if (bool.TryParse(val, out bool result))
                    return result;
                return false; // default if unknown value
            }
            catch (Exception ex)
            {
                throw ex;
            }

        }

        private void SetComboBoxSelectedText(KryptonComboBox comboBox, XmlNode node)
        {
            try
            {
                if (node == null)
                    return;
                string text = node.InnerText.Trim();
                if (!string.IsNullOrEmpty(text))
                {
                    int index = comboBox.Items.IndexOf(text);
                    if (index >= 0)
                        comboBox.SelectedIndex = index;
                    else
                        comboBox.Text = text;
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }

        }

        private string BoolToZeroOne(bool value)
        {
            string outval = string.Empty;
            try
            {
                outval = value ? "1" : "0";
            }
            catch (Exception)
            {

                throw;
            }
            return outval;
        }


        private void LoadFeaturesData()
        {
            lblprtime.Visible = false;
            PRTimecomboBox.Visible = false;

            RescomboBox.Items.Clear();
            RescomboBox.Items.Add("--SELECT--");
            RescomboBox.Items.Add("UHD");
            RescomboBox.Items.Add("QHD");
            RescomboBox.Items.Add("FHD");
            RescomboBox.Items.Add("HD");
            RescomboBox.SelectedIndex = 0;

            FPScomboBox.Items.Clear();
            FPScomboBox.Items.Add("--SELECT--");
            FPScomboBox.Items.Add("15");
            FPScomboBox.Items.Add("30");
            FPScomboBox.Items.Add("60");
            FPScomboBox.SelectedIndex = 0;


            BPScomboBox.Items.Clear();
            BPScomboBox.Items.Add("--SELECT--");
            BPScomboBox.Items.Add("HIGH");
            BPScomboBox.Items.Add("MID");
            BPScomboBox.Items.Add("LOW");
            BPScomboBox.Items.Add("MIN");
            BPScomboBox.SelectedIndex = 0;

            ModecomboBox.Items.Clear();
            ModecomboBox.Items.Add("--SELECT--");
            ModecomboBox.Items.Add("BASIC");
            ModecomboBox.Items.Add("CALM");
            ModecomboBox.Items.Add("FLAT");
            ModecomboBox.Items.Add("OWL");
            ModecomboBox.Items.Add("MOSAIC");
            ModecomboBox.SelectedIndex = 0;

            IntervalcomboBox.Items.Clear();
            IntervalcomboBox.Items.Add("--SELECT--");
            IntervalcomboBox.Items.Add("5MIN");
            IntervalcomboBox.Items.Add("10MIN");
            IntervalcomboBox.SelectedIndex = 0;

            PRTimecomboBox.Items.Clear();
            PRTimecomboBox.Items.Add("--SELECT--");
            PRTimecomboBox.Items.Add("60");
            PRTimecomboBox.Items.Add("90");
            PRTimecomboBox.Items.Add("120");
            PRTimecomboBox.SelectedIndex = 0;

            VolumecomboBox.Items.Clear();
            VolumecomboBox.Items.Add("--SELECT--");
            VolumecomboBox.Items.Add("1");
            VolumecomboBox.Items.Add("2");
            VolumecomboBox.Items.Add("3");
            VolumecomboBox.Items.Add("4");
            VolumecomboBox.Items.Add("5");
            VolumecomboBox.Items.Add("6");
            VolumecomboBox.SelectedIndex = 0;

            //CH1comboBox.Items.Clear();
            //CH1comboBox.Items.Add("--SELECT--");
            //CH1comboBox.Items.Add("HOST <1>");
            //CH1comboBox.Items.Add("CREW");
            //CH1comboBox.SelectedIndex = 0;

            //CH2comboBox.Items.Add("--SELECT--");
            //CH2comboBox.Items.Add("HOST <1>");
            //CH2comboBox.Items.Add("CREW");
            //CH2comboBox.SelectedIndex = 0;

            //CH3comboBox.Items.Add("--SELECT--");
            //CH3comboBox.Items.Add("HOST <1>");
            //CH3comboBox.Items.Add("CREW");
            //CH3comboBox.SelectedIndex = 0;

            //CH4comboBox.Items.Add("--SELECT--");
            //CH4comboBox.Items.Add("HOST <1>");
            //CH4comboBox.Items.Add("CREW");
            //CH4comboBox.SelectedIndex = 0;


            //CH5comboBox.Items.Add("--SELECT--");
            //CH5comboBox.Items.Add("HOST <1>");
            //CH5comboBox.Items.Add("CREW");
            //CH5comboBox.SelectedIndex = 0;


            //CH6comboBox.Items.Add("--SELECT--");
            //CH6comboBox.Items.Add("HOST <1>");
            //CH6comboBox.Items.Add("CREW");
            //CH6comboBox.SelectedIndex = 0;


            //CH7comboBox.Items.Add("--SELECT--");
            //CH7comboBox.Items.Add("HOST <1>");
            //CH7comboBox.Items.Add("CREW");
            //CH7comboBox.SelectedIndex = 0;

            //CH8comboBox.Items.Add("--SELECT--");
            //CH8comboBox.Items.Add("HOST <1>");
            //CH8comboBox.Items.Add("CREW");
            //CH8comboBox.SelectedIndex = 0;

            //CH9comboBox.Items.Add("--SELECT--");
            //CH9comboBox.Items.Add("HOST <1>");
            //CH9comboBox.Items.Add("CREW");
            //CH9comboBox.SelectedIndex = 0;

            LanguagecomboBox.Items.Add("--SELECT--");
            LanguagecomboBox.Items.Add("ENGLISH");
            LanguagecomboBox.Items.Add("KOREAN");
            LanguagecomboBox.SelectedIndex = 0;


            TimeZonecomboBox.Items.Add("--SELECT--");
            TimeZonecomboBox.Items.Add("US");
            TimeZonecomboBox.Items.Add("KOREAN");
            TimeZonecomboBox.Items.Add("JAPAN");
            TimeZonecomboBox.SelectedIndex = 0;
        }

        // Helper method to update or create a child node with new text
        private void UpdateOrCreateNode(XmlNode parentNode, string childName, string newValue)
        {
            var childNode = parentNode.SelectSingleNode(childName);
            if (childNode == null)
            {
                childNode = parentNode.OwnerDocument.CreateElement(childName);
                parentNode.AppendChild(childNode);
            }
            childNode.InnerText = newValue ?? string.Empty;
        }
        private bool SaveDeviceDefaultSetup()
        {
            bool isSaved = false;

            try
            {
                string devicedata = string.Empty;

                // Update /DeviceSettings/video nodes
                var videoNode = xmlSettingsDocument.SelectSingleNode("/DeviceSettings/video");
                if (videoNode != null)
                {
                    UpdateOrCreateNode(videoNode, "res", RescomboBox.Text == "--SELECT--" ? "" : RescomboBox.Text);
                    UpdateOrCreateNode(videoNode, "fps", FPScomboBox.Text == "--SELECT--" ? "" : FPScomboBox.Text);
                    UpdateOrCreateNode(videoNode, "bps", BPScomboBox.Text == "--SELECT--" ? "" : BPScomboBox.Text);
                    UpdateOrCreateNode(videoNode, "mode", ModecomboBox.Text == "--SELECT--" ? "" : ModecomboBox.Text);
                }

                // Update /DeviceSettings/record nodes
                var recordNode = xmlSettingsDocument.SelectSingleNode("/DeviceSettings/record");
                if (recordNode != null)
                {
                    UpdateOrCreateNode(recordNode, "intvl", IntervalcomboBox.Text == "--SELECT--" ? "" : IntervalcomboBox.Text);
                    UpdateOrCreateNode(recordNode, "loop", BoolToZeroOne(LoopcheckBox.Checked));
                    UpdateOrCreateNode(recordNode, "mute", BoolToZeroOne(MutecheckBox.Checked));
                    UpdateOrCreateNode(recordNode, "voice", BoolToZeroOne(VoicecheckBox.Checked));
                    UpdateOrCreateNode(recordNode, "beep", BoolToZeroOne(BeepCheckBox.Checked));
                    UpdateOrCreateNode(recordNode, "blesync", BoolToZeroOne(BLECheckBox.Checked));
                    UpdateOrCreateNode(recordNode, "prerec", BoolToZeroOne(PreRecordcheckBox.Checked));
                    if (PreRecordcheckBox.Checked)
                    {
                        UpdateOrCreateNode(recordNode, "prtime", PRTimecomboBox.Text == "--SELECT--" ? "" : PRTimecomboBox.Text);
                    }

                }

                // Update /DeviceSettings/etc nodes
                var etcNode = xmlSettingsDocument.SelectSingleNode("/DeviceSettings/etc");
                if (etcNode != null)
                {
                    UpdateOrCreateNode(etcNode, "language", LanguagecomboBox.Text == "--SELECT--" ? "" : LanguagecomboBox.Text);
                    UpdateOrCreateNode(etcNode, "timezone", TimeZonecomboBox.Text == "--SELECT--" ? "" : TimeZonecomboBox.Text);
                    if (TimeZonecomboBox.Text == "US")
                    {
                        UpdateOrCreateNode(etcNode, "subzone", ZonecomboBox.Text == "--SELECT--" ? "" : ZonecomboBox.Text);
                    }

                    UpdateOrCreateNode(etcNode, "silent", BoolToZeroOne(SilentCheckBox.Checked));
                    UpdateOrCreateNode(etcNode, "autoqr", BoolToZeroOne(AutoQRcheckBox.Checked));
                    UpdateOrCreateNode(etcNode, "autoup", BoolToZeroOne(AutoUpcheckBox.Checked));
                }

                // Update /DeviceSettings/group/channel nodes
                //var channelNode = xmlSettingsDocument.SelectSingleNode("/DeviceSettings/group/channel");
                //if (channelNode != null)
                //{
                //    UpdateOrCreateNode(channelNode, "ch1", CH1comboBox.Text == "--SELECT--" ? "" : CH1comboBox.Text);
                //    UpdateOrCreateNode(channelNode, "ch2", CH2comboBox.Text == "--SELECT--" ? "" : CH2comboBox.Text);
                //    UpdateOrCreateNode(channelNode, "ch3", CH3comboBox.Text == "--SELECT--" ? "" : CH3comboBox.Text);
                //    UpdateOrCreateNode(channelNode, "ch4", CH4comboBox.Text == "--SELECT--" ? "" : CH4comboBox.Text);
                //    UpdateOrCreateNode(channelNode, "ch5", CH5comboBox.Text == "--SELECT--" ? "" : CH5comboBox.Text);
                //    UpdateOrCreateNode(channelNode, "ch6", CH6comboBox.Text == "--SELECT--" ? "" : CH6comboBox.Text);
                //    UpdateOrCreateNode(channelNode, "ch7", CH7comboBox.Text == "--SELECT--" ? "" : CH7comboBox.Text);
                //    UpdateOrCreateNode(channelNode, "ch8", CH8comboBox.Text == "--SELECT--" ? "" : CH8comboBox.Text);
                //    UpdateOrCreateNode(channelNode, "ch9", CH9comboBox.Text == "--SELECT--" ? "" : CH9comboBox.Text);
                //}

                devicedata = xmlSettingsDocument.OuterXml;

                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                isSaved = commonService.SaveDefaultDeviceSettings(UserSession.CustomerID, DeviceTypeID, devicedata);
                return isSaved;
            }
            catch (Exception)
            {

                throw;
            }
        }
        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private async void btnSaveAll_Click(object sender, EventArgs e)
        {
            string restartMessage = "Changing the timezone settings will cause the camera to restart automatically after saving. Are you sure you want to continue?";
            var result = MessageBox.Show(restartMessage, string.Empty, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);

            if (result != DialogResult.OK)
                return;

            // Disable the button to prevent multiple clicks
            btnSaveAll.Enabled = false;

            try
            {
                // CAPTURE ALL UI VALUES ON THE UI THREAD BEFORE GOING TO BACKGROUND
                bool saveDefault = DefaultCheckBox.Checked;

                // Video settings
                string resValue = RescomboBox.Text;
                string fpsValue = FPScomboBox.Text;
                string bpsValue = BPScomboBox.Text;
                string modeValue = ModecomboBox.Text;

                // Record settings
                string intervalValue = IntervalcomboBox.Text;
                bool loopValue = LoopcheckBox.Checked;
                bool muteValue = MutecheckBox.Checked;
                bool voiceValue = VoicecheckBox.Checked;
                bool beepValue = BeepCheckBox.Checked;
                bool bleValue = BLECheckBox.Checked;
                bool preRecordValue = PreRecordcheckBox.Checked;
                string prTimeValue = PRTimecomboBox.Text;

                // Volume settings
                string volumeValue = VolumecomboBox.Text;
                bool shockValue = ShockcheckBox.Checked;

                // ETC settings
                string languageValue = LanguagecomboBox.Text;
                string timezoneValue = TimeZonecomboBox.Text;
                string zoneValue = ZonecomboBox.Text;
                bool silentValue = SilentCheckBox.Checked;
                bool autoQRValue = AutoQRcheckBox.Checked;
                bool autoUpValue = AutoUpcheckBox.Checked;

                // Perform validations on UI thread
                bool videoValid = ValidateVideoSettings();
                bool recordValid = ValidateRecordSettings();
                bool volumeValid = ValidateVolumeSettings();
                bool etcValid = ValidateETCSettings();
                bool isvalid = videoValid && recordValid && volumeValid && etcValid;

                if (!isvalid)
                {
                    btnSaveAll.Enabled = true;
                    return;
                }

                // Save default setup if checked (on UI thread)
                if (saveDefault)
                {
                    SaveDeviceDefaultSetup();
                }

                // Create a copy of the camera list for background processing
                DataTable dtCameraListCopy = dtCameraList.Copy();

                StringBuilder sb = new StringBuilder();
                bool hasSubstantiveMessages = false;
                object sbLock = new object();

                // Process cameras in background
                await Task.Run(() =>
                {
                    if (dtCameraListCopy.Rows.Count > 0)
                    {
                        Parallel.ForEach(dtCameraListCopy.AsEnumerable(), dr =>
                        {
                            string ipAddress = Convert.ToString(dr["IPAddress"]);
                            string deviceName = Convert.ToString(dr["DeviceName"]) ?? "Unknown";
                            bool cameraProcessed = false;

                            try
                            {
                                if (videoValid)
                                {
                                    string alertMessage = ProcessVideoSettings(ipAddress, resValue, fpsValue, bpsValue, modeValue);
                                    if (!string.IsNullOrEmpty(alertMessage))
                                    {
                                        lock (sbLock)
                                        {
                                            if (!cameraProcessed)
                                            {
                                                sb.AppendLine($"Settings for Camera: {deviceName}");
                                                sb.AppendLine(new string('-', 30));
                                                cameraProcessed = true;
                                            }
                                            sb.Append(alertMessage);
                                            hasSubstantiveMessages = true;
                                        }
                                    }
                                }

                                if (recordValid)
                                {
                                    string alertMessage = ProcessRecordSettings(ipAddress, intervalValue, loopValue,
                                        muteValue, voiceValue, beepValue, bleValue, preRecordValue, prTimeValue);
                                    if (!string.IsNullOrEmpty(alertMessage))
                                    {
                                        lock (sbLock)
                                        {
                                            if (!cameraProcessed)
                                            {
                                                sb.AppendLine($"Settings for Camera: {deviceName}");
                                                cameraProcessed = true;
                                            }
                                            sb.Append(alertMessage);
                                            hasSubstantiveMessages = true;
                                        }
                                    }
                                }

                                if (volumeValid)
                                {
                                    string alertMessage = ProcessVolumeSettings(ipAddress, volumeValue, shockValue);
                                    if (!string.IsNullOrEmpty(alertMessage))
                                    {
                                        lock (sbLock)
                                        {
                                            if (!cameraProcessed)
                                            {
                                                sb.AppendLine($"Settings for Camera: {deviceName}");
                                                cameraProcessed = true;
                                            }
                                            sb.Append(alertMessage);
                                            hasSubstantiveMessages = true;
                                        }
                                    }
                                }

                                if (etcValid)
                                {
                                    string alertMessage = ProcessETCSettings(ipAddress, languageValue, timezoneValue,
                                        zoneValue, silentValue, autoQRValue, autoUpValue);
                                    if (!string.IsNullOrEmpty(alertMessage))
                                    {
                                        lock (sbLock)
                                        {
                                            if (!cameraProcessed)
                                            {
                                                sb.AppendLine($"Settings for Camera: {deviceName}");
                                                cameraProcessed = true;
                                            }
                                            sb.Append(alertMessage);
                                            hasSubstantiveMessages = true;
                                        }
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                lock (sbLock)
                                {
                                    if (!cameraProcessed)
                                    {
                                        sb.AppendLine($"Settings for Camera: {deviceName}");
                                    }
                                    sb.AppendLine($"Error processing camera {ipAddress}: {ex.Message}");
                                    hasSubstantiveMessages = true;
                                }
                            }
                        });
                    }
                });

                // Back on UI thread - show results
                if (hasSubstantiveMessages)
                {
                    string alertCaption = string.Empty;
                    ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref alertCaption);
                    //MessageBox.Show(sb.ToString(), alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    using (var dlg = new AlertDialog(sb.ToString(), alertCaption))
                    {
                        dlg.ShowDialog(this);
                    }
                }

                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnSaveAll.Enabled = true;
            }
        }

        // New helper methods that don't access UI controls
        private string ProcessVideoSettings(string ipAddress, string res, string fps, string bps, string mode)
        {
            StringBuilder sbAlert = new StringBuilder();
            string result = string.Empty;
            int statuscode = 0;
            bool isUpdated = false;

            try
            {
                ClsCameraSettings objclscamera = new ClsCameraSettings();
                CameraSettings objsettingsinfo = new CameraSettings
                {
                    AccessToken = UserSession.P3000AccessToken,
                    SettingType = "admin-set",
                    Enable = "true",
                    IPAddress = ipAddress
                };

                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                // Set Resolution
                objsettingsinfo.SettingType = "resolution-set";
                int height = 0, width = 0;
                switch (res)
                {
                    case "UHD": width = 3840; height = 2160; break;
                    case "QHD": width = 2560; height = 1440; break;
                    case "FHD": width = 1920; height = 1080; break;
                    case "HD": width = 1280; height = 720; break;
                    default: width = 1280; height = 720; break;
                }
                objsettingsinfo.width = width;
                objsettingsinfo.height = height;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"Resolution set to {res} successfully" : $"Error setting resolution: {result}");

                // Set FPS
                result = string.Empty;
                objsettingsinfo.SettingType = "fps-set";
                objsettingsinfo.fps = fps;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"FPS set to {fps} successfully" : $"Error setting FPS: {result}");

                // Set BPS
                result = string.Empty;
                objsettingsinfo.SettingType = "bps-set";
                //string bpsValue = bps;
                //switch (bps)
                //{
                //    case "HIGH": bpsValue = "20000000"; break;
                //    case "MID": bpsValue = "12000000"; break;
                //    case "LOW": bpsValue = "8000000"; break;
                //    case "MIN": bpsValue = "2000000"; break;
                //    default: bpsValue = "20000000"; break;
                //}
                string bpsValue = "8000000";

                switch (res)
                {
                    case "UHD":
                        switch (bps)
                        {
                            case "HIGH": bpsValue = "45000000"; break;
                            case "MID": bpsValue = "30000000"; break;
                            case "LOW": bpsValue = "15000000"; break;
                            case "MIN": bpsValue = "4000000"; break;
                        }
                        break;

                    case "QHD":
                        switch (bps)
                        {
                            case "HIGH": bpsValue = "30000000"; break;
                            case "MID": bpsValue = "20000000"; break;
                            case "LOW": bpsValue = "10000000"; break;
                            case "MIN": bpsValue = "3000000"; break;
                        }
                        break;

                    case "FHD":
                        switch (bps)
                        {
                            case "HIGH": bpsValue = "20000000"; break;
                            case "MID": bpsValue = "12000000"; break;
                            case "LOW": bpsValue = "8000000"; break;
                            case "MIN": bpsValue = "2000000"; break;
                        }
                        break;

                    case "HD":
                        switch (bps)
                        {
                            case "HIGH": bpsValue = "12000000"; break;
                            case "MID": bpsValue = "8000000"; break;
                            case "LOW": bpsValue = "4000000"; break;
                            case "MIN": bpsValue = "1000000"; break;
                        }
                        break;
                }
                objsettingsinfo.bps = bpsValue;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"BPS set to {bps} successfully" : $"Error setting BPS: {result}");

                // Set Mode
                result = string.Empty;
                objsettingsinfo.SettingType = "mode-set";
                objsettingsinfo.Mode = mode;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"Mode set to {mode} successfully" : $"Error setting mode: {result}");

                return sbAlert.ToString();
            }
            catch (Exception ex)
            {
                return $"Exception in video settings: {ex.Message}\n";
            }
        }

        private string ProcessRecordSettings(string ipAddress, string interval, bool loop, bool mute,
            bool voice, bool beep, bool ble, bool preRecord, string prTime)
        {
            StringBuilder sbAlert = new StringBuilder();
            string result = string.Empty;
            int statuscode = 0;
            bool isUpdated = false;

            try
            {
                ClsCameraSettings objclscamera = new ClsCameraSettings();
                CameraSettings objsettingsinfo = new CameraSettings
                {
                    AccessToken = UserSession.P3000AccessToken,
                    SettingType = "admin-set",
                    Enable = "true",
                    IPAddress = ipAddress
                };

                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                // Set Interval
                objsettingsinfo.SettingType = "interval-set";
                objsettingsinfo.interval = interval == "5MIN" ? "300000" : "600000";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"Interval set to {interval} successfully" : $"Error setting interval: {result}");

                // Set Loop
                result = string.Empty;
                objsettingsinfo.SettingType = "loop-set";
                objsettingsinfo.Enable = loop ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"Loop set to {loop} successfully" : $"Error setting loop: {result}");

                // Set Mute
                result = string.Empty;
                objsettingsinfo.SettingType = "mute-set";
                objsettingsinfo.Enable = mute ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"Mute set to {mute} successfully" : $"Error setting mute: {result}");

                // Set Voice
                result = string.Empty;
                objsettingsinfo.SettingType = "voice-set";
                objsettingsinfo.Enable = voice ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"Voice set to {voice} successfully" : $"Error setting voice: {result}");

                // Set BLE Sync
                result = string.Empty;
                objsettingsinfo.SettingType = "blesync-set";
                objsettingsinfo.Enable = ble ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"BLESync set to {ble} successfully" : $"Error setting BLESync: {result}");

                // Set Pre-record
                result = string.Empty;
                objsettingsinfo.SettingType = "prerecord-set";
                objsettingsinfo.Enable = preRecord ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                if (preRecord && prTime != "--SELECT--")
                {
                    result = string.Empty;
                    objsettingsinfo.SettingType = "prerecordduration-set";
                    objsettingsinfo.prerecord = prTime;
                    isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                    sbAlert.AppendLine(isUpdated ? $"Prerecord set to {prTime} successfully" : $"Error setting PR time: {result}");
                }

                return sbAlert.ToString();
            }
            catch (Exception ex)
            {
                return $"Exception in record settings: {ex.Message}\n";
            }
        }


        private string ProcessVolumeSettings(string ipAddress, string volume, bool shock)
        {
            StringBuilder sbAlert = new StringBuilder();
            string result = string.Empty;
            int statuscode = 0;
            bool isUpdated = false;

            try
            {
                ClsCameraSettings objclscamera = new ClsCameraSettings();
                CameraSettings objsettingsinfo = new CameraSettings
                {
                    AccessToken = UserSession.P3000AccessToken,
                    SettingType = "admin-set",
                    Enable = "true",
                    IPAddress = ipAddress
                };

                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                // Set Volume
                objsettingsinfo.SettingType = "volume-set";
                objsettingsinfo.interval = volume;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"Volume set to {volume} successfully" : $"Error setting volume: {result}");

                // Set Shock
                result = string.Empty;
                objsettingsinfo.SettingType = "shock-set";
                objsettingsinfo.Enable = shock ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"Shock set to {shock} successfully" : $"Error setting shock: {result}");

                return sbAlert.ToString();
            }
            catch (Exception ex)
            {
                return $"Exception in volume settings: {ex.Message}\n";
            }
        }

        private string ProcessETCSettings(string ipAddress, string language, string timezone,
            string zone, bool silent, bool autoQR, bool autoUp)
        {
            StringBuilder sbAlert = new StringBuilder();
            string result = string.Empty;
            int statuscode = 0;
            bool isUpdated = false;

            try
            {
                ClsCameraSettings objclscamera = new ClsCameraSettings();
                CameraSettings objsettingsinfo = new CameraSettings
                {
                    AccessToken = UserSession.P3000AccessToken,
                    SettingType = "admin-set",
                    Enable = "true",
                    IPAddress = ipAddress
                };

                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                // Set Silent
                objsettingsinfo.SettingType = "silent-set";
                objsettingsinfo.Enable = silent ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"Silent mode set to {silent} successfully" : $"Error setting silent mode: {result}");

                // Set AutoQR
                result = string.Empty;
                objsettingsinfo.SettingType = "autoqr-set";
                objsettingsinfo.Enable = autoQR ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                sbAlert.AppendLine(isUpdated ? $"AutoQR set to {autoQR} successfully" : $"Error setting AutoQR: {result}");

                // Get current timezone
                result = string.Empty;
                objsettingsinfo.SettingType = "timezone-get";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                // Set Timezone
                string timezoneValue = string.Empty;
                switch (timezone)
                {
                    case "US":
                        switch (zone)
                        {
                            case "NEWYORK": timezoneValue = @"America/New_York"; break;
                            case "LA": timezoneValue = @"America/Los_Angeles"; break;
                            case "CHICAGO": timezoneValue = @"America/Chicago"; break;
                            case "DENVER": timezoneValue = @"America/Denver"; break;
                            case "HONOLULU": timezoneValue = @"Pacific/Honolulu"; break;
                            case "ANCHOR": timezoneValue = @"America/Anchorage"; break;
                        }
                        break;
                    case "KOREA":
                        timezoneValue = @"Asia/Seoul";
                        break;
                    case "JAPAN":
                        timezoneValue = @"Asia/Tokyo";
                        break;
                }

                if (!string.IsNullOrEmpty(timezoneValue) && timezoneValue != result)
                {
                    result = string.Empty;
                    objsettingsinfo.SettingType = "timezone-set";
                    objsettingsinfo.timezone = timezoneValue;
                    isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                    sbAlert.AppendLine(isUpdated ? $"Timezone set to {timezoneValue} successfully" : $"Error setting timezone: {result}");
                }
                else if (!string.IsNullOrEmpty(timezoneValue))
                {
                    sbAlert.AppendLine($"Timezone already set to {timezoneValue}");
                }

                return sbAlert.ToString();
            }
            catch (Exception ex)
            {
                return $"Exception in ETC settings: {ex.Message}\n";
            }
        }

        //private async void btnSaveAll_Click(object sender, EventArgs e)
        //{
        //    string restartMessage = "Changing the timezone settings will cause the camera to restart automatically after saving. Are you sure you want to continue?";
        //    var result = MessageBox.Show(restartMessage, string.Empty, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);

        //    if (result != DialogResult.OK)
        //        return;

        //    StringBuilder sb = new StringBuilder();
        //    bool hasSubstantiveMessages = false;  // Track if there's more than just headers
        //    object sbLock = new object();  // Lock object for thread-safe StringBuilder access

        //    try
        //    {
        //        // Perform validations on UI thread (before parallel processing)
        //        bool videoValid = ValidateVideoSettings();
        //        bool recordValid = ValidateRecordSettings();
        //        bool volumeValid = ValidateVolumeSettings();
        //        bool etcValid = ValidateETCSettings();
        //        bool isvalid = false;
        //        if (videoValid == true && recordValid == true && volumeValid == true && etcValid)
        //        {
        //            isvalid = true;
        //        }
        //        if (isvalid == false)
        //        {
        //            return;
        //        }
        //        // Save default setup if checked
        //        if (DefaultCheckBox.Checked)
        //        {
        //            SaveDeviceDefaultSetup();
        //        }
        //        // Process each camera in parallel
        //        if (dtCameraList.Rows.Count > 0)
        //        {
        //            Parallel.ForEach(dtCameraList.AsEnumerable(), dr =>
        //            {
        //                string ipAddress = Convert.ToString(dr["IPAddress"]);
        //                string deviceName = Convert.ToString(dr["DeviceName"]) ?? "Unknown";
        //                string alertMessage = string.Empty;
        //                bool cameraProcessed = false;  // Track if any settings were applied for this camera

        //                try
        //                {
        //                    if (videoValid)
        //                    {
        //                        SetVideoSettings(ipAddress, ref alertMessage);
        //                        if (!string.IsNullOrEmpty(alertMessage))
        //                        {
        //                            lock (sbLock)
        //                            {
        //                                if (!cameraProcessed)
        //                                {
        //                                    sb.Append("Settings for Camera: " + deviceName);
        //                                    sb.AppendLine();
        //                                    cameraProcessed = true;
        //                                }
        //                                sb.Append(alertMessage);
        //                                hasSubstantiveMessages = true;
        //                            }
        //                        }
        //                        alertMessage = string.Empty;
        //                    }
        //                    if (recordValid)
        //                    {
        //                        SetRecordSettings(ipAddress, ref alertMessage);
        //                        if (!string.IsNullOrEmpty(alertMessage))
        //                        {
        //                            lock (sbLock)
        //                            {
        //                                if (!cameraProcessed)
        //                                {
        //                                    sb.Append("Settings for Camera: " + deviceName);
        //                                    sb.AppendLine();
        //                                    cameraProcessed = true;
        //                                }
        //                                sb.Append(alertMessage);
        //                                hasSubstantiveMessages = true;
        //                            }
        //                        }
        //                        alertMessage = string.Empty;
        //                    }
        //                    if (volumeValid)
        //                    {
        //                        SetVolumeSettings(ipAddress, ref alertMessage);
        //                        if (!string.IsNullOrEmpty(alertMessage))
        //                        {
        //                            lock (sbLock)
        //                            {
        //                                if (!cameraProcessed)
        //                                {
        //                                    sb.Append("Settings for Camera: " + deviceName);
        //                                    sb.AppendLine();
        //                                    cameraProcessed = true;
        //                                }
        //                                sb.Append(alertMessage);
        //                                hasSubstantiveMessages = true;
        //                            }
        //                        }
        //                        alertMessage = string.Empty;
        //                    }
        //                    if (etcValid)
        //                    {
        //                        SetETCSettings(ipAddress, ref alertMessage);
        //                        if (!string.IsNullOrEmpty(alertMessage))
        //                        {
        //                            lock (sbLock)
        //                            {
        //                                if (!cameraProcessed)
        //                                {
        //                                    sb.Append("Settings for Camera: " + deviceName);
        //                                    sb.AppendLine();
        //                                    cameraProcessed = true;
        //                                }
        //                                sb.Append(alertMessage);
        //                                hasSubstantiveMessages = true;
        //                            }
        //                        }
        //                        alertMessage = string.Empty;
        //                    }
        //                }
        //                catch (Exception ex)
        //                {
        //                    // Log per-camera error and continue
        //                    lock (sbLock)
        //                    {
        //                        if (!cameraProcessed)
        //                        {
        //                            sb.Append("Settings for Camera: " + deviceName);
        //                            sb.AppendLine();
        //                        }
        //                        sb.AppendLine($"Error processing camera {ipAddress}: {ex.Message}");
        //                        hasSubstantiveMessages = true;
        //                    }
        //                    // Optionally log to file: File.AppendAllText("log.txt", ex.ToString());
        //                }
        //            });
        //        }

        //        // Show final message only if there are substantive messages
        //        if (hasSubstantiveMessages)
        //        {
        //            string alertCaption = string.Empty;
        //            string finalAlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref alertCaption);
        //            MessageBox.Show(sb.ToString(), alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
        //        }

        //        this.Close();
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log and show user-friendly error
        //        MessageBox.Show("An unexpected error occurred while saving settings. Please check the logs.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        // File.AppendAllText("log.txt", ex.ToString());
        //        throw;  // Preserve stack trace
        //    }
        //}


        //private void btnSaveAll_Click(object sender, EventArgs e)
        //{
        //    string restartMessage = "Camera will restart after saving the timezone settings. Are you sure you want to continue?";
        //    var result = MessageBox.Show(restartMessage, string.Empty, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);

        //    if (result != DialogResult.OK)
        //        return;

        //    StringBuilder sb = new StringBuilder();
        //    try
        //    {
        //        // Save default setup if checked
        //        if (DefaultCheckBox.Checked)
        //        {
        //            SaveDeviceDefaultSetup();
        //        }

        //        // Process each camera
        //        if (dtCameraList.Rows.Count > 0)
        //        {
        //            foreach (DataRow dr in dtCameraList.Rows)
        //            {
        //                string ipAddress = Convert.ToString(dr["IPAddress"]);
        //                string DeviceName = Convert.ToString(dr["DeviceName"]);
        //                string alertMessage = string.Empty;

        //                try
        //                {
        //                    sb.Append("Settings for Camera :" + DeviceName);
        //                    sb.AppendLine();
        //                    if (ValidateVideoSettings())
        //                    {
        //                        SetVideoSettings(ipAddress, ref alertMessage);
        //                        sb.Append(alertMessage);
        //                        alertMessage = string.Empty;
        //                    }
        //                    if (ValidateRecordSettings())
        //                    {
        //                        SetRecordSettings(ipAddress, ref alertMessage);
        //                        sb.Append(alertMessage);
        //                        alertMessage = string.Empty;
        //                    }
        //                    if (ValidateVolumeSettings())
        //                    {
        //                        SetVolumeSettings(ipAddress, ref alertMessage);
        //                        sb.Append(alertMessage);
        //                        alertMessage = string.Empty;
        //                    }
        //                    if (ValidateETCSettings())
        //                    {
        //                        SetETCSettings(ipAddress, ref alertMessage);
        //                        sb.Append(alertMessage);
        //                        alertMessage = string.Empty;
        //                    }
        //                }
        //                catch (Exception ex)
        //                {
        //                    // Log per-camera error and continue
        //                    sb.AppendLine($"Error processing camera {ipAddress}: {ex.Message}");
        //                    // Optionally log to file: File.AppendAllText("log.txt", ex.ToString());
        //                }
        //            }
        //        }

        //        // Show final message only if there are messages
        //        if (sb.Length > 0)
        //        {
        //            string alertCaption = string.Empty;
        //            string finalAlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref alertCaption);
        //            MessageBox.Show(sb.ToString(), alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
        //        }

        //        this.Close();
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log and show user-friendly error
        //        //MessageBox.Show("An unexpected error occurred while saving settings. Please check the logs.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        //        // File.AppendAllText("log.txt", ex.ToString());
        //        throw ex;  // Re-throw to preserve stack trace
        //    }
        //}


        private bool SetVideoSettings(string IPAddress, ref string AlertMessage)
        {
            bool isUpdated = false;
            string result = string.Empty;
            int statuscode = 0;
            StringBuilder sbAlert = new StringBuilder();
            try
            {

                //Step 1:Start Video - Call Info
                ClsCameraSettings objclscamera = new ClsCameraSettings();
                CameraSettings objsettingsinfo = new CameraSettings();
                objsettingsinfo.AccessToken = UserSession.P3000AccessToken;
                objsettingsinfo.SettingType = "admin-set";
                objsettingsinfo.Enable = "true";
                objsettingsinfo.IPAddress = IPAddress;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                result = string.Empty;
                statuscode = 0;
                //Step 2: Set FPS
                objsettingsinfo.SettingType = "resolution-set";
                int Height = 0;
                int Width = 0;
                switch (RescomboBox.Text)
                {
                    case "UHD":
                        Width = 3840;
                        Height = 2160;
                        break;
                    case "QHD":
                        Width = 2560;
                        Height = 1440;
                        break;
                    case "FHD":
                        Width = 1920;
                        Height = 1080;
                        break;
                    case "HD":
                        Width = 1280;
                        Height = 720;
                        break;
                    default:
                        Width = 1280;
                        Height = 720;
                        break;
                }
                objsettingsinfo.width = Width;
                objsettingsinfo.height = Height;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("Resolution Set to " + RescomboBox.Text + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Resolution: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;
                //Step 3: Set FPS
                objsettingsinfo.SettingType = "fps-set";
                objsettingsinfo.fps = FPScomboBox.Text;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                if (isUpdated)
                {
                    sbAlert.Append("FPS Set to " + FPScomboBox.Text + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the FPS: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;

                //Step 4: Set BPS
                objsettingsinfo.SettingType = "bps-set";
                string bpsValue = "8000000";

                switch (RescomboBox.Text)
                {
                    case "UHD":
                        switch (BPScomboBox.Text)
                        {
                            case "HIGH": bpsValue = "45000000"; break;
                            case "MID": bpsValue = "30000000"; break;
                            case "LOW": bpsValue = "15000000"; break;
                            case "MIN": bpsValue = "4000000"; break;
                        }
                        break;

                    case "QHD":
                        switch (BPScomboBox.Text)
                        {
                            case "HIGH": bpsValue = "30000000"; break;
                            case "MID": bpsValue = "20000000"; break;
                            case "LOW": bpsValue = "10000000"; break;
                            case "MIN": bpsValue = "3000000"; break;
                        }
                        break;

                    case "FHD":
                        switch (BPScomboBox.Text)
                        {
                            case "HIGH": bpsValue = "20000000"; break;
                            case "MID": bpsValue = "12000000"; break;
                            case "LOW": bpsValue = "8000000"; break;
                            case "MIN": bpsValue = "2000000"; break;
                        }
                        break;

                    case "HD":
                        switch (BPScomboBox.Text)
                        {
                            case "HIGH": bpsValue = "12000000"; break;
                            case "MID": bpsValue = "8000000"; break;
                            case "LOW": bpsValue = "4000000"; break;
                            case "MIN": bpsValue = "1000000"; break;
                        }
                        break;
                }
                objsettingsinfo.bps = bpsValue;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("BPS Set to " + BPScomboBox.Text + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the BPS: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;
                ////Step 5: Set Mode
                objsettingsinfo.SettingType = "mode-set";
                objsettingsinfo.Mode = ModecomboBox.Text;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("Mode Set to " + ModecomboBox.Text + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Mode: " + result);
                }
                sbAlert.AppendLine();
                AlertMessage = sbAlert.ToString();


                return isUpdated;
            }
            catch (Exception ex)
            {

                throw ex;
            }
        }
        private bool SetRecordSettings(string IPAddress, ref string AlertMessage)
        {
            bool isUpdated = false;
            string result = string.Empty;
            int statuscode = 0;
            StringBuilder sbAlert = new StringBuilder();
            try
            {

                //Step 1:Start Video - Call Info
                ClsCameraSettings objclscamera = new ClsCameraSettings();
                CameraSettings objsettingsinfo = new CameraSettings();
                objsettingsinfo.AccessToken = UserSession.P3000AccessToken;
                objsettingsinfo.SettingType = "admin-set";
                objsettingsinfo.Enable = "true";
                objsettingsinfo.IPAddress = IPAddress;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                //Step 2: Set Interval
                objsettingsinfo.SettingType = "interval-set";
                string interval = "300000";
                switch (IntervalcomboBox.Text)
                {
                    case "5MIN":
                        interval = "300000";
                        break;
                    case "10MIN":
                        interval = "600000";
                        break;
                }

                objsettingsinfo.interval = interval;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("Interval Set to " + IntervalcomboBox.Text + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Interval: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;
                objsettingsinfo.SettingType = "loop-set";
                objsettingsinfo.Enable = LoopcheckBox.Checked ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("Loop Set to " + LoopcheckBox.Checked + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Loop: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;
                objsettingsinfo.SettingType = "mute-set";
                objsettingsinfo.Enable = MutecheckBox.Checked ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("Mute Set to " + MutecheckBox.Checked + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Mute: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;
                objsettingsinfo.SettingType = "voice-set";
                objsettingsinfo.Enable = VoicecheckBox.Checked ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("Voice Set to " + VoicecheckBox.Checked + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Voice: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;
                //objsettingsinfo.SettingType = "beep-set";
                //objsettingsinfo.Enable = BeepCheckBox.Checked ? true : false;
                //result = objclscamera.Configuresettings(objsettingsinfo);
                objsettingsinfo.SettingType = "blesync-set";
                objsettingsinfo.Enable = BLECheckBox.Checked ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("BLESync Set to " + BLECheckBox.Checked + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the BLESync: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;
                objsettingsinfo.SettingType = "prerecord-set";
                objsettingsinfo.Enable = PreRecordcheckBox.Checked ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (PreRecordcheckBox.Checked)
                {
                    objsettingsinfo.SettingType = "prerecordduration-set";
                    objsettingsinfo.prerecord = PRTimecomboBox.Text;
                    isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                    
                }
                if (isUpdated)
                {
                    if (PreRecordcheckBox.Checked)
                    {
                        sbAlert.Append("Prerecord Set to " + PRTimecomboBox.Text + " Successfully");
                    }
                    else {
                        sbAlert.Append("Prerecord disabled Successfully");
                    }
                        
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the PR Time: " + result);
                }

                sbAlert.AppendLine();
                AlertMessage = sbAlert.ToString();

                return isUpdated;
            }
            catch (Exception ex)
            {

                throw ex;
            }
        }

        private bool SetVolumeSettings(string IPAddress, ref string AlertMessage)
        {
            bool isUpdated = false;
            string result = string.Empty;
            int statuscode = 0;
            StringBuilder sbAlert = new StringBuilder();
            try
            {

                //Step 1:Start Video - Call Info
                ClsCameraSettings objclscamera = new ClsCameraSettings();
                CameraSettings objsettingsinfo = new CameraSettings();
                objsettingsinfo.AccessToken = UserSession.P3000AccessToken;
                objsettingsinfo.SettingType = "admin-set";
                objsettingsinfo.Enable = "true";
                objsettingsinfo.IPAddress = IPAddress;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                //Step 2: Set Volume
                objsettingsinfo.SettingType = "volume-set";
                objsettingsinfo.interval = VolumecomboBox.Text;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("Volume Set to " + VolumecomboBox.Text + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Volume: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;
                //objsettingsinfo.SettingType = "firearm-set";
                //objsettingsinfo.Enable = FireArmcheckBox.Checked ? true : false;
                //result = objclscamera.Configuresettings(objsettingsinfo);
                //objsettingsinfo.SettingType = "network-set";
                //objsettingsinfo.Enable = NetworkcheckBox.Checked ? true : false;
                //result = objclscamera.Configuresettings(objsettingsinfo);
                objsettingsinfo.SettingType = "shock-set";
                objsettingsinfo.Enable = ShockcheckBox.Checked ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("Shock Set to " + ShockcheckBox.Checked + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Shock: " + result);
                }
                sbAlert.AppendLine();
                AlertMessage = sbAlert.ToString();

                return isUpdated;
            }
            catch (Exception ex)
            {

                throw ex;
            }
        }
        private bool SetChannelSettings()
        {
            bool isUpdated = false;
            int statuscode = 0;
            try
            {
                if (dtCameraList.Rows.Count > 0)
                {
                    foreach (DataRow dr in dtCameraList.Rows)
                    {
                        string result = string.Empty;
                        string IPAddress = Convert.ToString(dr["IPAddress"]);
                        //Step 1:Start Video - Call Info
                        ClsCameraSettings objclscamera = new ClsCameraSettings();
                        CameraSettings objsettingsinfo = new CameraSettings();
                        objsettingsinfo.AccessToken = UserSession.P3000AccessToken;
                        objsettingsinfo.SettingType = "admin-set";
                        objsettingsinfo.Enable = "true";
                        objsettingsinfo.IPAddress = IPAddress;
                        isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                        ////Step 2: Set Group Channel
                        //objsettingsinfo.SettingType = "channel-set";
                        //objsettingsinfo.interval = CH1comboBox.Text;
                        //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                        //objsettingsinfo.SettingType = "channel-set";
                        //objsettingsinfo.interval = CH2comboBox.Text;
                        //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                        //objsettingsinfo.SettingType = "channel-set";
                        //objsettingsinfo.interval = CH3comboBox.Text;
                        //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                        //objsettingsinfo.SettingType = "channel-set";
                        //objsettingsinfo.interval = CH4comboBox.Text;
                        //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                        //objsettingsinfo.SettingType = "channel-set";
                        //objsettingsinfo.interval = CH5comboBox.Text;
                        //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                        //objsettingsinfo.SettingType = "channel-set";
                        //objsettingsinfo.interval = CH6comboBox.Text;
                        //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                        //objsettingsinfo.SettingType = "channel-set";
                        //objsettingsinfo.interval = CH7comboBox.Text;
                        //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                        //objsettingsinfo.SettingType = "channel-set";
                        //objsettingsinfo.interval = CH8comboBox.Text;
                        //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                        //objsettingsinfo.SettingType = "channel-set";
                        //objsettingsinfo.interval = CH9comboBox.Text;
                        //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                    }
                }
                return isUpdated;
            }
            catch (Exception ex)
            {

                throw ex;
            }
        }

        private bool SetETCSettings(string IPAddress, ref string AlertMessage)
        {
            bool isUpdated = false;
            int statuscode = 0;
            StringBuilder sbAlert = new StringBuilder();
            try
            {

                string result = string.Empty;

                //Step 1:Start Video - Call Info
                ClsCameraSettings objclscamera = new ClsCameraSettings();
                CameraSettings objsettingsinfo = new CameraSettings();
                objsettingsinfo.AccessToken = UserSession.P3000AccessToken;
                objsettingsinfo.SettingType = "admin-set";
                objsettingsinfo.Enable = "true";
                objsettingsinfo.IPAddress = IPAddress;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                ////Step 2: Set ETC
                //objsettingsinfo.SettingType = "language-set";
                //objsettingsinfo.interval = LanguagecomboBox.Text;
                //isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                objsettingsinfo.SettingType = "silent-set";
                objsettingsinfo.Enable = SilentCheckBox.Checked ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                if (isUpdated)
                {
                    sbAlert.Append("Silent Mode Set to " + SilentCheckBox.Checked + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Silent Mode: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;
                objsettingsinfo.SettingType = "autoqr-set";
                objsettingsinfo.Enable = AutoQRcheckBox.Checked ? "true" : "false";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                if (isUpdated)
                {
                    sbAlert.Append("AutoQR Set to " + AutoQRcheckBox.Checked + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the AutoQR: " + result);
                }
                sbAlert.AppendLine();
                result = string.Empty;
                statuscode = 0;

                objsettingsinfo.SettingType = "timezone-get";
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                objsettingsinfo.SettingType = "timezone-set";
                string timezone = string.Empty;
                switch (TimeZonecomboBox.Text)
                {
                    case "US":
                        switch (ZonecomboBox.Text)
                        {
                            case "NEWYORK":
                                timezone = @"America/New_York";
                                break;
                            case "LA":
                                timezone = @"America/Los_Angeles";
                                break;
                            case "CHICAGO":
                                timezone = @"America/Chicago";
                                break;
                            case "DENVER":
                                timezone = @"America/Denver";
                                break;
                            case "HONOLULU":
                                timezone = @"Pacific/Honolulu";
                                break;
                            case "ANCHOR":
                                timezone = @"America/Anchorage";
                                break;
                        }
                        break;
                    case "KOREA":
                        timezone = @"Asia\/Seoul";
                        break;
                    case "JAPAN":
                        timezone = @"Asia\/Tokyo";
                        break;
                }

                if (timezone != result)
                {
                    objsettingsinfo.timezone = timezone;
                    isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                    if (isUpdated)
                    {
                        sbAlert.Append("TimeZone Set to " + timezone + " Successfully");
                    }
                    else
                    {
                        sbAlert.Append("Error occurred in setting the AutoQR: " + result);
                    }
                    sbAlert.AppendLine();
                }
                else
                {
                    sbAlert.Append("TimeZone Set to " + timezone + " Successfully");
                    sbAlert.AppendLine();
                }
                AlertMessage = sbAlert.ToString();

                //objsettingsinfo.SettingType = "autoup-set";
                //objsettingsinfo.Enable = AutoUpcheckBox.Checked ? true : false;
                // isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result);

                return isUpdated;
            }
            catch (Exception ex)
            {

                throw ex;
            }
        }

        private bool SetLangSettings(string IPAddress, ref string AlertMessage)
        {
            bool isUpdated = false;
            int statuscode = 0;
            StringBuilder sbAlert = new StringBuilder();
            try
            {

                string result = string.Empty;

                //Step 1:Start Video - Call Info
                ClsCameraSettings objclscamera = new ClsCameraSettings();
                CameraSettings objsettingsinfo = new CameraSettings();
                objsettingsinfo.AccessToken = UserSession.P3000AccessToken;
                objsettingsinfo.SettingType = "admin-set";
                objsettingsinfo.Enable = "true";
                objsettingsinfo.IPAddress = IPAddress;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);
                ////Step 2: Set ETC
                objsettingsinfo.SettingType = "language-set";
                string lang = string.Empty;
                switch (LanguagecomboBox.Text)
                {
                    case "ENGLISH":
                        lang = "en";
                        break;
                    case "KOREAN":
                        lang = "ko";
                        break;
                    default:
                        lang = "en";
                        break;
                }
                objsettingsinfo.language = lang;
                isUpdated = objclscamera.Configuresettings(objsettingsinfo, ref result, ref statuscode);

                if (isUpdated)
                {
                    sbAlert.Append("Language Set to " + LanguagecomboBox.Text + " Successfully");
                }
                else
                {
                    sbAlert.Append("Error occurred in setting the Language: " + result);
                }
                sbAlert.AppendLine();

                AlertMessage = sbAlert.ToString();

                return isUpdated;
            }
            catch (Exception ex)
            {

                throw ex;
            }
        }


        private void btnSaveVideo_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            StringBuilder sb = new StringBuilder();
            try
            {

                if (ValidateVideoSettings())
                {
                    if (dtCameraList.Rows.Count > 0)
                    {
                        foreach (DataRow dr in dtCameraList.Rows)
                        {
                            string IPAddress = Convert.ToString(dr["IPAddress"]);
                            string DeviceName = Convert.ToString(dr["DeviceName"]);
                            sb.Append("Settings for Camera :" + DeviceName);
                            sb.AppendLine();

                            SetVideoSettings(IPAddress, ref AlertMessage);

                            sb.Append(AlertMessage);
                            sb.AppendLine();

                        }
                    }
                    // Show final message only if there are messages
                    if (sb.Length > 0)
                    {
                        string alertCaption = string.Empty;
                        string finalAlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref alertCaption);
                        //MessageBox.Show(sb.ToString(), alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                        using (var dlg = new AlertDialog(sb.ToString(), alertCaption))
                        {
                            dlg.ShowDialog(this);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show("Error in Save Video Settings: " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private bool ValidateVideoSettings()
        {

            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (RescomboBox.Text == "--SELECT--")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show("Please select Resolution.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }
                if (FPScomboBox.Text == "--SELECT--")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show("Please select FPS.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }
                if (BPScomboBox.Text == "--SELECT--")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show("Please select BPS.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }
                if (ModecomboBox.Text == "--SELECT--")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show("Please select Mode.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }
            return true;
        }

        private bool ValidateRecordSettings()
        {

            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (PreRecordcheckBox.Checked)
                {
                    if (PRTimecomboBox.Text == "--SELECT--")
                    {
                        AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                        MessageBox.Show("Please select PR Time.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return false;
                    }
                }
                if (IntervalcomboBox.Text == "--SELECT--")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show("Please select Interval.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }


            }
            catch (Exception ex)
            {
                throw ex;
            }
            return true;
        }

        private bool ValidateVolumeSettings()
        {

            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (VolumecomboBox.Text == "--SELECT--")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show("Please select volume.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }
            return true;
        }

        private bool ValidateETCSettings()
        {

            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                //if (LanguagecomboBox.Text == "--SELECT--")
                //{
                //    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                //    MessageBox.Show("Please select Language.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                //    return false;
                //}

                if (TimeZonecomboBox.Text == "--SELECT--")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show("Please select TimeZone.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }

                if (ZonecomboBox.Text == "--SELECT--")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show("Please select Zone.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }
            return true;
        }

        private bool ValidateLangSettings()
        {

            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                if (LanguagecomboBox.Text == "--SELECT--")
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show("Please select Language.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }
            return true;
        }

        private void btnSaveRecord_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            string strAlertMessage = string.Empty;
            StringBuilder sb = new StringBuilder();
            try
            {
                if (ValidateRecordSettings())
                {
                    if (dtCameraList.Rows.Count > 0)
                    {
                        foreach (DataRow dr in dtCameraList.Rows)
                        {
                            string IPAddress = Convert.ToString(dr["IPAddress"]);
                            string DeviceName = Convert.ToString(dr["DeviceName"]);
                            sb.Append("Settings for Camera :" + DeviceName);
                            sb.AppendLine();
                            SetRecordSettings(IPAddress, ref strAlertMessage);
                            sb.Append(strAlertMessage);
                            sb.AppendLine();
                        }
                    }
                    // Show final message only if there are messages
                    if (sb.Length > 0)
                    {
                        string alertCaption = string.Empty;
                        string finalAlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref alertCaption);
                        //MessageBox.Show(sb.ToString(), alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        using (var dlg = new AlertDialog(sb.ToString(), alertCaption))
                        {
                            dlg.ShowDialog(this);
                        }
                    }

                }
            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show("Error in Save Record Settings: " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnSaveVolume_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            string strAlertMessage = string.Empty;
            StringBuilder sb = new StringBuilder();
            try
            {
                if (ValidateVolumeSettings())
                {
                    if (dtCameraList.Rows.Count > 0)
                    {
                        foreach (DataRow dr in dtCameraList.Rows)
                        {
                            string IPAddress = Convert.ToString(dr["IPAddress"]);
                            string DeviceName = Convert.ToString(dr["DeviceName"]);
                            sb.Append("Settings for Camera :" + DeviceName);
                            sb.AppendLine();
                            SetVolumeSettings(IPAddress, ref strAlertMessage);
                            sb.Append(strAlertMessage);
                            sb.AppendLine();
                        }
                        // Show final message only if there are messages
                        if (sb.Length > 0)
                        {
                            string alertCaption = string.Empty;
                            string finalAlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref alertCaption);
                            //MessageBox.Show(sb.ToString(), alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                            using (var dlg = new AlertDialog(sb.ToString(), alertCaption))
                            {
                                dlg.ShowDialog(this);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show("Error in Save Volume Settings: " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnSaveChannel_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                //SetChannelSettings();
                AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show("Settings Saved Successfully.", AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show("Error in Save Channel Settings: " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnETCSave_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            string strAlertMessage = string.Empty;
            StringBuilder sb = new StringBuilder();
            try
            {
                AlertMessage = "Camera will restart after saving the timezone settings.Are you sure you want to continue ?";
                var result = MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);

                if (result == DialogResult.OK)
                {
                    if (ValidateETCSettings())
                    {
                        if (dtCameraList.Rows.Count > 0)
                        {
                            foreach (DataRow dr in dtCameraList.Rows)
                            {
                                string IPAddress = Convert.ToString(dr["IPAddress"]);
                                string DeviceName = Convert.ToString(dr["DeviceName"]);
                                sb.Append("Settings for Camera :" + DeviceName);
                                sb.AppendLine();
                                SetETCSettings(IPAddress, ref strAlertMessage);
                                sb.Append(strAlertMessage);
                                sb.AppendLine();
                            }
                            // Show final message only if there are messages
                            if (sb.Length > 0)
                            {
                                string alertCaption = string.Empty;
                                string finalAlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref alertCaption);
                                //MessageBox.Show(sb.ToString(), alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                                using (var dlg = new AlertDialog(sb.ToString(), alertCaption))
                                {
                                    dlg.ShowDialog(this);
                                }
                            }
                        }

                    }
                }

            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show("Error in ETC Settings: " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

        }

        private void PreRecordcheckBox_CheckedChanged(object sender, EventArgs e)
        {
            if (PreRecordcheckBox.Checked)
            {
                PRTimecomboBox.Enabled = true;
            }
            else
            {
                PRTimecomboBox.Enabled = false;
            }
        }

        private void TimeZonecomboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (TimeZonecomboBox.Text == "US")
            {
                ZonecomboBox.Enabled = true;
            }
            else
            {
                ZonecomboBox.Enabled = false;
            }

        }
        private void UpdateFPSSettings(bool preserveSelectedValue)
        {
            try
            {
                if (RescomboBox.SelectedIndex <= 0)
                    return;

                string selectedRes = RescomboBox.Text.Trim();
                string currentFPS = FPScomboBox.Text.Trim();

                DataTable dtFPS = new DataTable();
                dtFPS.Columns.Add("dictionaryentryid");
                dtFPS.Columns.Add("dictionaryentryname");

                if (selectedRes == "UHD")
                {
                    dtFPS.Rows.Add(1, "30");

                    FPScomboBox.DataSource = null;
                    FPScomboBox.DisplayMember = "dictionaryentryname";
                    FPScomboBox.ValueMember = "dictionaryentryid";
                    FPScomboBox.DataSource = dtFPS;

                    FPScomboBox.SelectedValue = 1;
                }
                else
                {
                    // For other resolutions
                    dtFPS.Rows.Add(DBNull.Value, "--SELECT--");
                    dtFPS.Rows.Add(1, "15");
                    dtFPS.Rows.Add(2, "30");
                    dtFPS.Rows.Add(3, "60");

                    FPScomboBox.DataSource = null;
                    FPScomboBox.DataSource = dtFPS;
                    FPScomboBox.DisplayMember = "dictionaryentryname";
                    FPScomboBox.ValueMember = "dictionaryentryid";

                    if (preserveSelectedValue && dtFPS.AsEnumerable()
                        .Any(r => r["dictionaryentryname"].ToString() == currentFPS))
                    {
                        FPScomboBox.Text = currentFPS;
                    }
                    else
                    {
                        FPScomboBox.SelectedIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating FPS values: " + ex.Message);
            }
        }


        private void btnLangSave_Click(object sender, EventArgs e)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            string strAlertMessage = string.Empty;
            StringBuilder sb = new StringBuilder();
            try
            {
                AlertMessage = "Camera will restart after saving the language settings.Are you sure you want to continue ?";
                var result = MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OKCancel, MessageBoxIcon.Question);

                if (result == DialogResult.OK)
                {
                    if (ValidateLangSettings())
                    {
                        if (dtCameraList.Rows.Count > 0)
                        {
                            foreach (DataRow dr in dtCameraList.Rows)
                            {
                                string IPAddress = Convert.ToString(dr["IPAddress"]);
                                string DeviceName = Convert.ToString(dr["DeviceName"]);
                                sb.Append("Settings for Camera :" + DeviceName);
                                sb.AppendLine();
                                SetLangSettings(IPAddress, ref strAlertMessage);
                                sb.Append(strAlertMessage);
                                sb.AppendLine();
                            }
                            // Show final message only if there are messages
                            if (sb.Length > 0)
                            {
                                string alertCaption = string.Empty;
                                string finalAlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref alertCaption);
                                //MessageBox.Show(sb.ToString(), alertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                                using (var dlg = new AlertDialog(sb.ToString(), alertCaption))
                                {
                                    dlg.ShowDialog(this);
                                }
                            }
                        }

                    }
                }

            }
            catch (Exception ex)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("SetupFeature", 28, "SaveSettings", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show("Error in Language Settings: " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnLangCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
