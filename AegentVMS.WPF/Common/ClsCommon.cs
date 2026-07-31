using AegentCommonLibrary;
using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
﻿using AegentVMS.DAL;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using Newtonsoft.Json.Linq;
using OpenCvSharp.Tracking;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Forms;
using System.Xml;

namespace AegentVMS.Common
{
    public static class ClsCommon
    {
        public static int UserID { get; set; }
        public static int CustomerID { get; set; }
        public static string ServerRootFolder { get; set; }
        public static string DeviceNameFolder { get; set; }
        public static string DestinationFolder { get; set; }

        public static bool StartDataImportProcess()
        {
            bool isCompleted = false;
            try
            {
                // Specify the source directory and the target directory
                string sourceDirectory = ServerRootFolder; // Change this to your source folder path
                string targetDirectory = DestinationFolder; // Change this to your target folder path
                string folderNameToCopy = DeviceNameFolder; // Change this to the folder name you want to copy

                // Combine the source directory with the folder name
                string folderToCopy = Path.Combine(sourceDirectory, folderNameToCopy);

                // Check if the folder exists
                if (Directory.Exists(folderToCopy))
                {
                    // Get all files in the specified folder
                    string[] files = Directory.GetFiles(folderToCopy);

                    // Ensure the target directory exists
                    Directory.CreateDirectory(targetDirectory);

                    // Loop through each file and copy it to the target directory
                    foreach (string file in files)
                    {
                        // Get the file name
                        string fileName = Path.GetFileName(file);
                        // Combine the target directory with the file name
                        string destFile = Path.Combine(targetDirectory, fileName);

                        var filedata = new FileInfo(file);
                        string strFileType = Path.GetExtension(fileName);

                        var fileDetails = new DeviceFiles
                        {
                            FileName = fileName,
                            FilePath = UserSession.LocalPath,
                            FileDate = DateTime.Now,
                            FileType = strFileType.TrimStart('.'),
                            FileLength = filedata.Length,
                            CustomerID = UserSession.CustomerID,
                            UserID = UserSession.UserID,
                            DeviceItemID = UserSession.DeviceItemID,
                            RestoreDate = null,
                            IsReserve = false,
                            ReserveDate = null,
                            IsActive = true
                        };

                        var fileStream = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                        fileStream.Close();

                        if (UserSession.DeleteAfterCopy)
                        {
                            File.Move(file, destFile);
                        }
                        else
                        {
                            File.Copy(file, destFile);
                        }

                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        commonService.InsertDeviceFile(fileDetails);

                    }
                }

            }
            catch (Exception)
            {

                throw;
            }
            return isCompleted;
        }

        /// <summary>
        /// WPF version of LoadCaption. Finds named elements inside a FrameworkElement
        /// (UserControl / Window) and sets their Text / Content from the UserCaptions table.
        /// CaptionType 27 = label text; CaptionType 39 = form/page header.
        /// </summary>
        public static void LoadCaptionWPF(System.Windows.FrameworkElement root, DataTable dtCaption, string moduleType)
        {
            if (root == null || dtCaption == null) return;

            var rows = dtCaption.Select($"ModuleType = '{moduleType}' AND CaptionType = 27");
            foreach (DataRow row in rows)
            {
                try
                {
                    string controlName  = Convert.ToString(row["CaptionName"]);
                    string captionText  = Convert.ToString(row["CaptionValue"]);
                    if (string.IsNullOrEmpty(controlName)) continue;

                    var element = root.FindName(controlName);
                    if (element == null) continue;

                    if (element is System.Windows.Controls.TextBlock tb)
                        tb.Text = captionText;
                    else if (element is System.Windows.Controls.Button btn)
                        btn.Content = captionText;
                    else if (element is System.Windows.Controls.Label lbl)
                        lbl.Content = captionText;
                    else if (element is System.Windows.Controls.RadioButton rb)
                        rb.Content = captionText;
                    else if (element is ToggleButton tbtn)
                        tbtn.Content = captionText;
                    else if (element is System.Windows.Controls.TabItem ti)
                        ti.Header = captionText;
                    else if (element is System.Windows.Documents.Run run)
                        run.Text = captionText;
                }
                catch { /* non-fatal — skip bad row */ }
            }
        }

