using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using ComponentFactory.Krypton.Toolkit;
using Renci.SshNet;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using static Npgsql.Replication.PgOutput.Messages.RelationMessage;

namespace AegentVMS
{
    public partial class P3000SetupFeatureForm : KryptonForm
    {
        public int DeviceTypeID { get; set; }
        public DataTable dtCameraList { get; set; }
        public int CameraCount { get; set; }
        public XmlDocument xmlSettingsDocument { get; set; }

        public P3000SetupFeatureForm()
        {
            InitializeComponent();
            ClsCommon.LoadCaption(this, UserSession.UserCaptions, "P3000SetupFeatureForm");
            string headervalue = ClsCommon.LoadFormHeaderValue("P3000SetupFeatureForm", 39, "P3000SetupFeatureForm", UserSession.UserCaptions);
            this.Text = headervalue;
            string imgFolderPath = Path.Combine(Application.StartupPath, "Images");
            string imgHome = "icon.ico";
            string homeimgPath = Path.Combine(imgFolderPath, imgHome);
            this.Icon = new Icon(homeimgPath);
            // Events
            RescomboBox.SelectedIndexChanged += RescomboBox_SelectedIndexChanged;
            PreRecordcheckBox.CheckedChanged += PreRecordcheckBox_CheckedChanged;
            TimeZonecomboBox.SelectedIndexChanged += TimeZonecomboBox_SelectedIndexChanged;

            // Form sizing
            Size = new Size(Screen.PrimaryScreen.WorkingArea.Width - 200,
                            Screen.PrimaryScreen.WorkingArea.Height - 300);
            AutoScroll = true;
        }

        private void P3000SetupFeatureForm_Load(object sender, EventArgs e)
        {
            DeviceTypeID = 13;
            LoadSettings();
            LoadDefaultSettings();
        }

        #region ===== MODELS =====

        private sealed class CameraResult
        {
            public string CameraName;
            public string IPAddress;

            public HashSet<string> Success = new HashSet<string>();
            public HashSet<string> Warnings = new HashSet<string>();
            public HashSet<string> Errors = new HashSet<string>();
        }

        private sealed class UiSnapshot
        {
            public bool SaveDefault;

            // Video
            public string Res;
            public string Fps;
            public string Bps;
            public string Mode;

            // Record
            public string Interval;
            public bool Loop;
            public bool Mute;
            public bool Voice;
            public bool Beep;
            public bool Ble;
            public bool PreRecord;
            public string PrTime;

            // Volume
            public string Volume;
            public bool Shock;

            // ETC
            public string Language;
            public string Timezone;
            public string Zone;
            public bool Silent;
            public bool AutoQR;
            public bool AutoUp;
        }

        private enum ApplyMode
        {
            VideoOnly,
            RecordOnly,
            VolumeOnly,
            EtcOnly,
            LanguageOnly,
            SaveAll
        }

        #endregion

        #region ===== BUTTON HANDLERS (MISSING BEFORE) =====

        private async void btnSaveAll_Click(object sender, EventArgs e)
        {
            await ApplyToCamerasAsync(ApplyMode.SaveAll);
        }

        private async void btnSaveVideo_Click(object sender, EventArgs e)
        {
            await ApplyToCamerasAsync(ApplyMode.VideoOnly);
        }

        private async void btnSaveRecord_Click(object sender, EventArgs e)
        {
            await ApplyToCamerasAsync(ApplyMode.RecordOnly);
        }

        private async void btnSaveVolume_Click(object sender, EventArgs e)
        {
            await ApplyToCamerasAsync(ApplyMode.VolumeOnly);
        }

        private async void btnETCSave_Click(object sender, EventArgs e)
        {
            await ApplyToCamerasAsync(ApplyMode.EtcOnly);
        }

        private async void btnLangSave_Click(object sender, EventArgs e)
        {
            await ApplyToCamerasAsync(ApplyMode.LanguageOnly);
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnLangCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        #endregion

        #region ===== APPLY PIPELINE =====

        private async Task ApplyToCamerasAsync(ApplyMode mode)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            // Confirm restart for ETC / Language / SaveAll
            if (mode == ApplyMode.EtcOnly || mode == ApplyMode.LanguageOnly || mode == ApplyMode.SaveAll)
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "Changingtimezone", UserSession.UserCaptions, ref AlertCaption);
                if (MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                    return;
                //if (MessageBox.Show(
                //        "Changing timezone or language may restart the camera. Continue?",
                //        "Confirm",
                //        MessageBoxButtons.OKCancel,
                //        MessageBoxIcon.Question) != DialogResult.OK)
                //    return;
            }

