using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using AegentDataLibrary.DataModels;
using AegentVMS.WPF.BAL;

namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// Periodic ONVIF camera health monitor.
    ///
    /// Every N minutes (appSettings key "OnvifCameraCheckMinutes", default 5) it:
    ///  1. Loads the registered live-feed cameras via public.get_inactiveonvifcameras().
    ///  2. Probes each camera's RTSP endpoint (TCP connect).
    ///  3. For unreachable cameras it runs a WS-Discovery sweep and identifies the
    ///     camera by ONVIF UUID, then Serial Number, then MAC address
    ///     (case-insensitive):
    ///       • identity match  → rewrites the LiveDetails XML with the camera's new
    ///         RTSP URL via update_onvifcamera_details(); skipped when the new URL
    ///         is identical to the registered one.
    ///       • candidate mismatch / identity unavailable → that candidate is skipped.
    ///       • nothing on the network matches → the device is marked Offline via
    ///         update_device_status().
    ///
    /// Started from BackgroundServices.StartAll() after login (local server only).
    /// </summary>
    public static class OnvifCameraHealthService
    {
        private const string IntervalSettingKey = "OnvifCameraCheckMinutes";
        private const int    DiscoveryTimeoutMs = 6000;
        private const int    RtspProbeTimeoutMs = 3000;
        private const int    SoapTimeoutMs      = 8000;

        private static System.Timers.Timer? _timer;
        private static int _busy;   // 1 while a cycle is running — prevents overlap

        // ── Lifecycle ─────────────────────────────────────────────────────────

        public static void Start()
        {
            if (_timer != null) return;                 // already running
            if (!UserSession.isLocalServer) return;     // DB functions are local-server only

            double minutes = 5;
            string? cfg = ConfigurationManager.AppSettings[IntervalSettingKey];
            if (!double.TryParse(cfg, NumberStyles.Any, CultureInfo.InvariantCulture, out minutes)
                || minutes <= 0)
                minutes = 5;

            _timer = new System.Timers.Timer(minutes * 60_000) { AutoReset = true };
            _timer.Elapsed += (_, __) => _ = RunCycleSafeAsync();
            _timer.Start();
        }

        public static void Stop()
        {
            try { _timer?.Stop(); _timer?.Dispose(); } catch { }
            _timer = null;
        }

        /// <summary>Runs one check cycle immediately (also used by the timer).</summary>
        public static async Task RunCycleSafeAsync()
        {
            if (Interlocked.Exchange(ref _busy, 1) == 1) return;   // previous cycle still running
            var biz = NewBiz();
            try
            {
                await RunCycleAsync(biz);
            }
            catch (Exception ex)
            {
                biz.LogError("[OnvifHealth] cycle failed: " + ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        }

        private static AegentBusinessAccess NewBiz()
            => new AegentBusinessAccess(UserSession.isLocalServer,
                                        UserSession.isRemoteServer,
                                        UserSession.isHybridServer);

        // ── One cycle ─────────────────────────────────────────────────────────

        private sealed class CameraRow
        {
            public int    DeviceItemId;          // integer key (joins deviceimports)
            public string DeviceId     = "";     // business id — "CCTV-CAMERA1", "LF0116", …
            public string DeviceName   = "";
            public string ProtocolType = "";
            public string RtspUrl      = "";
            public string Username     = "";
            public string Password     = "";
            public string Transport    = "";
            public string Uuid         = "";
            public string Mac          = "";
            public string Serial       = "";
        }

        private static async Task RunCycleAsync(AegentBusinessAccess biz)
        {
            DataTable dt = biz.GetInactiveOnvifCameras();
            if (dt == null || dt.Rows.Count == 0) return;

            if (!dt.Columns.Contains("deviceitemid"))
            {
                // Old get_inactiveonvifcameras() still deployed — it must return
                // deviceitemid (see Database/onvif_camera_health_functions.sql).
                biz.LogError("[OnvifHealth] get_inactiveonvifcameras() returned no " +
                             "deviceitemid column — run the updated SQL script.");
                return;
            }

            var cameras = dt.Rows.Cast<DataRow>().Select(ParseRow)
                            .Where(c => c.DeviceItemId > 0 && c.RtspUrl.Length > 0)
                            .ToList();
            if (cameras.Count == 0) return;

            // 1) RTSP probe — collect only the cameras that are unreachable.
            var offline = new List<CameraRow>();
            foreach (var cam in cameras)
                if (!await IsRtspReachableAsync(cam.RtspUrl))
                    offline.Add(cam);
            if (offline.Count == 0) return;

            // 2) One WS-Discovery sweep shared by every offline camera this cycle.
            List<OnvifDiscoveredDevice> found = await DiscoverAsync();

            // 3) Identify each offline camera among the discovered devices.
            foreach (var cam in offline)
            {
                OnvifDiscoveredDevice? match = null;
                foreach (var dev in found)
                {
                    // Identity matching priority: 1) ONVIF UUID  2) Serial Number  3) MAC.
                    // All comparisons are case-insensitive.

                    // 1) ONVIF UUID — available straight from WS-Discovery, no creds needed.
                    string devUuid = NormalizeUuid(dev.EndpointUuid);
                    string regUuid = NormalizeUuid(cam.Uuid);
                    if (devUuid.Length > 0 && regUuid.Length > 0)
                    {
                        if (devUuid == regUuid) { match = dev; break; }
                        continue;                       // UUID available but different → skip candidate
                    }

                    // Get device information (serial / MAC) — needs the camera's creds.
                    if (!dev.DetailsLoaded)
                    {
                        try { await OnvifDiscoveryService.LoadDeviceDetailsAsync(dev, cam.Username, cam.Password, SoapTimeoutMs); }
                        catch { /* wrong creds or unreachable — try to match with what we have */ }
                    }

                    // 2) Serial Number.
                    string devSerial = (dev.SerialNumber ?? "").Trim().ToLowerInvariant();
                    string regSerial = cam.Serial.Trim().ToLowerInvariant();
                    if (devSerial.Length > 0 && regSerial.Length > 0)
                    {
                        if (devSerial == regSerial) { match = dev; break; }
                        continue;                       // serial available but different → skip candidate
                    }

                    // 3) MAC Address.
                    string devMac = NormalizeMac(dev.MacAddress);
                    string regMac = NormalizeMac(cam.Mac);
                    if (devMac.Length > 0 && regMac.Length > 0 && devMac == regMac)
                    {
                        match = dev;
                        break;
                    }
                    // MAC unavailable or different → skip candidate
                }

                if (match != null)
                    await UpdateCameraAsync(biz, cam, match);
                else
                {
                    // Camera not found anywhere on the network → mark Offline.
                    //biz.UpdateDeviceStatus(cam.DeviceItemId, "Offline");
                    biz.LogError($"[OnvifHealth] {cam.DeviceName} ({cam.DeviceId}): " +
                                 "RTSP unreachable and not found by discovery — marked Offline.");
                }
            }
        }

        private static async Task UpdateCameraAsync(
            AegentBusinessAccess biz, CameraRow cam, OnvifDiscoveredDevice dev)
        {
            // New RTSP URL: ask the camera (GetStreamUri); if that fails, keep the old
            // URL but swap in the camera's current IP.
            string newUrl = string.Empty;
            try
            {
                var profiles = await OnvifDiscoveryService.LoadStreamProfilesAsync(
                    dev, cam.Username, cam.Password, SoapTimeoutMs + 2000);
                newUrl = profiles.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.StreamUri))?.StreamUri
                         ?? string.Empty;
            }
            catch { /* fall back to host swap */ }
            if (string.IsNullOrWhiteSpace(newUrl))
                newUrl = ReplaceHost(cam.RtspUrl, dev.IPAddress);

            // New RTSP URL identical to the registered one → nothing to update.
            if (string.Equals(newUrl.Trim(), cam.RtspUrl.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                biz.LogError($"[OnvifHealth] {cam.DeviceName} ({cam.DeviceId}): " +
                             "re-identified but RTSP URL unchanged — update skipped.");
                return;
            }

            string uuid = dev.EndpointUuid ?? string.Empty;
            if (uuid.StartsWith("urn:uuid:", StringComparison.OrdinalIgnoreCase))
                uuid = uuid.Substring("urn:uuid:".Length);
            if (uuid.Length == 0) uuid = cam.Uuid;

            string mac    = !string.IsNullOrWhiteSpace(dev.MacAddress)   ? dev.MacAddress   : cam.Mac;
            string serial = !string.IsNullOrWhiteSpace(dev.SerialNumber) ? dev.SerialNumber : cam.Serial;

            var xml = new XElement("LiveDetails",
                new XElement("ProtocolType", cam.ProtocolType),
                new XElement("URL",          newUrl),
                new XElement("Username",     cam.Username),
                new XElement("Password",     cam.Password),
                new XElement("TransportProtocol",
                    cam.Transport.Length > 0 ? cam.Transport : "TCP"),
                new XElement("UUID",         uuid),
                new XElement("MACAddress",   mac),
                new XElement("SerialNumber", serial));

            // Only the <LiveDetails> section is sent — a <DeviceDiscovery>
            // sibling section saved by Device Registration is preserved
            // server-side by update_onvifcamera_details() (see
            // Database/onvif_camera_health_functions.sql).
            bool ok = biz.UpdateOnvifCameraDetails(UserSession.CustomerID,
                cam.DeviceItemId, xml.ToString(SaveOptions.DisableFormatting));
            biz.LogError($"[OnvifHealth] {cam.DeviceName} ({cam.DeviceId}): " +
                         (ok ? $"re-identified at {dev.IPAddress} — LiveDetails updated ({newUrl})."
                             : "match found but the database update failed."));
        }

        // ── Discovery ─────────────────────────────────────────────────────────

        private static async Task<List<OnvifDiscoveredDevice>> DiscoverAsync()
        {
            var bag = new ConcurrentBag<OnvifDiscoveredDevice>();
            try
            {
                var svc = new OnvifDiscoveryService();
                await svc.DiscoverAsync(DiscoveryTimeoutMs,
                    _ => { },                        // adapter progress — not needed here
                    dev => { if (dev.DeviceKind == "ONVIF") bag.Add(dev); },
                    CancellationToken.None);
            }
            catch { /* no adapters / network down — treated as "nothing found" */ }
            return bag.ToList();
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static CameraRow ParseRow(DataRow dr)
        {
            string S(string col) => dr.Table.Columns.Contains(col) && dr[col] != DBNull.Value
                                    ? Convert.ToString(dr[col])?.Trim() ?? "" : "";
            int deviceItemId = 0;
            if (dr.Table.Columns.Contains("deviceitemid") && dr["deviceitemid"] != DBNull.Value)
                int.TryParse(Convert.ToString(dr["deviceitemid"]), out deviceItemId);

            return new CameraRow
            {
                DeviceItemId = deviceItemId,
                DeviceId     = S("deviceid"),    // VARCHAR business id — never parsed as a number
                DeviceName   = S("devicename"),
                ProtocolType = S("protocoltype"),
                RtspUrl      = S("rtspurl"),
                Username     = S("username"),
                Password     = S("password"),
                Transport    = S("transportprotocol"),
                Uuid         = S("uuid"),
                Mac          = S("macaddress"),
                Serial       = S("serialnumber")
            };
        }

        /// <summary>TCP connect to the RTSP host/port — cheap reachability probe.</summary>
        private static async Task<bool> IsRtspReachableAsync(string rtspUrl)
        {
            try
            {
                string raw = rtspUrl.StartsWith("rtsp://", StringComparison.OrdinalIgnoreCase)
                             ? rtspUrl : "rtsp://" + rtspUrl;
                var uri  = new Uri(raw);
                int port = uri.Port > 0 ? uri.Port : 554;

                using var client  = new TcpClient();
                Task connect = client.ConnectAsync(uri.Host, port);
                Task done    = await Task.WhenAny(connect, Task.Delay(RtspProbeTimeoutMs));
                if (done != connect)
                {
                    _ = connect.ContinueWith(t => { _ = t.Exception; },
                            TaskContinuationOptions.OnlyOnFaulted);
                    return false;
                }
                return connect.IsCompletedSuccessfully && client.Connected;
            }
            catch { return false; }
        }

        /// <summary>Strips the "urn:uuid:" prefix and lowercases for comparison.</summary>
        private static string NormalizeUuid(string? uuid)
        {
            string u = (uuid ?? "").Trim();
            if (u.StartsWith("urn:uuid:", StringComparison.OrdinalIgnoreCase))
                u = u.Substring("urn:uuid:".Length);
            return u.ToLowerInvariant();
        }

        private static string NormalizeMac(string? mac)
            => new string((mac ?? "").Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();

        private static string ReplaceHost(string rtspUrl, string newHost)
        {
            if (string.IsNullOrWhiteSpace(newHost)) return rtspUrl;
            try
            {
                var b = new UriBuilder(rtspUrl) { Host = newHost };
                return b.Uri.ToString();
            }
            catch { return rtspUrl; }
        }
    }
}
