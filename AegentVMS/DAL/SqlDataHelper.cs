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
using System.Data.SQLite;
using System.Text.RegularExpressions;
using System.Text.Json;
using AegentDataLibrary.DataModels;
using System.Runtime.Remoting.Contexts;
using static System.Net.WebRequestMethods;
using static Azure.Core.HttpHeader;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;
using System.Security.Cryptography;
using AegentVMSCamApp.BAL;

namespace AegentCamApp.DAL
{
    public class SQLDataHelper
    {
        private readonly string _apiUrl;

        public SQLDataHelper()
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

        public void InsertCustomerData(CustomerRegister customerRegister)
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

                    var response = client.PostAsync(_apiUrl + "/Customer/CustomerRegister", content).Result;
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while inserting customer: " + ex.Message);
                //MessageBox.Show($"An error occurred while registering the customer: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    var response = client.PostAsync(_apiUrl + "/Device/CreateDevice", content).Result;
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

        private static readonly HttpClient _httpClient = new HttpClient();

        public DataTable SearchUserDeviceFileDetails(SearchVideoRequest parameters)
        {
            try
            {

                using (var client = new HttpClient())
                {

                    var content = new StringContent(JsonConvert.SerializeObject(parameters), Encoding.UTF8, "application/json");

                    HttpResponseMessage response = client.PostAsync(_apiUrl + "/Device/SearchUserDeviceFileDetails", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        var content1 = response.Content.ReadAsStringAsync().Result;
                        return JsonConvert.DeserializeObject<DataTable>(content1);
                    }
                    else
                    {
                        var errorMsg = $"API request failed with status code: {response.StatusCode}";
                        throw new ApplicationException(errorMsg);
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


        public async Task<List<string>> GetDeviceFileNamesAsync(DeviceFileRequest request)
        {
            var fileNames = new List<string>();

            try
            {
                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl);

                    Console.WriteLine($"Sending request: {System.Text.Json.JsonSerializer.Serialize(request)}");

                    var response = await client.PostAsJsonAsync("Device/GetDeviceFileNames", request);

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        fileNames = System.Text.Json.JsonSerializer.Deserialize<List<string>>(content) ?? new List<string>();
                    }
                    else
                    {
                        Console.WriteLine($"API Error: {response.ReasonPhrase}");
                        throw new Exception($"Error fetching device file names: {response.ReasonPhrase}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in SqlDataHelper: {ex.Message}");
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

                    if (response.IsSuccessStatusCode)
                    {
                        var jsonResponse = response.Content.ReadAsStringAsync().Result;

                        // Deserialize JSON response into DataTable
                        devicesTable = JsonConvert.DeserializeObject<DataTable>(jsonResponse);
                    }
                    else
                    {
                        Console.WriteLine($"API Error: {response.StatusCode}, {response.ReasonPhrase}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error while fetching user-owned devices: {ex.Message}");
                }
            }

            return devicesTable;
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


                    if (response.IsSuccessStatusCode)
                    {
                        var content1 = response.Content.ReadAsStringAsync().Result;
                        return JsonConvert.DeserializeObject<DataTable>(content1);
                    }
                    else
                    {
                        var errorMsg = $"API request failed with status code: {response.StatusCode}";
                        throw new ApplicationException(errorMsg);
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
                         $"logTypesSelected={string.Join(",", request.LogTypesSelected)}"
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

                    if (response.IsSuccessStatusCode) // Check if the response status code is 200 (Success)
                    {
                        var jsonResponse = response.Content.ReadAsStringAsync().GetAwaiter().GetResult(); // Get the JSON content
                        devicesTable = JsonConvert.DeserializeObject<DataTable>(jsonResponse); // Deserialize into DataTable
                    }
                    else if (response.StatusCode == HttpStatusCode.NotFound)
                    {
                        return null;
                    }
                    else
                    {
                        throw new Exception($"API error: {response.StatusCode}, {response.ReasonPhrase}");
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error while fetching devices: {ex.Message}", ex);
                }
            }

            return devicesTable; // Return the populated DataTable (or empty if not found)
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
                        IsActive = fileDetails.IsActive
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

        public void SaveReserveGroup(ReserveGroupRequest details)
        {
            try
            {
                var client = new HttpClient();
                client.BaseAddress = new Uri(_apiUrl);
                var content = new StringContent(JsonConvert.SerializeObject(details), Encoding.UTF8, "application/json");

                var response = client.PostAsync(_apiUrl + "/File/SaveReserveGroup", content).Result;
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Reserved Group Saved Successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Failed to File Reserve.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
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

        }

        //public void GetVideoDetails(VideoDetails videoDetails)
        //{
        //    try
        //    {
        //        using (var httpClient = new HttpClient())
        //        {
        //            httpClient.BaseAddress = new Uri(_apiUrl);

        //            var response = httpClient.GetAsync(_apiUrl + "/Device/GetVideoDetails?fileId=" + videoDetails.FileID).Result;

        //            if (response.IsSuccessStatusCode)
        //            {
        //                var result = response.Content.ReadAsStringAsync().Result;
        //                var fetchedDetails = JsonConvert.DeserializeObject<VideoDetails>(result);

        //                if (fetchedDetails != null)
        //                {
        //                    videoDetails.TagID = fetchedDetails.TagID;
        //                    videoDetails.FileName = fetchedDetails.FileName;
        //                    videoDetails.FilePath = fetchedDetails.FilePath;
        //                    videoDetails.CustomField1 = fetchedDetails.CustomField1;
        //                    videoDetails.CustomField2 = fetchedDetails.CustomField2;
        //                    videoDetails.CustomField3 = fetchedDetails.CustomField3;
        //                    //videoDetails.Notes = fetchedDetails.Notes;
        //                }
        //            }
        //            else
        //            {
        //                throw new Exception("Failed to retrieve video details from the server.");
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        var errorLog = new ErrorLog
        //        {
        //            UserID = UserSession.UserID,
        //            LogDate = DateTime.Now,
        //            ErrorMessage = "An error occurred while getting video details: " + ex.Message
        //        };

        //        InsertErrorLog(errorLog);
        //    }
        //}

        public void InsertTag(string tagName)
        {
            using (HttpClient client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);
                var TagRequest = new
                {
                    TagName = tagName,
                    CustomerID =UserSession.CustomerID
                };

                var json = System.Text.Json.JsonSerializer.Serialize(TagRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                //var content = new StringContent($"{{\"TagName\": \"{tagName}\"}}", Encoding.UTF8, "application/json");
                var result = client.PostAsync(_apiUrl + "/Device/InsertTag", content).Result;

                if (result.IsSuccessStatusCode)
                {
                    MessageBox.Show("Tag inserted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Failed to insert tag.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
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
                    var response = client.PostAsync(_apiUrl + "/Device/Log", content).Result;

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

                var response = client.PostAsync($"{_apiUrl}/Device/File/update", content).Result;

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

        public List<DeviceUserAccess> GetUserDeviceAccess(int userID)
        {
            var accessList = new List<DeviceUserAccess>();

            using (var client = new HttpClient())
            {
                client.BaseAddress = new Uri(_apiUrl);
                var response = client.GetAsync($"{_apiUrl}/Device/deviceaccess/{userID}").Result;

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

        public void InsertUpdateDeviceUser(DeviceUserRequest request, out string errorMessage)
        {
            errorMessage = string.Empty;

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var content = new StringContent(JsonConvert.SerializeObject(request), System.Text.Encoding.UTF8, "application/json");
                try
                {
                    var response = httpClient.PostAsync(_apiUrl + "/Device/InsertUpdateDeviceUser", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Device inserted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else if (response.StatusCode == HttpStatusCode.Conflict)
                    {
                        MessageBox.Show("Device Issued Already.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        var responseContent = response.Content.ReadAsStringAsync().Result;
                        dynamic result = JsonConvert.DeserializeObject(responseContent);

                        errorMessage = result?.message ?? "Failed to issue the device.";
                        MessageBox.Show(errorMessage, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }

                  
                }
                catch (Exception ex)
                {
                      AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    commonService.LogError($"{ex.Message}");
                    errorMessage = "An unexpected error occurred while issuing the device.";
                    
                }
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
                        Console.WriteLine("Requested range is not satisfiable. This could mean the chunk is out of bounds.");
                        return Stream.Null;
                    }
                    else
                    {
                        Console.WriteLine("Failed to download the video chunk from API.");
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

        private string Encrypt(string value)
        {
            try
            {
                var objEncrypt = new TnetEncrypt.ClsEncrypt();
                return objEncrypt.Encrypt(value);
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Failed to encrypt value: " + ex.Message);
                MessageBox.Show("An error occurred while encrypt: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return string.Empty;
            }
        }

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
            var customers = new List<CustomerDto>();

            try
            {
                using (var client = new HttpClient())
                {
                    client.BaseAddress = new Uri(_apiUrl); // Base URL of the API

                    // Log the request for debugging
                    Console.WriteLine($"Sending request: {System.Text.Json.JsonSerializer.Serialize(searchParams)}");

                    var response = await client.PostAsJsonAsync("Customer/SearchUser", searchParams);

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        customers = System.Text.Json.JsonSerializer.Deserialize<IEnumerable<CustomerDto>>(content)?.ToList() ?? new List<CustomerDto>();
                    }
                    else
                    {
                        Console.WriteLine($"API Error: {response.ReasonPhrase}");
                        throw new Exception($"Error fetching customers: {response.ReasonPhrase}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in SqlDataHelper: {ex.Message}");
            }

            return customers;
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
                    else
                    {
                        // If API response is not successful, log the error or handle accordingly
                        Console.WriteLine($"API Error: {response.StatusCode}, {response.ReasonPhrase}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error while fetching users: {ex.Message}");
                }
            }

            return userList;  // Return the list of users (can be empty if no data)
        }
        public List<Tag> GetFileTags(int CustomerID)
        {
            List<Tag> tags = new List<DataContracts.Tag>();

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

                    // Log the request for debugging
                    Console.WriteLine($"Sending request: {System.Text.Json.JsonSerializer.Serialize(loginUser)}");

                    var response = await client.PostAsJsonAsync("Customer/GetLoginUserDetails", loginUser);

                    if (response.IsSuccessStatusCode)
                    {
                        var content = await response.Content.ReadAsStringAsync();
                        customers = System.Text.Json.JsonSerializer.Deserialize<IEnumerable<CustomerDto>>(content)?.ToList() ?? new List<CustomerDto>();
                    }
                    else
                    {
                        Console.WriteLine($"API Error: {response.ReasonPhrase}");
                        throw new Exception($"Error fetching customers: {response.ReasonPhrase}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in SqlDataHelper: {ex.Message}");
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

                    if (response.IsSuccessStatusCode)
                    {
                        var content = response.Content.ReadAsStringAsync().Result;
                        return JsonConvert.DeserializeObject<DataTable>(content);
                    }
                    else
                    {
                        var errorMsg = $"API request failed with status code: {response.StatusCode}, Reason: {response.ReasonPhrase}";
                        throw new ApplicationException(errorMsg);
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"{ex.Message}");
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
                common.LogError($"{ex.Message}");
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
                    var response = httpClient.PostAsync(_apiUrl + "/Auth/UpdateUserPassword", content).Result;

                    if (response.IsSuccessStatusCode)
                    {
                        return true;
                    }

                }
                catch (Exception ex)
                {
                      AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                    common.LogError($"{ex.Message}");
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
        public void SaveGroup(string GroupName, int GroupTypeID)
        {
            using (HttpClient client = new HttpClient())
            {
                var requestData = new
                {
                    GroupName = GroupName,
                    GroupTypeID = GroupTypeID,
                    CustomerID=UserSession.CustomerID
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
                    MessageBox.Show("Group inserted successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Failed to insert tag.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        public List<DataContracts.Groups> GetGroupsByType(int GroupID, int CustomerID)
        {
            List<DataContracts.Groups> groups = new List<DataContracts.Groups>();
            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
            
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetGroupsByType/{GroupID}/{CustomerID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    groups = JsonConvert.DeserializeObject<List<DataContracts.Groups>>(jsonString);
                }
            }

            return groups;
        }
        public List<DataContracts.DeviceDetails> GetDevices(int customerID)
        {
            List<DataContracts.DeviceDetails> devices = new List<DataContracts.DeviceDetails>();

            using (var httpClient = new HttpClient())
            {
                httpClient.BaseAddress = new Uri(_apiUrl);
                httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var response = httpClient.GetAsync($"{_apiUrl}/Device/GetDevicesByCustomer/{customerID}").Result;

                if (response.IsSuccessStatusCode)
                {
                    var jsonString = response.Content.ReadAsStringAsync().Result;
                    devices = JsonConvert.DeserializeObject<List<DataContracts.DeviceDetails>>(jsonString);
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
        public DataTable Get_DeviceReserveDetails(int GroupID,int DeviceItemID)
        {
            try
            {

                using (var client = new HttpClient())
                {
                    using (var httpClient = new HttpClient())
                    {
                        httpClient.BaseAddress = new Uri(_apiUrl);
                        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                        var response = httpClient.GetAsync($"{_apiUrl}/File/Get_DeviceReserveDetails/{GroupID}/{DeviceItemID}").Result;
                        if (response.IsSuccessStatusCode)
                        {
                            var content1 = response.Content.ReadAsStringAsync().Result;
                            return JsonConvert.DeserializeObject<DataTable>(content1);
                        }
                        else
                        {
                            var errorMsg = $"API request failed with status code: {response.StatusCode}";
                            throw new ApplicationException(errorMsg);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"{ex.Message}");
                return new DataTable();
            }
        }
        public void Get_ReserveGroupByID(ReserveGroupResponse objReserveGroup,int ReserveGroupID)
        {
            try
            {
                using (var httpClient = new HttpClient())
                {
                    httpClient.BaseAddress = new Uri(_apiUrl);

                    int CustomerID = UserSession.CustomerID;
                    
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
        }

        public void Get_ReserveGroupByFileID(ReserveGroupResponse objReserveGroup, int FileID)
        {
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
                                string directoryPath = Path.GetDirectoryName(returnedFilePath);

                                docParams.DocPath = directoryPath;
                                var apiBaseUrl = _apiUrl;
                                var content = new StringContent(JsonConvert.SerializeObject(docParams), Encoding.UTF8, "application/json");
                                var response = client.PostAsync(apiBaseUrl + "/File/SaveReserveDocument", content).Result;

                                if (!response.IsSuccessStatusCode)
                                {
                                    throw new Exception("Error saving device user access: " + response.ReasonPhrase);
                                }
                            }
                        }
                        else
                        {
                            Console.WriteLine($"File stream for {docParams.DocPath} is empty.");
                        }
                    }
                }
                else
                {
                    Console.WriteLine($"File {docParams.DocPath} does not exist.");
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
                    Console.WriteLine($"Request URI: {requestUri}");

                    try
                    {
                        var response = client.PostAsync(requestUri, content).Result;

                        if (response.IsSuccessStatusCode)
                        {
                            var responseBody = response.Content.ReadAsStringAsync().Result;
                            var responseJson = JsonDocument.Parse(responseBody);
                            string returnedFilePath = responseJson.RootElement.GetProperty("filePath").GetString();
                            Console.WriteLine($"File {fileName} uploaded successfully. Returned Path: {returnedFilePath}");
                            return returnedFilePath;
                        }
                        else
                        {
                            Console.WriteLine($"Failed to upload file {fileName}. Status code: {response.StatusCode}, Reason: {response.ReasonPhrase}");
                            return null;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Exception occurred: {ex.Message}");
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
                    common.LogError($"{ex.Message}");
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
            try
            {
                var client = new HttpClient();
                client.BaseAddress = new Uri(_apiUrl);
                var content = new StringContent(JsonConvert.SerializeObject(details), Encoding.UTF8, "application/json");

                var response = client.PostAsync(_apiUrl + "/Customer/SaveModuleFields", content).Result;
                if (response.IsSuccessStatusCode)
                {
                    UserSession.ModuleName = details.ModuleName;
                   MessageBox.Show("Module Fields Saved Successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Failed to save module field.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

    }
}