            // Validate on UI thread
            if (!ValidateForMode(mode))
                return;

            // Snapshot UI values
            UiSnapshot snap = CaptureUiSnapshot();

            // Save default settings (xml) once if needed
            if (mode == ApplyMode.SaveAll && snap.SaveDefault)
                SaveDeviceDefaultSetup();

            if (dtCameraList == null || dtCameraList.Rows.Count == 0)
                return;

            DataTable listCopy = dtCameraList.Copy();

            SetSaveButtonsEnabled(false);

            try
            {
                ConcurrentBag<CameraResult> results = new ConcurrentBag<CameraResult>();

                await Task.Run(delegate
                {
                    Parallel.ForEach(listCopy.AsEnumerable(), delegate (DataRow dr)
                    {
                        CameraResult r = new CameraResult();
                        r.IPAddress = Convert.ToString(dr["IPAddress"]);
                        r.CameraName = Convert.ToString(dr["DeviceName"]);
                        if (string.IsNullOrWhiteSpace(r.CameraName)) r.CameraName = "Unknown";

                        try
                        {
                            if (mode == ApplyMode.VideoOnly) ApplyVideo(r, snap);
                            else if (mode == ApplyMode.RecordOnly) ApplyRecord(r, snap);
                            else if (mode == ApplyMode.VolumeOnly) ApplyVolume(r, snap);
                            else if (mode == ApplyMode.EtcOnly) ApplyETC(r, snap);
                            else if (mode == ApplyMode.LanguageOnly) ApplyLanguage(r, snap);
                            else
                            {
                                ApplyVideo(r, snap);
                                ApplyRecord(r, snap);
                                ApplyVolume(r, snap);
                                ApplyETC(r, snap);
                            }
                        }
                        catch (Exception ex)
                        {
                            r.Errors.Add("Exception: " + ex.Message);
                        }

                        if (r.Success.Count > 0 || r.Warnings.Count > 0 || r.Errors.Count > 0)
                            results.Add(r);
                    });
                });

                if (results.Count > 0)
                {
                    string caption = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 27, "PopupSettings", UserSession.UserCaptions, ref AlertCaption);
                    string msg = BuildFinalMessage(results.OrderBy(x => x.CameraName));

                    using (var dlg = new AlertDialog(msg, caption))
                    {
                        dlg.ShowDialog(this);
                    }
                }

