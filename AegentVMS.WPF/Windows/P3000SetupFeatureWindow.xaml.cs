using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Xml;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;

namespace AegentVMS.WPF.Windows
{
    public partial class P3000SetupFeatureWindow : Window
    {
        // ── Public properties — set by caller ─────────────────────────────
        public DataTable SelectedCameras { get; set; } = new DataTable();

        // ── Private state ─────────────────────────────────────────────────
        private readonly AegentBusinessAccess _biz;
        private XmlDocument? _xmlSettingsDocument;
        private const int DeviceTypeID = 13;
        private string _lastResultText = string.Empty;

        // ── Apply modes (mirrors WinForms enum) ────────────────────────────
        private enum ApplyMode { VideoOnly, RecordOnly, VolumeOnly, EtcOnly, LanguageOnly, SaveAll }

        // ── Camera result (mirrors WinForms sealed class) ─────────────────
        private class CameraResult
        {
            public string CameraName = string.Empty;
            public string IPAddress  = string.Empty;
            public HashSet<string> Success  = new();
            public HashSet<string> Warnings = new();
            public HashSet<string> Errors   = new();
        }

        // ── UI snapshot ───────────────────────────────────────────────────
        private class UiSnapshot
        {
            public bool   SaveDefault;
            public string Res = "--SELECT--", Fps = "--SELECT--", Bps = "--SELECT--", Mode = "--SELECT--";
            public string Interval = "--SELECT--";
            public bool   Loop, Mute, Voice, Beep, Ble, PreRecord;
            public string PrTime = "--SELECT--";
            public string Volume = "--SELECT--";
            public bool   Shock;
            public string Language = "--SELECT--", Timezone = "--SELECT--", Zone = "--SELECT--";
            public bool   Silent, AutoQR, AutoUp;
        }

