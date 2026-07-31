using AegentDataLibrary.DataModels;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data;
using Newtonsoft.Json.Linq;
using System.IO;
using System.Threading;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;
using System.Xml.Linq;
using System.Data.SqlClient;
using System.Net;

using System.Text.RegularExpressions;
using System.Text.Json;

using System.Runtime.Remoting.Contexts;
using static System.Net.WebRequestMethods;
using static Azure.Core.HttpHeader;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;
using System.Security.Cryptography;
using AegentVMS.BAL;
using System.Runtime.Remoting.Messaging;
using AegentVMS.Common;

namespace AegentVMS.DAL
{
    public class ClsAPICallHelper
    {
        private readonly string _apiUrl;
        private static readonly HttpClient _httpClient = new HttpClient();
        public ClsAPICallHelper()
        {
            _apiUrl = UserSession.ApiUrl;
        }
        public bool CheckIfUsernameExists(string username)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    var content = new StringContent(JsonConvert.SerializeObject(new { Username = username }), Encoding.UTF8, "application/json");

                    var response = client.PostAsync(_apiUrl + "/Auth/check-username", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        var result = response.Content.ReadAsStringAsync().Result;
                        return bool.Parse(result);
                    }
                    else
                    {
                        throw new Exception($"API call failed with status code: {response.StatusCode}");
                    }
                }
            }
            catch (Exception ex)
            {
                var err = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "Failed to check username: " + ex.Message
                };
                InsertErrorLog(err);
                return false;
            }
        }
        public bool InsertCustomerData(CustomerRegister customerRegister)
        {
            try
            {
                string username = customerRegister.userDetails.Username;
                string password = customerRegister.userDetails.Password;


                string jsonCustomerRegister = JsonConvert.SerializeObject(customerRegister);

                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    var content = new StringContent(jsonCustomerRegister, Encoding.UTF8, "application/json");

                    var response = client.PostAsync(_apiUrl + "/Customer/RegisterCustomer", content).Result;
                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while inserting customer: " + ex.Message);
                return false;
            }
        }
        public int RegisterDevice(Device device)
        {
            try
            {
                string jsonDevice = JsonConvert.SerializeObject(device);

                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                    var content = new StringContent(jsonDevice, Encoding.UTF8, "application/json");
                    var response = client.PostAsync(_apiUrl + "/Device/RegisterDevice", content).Result;
                    var responseContent = response.Content.ReadAsStringAsync().Result;
                    var responseObject = JsonConvert.DeserializeObject<dynamic>(responseContent);

                    int deviceItemId = responseObject.deviceItemId;
                    return deviceItemId;
                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "An error occurred while registering the device: " + ex.Message
                };

                InsertErrorLog(errorLog);

                return -1;
            }
        }
        public DataTable SearchUserDeviceFileDetails(SearchVideoRequest parameters)
        {
            try
            {

                using (var client = new HttpClient())
                {

                    var content = new StringContent(JsonConvert.SerializeObject(parameters), Encoding.UTF8, "application/json");

                    HttpResponseMessage response = client.PostAsync(_apiUrl + "/Device/SearchUserDeviceFileDetails", content).Result;

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Server responded with status code: {response.StatusCode}");
                    }

                    string json = response.Content.ReadAsStringAsync().Result;

                    if (response.Content.Headers.ContentType == null ||
                        !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                    }

                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                    // Convert the list of dictionaries to a DataTable
                    return ConvertListToDataTable(list);


                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{ex.Message}");
                return new DataTable();
            }
        }
        public async Task<List<string>> GetDeviceFileNamesAsync(DeviceFileRequest request)
        {
            var fileNames = new List<string>();

            try
            {
                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);

                    var response = await client.PostAsJsonAsync("Device/GetDeviceFileNames", request);

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        fileNames = System.Text.Json.JsonSerializer.Deserialize<List<string>>(content) ?? new List<string>();
                    }
                    else
                    {

                        throw new Exception($"Error fetching device file names: {response.ReasonPhrase}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }

            return fileNames;
        }
        public DataTable GetUserOwnedDevicesByID(int customerID, int userID)
        {
            var apiUrl = $"{_apiUrl}/Device/GetUserOwnedDevicesByID/{customerID}/{userID}";
            DataTable devicesTable = new DataTable();

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl); // Set the base URL for the API
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json")); // Set header to accept JSON

                try
                {
                    var response = httpClient.GetAsync(apiUrl).Result;

                    if (!response.IsSuccessStatusCode)
                    {
                        return devicesTable;
                        //throw new Exception($"Server responded with status code: {response.StatusCode}");
                    }

                    string json = response.Content.ReadAsStringAsync().Result;

                    if (response.Content.Headers.ContentType == null ||
                        !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                    {
                        return devicesTable;
                        //throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                    }

                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                    // Convert the list of dictionaries to a DataTable
                    return ConvertListToDataTable(list);

                }
                catch (Exception ex)
                {
                    throw ex;
                }
            }


        }
        public DataTable SearchDevice(DeviceUserSearchRequest request)
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    var queryParams = new List<string>();

                    if (!string.IsNullOrEmpty(request.DeviceName))
                        queryParams.Add($"deviceName={Uri.EscapeDataString(request.DeviceName)}");
                    if (!string.IsNullOrEmpty(request.InternalNo))
                        queryParams.Add($"internalNo={Uri.EscapeDataString(request.InternalNo)}");
                    if (!string.IsNullOrEmpty(request.DisplayDeviceID))
                        queryParams.Add($"displayDeviceID={Uri.EscapeDataString(request.DisplayDeviceID)}");
                    if (request.IsActive.HasValue)
                        queryParams.Add($"isActive={request.IsActive.Value.ToString().ToLower()}");
                    if (request.StartDate.HasValue)
                        queryParams.Add($"startDate={request.StartDate.Value}");
                    if (request.EndDate.HasValue)
                        queryParams.Add($"endDate={request.EndDate.Value}");

                    queryParams.Add($"customerID={request.CustomerID}");

                    string requestUri = client.BaseAddress + "Device/SearchDevice" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
                    HttpResponseMessage response = client.GetAsync(requestUri).Result;
                    string json = response.Content.ReadAsStringAsync().Result;
                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);
                    return ConvertListToDataTable(list);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{ex.Message}");
                return new DataTable();
            }

        }
        private DataTable ConvertListToDataTable(List<Dictionary<string, object>> list)
        {
            var dt = new DataTable();
            if (list.Count > 0)
            {
                // Add columns
                foreach (var key in list[0].Keys)
                {
                    dt.Columns.Add(key);
                }

                // Add rows
                foreach (var dict in list)
                {
                    var row = dt.NewRow();
                    foreach (var key in dict.Keys)
                    {
                        row[key] = dict[key];
                    }
                    dt.Rows.Add(row);
                }
            }
            return dt;
        }
        public DataTable SearchReserveGroup(SearchReserveGroupParameters parameters)
        {
            try
            {

                using (var client = new HttpClient())
                {

                    var content = new StringContent(JsonConvert.SerializeObject(parameters), Encoding.UTF8, "application/json");

                    HttpResponseMessage response = client.PostAsync(_apiUrl + "/File/SearchReserveGroup", content).Result;

                    //HttpResponseMessage response = client.PostAsync(_apiUrl + "/File/SearchReserveGroup", content).Result;

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Server responded with status code: {response.StatusCode}");
                    }

                    string json = response.Content.ReadAsStringAsync().Result;

                    if (response.Content.Headers.ContentType == null ||
                        !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                    }

                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                    // Convert the list of dictionaries to a DataTable
                    return ConvertListToDataTable(list);


                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{ex.Message}");
                return new DataTable();
            }
        }
        public DataTable SearchLog(DeviceLogSearchRequest request)
        {
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    var queryParams = new List<string>
                    {
                         $"fromDate={request.FromDate}",
                         $"toDate={request.ToDate}",
                         $"deviceItemID={request.DeviceItemID}",
                         $"userID={request.UserID}",
                         $"logType={request.LogType}"
                    };

                    string requestUri = _apiUrl + "/Device/SearchLog" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");

                    HttpResponseMessage response = client.GetAsync(requestUri).Result;

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Server responded with status code: {response.StatusCode}");
                    }

                    string json = response.Content.ReadAsStringAsync().Result;

                    if (response.Content.Headers.ContentType == null ||
                        !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                    }

                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                    // Convert the list of dictionaries to a DataTable
                    return ConvertListToDataTable(list);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{ex.Message}");
                return new DataTable();
            }
        }
        public DataTable GetDevicesByID(int customerID, int userID)
        {
            var apiUrl = $"{_apiUrl}/Device/GetDevicesByID/{customerID}/{userID}"; // Construct the API URL
            DataTable devicesTable = new DataTable(); // Initialize an empty DataTable

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl); // Set the base URL
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json")); // Set the header for JSON response

                try
                {
                    var response = httpClient.GetAsync(apiUrl).GetAwaiter().GetResult(); // Synchronously wait for the response

                    if (!response.IsSuccessStatusCode)
                    {
                        //  throw new Exception($"Server responded with status code: {response.StatusCode}");
                        return devicesTable; // Return the populated DataTable (or empty if not found)
                    }

                    string json = response.Content.ReadAsStringAsync().Result;

                    if (response.Content.Headers.ContentType == null ||
                        !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                    }

                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                    // Convert the list of dictionaries to a DataTable
                    return ConvertListToDataTable(list);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error while fetching devices: {ex.Message}", ex);
                }
            }


        }
        public List<UserDeviceDto> GetUserDeviceDetails(int customerId, int userId)
        {
            using (var httpClient = new HttpClient())
            {
                try
                {
                    httpClient.BaseAddress = new Uri(_apiUrl);
                    var url = $"{_apiUrl}/Device/GetUsersDeviceDetails?customerId={customerId}&userid={userId}";

                    var response = httpClient.GetStringAsync(url).Result;

                    var userDeviceDetails = JsonConvert.DeserializeObject<List<UserDeviceDto>>(response);

                    return userDeviceDetails;
                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return new List<UserDeviceDto>();
                }
            }
        }
        public bool InsertDeviceFile(DeviceFiles fileDetails)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(_apiUrl);

                    httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    var request = new
                    {
                        FileID = fileDetails.FileID,
                        CustomerID = fileDetails.CustomerID,
                        UserID = fileDetails.UserID,
                        DeviceItemID = fileDetails.DeviceItemID,
                        FileName = fileDetails.FileName,
                        FilePath = fileDetails.FilePath,
                        FileDate = fileDetails.FileDate,
                        FileType = fileDetails.FileType,
                        FileLength = fileDetails.FileLength,
                        RestoreDate = fileDetails.RestoreDate,
                        IsReserve = fileDetails.IsReserve,
                        ReserveDate = fileDetails.ReserveDate,
                        IsActive = fileDetails.IsActive,
                        IsLiveRecord = fileDetails.IsLiveRecord
                    };

                    var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");

                    var response = httpClient.PostAsync(_apiUrl + "/Device/InsertDeviceFile", content).Result;
                    //var response = httpClient.PostAsync(_apiUrl, content).Result;

                    return response.IsSuccessStatusCode;
                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "An error occurred while inserting device file: " + ex.Message
                };

                InsertErrorLog(errorLog);
                return false;
            }
        }
        public UserLoginDetails ValidateUser(string username, string password)
        {
            var userDetails = new
            {
                Username = username,
                Password = password
            };

            var jsonUserDetails = JsonConvert.SerializeObject(userDetails);
            var apiUrl = $"{_apiUrl}/Auth/Login";

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(apiUrl);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                var content = new StringContent(jsonUserDetails, Encoding.UTF8, "application/json");

                try
                {
                    var response = client.PostAsync(apiUrl, content).Result;
                    var responseContent = response.Content.ReadAsStringAsync().Result;
                    var authResponse = JsonConvert.DeserializeObject<AuthResponse>(responseContent);

                    UserSession.CustomerID = authResponse.CustomerID;
                    UserSession.UserID = authResponse.UserID;
                    UserSession.UserType = authResponse.UserType;

                    return new UserLoginDetails
                    {
                        CustomerID = authResponse.CustomerID,
                        UserID = authResponse.UserID,
                        UserType = authResponse.UserType
                    };
                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return null;
                }
            }

        }
        public bool SaveReserveGroup(ReserveGroupRequest details)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            try
            {
                var client = new HttpClient();
                client.BaseAddress = new Uri(_apiUrl);
                var content = new StringContent(JsonConvert.SerializeObject(details), Encoding.UTF8, "application/json");

                var response = client.PostAsync(_apiUrl + "/File/SaveReserveGroup", content).Result;
                if (response.IsSuccessStatusCode)
                {
                    return true;
                    //AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "SaveReserveGroup", UserSession.UserCaptions, ref AlertCaption);
                    //MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                //else
                //{
                //    AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "ReserveFailed", UserSession.UserCaptions, ref AlertCaption);
                //    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                //}
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "Failed to save file reserve details: " + ex.Message
                };
                InsertErrorLog(errorLog);
            }
            return false;
        }
        public VideoDetails GetVideoDetails(int FileID)
        {
            VideoDetails videoDetails = new VideoDetails();
            try
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(_apiUrl);

                    var response = httpClient.GetAsync(_apiUrl + "/Device/GetVideoDetails?fileId=" + FileID).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        var result = response.Content.ReadAsStringAsync().Result;
                        var fetchedDetails = JsonConvert.DeserializeObject<VideoDetails>(result);

                        if (fetchedDetails != null)
                        {
                            videoDetails.TagID = fetchedDetails.TagID;
                            videoDetails.FileName = fetchedDetails.FileName;
                            videoDetails.FilePath = fetchedDetails.FilePath;
                            videoDetails.CustomField1 = fetchedDetails.CustomField1;
                            videoDetails.CustomField2 = fetchedDetails.CustomField2;
                            videoDetails.CustomField3 = fetchedDetails.CustomField3;
                            //videoDetails.Notes = fetchedDetails.Notes;
                        }
                    }
                    else
                    {
                        throw new Exception("Failed to retrieve video details from the server.");
                    }
                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "An error occurred while getting video details: " + ex.Message
                };

                InsertErrorLog(errorLog);
            }
            return videoDetails;
        }
        public bool InsertTag(string tagName, int customerID)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            using (HttpClient client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);
                var TagRequest = new
                {
                    TagName = tagName,
                    CustomerID = customerID
                };

                var json = System.Text.Json.JsonSerializer.Serialize(TagRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                //var content = new StringContent($"{{\"TagName\": \"{tagName}\"}}", Encoding.UTF8, "application/json");
                var result = client.PostAsync(_apiUrl + "/Device/InsertTag", content).Result;
                if (result.IsSuccessStatusCode)
                {
                    return true;
                }
                return false;
                //if (result.IsSuccessStatusCode)
                //{

                //    AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "TagInserted", UserSession.UserCaptions, ref AlertCaption);
                //    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                //}
                //else
                //{
                //    AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "TagInsertFailed", UserSession.UserCaptions, ref AlertCaption);
                //    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
                //}
            }
        }
        public bool UpdateVideoDetails(VideoDetails videoDetails)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(_apiUrl);
                    httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    var request = new
                    {
                        FileID = videoDetails.FileID,
                        FileName = "",
                        FilePath = "",
                        CustomField1 = videoDetails.CustomField1,
                        CustomField2 = videoDetails.CustomField2,
                        CustomField3 = videoDetails.CustomField3,
                        //Notes = videoDetails.Notes,
                        TagID = videoDetails.TagID
                    };

                    var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                    var response = httpClient.PostAsync(_apiUrl + "/Device/UpdateVideoDetails", content).Result;

                    return response.IsSuccessStatusCode;
                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "An error occurred while updating video details: " + ex.Message
                };

                InsertErrorLog(errorLog);
                return false;
            }
        }
        public bool IsCustomerTableEmpty()
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(_apiUrl);

                    var response = httpClient.GetAsync(_apiUrl + "/Device/CustomerCount").Result;
                    var responseContent = response.Content.ReadAsStringAsync().Result;
                    var data = JsonConvert.DeserializeObject<dynamic>(responseContent);

                    int errorLogCount = data?.customerCount ?? 0;

                    return errorLogCount == 0;
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while gettings login details: " + ex.Message);
                return false;
            }
        }
        public List<DeviceCustomerDetails> GetUserDeviceDetailsById(int customerId)
        {
            try
            {
                var apiUrl = $"{_apiUrl}/Device/GetUserDeviceDetailsById/{customerId}";

                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(apiUrl);
                    httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    var response = httpClient.GetAsync(apiUrl).Result;
                    var responseContent = response.Content.ReadAsStringAsync().Result;
                    var deviceCustomerDetails = JsonConvert.DeserializeObject<List<DeviceCustomerDetails>>(responseContent);
                    return deviceCustomerDetails;
                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "An error occurred while loading device details: " + ex.Message
                };

                InsertErrorLog(errorLog);

                return new List<DeviceCustomerDetails>();
            }
        }
        public void InsertDeviceLog(DeviceLog deviceLog)
        {
            try
            {
                var jsonDevice = JsonConvert.SerializeObject(deviceLog);

                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    var content = new StringContent(jsonDevice, Encoding.UTF8, "application/json");
                    var response = client.PostAsync(_apiUrl + "/Device/InsertDeviceLog", content).Result;

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Failed to log device data: {response.ReasonPhrase}");
                    }
                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "Failed to log device data: " + ex.Message
                };
                InsertErrorLog(errorLog);
            }
        }
        public IEnumerable<DeviceFiles> GetDeviceFiles(int userId)
        {
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);
                client.DefaultRequestHeaders.Accept.Clear();
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = client.GetAsync($"{_apiUrl}/Device/GetDeviceFiles?userId={userId}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var content = response.Content.ReadAsStringAsync().Result;
                    var deviceFiles = JsonConvert.DeserializeObject<IEnumerable<DeviceFiles>>(content);
                    return deviceFiles;
                }
                else
                {
                    throw new Exception("Failed to retrieve device files.");
                }
            }
        }
        public void UpdateDeviceFile(DeviceFiles file)
        {
            try
            {
                var client = new HttpClient();
                client.BaseAddress = new Uri(_apiUrl);
                var content = new StringContent(JsonConvert.SerializeObject(file), Encoding.UTF8, "application/json");

                var response = client.PostAsync($"{_apiUrl}/Device/UpdateDeviceFile", content).Result;

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"API call failed with status code: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                var err = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "Failed to update device file details: " + ex.Message
                };
                InsertErrorLog(err);
            }
        }
        public void InsertDeviceUserAccess(DeviceUserAccessParams accessParams)
        {
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);
                var content = new StringContent(JsonConvert.SerializeObject(accessParams), Encoding.UTF8, "application/json");
                var response = client.PostAsync(_apiUrl + "/Device/InsertDeviceUserAccess", content).Result;

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception("Error saving device user access: " + response.ReasonPhrase);
                }
            }
        }
        public void DeleteUserDeviceAccess(DeviceUserAccessParams accessParams)
        {
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);
                var content = new StringContent(JsonConvert.SerializeObject(accessParams), Encoding.UTF8, "application/json");
                var response = client.PostAsync(_apiUrl + "/Device/DeleteUserDeviceAccess", content).Result;

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception("Error saving device user access: " + response.ReasonPhrase);
                }
            }
        }
        public List<DeviceUserAccess> GetUserDeviceAccess(int userID)
        {
            var accessList = new List<DeviceUserAccess>();

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);
                var response = client.GetAsync($"{_apiUrl}/Device/GetUserDeviceAccess/{userID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonResult = response.Content.ReadAsStringAsync().Result;
                    accessList = JsonConvert.DeserializeObject<List<DeviceUserAccess>>(jsonResult);
                }
                else
                {
                    throw new Exception("Unable to retrieve user device access.");
                }
            }

            return accessList;
        }
        public int InsertUpdateDeviceUser(DeviceUserRequest request, out string errorMessage)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            errorMessage = string.Empty;
            int isSaved = 0;

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/Device/InsertUpdateDeviceUser", content).Result;
                    var responseContent = response.Content.ReadAsStringAsync().Result;
                    var responseObject = JsonConvert.DeserializeObject<dynamic>(responseContent);

                    isSaved = responseObject.isSaved;
                    errorMessage = responseObject.message;
                    return isSaved;
                    //if (response.IsSuccessStatusCode)
                    //{
                    //    //return true;

                    //    //AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "DeviceInserted", UserSession.UserCaptions, ref AlertCaption);
                    //    //MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    //}
                    //else if (response.StatusCode == HttpStatusCode.Conflict)
                    //{
                    //    AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "IssuedAlready", UserSession.UserCaptions, ref AlertCaption);
                    //    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    //}
                    //else
                    //{
                    //    var responseContent = response.Content.ReadAsStringAsync().Result;
                    //    dynamic result = JsonConvert.DeserializeObject(responseContent);

                    //    AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "IssueDeviceError", UserSession.UserCaptions, ref AlertCaption);
                    //    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                    //}


                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    errorMessage = "An unexpected error occurred while issuing the device.";

                }
                return isSaved;
                //try
                //{
                //    var response = httpClient.PostAsync(_apiUrl + "/Device/InsertUpdateDeviceUser", content).Result;

                //    return response.IsSuccessStatusCode;
                //}
                //catch (Exception ex)
                //{
                //      AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                //    common.LogError($"{ex.Message}");
                //    //var errorLog = new ErrorLog
                //    //{
                //    //    UserID = UserSession.UserID,
                //    //    LogDate = DateTime.Now,
                //    //    ErrorMessage = "An error occurred while insert or update device user: " + ex.Message
                //    //};

                //    //InsertErrorLog(errorLog);
                //    return false;
                //}
            }
        }
        public async Task<Stream> GetVideoStreamFromApiAsync(string filePath, long chunkStart, int chunkSize, int customerId, int userId)
        {
            try
            {
                using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(30) })
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    var requestUri = $"{_apiUrl}/File/DownloadVideo?" +
                             $"filePath={Uri.EscapeDataString(filePath)}&" +
                             $"chunkStart={chunkStart}&" +
                             $"chunkSize={chunkSize}&" +
                             $"customerId={customerId}&" +
                             $"userId={userId}";

                    var response = await client.GetAsync(requestUri);
                    //var response = await client.GetAsync($"{_apiUrl}/File/DownloadVideo?filePath={Uri.EscapeDataString(filePath)}&chunkStart={chunkStart}&chunkSize={chunkSize}");

                    if (response.IsSuccessStatusCode)
                    {
                        return await response.Content.ReadAsStreamAsync();
                    }
                    else if (response.StatusCode == System.Net.HttpStatusCode.RequestedRangeNotSatisfiable)
                    {

                        return Stream.Null;
                    }
                    else
                    {

                        return null;
                    }
                }
            }
            catch (TaskCanceledException ex) when (ex.CancellationToken == CancellationToken.None)
            {
                var err = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "The request timed out: " + ex.Message
                };
                InsertErrorLog(err);

                return null;
            }
            catch (Exception ex)
            {
                var err = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "Failed to download video chunk: " + ex.Message
                };
                InsertErrorLog(err);

                return null;
            }
        }
        //private string Encrypt(string value)
        //{
        //    try
        //    {
        //        var objEncrypt = new TnetEncrypt.ClsEncrypt();
        //        return objEncrypt.Encrypt(value);
        //    }
        //    catch (Exception ex)
        //    {
        //        string AlertCaption = string.Empty;
        //        string AlertMessage = string.Empty;
        //        AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "EncryptError", UserSession.UserCaptions, ref AlertCaption);
        //        MessageBox.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

        //        return string.Empty;
        //    }
        //}
        public void InsertErrorLog(ErrorLog errorLog)
        {
            try
            {
                var client = new HttpClient();
                client.BaseAddress = new Uri(_apiUrl);
                var content = new StringContent(JsonConvert.SerializeObject(errorLog), Encoding.UTF8, "application/json");

                var response = client.PostAsync(_apiUrl + "/Device/ErrorLog/save", content).Result;
            }
            catch (Exception ex)
            {
                var err = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "Failed to get file reserve details: " + ex.Message
                };
                InsertErrorLog(err);
            }
        }
        public IEnumerable<DictionaryEntry> GetDictionaryEntries()
        {
            var client = new HttpClient();
            client.BaseAddress = new Uri(_apiUrl);
            var response = client.GetAsync(_apiUrl + "/Device/GetDictionaryEntries").Result;

            if (response.IsSuccessStatusCode)
            {
                var data = response.Content.ReadAsAsync<IEnumerable<DictionaryEntry>>().Result;
                return data;
            }
            else
            {
                throw new Exception("Error fetching dictionary entries");
            }
        }
        public void UpdateDevice(UpdateDeviceInfo deviceInfo)
        {
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);

                var jsonContent = JsonConvert.SerializeObject(deviceInfo);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var response = client.PostAsync("/Device/UpdateDevice", content).Result;

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Unable to update device information: {response.ReasonPhrase}");
                }
            }
        }
        public bool InsertNotes(NotesMaster request)
        {

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/Device/InsertNotes", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return false;
                }
                return false;
            }
        }
        public async Task<IEnumerable<NotesMaster>> GetNotesByFileID(int fileID)
        {
            var notesList = new List<NotesMaster>();
            var apiUrl = $"{_apiUrl}/Device/GetNotesByFileID/{fileID}";

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync(apiUrl).Result;

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    notesList = JsonConvert.DeserializeObject<List<NotesMaster>>(content);
                }
                return notesList;
            }

        }
        public async Task<IEnumerable<CustomerDto>> SearchUser(CustomerSearchParameters searchParams)
        {
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);
                var response = await client.PostAsJsonAsync("Customer/SearchUser", searchParams);

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Error fetching customers: {response.ReasonPhrase}");
                }

                var content = await response.Content.ReadAsStringAsync();

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var customers = System.Text.Json.JsonSerializer.Deserialize<IEnumerable<CustomerDto>>(content, options)?.ToList()
                                ?? new List<CustomerDto>();

                return customers;
            }
        }

        public List<UserDto> GetUsers(int customerID)
        {
            var apiUrl = $"{_apiUrl}/Device/GetUsers/{customerID}"; // Construct the URL for the API
            List<UserDto> userList = new List<UserDto>(); // List to hold the results

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl); // Set the base URL for the API
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json")); // Set the request header for JSON response

                try
                {
                    var response = httpClient.GetAsync(apiUrl).Result;

                    if (response.IsSuccessStatusCode) // Check if the response is successful (Status 200)
                    {
                        var jsonResponse = response.Content.ReadAsStringAsync().Result;

                        // Deserialize the JSON response into a list of UserDto objects
                        userList = JsonConvert.DeserializeObject<List<UserDto>>(jsonResponse);
                    }

                }
                catch (Exception ex)
                {
                    throw ex;
                }
            }

            return userList;  // Return the list of users (can be empty if no data)
        }
        public List<Tag> GetFileTags(int CustomerID)
        {
            List<Tag> tags = new List<Tag>();

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetFileTags/{CustomerID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    tags = JsonConvert.DeserializeObject<List<Tag>>(jsonString);
                }
            }

            return tags;
        }

        public async Task<IEnumerable<CustomerDto>> GetLoginUserDetails(LoginUserDetails loginUser)
        {
            var customers = new List<CustomerDto>();

            try
            {
                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl); // Base URL of the API

                    var response = await client.PostAsJsonAsync("Customer/GetLoginUserDetails", loginUser);

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        var options = new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        };

                        customers = System.Text.Json.JsonSerializer.Deserialize<IEnumerable<CustomerDto>>(content, options)?.ToList() ?? new List<CustomerDto>();



                        // customers = System.Text.Json.JsonSerializer.Deserialize<IEnumerable<CustomerDto>>(content)?.ToList() ?? new List<CustomerDto>();
                    }
                    else
                    {

                        throw new Exception($"Error fetching customers: {response.ReasonPhrase}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }

            return customers;
        }
        public DataTable GetCustomerKeyData(string api, string apiKey, string apiurl)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    var url = $"{apiurl}/Customer/GetCustomerKeyData?api={Uri.EscapeDataString(api)}&apiKey={Uri.EscapeDataString(apiKey)}";

                    HttpResponseMessage response = client.GetAsync(url).Result;

                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Server responded with status code: {response.StatusCode}");
                    }

                    string json = response.Content.ReadAsStringAsync().Result;

                    if (response.Content.Headers.ContentType == null ||
                        !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                    }

                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                    // Convert the list of dictionaries to a DataTable
                    return ConvertListToDataTable(list);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{ex.Message}");
                return new DataTable();
            }
        }
        public bool ValidateUserNameEmail(string UserName, string UserEmail)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    var content = new StringContent(JsonConvert.SerializeObject(new { Username = UserName, UserEmail = UserEmail }), Encoding.UTF8, "application/json");

                    var response = client.PostAsync(_apiUrl + "/Auth/ValidateUserNameEmail", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        var result = response.Content.ReadAsStringAsync().Result;
                        return bool.Parse(result);
                    }
                    else
                    {
                        throw new Exception($"API call failed with status code: {response.StatusCode}");
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{ex.Message}");
                return false;
            }
        }
        public bool UpdateUserPassword(UpdateUserPassword request)
        {

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/Auth/UpdateUserPasswordByID", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return false;
                }
                return false;
            }
        }
        public IEnumerable<DictionaryEntry> GetAllCameraType()
        {
            var client = new HttpClient();
            client.BaseAddress = new Uri(_apiUrl);
            var response = client.GetAsync(_apiUrl + "/Device/GetAllCameraType").Result;

            if (response.IsSuccessStatusCode)
            {
                var data = response.Content.ReadAsAsync<IEnumerable<DictionaryEntry>>().Result;
                return data;
            }
            else
            {
                throw new Exception("Error fetching dictionary entries");
            }
        }
        public List<ReserveGroup> Get_AllReserveGroup(int CustomerID)
        {
            List<ReserveGroup> groups = new List<ReserveGroup>();

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);

                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                var response = httpClient.GetAsync($"{_apiUrl}/File/Get_AllReserveGroup/{CustomerID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    groups = JsonConvert.DeserializeObject<List<ReserveGroup>>(jsonString);
                }
            }
            return groups;
        }
        public bool SaveGroup(string GroupName, int GroupTypeID)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            using (HttpClient client = new HttpClient())
            {
                var requestData = new
                {
                    GroupName = GroupName,
                    GroupTypeID = GroupTypeID,
                    CustomerID = UserSession.CustomerID,
                    UserID = UserSession.UserID
                };

                var jsonContent = new StringContent(
                    System.Text.Json.JsonSerializer.Serialize(requestData, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                    Encoding.UTF8,
                    "application/json"
                );
                client.BaseAddress = new Uri(_apiUrl);
                //var content = new StringContent($"{{\"TagName\": \"{tagName}\"}}", Encoding.UTF8, "application/json");
                var result = client.PostAsync(_apiUrl + "/Device/SaveGroup", jsonContent).Result;

                if (result.IsSuccessStatusCode)
                {

                    return true;
                }
                return false;
            }
        }
        public List<Groups> GetGroupsByType(int GroupID, int CustomerID)
        {
            List<Groups> groups = new List<Groups>();
            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);

                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetGroupsByType/{GroupID}/{CustomerID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    groups = JsonConvert.DeserializeObject<List<Groups>>(jsonString);
                }
            }

            return groups;
        }
        public List<DeviceDetails> GetDevices(int customerID, int userID)
        {
            List<DeviceDetails> devices = new List<DeviceDetails>();

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetDeviceListByUser/{customerID}/{userID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    devices = JsonConvert.DeserializeObject<List<DeviceDetails>>(jsonString);
                }
            }

            return devices;
        }
        public List<DeviceDetails> GetLiveDevices(int customerID, int userID)
        {
            List<DeviceDetails> devices = new List<DeviceDetails>();

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetLiveDevice/{customerID}/{userID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    devices = JsonConvert.DeserializeObject<List<DeviceDetails>>(jsonString);
                }
            }

            return devices;
        }
        public DeviceItemInfo GetDeviceItemInfo(int deviceItemID)
        {
            DeviceItemInfo deviceItemInfo = null;

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetDeviceItemInfo/{deviceItemID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    deviceItemInfo = JsonConvert.DeserializeObject<DeviceItemInfo>(jsonString);
                }
            }

            return deviceItemInfo;
        }
        public DataTable Get_DeviceReserveDetails(int GroupID, int DeviceItemID, int UserID)
        {
            try
            {

                using (var client = new HttpClient())
                {
                    using (var httpClient = new HttpClient())
                    {
                        httpClient.BaseAddress = new Uri(_apiUrl);
                        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                        var response = httpClient.GetAsync($"{_apiUrl}/File/Get_DeviceReserveDetails/{GroupID}/{DeviceItemID}/{UserID}").Result;
                        if (!response.IsSuccessStatusCode)
                        {
                            throw new Exception($"Server responded with status code: {response.StatusCode}");
                        }

                        string json = response.Content.ReadAsStringAsync().Result;

                        if (response.Content.Headers.ContentType == null ||
                            !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                        {
                            throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                        }

                        var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                        // Convert the list of dictionaries to a DataTable
                        return ConvertListToDataTable(list);
                    }
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{ex.Message}");
                return new DataTable();
            }
        }
        public ReserveGroupResponse Get_ReserveGroupByID(int ReserveGroupID, int CustomerID)
        {
            ReserveGroupResponse objReserveGroup = new ReserveGroupResponse();
            try
            {

                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(_apiUrl);


                    var response = httpClient.GetAsync($"{_apiUrl}/File/Get_ReserveGroupByID/{ReserveGroupID}/{CustomerID}").Result;

                    if (response.IsSuccessStatusCode)
                    {
                        var result = response.Content.ReadAsStringAsync().Result;
                        var objgroup = JsonConvert.DeserializeObject<ReserveGroupResponse>(result);

                        if (objgroup != null)
                        {
                            objReserveGroup.ReserveGroupID = objgroup.ReserveGroupID;
                            objReserveGroup.ReserveGroupName = objgroup.ReserveGroupName;
                            objReserveGroup.UserID = objgroup.UserID;
                            objReserveGroup.Reason = objgroup.Reason;
                            objReserveGroup.ReferenceNo = objgroup.ReferenceNo;
                            objReserveGroup.Category = objgroup.Category;
                            objReserveGroup.Location = objgroup.Location;
                            objReserveGroup.CustomField1 = objgroup.CustomField1;
                            objReserveGroup.CustomField2 = objgroup.CustomField2;
                            objReserveGroup.CustomField3 = objgroup.CustomField3;
                        }
                    }
                    else
                    {
                        throw new Exception("Failed to retrieve video details from the server.");
                    }
                }

            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "An error occurred while getting video details: " + ex.Message
                };

                InsertErrorLog(errorLog);
            }
            return objReserveGroup;
        }
        public ReserveGroupResponse Get_ReserveGroupByFileID(int FileID)
        {
            ReserveGroupResponse objReserveGroup = new ReserveGroupResponse();
            try
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(_apiUrl);

                    var response = httpClient.GetAsync($"{_apiUrl}/File/Get_ReserveGroupByFileID/{FileID}").Result;
                    if (response.IsSuccessStatusCode)
                    {
                        var result = response.Content.ReadAsStringAsync().Result;
                        var objgroup = JsonConvert.DeserializeObject<ReserveGroupResponse>(result);

                        if (objgroup != null)
                        {
                            objReserveGroup.ReserveGroupID = objgroup.ReserveGroupID;
                            objReserveGroup.ReserveGroupName = objgroup.ReserveGroupName;
                            objReserveGroup.UserID = objgroup.UserID;
                            objReserveGroup.Reason = objgroup.Reason;
                            objReserveGroup.ReferenceNo = objgroup.ReferenceNo;
                            objReserveGroup.Category = objgroup.Category;
                            objReserveGroup.Location = objgroup.Location;
                            objReserveGroup.CustomField1 = objgroup.CustomField1;
                            objReserveGroup.CustomField2 = objgroup.CustomField2;
                            objReserveGroup.CustomField3 = objgroup.CustomField3;
                        }
                    }
                    else
                    {
                        throw new Exception("Failed to retrieve video details from the server.");
                    }
                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "An error occurred while getting video details: " + ex.Message
                };

                InsertErrorLog(errorLog);
            }
            return objReserveGroup;
        }
        public void SaveReserveDocument(ReserveGroupDoc docParams)
        {
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);

                if (System.IO.File.Exists(docParams.DocPath))
                {
                    using (var fileStream = new FileStream(docParams.DocPath, FileMode.Open, FileAccess.Read))
                    {
                        if (fileStream != null && fileStream.Length > 0)
                        {
                            string returnedFilePath = UploadDocument(docParams.DocName, fileStream);

                            if (!string.IsNullOrEmpty(returnedFilePath))
                            {
                                //string directoryPath = Path.GetDirectoryName(returnedFilePath);

                                docParams.DocPath = returnedFilePath;
                                var apiBaseUrl = _apiUrl;
                                var content = new StringContent(JsonConvert.SerializeObject(docParams), Encoding.UTF8, "application/json");
                                var response = client.PostAsync(apiBaseUrl + "/File/SaveReserveDocument", content).Result;

                                if (!response.IsSuccessStatusCode)
                                {
                                    throw new Exception("Error saving device user access: " + response.ReasonPhrase);
                                }
                            }
                        }

                    }
                }

            }
        }
        public async Task<IEnumerable<ReserveGroupDoc>> Get_ReserveDocsByGroupID(int ReserveGroupID)
        {
            var docList = new List<ReserveGroupDoc>();
            var apiBaseUrl = _apiUrl;
            //var apiUrl = $"{_apiUrl}/File/Get_ReserveDocsByGroupID/{ReserveGroupID}";
            var apiUrl = $"{apiBaseUrl}/File/Get_ReserveDocsByGroupID/{ReserveGroupID}";
            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync(apiUrl).Result;

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    docList = JsonConvert.DeserializeObject<List<ReserveGroupDoc>>(content);
                }
                return docList;
            }

        }
        private static string UploadDocument(string fileName, Stream fileStream)
        {
            var apiBaseUrl = UserSession.ApiUrl;
            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(apiBaseUrl);
                client.DefaultRequestHeaders.Accept.Clear();
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                client.Timeout = TimeSpan.FromMinutes(60);

                using (var content = new MultipartFormDataContent())
                {
                    var streamContent = new StreamContent(fileStream);
                    streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    streamContent.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data")
                    {
                        Name = "file",
                        FileName = fileName,

                    };

                    content.Add(streamContent, "file", fileName);
                    content.Add(new StringContent(fileName), "fileName");

                    var requestUri = apiBaseUrl + "/File/UploadReserveDocument";

                    try
                    {
                        var response = client.PostAsync(requestUri, content).Result;

                        if (response.IsSuccessStatusCode)
                        {
                            var responseBody = response.Content.ReadAsStringAsync().Result;
                            var responseJson = JsonDocument.Parse(responseBody);
                            string returnedFilePath = responseJson.RootElement.GetProperty("filePath").GetString();
                            return returnedFilePath;
                        }
                        else
                        {
                            return null;
                        }
                    }
                    catch (Exception ex)
                    {
                        AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        commonService.LogError("Error occurred while initializing the progress dialog: " + ex.Message);
                        return null;
                    }
                }
            }
        }
        public bool SaveReserveNotes(ReserveGroupNotes request)
        {

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/File/SaveReserveNotes", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return false;
                }
                return false;
            }
        }
        public async Task<IEnumerable<ReserveGroupNotes>> GetNotesByReserveGroupID(int ReserveGroupID)
        {
            var notesList = new List<ReserveGroupNotes>();
            var apiUrl = $"{_apiUrl}/File/GetNotesByReserveGroupID/{ReserveGroupID}";

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync(apiUrl).Result;

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    notesList = JsonConvert.DeserializeObject<List<ReserveGroupNotes>>(content);
                }
                return notesList;
            }

        }
        public IEnumerable<DictionaryEntry> GetAllProtocolTypes()
        {
            var client = new HttpClient();
            client.BaseAddress = new Uri(_apiUrl);
            var response = client.GetAsync(_apiUrl + "/Device/GetAllProtocolTypes").Result;

            if (response.IsSuccessStatusCode)
            {
                var data = response.Content.ReadAsAsync<IEnumerable<DictionaryEntry>>().Result;
                return data;
            }
            else
            {
                throw new Exception("Error fetching dictionary entries");
            }
        }
        public void SaveModuleFields(ModuleFields details)
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;

            try
            {
                var client = new HttpClient();
                client.BaseAddress = new Uri(_apiUrl);
                var content = new StringContent(JsonConvert.SerializeObject(details), Encoding.UTF8, "application/json");

                var response = client.PostAsync(_apiUrl + "/Customer/SaveModuleFields", content).Result;
                if (response.IsSuccessStatusCode)
                {

                    AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "Modulefieldsaved", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Information);

                    UserSession.ModuleName = details.ModuleName;
                }
                else
                {
                    AlertMessage = ClsCommon.LoadAlertMessage("ClsAPICallHelper", 28, "SaveModuleFailed", UserSession.UserCaptions, ref AlertCaption);
                    MessageBox.Show(AlertMessage, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);

                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "Failed to save module field: " + ex.Message
                };
                InsertErrorLog(errorLog);
            }

        }
        public ModuleFields GetModuleByCustomerID(int customerID)
        {
            ModuleFields objModule = null;

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Customer/GetModuleByCustomerID/{customerID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    objModule = JsonConvert.DeserializeObject<ModuleFields>(jsonString);

                }
            }

            return objModule;
        }
        public bool SaveCustomerSettings(CustomerSettingsKey request)
        {

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/Customer/SaveCustomerSettings", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return false;
                }
                return false;
            }
        }
        public IEnumerable<DictionaryEntry> GetLanguageType()
        {
            var client = new HttpClient();
            client.BaseAddress = new Uri(_apiUrl);
            var response = client.GetAsync(_apiUrl + "/Auth/GetLanguageType").Result;

            if (response.IsSuccessStatusCode)
            {
                var data = response.Content.ReadAsAsync<IEnumerable<DictionaryEntry>>().Result;
                return data;
            }
            else
            {
                throw new Exception("Error fetching dictionary entries");
            }
        }
        public DataTable Get_DevicesByCustomerID(int CustomerID)
        {
            using (var client = new HttpClient())
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(_apiUrl);
                    httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    var response = httpClient.GetAsync($"{_apiUrl}/Device/GetDevicesByCustomerID/{CustomerID}").Result;
                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Server responded with status code: {response.StatusCode}");
                    }

                    string json = response.Content.ReadAsStringAsync().Result;

                    if (response.Content.Headers.ContentType == null ||
                        !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                    }

                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                    // Convert the list of dictionaries to a DataTable
                    return ConvertListToDataTable(list);
                }

            }
        }
        public DataTable Get_CaptionsByCustomerID(int CustomerID, int CaptionLanguage)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Customer/GetCaptionsByCustomerID/{CustomerID}/{CaptionLanguage}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);

            }
        }
        public DataTable SearchGroupListByFileID(int FileID, int CustomerID)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/SearchGroupListByFileID/{FileID}/{CustomerID}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);


            }
        }
        public DataTable ValidateDeviceUserLimit(int CustomerID)
        {
            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/ValidateDeviceUserLimit/{CustomerID}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);
            }
        }
        public DataTable Get_CaptionsByCustomerKey(string CustomerKey, string Language)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Customer/GetCaptionsByCustomerKey/{CustomerKey}/{Language}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);

            }
        }
        public int ValidateDeviceDetails(string deviceid, string displaydeviceid, string devicename, int CustomerID)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/device/ValidateDeviceDetails/{deviceid}/{displaydeviceid}/{devicename}/{CustomerID}").Result;
                var responseContent = response.Content.ReadAsStringAsync().Result;
                int result = int.Parse(responseContent);
                return result;

            }
        }
        public UserDetails GetUserDetails(int userID)
        {

            UserDetails objUserDetails = null;

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Customer/GetUserDetails/{userID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    objUserDetails = JsonConvert.DeserializeObject<UserDetails>(jsonString);

                }
            }

            return objUserDetails;
        }
        public bool UpdateUserDetails(UpdateUserDetail userDetails)
        {

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(userDetails), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/Customer/UpdateUserDetails", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return false;
                }
                return false;
            }

        }

        public UserLoginDetails ValidateUserByID(LoginRequest loginRequest, int UserID)
        {

            UserLoginDetails objUserLoginDetails = null;

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Auth/ValidateUserByID/{UserID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    objUserLoginDetails = JsonConvert.DeserializeObject<UserLoginDetails>(jsonString);
                    if (objUserLoginDetails == null || string.IsNullOrEmpty(objUserLoginDetails.HashSalt) || string.IsNullOrEmpty(objUserLoginDetails.HashSalt))
                    {
                        return null;
                    }
                    SecurityFactory objsec = new SecurityFactory();
                    string checkString = objsec.Hash(loginRequest.Password + objUserLoginDetails.SaltGuid);

                    if (objUserLoginDetails.HashSalt == checkString)
                    {
                        return objUserLoginDetails;
                    }
                    else
                    {
                        return null;
                    }
                }
                else
                {
                    var errorMsg = $"API request failed with status code: {response.StatusCode}";
                    throw new ApplicationException(errorMsg);
                }
            }

        }

        public bool UpdateUserPasswordByID(UpdateUserPassword request)
        {

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/Auth/UpdateUserPasswordByID", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return false;
                }
                return false;
            }
        }

        public int ValidateDeviceNameByID(int deviceItemID, string devicename, string deviceid, string displaydeviceid, int CustomerID)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/device/ValidateDeviceNameByID/{deviceItemID}/{devicename}/{deviceid}/{displaydeviceid}/{CustomerID}").Result;
                var responseContent = response.Content.ReadAsStringAsync().Result;
                int result = int.Parse(responseContent);
                return result;
            }
        }

        public DataTable Get_SettingsByCustomerKey(string CustomerKey)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Customer/GetSettingsByCustomerKey/{CustomerKey}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);

            }
        }
        public Customer GetCustomerDetailsByID(int customerID)
        {
            Customer objCustomer = null;

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Customer/GetCustomerDetailsByID/{customerID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    objCustomer = JsonConvert.DeserializeObject<Customer>(jsonString);
                }
            }

            return objCustomer;
        }
        public void UpdateCustomer(Customer objcustomer)
        {
            try
            {
                string jsonCustomerRegister = JsonConvert.SerializeObject(objcustomer);

                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    var content = new StringContent(jsonCustomerRegister, Encoding.UTF8, "application/json");

                    var response = client.PostAsync(_apiUrl + "/Customer/UpdateCustomer", content).Result;
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while inserting customer: " + ex.Message);
            }
        }

        public DataTable SearchDeviceList(DeviceListSearchRequest request)
        {
            try
            {

                using (HttpClient client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    var queryParams = new List<string>();

                    queryParams.Add($"devicegroupid={request.DeviceGroupID}");
                    queryParams.Add($"devicetypeid={request.DeviceTypeID}");
                    if (!string.IsNullOrEmpty(request.DeviceName))
                        queryParams.Add($"devicename={Uri.EscapeDataString(request.DeviceName)}");

                    if (!string.IsNullOrEmpty(request.InternalID))
                        queryParams.Add($"internalid={Uri.EscapeDataString(request.InternalID)}");

                    if (request.StartDate.HasValue)
                        queryParams.Add($"startDate={request.StartDate.Value}");
                    if (request.EndDate.HasValue)
                        queryParams.Add($"endDate={request.EndDate.Value}");

                    queryParams.Add($"customerID={request.CustomerID}");

                    string requestUri = client.BaseAddress + "Device/SearchDeviceList" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
                    HttpResponseMessage response = client.GetAsync(requestUri).Result;
                    string json = response.Content.ReadAsStringAsync().Result;
                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);
                    return ConvertListToDataTable(list);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"{ex.Message}");
                return new DataTable();
            }

        }
        public DataTable GetUserSettingsByID(int customerId, int userId)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/File/GetUserSettingsByID/{customerId}/{userId}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);

            }
        }

        public IEnumerable<DictionaryEntry> GetLogType()
        {
            var client = new HttpClient();
            client.BaseAddress = new Uri(_apiUrl);
            var response = client.GetAsync(_apiUrl + "/Device/GetLogType").Result;

            if (response.IsSuccessStatusCode)
            {
                var data = response.Content.ReadAsAsync<IEnumerable<DictionaryEntry>>().Result;
                return data;
            }
            else
            {
                throw new Exception("Error fetching dictionary entries");
            }
        }

        public bool DeleteReserveFileByID(DeviceLog request)
        {

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/File/DeleteReserveFileByID", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return false;
                }
                return false;
            }
        }

        public IEnumerable<DictionaryEntry> GetDictionaryEntryByCategory(string category)
        {
            var client = new HttpClient();
            client.BaseAddress = new Uri(_apiUrl);
            var response = client.GetAsync($"{_apiUrl}/Device/GetDictionaryEntryByCategory/{category}").Result;
            if (response.IsSuccessStatusCode)
            {
                var data = response.Content.ReadAsAsync<IEnumerable<DictionaryEntry>>().Result;
                return data;
            }
            else
            {
                throw new Exception("Error fetching dictionary entries");
            }
        }
        public bool DeleteDeviceFileDetails(DeviceLog request)
        {

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/File/DeleteDeviceFileDetails", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return false;
                }
                return false;
            }
        }

        public bool DeleteReserveFileDetails(DeviceLog request)
        {

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/File/DeleteReserveFileDetails", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                    AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    return false;
                }
                return false;
            }
        }

        public int ValidateFileinReserveGroup(int groupID, int fileID)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/File/ValidateFileinReserveGroup/{groupID}/{fileID}").Result;
                var responseContent = response.Content.ReadAsStringAsync().Result;
                int result = int.Parse(responseContent);
                return result;
            }
        }


        public DataTable Get_DeviceListByVehicleType(int CustomerID, int VehicleTypeID)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetDeviceListByVehicleType/{CustomerID}/{VehicleTypeID}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);

            }
        }

        public DataTable GetRegisteredDevices(int CustomerID, string devices)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetRegisteredDevices/{CustomerID}/{devices}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);

            }
        }

        public DataTable GetCameraSettings(int DeviceTypeID)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetCameraSettings/{DeviceTypeID}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);

            }
        }

        public DataTable GetDeviceDefaultSettings(int customerid, int DeviceTypeID)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetDeviceDefaultSettings/{customerid}/{DeviceTypeID}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);

            }
        }

        public bool SaveDefaultDeviceSettings(int customerID, int devicetypeid, string devicedata)
        {
            try
            {
                DeviceDefaultInfo deviceDefaultInfo = new DeviceDefaultInfo();
                deviceDefaultInfo.CustomerID = customerID;
                deviceDefaultInfo.devicetypeid = devicetypeid;
                deviceDefaultInfo.devicedata = devicedata;
                
                string jsondeviceDefaultInfo = JsonConvert.SerializeObject(deviceDefaultInfo);

                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    var content = new StringContent(jsondeviceDefaultInfo, Encoding.UTF8, "application/json");

                    var response = client.PostAsync(_apiUrl + "/Device/SaveDefaultDeviceSettings", content).Result;
                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while inserting customer: " + ex.Message);
                return false;
            }

        }

        public bool UpdateDeviceLiveDetails(int customerID, string deviceId, string liveDetails)
        {
            try
            {
                DeviceLiveDetails devicelive = new DeviceLiveDetails();
                devicelive.CustomerID = customerID;
                devicelive.deviceId = deviceId;
                devicelive.liveDetails = liveDetails;

                string jsondeviceDefaultInfo = JsonConvert.SerializeObject(devicelive);

                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);
                    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    var content = new StringContent(jsondeviceDefaultInfo, Encoding.UTF8, "application/json");

                    var response = client.PostAsync(_apiUrl + "/Device/UpdateDeviceLiveDetails", content).Result;
                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while inserting customer: " + ex.Message);
                return false;
            }

            
        }

        public DataTable GetLiveDeviceList(int customerid)
        {
            using (var httpClient = new HttpClient())
            {

                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetLiveDeviceList/{customerid}").Result;
                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Server responded with status code: {response.StatusCode}");
                }

                string json = response.Content.ReadAsStringAsync().Result;

                if (response.Content.Headers.ContentType == null ||
                    !response.Content.Headers.ContentType.MediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Unexpected content type: " + (response.Content.Headers.ContentType?.MediaType ?? "null"));
                }

                var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);

                // Convert the list of dictionaries to a DataTable
                return ConvertListToDataTable(list);

            }
        }

        public DataTable SearchUserDeviceFileDetailsByObjects(SearchVideoRequest parameters)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    var content = new StringContent(JsonConvert.SerializeObject(parameters), Encoding.UTF8, "application/json");

                    HttpResponseMessage response = client.PostAsync(_apiUrl + "/Device/SearchUserDeviceFileDetailsByObjects", content).Result;

                    if (!response.IsSuccessStatusCode)
                        throw new Exception(
                            $"Server responded with status code: {response.StatusCode}"
                        );

                    string json = response.Content.ReadAsStringAsync().Result;

                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);
                    return ConvertListToDataTable(list);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError(ex.Message);
                return new DataTable();
            }
        }

        public DataTable GetVideoObjectsByFileID(int fileId)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    var content = new StringContent(JsonConvert.SerializeObject(fileId), Encoding.UTF8, "application/json");
                    HttpResponseMessage response =
                        client.PostAsync(_apiUrl + "/Device/GetVideoObjectsByFileID", content).Result;
                    if (!response.IsSuccessStatusCode)
                    {
                        throw new Exception($"Server responded with status code: {response.StatusCode}");
                    }

                    string json = response.Content.ReadAsStringAsync().Result;

                    var list = JsonConvert.DeserializeObject<List<Dictionary<string, object>>>(json);
                    return ConvertListToDataTable(list);
                }
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError(ex.Message);
                return new DataTable();
            }
        }



    }
}
