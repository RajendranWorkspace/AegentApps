using AegentDataLibrary.DataModels;
 
using AegentVMSCamApp;
//using AegentVMSCamApp.DAL;
using AegentDataLibrary.DataModels;
using Azure.Core;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AegentCamApp.DAL
{
    public class CommonService  
    {
        public bool isLocal { get; private set; }
        public bool isServer { get; private set; }

        public CommonService(bool isLocal, bool isServer)
        {
            this.isLocal = isLocal;
            this.isServer = isServer;
        }
        public void InsertCustomerData(CustomerRegister customerRegister)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.InsertCustomerData(customerRegister);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.InsertCustomerData(customerRegister);
                }
            }
            catch (Exception)
            {

                throw;
            }
        }
        public bool CheckIfUsernameExists(string username)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    return dataHelper.CheckIfUsernameExists(username);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    return dataHelper.CheckIfUsernameExists(username);
                }
            }
            catch (Exception)
            {

                throw;
            }
            return false;
        }

        public UserLoginDetails ValidateUser(LoginRequest loginRequest)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    return dataHelper.ValidateUser(loginRequest.Username, loginRequest.Password);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    return dataHelper.ValidateUser(loginRequest.Username, loginRequest.Password);
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error validating user", ex);
            }
        }
        public int RegisterDevice(Device device)
        {
            try
            {
                device.CustomerID = UserSession.CustomerID;
                device.UserID = UserSession.UserID;
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    return dataHelper.RegisterDevice(device);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    return dataHelper.RegisterDevice(device);
                }
                return 0;
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error registering device", ex);
            }
        }
        public List<UserDeviceDto> GetUserDeviceDetails(int customerId, int userID)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    return dataHelper.GetUserDeviceDetails(customerId, userID);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    return dataHelper.GetUserDeviceDetails(customerId, userID);
                }
                return null;
            }
            catch (Exception)
            {

                throw;
            }
        }
        public async Task<List<string>> GetDeviceFileNamesAsync(DeviceFileRequest device)
        {
            if (isLocal)
            {
                var dataHelper = new SqliteDataHelper();
                return dataHelper.GetDeviceFileNames(device);
            }
            else if (isServer)
            {
                var dataHelper = new SqlDataHelper();
                return await dataHelper.GetDeviceFileNamesAsync(device);
            }

            return new List<string>();
        }
        public List<DeviceCustomerDetails> GetUserDeviceDetailsById(int customerId)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    var deviceCustomerDetails = dataHelper.GetUserDeviceDetailsById(customerId);
                    return deviceCustomerDetails;
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    return dataHelper.GetUserDeviceDetailsById(customerId);
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error retrieving device customer details", ex);
            }
        }
        public void InsertDeviceFile(DeviceFiles fileDetails)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.InsertDeviceFile(fileDetails);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.InsertDeviceFile(fileDetails);
                }
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error copying files", ex);
            }
        }
        public DataTable SearchUserDeviceFileDetails(SearchVideoRequest request)
        {
            try
            {
                if (isLocal)
                {
                    DateTime? dateFrom = request.DateFrom;
                    DateTime? dateTo = request.DateTo;
                    List<int> deviceItemIDs = request.DeviceItemIDs;
                    //int? deviceItemID = request.DeviceItemID;
                    int? userID = request.UserID;

                    var dataHelper = new SqliteDataHelper();
                    DataTable results = dataHelper.SearchUserDeviceFileDetails(request);
                    return results;
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    DataTable results = dataHelper.SearchUserDeviceFileDetails(request);
                    return results;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting device files with details.", ex);
            }
        }
        public void SaveReserveGroup(ReserveGroupRequest details)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    dataHelper.SaveReserveGroup(details);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    dataHelper.SaveReserveGroup(details);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while inserting file reserve details.", ex);
            }
        }
        public DataTable SearchReserveGroup(SearchReserveGroupParameters parameters)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    DataTable dataTable = dataHelper.SearchReserveGroup(parameters);
                    return dataTable;
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    DataTable dataTable = dataHelper.SearchReserveGroup(parameters);
                    return dataTable;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting file reserve details.", ex);
            }
        }
        public void InsertUpdateDeviceUser(DeviceUserRequest request, out string errorMessage)
        {
            errorMessage = string.Empty;

            try
            {
                if (isLocal)
                {
                    // Local SQLite
                    var dataHelper = new SqliteDataHelper();
                    dataHelper.InsertUpdateDeviceUser(request, out errorMessage);

                }
                else if (isServer)
                {
                    // Server API
                    var dataHelper = new SqlDataHelper();
                    dataHelper.InsertUpdateDeviceUser(request, out errorMessage);

                }
                else
                {
                    errorMessage = "Invalid configuration: No data source specified.";

                }
            }
            catch (Exception ex)
            {
                errorMessage = "An error occurred while inserting/updating device user: " + ex.Message;

            }
        }

        public DataTable SearchDevice(DeviceUserSearchRequest request)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    return dataHelper.SearchDevice(request);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    return dataHelper.SearchDevice(request);
                }
                return new DataTable();
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving device user details.", ex);
            }
        }
        public bool IsCustomerTableEmpty()
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    return dataHelper.IsCustomerTableEmpty();
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    return dataHelper.IsCustomerTableEmpty();
                }
                return false;
            }
            catch (Exception)
            {

                throw;
            }
        }
        public void InsertDeviceLog(DeviceLog deviceLog)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    dataHelper.InsertDeviceLog(deviceLog);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    dataHelper.InsertDeviceLog(deviceLog);
                }
            }
            catch (Exception)
            {

                throw;
            }
        }


        public void LogError(string errorMessage)
        {
            string logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ErrorLog.txt");
            string logMessage = $"{DateTime.Now}: {errorMessage}{Environment.NewLine}";

            try
            {
                File.AppendAllText(logFilePath, logMessage);
            }
            catch (Exception logEx)
            {
                MessageBox.Show("Failed to log error: " + logEx.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public DataTable SearchLog(DeviceLogSearchRequest request)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    return dataHelper.SearchLog(request);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    return dataHelper.SearchLog(request);
                }
                return new DataTable();
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving device user details.", ex);
            }
        }
        public IEnumerable<DeviceFiles> GetDeviceFiles(int userId)
        {
            try
            {
                if (isLocal)
                {
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    return dataHelper.GetDeviceFiles(userId);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving device user details.", ex);
            }
            return null;
        }
        public void UpdateDeviceFile(DeviceFiles file)
        {
            try
            {
                if (isLocal)
                {
                    //var dataHelper = new SqliteDataHelper();
                    //dataHelper.UpdateDeviceFile(file);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    dataHelper.UpdateDeviceFile(file);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while updating device file details.", ex);
            }

        }

        public async Task<Stream> GetVideoStreamFromApiAsync(string filePath, long chunkStart, int chunkSize)
        {
            try
            {
                if (isLocal)
                {
                    throw new NotImplementedException("Local data retrieval is not implemented.");
                }
                else if (isServer)
                {
                    int customerId = UserSession.CustomerID; // Replace with actual customerId
                    int userId = UserSession.UserID;
                    var dataHelper = new SqlDataHelper();
                    return await dataHelper.GetVideoStreamFromApiAsync(filePath, chunkStart, chunkSize, customerId, userId);
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server configuration is specified.");
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving the video stream.", ex);
            }
        }
        public bool UpdateVideoDetails(VideoDetails videoDetails)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.UpdateVideoDetails(videoDetails);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.UpdateVideoDetails(videoDetails);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while updating video details.", ex);
            }
            return true;
        }
        public void GetVideoDetails(VideoDetails videoDetails)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.GetVideoDetails(videoDetails);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.GetVideoDetails(videoDetails);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting video details.", ex);
            }
        }
        public List<DataContracts.Tag> GetFileTags(int CustomerID)
        {
            if (isLocal)
            {
                SqliteDataHelper dataHelper = new SqliteDataHelper();
                return dataHelper.GetFileTags(CustomerID);
            }
            else if (isServer)
            {
                SqlDataHelper dataHelper = new SqlDataHelper();
                return dataHelper.GetFileTags(CustomerID);
            }
            return new List<DataContracts.Tag>();
        }
        public void InsertTag(string TagName)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.InsertTag(TagName);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.InsertTag(TagName);
                }
            }
            catch (Exception)
            {
                throw;
            }
        }
        public IEnumerable<DictionaryEntry> GetDictionaryEntries()
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    var dictionaryEntries = dataHelper.GetDictionaryEntries();
                    return dictionaryEntries;
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    var dictionaryEntries = dataHelper.GetDictionaryEntries(); // Calling the API method for server
                    return dictionaryEntries;
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }
            }
            catch (Exception ex)
            {
                // Handle exception or log it
                throw new Exception("An error occurred while fetching dictionary entries.", ex);
            }
        }
        public void InsertDeviceUserAccess(DeviceUserAccessParams accessParams)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.InsertDeviceUserAccess(accessParams);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.InsertDeviceUserAccess(accessParams);
                }
            }
            catch (Exception ex)
            {
                // Handle and log the error appropriately
                LogError("Error occurred while saving device user access: " + ex.Message);
                throw; // Optionally rethrow the exception if needed
            }
        }

        public List<DeviceUserAccess> GetUserDeviceAccess(int userID)
        {
            if (isLocal)
            {
                SqliteDataHelper dataHelper = new SqliteDataHelper();
                return dataHelper.GetUserDeviceAccess(userID);
            }
            else if (isServer)
            {
                SqlDataHelper dataHelper = new SqlDataHelper();
                return dataHelper.GetUserDeviceAccess(userID);
            }

            return new List<DeviceUserAccess>();
        }
        public void UpdateDevice(UpdateDeviceInfo deviceInfo)
        {
            if (isLocal)
            {
                SqliteDataHelper dataHelper = new SqliteDataHelper();
                dataHelper.UpdateDevice(deviceInfo);
            }
            else if (isServer)
            {
                SqlDataHelper dataHelper = new SqlDataHelper();
                dataHelper.UpdateDevice(deviceInfo);
            }
        }
        public DataTable GetCustomerKeyData(string api, string apiKey, string apiurl)
        {
            try
            {
                var dataHelper = new SqlDataHelper();
                return dataHelper.GetCustomerKeyData(api, apiKey, apiurl);
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving customer key data.", ex);
            }
        }
        public DataTable GetUserOwnedDevicesByID(int customerID, int userID)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    DataTable results = dataHelper.GetUserOwnedDevicesByID(customerID, userID);
                    return results;
                }
                else if (isServer)
                {
                    // Server logic - Call SqlDataHelper to fetch data from the API
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    return dataHelper.GetUserOwnedDevicesByID(customerID, userID);
                }

                throw new InvalidOperationException("Invalid operation: neither isLocal nor isServer is true.");
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while fetching user-owned device details.", ex);
            }
        }
        //public async Task<Stream> GetVideoStreamFromApiAsync(string filePath)
        //{
        //    try
        //    {
        //        if (isLocal)
        //        {
        //            throw new NotImplementedException("Local data retrieval is not implemented.");
        //        }
        //        else if (isServer)
        //        {
        //            var dataHelper = new SqlDataHelper();
        //            return await dataHelper.GetVideoStreamFromApiAsync(filePath);
        //        }
        //        else
        //        {
        //            throw new InvalidOperationException("Neither local nor server configuration is specified.");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        throw new Exception("An error occurred while retrieving the video stream.", ex);
        //    }
        //}
        public bool InsertNotes(NotesMaster notesDetails)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.InsertNotes(notesDetails);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.InsertNotes(notesDetails);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while updating video details.", ex);
            }
        }

        public async Task<IEnumerable<NotesMaster>> GetNotesByFileID(int fileID)
        {
            var notesMaster = new List<NotesMaster>();
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    notesMaster = dataHelper.GetNotesByFileID(fileID);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    var results = await dataHelper.GetNotesByFileID(fileID);
                    return results;
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred while getting notes: {ex.Message}");
            }
            return notesMaster;
        }
        public DataTable GetDevicesByID(int customerID, int userID)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    DataTable results = dataHelper.GetDevicesByID(customerID, userID);
                    return results;
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    return dataHelper.GetDevicesByID(customerID, userID);
                }

                throw new InvalidOperationException("Invalid operation: neither isLocal nor isServer is true.");
            }
            catch (Exception ex)
            {
                // Handle exceptions and rethrow with additional context
                throw new Exception("An error occurred while fetching device details.", ex);
            }
        }
        public async Task<List<CustomerDto>> SearchUser(CustomerSearchParameters searchParams)
        {
            var retrievedCustomers = new List<CustomerDto>();

            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    retrievedCustomers = dataHelper.SearchUser(searchParams).ToList();  // Ensuring we convert IEnumerable to List
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    var results = await dataHelper.SearchUser(searchParams);
                    retrievedCustomers = results.ToList();
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred while getting customers: {ex.Message}");
            }

            return retrievedCustomers; // Return the List of customers
        }
        public List<UserDto> GetUsers(int customerID)
        {
            if (isLocal)
            {
                var dataHelper = new SqliteDataHelper();
                List<UserDto> results = dataHelper.GetUsers(customerID);
                return results;
            }
            else if (isServer)
            {
                // Use SqlDataHelper for server database or API call
                var sqlDataHelper = new SqlDataHelper();
                return sqlDataHelper.GetUsers(customerID);
            }

            throw new InvalidOperationException("Invalid operation: Neither local nor server mode is set.");
        }

        public async Task<IEnumerable<CustomerDto>> GetLoginUserDetails(LoginUserDetails loginUser)
        {
            var retrievedCustomers = new List<CustomerDto>();

            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    retrievedCustomers = dataHelper.GetLoginUserDetails(loginUser).ToList();  // Ensuring we convert IEnumerable to List
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    var results = await dataHelper.GetLoginUserDetails(loginUser);
                    retrievedCustomers = results.ToList();
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred while getting customers: {ex.Message}");
            }

            return retrievedCustomers; // Return the List of customers
        }

        public void DeleteUserDeviceAccess(int userID, List<int> deviceItemIDs)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.DeleteUserDeviceAccess(userID, deviceItemIDs);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    //dataHelper.DeleteUserDeviceAccess(userID, deviceItemIDs);
                }
            }
            catch (Exception ex)
            {
                LogError("Error occurred while deleting device user access: " + ex.Message);
                throw;
            }
        }

        public bool ValidateUserNameEmail(string UserName, string UserEmail)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    return dataHelper.ValidateUserNameEmail(UserName, UserEmail);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    return dataHelper.ValidateUserNameEmail(UserName, UserEmail);
                }
            }
            catch (Exception)
            {
                throw;
            }
            return false;
        }
        public bool UpdateUserPassword(UpdateUserPassword UserDetails)
        {
            try
            {
                bool result = false;
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    result = dataHelper.UpdateUserPassword(UserDetails);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.UpdateUserPassword(UserDetails);
                }
                return result;
            }
            catch (Exception)
            {
                throw;
            }
        }
        public IEnumerable<DictionaryEntry> GetAllCameraType()
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    var dictionaryEntries = dataHelper.GetAllCameraType();
                    return dictionaryEntries;
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    var dictionaryEntries = dataHelper.GetAllCameraType(); // Calling the API method for server
                    return dictionaryEntries;
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }
            }
            catch (Exception ex)
            {
                // Handle exception or log it
                throw new Exception("An error occurred while fetching dictionary entries.", ex);
            }
        }
        public List<ReserveGroup> Get_AllReserveGroup(int CustomerID)
        {
            if (isLocal)
            {
                SqliteDataHelper dataHelper = new SqliteDataHelper();
                return dataHelper.Get_AllReserveGroup(CustomerID);
            }
            else if (isServer)
            {
                SqlDataHelper dataHelper = new SqlDataHelper();
                return dataHelper.Get_AllReserveGroup(CustomerID);
            }
            return new List<ReserveGroup>();
        }

        public void SaveGroup(string GroupName, int GroupTypeID)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.SaveGroup(GroupName, GroupTypeID);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.SaveGroup(GroupName, GroupTypeID);
                }
            }
            catch (Exception)
            {
                throw;
            }
        }
        public List<DataContracts.Groups> GetGroupsByType(int GroupID, int CustomerID)
        {
            if (isLocal)
            {
                SqliteDataHelper dataHelper = new SqliteDataHelper();
                return dataHelper.GetGroupsByType(GroupID, CustomerID);
            }
            else if (isServer)
            {
                SqlDataHelper dataHelper = new SqlDataHelper();
                return dataHelper.GetGroupsByType(GroupID, CustomerID);
            }
            return new List<DataContracts.Groups>();
        }

        public List<DataContracts.DeviceDetails> GetDevices(int customerID)
        {
            if (isLocal)
            {
                SqliteDataHelper dataHelper = new SqliteDataHelper();
                return dataHelper.GetDevices(customerID);
            }
            else if (isServer)
            {
                SqlDataHelper dataHelper = new SqlDataHelper();
                return dataHelper.GetDevices(customerID);
            }
            return new List<DataContracts.DeviceDetails>();
        }

        public DeviceItemInfo GetDeviceItemInfo(int deviceItemID)
        {
            if (isLocal)
            {
                SqliteDataHelper dataHelper = new SqliteDataHelper();
                return dataHelper.GetDeviceItemInfo(deviceItemID);
            }
            else if (isServer)
            {
                SqlDataHelper dataHelper = new SqlDataHelper();
                return dataHelper.GetDeviceItemInfo(deviceItemID);
            }
            return null;
        }
        public DataTable Get_DeviceReserveDetails(int GroupID, int DeviceItemID)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    DataTable dataTable = dataHelper.Get_DeviceReserveDetails(GroupID, DeviceItemID);
                    return dataTable;
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    DataTable dataTable = dataHelper.Get_DeviceReserveDetails(GroupID, DeviceItemID);
                    return dataTable;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting file reserve details.", ex);
            }
        }
        public void Get_ReserveGroupByID(ReserveGroupResponse objGroup, int ReserveGroupID)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    dataHelper.Get_ReserveGroupByID(objGroup, ReserveGroupID);
                    //return results;
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    dataHelper.Get_ReserveGroupByID(objGroup, ReserveGroupID);

                }

            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting file reserve details.", ex);
            }
        }
        public void Get_ReserveGroupByFileID(ReserveGroupResponse objGroup, int FileID)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.Get_ReserveGroupByFileID(objGroup, FileID);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.Get_ReserveGroupByFileID(objGroup, FileID);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting video details.", ex);
            }
        }

        public bool SaveReserveDocument(ReserveGroupDoc docParams)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.SaveReserveDocument(docParams);
                    return true;
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.SaveReserveDocument(docParams);
                    return true;
                }
            }
            catch (Exception ex)
            {
                // Handle and log the error appropriately
                LogError("Error occurred while saving document: " + ex.Message);
                throw; // Optionally rethrow the exception if needed

            }
            return false;
        }

        public async Task<IEnumerable<ReserveGroupDoc>> Get_ReserveDocsByGroupID(int ReserveGroupID)
        {
            var docList = new List<ReserveGroupDoc>();
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    var results = await dataHelper.Get_ReserveDocsByGroupID(ReserveGroupID);
                    return results;
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    var results = await dataHelper.Get_ReserveDocsByGroupID(ReserveGroupID);
                    return results;
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred while getting notes: {ex.Message}");
            }
            return docList;
        }
        public bool SaveReserveNotes(ReserveGroupNotes notesDetails)
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    dataHelper.SaveReserveNotes(notesDetails);
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    dataHelper.SaveReserveNotes(notesDetails);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while updating video details.", ex);
            }
        }

        public async Task<IEnumerable<ReserveGroupNotes>> GetNotesByReserveGroupID(int ReserveGroupID)
        {
            var notesMaster = new List<ReserveGroupNotes>();
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    var results = await dataHelper.GetNotesByReserveGroupID(ReserveGroupID);
                    return results;
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    var results = await dataHelper.GetNotesByReserveGroupID(ReserveGroupID);
                    return results;
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred while getting notes: {ex.Message}");
            }
            return notesMaster;
        }
        public IEnumerable<DictionaryEntry> GetAllProtocolTypes()
        {
            try
            {
                if (isLocal)
                {
                    SqliteDataHelper dataHelper = new SqliteDataHelper();
                    var dictionaryEntries = dataHelper.GetAllProtocolTypes();
                    return dictionaryEntries;
                }
                else if (isServer)
                {
                    SqlDataHelper dataHelper = new SqlDataHelper();
                    var dictionaryEntries = dataHelper.GetAllProtocolTypes(); // Calling the API method for server
                    return dictionaryEntries;
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }
            }
            catch (Exception ex)
            {
                // Handle exception or log it
                throw new Exception("An error occurred while fetching dictionary entries.", ex);
            }
        }

        public void SaveModuleFields(ModuleFields details)
        {
            try
            {
                if (isLocal)
                {
                    var dataHelper = new SqliteDataHelper();
                    dataHelper.SaveModuleFields(details);
                }
                else if (isServer)
                {
                    var dataHelper = new SqlDataHelper();
                    dataHelper.SaveModuleFields(details);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while inserting file reserve details.", ex);
            }
        }
        public ModuleFields GetModuleByCustomerID(int customerID)
        {
            if (isLocal)
            {
                SqliteDataHelper dataHelper = new SqliteDataHelper();
                return dataHelper.GetModuleByCustomerID(customerID);
            }
            else if (isServer)
            {
                SqlDataHelper dataHelper = new SqlDataHelper();
                return dataHelper.GetModuleByCustomerID(customerID);
            }
            return null;
        }
        //public async Task<Stream> DownloadDocument(string filePath)
        //{
        //    try
        //    {
        //        if (isLocal)
        //        {
        //            throw new NotImplementedException("Local data retrieval is not implemented.");
        //        }
        //        else if (isServer)
        //        {
        //            var dataHelper = new SqlDataHelper();
        //            return await dataHelper.GetVideoStreamFromApiAsync(filePath);
        //        }
        //        else
        //        {
        //            throw new InvalidOperationException("Neither local nor server configuration is specified.");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        throw new Exception("An error occurred while retrieving the video stream.", ex);
        //    }
        //}
    }
}
