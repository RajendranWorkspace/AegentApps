using AegentDataLibrary.DataModels;
using AegentVMS.BAL;
using AegentVMS.Common;
using AegentVMS.DAL;
using AegentVMS.WPF.BAL;
using PortableDeviceApiLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using System.Xml.Linq;
using static Azure.Core.HttpHeader;

// Portable Device Folder
namespace PortableDevices
{
    public class PortableDeviceFolder : PortableDeviceObject
    {
        public PortableDeviceFolder(string id, string name) : base(id, name)
        {
            this.Files = new List<PortableDeviceObject>();
        }

        public IList<PortableDeviceObject> Files { get; private set; }

        /**
         * Device must be connected!
         * 
         * Returns the id of the new folder.
         */
        public PortableDeviceFolder CreateDir(PortableDevice device, string folderName)
        {
            PortableDeviceFolder result = null;

            try
            {
                String newFolderId = "";

                // Already got folderName?
                result = FindDir(folderName);
                if (null == result)
                {
                    IPortableDeviceContent content = device.getContents();

                    // Get the properties of the object
                    IPortableDeviceProperties properties;
                    content.Properties(out properties);

                    IPortableDeviceValues createFolderValues = GetRequiredCreateDirPropertiesForContentType(Id, folderName);

                    content.CreateObjectWithPropertiesOnly(createFolderValues, ref newFolderId);

                    // Last, add to list of files.
                    result = new PortableDeviceFolder(newFolderId, folderName);

                    this.Files.Add(result);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while creating the directory: " + ex.Message);
                result = null;
            }

            return result;

        }

        private IPortableDeviceValues GetRequiredCreateDirPropertiesForContentType(string parentFolderId, string folderName)
        {
            IPortableDeviceValues values = new PortableDeviceTypesLib.PortableDeviceValues() as IPortableDeviceValues;

            var WPD_OBJECT_PARENT_ID = new _tagpropertykey();
            WPD_OBJECT_PARENT_ID.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_PARENT_ID.pid = 3;
            values.SetStringValue(ref WPD_OBJECT_PARENT_ID, parentFolderId);

            var WPD_OBJECT_ORIGINAL_FILE_NAME = new _tagpropertykey();
            WPD_OBJECT_ORIGINAL_FILE_NAME.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_ORIGINAL_FILE_NAME.pid = 12;
            values.SetStringValue(WPD_OBJECT_ORIGINAL_FILE_NAME, Path.GetFileName(folderName));

            var WPD_OBJECT_NAME = new _tagpropertykey();
            WPD_OBJECT_NAME.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_NAME.pid = 4;
            values.SetStringValue(WPD_OBJECT_NAME, Path.GetFileName(folderName));

            var WPD_OBJECT_CONTENT_TYPE = new _tagpropertykey();
            WPD_OBJECT_CONTENT_TYPE.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_CONTENT_TYPE.pid = 7;
            Guid WPD_CONTENT_TYPE_FOLDER = new Guid(0x27E2E392, 0xA111, 0x48E0, 0xAB, 0x0C, 0xE1, 0x77, 0x05, 0xA0, 0x5F, 0x85);
            values.SetGuidValue(WPD_OBJECT_CONTENT_TYPE, WPD_CONTENT_TYPE_FOLDER);

            var WPD_OBJECT_FORMAT = new _tagpropertykey();
            WPD_OBJECT_FORMAT.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_FORMAT.pid = 6;
            Guid WPD_OBJECT_FORMAT_PROPERTIES_ONLY = new Guid(0x30010000, 0xAE6C, 0x4804, 0x98, 0xBA, 0xC5, 0x7B, 0x46, 0x96, 0x5F, 0xE7);
            values.SetGuidValue(WPD_OBJECT_FORMAT, WPD_OBJECT_FORMAT_PROPERTIES_ONLY);

            return values;
        }

        public void DeleteFile(PortableDevice device, String name)
        {
            PortableDeviceFile fileToDelete = null;
            try
            {
                foreach (var file in Files)
                {
                    if (file is PortableDeviceFile && name.Equals(file.Name))
                    {
                        fileToDelete = (PortableDeviceFile)file;
                        break;
                    }
                }

                // Got file?
                if (null != fileToDelete)
                {
                    //device.DisconnectConnect();
                    device.EnsureConnected();
                    device.DeleteFile(fileToDelete);
                    Files.Remove(fileToDelete);
                }
            }
            catch (Exception ex)
            {
                throw (ex);
            }
            finally
            {
                device.Disconnect();
            }
        }

        /**
         * CopyFolderToPhone
         */
        public void CopyFolderToPhone(PortableDevice device, String pcPath, String phonePath)
        {
            String errors = "";

            // Get all the files in the dir.
            string[] files = Directory.GetFiles(pcPath, "*.*", SearchOption.TopDirectoryOnly);
            foreach (var fn in files)
            {
                try
                {
                    device.TransferContentToDevice(this, fn);
                }
                catch (Exception ex)
                {
                    errors += @"\n\n" + ex.Message;
                }
            }

            // Got errors?
            if (!String.IsNullOrEmpty(errors))
            {
                throw new Exception(errors);
            }
        }
        //private string Decrypt(string value)
        //{
        //    var objDecrypt = new TnetEncrypt.ClsEncrypt();
        //    return objDecrypt.Decrypt(value);
        //}
        public bool IsAzureChecked(string decryptedContent)
        {
            var xmlDocument = XDocument.Parse(decryptedContent);
            var serverSettings = xmlDocument.Element("ServerSettings");
            return serverSettings?.Element("rdoAzure")?.Value == "true";
        }

        public bool IsAWSChecked(string decryptedContent)
        {
            var xmlDocument = XDocument.Parse(decryptedContent);
            var serverSettings = xmlDocument.Element("ServerSettings");
            return serverSettings?.Element("rdoAWS")?.Value == "true";
        }
        public void CopyFolderToPC(PortableDevice device, string pcPath, List<PortableDeviceFile> filesToCopy, BackgroundWorker worker, int totalFiles, ref int totalErrorFiles)
        {
            string errors = "";
            int fileCount = 0;
            List<PortableDeviceFile> successfullyCopiedFiles = new List<PortableDeviceFile>();
            // string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
            //string settingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Aegent_Settings.txt");
            bool isAzureChecked = false;
            bool isAWSChecked = false;
            bool isSFTPChecked = false;
            string settingsFileData = UserSession.CustomerKeyData;
            if (!string.IsNullOrWhiteSpace(settingsFileData))
            //   if (File.Exists(settingsFilePath))
            {
                //string encryptedContent = File.ReadAllText(settingsFilePath);
                string decryptedContent = ClsCommon.GenerateContent(settingsFileData);
                isAzureChecked = IsAzureChecked(decryptedContent);
                isAWSChecked = IsAWSChecked(decryptedContent);
                isSFTPChecked = IsAzureChecked(decryptedContent);
            }


            string currentDate = DateTime.Now.ToString("yyyyMMdd");
            string dateWiseFolderPath = Path.Combine(pcPath, currentDate);
            bool IsFileCopied = false;

            // Go through all the files on the Phone.
            foreach (var file in filesToCopy)
            {
                if (worker != null && worker.CancellationPending)
                {
                    // Stop copying if cancel requested
                    break;
                }

                try
                {
                    if (file is PortableDeviceFile)
                    {

                        // Create the destination path for the file
                        string destinationFilePath = Path.Combine(dateWiseFolderPath); //Modified by alagar

                        //string destinationFile = Path.Combine(dateWiseFolderPath, file.Name);

                        //string localFilePath = Path.Combine(pcPath, file.Name);
                        IsFileCopied = device.TransferContentFromDevice((PortableDeviceFile)file, destinationFilePath, file.Name);

                        // Add to the list of successfully copied files
                        //successfullyCopiedFiles.Add((PortableDeviceFile)file);
                        if (UserSession.DeleteAfterCopy && IsFileCopied)
                        {
                            try
                            {
                                device.DeleteFile((PortableDeviceFile)file);
                            }
                            catch (Exception ex)
                            {
                                errors += "Error while deleting the file after copying it - " + ex.Message + " ";
                            }
                           
                        }
                        //device.DeleteFile((PortableDeviceFile)file);
                    }
                    else
                    {
                        errors += @"Could not find file:" + file.Name;
                    }
                }
                catch (Exception ex)
                {
                    errors += " " + ex.Message + " ";
                }

                if (IsFileCopied)
                {
                    //FileInfo fileInfo = new FileInfo(UserSession.LocalPath + @"\" + file.Name);
                    FileInfo fileInfo = new FileInfo(dateWiseFolderPath + @"\" + file.Name);
                    DateTime dtFileCreation = DateTime.Now;

                    // Create the date-wise folder if it doesn't exist
                    if (!Directory.Exists(dateWiseFolderPath))
                    {
                        Directory.CreateDirectory(dateWiseFolderPath);
                    }

                    string strFilePath = dateWiseFolderPath.Replace(pcPath + "\\", "");

                    if (fileInfo.LastWriteTime > fileInfo.CreationTime)
                    {
                        dtFileCreation = fileInfo.LastWriteTime;
                    }
                    else
                    {
                        dtFileCreation = fileInfo.CreationTime;
                    }

                    bool isDateTimeError = false;
                    DateTime VideoFileCreationDate = ClsCommon.GetFileCreationTime(file.Name, UserSession.DeviceTypeID, ref isDateTimeError);

                    if (!isDateTimeError)
                    {
                        var fileDetails = new DeviceFiles
                        {
                            FileName = file.Name,
                            FilePath = strFilePath, //UserSession.LocalPath,
                            FileDate = VideoFileCreationDate, //fileInfo.LastWriteTime,   /* DateTime.Now,*/
                                                              //FileDate = ((PortableDevices.PortableDeviceFile)file).,
                            FileType = Path.GetExtension(file.Name).TrimStart('.'),
                            FileLength = ((PortableDevices.PortableDeviceFile)file).size,
                            CustomerID = UserSession.CustomerID,
                            UserID = UserSession.UserID,
                            DeviceItemID = UserSession.DeviceItemID,
                            RestoreDate = null,
                            IsReserve = false,
                            ReserveDate = null,
                            IsActive = true
                        };

                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        commonService.InsertDeviceFile(fileDetails);

                       

                        // Increment the file count and report progress
                        fileCount++;
                    }

               
                }
                else
                {
                    totalErrorFiles++;
                }
                int progressPercentage = (fileCount * 100) / totalFiles;
                worker.ReportProgress(progressPercentage);
            }

            // Got errors?
            //if (!string.IsNullOrEmpty(errors))
            //{
            //    throw new Exception(errors);
            //}

            //if (successfullyCopiedFiles.Count == Files.Count)
            //{
            //    var result = MessageBox.Show("Do you want to delete the copied files from the Camera?", "Delete Files", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            //    if (result == DialogResult.Yes)
            //    {
            //        foreach (var file in successfullyCopiedFiles)
            //        {
            //            try
            //            {
            //                device.DeleteFile(file);
            //            }
            //            catch (Exception ex)
            //            {
            //                errors += " " + ex.Message + " ";
            //            }
            //        }

            //        if (!string.IsNullOrEmpty(errors))
            //        {
            //            throw new Exception(errors);
            //        }
            //    }
            //}
            //else
            //{
            //    MessageBox.Show("Not all files were copied successfully. No files will be deleted from the Camera.", "Copy Incomplete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            //}
        }



        /**
         * FindDir - look in dir passed in and also in any subdirs.
         */
        public PortableDeviceFolder FindDir(String path)
        {
            PortableDeviceFolder result = null;
            try
            {
                foreach (var word in path.Split('\\'))
                {
                    if (Name.Equals(word))
                    {
                        result = (PortableDeviceFolder)this;
                        break;
                    }

                    else
                    {
                        foreach (var sub_data in Files)
                        {
                            if (sub_data is PortableDeviceFolder)
                            {
                                if (sub_data.Name.Equals(word))
                                {
                                    String subPath = last(path, word);
                                    result = ((PortableDeviceFolder)sub_data).FindDir(subPath);
                                    break;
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
            return result;
        }

        public PortableDeviceFile FindFile(String fileName)
        {
            // First look for file in dir passed in.
            PortableDeviceFile result = null;
            if (null == result)
            {
                // Now look in subdirs.
                try
                {
                    foreach (var sub_data in Files)
                    {
                        if (sub_data.Name.Equals(fileName))
                        {
                            result = (PortableDeviceFile)sub_data;
                            break;
                        }
                        else
                        {
                            String matchStr = matching(sub_data.Name, fileName);
                            if (matchStr.Length > 0)
                            {
                                result = (PortableDeviceFile)sub_data;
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
            return result;
        }

        /**
         * Enumerate the contents of the folder.
         */
        internal static void EnumerateContents(ref IPortableDeviceContent content, PortableDeviceFolder parent)
        {
            parent.Files.Clear();
            // Get the properties of the object
            IPortableDeviceProperties properties;
            content.Properties(out properties);

            // Enumerate the items contained by the current object
            IEnumPortableDeviceObjectIDs objectIds;
            content.EnumObjects(0, parent.Id, null, out objectIds);

            uint fetched = 0;
            do
            {
                string objectId;

                objectIds.Next(1, out objectId, ref fetched);
                if (fetched > 0)
                {
                    var currentObject = WrapObject(properties, objectId);

                    parent.Files.Add(currentObject);
                }
            } while (fetched > 0);
        }

        /**
         * Wrap Object
         */
        private static PortableDeviceObject WrapObject(IPortableDeviceProperties properties, string objectId)
        {
            IPortableDeviceKeyCollection keys;
            properties.GetSupportedProperties(objectId, out keys);

            IPortableDeviceValues values;
            properties.GetValues(objectId, keys, out values);

            // Get the name of the object
            string name = string.Empty;
            var property = new _tagpropertykey();
            property.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            property.pid = 12;
            try { values.GetStringValue(property, out name); }
            catch (Exception)
            {
                property.pid = 4;
                try { values.GetStringValue(property, out name); }
                catch (Exception) { name = "Unknown"; }
            }


            // Get the type of the object
            Guid contentType;
            property = new _tagpropertykey();
            property.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            property.pid = 7;
            values.GetGuidValue(property, out contentType);

            var folderType = new Guid(0x27E2E392, 0xA111, 0x48E0, 0xAB, 0x0C, 0xE1, 0x77, 0x05, 0xA0, 0x5F, 0x85);
            var functionalType = new Guid(0x99ED0160, 0x17FF, 0x4C44, 0x9D, 0x98, 0x1D, 0x7A, 0x6F, 0x94, 0x19, 0x21);

            if (contentType == folderType || contentType == functionalType)
            {
                return new PortableDeviceFolder(objectId, name);
            }

            // Get the size of the object
            long objSiz;
            property = new _tagpropertykey();
            property.fmtid = new Guid("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C");
            property.pid = 11; //WPD_OBJECT_SIZE;
            values.GetSignedLargeIntegerValue(property, out objSiz);

            return new PortableDeviceFile(objectId, name, objSiz);
        }

        /**
         * Return the string that matches both from beginning.
         */
        public static String matching(String str1, String str2)
        {
            String result = "";
            for (int pos = 0; pos < str1.Length; pos++)
            {
                if (str1[pos].Equals(str2[pos]))
                {
                    result = str1.Substring(0, pos);
                }
                else
                {
                    break;
                }
            }
            return result;
        }

        /**
         * Return the rest of the string after the target.
         */
        public static String last(String path, String target)
        {
            String result = "";
            int start = 0;
            if (path.Equals(target))
            {
                result = target;
            }
            else if (path.Length > target.Length)
            {
                start = path.LastIndexOf(target);
                if (start >= 0)
                {
                    result = path.Substring(start + target.Length);
                }
            }

            // Skip any leading slashes.
            if (result[0].Equals('\\'))
            {
                result = result.Substring(1);
            }
            return result;
        }


    }
}