        // ── Module display names (single source: the Home screen captions) ───
        //
        // The Home tiles get their module names from the UserCaptions table
        // (ModuleType 'Home', CaptionType 27) keyed by the tile's caption control
        // name — see HomeView.LoadCaptions -> LoadCaptionWPF. Manage Roles shows the
        // same modules, so it reads the SAME caption rows through the map below
        // instead of the raw module.ModuleName column. That keeps both screens in
        // step and makes Manage Roles follow the user's selected language too.
        //
        // Keyed by ModuleKey (the module table's key, also the Tag on every Home
        // tile). A module with no entry here — e.g. one added later in Add/Edit
        // Module — simply keeps its configured ModuleName.

        private static readonly Dictionary<string, string> HomeModuleCaptionNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "DeviceRegistration", "btnRegDevice"          },
                { "ImportVideos",       "btnImportVideo"        },
                { "SearchVideo",        "btnSearchVideo"        },
                { "SearchDevice",       "btnSearchDevice"       },
                { "SearchReserveVideo", "btnReserveVideo"       },
                { "SearchLog",          "btnSearchLog"          },
                { "SearchDeviceList",   "btnSearchDeviceList"   },
                { "LiveDetails",        "btnLiveDetails"        },
                { "ReviewVideo",        "ReviewVideo"           },
                { "SearchUser",         "btnUserSearch"         },
                { "UserRegistration",   "btnUserCreation"       },
                { "MapUserAccess",      "btnMapUserAccess"      },
                { "ManageRoles",        "btnManageRoles"        },
                { "CustomerDetails",    "btn_Customer"          },
                { "Settings",           "btnConfig"             },
                { "CustomFields",       "btnCustomefld"         },
                { "P3000Setup",         "btnP3000Settings"      },
                { "GenerateDeviceList", "btnGenerateDeviceList" }
            };

        /// <summary>
        /// The module name as it is shown on the Home screen, in the user's selected
        /// language. Falls back to <paramref name="fallbackName"/> (normally the
        /// module table's ModuleName) whenever the module has no Home tile, the
        /// caption row is missing, or captions have not been loaded yet — so nothing
        /// ever renders blank.
        /// </summary>
        /// <param name="moduleKey">Module key from the module table (also the Home tile's Tag).</param>
        /// <param name="fallbackName">Name to keep when no Home caption applies.</param>
        /// <param name="dtCaption">Caption table; defaults to <see cref="UserSession.UserCaptions"/>.</param>
        public static string GetModuleDisplayName(string moduleKey, string fallbackName, DataTable dtCaption = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(moduleKey)) return fallbackName;

                if (!HomeModuleCaptionNames.TryGetValue(moduleKey.Trim(), out string captionName))
                    return fallbackName;

                DataTable captions = dtCaption ?? UserSession.UserCaptions;
                if (captions == null) return fallbackName;

                // Same filter LoadCaptionWPF uses for the Home tiles.
                string caption = LoadDropDownDefaultValue("Home", 27, captionName, captions);

                return string.IsNullOrWhiteSpace(caption) ? fallbackName : caption;
            }
            catch
            {
                // Naming is cosmetic — never let a bad/missing caption row break the screen.
                return fallbackName;
            }
        }

        /// <summary>
        /// Returns the page/form header value from the UserCaptions table (CaptionType 39).
        /// </summary>
        public static string LoadFormHeaderValueWPF(string moduleType, string captionName, DataTable dtCaption)
        {
            if (dtCaption == null) return string.Empty;
            var rows = dtCaption.Select($"ModuleType = '{moduleType}' AND CaptionName = '{captionName}' AND CaptionType = 39");
            foreach (DataRow row in rows)
                return Convert.ToString(row["CaptionValue"]);
            return string.Empty;
        }

        public static void LoadCaption(Form objForm, DataTable dtCaption, string ModuleType)
        {
            if (objForm == null || dtCaption == null)
            {
                return;
            }


            // Filter the DataTable for the specified ModuleName
            DataRow[] filteredRows = dtCaption.Select($"ModuleType = '{ModuleType}' AND CaptionType = 27");


            foreach (DataRow row in filteredRows)
            {
                try
                {
                    string controlName = row["CaptionName"].ToString();
                    string captionText = row["CaptionValue"].ToString();

                    // Find the control by name
                    Control[] controls = objForm.Controls.Find(controlName, true);
                    if (controls.Length > 0)
                    {

                        controls[0].Text = captionText; // Set the text of the found control
                    }




                }
                catch (Exception ex)
                {
                    throw ex;
                }
            }
        }

        public static string LoadAlertMessage(string ModuleType, int CaptionType, string CaptionName, DataTable dtCaption, ref string captionheader)
        {
            string alertMessage = string.Empty;
            // Filter the DataTable for the specified ModuleName
            DataRow[] filteredRows = dtCaption.Select($"ModuleType = '{ModuleType}'AND CaptionName = '{CaptionName}' AND CaptionType = '{CaptionType}'");
            foreach (DataRow row in filteredRows)
            {
                try
                {
                    alertMessage = Convert.ToString(row["CaptionValue"]);
                    captionheader = Convert.ToString(row["captionheader"]);
                }
                catch (Exception ex)
                {
                    throw ex;

                }
            }
            return alertMessage;
        }

        public static void LoadDataGridViewHeaders(DataGridView dataGridView, string ModuleType, int CaptionType, string CaptionName, DataTable dtCaption)
        {
            try
            {
                string xmlString = string.Empty;
                DataRow[] filteredRows = dtCaption.Select($"ModuleType = '{ModuleType}'AND CaptionName = '{CaptionName}' AND CaptionType = '{CaptionType}'");
                foreach (DataRow row in filteredRows)
                {
                    try
                    {
                        xmlString = Convert.ToString(row["CaptionValue"]);
                    }
                    catch (Exception ex)
                    {
                        throw ex;
                    }
                }

                // Load the XML from the string
                XmlDocument xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(xmlString); // Load XML from string

                // Iterate through each header in the XML
                foreach (XmlNode headerNode in xmlDoc.SelectNodes("/Headers/Header"))
                {
                    string columnName = string.Empty;
                    string headerText = string.Empty;
                    Int16 Width = 0;
                    bool isVisible = false; // Default value
                    bool ReadOnly = false;
                    string DefaultCellStyleFormat = string.Empty;
                    Int16 DisplayIndex = 0;

                    if (headerNode["ColumnName"] != null && !string.IsNullOrEmpty(headerNode["ColumnName"].InnerText))
                    {
                        columnName = Convert.ToString(headerNode["ColumnName"].InnerText);
                    }

                    if (headerNode["HeaderText"] != null && !string.IsNullOrEmpty(headerNode["HeaderText"].InnerText))
                    {
                        headerText = Convert.ToString(headerNode["HeaderText"].InnerText);
                    }


                    if (headerNode["Width"] != null && !string.IsNullOrEmpty(headerNode["Width"].InnerText))
                    {
                        Width = Convert.ToInt16(headerNode["Width"].InnerText);
                    }

                    if (headerNode["Visible"] != null && !string.IsNullOrEmpty(headerNode["Visible"].InnerText))
                    {
                        isVisible = Convert.ToBoolean(headerNode["Visible"].InnerText);
                    }

                    if (headerNode["ReadOnly"] != null && !string.IsNullOrEmpty(headerNode["ReadOnly"].InnerText))
                    {
                        ReadOnly = Convert.ToBoolean(headerNode["ReadOnly"].InnerText);
                    }

                    if (headerNode["DefaultCellStyleFormat"] != null && !string.IsNullOrEmpty(headerNode["DefaultCellStyleFormat"].InnerText))
                    {
                        DefaultCellStyleFormat = Convert.ToString(headerNode["DefaultCellStyleFormat"].InnerText);
                    }
                    if (headerNode["DisplayIndex"] != null && !string.IsNullOrEmpty(headerNode["DisplayIndex"].InnerText))
                    {
                        DisplayIndex = Convert.ToInt16(headerNode["DisplayIndex"].InnerText);
                    }

                    // Find the corresponding column in the DataGridView and set the header text
                    foreach (DataGridViewColumn column in dataGridView.Columns)
                    {
                        if (column.Name.ToUpper() == columnName.ToUpper())
                        {
                            column.HeaderText = headerText;
                            column.Width = Width;
                            column.Visible = isVisible;
                            column.ReadOnly = ReadOnly;
                            column.DefaultCellStyle.Format = DefaultCellStyleFormat;
                            if (DisplayIndex > 0)
                            {
                                column.DisplayIndex = dataGridView.Columns.Count - DisplayIndex;
                            }
                            break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        /// <summary>
        /// WPF equivalent of LoadDataGridViewHeaders — reads the same XML caption blob
        /// and applies Header, Width, Visibility, IsReadOnly, and DisplayIndex to
        /// columns in a WPF DataGrid.  Column matching uses SortMemberPath (for bound
        /// columns) and falls back to the current Header string (for template columns).
        /// </summary>
        public static void LoadDataGridViewHeadersWPF(
            System.Windows.Controls.DataGrid dataGrid,
            string ModuleType, int CaptionType, string CaptionName,
            DataTable dtCaption)
        {
            try
            {
                if (dataGrid == null || dtCaption == null) return;

                // ── 1. Fetch the XML blob ────────────────────────────────────────
                string xmlString = string.Empty;
                DataRow[] filteredRows = dtCaption.Select(
                    $"ModuleType = '{ModuleType}' AND CaptionName = '{CaptionName}' AND CaptionType = '{CaptionType}'");
                foreach (DataRow row in filteredRows)
                    xmlString = Convert.ToString(row["CaptionValue"]);

                if (string.IsNullOrWhiteSpace(xmlString)) return;

                // ── 2. Parse XML ─────────────────────────────────────────────────
                XmlDocument xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(xmlString);

                // ── 3. Apply to each column ──────────────────────────────────────
                foreach (XmlNode headerNode in xmlDoc.SelectNodes("/Headers/Header"))
                {
                    string columnName   = headerNode["ColumnName"]            ?.InnerText ?? string.Empty;
                    string headerText   = headerNode["HeaderText"]            ?.InnerText ?? string.Empty;
                    string widthStr     = headerNode["Width"]                 ?.InnerText ?? string.Empty;
                    string visibleStr   = headerNode["Visible"]               ?.InnerText ?? string.Empty;
                    string readOnlyStr  = headerNode["ReadOnly"]              ?.InnerText ?? string.Empty;
                    string displayIdxStr= headerNode["DisplayIndex"]          ?.InnerText ?? string.Empty;

                    if (string.IsNullOrEmpty(columnName)) continue;

                    short  width        = string.IsNullOrEmpty(widthStr)      ? (short)0     : Convert.ToInt16(widthStr);
                    bool   isVisible    = string.IsNullOrEmpty(visibleStr)    ? false        : Convert.ToBoolean(visibleStr);
                    bool   isReadOnly   = string.IsNullOrEmpty(readOnlyStr)   ? false        : Convert.ToBoolean(readOnlyStr);
                    short  displayIndex = string.IsNullOrEmpty(displayIdxStr) ? (short)0     : Convert.ToInt16(displayIdxStr);

                    foreach (System.Windows.Controls.DataGridColumn col in dataGrid.Columns)
                    {
                        // Match by SortMemberPath (bound columns) or current Header string
                        string colKey = !string.IsNullOrEmpty(col.SortMemberPath)
                            ? col.SortMemberPath
                            : Convert.ToString(col.Header) ?? string.Empty;

                        if (!string.Equals(colKey, columnName, StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (!string.IsNullOrEmpty(headerText))
                            col.Header = headerText;

                        if (width > 0)
                            col.Width = new System.Windows.Controls.DataGridLength(width);

                        col.Visibility = isVisible
                            ? System.Windows.Visibility.Visible
                            : System.Windows.Visibility.Collapsed;

                        col.IsReadOnly = isReadOnly;

                        if (displayIndex > 0 && displayIndex <= dataGrid.Columns.Count)
                            col.DisplayIndex = dataGrid.Columns.Count - displayIndex;

                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public static string LoadDropDownDefaultValue(string ModuleType, int CaptionType, string CaptionName, DataTable dtCaption)
        {
            string DefaultValue = string.Empty;
            // Filter the DataTable for the specified ModuleName
            DataRow[] filteredRows = dtCaption.Select($"ModuleType = '{ModuleType}'AND CaptionName = '{CaptionName}' AND CaptionType = '{CaptionType}'");
            foreach (DataRow row in filteredRows)
            {
                try
                {
                    DefaultValue = Convert.ToString(row["CaptionValue"]);
                }
                catch (Exception ex)
                {
                    throw ex;

                }
            }
            return DefaultValue;
        }
        public static string LoadFormHeaderValue(string ModuleType, int CaptionType, string CaptionName, DataTable dtCaption)
        {
            string DefaultValue = string.Empty;
            // Filter the DataTable for the specified ModuleName
            DataRow[] filteredRows = dtCaption.Select($"ModuleType = '{ModuleType}'AND CaptionName = '{CaptionName}' AND CaptionType = '{CaptionType}'");
            foreach (DataRow row in filteredRows)
            {
                try
                {
                    DefaultValue = Convert.ToString(row["CaptionValue"]);
                }
                catch (Exception ex)
                {
                    throw ex;

                }
            }
            return DefaultValue;
        }
        public static DateTime GetFileCreationTime(string sourceFile, int deviceTypeID, ref bool IsError)
        {
            // Default to current time if file creation time cannot be determined
            DateTime fileCreationDate = DateTime.Now;

            // Get the filename from the source path
            string filename = Path.GetFileName(sourceFile);
            var fileInfo = new FileInfo(sourceFile);

            // Handle different device types
            switch (deviceTypeID)
            {

                case 14:
                    // Get CreationTime and LastWriteTime
                    DateTime creationTime = fileInfo.CreationTime;
                    DateTime lastWriteTime = fileInfo.LastWriteTime;

                    // Take the earlier of the two times
                    fileCreationDate = (creationTime < lastWriteTime) ? creationTime : lastWriteTime;
                    break;
                case 11:
                case 12:
                case 13:
                    try
                    {
                        // Split the filename by underscores
                        string[] parts = filename.Split('_');

                        // Check if the parts array has enough elements
                        if (parts.Length >= 3)
                        {
                            // Extract the date and time parts
                            string datePart = parts[1]; // "20250401"
                            string timePart = parts[2].Substring(0, 9); // "150942"

                            // Combine date and time into a single string
                            string dateTimeString = $"{datePart} {timePart}";

                            // Try to parse the date and time
                            if (DateTime.TryParseExact(dateTimeString, "yyyyMMdd HHmmssfff", null, System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
                            {
                                fileCreationDate = parsedDate;
                            }
                            else
                            {
                                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                                commonService.LogError("Unable to get the file creation date from the file name for the file :" + filename);
                                IsError = true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LogError(ex.Message);
                        IsError = true;
                    }

                    break;

                default:
                    // Unsupported device type, return current time
                    DateTime defcreationTime = fileInfo.CreationTime;
                    DateTime deflastWriteTime = fileInfo.LastWriteTime;

                    // Take the earlier of the two times
                    fileCreationDate = (defcreationTime < deflastWriteTime) ? defcreationTime : deflastWriteTime;
                    break;
            }

            return fileCreationDate;
        }

        public static void LogError(string errorMessage)
        {
            string LogFolderpath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(LogFolderpath))
            {
                Directory.CreateDirectory(LogFolderpath);
            }
            string logFilePath = Path.Combine(LogFolderpath, "ErrorLog.txt");
            string logMessage = $"{DateTime.Now}: {errorMessage}{Environment.NewLine}";

            try
            {
                File.AppendAllText(logFilePath, logMessage);
            }
            catch (Exception logEx)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SaveLog", 28, "Logfailed", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + " " + logEx.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public static string GenerateContent(string content)
        {
            try
            {
                return ClsAegentCommon.GenerateLogo(content, 2);
            }

            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to decrypt value: " + ex.Message);

                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("ReserveVideoEdit", 28, "DecryptError", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                return string.Empty;
            }

        }

        public static string DeGenerateContent(string content)
        {
            try
            {
                return ClsAegentCommon.GenerateLogo(content, 1);
            }

            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to encrypt value: " + ex.Message);
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("CustomerSettings", 28, "EncryptError", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                return string.Empty;
            }

        }

        // ── Validate user licence limit ─────────────────────────────────────────
        // Shared so it can be checked when the User Creation module is entered
        // (SearchUser's "Create User" button, Home tile, and sidebar navigation)
        // rather than only when the Create User button on the registration form is clicked.
        public static bool ValidateUsersLimit()
        {
            try
            {
                var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var dt = biz.ValidateDeviceUserLimit(UserSession.CustomerID);
                if (dt != null && dt.Rows.Count > 0)
                {
                    int noofUsers = Convert.ToInt32(dt.Rows[0]["NoofUsers"] ?? 0);
                    if (UserSession.NoofUsers <= noofUsers)
                    {
                        string cap = string.Empty;
                        string msg = LoadAlertMessage("UserRegistration", 28, "ValidateNoofUsers",
                            UserSession.UserCaptions, ref cap);
                        if (string.IsNullOrWhiteSpace(cap)) cap = "User Limit";
                        ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("ValidateUsersLimit: " + ex.Message);
            }
            return true;
        }

        // ── Validate device licence limit ───────────────────────────────────────
        // Shared so it can be checked when the Device Registration module is entered
        // (sidebar "Register Device" nav item) rather than only when the
        // Submit button on the registration form is clicked.
        public static bool ValidateDevicesLimit()
        {
            try
            {
                var biz = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                var dt = biz.ValidateDeviceUserLimit(UserSession.CustomerID);
                int used = (dt != null && dt.Rows.Count > 0 && dt.Rows[0]["NoofDevices"] != null)
                           ? Convert.ToInt32(dt.Rows[0]["NoofDevices"]) : 0;
                if (UserSession.NoofDevices <= used)
                {
                    string cap = string.Empty;
                    string msg = LoadAlertMessage("DeviceRegistration", 28, "ValidateNoofDevice",
                        UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "Device limit reached. Cannot register more devices.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Device Limit";
                    ModernAlert.Show(msg, cap, MessageBoxButton.OK, MessageBoxImage.Information);
                    return false;
                }
            }
            catch (Exception ex)
            {
                LogError("ValidateDevicesLimit: " + ex.Message);
            }
            return true;
        }

        public static void MapNetworkDrive(string networkPath, string username, string password)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "net",
                Arguments = $"use \"{networkPath}\" /user:{username} \"{password}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(psi))
            {
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    string error = process.StandardError.ReadToEnd();
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("HomeForm", 28, "MapDrive", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage + " " + error, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        public static void DisconnectNetworkDrive(string networkPath)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "net",
                Arguments = $"use \"{networkPath}\" /delete",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(psi))
            {
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    string error = process.StandardError.ReadToEnd();
                    string AlertCaption = string.Empty;
                    string AlertMessage = string.Empty;
                    AlertMessage = ClsCommon.LoadAlertMessage("HomeForm", 28, "UnMapDrive", UserSession.UserCaptions, ref AlertCaption);
                    ModernAlert.Show(AlertMessage + " " + error, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }
    }
}
