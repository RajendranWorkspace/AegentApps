using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Timers;
using AegentDataLibrary.DataModels;
using AegentVMS.WPF.BAL;
namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// Ports WinForms Login.cs background timer / file-copy / upload logic to WPF.
    /// Call StartAll() after a successful login (non-TestMode only).
    /// </summary>
    public static class BackgroundServices
    {
        private static System.Timers.Timer? _uploadTimer;
        private static System.Timers.Timer? _liveUploadTimer;

        // ── Public entry points ───────────────────────────────────────────────

        public static void StartAll()
        {
            var t1 = new Thread(InitializeTimer)        { IsBackground = true }; t1.Start();
            var t2 = new Thread(InitializeLiveVideoTimer) { IsBackground = true }; t2.Start();

            // ONVIF camera health monitor — interval from appSettings "OnvifCameraCheckMinutes".
            OnvifCameraHealthService.Start();
        }

        public static void CleanUpDownloadVideos()
        {
            try
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DownloadVideos");
                if (!Directory.Exists(folder)) return;
                foreach (string file in Directory.GetFiles(folder))
                {
                    try { File.Delete(file); } catch { /* ignore */ }
                }
            }
            catch (Exception ex)
            {
                new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer)
                    .LogError("CleanUpDownloadVideos: " + ex.Message);
            }
        }

        // ── Timer initialisation ──────────────────────────────────────────────

        private static void InitializeTimer()
        {
            _uploadTimer = new System.Timers.Timer(600000); // 10 min
            _uploadTimer.Elapsed   += OnTimedEvent;
            _uploadTimer.AutoReset  = true;
            _uploadTimer.Start();
        }

        private static void InitializeLiveVideoTimer()
        {
            _liveUploadTimer = new System.Timers.Timer(600000);
            _liveUploadTimer.Elapsed   += OnLiveCopyTimedEvent;
            _liveUploadTimer.AutoReset  = true;
            _liveUploadTimer.Start();
        }

        // ── Video-copy timer handler ──────────────────────────────────────────

        private static void OnTimedEvent(object? sender, ElapsedEventArgs e)
        {
            bool fileExists = Directory.Exists(UserSession.LocalPath) &&
                              CheckForVideoFiles(UserSession.LocalPath);
            if (!fileExists || UserSession.IsUploadRunning) return;

            if (UserSession.isRemoteServer || UserSession.isHybridServer)
                CopyFilesForServerMode();
            else if (UserSession.isLocalServer)
                CopyFilesForLocalMode();
        }

        private static bool CheckForVideoFiles(string dir)
        {
            if (!Directory.Exists(dir)) return false;
            string[] exts = { ".mp4", ".avi", ".mov", ".mkv" };
            return exts.Any(ext =>
                Directory.EnumerateFiles(dir, "*" + ext, SearchOption.AllDirectories).Any());
        }

        // ── Live-video timer handler ──────────────────────────────────────────

        private static void OnLiveCopyTimedEvent(object? sender, ElapsedEventArgs e)
        {
            if (UserSession.IsLiveUploadRunning) return;
            var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                string livePath  = Path.Combine(UserSession.LocalPath, "Live_Recordings");
                var    dtDevices = biz.GetLiveDeviceList(UserSession.CustomerID);
                if (dtDevices == null || dtDevices.Rows.Count == 0) return;

                foreach (System.Data.DataRow dr in dtDevices.Rows)
                {
                    string deviceFolder = Convert.ToString(dr["DeviceName"]) ?? "";
                    int    userId       = Convert.ToInt32(dr["UserID"]);
                    int    devTypeId    = Convert.ToInt32(dr["DeviceTypeID"]);
                    int    devItemId    = Convert.ToInt32(dr["DeviceItemID"]);

                    if (Directory.Exists(livePath) && FindFolderFiles(livePath, deviceFolder))
                        StartLiveDataImportProcess(livePath, deviceFolder, userId, devTypeId, devItemId);
                }
            }
            catch (Exception ex) { biz.LogError("OnLiveCopyTimedEvent: " + ex.Message); }
            finally { UserSession.IsLiveUploadRunning = false; }
        }

        // ── Server-mode upload ────────────────────────────────────────────────

        private static void CopyFilesForServerMode()
        {
            UserSession.IsUploadRunning = true;
            var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                var files = biz.GetDeviceFiles(UserSession.UserID);
                foreach (var f in files)
                {
                    string src = Path.Combine(UserSession.LocalPath, f.FilePath, f.FileName);
                    if (!File.Exists(src)) continue;
                    using var fs = new FileStream(src, FileMode.Open, FileAccess.Read);
                    if (fs.Length == 0) continue;
                    string? returned = UploadDocument(f.FileName, fs, UserSession.UserID, UserSession.CustomerID);
                    if (!string.IsNullOrEmpty(returned))
                    {
                        f.FilePath    = returned;
                        f.RestoreDate = DateTime.Now;
                        biz.UpdateDeviceFile(f);
                        File.Delete(src);
                    }
                }
            }
            catch (Exception ex) { biz.LogError("CopyFilesForServerMode: " + ex.Message); }
            finally { UserSession.IsUploadRunning = false; }
        }

        // ── Local-mode copy ───────────────────────────────────────────────────

        private static void CopyFilesForLocalMode()
        {
            UserSession.IsUploadRunning = true;
            var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                string root        = UserSession.RootFolderPath;
                string user        = UserSession.RootFolderUserName;
                string pass        = UserSession.RootFolderPassword;
                string destFolder  = Path.Combine(root, DateTime.Now.ToString("yyyyMMdd"));

                MapNetworkDrive(root, user, pass);
                Directory.CreateDirectory(destFolder);

                var files = biz.GetDeviceFiles(UserSession.UserID);
                foreach (var f in files)
                {
                    string src  = Path.Combine(f.FilePath, f.FileName);
                    string dest = Path.Combine(destFolder, f.FileName);
                    if (!File.Exists(src)) continue;
                    File.Copy(src, dest, true);
                    f.FilePath    = destFolder.Replace(root + "\\", "");
                    f.RestoreDate = DateTime.Now;
                    biz.UpdateDeviceFile(f);
                    File.Delete(src);
                }
                DisconnectNetworkDrive(root);
            }
            catch (Exception ex) { biz.LogError("CopyFilesForLocalMode: " + ex.Message); }
            finally { UserSession.IsUploadRunning = false; }
        }

        // ── Live data import ──────────────────────────────────────────────────

        private static void StartLiveDataImportProcess(string livePath, string deviceFolder,
            int userId, int devTypeId, int devItemId)
        {
            UserSession.IsLiveUploadRunning = true;
            var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                string dest = Path.Combine(UserSession.RootFolderPath, DateTime.Now.ToString("yyyyMMdd"));
                FindAndCopyFiles(livePath, deviceFolder, dest, userId, devTypeId, devItemId);
            }
            catch (Exception ex) { biz.LogError("StartLiveDataImportProcess: " + ex.Message); }
            finally { UserSession.IsLiveUploadRunning = false; }
        }

        // ── Folder helpers ────────────────────────────────────────────────────

        private static bool FindFolderFiles(string src, string folderName)
        {
            string[] videoExts = { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv" };
            try
            {
                if (Path.GetFileName(src).Equals(folderName, StringComparison.OrdinalIgnoreCase))
                    return videoExts.Any(ext =>
                        Directory.EnumerateFiles(src, "*" + ext, SearchOption.AllDirectories)
                                 .Where(f => !Path.GetFileName(f).StartsWith("Temp_", StringComparison.OrdinalIgnoreCase))
                                 .Any());

                if (!Directory.Exists(src)) return false;
                foreach (string sub in Directory.GetDirectories(src))
                {
                    if (Path.GetFileName(sub).Equals(folderName, StringComparison.OrdinalIgnoreCase))
                    {
                        bool has = videoExts.Any(ext =>
                            Directory.EnumerateFiles(sub, "*" + ext, SearchOption.AllDirectories)
                                     .Where(f => !Path.GetFileName(f).StartsWith("Temp_", StringComparison.OrdinalIgnoreCase))
                                     .Any());
                        if (has) return true;
                    }
                    if (FindFolderFiles(sub, folderName)) return true;
                }
                return false;
            }
            catch { return false; }
        }

        private static void FindAndCopyFiles(string src, string folderName, string dest,
            int userId, int devTypeId, int devItemId)
        {
            var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                if (!Directory.Exists(src)) return;
                if (Path.GetFileName(src).Equals(folderName, StringComparison.OrdinalIgnoreCase))
                    CopyFilesFromFolder(src, dest, folderName, userId, devTypeId, devItemId);

                foreach (string sub in Directory.GetDirectories(src))
                {
                    try
                    {
                        if (Path.GetFileName(sub).Equals(folderName, StringComparison.OrdinalIgnoreCase))
                            CopyFilesFromFolder(sub, dest, folderName, userId, devTypeId, devItemId);
                        FindAndCopyFiles(sub, folderName, dest, userId, devTypeId, devItemId);
                    }
                    catch (Exception ex) { biz.LogError("FindAndCopyFiles sub: " + ex.Message); }
                }
            }
            catch (Exception ex) { biz.LogError("FindAndCopyFiles: " + ex.Message); }
        }

        private static void CopyFilesFromFolder(string srcFolder, string destFolder, string folderName,
            int userId, int devTypeId, int devItemId)
        {
            string root        = UserSession.RootFolderPath;
            string networkUser = UserSession.RootFolderUserName;
            string networkPass = UserSession.RootFolderPassword;
            bool   mapped      = false;
            var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);

            try
            {
                string dateDest = Path.Combine(root, DateTime.Now.ToString("yyyyMMdd"));
                if (!UserSession.isLocalServer)
                {
                    CopyFilesRecursively(srcFolder, dateDest, folderName, userId, devTypeId, devItemId);
                }
                else
                {
                    if (!Directory.Exists(destFolder))
                    {
                        try { MapNetworkDrive(root, networkUser, networkPass); mapped = true; }
                        catch (Exception ex) { biz.LogError("Map drive: " + ex.Message); return; }
                    }
                    CopyFilesRecursively(srcFolder, dateDest, folderName, userId, devTypeId, devItemId);
                    if (mapped) DisconnectNetworkDrive(root);
                }
            }
            catch (Exception ex) { biz.LogError("CopyFilesFromFolder: " + ex.Message); }
        }

        private static void CopyFilesRecursively(string srcFolder, string destFolder, string folderName,
            int userId, int devTypeId, int devItemId)
        {
            string[] videoExts = { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv", ".webm" };
            var videoFiles = Directory.GetFiles(srcFolder)
                .Where(f => videoExts.Contains(Path.GetExtension(f).ToLower())
                         && new FileInfo(f).Length > 0
                         && !Path.GetFileName(f).StartsWith("Temp_", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            string root = UserSession.RootFolderPath;
            foreach (string file in videoFiles)
            {
                var fi = new FileInfo(file);
                if (!UserSession.isLocalServer)
                {
                    HandleFileMetadata(file, folderName, fi, destFolder,
                        Path.GetExtension(file), userId, devTypeId, devItemId);
                }
                else
                {
                    Directory.CreateDirectory(destFolder);
                    string destFile = Path.Combine(destFolder, fi.Name);
                    File.Copy(file, destFile, true);
                    string relPath = destFolder.Replace(root + "\\", "");
                    HandleFileMetadata(file, folderName, fi, relPath,
                        Path.GetExtension(file), userId, devTypeId, devItemId);
                }
            }

            foreach (string sub in Directory.GetDirectories(srcFolder))
                CopyFilesRecursively(sub, Path.Combine(destFolder, Path.GetFileName(sub)),
                    folderName, userId, devTypeId, devItemId);
        }

        private static void HandleFileMetadata(string fullPath, string folderName, FileInfo fi,
            string destFolder, string fileType, int userId, int devTypeId, int devItemId)
        {
            var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                bool isError = false;
                DateTime fileDate = GetFileCreationTime(fullPath, devTypeId, ref isError);
                if (isError) { biz.LogError("Date parse error for: " + fi.Name); return; }

                if (!UserSession.isLocalServer)
                {
                    using var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read);
                    if (fs.Length > 0)
                    {
                        string? ret = UploadDocument(fi.Name, fs, userId, UserSession.CustomerID);
                        if (!string.IsNullOrEmpty(ret)) destFolder = ret;
                    }
                }

                var details = new DeviceFiles
                {
                    FileName     = fi.Name,
                    FilePath     = destFolder,
                    FileDate     = fileDate,
                    FileType     = fileType.TrimStart('.'),
                    FileLength   = fi.Length,
                    CustomerID   = UserSession.CustomerID,
                    UserID       = userId,
                    DeviceItemID = devItemId,
                    RestoreDate  = DateTime.Now,
                    IsReserve    = false,
                    IsActive     = true,
                    IsLiveRecord = true
                };

                if (biz.InsertDeviceFile(details))
                    File.Delete(fullPath);
            }
            catch (Exception ex) { biz.LogError("HandleFileMetadata: " + ex.Message); }
        }

        public static DateTime GetFileCreationTime(string file, int devTypeId, ref bool isError)
        {
            var fi = new FileInfo(file);
            if (devTypeId == 14 || devTypeId == 0)
            {
                var ct = fi.CreationTime; var lw = fi.LastWriteTime;
                return ct < lw ? ct : lw;
            }
            if (devTypeId == 11 || devTypeId == 12 || devTypeId == 13)
            {
                try
                {
                    string[] parts = Path.GetFileName(file).Split('_');
                    if (parts.Length >= 3)
                    {
                        string date = parts[1];
                        string time = parts[2].Length >= 6 ? parts[2].Substring(0, Math.Min(9, parts[2].Length)) : "";
                        string ms   = time.Length == 6 ? time + "001" : time;
                        if (DateTime.TryParseExact($"{date} {ms}", "yyyyMMdd HHmmssfff",
                            null, System.Globalization.DateTimeStyles.None, out DateTime parsed))
                            return parsed;
                    }
                }
                catch { }
                isError = true;
                return DateTime.Now;
            }
            var c = fi.CreationTime; var l = fi.LastWriteTime;
            return c < l ? c : l;
        }

        // ── HTTP upload ───────────────────────────────────────────────────────

        private static string? UploadDocument(string fileName, System.IO.Stream stream,
            int userId, int customerId)
        {
            var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
            try
            {
                using var client = new HttpClient { BaseAddress = new Uri(UserSession.ApiUrl), Timeout = TimeSpan.FromMinutes(60) };
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                using var content = new MultipartFormDataContent();
                var sc = new StreamContent(stream);
                sc.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                sc.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "file", FileName = fileName };
                content.Add(sc, "file", fileName);
                content.Add(new StringContent(fileName),            "fileName");
                content.Add(new StringContent(customerId.ToString()), "customerId");
                content.Add(new StringContent(userId.ToString()),     "userId");
                var resp = client.PostAsync(UserSession.ApiUrl + "/File/UploadDocument", content).Result;
                if (!resp.IsSuccessStatusCode) return null;
                var json = JsonDocument.Parse(resp.Content.ReadAsStringAsync().Result);
                return json.RootElement.GetProperty("filePath").GetString();
            }
            catch (Exception ex) { biz.LogError("UploadDocument: " + ex.Message); return null; }
        }

        // ── Network drive ─────────────────────────────────────────────────────

        private static void MapNetworkDrive(string path, string user, string pass)
        {
            RunNet($"use \"{path}\" /user:{user} \"{pass}\"");
        }

        private static void DisconnectNetworkDrive(string path)
        {
            RunNet($"use \"{path}\" /delete");
        }

        private static void RunNet(string args)
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "net", Arguments = args,
                RedirectStandardOutput = true, RedirectStandardError = true,
                UseShellExecute = false, CreateNoWindow = true
            };
            using var p = System.Diagnostics.Process.Start(psi)!;
            p.WaitForExit();
        }
    }
}
