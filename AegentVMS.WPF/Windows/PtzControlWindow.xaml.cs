using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace AegentVMS.WPF.Windows
{
    /// <summary>
    /// PTZ control panel opened from the Live View screen's per-tile PTZ button
    /// (shown only for devices whose LiveDetails XML carries &lt;PTZ&gt;true&lt;/PTZ&gt;).
    ///
    /// Connects to the camera directly by the host taken from its registered RTSP
    /// URL (ONVIF device service — no WS-Discovery needed), resolves the media
    /// profile token, and drives Pan / Tilt / Zoom / Presets through the same
    /// <see cref="OnvifDiscoveryService"/> SOAP calls used by StreamPreviewWindow:
    /// hold-to-move direction pad, hold-to-zoom, movement speed and preset Go/Save.
    /// </summary>
    public partial class PtzControlWindow : Window
    {
        private readonly AegentBusinessAccess _biz;
        private readonly string _host;
        private readonly string _cameraName;
        private readonly string _user;
        private readonly string _password;

        private OnvifDiscoveredDevice? _dev;       // resolved in Window_Loaded
        private OnvifStreamProfile?    _profile;   // first media profile (token used for PTZ)

        private bool _ptzMoving;
        private List<OnvifPtzPreset> _presets = new();

        // Stops a wheel-driven optical zoom shortly after the wheel goes idle.
        private System.Windows.Threading.DispatcherTimer? _wheelStopTimer;

        /// <param name="host">Camera host/IP — taken from the registered RTSP URL.</param>
        /// <param name="cameraName">Display name shown in the window header.</param>
        /// <param name="user">ONVIF username from the device's LiveDetails.</param>
        /// <param name="password">ONVIF password from the device's LiveDetails.</param>
        public PtzControlWindow(string host, string cameraName, string? user, string? password)
        {
            InitializeComponent();

            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            _host       = (host ?? string.Empty).Trim();
            _cameraName = string.IsNullOrWhiteSpace(cameraName) ? _host : cameraName.Trim();
            _user       = user ?? string.Empty;
            _password   = password ?? string.Empty;

            string title = Cap("PTZControl", "PTZ Control");
            Title            = $"{title} — {_cameraName}";
            string Speed = Cap("Speed", "Speed");
            lblSpd.Text = Speed;
            //lblTitle.Text    = $"{title} — {_cameraName}";
            //lblSubTitle.Text = _host;
        }

        /// <summary>Caption helper — DB caption when present, English fallback otherwise.</summary>
        private static string Cap(string key, string fallback)
        {
            try
            {
                string s = ClsCommon.LoadDropDownDefaultValue("PtzControl", 38, key, UserSession.UserCaptions);
                return string.IsNullOrWhiteSpace(s) ? fallback : s;
            }
            catch { return fallback; }
        }

        // ── Startup: resolve the ONVIF device + profile token ─────────────────

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // WPF quirk: AllowsTransparency + SizeToContent can leave the window's
            // input hit-test region misaligned with the rendered content, making
            // the buttons unclickable. Locking the measured size once the first
            // layout pass is done realigns input with visuals.
            if (SizeToContent != SizeToContent.Manual)
            {
                double w = ActualWidth, h = ActualHeight;
                SizeToContent = SizeToContent.Manual;
                if (w > 0 && h > 0) { Width = w; Height = h; }
            }

            lblStatus.Text = Cap("Connecting", "Connecting to camera…");
            try
            {
                if (_host.Length == 0)
                {
                    lblStatus.Text = Cap("NoHost", "No camera address available for this device.");
                    return;
                }

                // 1) Reach the ONVIF device service directly by host (tries the
                //    standard ports) — fills capabilities incl. the PTZ endpoint.
                _dev = await OnvifDiscoveryService.ProbeOnvifHostAsync(_host, _user, _password);
                if (_dev == null)
                {
                    lblStatus.Text = Cap("NotReachable",
                        "Camera is not reachable as an ONVIF device. Check that it is online.");
                    return;
                }
                if (!_dev.HasPtz)
                {
                    lblStatus.Text = Cap("NoPtz", "This camera does not report PTZ support.");
                    return;
                }

                // 2) Media profile token — required by every PTZ SOAP call.
                var profiles = await OnvifDiscoveryService.LoadStreamProfilesAsync(
                    _dev, _user, _password, 8000);
                _profile = profiles.FirstOrDefault();
                if (_profile == null)
                {
                    lblStatus.Text = Cap("NoProfile",
                        "No media profile could be loaded — check the camera credentials.");
                    return;
                }

                pnlControls.IsEnabled = true;
                //pnlPresets.IsEnabled  = true;
                lblStatus.Text = Cap("Ready", "Ready — hold an arrow to move, release to stop.");

                await LoadPresetsAsync();
            }
            catch (OnvifAuthenticationException)
            {
                lblStatus.Text = Cap("AuthFailed",
                    "The camera rejected the credentials — check Username/Password on the device registration.");
            }
            catch (Exception ex)
            {
                _biz.LogError("PtzControlWindow Load: " + ex.Message);
                lblStatus.Text = Cap("ConnectError", "Could not connect: ") + ex.Message;
            }
        }

        // ── PTZ pad: hold to move, release to stop ────────────────────────────
        // (Same continuous-move pattern as StreamPreviewWindow.)

        private async void Ptz_Down(object sender, MouseButtonEventArgs e)
        {
            if (_dev == null || _profile == null) return;
            string[] parts = ((sender as FrameworkElement)?.Tag as string ?? "").Split(',');
            if (parts.Length != 3) return;

            double spd  = sldPtzSpeed.Value;
            double pan  = int.Parse(parts[0], CultureInfo.InvariantCulture) * spd;
            double tilt = int.Parse(parts[1], CultureInfo.InvariantCulture) * spd;
            double zoom = int.Parse(parts[2], CultureInfo.InvariantCulture) * spd;

            _ptzMoving = true;
            try
            {
                await OnvifDiscoveryService.PtzContinuousMoveAsync(
                    _dev, _profile.Token, _user, _password, pan, tilt, zoom);
            }
            catch (Exception ex)
            {
                _ptzMoving = false;
                lblStatus.Text = Cap("PtzError", "PTZ: ") + ex.Message;
            }
        }

        private void Ptz_Up(object sender, MouseButtonEventArgs e)   => StopPtzMove();
        private void Ptz_Leave(object sender, MouseEventArgs e)      => StopPtzMove();
        private void PtzStop_Click(object sender, RoutedEventArgs e) { _ptzMoving = true; StopPtzMove(); }

        // ── Optical zoom via mouse-wheel over the card ────────────────────────
        // Wheel up = zoom in, wheel down = zoom out. Each tick (re)starts a short
        // continuous zoom; a 300 ms idle timer sends the PTZ stop, so rolling the
        // wheel steadily behaves like holding a zoom button.
        private async void Window_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (_dev == null || _profile == null || !pnlControls.IsEnabled) return;

            double zoom = (e.Delta > 0 ? 1 : -1) * sldPtzSpeed.Value;

            if (_wheelStopTimer == null)
            {
                _wheelStopTimer = new System.Windows.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(300)
                };
                _wheelStopTimer.Tick += (_, __) => { _wheelStopTimer!.Stop(); StopPtzMove(); };
            }
            _wheelStopTimer.Stop();
            _wheelStopTimer.Start();

            _ptzMoving = true;
            try
            {
                await OnvifDiscoveryService.PtzContinuousMoveAsync(
                    _dev, _profile.Token, _user, _password, 0, 0, zoom);
            }
            catch (Exception ex)
            {
                _ptzMoving = false;
                lblStatus.Text = Cap("PtzError", "PTZ: ") + ex.Message;
            }
        }

        // ── Borderless-card chrome: drag to move, Esc / ✕ to close ───────────

        private void Card_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { /* ignore — click landed mid-drag */ }
            }
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) Close();
        }

        private void btnCloseCard_Click(object sender, RoutedEventArgs e) => Close();

        private async void StopPtzMove()
        {
            if (!_ptzMoving || _dev == null || _profile == null) return;
            _ptzMoving = false;
            try
            {
                await OnvifDiscoveryService.PtzStopAsync(_dev, _profile.Token, _user, _password);
            }
            catch (Exception ex)
            {
                lblStatus.Text = Cap("PtzError", "PTZ: ") + ex.Message;
            }
        }

        // ── Presets ───────────────────────────────────────────────────────────

        private async Task LoadPresetsAsync()
        {
            if (_dev == null || _profile == null) return;
            try
            {
                _presets = await OnvifDiscoveryService.PtzGetPresetsAsync(
                    _dev, _profile.Token, _user, _password);
                //cbPreset.ItemsSource = _presets;
                lblStatus.Text = $"{Cap("PresetsLoaded", "Loaded")} {_presets.Count} {Cap("Presets", "preset(s).")}";
            }
            catch (Exception ex)
            {
                lblStatus.Text = Cap("PresetsFailed", "Could not load presets: ") + ex.Message;
            }
        }

        //private async void btnPresetGo_Click(object sender, RoutedEventArgs e)
        //{
        //    if (_dev == null || _profile == null) return;

        //    // Selected item, or a typed name that matches an existing preset.
        //    OnvifPtzPreset? preset = cbPreset.SelectedItem as OnvifPtzPreset
        //        ?? _presets.FirstOrDefault(p =>
        //               string.Equals(p.Name, cbPreset.Text?.Trim(), StringComparison.OrdinalIgnoreCase));
        //    if (preset == null)
        //    {
        //        lblStatus.Text = Cap("PresetSelect", "Select a preset first.");
        //        return;
        //    }
        //    try
        //    {
        //        await OnvifDiscoveryService.PtzGotoPresetAsync(
        //            _dev, _profile.Token, preset.Token, _user, _password);
        //        lblStatus.Text = $"{Cap("PresetMoving", "Moving to")} “{preset.Name}”…";
        //    }
        //    catch (Exception ex)
        //    {
        //        lblStatus.Text = Cap("PresetGoFailed", "Go to preset failed: ") + ex.Message;
        //    }
        //}

        //private async void btnPresetSave_Click(object sender, RoutedEventArgs e)
        //{
        //    if (_dev == null || _profile == null) return;

        //    string name = cbPreset.Text?.Trim() ?? string.Empty;
        //    if (name.Length == 0) name = $"{Cap("Preset", "Preset")} {_presets.Count + 1}";

        //    try
        //    {
        //        await OnvifDiscoveryService.PtzSetPresetAsync(
        //            _dev, _profile.Token, name, _user, _password);
        //        await LoadPresetsAsync();
        //        lblStatus.Text = $"{Cap("PresetSaved", "Preset")} “{name}” {Cap("Saved", "saved.")}";
        //    }
        //    catch (Exception ex)
        //    {
        //        lblStatus.Text = Cap("PresetSaveFailed", "Save preset failed: ") + ex.Message;
        //    }
        //}

        // ── Teardown ──────────────────────────────────────────────────────────

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Best-effort PTZ stop so the camera never keeps panning after close.
            if (_ptzMoving && _dev != null && _profile != null)
            {
                var dev = _dev; var token = _profile.Token; var u = _user; var p = _password;
                _ = Task.Run(() =>
                {
                    try { OnvifDiscoveryService.PtzStopAsync(dev, token, u, p).Wait(3000); } catch { }
                });
                _ptzMoving = false;
            }
        }
    }
}