                if (mode == ApplyMode.SaveAll)
                    Close();
            }
            finally
            {
                SetSaveButtonsEnabled(true);
            }
        }

        #endregion

        #region ===== APPLY METHODS =====

        private void ApplyVideo(CameraResult r, UiSnapshot s)
        {
            CameraSettings cam = NewCameraSettings(r.IPAddress);
            AdminSet(cam, r);

            // resolution
            int w, h;
            GetResolution(s.Res, out w, out h);
            string resolution = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Resolution", UserSession.UserCaptions);
            string setTo = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "SetTo", UserSession.UserCaptions);

            cam.SettingType = "resolution-set";
            cam.width = w;
            cam.height = h;
            AddResultLine(r, resolution, setTo + s.Res, Configure(cam), GetLastResultText);

            string FPS = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "FPS", UserSession.UserCaptions);
            // fps
            cam.SettingType = "fps-set";
            cam.fps = s.Fps;
            AddResultLine(r, FPS, setTo + s.Fps, Configure(cam), GetLastResultText);
            string BPS = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "BPS", UserSession.UserCaptions);
            // bps
            cam.SettingType = "bps-set";
            cam.bps = ComputeBps(s.Res, s.Fps, s.Bps);
            AddResultLine(r, BPS, setTo + s.Bps, Configure(cam), GetLastResultText);
            string Mode = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Mode", UserSession.UserCaptions);
            // mode
            cam.SettingType = "mode-set";
            cam.Mode = s.Mode;
            AddResultLine(r, Mode, setTo + s.Mode, Configure(cam), GetLastResultText);
        }

        private void ApplyRecord(CameraResult r, UiSnapshot s)
        {
            CameraSettings cam = NewCameraSettings(r.IPAddress);
            AdminSet(cam, r);
            string interval = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Interval", UserSession.UserCaptions);
            string setTo = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "SetTo", UserSession.UserCaptions);

            cam.SettingType = "interval-set";
            cam.interval = (s.Interval == "5MIN") ? "300000" : "600000";
            AddResultLine(r, interval, setTo + s.Interval, Configure(cam), GetLastResultText);

            string loop = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Loop", UserSession.UserCaptions);

            cam.SettingType = "loop-set";
            cam.Enable = s.Loop ? "true" : "false";
            AddResultLine(r, loop, setTo + s.Loop, Configure(cam), GetLastResultText);

            string mute = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Mute", UserSession.UserCaptions);

            cam.SettingType = "mute-set";
            cam.Enable = s.Mute ? "true" : "false";
            AddResultLine(r, mute, setTo + s.Mute, Configure(cam), GetLastResultText);

            string voice = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Voice", UserSession.UserCaptions);

            cam.SettingType = "voice-set";
            cam.Enable = s.Voice ? "true" : "false";
            AddResultLine(r, voice, setTo + s.Voice, Configure(cam), GetLastResultText);

            string BLESync = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "BLESync", UserSession.UserCaptions);

            cam.SettingType = "blesync-set";
            cam.Enable = s.Ble ? "true" : "false";
            AddResultLine(r, BLESync, setTo + s.Ble, Configure(cam), GetLastResultText);

            string prerecord = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Prerecord", UserSession.UserCaptions);

            cam.SettingType = "prerecord-set";
            cam.Enable = s.PreRecord ? "true" : "false";
            bool ok = Configure(cam);
            AddResultLine(r, prerecord, setTo + s.PreRecord, ok, GetLastResultText);

            if (ok && s.PreRecord && !string.IsNullOrWhiteSpace(s.PrTime) && s.PrTime != "--SELECT--")
            {
                string prerecordDuration = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "PrerecordDuration", UserSession.UserCaptions);

                cam.SettingType = "prerecordduration-set";
                cam.prerecord = s.PrTime;
                AddResultLine(r, prerecordDuration, setTo + s.PrTime, Configure(cam), GetLastResultText);
            }
        }

        private void ApplyVolume(CameraResult r, UiSnapshot s)
        {
            CameraSettings cam = NewCameraSettings(r.IPAddress);
            AdminSet(cam, r);

            string volume = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Volume", UserSession.UserCaptions);
            string setTo = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "SetTo", UserSession.UserCaptions);


            cam.SettingType = "volume-set";
            cam.interval = s.Volume;
            AddResultLine(r, volume, setTo + s.Volume, Configure(cam), GetLastResultText);

            string shock = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Shock", UserSession.UserCaptions);

            cam.SettingType = "shock-set";
            cam.Enable = s.Shock ? "true" : "false";
            AddResultLine(r, shock, setTo + s.Shock, Configure(cam), GetLastResultText);
        }

        private void ApplyETC(CameraResult r, UiSnapshot s)
        {
            CameraSettings cam = NewCameraSettings(r.IPAddress);
            AdminSet(cam, r);

            string silent = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Silent", UserSession.UserCaptions);
            string setTo = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "SetTo", UserSession.UserCaptions);


            cam.SettingType = "silent-set";
            cam.Enable = s.Silent ? "true" : "false";
            AddResultLine(r, silent, setTo + s.Silent, Configure(cam), GetLastResultText);

            string autoQR = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "AutoQR", UserSession.UserCaptions);

            cam.SettingType = "autoqr-set";
            cam.Enable = s.AutoQR ? "true" : "false";
            AddResultLine(r, autoQR, setTo + s.AutoQR, Configure(cam), GetLastResultText);

            string tzValue = ComputeTimezoneValue(s.Timezone, s.Zone);
            if (!string.IsNullOrEmpty(tzValue))
            {
                string timezone = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Timezone", UserSession.UserCaptions);

                cam.SettingType = "timezone-set";
                cam.timezone = tzValue;
                AddResultLine(r, timezone, setTo + tzValue, Configure(cam), GetLastResultText);
            }
        }

        private void ApplyLanguage(CameraResult r, UiSnapshot s)
        {
            CameraSettings cam = NewCameraSettings(r.IPAddress);
            AdminSet(cam, r);

            string language = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Language", UserSession.UserCaptions);
            string setTo = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "SetTo", UserSession.UserCaptions);


            cam.SettingType = "language-set";
            cam.language = (s.Language == "KOREAN") ? "ko" : "en";
            AddResultLine(r, language, setTo + s.Language, Configure(cam), GetLastResultText);
        }

        #endregion

        #region ===== CAMERA API HELPERS =====

        private string _lastResultText = "";

        private string GetLastResultText()
        {
            return _lastResultText;
        }

        private CameraSettings NewCameraSettings(string ip)
        {
            return new CameraSettings
            {
                AccessToken = UserSession.P3000AccessToken,
                IPAddress = ip,
                Enable = "true"
            };
        }

        private void AdminSet(CameraSettings cam, CameraResult r)
        {
            string adminSet = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "AdminSet", UserSession.UserCaptions);
           
            cam.SettingType = "admin-set";
            bool ok = Configure(cam);
            if (!ok)
                r.Errors.Add(adminSet+ _lastResultText);
        }

        private bool Configure(CameraSettings cam)
        {
            ClsCameraSettings api = new ClsCameraSettings();
            string result = string.Empty;
            int status = 0;

            bool ok = api.Configuresettings(cam, ref result, ref status);
            _lastResultText = result ?? string.Empty;
            return ok;
        }

        private void AddResultLine(CameraResult r, string settingName, string okText, bool ok, Func<string> errorProvider)
        {
            if (ok)
            {
                r.Success.Add(settingName + " " + okText);
                return;
            }

            string generalError = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "GeneralError", UserSession.UserCaptions);
            string already = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Already", UserSession.UserCaptions);


            string err = (errorProvider != null) ? errorProvider() : "";
            if (string.IsNullOrWhiteSpace(err))
                err = generalError;

            string lower = err.ToLowerInvariant();
            if (lower.Contains(already))
                r.Warnings.Add(settingName + ": " + err);
            else
                r.Errors.Add(settingName + ": " + err);
        }

        #endregion

        #region ===== UTILITIES =====

        private void GetResolution(string res, out int w, out int h)
        {
            w = 1280;
            h = 720;

            if (res == "UHD") { w = 3840; h = 2160; }
            else if (res == "QHD") { w = 2560; h = 1440; }
            else if (res == "FHD") { w = 1920; h = 1080; }
            else if (res == "HD") { w = 1280; h = 720; }
        }

        private string ComputeBps(string res, string fps, string bps)
        {
            string val = "8000000";

            if (res == "UHD")
            {
                if (bps == "HIGH") val = "45000000";
                else if (bps == "MID") val = "30000000";
                else if (bps == "LOW") val = "15000000";
                else if (bps == "MIN") val = "4000000";
            }
            else if (res == "QHD")
            {
                if (fps == "15")
                {
                    if (bps == "HIGH") val = "15000000";
                    else if (bps == "MID") val = "10000000";
                    else if (bps == "LOW") val = "5000000";
                    else if (bps == "MIN") val = "2000000";
                }
                else if (fps == "30")
                {
                    if (bps == "HIGH") val = "30000000";
                    else if (bps == "MID") val = "20000000";
                    else if (bps == "LOW") val = "10000000";
                    else if (bps == "MIN") val = "3000000";

                }
                else if (fps == "60")
                {
                    if (bps == "HIGH") val = "45000000";
                    else if (bps == "MID") val = "30000000";
                    else if (bps == "LOW") val = "15000000";
                    else if (bps == "MIN") val = "4000000";
                }
                   
            }
            else if (res == "FHD")
            {
                if (fps == "15")
                {
                    if (bps == "HIGH") val = "10000000";
                    else if (bps == "MID") val = "6000000";
                    else if (bps == "LOW") val = "4000000";
                    else if (bps == "MIN") val = "1000000";
                }
                else if (fps == "30")
                {
                    if (bps == "HIGH") val = "20000000";
                    else if (bps == "MID") val = "12000000";
                    else if (bps == "LOW") val = "8000000";
                    else if (bps == "MIN") val = "2000000";

                }
                else if (fps == "60")
                {
                    if (bps == "HIGH") val = "30000000";
                    else if (bps == "MID") val = "20000000";
                    else if (bps == "LOW") val = "10000000";
                    else if (bps == "MIN") val = "3000000";
                }
            }
            else if (res == "HD")
            {
                if (fps == "15")
                {
                    if (bps == "HIGH") val = "6000000";
                    else if (bps == "MID") val = "4000000";
                    else if (bps == "LOW") val = "2000000";
                    else if (bps == "MIN") val = "1000000";
                }
                else if (fps == "30")
                {
                    if (bps == "HIGH") val = "12000000";
                    else if (bps == "MID") val = "8000000";
                    else if (bps == "LOW") val = "4000000";
                    else if (bps == "MIN") val = "1000000";

                }
                else if (fps == "60")
                {
                    if (bps == "HIGH") val = "20000000";
                    else if (bps == "MID") val = "12000000";
                    else if (bps == "LOW") val = "8000000";
                    else if (bps == "MIN") val = "2000000";
                }
            }

            return val;
        }

        private string ComputeTimezoneValue(string timezone, string zone)
        {
            if (timezone == "US")
            {
                if (zone == "NEWYORK") return "America/New_York";
                if (zone == "LA") return "America/Los_Angeles";
                if (zone == "CHICAGO") return "America/Chicago";
                if (zone == "DENVER") return "America/Denver";
                if (zone == "HONOLULU") return "Pacific/Honolulu";
                if (zone == "ANCHOR") return "America/Anchorage";
                return string.Empty;
            }

            if (timezone == "KOREA") return "Asia/Seoul";
            if (timezone == "JAPAN") return "Asia/Tokyo";

            return string.Empty;
        }

        private UiSnapshot CaptureUiSnapshot()
        {
            UiSnapshot s = new UiSnapshot();

            s.SaveDefault = DefaultCheckBox.Checked;

            s.Res = RescomboBox.Text;
            s.Fps = FPScomboBox.Text;
            s.Bps = BPScomboBox.Text;
            s.Mode = ModecomboBox.Text;

            s.Interval = IntervalcomboBox.Text;
            s.Loop = LoopcheckBox.Checked;
            s.Mute = MutecheckBox.Checked;
            s.Voice = VoicecheckBox.Checked;
            s.Beep = BeepCheckBox.Checked;
            s.Ble = BLECheckBox.Checked;
            s.PreRecord = PreRecordcheckBox.Checked;
            s.PrTime = PRTimecomboBox.Text;

            s.Volume = VolumecomboBox.Text;
            s.Shock = ShockcheckBox.Checked;

            s.Language = LanguagecomboBox.Text;
            s.Timezone = TimeZonecomboBox.Text;
            s.Zone = ZonecomboBox.Text;
            s.Silent = SilentCheckBox.Checked;
            s.AutoQR = AutoQRcheckBox.Checked;
            s.AutoUp = AutoUpcheckBox.Checked;

            return s;
        }

        private string BuildFinalMessage(IEnumerable<CameraResult> results)
        {
            StringBuilder sb = new StringBuilder();

            foreach (CameraResult r in results)
            {
                string settingsMsg = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "SettingsMsg", UserSession.UserCaptions);

                sb.AppendLine(settingsMsg + r.CameraName + " (" + r.IPAddress + ")");
                sb.AppendLine(new string('-', 55));

                foreach (string s in r.Success) sb.AppendLine("✔ " + s);
                foreach (string w in r.Warnings) sb.AppendLine("⚠ " + w);
                foreach (string e in r.Errors) sb.AppendLine("❌ " + e);

                sb.AppendLine();
            }

            return sb.ToString();
        }


        #endregion

        #region ===== VALIDATION =====

        private bool ValidateForMode(ApplyMode mode)
        {
            if (mode == ApplyMode.VideoOnly)
                return ValidateVideoSettings();

            if (mode == ApplyMode.RecordOnly)
                return ValidateRecordSettings();

            if (mode == ApplyMode.VolumeOnly)
                return ValidateVolumeSettings();

            if (mode == ApplyMode.EtcOnly)
                return ValidateETCSettings();

            if (mode == ApplyMode.LanguageOnly)
                return ValidateLangSettings();

            // SaveAll
            return ValidateVideoSettings()
                && ValidateRecordSettings()
                && ValidateVolumeSettings()
                && ValidateETCSettings();
        }

        private bool ValidateVideoSettings()
        {
           
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            if (RescomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidateResolution", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
              //  MessageBox.Show("Please select Resolution.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (FPScomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidateFPS", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

              //  MessageBox.Show("Please select FPS.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (BPScomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidateBPS", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
             //   MessageBox.Show("Please select BPS.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (ModecomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidateMode", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
              //  MessageBox.Show("Please select Mode.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            return true;
        }

        private bool ValidateRecordSettings()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
         
            if (IntervalcomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidateInterval", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

              //  MessageBox.Show("Please select Interval.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            if (PreRecordcheckBox.Checked && PRTimecomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidatePRTime", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

               // MessageBox.Show("Please select PR Time.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            return true;
        }

        private bool ValidateVolumeSettings()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            if (VolumecomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidateVolume", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

               // MessageBox.Show("Please select volume.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            return true;
        }

        private bool ValidateETCSettings()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            if (TimeZonecomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidateTimeZone", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                //  MessageBox.Show("Please select TimeZone.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            if (TimeZonecomboBox.Text == "US" && ZonecomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidateZone", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
             //   MessageBox.Show("Please select Zone.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            return true;
        }

        private bool ValidateLangSettings()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            if (LanguagecomboBox.Text == "--SELECT--")
            {
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "ValidateLanguage", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
               // MessageBox.Show("Please select Language.", cap, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            return true;
        }

        #endregion

        #region ===== UI EVENTS =====

        private void PreRecordcheckBox_CheckedChanged(object sender, EventArgs e)
        {
            PRTimecomboBox.Enabled = PreRecordcheckBox.Checked;
        }

        private void TimeZonecomboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            ZonecomboBox.Enabled = (TimeZonecomboBox.Text == "US");
        }

        private void RescomboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateFPSSettings(false);
        }

        private void UpdateFPSSettings(bool preserveSelectedValue)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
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
                    dtFPS.Rows.Add(DBNull.Value, "--SELECT--");
                    dtFPS.Rows.Add(1, "15");
                    dtFPS.Rows.Add(2, "30");
                    dtFPS.Rows.Add(3, "60");

                    FPScomboBox.DataSource = null;
                    FPScomboBox.DataSource = dtFPS;
                    FPScomboBox.DisplayMember = "dictionaryentryname";
                    FPScomboBox.ValueMember = "dictionaryentryid";

                    if (preserveSelectedValue
                        && dtFPS.AsEnumerable().Any(r => r["dictionaryentryname"].ToString() == currentFPS))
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
                AlertMessage = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, "UpdateFPSSettingsError", UserSession.UserCaptions, ref AlertCaption);
                MessageBox.Show(AlertMessage + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                //MessageBox.Show("Error updating FPS values: " + ex.Message);
            }
        }

        private void SetSaveButtonsEnabled(bool enabled)
        {
            btnSaveAll.Enabled = enabled;
            btnSaveVideo.Enabled = enabled;
            btnSaveRecord.Enabled = enabled;
            btnSaveVolume.Enabled = enabled;
            btnETCSave.Enabled = enabled;
            btnLangSave.Enabled = enabled;
        }

        #endregion

        #region ===== LOAD / BIND / DEFAULT XML =====

        private void LoadSettings()
        {
            AegentBusinessAccess commonService =
                new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            DataTable dtSettings = commonService.GetCameraSettings(DeviceTypeID);
            if (dtSettings == null || dtSettings.Rows.Count == 0)
                return;

            BindComboBoxByCategory(dtSettings, "RES", RescomboBox);
            BindComboBoxByCategory(dtSettings, "FPS", FPScomboBox);
            BindComboBoxByCategory(dtSettings, "BPS", BPScomboBox);
            BindComboBoxByCategory(dtSettings, "MODE", ModecomboBox);
            BindComboBoxByCategory(dtSettings, "INTVL", IntervalcomboBox);
            BindComboBoxByCategory(dtSettings, "PRTIME", PRTimecomboBox);
            BindComboBoxByCategory(dtSettings, "VOLUME", VolumecomboBox);
            BindComboBoxByCategory(dtSettings, "LANGUAGE", LanguagecomboBox);
            BindComboBoxByCategory(dtSettings, "TIMEZONE", TimeZonecomboBox);
            BindComboBoxByCategory(dtSettings, "USZONE", ZonecomboBox);
        }

        private void BindComboBoxByCategory(DataTable dtSettings, string category, KryptonComboBox comboBox)
        {
            DataView dv = new DataView(dtSettings);
            dv.RowFilter = "category = '" + category + "'";
            DataTable dt = dv.ToTable();

            DataRow newRow = dt.NewRow();
            newRow["dictionaryentryid"] = DBNull.Value;
            newRow["dictionaryentryname"] = "--SELECT--";
            newRow["category"] = DBNull.Value;
            dt.Rows.InsertAt(newRow, 0);

            comboBox.DataSource = null;
            comboBox.Items.Clear();
            comboBox.DataSource = dt;
            comboBox.DisplayMember = "dictionaryentryname";
            comboBox.ValueMember = "dictionaryentryid";
            comboBox.SelectedIndex = 0;
        }

        private void LoadDefaultSettings()
        {
            AegentBusinessAccess commonService =
                new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            DataTable dtSettings = commonService.GetDeviceDefaultSettings(UserSession.CustomerID, DeviceTypeID);
            if (dtSettings == null || dtSettings.Rows.Count == 0)
                return;

            string defaultdata = Convert.ToString(dtSettings.Rows[0]["devicedata"]);
            if (string.IsNullOrWhiteSpace(defaultdata))
                return;

            XmlDocument doc = new XmlDocument();
            doc.LoadXml(defaultdata);
            xmlSettingsDocument = doc;

            XmlNode videoDetailsNode = doc.SelectSingleNode("/DeviceSettings/video");
            if (videoDetailsNode != null)
            {
                SetComboBoxSelectedText(RescomboBox, videoDetailsNode.SelectSingleNode("res"));
                SetComboBoxSelectedText(FPScomboBox, videoDetailsNode.SelectSingleNode("fps"));
                SetComboBoxSelectedText(BPScomboBox, videoDetailsNode.SelectSingleNode("bps"));
                SetComboBoxSelectedText(ModecomboBox, videoDetailsNode.SelectSingleNode("mode"));
                UpdateFPSSettings(true);
            }

            XmlNode recordDetailsNode = doc.SelectSingleNode("/DeviceSettings/record");
            if (recordDetailsNode != null)
            {
                XmlNode intvlNode = recordDetailsNode.SelectSingleNode("intvl");
                if (intvlNode != null) IntervalcomboBox.Text = intvlNode.InnerText.Trim();

                LoopcheckBox.Checked = ParseBoolFromZeroOne(recordDetailsNode.SelectSingleNode("loop"));
                MutecheckBox.Checked = ParseBoolFromZeroOne(recordDetailsNode.SelectSingleNode("mute"));
                VoicecheckBox.Checked = ParseBoolFromZeroOne(recordDetailsNode.SelectSingleNode("voice"));
                BeepCheckBox.Checked = ParseBoolFromZeroOne(recordDetailsNode.SelectSingleNode("beep"));
                BLECheckBox.Checked = ParseBoolFromZeroOne(recordDetailsNode.SelectSingleNode("blesync"));

                PreRecordcheckBox.Checked = ParseBoolFromZeroOne(recordDetailsNode.SelectSingleNode("prerec"));
                XmlNode prtimeNode = recordDetailsNode.SelectSingleNode("prtime");

                PRTimecomboBox.Enabled = PreRecordcheckBox.Checked;
                if (PreRecordcheckBox.Checked && prtimeNode != null)
                    PRTimecomboBox.Text = prtimeNode.InnerText.Trim();
            }

            XmlNode volumeNode = doc.SelectSingleNode("/DeviceSettings/volume");
            if (volumeNode != null)
                VolumecomboBox.Text = volumeNode.InnerText.Trim();

            XmlNode etcDetailsNode = doc.SelectSingleNode("/DeviceSettings/etc");
            if (etcDetailsNode != null)
            {
                XmlNode languageNode = etcDetailsNode.SelectSingleNode("language");
                if (languageNode != null) LanguagecomboBox.Text = languageNode.InnerText.Trim();

                SetComboBoxSelectedText(TimeZonecomboBox, etcDetailsNode.SelectSingleNode("timezone"));
                SetComboBoxSelectedText(ZonecomboBox, etcDetailsNode.SelectSingleNode("subzone"));

                ZonecomboBox.Enabled = (TimeZonecomboBox.Text == "US");
                SilentCheckBox.Checked = ParseBoolFromZeroOne(etcDetailsNode.SelectSingleNode("silent"));
                AutoQRcheckBox.Checked = ParseBoolFromZeroOne(etcDetailsNode.SelectSingleNode("autoqr"));
                AutoUpcheckBox.Checked = ParseBoolFromZeroOne(etcDetailsNode.SelectSingleNode("autoup"));
            }
        }

        private bool ParseBoolFromZeroOne(XmlNode node)
        {
            if (node == null) return false;
            string val = (node.InnerText ?? "").Trim().ToLowerInvariant();
            if (val == "1" || val == "true") return true;
            if (val == "0" || val == "false") return false;
            return false;
        }

        private void SetComboBoxSelectedText(KryptonComboBox comboBox, XmlNode node)
        {
            if (node == null) return;
            string text = node.InnerText == null ? "" : node.InnerText.Trim();
            if (string.IsNullOrEmpty(text)) return;
            comboBox.Text = text;
        }

        private string BoolToZeroOne(bool v)
        {
            return v ? "1" : "0";
        }

        private void UpdateOrCreateNode(XmlNode parentNode, string childName, string newValue)
        {
            XmlNode childNode = parentNode.SelectSingleNode(childName);
            if (childNode == null)
            {
                childNode = parentNode.OwnerDocument.CreateElement(childName);
                parentNode.AppendChild(childNode);
            }
            childNode.InnerText = newValue ?? "";
        }

        private bool SaveDeviceDefaultSetup()
        {
            try
            {
                if (xmlSettingsDocument == null)
                    xmlSettingsDocument = new XmlDocument();

                // Ensure root exists
                if (xmlSettingsDocument.DocumentElement == null)
                {
                    xmlSettingsDocument.LoadXml("<DeviceSettings></DeviceSettings>");
                }

                XmlNode root = xmlSettingsDocument.SelectSingleNode("/DeviceSettings");
                if (root == null)
                    return false;

                // VIDEO
                XmlNode videoNode = xmlSettingsDocument.SelectSingleNode("/DeviceSettings/video");
                if (videoNode == null)
                {
                    videoNode = xmlSettingsDocument.CreateElement("video");
                    root.AppendChild(videoNode);
                }
                UpdateOrCreateNode(videoNode, "res", RescomboBox.Text == "--SELECT--" ? "" : RescomboBox.Text);
                UpdateOrCreateNode(videoNode, "fps", FPScomboBox.Text == "--SELECT--" ? "" : FPScomboBox.Text);
                UpdateOrCreateNode(videoNode, "bps", BPScomboBox.Text == "--SELECT--" ? "" : BPScomboBox.Text);
                UpdateOrCreateNode(videoNode, "mode", ModecomboBox.Text == "--SELECT--" ? "" : ModecomboBox.Text);

                // RECORD
                XmlNode recordNode = xmlSettingsDocument.SelectSingleNode("/DeviceSettings/record");
                if (recordNode == null)
                {
                    recordNode = xmlSettingsDocument.CreateElement("record");
                    root.AppendChild(recordNode);
                }
                UpdateOrCreateNode(recordNode, "intvl", IntervalcomboBox.Text == "--SELECT--" ? "" : IntervalcomboBox.Text);
                UpdateOrCreateNode(recordNode, "loop", BoolToZeroOne(LoopcheckBox.Checked));
                UpdateOrCreateNode(recordNode, "mute", BoolToZeroOne(MutecheckBox.Checked));
                UpdateOrCreateNode(recordNode, "voice", BoolToZeroOne(VoicecheckBox.Checked));
                UpdateOrCreateNode(recordNode, "beep", BoolToZeroOne(BeepCheckBox.Checked));
                UpdateOrCreateNode(recordNode, "blesync", BoolToZeroOne(BLECheckBox.Checked));
                UpdateOrCreateNode(recordNode, "prerec", BoolToZeroOne(PreRecordcheckBox.Checked));
                if (PreRecordcheckBox.Checked)
                    UpdateOrCreateNode(recordNode, "prtime", PRTimecomboBox.Text == "--SELECT--" ? "" : PRTimecomboBox.Text);

                // VOLUME
                XmlNode volumeNode = xmlSettingsDocument.SelectSingleNode("/DeviceSettings/volume");
                if (volumeNode == null)
                {
                    volumeNode = xmlSettingsDocument.CreateElement("volume");
                    root.AppendChild(volumeNode);
                }
                volumeNode.InnerText = VolumecomboBox.Text == "--SELECT--" ? "" : VolumecomboBox.Text;

                // ETC
                XmlNode etcNode = xmlSettingsDocument.SelectSingleNode("/DeviceSettings/etc");
                if (etcNode == null)
                {
                    etcNode = xmlSettingsDocument.CreateElement("etc");
                    root.AppendChild(etcNode);
                }
                UpdateOrCreateNode(etcNode, "language", LanguagecomboBox.Text == "--SELECT--" ? "" : LanguagecomboBox.Text);
                UpdateOrCreateNode(etcNode, "timezone", TimeZonecomboBox.Text == "--SELECT--" ? "" : TimeZonecomboBox.Text);
                if (TimeZonecomboBox.Text == "US")
                    UpdateOrCreateNode(etcNode, "subzone", ZonecomboBox.Text == "--SELECT--" ? "" : ZonecomboBox.Text);

                UpdateOrCreateNode(etcNode, "silent", BoolToZeroOne(SilentCheckBox.Checked));
                UpdateOrCreateNode(etcNode, "autoqr", BoolToZeroOne(AutoQRcheckBox.Checked));
                UpdateOrCreateNode(etcNode, "autoup", BoolToZeroOne(AutoUpcheckBox.Checked));

                string devicedata = xmlSettingsDocument.OuterXml;

                AegentBusinessAccess commonService =
                    new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

                return commonService.SaveDefaultDeviceSettings(UserSession.CustomerID, DeviceTypeID, devicedata);
            }
            catch
            {
                return false;
            }
        }

        #endregion
    }
}