        // ── Constructor ───────────────────────────────────────────────────
        public P3000SetupFeatureWindow()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            // Load captions
            try
            {
                if (UserSession.UserCaptions != null)
                {
                    ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "P3000SetupFeatureForm");
                    string hdr = ClsCommon.LoadFormHeaderValueWPF(
                        "P3000SetupFeatureForm", "P3000SetupFeatureForm", UserSession.UserCaptions);
                  Title= hdr;
                }
            }
            catch { /* captions not critical */ }
        }

        // ── Loaded ────────────────────────────────────────────────────────
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                LoadSettings();
                LoadDefaultSettings();
            }
            catch (Exception ex)
            {
                _biz.LogError("P3000SetupFeatureWindow.Window_Loaded: " + ex.Message);
            }
        }

        // ── Load combo data from DB ────────────────────────────────────────
        private void LoadSettings()
        {
            DataTable dtSettings = _biz.GetCameraSettings(DeviceTypeID);
            if (dtSettings == null || dtSettings.Rows.Count == 0) return;

            BindCombo(dtSettings, "RES",      RescomboBox);
            BindCombo(dtSettings, "FPS",      FPScomboBox);
            BindCombo(dtSettings, "BPS",      BPScomboBox);
            BindCombo(dtSettings, "MODE",     ModecomboBox);
            BindCombo(dtSettings, "INTVL",    IntervalcomboBox);
            BindCombo(dtSettings, "PRTIME",   PRTimecomboBox);
            BindCombo(dtSettings, "VOLUME",   VolumecomboBox);
            BindCombo(dtSettings, "LANGUAGE", LanguagecomboBox);
            BindCombo(dtSettings, "TIMEZONE", TimeZonecomboBox);
            BindCombo(dtSettings, "USZONE",   ZonecomboBox);
        }

        private void BindCombo(DataTable dtAll, string category, ComboBox combo)
        {
            var items = new List<string> { "--SELECT--" };
            DataView dv = new DataView(dtAll) { RowFilter = $"category = '{category}'" };
            foreach (DataRowView rv in dv)
                items.Add(rv["dictionaryentryname"]?.ToString() ?? string.Empty);

            combo.ItemsSource = items;
            combo.SelectedIndex = 0;
        }

        // ── Load default XML settings from DB ─────────────────────────────
        private void LoadDefaultSettings()
        {
            DataTable dt = _biz.GetDeviceDefaultSettings(UserSession.CustomerID, DeviceTypeID);
            if (dt == null || dt.Rows.Count == 0) return;

            string xml = Convert.ToString(dt.Rows[0]["devicedata"]);
            if (string.IsNullOrWhiteSpace(xml)) return;

            XmlDocument doc = new XmlDocument();
            doc.LoadXml(xml);
            _xmlSettingsDocument = doc;

            // Video
            XmlNode? video = doc.SelectSingleNode("/DeviceSettings/video");
            if (video != null)
            {
                SetCombo(RescomboBox,  video.SelectSingleNode("res"));
                SetCombo(FPScomboBox,  video.SelectSingleNode("fps"));
                SetCombo(BPScomboBox,  video.SelectSingleNode("bps"));
                SetCombo(ModecomboBox, video.SelectSingleNode("mode"));
                UpdateFPSForResolution(preserveValue: true);
            }

            // Record
            XmlNode? record = doc.SelectSingleNode("/DeviceSettings/record");
            if (record != null)
            {
                SetCombo(IntervalcomboBox, record.SelectSingleNode("intvl"));
                LoopcheckBox.IsChecked     = ParseBool(record.SelectSingleNode("loop"));
                MutecheckBox.IsChecked     = ParseBool(record.SelectSingleNode("mute"));
                VoicecheckBox.IsChecked    = ParseBool(record.SelectSingleNode("voice"));
                BeepcheckBox.IsChecked     = ParseBool(record.SelectSingleNode("beep"));
                BLECheckBox.IsChecked      = ParseBool(record.SelectSingleNode("blesync"));
                PreRecordcheckBox.IsChecked= ParseBool(record.SelectSingleNode("prerec"));
                PRTimecomboBox.IsEnabled   = PreRecordcheckBox.IsChecked == true;
                if (PreRecordcheckBox.IsChecked == true)
                    SetCombo(PRTimecomboBox, record.SelectSingleNode("prtime"));
            }

            // Volume
            XmlNode? vol = doc.SelectSingleNode("/DeviceSettings/volume");
            if (vol != null) SetComboText(VolumecomboBox, vol.InnerText?.Trim());

            // ETC
            XmlNode? etc = doc.SelectSingleNode("/DeviceSettings/etc");
            if (etc != null)
            {
                SetCombo(TimeZonecomboBox, etc.SelectSingleNode("timezone"));
                SetCombo(ZonecomboBox,     etc.SelectSingleNode("subzone"));
                ZonecomboBox.IsEnabled     = GetComboText(TimeZonecomboBox) == "US";
                lblSilent.IsChecked   = ParseBool(etc.SelectSingleNode("silent"));
                lblAutoQR.IsChecked   = ParseBool(etc.SelectSingleNode("autoqr"));
                lblAutoUP.IsChecked   = ParseBool(etc.SelectSingleNode("autoup"));
                SetComboText(LanguagecomboBox, etc.SelectSingleNode("language")?.InnerText?.Trim());
            }
        }

        // ── UI Events ─────────────────────────────────────────────────────
        private void RescomboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
            => UpdateFPSForResolution(preserveValue: false);

        private void PreRecord_Changed(object sender, RoutedEventArgs e)
            => PRTimecomboBox.IsEnabled = PreRecordcheckBox.IsChecked == true;

        private void TimeZone_SelectionChanged(object sender, SelectionChangedEventArgs e)
            => ZonecomboBox.IsEnabled = GetComboText(TimeZonecomboBox) == "US";

        private void UpdateFPSForResolution(bool preserveValue)
        {
            if (RescomboBox.SelectedIndex <= 0) return;
            string res = GetComboText(RescomboBox);
            string cur = GetComboText(FPScomboBox);

            if (res == "UHD")
            {
                FPScomboBox.ItemsSource = new List<string> { "30" };
                FPScomboBox.SelectedIndex = 0;
            }
            else
            {
                var fps = new List<string> { "--SELECT--", "15", "30", "60" };
                FPScomboBox.ItemsSource = fps;
                if (preserveValue && fps.Contains(cur))
                    FPScomboBox.SelectedItem = cur;
                else
                    FPScomboBox.SelectedIndex = 0;
            }
        }

        // ── Button handlers ───────────────────────────────────────────────
        private async void btnSaveVideo_Click(object sender, RoutedEventArgs e)
            => await ApplyAsync(ApplyMode.VideoOnly);

        private async void btnSaveRecord_Click(object sender, RoutedEventArgs e)
            => await ApplyAsync(ApplyMode.RecordOnly);

        private async void btnSaveVolume_Click(object sender, RoutedEventArgs e)
            => await ApplyAsync(ApplyMode.VolumeOnly);

        private async void btnETCSave_Click(object sender, RoutedEventArgs e)
            => await ApplyAsync(ApplyMode.EtcOnly);

        private async void btnLangSave_Click(object sender, RoutedEventArgs e)
            => await ApplyAsync(ApplyMode.LanguageOnly);

        private async void btnSaveAll_Click(object sender, RoutedEventArgs e)
            => await ApplyAsync(ApplyMode.SaveAll);

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // ── Core apply pipeline ───────────────────────────────────────────
        private async Task ApplyAsync(ApplyMode mode)
        {
            // Role gate re-checked here too — this window's opener (btnFeature on
            // P3000SetupView) is already gated on Update via its RelayCommand, but check
            // again so a future caller can't reach this without permission. All six Save
            // buttons funnel through here, so one check covers all of them.
            if (!ClsRoleAccessControl.CanUpdate("P3000Setup")) return;

            string cap = string.Empty;

            // Confirm restart for ETC / Language / SaveAll
            if (mode is ApplyMode.EtcOnly or ApplyMode.LanguageOnly or ApplyMode.SaveAll)
            {
                string msg = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28,
                    "Changingtimezone", UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg))
                    msg = "Changing timezone or language may restart the camera. Continue?";
                if (ModernAlert.Show(msg, cap, MessageBoxButton.OKCancel, MessageBoxImage.Question)
                    != MessageBoxResult.OK) return;
            }

            if (!ValidateForMode(mode)) return;

            UiSnapshot snap = CaptureSnapshot();

            if (mode == ApplyMode.SaveAll && snap.SaveDefault)
                SaveDeviceDefaultSetup(snap);

            if (SelectedCameras == null || SelectedCameras.Rows.Count == 0) return;

            DataTable copy = SelectedCameras.Copy();
            SetButtons(false);
            ShowLoader(true);

            try
            {
                var results = new ConcurrentBag<CameraResult>();

                await Task.Run(() =>
                {
                    Parallel.ForEach(copy.AsEnumerable(), dr =>
                    {
                        var r = new CameraResult
                        {
                            IPAddress  = dr["IPAddress"]?.ToString() ?? string.Empty,
                            CameraName = dr["DeviceName"]?.ToString() ?? "Unknown"
                        };
                        if (string.IsNullOrWhiteSpace(r.CameraName)) r.CameraName = "Unknown";

                        try
                        {
                            if      (mode == ApplyMode.VideoOnly)    ApplyVideo(r, snap);
                            else if (mode == ApplyMode.RecordOnly)   ApplyRecord(r, snap);
                            else if (mode == ApplyMode.VolumeOnly)   ApplyVolume(r, snap);
                            else if (mode == ApplyMode.EtcOnly)      ApplyETC(r, snap);
                            else if (mode == ApplyMode.LanguageOnly) ApplyLanguage(r, snap);
                            else { ApplyVideo(r, snap); ApplyRecord(r, snap); ApplyVolume(r, snap); ApplyETC(r, snap); }
                        }
                        catch (Exception ex) { r.Errors.Add("Exception: " + ex.Message); }

                        if (r.Success.Count > 0 || r.Warnings.Count > 0 || r.Errors.Count > 0)
                            results.Add(r);
                    });
                });

                if (results.Count > 0)
                {
                    string summaryMsg = BuildSummary(results);
                    string popupCap = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 27,
                        "PopupSettings", UserSession.UserCaptions, ref cap);
                    ModernAlert.Show(summaryMsg, popupCap,
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }

                if (mode == ApplyMode.SaveAll) Close();
            }
            finally
            {
                ShowLoader(false);
                SetButtons(true);
            }
        }

        // ── Loader overlay ────────────────────────────────────────────────
        private void ShowLoader(bool show)
        {
            pnlLoader.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        }

        // ── Apply per section ─────────────────────────────────────────────
        private void ApplyVideo(CameraResult r, UiSnapshot s)
        {
            // The camera rejects resolution/FPS/BPS/mode changes with
            // "request canceled during camera is working" while RTSP is streaming.
            // Disable RTSP first, apply the video settings, then restore it.
            bool rtspDisabled = SetRtspState(r.IPAddress, enable: false);
            string resulrtsp = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "RTSPvideo", UserSession.UserCaptions);

            if (!rtspDisabled) r.Warnings.Add(resulrtsp);

            try
            {
                var cam = NewCam(r.IPAddress);
                AdminSet(cam, r);

                GetResolution(s.Res, out int w, out int h);
                string resolution = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Resolution", UserSession.UserCaptions);
                string setTo = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "SetTo", UserSession.UserCaptions);

                cam.SettingType = "resolution-set"; cam.width = w; cam.height = h;
                Add(r, resolution, "→ " + s.Res, Do(cam));
                string FPS = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "FPS", UserSession.UserCaptions);

                cam.SettingType = "fps-set"; cam.fps = s.Fps;
                Add(r, FPS, "→ " + s.Fps, Do(cam));
                string BPS = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "BPS", UserSession.UserCaptions);

                cam.SettingType = "bps-set"; cam.bps = ComputeBps(s.Res, s.Fps, s.Bps);
                Add(r, BPS, "→ " + s.Bps, Do(cam));
                string Mode = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Mode", UserSession.UserCaptions);

                cam.SettingType = "mode-set"; cam.Mode = s.Mode;
                Add(r, Mode, "→ " + s.Mode, Do(cam));
            }
            finally
            {
                // Restore streaming regardless of whether the settings above succeeded.
                //if (rtspDisabled && !SetRtspState(r.IPAddress, enable: true))
                //    r.Warnings.Add("RTSP: could not re-enable stream after applying video settings");
            }
        }

        // ── RTSP enable/disable (mirrors LiveDetailsView.ConfigureRtsp) ───────
        private bool SetRtspState(string ip, bool enable)
        {
            bool ok = false; string res = ""; int code = 0;
            var cam = new ClsCameraSettings();
            var set = new CameraSettings { AccessToken = UserSession.P3000AccessToken, IPAddress = ip, SettingType = "rtsp-get" };
            cam.Configuresettings(set, ref res, ref code);

            string desired = enable ? "true" : "false";
            if (res.Trim().ToLower() == desired) return true; // already in the desired state

            set.SettingType = "admin-set"; set.Enable = "true";
            if (!cam.Configuresettings(set, ref res, ref code)) return false;

            set.SettingType = "RTSP"; set.Enable = desired;
            ok = cam.Configuresettings(set, ref res, ref code);
            if (!ok && code == 500)
            {
                set.Enable = enable ? "false" : "true";
                cam.Configuresettings(set, ref res, ref code);
                set.Enable = desired;
                ok = cam.Configuresettings(set, ref res, ref code);
            }
            return ok;
        }

        private void ApplyRecord(CameraResult r, UiSnapshot s)
        {
            // Same as ApplyVideo — the camera rejects record settings while RTSP is
            // streaming. Disable RTSP first, apply the settings, then restore it.
            bool rtspDisabled = SetRtspState(r.IPAddress, enable: false);
            string resulrtsp = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "RTSPRecord", UserSession.UserCaptions);

            if (!rtspDisabled) r.Warnings.Add(resulrtsp);
           
            try
            {
                var cam = NewCam(r.IPAddress);
                AdminSet(cam, r);
                string interval = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Interval", UserSession.UserCaptions);

                cam.SettingType = "interval-set";
                cam.interval = (s.Interval == "5MIN") ? "300000" : "600000";
                Add(r, interval, "→ " + s.Interval, Do(cam));
                string loop = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Loop", UserSession.UserCaptions);

                cam.SettingType = "loop-set";     cam.Enable = s.Loop      ? "true" : "false"; Add(r, loop,     "→ " + s.Loop,      Do(cam));
                string mute = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Mute", UserSession.UserCaptions);

                cam.SettingType = "mute-set";     cam.Enable = s.Mute      ? "true" : "false"; Add(r, mute,     "→ " + s.Mute,      Do(cam));
                string voice = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Voice", UserSession.UserCaptions);

                cam.SettingType = "voice-set";    cam.Enable = s.Voice     ? "true" : "false"; Add(r, voice,    "→ " + s.Voice,     Do(cam));
                string BLESync = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "BLESync", UserSession.UserCaptions);

                cam.SettingType = "blesync-set";  cam.Enable = s.Ble       ? "true" : "false"; Add(r, BLESync, "→ " + s.Ble,       Do(cam));
                string prerecord = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Prerecord", UserSession.UserCaptions);

                cam.SettingType = "prerecord-set";cam.Enable = s.PreRecord ? "true" : "false";
                bool preOk = Do(cam);
                Add(r, prerecord, "→ " + s.PreRecord, preOk);

                if (preOk && s.PreRecord && s.PrTime != "--SELECT--")
                {
                    string prerecordDuration = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "PrerecordDuration", UserSession.UserCaptions);

                    cam.SettingType = "prerecordduration-set"; cam.prerecord = s.PrTime;
                    Add(r, prerecordDuration, "→ " + s.PrTime, Do(cam));
                }
            }
            finally
            {
                string resulrertsp = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "RTSPREenble", UserSession.UserCaptions);

                if (rtspDisabled && !SetRtspState(r.IPAddress, enable: true))
                   
                r.Warnings.Add(resulrertsp);
            }
        }

        private void ApplyVolume(CameraResult r, UiSnapshot s)
        {
            string volume = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Volume", UserSession.UserCaptions);

            var cam = NewCam(r.IPAddress);
            AdminSet(cam, r);

            cam.SettingType = "volume-set"; cam.interval = s.Volume;
            Add(r, volume, "→ " + s.Volume, Do(cam));
            string shock = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Shock", UserSession.UserCaptions);

            cam.SettingType = "shock-set"; cam.Enable = s.Shock ? "true" : "false";
            Add(r, shock, "→ " + s.Shock, Do(cam));
        }

        private void ApplyETC(CameraResult r, UiSnapshot s)
        {
            var cam = NewCam(r.IPAddress);
            AdminSet(cam, r);
            string silent = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Silent", UserSession.UserCaptions);

            cam.SettingType = "silent-set"; cam.Enable = s.Silent ? "true" : "false";
            Add(r, silent, "→ " + s.Silent, Do(cam));
            string autoQR = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "AutoQR", UserSession.UserCaptions);

            cam.SettingType = "autoqr-set"; cam.Enable = s.AutoQR ? "true" : "false";
            Add(r, autoQR, "→ " + s.AutoQR, Do(cam));

            string tz = ComputeTimezone(s.Timezone, s.Zone);
            if (!string.IsNullOrEmpty(tz))
            {
                string timezone = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Timezone", UserSession.UserCaptions);

                cam.SettingType = "timezone-set"; cam.timezone = tz;
                Add(r, timezone, "→ " + tz, Do(cam));
            }
        }

        private void ApplyLanguage(CameraResult r, UiSnapshot s)
        {
            var cam = NewCam(r.IPAddress);
            AdminSet(cam, r);
            string language = ClsCommon.LoadDropDownDefaultValue("P3000SetupFeatureForm", 38, "Language", UserSession.UserCaptions);

            cam.SettingType = "language-set";
            cam.language = (s.Language == "KOREAN") ? "ko" : "en";
            Add(r, language, "→ " + s.Language, Do(cam));
        }

        // ── Camera API helpers ────────────────────────────────────────────
        private CameraSettings NewCam(string ip) => new CameraSettings
        {
            AccessToken = UserSession.P3000AccessToken,
            IPAddress   = ip,
            Enable      = "true"
        };

        private void AdminSet(CameraSettings cam, CameraResult r)
        {
            cam.SettingType = "admin-set";
            if (!Do(cam)) r.Errors.Add("Admin-set failed: " + _lastResultText);
        }

        private bool Do(CameraSettings cam)
        {
            var api    = new ClsCameraSettings();
            string res = string.Empty;
            int    sc  = 0;
            bool   ok  = api.Configuresettings(cam, ref res, ref sc);
            _lastResultText = res ?? string.Empty;
            return ok;
        }

        private void Add(CameraResult r, string name, string detail, bool ok)
        {
            if (ok) { r.Success.Add($"{name} {detail}"); return; }
            string err = string.IsNullOrWhiteSpace(_lastResultText) ? "Failed" : _lastResultText;
            if (err.ToLower().Contains("already")) r.Warnings.Add($"{name}: {err}");
            else                                   r.Errors.Add($"{name}: {err}");
        }

        // ── Validation ────────────────────────────────────────────────────
        private bool ValidateForMode(ApplyMode mode) => mode switch
        {
            ApplyMode.VideoOnly    => ValidateVideo(),
            ApplyMode.RecordOnly   => ValidateRecord(),
            ApplyMode.VolumeOnly   => ValidateVolume(),
            ApplyMode.EtcOnly      => ValidateETC(),
            ApplyMode.LanguageOnly => ValidateLang(),
            _                      => ValidateVideo() && ValidateRecord() && ValidateVolume() && ValidateETC()
        };

        private bool ValidateVideo()
        {
            if (GetComboText(RescomboBox)  == "--SELECT--") { Show("ValidateResolution"); return false; }
            if (GetComboText(FPScomboBox)  == "--SELECT--") { Show("ValidateFPS");        return false; }
            if (GetComboText(BPScomboBox)  == "--SELECT--") { Show("ValidateBPS");        return false; }
            if (GetComboText(ModecomboBox) == "--SELECT--") { Show("ValidateMode");       return false; }
            return true;
        }

        private bool ValidateRecord()
        {
            if (GetComboText(IntervalcomboBox) == "--SELECT--") { Show("ValidateInterval"); return false; }
            if (PreRecordcheckBox.IsChecked == true && GetComboText(PRTimecomboBox) == "--SELECT--")
                { Show("ValidatePRTime"); return false; }
            return true;
        }

        private bool ValidateVolume()
        {
            if (GetComboText(VolumecomboBox) == "--SELECT--") { Show("ValidateVolume"); return false; }
            return true;
        }

        private bool ValidateETC()
        {
            if (GetComboText(TimeZonecomboBox) == "--SELECT--") { Show("ValidateTimeZone"); return false; }
            if (GetComboText(TimeZonecomboBox) == "US" && GetComboText(ZonecomboBox) == "--SELECT--")
                { Show("ValidateZone"); return false; }
            return true;
        }

        private bool ValidateLang()
        {
            if (GetComboText(LanguagecomboBox) == "--SELECT--") { Show("ValidateLanguage"); return false; }
            return true;
        }

        private void Show(string key)
        {
            string cap = string.Empty;
            string msg = ClsCommon.LoadAlertMessage("P3000SetupFeatureForm", 28, key,
                             UserSession.UserCaptions, ref cap);
            if (string.IsNullOrWhiteSpace(msg)) msg = key;
            ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ── Snapshot helpers ──────────────────────────────────────────────
        private UiSnapshot CaptureSnapshot() => new UiSnapshot
        {
            SaveDefault = DefaultCheckBox.IsChecked == true,
            Res         = GetComboText(RescomboBox),
            Fps         = GetComboText(FPScomboBox),
            Bps         = GetComboText(BPScomboBox),
            Mode        = GetComboText(ModecomboBox),
            Interval    = GetComboText(IntervalcomboBox),
            Loop        = LoopcheckBox.IsChecked    == true,
            Mute        = MutecheckBox.IsChecked    == true,
            Voice       = VoicecheckBox.IsChecked   == true,
            Beep        = BeepcheckBox.IsChecked    == true,
            Ble         = BLECheckBox.IsChecked     == true,
            PreRecord   = PreRecordcheckBox.IsChecked == true,
            PrTime      = GetComboText(PRTimecomboBox),
            Volume      = GetComboText(VolumecomboBox),
            Shock       = lblShock.IsChecked   == true,
            Language    = GetComboText(LanguagecomboBox),
            Timezone    = GetComboText(TimeZonecomboBox),
            Zone        = GetComboText(ZonecomboBox),
            Silent      = lblSilent.IsChecked  == true,
            AutoQR      = lblAutoQR.IsChecked  == true,
            AutoUp      = lblAutoUP.IsChecked  == true
        };

        private static string GetComboText(ComboBox cb)
            => cb.SelectedItem?.ToString() ?? "--SELECT--";

        private static void SetCombo(ComboBox cb, XmlNode? node)
        {
            if (node == null) return;
            string text = node.InnerText?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(text)) SetComboText(cb, text);
        }

        private static void SetComboText(ComboBox cb, string? text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (cb.Items.Contains(text)) cb.SelectedItem = text;
        }

        private static bool ParseBool(XmlNode? node)
        {
            if (node == null) return false;
            string v = node.InnerText?.Trim().ToLower() ?? "0";
            return v == "1" || v == "true";
        }

        private static string BoolToZeroOne(bool v) => v ? "1" : "0";

        // ── Save Default XML ──────────────────────────────────────────────
        private void SaveDeviceDefaultSetup(UiSnapshot s)
        {
            try
            {
                if (_xmlSettingsDocument == null) _xmlSettingsDocument = new XmlDocument();
                if (_xmlSettingsDocument.DocumentElement == null)
                    _xmlSettingsDocument.LoadXml("<DeviceSettings></DeviceSettings>");

                XmlNode root = _xmlSettingsDocument.SelectSingleNode("/DeviceSettings")!;

                XmlNode video = EnsureNode(root, "video");
                Set(video, "res",  s.Res  == "--SELECT--" ? "" : s.Res);
                Set(video, "fps",  s.Fps  == "--SELECT--" ? "" : s.Fps);
                Set(video, "bps",  s.Bps  == "--SELECT--" ? "" : s.Bps);
                Set(video, "mode", s.Mode == "--SELECT--" ? "" : s.Mode);

                XmlNode rec = EnsureNode(root, "record");
                Set(rec, "intvl",   s.Interval == "--SELECT--" ? "" : s.Interval);
                Set(rec, "loop",    BoolToZeroOne(s.Loop));
                Set(rec, "mute",    BoolToZeroOne(s.Mute));
                Set(rec, "voice",   BoolToZeroOne(s.Voice));
                Set(rec, "beep",    BoolToZeroOne(s.Beep));
                Set(rec, "blesync", BoolToZeroOne(s.Ble));
                Set(rec, "prerec",  BoolToZeroOne(s.PreRecord));
                if (s.PreRecord) Set(rec, "prtime", s.PrTime == "--SELECT--" ? "" : s.PrTime);

                XmlNode vol = EnsureNode(root, "volume");
                vol.InnerText = s.Volume == "--SELECT--" ? "" : s.Volume;

                XmlNode etc = EnsureNode(root, "etc");
                Set(etc, "language", s.Language == "--SELECT--" ? "" : s.Language);
                Set(etc, "timezone", s.Timezone == "--SELECT--" ? "" : s.Timezone);
                if (s.Timezone == "US") Set(etc, "subzone", s.Zone == "--SELECT--" ? "" : s.Zone);
                Set(etc, "silent",  BoolToZeroOne(s.Silent));
                Set(etc, "autoqr",  BoolToZeroOne(s.AutoQR));
                Set(etc, "autoup",  BoolToZeroOne(s.AutoUp));

                string xml = _xmlSettingsDocument.OuterXml;
                _biz.SaveDefaultDeviceSettings(UserSession.CustomerID, DeviceTypeID, xml);
            }
            catch (Exception ex) { _biz.LogError("SaveDeviceDefaultSetup: " + ex.Message); }
        }

        private XmlNode EnsureNode(XmlNode parent, string name)
        {
            XmlNode? n = parent.SelectSingleNode(name);
            if (n == null)
            {
                n = parent.OwnerDocument!.CreateElement(name);
                parent.AppendChild(n);
            }
            return n;
        }

        private static void Set(XmlNode parent, string child, string value)
        {
            XmlNode? n = parent.SelectSingleNode(child);
            if (n == null)
            {
                n = parent.OwnerDocument!.CreateElement(child);
                parent.AppendChild(n);
            }
            n.InnerText = value ?? string.Empty;
        }

        // ── Utilities ─────────────────────────────────────────────────────
        private static void GetResolution(string res, out int w, out int h)
        {
            (w, h) = res switch
            {
                "UHD" => (3840, 2160),
                "QHD" => (2560, 1440),
                "FHD" => (1920, 1080),
                _     => (1280, 720)
            };
        }

        private static string ComputeBps(string res, string fps, string bps)
        {
            return (res, fps, bps) switch
            {
                ("UHD", _, "HIGH") => "45000000", ("UHD", _, "MID") => "30000000",
                ("UHD", _, "LOW")  => "15000000", ("UHD", _, "MIN") => "4000000",

                ("QHD","15","HIGH")=>"15000000",("QHD","15","MID")=>"10000000",
                ("QHD","15","LOW") => "5000000", ("QHD","15","MIN") => "2000000",
                ("QHD","30","HIGH")=>"30000000",("QHD","30","MID")=>"20000000",
                ("QHD","30","LOW") =>"10000000", ("QHD","30","MIN") => "3000000",
                ("QHD","60","HIGH")=>"45000000",("QHD","60","MID")=>"30000000",
                ("QHD","60","LOW") =>"15000000", ("QHD","60","MIN") => "4000000",

                ("FHD","15","HIGH")=>"10000000",("FHD","15","MID")=> "6000000",
                ("FHD","15","LOW") => "4000000", ("FHD","15","MIN") => "1000000",
                ("FHD","30","HIGH")=>"20000000",("FHD","30","MID")=>"12000000",
                ("FHD","30","LOW") => "8000000", ("FHD","30","MIN") => "2000000",
                ("FHD","60","HIGH")=>"30000000",("FHD","60","MID")=>"20000000",
                ("FHD","60","LOW") =>"10000000", ("FHD","60","MIN") => "3000000",

                ("HD","15","HIGH") => "6000000", ("HD","15","MID") => "4000000",
                ("HD","15","LOW")  => "2000000", ("HD","15","MIN") => "1000000",
                ("HD","30","HIGH") =>"12000000", ("HD","30","MID") => "8000000",
                ("HD","30","LOW")  => "4000000", ("HD","30","MIN") => "1000000",
                ("HD","60","HIGH") =>"20000000", ("HD","60","MID") =>"12000000",
                ("HD","60","LOW")  => "8000000", ("HD","60","MIN") => "2000000",

                _ => "8000000"
            };
        }

        private static string ComputeTimezone(string tz, string zone) => (tz, zone) switch
        {
            ("US","NEWYORK")  => "America/New_York",
            ("US","LA")       => "America/Los_Angeles",
            ("US","CHICAGO")  => "America/Chicago",
            ("US","DENVER")   => "America/Denver",
            ("US","HONOLULU") => "Pacific/Honolulu",
            ("US","ANCHOR")   => "America/Anchorage",
            ("KOREA",_)       => "Asia/Seoul",
            ("JAPAN",_)       => "Asia/Tokyo",
            _                 => string.Empty
        };

        private string BuildSummary(IEnumerable<CameraResult> results)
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

        private void SetButtons(bool enabled)
        {
            btnSaveAll.IsEnabled    = enabled;
            btnSaveVideo.IsEnabled  = enabled;
            btnSaveRecord.IsEnabled = enabled;
            btnSaveVolume.IsEnabled = enabled;
            btnETCSave.IsEnabled    = enabled;
            btnLangSave.IsEnabled   = enabled;
        }
    }
}
