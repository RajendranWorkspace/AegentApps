using AegentCommonLibrary;
using AegentDataLibrary;
using AegentDataLibrary.Common;
using AegentDataLibrary.DataConversion;
using AegentDataLibrary.DataModels;
using AegentVMS.WPF.Common;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Net.WebRequestMethods;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;
using AegentVMS.Common;
using AegentVMS.DAL;
using AegentVMS.WPF.Views;


namespace AegentVMS.WPF.BAL
{
    public class AegentBusinessAccess
    {
        public bool isLocalServer { get; set; }
        public bool isRemoteServer { get; set; }
        public bool isHybridServer { get; set; }
        public string ConnectionString { get; set; }
        public int DBModelType { get; set; }

        public AegentBusinessAccess(bool LocalServer, bool RemoteServer, bool HybridServer)
        {
            this.isLocalServer = LocalServer;
            this.isRemoteServer = RemoteServer;
            this.isHybridServer = HybridServer;
            string strcnn = ConfigurationManager.ConnectionStrings["vmsdbconn"].ConnectionString.ToString();
            try
            {
                this.ConnectionString = ClsAegentCommon.GenerateLogo(strcnn, 2);
            }
            catch (Exception ex)
            {
                LogError(ex.Message);
            }

            DBModelType = Convert.ToInt16(ConfigurationManager.AppSettings["DBModelType"]);
        }

        public bool InsertCustomerData(AegentDataLibrary.DataModels.CustomerRegister customerRegister)
        {
            try
            {
                if (isLocalServer)
                {
                    SecurityFactory _securityFactory = new SecurityFactory();
                    string password = customerRegister.userDetails.Password;
                    Guid saltGuid = Guid.NewGuid();
                    string hashSalt = _securityFactory.Hash(password + saltGuid.ToString());

                    customerRegister.userDetails.HashSalt = hashSalt;
                    customerRegister.userLogin.SaltGuid = saltGuid.ToString();

                    DataTable dtCustomer = ClsCustomer.RegisterCustomer(customerRegister);
                    DataAccess objcls = new DataAccess();
                    IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int result = obj.ExecuteNonQuery(dtCustomer);

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.InsertCustomerData(customerRegister);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
                //throw;
            }
        }

        public bool CheckIfUsernameExists(string username)
        {
            try
            {
                if (isLocalServer)
                {
                    try
                    {
                        string tableName = "Get_CheckUsername";
                        var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_Username", typeof(string) }
                            };

                        DataTable dtuser = ClsShared.CreateDataTable(tableName, columnDefinitions);
                        DataRow drrow = dtuser.NewRow();
                        drrow["p_Username"] = username;
                        dtuser.Rows.Add(drrow);
                        DataAccess objcls = new DataAccess();
                        IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                        object result = obj.ExecuteScalar(dtuser);
                        if (result != null)
                        {
                            if (result is int intValue)
                            {
                                return Convert.ToInt32(result) > 0;
                            }
                        }
                        else
                        {
                            return false;
                        }

                    }
                    catch (Exception ex)
                    {
                        // Handle or log the exception as needed
                        throw new Exception("Error executing stored procedure: " + ex.Message, ex);
                    }
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.CheckIfUsernameExists(username);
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
                if (isLocalServer)
                {
                    string tableName = "Get_UserLoginDetails";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_Username", typeof(string) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "UserID", typeof(int) },
                                { "CustomerID", typeof(int) },
                                { "HashSalt", typeof(string) },
                                { "SaltGuid", typeof(Guid) },
                                { "UserType", typeof(int) }
                            };

                    DataTable dtuser = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtuser.NewRow();
                    drrow["p_Username"] = loginRequest.Username;
                    dtuser.Rows.Add(drrow);

                    DataTable dtuserloginresponse = ClsShared.CreateDataTable("UserLoginDetails", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtuser, ref dtuserloginresponse);
                    UserLoginDetails userLoginDetails = new UserLoginDetails();
                    userLoginDetails = ClsAuth.DataTableToUserLogin(dtuserloginresponse);

                    if (userLoginDetails == null || string.IsNullOrEmpty(userLoginDetails.HashSalt) || string.IsNullOrEmpty(userLoginDetails.HashSalt))
                    {
                        return null;
                    }
                    SecurityFactory objsec = new SecurityFactory();
                    string checkString = objsec.Hash(loginRequest.Password + userLoginDetails.SaltGuid);

                    if (userLoginDetails.HashSalt == checkString)
                    {
                        return userLoginDetails;
                    }
                    else
                    {
                        return null;
                    }

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.ValidateUser(loginRequest.Username, loginRequest.Password);
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error validating user" + ex.Message, ex);
            }
        }
        public int RegisterDevice(Device device)
        {
            try
            {
                device.CustomerID = UserSession.CustomerID;
                device.UserID = UserSession.UserID;
                if (isLocalServer)
                {

                    DataTable dtdevice = ClsDevice.RegisterDevice(device);
                    DataAccess objcls = new DataAccess();
                    IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                    //int result = obj.ExecuteNonQuery(dtdevice);
                    object result = obj.ExecuteScalar(dtdevice);
                    if (result != null)
                    {
                        if (result is int intValue)
                        {
                            return Convert.ToInt32(result);
                        }
                    }
                    else
                    {
                        return -1;
                    }

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.RegisterDevice(device);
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
                if (isLocalServer)
                {
                    string tableName = "Get_UsersDeviceDetails";
                    //string tableName = "Get_DeviceDetailsByUserID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) },
                                { "p_UserID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "UserID", typeof(int) },
                                { "FullName", typeof(string) },
                                { "DeviceItemID", typeof(int) },
                                { "DeviceName", typeof(string) }
                            };
                    DataTable dtuserdevices = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtuserdevices.NewRow();
                    drrow["p_CustomerID"] = customerId;
                    drrow["p_UserID"] = userID;
                    dtuserdevices.Rows.Add(drrow);

                    DataTable dtuserdevicesresponse = ClsShared.CreateDataTable("UserDeviceDto", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtuserdevices, ref dtuserdevicesresponse);
                    List<UserDeviceDto> userLoginDetails = new List<UserDeviceDto>();
                    userLoginDetails = ClsDevice.DataTableToUserDeviceDtoList(dtuserdevicesresponse);
                    return userLoginDetails;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.GetUserDeviceDetails(customerId, userID);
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
            if (isLocalServer)
            {
                string tableName = "Get_DeviceFileNames";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_DeviceItemID", typeof(int) },
                                { "p_CustomerID", typeof(int) },
                                { "p_UserID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "FileName", typeof(string) },
                            };
                DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtdevicefiles.NewRow();
                drrow["p_DeviceItemID"] = device.DeviceItemID;
                drrow["p_CustomerID"] = device.CustomerID;
                drrow["p_UserID"] = device.UserID;
                dtdevicefiles.Rows.Add(drrow);

                DataTable dtdevicefileresponse = ClsShared.CreateDataTable("DeviceFileNames", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtdevicefiles, ref dtdevicefileresponse);
                List<string> devicefiles = new List<string>();
                devicefiles = ClsDevice.DataTableToStringList(dtdevicefileresponse);
                return devicefiles;

            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                return await apicallobj.GetDeviceFileNamesAsync(device);
            }

            return new List<string>();
        }
        public List<DeviceCustomerDetails> GetUserDeviceDetailsById(int customerId)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_UserDeviceDetailsbyId";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "CustomerID", typeof(int) },
                                { "FullName", typeof(string) },
                                { "DeviceItemID", typeof(int) },
                                { "DeviceTypeID", typeof(int) },
                                { "DeviceID", typeof(string) },
                                { "DisplayDeviceID", typeof(string) },
                                { "DeviceName", typeof(string) },
                                { "InternalID", typeof(string) },
                                { "SerialNumber", typeof(string) },
                                { "IsActive", typeof(bool) },
                                { "CreateDate", typeof(DateTime) },
                                { "LastUpdate", typeof(DateTime) },
                            };
                    DataTable dtCustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtCustomer.NewRow();
                    drrow["p_CustomerID"] = customerId;
                    dtCustomer.Rows.Add(drrow);

                    DataTable dtdeviceresponse = ClsShared.CreateDataTable("CustomerDeviceDetails", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtCustomer, ref dtdeviceresponse);
                    List<DeviceCustomerDetails> deviceCustomerDetailsList = new List<DeviceCustomerDetails>();
                    deviceCustomerDetailsList = ClsDevice.DataTableToDeviceCustomerDetails(dtdeviceresponse);
                    return deviceCustomerDetailsList;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.GetUserDeviceDetailsById(customerId);
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error retrieving device customer details", ex);
            }
        }
        public bool InsertDeviceFile(DeviceFiles fileDetails)
        {
            try
            {
                if (isLocalServer)
                {
                    DataTable dtDeviceFile = ClsDevice.SaveDeviceFile(fileDetails);
                    DataAccess objcls = new DataAccess();
                    IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int result = obj.ExecuteNonQuery(dtDeviceFile);
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    apicallobj.InsertDeviceFile(fileDetails);
                }
                return true;
            }
            catch (Exception ex)
            {
                AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while inserting device file: " + ex.Message);
                return false;
                //throw new ApplicationException("Error copying files", ex);
            }
        }
        public DataTable SearchUserDeviceFileDetails(SearchVideoRequest request)
        {
            try
            {
                if (isLocalServer)
                {

                    string tableName = "Get_UserDeviceFileDetails";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_DateFrom", typeof(DateTime) },
                                { "p_DateTo", typeof(DateTime) },
                                //{ "p_DeviceItemID", typeof(int) },
                                { "p_DeviceItemIDs", typeof(string) },
                                { "p_UserID", typeof(int) },
                                { "p_FileName", typeof(string) },
                                { "p_Tag", typeof(string) },
                                { "p_CustomField1", typeof(string) },
                                { "p_CustomField2", typeof(string) },
                                { "p_CustomField3", typeof(string) },
                                { "p_SearchLiveRecord", typeof(Boolean) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "FileID", typeof(int) },
                                { "FileName", typeof(string) },
                                { "FilePath", typeof(string) },
                                { "FileDate", typeof(DateTime) },
                                { "IsReserve", typeof(bool) },
                                { "FullName", typeof(string) },
                                { "DeviceName", typeof(string) },
                                { "RestoreDate", typeof(DateTime) },
                                { "FileLength", typeof(decimal) },
                                { "FileSize", typeof(string) },
                                { "DeviceTypeID", typeof(int) }
                            };
                    DataTable dtSearchcriteria = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtSearchcriteria.NewRow();
                    // Add the DateFrom and DateTo parameters
                    drrow["p_DateFrom"] = request.DateFrom ?? (object)DBNull.Value;
                    drrow["p_DateTo"] = request.DateTo ?? (object)DBNull.Value;
                    // Add other optional parameters
                    //drrow["p_DeviceItemID"] = request.DeviceItemID ?? (object)DBNull.Value;
                    drrow["p_DeviceItemIDs"] = string.IsNullOrWhiteSpace(request.DeviceItemIDs)
                         ? (object)DBNull.Value
                    : request.DeviceItemIDs;
                    drrow["p_UserID"] = request.UserID ?? (object)DBNull.Value;
                    drrow["p_FileName"] = request.FileName ?? (object)DBNull.Value;
                    drrow["p_Tag"] = request.Tag ?? (object)DBNull.Value;
                    //command.Parameters.AddWithValue("@p_Notes", request.Notes ?? (object)DBNull.Value);
                    drrow["p_CustomField1"] = request.CustomField1 ?? (object)DBNull.Value;
                    drrow["p_CustomField2"] = request.CustomField2 ?? (object)DBNull.Value;
                    drrow["p_CustomField3"] = request.CustomField3 ?? (object)DBNull.Value;
                    drrow["p_SearchLiveRecord"] = request.SearchLiveRecord;
                    dtSearchcriteria.Rows.Add(drrow);

                    DataTable dtsearchresponse = ClsShared.CreateDataTable("CustomerDeviceDetails", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtSearchcriteria, ref dtsearchresponse);
                    return dtsearchresponse;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable results = apicallobj.SearchUserDeviceFileDetails(request);
                    return results;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting device files with details.", ex);
            }
        }
        public bool SaveReserveGroup(ReserveGroupRequest details)
        {
            try
            {
                if (isLocalServer)
                {
                    DataTable dtreserve = ClsDevice.SaveReserveGroup(details);
                    DataAccess objcls = new DataAccess();
                    IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                    obj.ExecuteNonQuery(dtreserve);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.SaveReserveGroup(details);
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
        public DataTable SearchReserveGroup(SearchReserveGroupParameters parameters)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_ReserveGroup";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_DateFrom", typeof(DateTime) },
                                { "p_DateTo", typeof(DateTime) },
                                //{ "p_DeviceItemID", typeof(int) },
                                { "p_DeviceItemIDs", typeof(string) },
                                { "p_UserID", typeof(int) },
                                { "p_ReserveGroupName", typeof(string) },
                                { "p_Reason", typeof(string) },
                                { "p_ReferenceNo", typeof(string) },
                                { "p_Category", typeof(int) },
                                { "p_Location", typeof(string) },
                                { "p_CustomField1", typeof(string) },
                                { "p_CustomField2", typeof(string) },
                                { "p_CustomField3", typeof(string) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "ReserveGroupID", typeof(int) },
                                { "ReserveGroupName", typeof(string) },
                                { "UserID", typeof(int) },
                                { "Reason", typeof(string) },
                                { "ReferenceNo", typeof(string) },
                                { "Category", typeof(string) },
                                { "Location", typeof(string) },
                                { "CustomField1", typeof(string) },
                                { "CustomField2", typeof(string) },
                                { "CustomField3", typeof(string) },
                                { "FileID", typeof(int) },
                                { "CategoryName", typeof(string) }
                            };
                    DataTable dtSearchcriteria = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtSearchcriteria.NewRow();

                    DataRow row = dtSearchcriteria.NewRow();
                    row["p_DateFrom"] = parameters.FromReserveDate; // Handle nullable DateTime
                    row["p_DateTo"] = parameters.ToReserveDate; // Handle nullable DateTime
                    //row["p_DeviceItemID"] = parameters.DeviceItemID; // Handle nullable int
                    row["p_DeviceItemIDs"] = string.IsNullOrWhiteSpace(parameters.DeviceItemIDs)
                        ? (object)DBNull.Value
                        : parameters.DeviceItemIDs;
                    row["p_UserID"] = parameters.UserID; // Handle nullable int
                    row["p_ReserveGroupName"] = parameters.ReserveGroupName;
                    row["p_Reason"] = parameters.Reason;
                    row["p_ReferenceNo"] = parameters.ReferenceNo;
                    row["p_Category"] = parameters.Category; // Handle nullable int
                    row["p_Location"] = parameters.Location;
                    row["p_CustomField1"] = parameters.CustomField1;
                    row["p_CustomField2"] = parameters.CustomField2;
                    row["p_CustomField3"] = parameters.CustomField3;

                    // Add the DataRow to the DataTable
                    dtSearchcriteria.Rows.Add(row);


                    DataTable dtsearchresponse = ClsShared.CreateDataTable("SearchReserveGroupResult", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtSearchcriteria, ref dtsearchresponse);
                    return dtsearchresponse;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable dataTable = apicallobj.SearchReserveGroup(parameters);
                    return dataTable;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting file reserve details.", ex);
            }
        }
        public int InsertUpdateDeviceUser(DeviceUserRequest request, out string errorMessage)
        {
            errorMessage = string.Empty;
            int isSaved = 0;
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_DeviceUser";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_DeviceUserID", typeof(int) },
                                { "p_DeviceItemID", typeof(int) },
                                { "p_UserID", typeof(int) },
                                { "p_StartDate", typeof(DateTime) },
                                { "p_EndDate", typeof(DateTime) },
                                { "p_IsActive", typeof(bool) }

                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "ErrorMessage", typeof(string) },
                                { "IsSaved", typeof(int) }
                            };

                    DataTable dtDeviceUserRequest = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtDeviceUserRequest.NewRow();

                    DataRow row = dtDeviceUserRequest.NewRow();
                    row["p_DeviceUserID"] = request.DeviceUserID ?? (object)DBNull.Value;
                    row["p_DeviceItemID"] = request.DeviceItemID;
                    row["p_UserID"] = request.UserID;
                    row["p_StartDate"] = request.StartDate;
                    row["p_EndDate"] = request.EndDate ?? (object)DBNull.Value;
                    row["p_IsActive"] = request.IsActive;

                    // Add the DataRow to the DataTable
                    dtDeviceUserRequest.Rows.Add(row);

                    DataTable dtsearchresponse = ClsShared.CreateDataTable("SearchReserveGroupResult", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtDeviceUserRequest, ref dtsearchresponse);
                    if (dtsearchresponse.Rows.Count > 0)
                    {
                        isSaved = Convert.ToInt16(dtsearchresponse.Rows[0]["IsSaved"]);
                        errorMessage = Convert.ToString(dtsearchresponse.Rows[0]["ErrorMessage"]);
                    }
                    return isSaved;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    // Server API
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.InsertUpdateDeviceUser(request, out errorMessage);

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
            return isSaved;
        }

        public DataTable SearchDevice(DeviceUserSearchRequest request)
        {
            try
            {



                if (isLocalServer)
                {
                    string tableName = "Get_Device";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_DeviceName", typeof(string) },
                                { "p_InternalNo", typeof(string) },
                                { "p_DisplayDeviceID", typeof(string) },
                                { "p_IsActive", typeof(bool) },
                                { "p_StartDate", typeof(DateTime) },
                                { "p_EndDate", typeof(DateTime) },
                                { "p_CustomerID", typeof(int) }

                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DeviceUserID", typeof(int) },
                                { "DeviceItemID", typeof(int) },
                                { "DisplayDeviceID", typeof(string) },
                                { "DeviceName", typeof(string) },
                                { "InternalNo", typeof(string) },
                                { "UserID", typeof(int) },
                                { "IssuedTo", typeof(string) },
                                { "StartDate", typeof(DateTime) },
                                { "EndDate", typeof(DateTime) }

                            };

                    DataTable dtDeviceUserRequest = ClsShared.CreateDataTable(tableName, columnDefinitions);

                    DataRow row = dtDeviceUserRequest.NewRow();
                    row["p_DeviceName"] = request.DeviceName;
                    row["p_InternalNo"] = request.InternalNo;
                    row["p_DisplayDeviceID"] = request.DisplayDeviceID;
                    //row["p_IsActive"] = request.IsActive;
                    row["p_IsActive"] = (object)request.IsActive ?? DBNull.Value;
                    row["p_StartDate"] = request.StartDate;
                    row["p_EndDate"] = request.EndDate;
                    row["p_CustomerID"] = UserSession.CustomerID;

                    // Add the DataRow to the DataTable
                    dtDeviceUserRequest.Rows.Add(row);

                    DataTable dtDeviceUserResponse = ClsShared.CreateDataTable("DeviceUserSearchRequest", columnresultDefinitions);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtDeviceUserRequest, ref dtDeviceUserResponse);

                    return dtDeviceUserResponse;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.SearchDevice(request);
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
                if (isLocalServer)
                {
                    string SPName = "Get_CustomerCount";
                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "ErrorLogCount", typeof(int) }

                            };
                    DataTable dtResponse = ClsShared.CreateDataTable("Get_CustomerCount", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                    DataTable dt = obj.ExecuteQuery(SPName, ref dtResponse);
                    if (dt.Rows.Count > 0)
                    {
                        return true;
                    }
                    return false;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.IsCustomerTableEmpty();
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
                if (isLocalServer)
                {
                    string tableName = "Save_DeviceLog";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) },
                                { "p_LogType", typeof(int) },
                                { "p_LogDate", typeof(DateTime) },
                                { "p_LogAction", typeof(string) },
                                { "p_LogNotes", typeof(string) },
                                { "p_FileID", typeof(int) },
                                { "p_FilePath", typeof(string) }

                            };

                    DataTable dtdeviceLog = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdeviceLog.NewRow();
                    row["p_UserID"] = deviceLog.UserID;
                    row["p_LogType"] = deviceLog.LogType;
                    row["p_LogDate"] = deviceLog.LogDate;
                    row["p_LogAction"] = deviceLog.LogAction;
                    row["p_LogNotes"] = deviceLog.LogNotes;
                    row["p_FileID"] = deviceLog.FileID;
                    row["p_FilePath"] = deviceLog.FilePath;

                    // Add the DataRow to the DataTable
                    dtdeviceLog.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtdeviceLog);
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    apicallobj.InsertDeviceLog(deviceLog);
                }
            }
            catch (Exception)
            {

                throw;
            }
        }


        public void LogError(string errorMessage)
        {
            string LogFolderpath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(LogFolderpath))
            {
                Directory.CreateDirectory(LogFolderpath);
            }

            string logFilePath = Path.Combine(LogFolderpath, "ErrorLog.txt");
            //string logMessage = $"{DateTime.Now}: {errorMessage}{Environment.NewLine}";
            string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}: {errorMessage}{Environment.NewLine}";

            try
            {
                // Use a lock to ensure thread safety
                lock (this)
                {
                    System.IO.File.AppendAllText(logFilePath, logMessage);
                }
            }
            catch (Exception logEx)
            {
                string AlertCaption = string.Empty;
                string AlertMessage = string.Empty;
                AlertMessage = ClsCommon.LoadAlertMessage("SaveLog", 28, "Logfailed", UserSession.UserCaptions, ref AlertCaption);
                //MessageBox.Show(AlertMessage + " " + logEx.Message, AlertCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public DataTable SearchLog(DeviceLogSearchRequest request)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_Log";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_FromDate", typeof(DateTime) },
                                { "p_ToDate", typeof(DateTime) },
                                { "p_DeviceItemID", typeof(int) },
                                { "p_UserID", typeof(int) },
                                { "p_LogType", typeof(int) }

                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "LogTypeID", typeof(int) },
                                { "LogType", typeof(string) },
                                { "LogDate", typeof(DateTime) },
                                { "LogAction", typeof(string) },
                                { "LogNotes", typeof(string) },
                                { "UserName", typeof(string) },
                                { "FileID", typeof(int) },
                                { "FilePath", typeof(string) }

                            };

                    DataTable dtlogrequest = ClsShared.CreateDataTable(tableName, columnDefinitions);

                    DataRow row = dtlogrequest.NewRow();
                    row["p_FromDate"] = request.FromDate;
                    row["p_ToDate"] = request.ToDate;
                    row["p_DeviceItemID"] = request.DeviceItemID;
                    row["p_UserID"] = request.UserID;
                    row["p_LogType"] = request.LogType;


                    // Add the DataRow to the DataTable
                    dtlogrequest.Rows.Add(row);

                    DataTable dtlogresponse = ClsShared.CreateDataTable("DeviceUserSearchRequest", columnresultDefinitions);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtlogrequest, ref dtlogresponse);

                    return dtlogresponse;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.SearchLog(request);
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
                if (isLocalServer)
                {
                    string tableName = "Get_DeviceFiles";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_userId", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "FileID", typeof(int) },
                                { "CustomerID", typeof(int) },
                                { "UserID", typeof(int) },
                                { "DeviceItemID", typeof(int) },
                                { "FileName", typeof(string) },
                                { "FileDate", typeof(DateTime) },
                                { "FileType", typeof(string) },
                                { "FileLength", typeof(decimal) },
                                { "RestoreDate", typeof(DateTime) },
                                { "IsReserve", typeof(bool) },
                                { "ReserveDate", typeof(DateTime) },
                                { "FilePath", typeof(string) },
                                { "CreateDate", typeof(DateTime) },
                                { "LastUpdate", typeof(DateTime) },
                                { "IsActive", typeof(bool) },
                                { "IsVerifiedUser", typeof(bool) }
                            };



                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtdevicefiles.NewRow();
                    drrow["p_UserID"] = userId;
                    dtdevicefiles.Rows.Add(drrow);

                    DataTable dtdeviceFilessresponse = ClsShared.CreateDataTable("DeviceFiles", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtdevicefiles, ref dtdeviceFilessresponse);
                    IEnumerable<DeviceFiles> DeviceFiles;
                    DeviceFiles = ClsDevice.DataTableToDeviceFiles(dtdeviceFilessresponse);
                    return DeviceFiles;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.GetDeviceFiles(userId);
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
                if (isLocalServer)
                {
                    string tableName = "Save_DeviceFileRestoreData";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_FileID", typeof(int) },
                                { "p_FilePath", typeof(string) },
                                { "p_RestoreDate", typeof(DateTime) }

                            };

                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdevicefiles.NewRow();
                    row["p_FileID"] = file.FileID;
                    row["p_FilePath"] = file.FilePath;
                    row["p_RestoreDate"] = file.RestoreDate;

                    // Add the DataRow to the DataTable
                    dtdevicefiles.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtdevicefiles);
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    apicallobj.UpdateDeviceFile(file);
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
                if (isLocalServer)
                {
                    throw new NotImplementedException("Local data retrieval is not implemented.");
                }
                else if (isRemoteServer || isHybridServer)
                {
                    int customerId = UserSession.CustomerID; // Replace with actual customerId
                    int userId = UserSession.UserID;
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return await apicallobj.GetVideoStreamFromApiAsync(filePath, chunkStart, chunkSize, customerId, userId);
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
                if (isLocalServer)
                {
                    string tableName = "Save_VideoDetails";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_FileID", typeof(int) },
                                { "p_CustomField1", typeof(string) },
                                { "p_CustomField2", typeof(string) },
                                { "p_CustomField3", typeof(string) },
                                { "p_TagID", typeof(int) }

                            };

                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdevicefiles.NewRow();
                    row["p_FileID"] = videoDetails.FileID;
                    row["p_CustomField1"] = videoDetails.CustomField1;
                    row["p_CustomField2"] = videoDetails.CustomField2;
                    row["p_CustomField3"] = videoDetails.CustomField3;
                    row["p_TagID"] = videoDetails.TagID;

                    // Add the DataRow to the DataTable
                    dtdevicefiles.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtdevicefiles);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    dataHelper.UpdateVideoDetails(videoDetails);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while updating video details.", ex);
            }

        }
        //public void GetVideoDetails(VideoDetails videoDetails)
        //{
        //    try
        //    {
        //        if (isLocalServer)
        //        {
        //            SqliteDataHelper dataHelper = new SqliteDataHelper();
        //            dataHelper.GetVideoDetails(videoDetails);
        //        }
        //        else if (isRemoteServer || isHybridServer)
        //        {
        //            ClsAPICallHelper dataHelper = new ClsAPICallHelper();
        //            dataHelper.GetVideoDetails(videoDetails);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        throw new Exception("An error occurred while getting video details.", ex);
        //    }
        //}
        public List<Tag> GetFileTags(int CustomerID)
        {
            if (isLocalServer)
            {
                string tableName = "Get_FileTags";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "TagID", typeof(int) },
                                { "TagDesc", typeof(string) }
                            };



                DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtcustomer.NewRow();
                drrow["p_CustomerID"] = CustomerID;
                dtcustomer.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("DeviceFiles", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtcustomer, ref dttagresponse);
                var tags = new List<Tag>();
                foreach (DataRow dr in dttagresponse.Rows)
                {
                    Tag tagobj = new Tag();
                    tagobj.TagID = Convert.ToInt16(dr["TagID"]);
                    tagobj.TagDesc = Convert.ToString(dr["TagDesc"]);
                    tags.Add(tagobj);
                }

                return tags;

            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                return dataHelper.GetFileTags(CustomerID);
            }
            return new List<Tag>();
        }
        public bool InsertTag(string TagName)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_FileTags";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_TagName", typeof(string) },
                                { "p_CustomerID", typeof(int) }
                            };

                    DataTable dttags = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dttags.NewRow();
                    row["p_TagName"] = TagName;
                    row["p_CustomerID"] = UserSession.CustomerID;

                    // Add the DataRow to the DataTable
                    dttags.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dttags);

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    dataHelper.InsertTag(TagName, UserSession.CustomerID);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        public IEnumerable<DictionaryEntry> GetDictionaryEntries()
        {
            try
            {
                if (isLocalServer)
                {
                    string SpName = "Get_DictionaryEntries";

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DictionaryEntryID", typeof(int) },
                                { "DictionaryEntryName", typeof(string) },
                                 { "DictionaryEntrySort", typeof(int) }
                            };


                    DataTable dttagresponse = ClsShared.CreateDataTable("DeviceFiles", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    DataTable dtdictionary = objdataaccess.ExecuteQuery(SpName, ref dttagresponse);
                    var DictionaryEntrys = new List<DictionaryEntry>();
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        DictionaryEntry entryobj = new DictionaryEntry();
                        entryobj.DictionaryEntryID = Convert.ToInt16(dr["DictionaryEntryID"]);
                        entryobj.DictionaryEntryName = Convert.ToString(dr["DictionaryEntryName"]);
                        entryobj.DictionaryEntrySort = Convert.ToInt16(dr["DictionaryEntrySort"]);
                        DictionaryEntrys.Add(entryobj);
                    }

                    return DictionaryEntrys;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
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
        public bool InsertDeviceUserAccess(DeviceUserAccessParams accessParams)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_DeviceUserAccess";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_DeviceItemID", typeof(int) },
                                { "p_UserID", typeof(int) },
                                { "p_IsActive", typeof(bool) }
                            };

                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdevicefiles.NewRow();
                    row["p_DeviceItemID"] = accessParams.DeviceItemID;
                    row["p_UserID"] = accessParams.UserID;
                    row["p_IsActive"] = accessParams.IsActive;

                    // Add the DataRow to the DataTable
                    dtdevicefiles.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtdevicefiles);

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    dataHelper.InsertDeviceUserAccess(accessParams);
                }
                return true;
            }
            catch (Exception ex)
            {
                // Handle and log the error appropriately
                LogError("Error occurred while saving device user access: " + ex.Message);
                return false;
                //throw; // Optionally rethrow the exception if needed
            }
        }
        public bool DeleteUserDeviceAccess(DeviceUserAccessParams accessParams)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Update_DeviceUserAccess";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) }
                            };

                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdevicefiles.NewRow();
                    row["p_UserID"] = accessParams.UserID;

                    // Add the DataRow to the DataTable
                    dtdevicefiles.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtdevicefiles);

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();

                    dataHelper.DeleteUserDeviceAccess(accessParams);
                }
                return true;
            }
            catch (Exception ex)
            {
                // Handle and log the error appropriately
                LogError("Error occurred while updateing device user access: " + ex.Message);
                return false;
                //throw; // Optionally rethrow the exception if needed
            }
        }

        public List<DeviceUserAccess> GetUserDeviceAccess(int userID)
        {
            if (isLocalServer)
            {
                string tableName = "Get_UserDeviceAccess";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DeviceItemID", typeof(int) }
                            };



                DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtcustomer.NewRow();
                drrow["p_UserID"] = userID;
                dtcustomer.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("DeviceUserAccess", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtcustomer, ref dttagresponse);
                var accessList = new List<DeviceUserAccess>();
                foreach (DataRow dr in dttagresponse.Rows)
                {
                    DeviceUserAccess accessobj = new DeviceUserAccess();
                    accessobj.DeviceItemID = Convert.ToInt16(dr["DeviceItemID"]);
                    accessList.Add(accessobj);
                }

                return accessList;
            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                return dataHelper.GetUserDeviceAccess(userID);
            }

            return new List<DeviceUserAccess>();
        }

        public DataTable GetCustomerKeyData(string api, string apiKey, string apiurl)
        {
            DataTable dtCustomerKeyData = new DataTable();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_CustomerKeyData";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_API", typeof(int) },
                                { "p_APIKey", typeof(int) }
                            };



                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_API"] = api;
                    drrow["p_APIKey"] = apiKey;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtCustomerKeyData);
                    return dtCustomerKeyData;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.GetCustomerKeyData(api, apiKey, apiurl);
                }


            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving customer key data.", ex);
            }
            return dtCustomerKeyData;
        }
        public DataTable GetUserOwnedDevicesByID(int customerID, int userID)
        {
            try
            {
                if (isLocalServer)
                {
                    DataTable dtOwnedDevices = new DataTable();
                    string tableName = "Get_UserOwnedDevicesByID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) },
                                { "p_UserID", typeof(int) }
                            };



                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_CustomerID"] = customerID;
                    drrow["p_UserID"] = userID;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtOwnedDevices);
                    return dtOwnedDevices;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    // Server logic - Call SqlDataHelper to fetch data from the API
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    return dataHelper.GetUserOwnedDevicesByID(customerID, userID);
                }

                throw new InvalidOperationException("Invalid operation: neither isLocalServer nor isServer is true.");
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while fetching user-owned device details.", ex);
            }
        }

        public bool InsertNotes(NotesMaster notesDetails)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_NotesMaster";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) },
                                { "p_FileID", typeof(int) },
                                { "p_Notes", typeof(string) },
                                { "p_NotesDate", typeof(DateTime) },
                                { "p_NoteTypeID", typeof(int) }
                            };

                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdevicefiles.NewRow();
                    row["p_UserID"] = notesDetails.UserID;
                    row["p_FileID"] = notesDetails.FileID;
                    row["p_Notes"] = notesDetails.Notes;
                    row["p_NotesDate"] = DateTime.Now;
                    row["p_NoteTypeID"] = notesDetails.NoteTypeID;
                    // Add the DataRow to the DataTable
                    dtdevicefiles.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int result = objdataaccess.ExecuteNonQuery(dtdevicefiles);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    dataHelper.InsertNotes(notesDetails);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while adding the notes.", ex);
            }
        }

        public async Task<IEnumerable<NotesMaster>> GetNotesByFileID(int fileID)
        {
            var notesMaster = new List<NotesMaster>();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_NotesDetailsByFileID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_FileID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "NotesID", typeof(int) },
                                { "FileID", typeof(int) },
                                { "Notes", typeof(string) },
                                { "NotesDate", typeof(DateTime) },
                                { "NoteType", typeof(string) }
                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_FileID"] = fileID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("DeviceUserAccess", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                    var accessList = new List<DeviceUserAccess>();
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        NotesMaster notesobj = new NotesMaster();
                        notesobj.NotesID = Convert.ToInt32(dr["NotesID"]);
                        notesobj.FileID = Convert.ToInt32(dr["FileID"]);
                        notesobj.Notes = Convert.ToString(dr["Notes"]);
                        notesobj.NotesDate = Convert.ToDateTime(dr["NotesDate"]);
                        notesobj.NoteType = Convert.ToString(dr["NoteType"]);

                        notesMaster.Add(notesobj);
                    }

                    return notesMaster;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    var results = await apicallobj.GetNotesByFileID(fileID);
                    return results;
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }

        }
        public DataTable GetDevicesByID(int customerID, int userID)
        {
            DataTable dtDevices = new DataTable();
            try
            {
                if (isLocalServer)
                {

                    string tableName = "Get_DevicesByID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) },
                                { "p_UserID", typeof(int) }
                            };



                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_CustomerID"] = customerID;
                    drrow["p_UserID"] = userID;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtDevices);
                    return dtDevices;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    return dataHelper.GetDevicesByID(customerID, userID);
                }
                return dtDevices;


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
                if (isLocalServer)
                {
                    string tableName = "Get_User";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) },
                                { "p_CustomerName", typeof(string) },
                                { "p_Email", typeof(string) },
                                { "p_Phone", typeof(string) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "FirstName", typeof(string) },
                                { "CompanyName", typeof(string) },
                                { "CustomerName", typeof(string) },
                                 { "UserName", typeof(string) },
                                { "Phone", typeof(string) },
                                { "Email", typeof(string) },
                                { "Address", typeof(string) },
                                { "UserID", typeof(int) },

                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_CustomerID"] = searchParams.CustomerID;
                    drrow["p_CustomerName"] = searchParams.CustomerName;
                    drrow["p_Email"] = searchParams.Email;
                    drrow["p_Phone"] = searchParams.Phone;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("DeviceUserAccess", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        CustomerDto cusobj = new CustomerDto();
                        cusobj.FirstName = Convert.ToString(dr["FirstName"]);
                        cusobj.CompanyName = Convert.ToString(dr["CompanyName"]);
                        cusobj.CustomerName = Convert.ToString(dr["CustomerName"]);
                        cusobj.UserName = Convert.ToString(dr["UserName"]);
                        cusobj.Phone = Convert.ToString(dr["Phone"]);
                        cusobj.Email = Convert.ToString(dr["Email"]);
                        cusobj.Address = Convert.ToString(dr["Address"]);
                        cusobj.UserID = Convert.ToInt32(dr["UserID"]);

                        retrievedCustomers.Add(cusobj);
                    }

                    return retrievedCustomers;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    var results = await apicallobj.SearchUser(searchParams);
                    retrievedCustomers = results.ToList();
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }

            return retrievedCustomers; // Return the List of customers
        }
        public List<UserDto> GetUsers(int customerID)
        {
            List<UserDto> userdtolist = new List<UserDto>();
            if (isLocalServer)
            {
                string tableName = "Get_UsersByCustomerID";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "UserID", typeof(int) },
                                { "FullName", typeof(string) }
                            };


                DataTable dtcus = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtcus.NewRow();
                drrow["p_CustomerID"] = customerID;
                dtcus.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("GetUsers", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtcus, ref dttagresponse);
                foreach (DataRow dr in dttagresponse.Rows)
                {
                    UserDto cusobj = new UserDto();
                    cusobj.UserID = dr["UserID"] != DBNull.Value ? Convert.ToInt16(dr["UserID"]) : 0; // Set a default value if needed
                    //cusobj.CustomerID = dr["CustomerID"] != DBNull.Value ? Convert.ToInt16(dr["CustomerID"]) : 0; // Default to empty string
                    cusobj.FullName = Convert.ToString(dr["FullName"]);
                    userdtolist.Add(cusobj);
                }

                return userdtolist;
            }
            else if (isRemoteServer || isHybridServer)
            {
                // Use SqlDataHelper for server database or API call
                ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                return apicallobj.GetUsers(customerID);
            }

            throw new InvalidOperationException("Invalid operation: Neither local nor server mode is set.");
        }

        public async Task<IEnumerable<CustomerDto>> GetLoginUserDetails(LoginUserDetails loginUser)
        {
            var retrievedCustomers = new List<CustomerDto>();

            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_LoginUserDetails";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) },
                                { "p_UserID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "FirstName", typeof(string) },
                                { "LastName", typeof(string) },
                                { "CompanyName", typeof(string) },
                                { "CustomerName", typeof(string) },
                                { "Phone", typeof(string) },
                                { "Email", typeof(string) },
                                { "Address", typeof(string) }
                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_CustomerID"] = loginUser.CustomerID;
                    drrow["p_UserID"] = loginUser.UserID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("GetLoginUserDetails", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        CustomerDto cusobj = new CustomerDto();
                        cusobj.FirstName = Convert.ToString(dr["FirstName"]);
                        cusobj.LastName = Convert.ToString(dr["LastName"]);
                        cusobj.CompanyName = Convert.ToString(dr["CompanyName"]);
                        cusobj.CustomerName = Convert.ToString(dr["CustomerName"]);
                        cusobj.Phone = Convert.ToString(dr["Phone"]);
                        cusobj.Email = Convert.ToString(dr["Email"]);
                        cusobj.Address = Convert.ToString(dr["Address"]);
                        retrievedCustomers.Add(cusobj);
                    }

                    return retrievedCustomers;


                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    var results = await apicallobj.GetLoginUserDetails(loginUser);
                    retrievedCustomers = results.ToList();
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }

            return retrievedCustomers; // Return the List of customers
        }

        public bool ValidateUserNameEmail(string UserName, string UserEmail)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_UserNameEmail";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserName", typeof(int) },
                                { "p_UserEmail", typeof(string) }
                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_UserName"] = UserName;
                    drrow["p_UserEmail"] = UserEmail;
                    dtFile.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    object result = objdataaccess.ExecuteScalar(dtFile);

                    if (result != null)
                    {
                        if (result is int intValue)
                        {
                            return Convert.ToInt32(result) > 0;
                        }
                    }
                    else
                    {
                        return false;
                    }
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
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
                if (isLocalServer)
                {
                    string tableName = "Save_UserPassword";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserName", typeof(int) },
                                { "p_Email", typeof(string) },
                                { "p_HashSalt", typeof(string) },
                                { "p_SaltGuid", typeof(string) }
                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_UserName"] = UserDetails.UserName;
                    drrow["p_Email"] = UserDetails.UserEmail;
                    drrow["p_HashSalt"] = UserDetails.HashSalt;
                    drrow["p_SaltGuid"] = UserDetails.SaltGuid;
                    dtFile.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int resultobj = objdataaccess.ExecuteNonQuery(dtFile);
                    return resultobj > 0;


                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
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
                if (isLocalServer)
                {
                    string SpName = "Get_AllCameraType";

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DictionaryEntryID", typeof(int) },
                                { "DictionaryEntryName", typeof(string) },
                                 { "DictionaryEntrySort", typeof(int) }
                            };


                    DataTable dttagresponse = ClsShared.CreateDataTable("DeviceFiles", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    DataTable dtdictionary = objdataaccess.ExecuteQuery(SpName, ref dttagresponse);
                    var DictionaryEntrys = new List<DictionaryEntry>();
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        DictionaryEntry entryobj = new DictionaryEntry();
                        entryobj.DictionaryEntryID = Convert.ToInt16(dr["DictionaryEntryID"]);
                        entryobj.DictionaryEntryName = Convert.ToString(dr["DictionaryEntryName"]);
                        entryobj.DictionaryEntrySort = Convert.ToInt16(dr["DictionaryEntrySort"]);
                        DictionaryEntrys.Add(entryobj);
                    }

                    return DictionaryEntrys;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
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
            List<ReserveGroup> objReserveGrouplist = new List<ReserveGroup>();
            if (isLocalServer)
            {
                string tableName = "Get_AllReserveGroup";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "ReserveGroupID", typeof(string) },
                                { "ReserveGroupName", typeof(string) }
                            };


                DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtFile.NewRow();
                drrow["p_CustomerID"] = CustomerID;
                dtFile.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("Get_AllReserveGroup", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                foreach (DataRow dr in dttagresponse.Rows)
                {
                    ReserveGroup cusobj = new ReserveGroup();
                    cusobj.ReserveGroupID = Convert.ToInt32(dr["ReserveGroupID"]);
                    cusobj.ReserveGroupName = Convert.ToString(dr["ReserveGroupName"]);
                    objReserveGrouplist.Add(cusobj);
                }

                return objReserveGrouplist;
            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                return dataHelper.Get_AllReserveGroup(CustomerID);
            }
            return new List<ReserveGroup>();
        }

        public bool SaveGroup(string GroupName, int GroupTypeID)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_Groups";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_GroupName", typeof(string) },
                                { "p_GroupTypeID", typeof(int) },
                                { "p_CustomerID", typeof(int) },
                                { "p_AddedByID", typeof(int) }
                            };
                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_GroupName"] = GroupName;
                    drrow["p_GroupTypeID"] = GroupTypeID;
                    drrow["p_CustomerID"] = UserSession.CustomerID;
                    drrow["p_AddedByID"] = UserSession.UserID;
                    dtFile.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtFile);
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    dataHelper.SaveGroup(GroupName, GroupTypeID);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        public VideoDetails GetVideoDetails(int FileID)
        {
            VideoDetails videoobj = new VideoDetails();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_VideoDetails";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_FileID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "FileID", typeof(int) },
                                { "TagID", typeof(int) },
                                { "FileName", typeof(string) } ,
                                { "FilePath", typeof(string) },
                                { "CustomField1", typeof(string) },
                                { "CustomField2", typeof(string) },
                                { "CustomField3", typeof(string) },
                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_FileID"] = FileID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("ReserveGroupResponse", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                    //foreach (DataRow dr in dttagresponse.Rows)
                    //{
                    //    videoobj.FileID = Convert.ToInt16(dr["FileID"]);
                    //    videoobj.TagID = Convert.ToInt16(dr["TagID"]);
                    //    videoobj.FileName = Convert.ToString(dr["FileName"]);
                    //    videoobj.FilePath = Convert.ToString(dr["FilePath"]);
                    //    videoobj.CustomField1 = Convert.ToString(dr["CustomField1"]);
                    //    videoobj.CustomField2 = Convert.ToString(dr["CustomField2"]);
                    //    videoobj.CustomField3 = Convert.ToString(dr["CustomField3"]);

                    //}

                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        videoobj.FileID = dr["FileID"] != DBNull.Value ? Convert.ToInt32(dr["FileID"]) : 0; // Set a default value if needed
                        videoobj.TagID = dr["TagID"] != DBNull.Value ? Convert.ToInt16(dr["TagID"]) : 0; // Set a default value if needed
                        videoobj.FileName = dr["FileName"] != DBNull.Value ? Convert.ToString(dr["FileName"]) : string.Empty; // Default to empty string
                        videoobj.FilePath = dr["FilePath"] != DBNull.Value ? Convert.ToString(dr["FilePath"]) : string.Empty; // Default to empty string
                        videoobj.CustomField1 = dr["CustomField1"] != DBNull.Value ? Convert.ToString(dr["CustomField1"]) : string.Empty; // Default to empty string
                        videoobj.CustomField2 = dr["CustomField2"] != DBNull.Value ? Convert.ToString(dr["CustomField2"]) : string.Empty; // Default to empty string
                        videoobj.CustomField3 = dr["CustomField3"] != DBNull.Value ? Convert.ToString(dr["CustomField3"]) : string.Empty; // Default to empty string
                    }

                    return videoobj;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    return dataHelper.GetVideoDetails(FileID);
                }
                return videoobj;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting video details.", ex);
            }

        }

        public List<Groups> GetGroupsByType(int GroupID, int CustomerID)
        {
            List<Groups> objgrplist = new List<Groups>();
            if (isLocalServer)
            {
                string tableName = "Get_GroupsByType";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_GroupTypeID", typeof(int) },
                                { "p_CustomerID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "GroupID", typeof(int) },
                                { "GroupName", typeof(string) },
                                { "Sort", typeof(string) }
                            };


                DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtFile.NewRow();
                drrow["p_GroupTypeID"] = GroupID;
                drrow["p_CustomerID"] = CustomerID;
                dtFile.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("GetLoginUserDetails", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                foreach (DataRow dr in dttagresponse.Rows)
                {
                    Groups grpobj = new Groups();
                    grpobj.GroupID = Convert.ToInt16(dr["GroupID"]);
                    grpobj.GroupName = Convert.ToString(dr["GroupName"]);
                    grpobj.Sort = Convert.ToInt16(dr["Sort"]);

                    objgrplist.Add(grpobj);
                }

                return objgrplist;
            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                return dataHelper.GetGroupsByType(GroupID, CustomerID);
            }
            return new List<Groups>();
        }

        public List<DeviceDetails> GetDevices(int customerID, int userID)
        {
            List<DeviceDetails> devlistobj = new List<DeviceDetails>();
            if (isLocalServer)
            {
                //string tableName = "Get_DevicesByCustomer";
                string tableName = "Get_DeviceListByUser";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) },
                                { "p_UserID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DeviceItemID", typeof(int) },
                                { "DeviceID", typeof(string) },
                                { "DeviceName", typeof(string) },
                                { "GroupID", typeof(int) }
                            };


                DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtFile.NewRow();
                drrow["p_CustomerID"] = customerID;
                drrow["p_UserID"] = userID;
                dtFile.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("GetLoginUserDetails", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                foreach (DataRow dr in dttagresponse.Rows)
                {
                    DeviceDetails devobj = new DeviceDetails();
                    devobj.DeviceItemID = Convert.ToInt16(dr["DeviceItemID"]);
                    devobj.DeviceID = Convert.ToString(dr["DeviceID"]);
                    devobj.DeviceName = Convert.ToString(dr["DeviceName"]);
                    devobj.GroupID = Convert.ToInt16(dr["GroupID"]);

                    devlistobj.Add(devobj);
                }

                return devlistobj;
            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                return dataHelper.GetDevices(customerID, userID);
            }
            return new List<DeviceDetails>();
        }
        public List<DeviceDetails> GetLiveDevices(int customerID, int userID)
        {
            List<DeviceDetails> devlistobj = new List<DeviceDetails>();
            if (isLocalServer)
            {
                //string tableName = "Get_DevicesByCustomer";
                string tableName = "get_livedevicelist";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) },
                                { "p_UserID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DeviceItemID", typeof(int) },
                                { "DeviceID", typeof(string) },
                                { "DeviceName", typeof(string) },
                                { "GroupID", typeof(int) }
                            };


                DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtFile.NewRow();
                drrow["p_CustomerID"] = customerID;
                drrow["p_UserID"] = userID;
                dtFile.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("GetLoginUserDetails", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                foreach (DataRow dr in dttagresponse.Rows)
                {
                    DeviceDetails devobj = new DeviceDetails();
                    devobj.DeviceItemID = Convert.ToInt16(dr["DeviceItemID"]);
                    devobj.DeviceID = Convert.ToString(dr["DeviceID"]);
                    devobj.DeviceName = Convert.ToString(dr["DeviceName"]);
                    devobj.GroupID = Convert.ToInt16(dr["GroupID"]);

                    devlistobj.Add(devobj);
                }

                return devlistobj;
            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                return dataHelper.GetLiveDevices(customerID, userID);
            }
            return new List<DeviceDetails>();
        }
        // Overload kept for existing callers that don't need the Active flag.
        public DeviceItemInfo GetDeviceItemInfo(int deviceItemID) => GetDeviceItemInfo(deviceItemID, out _);

        /// <summary>
        /// isActive is surfaced via an out-parameter (rather than on DeviceItemInfo itself)
        /// because DeviceItemInfo is defined in AegentDataLibrary and doesn't carry an
        /// IsActive property. Defaults to true if the underlying "Get_DeviceDetailsByID"
        /// proc doesn't return an IsActive column (older DB deployments) or the row is null.
        /// </summary>
        public DeviceItemInfo GetDeviceItemInfo(int deviceItemID, out bool isActive)
        {
            isActive = true;
            DeviceItemInfo deviceItemInfo = new DeviceItemInfo();
            if (isLocalServer)
            {
                string tableName = "Get_DeviceDetailsByID";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_DeviceItemID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DeviceItemID", typeof(int) },
                                { "DeviceID", typeof(string) },
                                { "DeviceGroupID", typeof(int) },
                                { "DeviceTypeID", typeof(int) },
                                { "DisplayDeviceID", typeof(string) },
                                { "DeviceName", typeof(string) },
                                { "SerialNumber", typeof(string) },
                                { "IsPortable", typeof(bool) },
                                { "VideoFolder", typeof(string) },
                                { "InternalID", typeof(string) },
                                { "IsLiveFeed", typeof(bool) },
                                { "RootFolder", typeof(string) },
                                { "DeviceFolder", typeof(string) },
                                { "LiveDetails", typeof(string) },
                                { "IsVehicleDevice", typeof(bool) },
                                { "VehicleTypeID", typeof(int) },
                                { "VideoScanFolder", typeof(string) },
                                   { "Server", typeof(string) },
                                   { "IsActive", typeof(bool) }

                            };


                DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtFile.NewRow();
                drrow["p_DeviceItemID"] = deviceItemID;
                dtFile.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("GetDeviceItemInfo", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                foreach (DataRow dr in dttagresponse.Rows)
                {

                    deviceItemInfo.DeviceItemID = Convert.ToInt16(dr["DeviceItemID"]);
                    deviceItemInfo.DeviceID = Convert.ToString(dr["DeviceID"]);
                    deviceItemInfo.DeviceGroupID = Convert.ToInt16(dr["DeviceGroupID"]);
                    deviceItemInfo.DeviceTypeID = Convert.ToInt16(dr["DeviceTypeID"]);
                    deviceItemInfo.DisplayDeviceID = Convert.ToString(dr["DisplayDeviceID"]);
                    deviceItemInfo.DeviceName = Convert.ToString(dr["DeviceName"]);
                    deviceItemInfo.SerialNumber = Convert.ToString(dr["SerialNumber"]);
                    deviceItemInfo.IsPortable = Convert.ToBoolean(dr["IsPortable"]);
                    deviceItemInfo.InternalID = Convert.ToString(dr["InternalID"]);
                    deviceItemInfo.IsLiveFeed = Convert.ToBoolean(dr["IsLiveFeed"]);
                    deviceItemInfo.RootFolder = Convert.ToString(dr["RootFolder"]);
                    deviceItemInfo.DeviceFolder = Convert.ToString(dr["DeviceFolder"]);
                    deviceItemInfo.LiveDetails = Convert.ToString(dr["LiveDetails"]);
                    deviceItemInfo.VideoFolder = Convert.ToString(dr["VideoFolder"]);
                    deviceItemInfo.IsVehicleDevice = dr["IsVehicleDevice"] != DBNull.Value && !string.IsNullOrEmpty(dr["IsVehicleDevice"].ToString())
      ? Convert.ToBoolean(dr["IsVehicleDevice"])
      : false;

                    deviceItemInfo.VehicleTypeID =
                        dr["VehicleTypeID"] != DBNull.Value && !string.IsNullOrEmpty(dr["VehicleTypeID"].ToString())
                            ? Convert.ToInt16(dr["VehicleTypeID"])
                            : 0;

                    deviceItemInfo.VideoScanFolder =
                        dr["VideoScanFolder"] != DBNull.Value
                            ? Convert.ToString(dr["VideoScanFolder"])
                            : string.Empty;
                    deviceItemInfo.fcol01 = Convert.ToString(dr["Server"]);

                    // Guarded separately: older "Get_DeviceDetailsByID" deployments may not
                    // return this column yet. Falls back to the isActive=true default set above.
                    try
                    {
                        if (dttagresponse.Columns.Contains("IsActive") && dr["IsActive"] != DBNull.Value)
                            isActive = Convert.ToBoolean(dr["IsActive"]);
                    }
                    catch (Exception ex) { LogError("GetDeviceItemInfo IsActive read: " + ex.Message); }
                }

                return deviceItemInfo;
            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                return dataHelper.GetDeviceItemInfo(deviceItemID);
            }
            return null;
        }
        public DataTable Get_DeviceReserveDetails(int GroupID, string DeviceItemIDs, int UserID)
        {
            DataTable dtDevices = new DataTable();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_DeviceReserveDetails";
                    var columnDefinitions = new Dictionary<string, Type>
                     {
                         { "p_GroupID", typeof(int) },
                         { "p_deviceitemids", typeof(string) },
                         { "p_UserID", typeof(int) }
                     };

                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_GroupID"] = GroupID;
                    drrow["p_deviceitemids"] = DeviceItemIDs;
                    drrow["p_UserID"] = UserID;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtDevices);
                    return dtDevices;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable dataTable = apicallobj.Get_DeviceReserveDetails(GroupID, DeviceItemIDs, UserID);
                    return dataTable;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting file reserve details.", ex);
            }
        }
        public ReserveGroupResponse Get_ReserveGroupByID(int ReserveGroupID, int customerID)
        {
            ReserveGroupResponse objres = new ReserveGroupResponse();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_ReserveGroupByID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_ReserveGroupID", typeof(int) },
                                { "p_CustomerID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "ReserveGroupID", typeof(int) },
                                { "ReserveGroupName", typeof(string) },
                                { "UserID", typeof(int) } ,
                                { "Reason", typeof(string) },
                                { "ReferenceNo", typeof(string) },
                                { "Category", typeof(int) },
                                { "Location", typeof(string) },
                                { "CustomField1", typeof(string) },
                                { "CustomField2", typeof(string) },
                                { "CustomField3", typeof(string) }
                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_ReserveGroupID"] = ReserveGroupID;
                    drrow["p_CustomerID"] = customerID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("ReserveGroupResponse", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        objres.ReserveGroupID = Convert.ToInt16(dr["ReserveGroupID"]);
                        objres.ReserveGroupName = Convert.ToString(dr["ReserveGroupName"]);
                        objres.UserID = Convert.ToInt16(dr["UserID"]);
                        objres.Reason = Convert.ToString(dr["Reason"]);
                        objres.ReferenceNo = Convert.ToString(dr["ReferenceNo"]);
                        objres.Category = Convert.ToInt16(dr["Category"]);
                        objres.Location = Convert.ToString(dr["Location"]);
                        objres.CustomField1 = Convert.ToString(dr["CustomField1"]);
                        objres.CustomField2 = Convert.ToString(dr["CustomField2"]);
                        objres.CustomField3 = Convert.ToString(dr["CustomField3"]);
                        objres.CustomerID = Convert.ToInt16(dr["CustomerID"]);
                    }

                    return objres;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.Get_ReserveGroupByID(ReserveGroupID, customerID);

                }

            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting file reserve details.", ex);
            }
            return objres;
        }
        public ReserveGroupResponse Get_ReserveGroupByFileID(int FileID)
        {
            ReserveGroupResponse objres = new ReserveGroupResponse();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_ReserveGroupByFileID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_FileID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "ReserveGroupID", typeof(int) },
                                { "ReserveGroupName", typeof(string) },
                                { "UserID", typeof(int) } ,
                                { "Reason", typeof(string) },
                                { "ReferenceNo", typeof(string) },
                                { "Category", typeof(int) },
                                { "Location", typeof(string) },
                                { "CustomField1", typeof(string) },
                                { "CustomField2", typeof(string) },
                                { "CustomField3", typeof(string) },
                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_FileID"] = FileID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("ReserveGroupResponse", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        objres.ReserveGroupID = Convert.ToInt16(dr["ReserveGroupID"]);
                        objres.ReserveGroupName = Convert.ToString(dr["ReserveGroupName"]);
                        objres.UserID = Convert.ToInt16(dr["UserID"]);
                        objres.Reason = Convert.ToString(dr["Reason"]);
                        objres.ReferenceNo = Convert.ToString(dr["ReferenceNo"]);
                        objres.UserID = Convert.ToInt16(dr["UserID"]);
                        objres.Category = Convert.ToInt16(dr["Category"]);
                        objres.Location = Convert.ToString(dr["Location"]);
                        objres.CustomField1 = Convert.ToString(dr["CustomField1"]);
                        objres.CustomField2 = Convert.ToString(dr["CustomField2"]);
                        objres.CustomField3 = Convert.ToString(dr["CustomField3"]);
                        //objres.CustomerID = Convert.ToInt16(dr["CustomerID"]);
                    }

                    return objres;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    objres = dataHelper.Get_ReserveGroupByFileID(FileID);
                    return objres;
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting video details.", ex);
            }
            return objres;
        }

        public bool SaveReserveDocument(ReserveGroupDoc docParams)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_ReserveGroupDocs";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_DocPath", typeof(string) },
                                { "p_DocName", typeof(string) },
                                { "p_DocDescription", typeof(string) },
                                { "p_ReserveGroupID", typeof(int) },
                                { "p_DocTypeID", typeof(int) },
                                { "p_AddedByID", typeof(int) }

                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_DocPath"] = docParams.DocPath;
                    drrow["p_DocName"] = docParams.DocName;
                    drrow["p_DocDescription"] = docParams.DocDescription;
                    drrow["p_ReserveGroupID"] = docParams.ReserveGroupID;
                    drrow["p_DocTypeID"] = docParams.DocTypeID;
                    drrow["p_AddedByID"] = UserSession.UserID;
                    dtFile.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtFile);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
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
                if (isLocalServer)
                {
                    string tableName = "Get_ReserveDocsByGroupID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_ReserveGroupID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DocID", typeof(int) },
                                { "DocPath", typeof(string) },
                                { "DocName", typeof(string) },
                                { "DocDescription", typeof(string) },
                                { "ReserveGroupID", typeof(int) },
                                { "CreateDate", typeof(DateTime) },
                                { "DocType", typeof(string) },
                                { "AddedBy", typeof(string)}
                            };

                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_ReserveGroupID"] = ReserveGroupID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("GetDocumentDetails", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        ReserveGroupDoc objDoc = new ReserveGroupDoc();
                        objDoc.DocID = Convert.ToInt32(dr["DocID"]);
                        objDoc.DocPath = Convert.ToString(dr["DocPath"]);
                        objDoc.DocName = Convert.ToString(dr["DocName"]);
                        objDoc.DocDescription = Convert.ToString(dr["DocDescription"]);
                        objDoc.ReserveGroupID = Convert.ToInt16(dr["ReserveGroupID"]);
                        objDoc.CreateDate = Convert.ToDateTime(dr["CreateDate"]);
                        objDoc.DocType = Convert.ToString(dr["DocType"]);
                        objDoc.AddedBy = Convert.ToString(dr["AddedBy"]);
                        docList.Add(objDoc);
                    }

                    return docList;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    var results = await apicallobj.Get_ReserveDocsByGroupID(ReserveGroupID);
                    return results;
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }

        }
        public bool SaveReserveNotes(ReserveGroupNotes notesDetails)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_ReserveGroupNotes";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) },
                                { "p_ReserveGroupID", typeof(int) },
                                { "p_Notes", typeof(string) },
                                { "p_NotesDate", typeof(DateTime) },
                                { "p_NoteTypeid", typeof(int) },

                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_UserID"] = notesDetails.UserID;
                    drrow["p_ReserveGroupID"] = notesDetails.ReserveGroupID;
                    drrow["p_Notes"] = notesDetails.Notes;
                    drrow["p_NotesDate"] = DateTime.Now;
                    drrow["p_NoteTypeid"] = notesDetails.NoteTypeID;
                    dtFile.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtFile);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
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
            var notesMasterlist = new List<ReserveGroupNotes>();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_NotesByReserveGroupID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_ReserveGroupID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "NotesID", typeof(int) },
                                { "ReserveGroupID", typeof(string) },
                                { "Notes", typeof(string) },
                                { "NotesDate", typeof(string) },
                                { "NoteType", typeof(string)},
                                { "AddedBy", typeof(string)}
                            };

                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_ReserveGroupID"] = ReserveGroupID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("GetNotesByReserveGroupID", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        ReserveGroupNotes notesobj = new ReserveGroupNotes();
                        notesobj.NotesID = Convert.ToInt32(dr["NotesID"]);
                        notesobj.ReserveGroupID = Convert.ToInt16(dr["ReserveGroupID"]);
                        notesobj.Notes = Convert.ToString(dr["Notes"]);
                        notesobj.NotesDate = Convert.ToDateTime(dr["NotesDate"]);
                        notesobj.NoteType = Convert.ToString(dr["NoteType"]);
                        notesobj.AddedBy = Convert.ToString(dr["AddedBy"]);
                        notesMasterlist.Add(notesobj);
                    }

                    return notesMasterlist;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    var results = await apicallobj.GetNotesByReserveGroupID(ReserveGroupID);
                    return results;
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }

            }
            catch (Exception ex)
            {
                throw ex;
            }

        }
        public IEnumerable<DictionaryEntry> GetAllProtocolTypes()
        {

            try
            {
                if (isLocalServer)
                {
                    string SpName = "Get_AllProtocolType";

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DictionaryEntryID", typeof(int) },
                                { "DictionaryEntryName", typeof(string) },
                                 { "DictionaryEntrySort", typeof(int) }
                            };


                    DataTable dttagresponse = ClsShared.CreateDataTable("DeviceFiles", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    DataTable dtdictionary = objdataaccess.ExecuteQuery(SpName, ref dttagresponse);
                    var DictionaryEntrys = new List<DictionaryEntry>();
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        DictionaryEntry entryobj = new DictionaryEntry();
                        entryobj.DictionaryEntryID = Convert.ToInt16(dr["DictionaryEntryID"]);
                        entryobj.DictionaryEntryName = Convert.ToString(dr["DictionaryEntryName"]);
                        entryobj.DictionaryEntrySort = Convert.ToInt16(dr["DictionaryEntrySort"]);
                        DictionaryEntrys.Add(entryobj);
                    }

                    return DictionaryEntrys;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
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
                if (isLocalServer)
                {
                    string tableName = "Save_CustomerModule";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_ModuleName", typeof(string) },
                                { "p_CustomerID", typeof(int) }
                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_ModuleName"] = details.ModuleName;
                    drrow["p_CustomerID"] = details.CustomerID;
                    dtFile.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtFile);

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    apicallobj.SaveModuleFields(details);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while inserting file reserve details.", ex);
            }
        }
        public ModuleFields GetModuleByCustomerID(int customerID)
        {
            ModuleFields objmod = new ModuleFields();
            if (isLocalServer)
            {
                string tableName = "Get_ModuleByCustomerID";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "ModuleID", typeof(int) },
                                { "ModuleName", typeof(string) },
                                { "CustomerID", typeof(int) } ,
                                { "CreateDate", typeof(DateTime) },
                                { "LastUpdate", typeof(DateTime) }
                            };


                DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtFile.NewRow();
                drrow["p_CustomerID"] = customerID;
                dtFile.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("ModuleByCustomerID", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);
                foreach (DataRow dr in dttagresponse.Rows)
                {
                    objmod.ModuleID = Convert.ToInt16(dr["ModuleID"]);
                    objmod.ModuleName = Convert.ToString(dr["ModuleName"]);
                    objmod.CustomerID = Convert.ToInt16(dr["CustomerID"]);
                    objmod.CreateDate = Convert.ToDateTime(dr["CreateDate"]);
                    objmod.LastUpdate = Convert.ToDateTime(dr["LastUpdate"]);

                }

                return objmod;
            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                return dataHelper.GetModuleByCustomerID(customerID);
            }
            return null;
        }

        public bool SaveCustomerSettings(CustomerSettingsKey keyDetails)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_CustomerSettings";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) },
                                { "p_CustomerKey", typeof(string) },
                                { "p_CustomerKeyData", typeof(string) },
                                { "p_CustomerLanguage", typeof(int)},
                                { "p_Data1", typeof(string) },
                                { "p_Data2", typeof(string) },
                                { "p_Data3", typeof(string) },
                                { "p_Data4", typeof(string) },
                                { "p_Data5", typeof(string) }
                            };

                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdevicefiles.NewRow();
                    row["p_CustomerID"] = keyDetails.CustomerID;
                    row["p_CustomerKey"] = keyDetails.CustomerKey;
                    row["p_CustomerKeyData"] = keyDetails.CustomerKeyData;
                    row["p_CustomerLanguage"] = keyDetails.CustomerLanguage;
                    row["p_Data1"] = keyDetails.Data1;
                    row["p_Data2"] = keyDetails.Data2;
                    row["p_Data3"] = keyDetails.Data3;
                    row["p_Data4"] = keyDetails.Data4;
                    row["p_Data5"] = keyDetails.Data5;

                    // Add the DataRow to the DataTable
                    dtdevicefiles.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int result = objdataaccess.ExecuteNonQuery(dtdevicefiles);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    dataHelper.SaveCustomerSettings(keyDetails);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while updating the settings.", ex);
            }
        }

        public DataTable Get_CaptionsByCustomerID(int CustomerID, int CaptionLanguage)
        {
            DataTable dtCaptionData = new DataTable();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_CaptionsByCustomerID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) },
                                { "p_Language", typeof(int) }
                            };

                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_CustomerID"] = CustomerID;
                    drrow["p_Language"] = CaptionLanguage;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtCaptionData);
                    return dtCaptionData;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable dataTable = apicallobj.Get_CaptionsByCustomerID(CustomerID, CaptionLanguage);
                    return dataTable;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting file reserve details.", ex);
            }
        }
        public DataTable SearchGroupListByFileID(int FileID, int CustomerID)
        {
            DataTable dtGroup = new DataTable();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_GroupListByFileID";
                    var columnDefinitions = new Dictionary<string, Type>
                      {
                          { "p_FileID", typeof(int) },
                          { "p_CustomerID", typeof(int) }
                      };

                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_FileID"] = FileID;
                    drrow["p_CustomerID"] = CustomerID;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtGroup);
                    return dtGroup;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable dataTable = apicallobj.SearchGroupListByFileID(FileID, CustomerID);
                    return dataTable;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting file reserve details.", ex);
            }
        }

        public DataTable ValidateDeviceUserLimit(int CustomerID)
        {
            DataTable dtCustomerData = new DataTable();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_DeviceUserLimit";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) }
                            };



                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_CustomerID"] = CustomerID;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtCustomerData);
                    return dtCustomerData;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.ValidateDeviceUserLimit(CustomerID);
                }


            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving customer key data.", ex);
            }
            return dtCustomerData;
        }

        public DataTable Get_CaptionsByCustomerKey(string CustomerKey, string Language)
        {
            DataTable dtCaptionData = new DataTable();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "get_captionsbycustomerkey";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_customerkey", typeof(string) },
                                { "p_language", typeof(string) }
                            };

                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_customerkey"] = CustomerKey;
                    drrow["p_language"] = Language;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtCaptionData);
                    return dtCaptionData;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable dataTable = apicallobj.Get_CaptionsByCustomerKey(CustomerKey, Language);
                    return dataTable;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting the caption details :" + ex.Message, ex);
            }
        }

        public int ValidateDeviceDetails(string deviceid, string displaydeviceid, string devicename, int CustomerID)
        {
            try
            {
                if (isLocalServer)
                {
                    try
                    {
                        string tableName = "Get_ValidateDeviceDetails";
                        var columnDefinitions = new Dictionary<string, Type>
                      {
                          { "p_DeviceID", typeof(string) },
                          { "p_DisplayDeviceID", typeof(string) },
                          { "p_DeviceName", typeof(string) },
                          { "p_CustomerID", typeof(int) },
                      };

                        DataTable dtuser = ClsShared.CreateDataTable(tableName, columnDefinitions);
                        DataRow drrow = dtuser.NewRow();
                        drrow["p_DeviceID"] = deviceid;
                        drrow["p_DisplayDeviceID"] = displaydeviceid;
                        drrow["p_DeviceName"] = devicename;
                        drrow["p_CustomerID"] = CustomerID;
                        dtuser.Rows.Add(drrow);
                        DataAccess objcls = new DataAccess();
                        IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                        object result = obj.ExecuteScalar(dtuser);
                        if (result != null)
                        {
                            if (result is int intValue)
                            {
                                return (int)result;
                            }
                        }


                    }
                    catch (Exception ex)
                    {
                        // Handle or log the exception as needed
                        throw new Exception("Error executing stored procedure: " + ex.Message, ex);
                    }
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.ValidateDeviceDetails(deviceid, displaydeviceid, devicename, CustomerID);
                }
            }
            catch (Exception)
            {

                throw;
            }
            return -1;
        }

        public IEnumerable<DictionaryEntry> GetLanguageType()
        {
            try
            {
                if (isLocalServer)
                {
                    string SpName = "get_languagetype";

                    var columnresultDefinitions = new Dictionary<string, Type>
                      {
                          { "DictionaryEntryID", typeof(int) },
                          { "DictionaryEntryName", typeof(string) },
                           { "DictionaryEntrySort", typeof(int) }
                      };


                    DataTable dttagresponse = ClsShared.CreateDataTable("DeviceFiles", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    DataTable dtdictionary = objdataaccess.ExecuteQuery(SpName, ref dttagresponse);
                    var DictionaryEntrys = new List<DictionaryEntry>();
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        DictionaryEntry entryobj = new DictionaryEntry();
                        entryobj.DictionaryEntryID = Convert.ToInt16(dr["DictionaryEntryID"]);
                        entryobj.DictionaryEntryName = Convert.ToString(dr["DictionaryEntryName"]);
                        entryobj.DictionaryEntrySort = Convert.ToInt16(dr["DictionaryEntrySort"]);
                        DictionaryEntrys.Add(entryobj);
                    }

                    return DictionaryEntrys;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    var dictionaryEntries = dataHelper.GetLanguageType(); // Calling the API method for server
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
        public bool UpdateCustomerSettings(int customerID, int languageType)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Update_customersettings";
                    var columnDefinitions = new Dictionary<string, Type>
                      {
                          { "p_CustomerID", typeof(int) },
                          { "p_LanguageType", typeof(int) }
                      };

                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdevicefiles.NewRow();
                    row["p_CustomerID"] = customerID;
                    row["p_LanguageType"] = languageType;

                    // Add the DataRow to the DataTable
                    dtdevicefiles.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int result = objdataaccess.ExecuteNonQuery(dtdevicefiles);
                    return result != 0;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    //ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    //dataHelper.SaveCustomerSettings(keyDetails);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while updating video details.", ex);
            }
        }

        public UserDetails GetUserDetails(int userID)
        {
            UserDetails userObj = new UserDetails();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_UserDetailsByID";
                    var columnDefinitions = new Dictionary<string, Type>
                      {
                          { "p_userID", typeof(int) }
                      };

                    var columnresultDefinitions = new Dictionary<string, Type>
                      {
                          { "CustomerID", typeof(int) },
                          { "FirstName", typeof(string) },
                          { "LastName", typeof(string) } ,
                          { "Username", typeof(string) },
                          { "JobTitle", typeof(string) },
                          { "Email", typeof(string) },
                          { "Phone", typeof(string) },
                          { "StreetAddress", typeof(string) } ,
                          { "City", typeof(string) },
                          { "State", typeof(string) },
                          { "Zip", typeof(string) },
                          { "InternalNumber", typeof(string) },
                          { "HashSalt", typeof(string) } ,
                          { "UserType", typeof(string) },
                          { "CreateDate", typeof(string) },
                          { "LastUpdate", typeof(string) },
                          { "IsActive", typeof(string) },
                          { "SaltGuid", typeof(Guid) },
                      };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_userID"] = userID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("UserResponse", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);

                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        userObj.CustomerID = dr["CustomerID"] != DBNull.Value ? Convert.ToInt32(dr["CustomerID"]) : 0; // Set a default value if needed
                        userObj.FirstName = dr["FirstName"] != DBNull.Value ? Convert.ToString(dr["FirstName"]) : string.Empty; // Default to empty string
                        userObj.LastName = dr["LastName"] != DBNull.Value ? Convert.ToString(dr["LastName"]) : string.Empty; // Default to empty string
                        userObj.Username = dr["Username"] != DBNull.Value ? Convert.ToString(dr["Username"]) : string.Empty; // Default to empty string
                        userObj.JobTitle = dr["JobTitle"] != DBNull.Value ? Convert.ToString(dr["JobTitle"]) : string.Empty; // Default to empty string
                        userObj.Email = dr["Email"] != DBNull.Value ? Convert.ToString(dr["Email"]) : string.Empty; // Default to empty string
                        userObj.Phone = dr["Phone"] != DBNull.Value ? Convert.ToString(dr["Phone"]) : string.Empty; // Default to empty string
                        userObj.StreetAddress = dr["StreetAddress"] != DBNull.Value ? Convert.ToString(dr["StreetAddress"]) : string.Empty; // Default to empty string
                        userObj.City = dr["City"] != DBNull.Value ? Convert.ToString(dr["City"]) : string.Empty; // Default to empty string
                        userObj.State = dr["State"] != DBNull.Value ? Convert.ToString(dr["State"]) : string.Empty; // Default to empty string
                        userObj.Zip = dr["Zip"] != DBNull.Value ? Convert.ToString(dr["Zip"]) : string.Empty; // Default to empty string
                        userObj.InternalNumber = dr["InternalNumber"] != DBNull.Value ? Convert.ToString(dr["InternalNumber"]) : string.Empty; // Default to empty string
                        userObj.HashSalt = dr["HashSalt"] != DBNull.Value ? Convert.ToString(dr["HashSalt"]) : string.Empty; // Default to empty string
                        userObj.UserType = dr["UserType"] != DBNull.Value ? Convert.ToInt32(dr["UserType"]) : 0; // Default to empty string
                        userObj.IsActive = dr["IsActive"] != DBNull.Value ? Convert.ToBoolean(dr["IsActive"]) : false; // Default to empty string
                        userObj.SaltGuid = dr["SaltGuid"] != DBNull.Value ? (Guid)dr["SaltGuid"] : Guid.Empty;

                    }

                    return userObj;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    return dataHelper.GetUserDetails(userID);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting video details.", ex);
            }

            return userObj;
        }

        public bool UpdateUserDetails(UpdateUserDetail userDetails)
        {
            try
            {
                if (isLocalServer)
                {
                    SecurityFactory _securityFactory = new SecurityFactory();
                    // string password = userDetails.Password;
                    if (userDetails.IsPassword)
                    {
                        Guid saltGuid = Guid.NewGuid();
                        string hashSalt = _securityFactory.Hash(userDetails.Password + saltGuid.ToString());
                        userDetails.HashSalt = hashSalt;
                        userDetails.SaltGuid = saltGuid.ToString();
                    }


                    DataTable dtCustomer = ClsCustomer.UpdateUser(userDetails);
                    DataAccess objcls = new DataAccess();
                    IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int result = obj.ExecuteNonQuery(dtCustomer);
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    apicallobj.UpdateUserDetails(userDetails);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
                //throw;
            }
        }
        // ── Supervisor assignment ───────────────────────────────────────────────
        // NOTE: UserDetails / UpdateUserDetail (AegentDataLibrary.DataModels) are
        // compiled types with no source in this repo, so SupervisorUserID is not
        // a field on those DTOs. These three methods call the new Postgres
        // functions directly (get_usersupervisor / save_usersupervisor /
        // get_useridbyusername — see migration_supervisor_user_access.sql),
        // using the same "DataTable named after the function" convention as
        // CheckIfUsernameExists/GetUsers above, rather than extending the DTOs.

        public int? GetUserSupervisor(int userID)
        {
            if (isLocalServer)
            {
                string tableName = "Get_UserSupervisor";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) }
                            };

                DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtreq.NewRow();
                drrow["p_UserID"] = userID;
                dtreq.Rows.Add(drrow);

                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                object result = objdataaccess.ExecuteScalar(dtreq);

                if (result == null || result == DBNull.Value) return null;
                return Convert.ToInt32(result);
            }
            else if (isRemoteServer || isHybridServer)
            {
                // Supervisor lookup is not yet exposed by the remote/hybrid API server.
                // Add a corresponding endpoint there before enabling this for those modes.
                LogError("GetUserSupervisor: not supported in remote/hybrid mode yet.");
                return null;
            }

            return null;
        }

        public bool UpdateUserSupervisor(int userID, int? supervisorUserID)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_UserSupervisor";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) },
                                { "p_SupervisorUserID", typeof(int) }
                            };

                    DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtreq.NewRow();
                    drrow["p_UserID"] = userID;
                    drrow["p_SupervisorUserID"] = supervisorUserID.HasValue ? (object)supervisorUserID.Value : DBNull.Value;
                    dtreq.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtreq);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    // Supervisor save is not yet exposed by the remote/hybrid API server.
                    LogError("UpdateUserSupervisor: not supported in remote/hybrid mode yet.");
                    return false;
                }

                return false;
            }
            catch (Exception ex)
            {
                LogError("Error occurred while updating user supervisor: " + ex.Message);
                return false;
            }
        }

        // Resolves a newly-registered user's UserID from their (unique) username.
        // Needed because InsertCustomerData only returns bool, not the new UserID,
        // so the Supervisor picked during Create User can be saved right after.
        public int? GetUserIDByUsername(string username)
        {
            if (isLocalServer)
            {
                string tableName = "Get_UserIDByUsername";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_Username", typeof(string) }
                            };

                DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtreq.NewRow();
                drrow["p_Username"] = username;
                dtreq.Rows.Add(drrow);

                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                object result = objdataaccess.ExecuteScalar(dtreq);

                if (result == null || result == DBNull.Value) return null;
                return Convert.ToInt32(result);
            }
            else if (isRemoteServer || isHybridServer)
            {
                LogError("GetUserIDByUsername: not supported in remote/hybrid mode yet.");
                return null;
            }

            return null;
        }

        // ── Roles & module permissions (Manage Roles) ───────────────────────────
        // module / roletype / roletype_module_permission / user_role_assignment
        // are new tables (see migration_roles_and_permissions.sql), so — same as
        // the Supervisor methods above — these call the new Postgres functions
        // directly rather than going through AegentDataLibrary's DTOs.

        public List<ModuleItem> GetModules()
        {
            var result = new List<ModuleItem>();
            if (isLocalServer)
            {
                string tableName = "Get_Modules";
                var columnDefinitions = new Dictionary<string, Type>();

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "ModuleID", typeof(int) },
                                { "ModuleName", typeof(string) },
                                { "ModuleKey", typeof(string) },
                                { "SortOrder", typeof(int) },
                                { "IsActive", typeof(bool) }
                            };

                DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtreq.NewRow();
                dtreq.Rows.Add(drrow);

                DataTable dtresp = ClsShared.CreateDataTable("ModuleList", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtreq, ref dtresp);

                foreach (DataRow dr in dtresp.Rows)
                {
                    result.Add(new ModuleItem
                    {
                        ModuleID   = dr["ModuleID"]   != DBNull.Value ? Convert.ToInt32(dr["ModuleID"])   : 0,
                        ModuleName = dr["ModuleName"] != DBNull.Value ? Convert.ToString(dr["ModuleName"]) : string.Empty,
                        ModuleKey  = dr["ModuleKey"]  != DBNull.Value ? Convert.ToString(dr["ModuleKey"])  : string.Empty,
                        SortOrder  = dr["SortOrder"]  != DBNull.Value ? Convert.ToInt32(dr["SortOrder"])  : 0,
                        IsActive   = dr["IsActive"]   != DBNull.Value && Convert.ToBoolean(dr["IsActive"])
                    });
                }
            }
            else if (isRemoteServer || isHybridServer)
            {
                LogError("GetModules: not supported in remote/hybrid mode yet.");
            }

            return result;
        }

        public int? SaveModule(int? moduleId, string moduleName, string moduleKey, int sortOrder, bool isActive)
        {
            if (isLocalServer)
            {
                string tableName = "Save_Module";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_ModuleID", typeof(int) },
                                { "p_ModuleName", typeof(string) },
                                { "p_ModuleKey", typeof(string) },
                                { "p_SortOrder", typeof(int) },
                                { "p_IsActive", typeof(bool) }
                            };

                DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtreq.NewRow();
                drrow["p_ModuleID"]   = moduleId.HasValue ? (object)moduleId.Value : DBNull.Value;
                drrow["p_ModuleName"] = moduleName ?? string.Empty;
                drrow["p_ModuleKey"]  = moduleKey ?? string.Empty;
                drrow["p_SortOrder"]  = sortOrder;
                drrow["p_IsActive"]   = isActive;
                dtreq.Rows.Add(drrow);

                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                object result = objdataaccess.ExecuteScalar(dtreq);

                if (result == null || result == DBNull.Value) return null;
                return Convert.ToInt32(result);
            }
            else if (isRemoteServer || isHybridServer)
            {
                LogError("SaveModule: not supported in remote/hybrid mode yet.");
            }

            return null;
        }

        public List<ComboItem> GetRoleTypes(int customerId)
        {
            var result = new List<ComboItem>();
            if (isLocalServer)
            {
                string tableName = "Get_RoleTypes";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "RoleTypeID", typeof(int) },
                                { "RoleTypeName", typeof(string) },
                                { "IsActive", typeof(bool) }
                            };

                DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtreq.NewRow();
                drrow["p_CustomerID"] = customerId;
                dtreq.Rows.Add(drrow);

                DataTable dtresp = ClsShared.CreateDataTable("RoleTypeList", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtreq, ref dtresp);

                foreach (DataRow dr in dtresp.Rows)
                {
                    result.Add(new ComboItem
                    {
                        Id   = dr["RoleTypeID"] != DBNull.Value ? Convert.ToInt32(dr["RoleTypeID"]) : 0,
                        Name = dr["RoleTypeName"] != DBNull.Value ? Convert.ToString(dr["RoleTypeName"]) : string.Empty
                    });
                }
            }
            else if (isRemoteServer || isHybridServer)
            {
                LogError("GetRoleTypes: not supported in remote/hybrid mode yet.");
            }

            return result;
        }

        public int? SaveRoleType(int? roleTypeId, int customerId, string roleTypeName, bool isActive)
        {
            if (isLocalServer)
            {
                string tableName = "Save_RoleType";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_RoleTypeID", typeof(int) },
                                { "p_CustomerID", typeof(int) },
                                { "p_RoleTypeName", typeof(string) },
                                { "p_IsActive", typeof(bool) }
                            };

                DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtreq.NewRow();
                drrow["p_RoleTypeID"]   = roleTypeId.HasValue ? (object)roleTypeId.Value : DBNull.Value;
                drrow["p_CustomerID"]   = customerId;
                drrow["p_RoleTypeName"] = roleTypeName ?? string.Empty;
                drrow["p_IsActive"]     = isActive;
                dtreq.Rows.Add(drrow);

                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                object result = objdataaccess.ExecuteScalar(dtreq);

                if (result == null || result == DBNull.Value) return null;
                return Convert.ToInt32(result);
            }
            else if (isRemoteServer || isHybridServer)
            {
                LogError("SaveRoleType: not supported in remote/hybrid mode yet.");
            }

            return null;
        }

        public List<ModulePermissionRow> GetRoleTypePermissions(int roleTypeId)
        {
            var result = new List<ModulePermissionRow>();
            if (isLocalServer)
            {
                string tableName = "Get_RoleTypePermissions";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_RoleTypeID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "ModuleID", typeof(int) },
                                { "ModuleKey", typeof(string) },
                                { "ModuleName", typeof(string) },
                                { "CanCreate", typeof(bool) },
                                { "CanRead", typeof(bool) },
                                { "CanUpdate", typeof(bool) },
                                { "CanDelete", typeof(bool) }
                            };

                DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtreq.NewRow();
                drrow["p_RoleTypeID"] = roleTypeId;
                dtreq.Rows.Add(drrow);

                DataTable dtresp = ClsShared.CreateDataTable("RoleTypePermissionList", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtreq, ref dtresp);

                foreach (DataRow dr in dtresp.Rows)
                {
                    result.Add(new ModulePermissionRow
                    {
                        ModuleID   = dr["ModuleID"]   != DBNull.Value ? Convert.ToInt32(dr["ModuleID"])   : 0,
                        ModuleKey  = dr["ModuleKey"]  != DBNull.Value ? Convert.ToString(dr["ModuleKey"])  : string.Empty,
                        ModuleName = dr["ModuleName"] != DBNull.Value ? Convert.ToString(dr["ModuleName"]) : string.Empty,
                        CanCreate  = dr["CanCreate"]  != DBNull.Value && Convert.ToBoolean(dr["CanCreate"]),
                        CanRead    = dr["CanRead"]    != DBNull.Value && Convert.ToBoolean(dr["CanRead"]),
                        CanUpdate  = dr["CanUpdate"]  != DBNull.Value && Convert.ToBoolean(dr["CanUpdate"]),
                        CanDelete  = dr["CanDelete"]  != DBNull.Value && Convert.ToBoolean(dr["CanDelete"])
                    });
                }
            }
            else if (isRemoteServer || isHybridServer)
            {
                LogError("GetRoleTypePermissions: not supported in remote/hybrid mode yet.");
            }

            return result;
        }

        public bool SaveRoleTypePermission(int roleTypeId, int moduleId, bool canCreate, bool canRead, bool canUpdate, bool canDelete)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_RoleTypePermission";
                    var columnDefinitions = new Dictionary<string, Type>
                                {
                                    { "p_RoleTypeID", typeof(int) },
                                    { "p_ModuleID", typeof(int) },
                                    { "p_CanCreate", typeof(bool) },
                                    { "p_CanRead", typeof(bool) },
                                    { "p_CanUpdate", typeof(bool) },
                                    { "p_CanDelete", typeof(bool) }
                                };

                    DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtreq.NewRow();
                    drrow["p_RoleTypeID"] = roleTypeId;
                    drrow["p_ModuleID"]   = moduleId;
                    drrow["p_CanCreate"]  = canCreate;
                    drrow["p_CanRead"]    = canRead;
                    drrow["p_CanUpdate"]  = canUpdate;
                    drrow["p_CanDelete"]  = canDelete;
                    dtreq.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtreq);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    LogError("SaveRoleTypePermission: not supported in remote/hybrid mode yet.");
                    return false;
                }

                return false;
            }
            catch (Exception ex)
            {
                LogError("Error occurred while saving role type permission: " + ex.Message);
                return false;
            }
        }

        public int? GetUserRole(int userId)
        {
            if (isLocalServer)
            {
                string tableName = "Get_UserRole";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) }
                            };

                DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtreq.NewRow();
                drrow["p_UserID"] = userId;
                dtreq.Rows.Add(drrow);

                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                object result = objdataaccess.ExecuteScalar(dtreq);

                if (result == null || result == DBNull.Value) return null;
                return Convert.ToInt32(result);
            }
            else if (isRemoteServer || isHybridServer)
            {
                LogError("GetUserRole: not supported in remote/hybrid mode yet.");
                return null;
            }

            return null;
        }

        public bool SaveUserRole(int userId, int? roleTypeId)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Save_UserRole";
                    var columnDefinitions = new Dictionary<string, Type>
                                {
                                    { "p_UserID", typeof(int) },
                                    { "p_RoleTypeID", typeof(int) }
                                };

                    DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtreq.NewRow();
                    drrow["p_UserID"]     = userId;
                    drrow["p_RoleTypeID"] = roleTypeId.HasValue ? (object)roleTypeId.Value : DBNull.Value;
                    dtreq.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtreq);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    LogError("SaveUserRole: not supported in remote/hybrid mode yet.");
                    return false;
                }

                return false;
            }
            catch (Exception ex)
            {
                LogError("Error occurred while saving user role: " + ex.Message);
                return false;
            }
        }

        // ── Multi-role assignment (user_role_assignment: one row per user+role) ──
        // Replaces the single-RoleType GetUserRole/SaveUserRole above for the
        // Create/Edit User "Role Assignment" dual-list, which allows a user to be
        // assigned several roles at once. ClsRoleAccessControl unions the CRUD
        // permissions of every role returned here.

        public List<int> GetUserRoles(int userId)
        {
            var result = new List<int>();
            if (isLocalServer)
            {
                string tableName = "Get_UserRoles";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "RoleTypeID", typeof(int) }
                            };

                DataTable dtreq = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtreq.NewRow();
                drrow["p_UserID"] = userId;
                dtreq.Rows.Add(drrow);

                DataTable dtresp = ClsShared.CreateDataTable("UserRoleList", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtreq, ref dtresp);

                foreach (DataRow dr in dtresp.Rows)
                {
                    if (dr["RoleTypeID"] != DBNull.Value)
                        result.Add(Convert.ToInt32(dr["RoleTypeID"]));
                }
            }
            else if (isRemoteServer || isHybridServer)
            {
                LogError("GetUserRoles: not supported in remote/hybrid mode yet.");
            }

            return result;
        }

        public bool SaveUserRoles(int userId, List<int> roleTypeIds)
        {
            try
            {
                if (isLocalServer)
                {
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);

                    // Replace the full set: clear existing assignments, then insert the
                    // ones currently in the "Assigned Roles" list (mirrors the device-access
                    // delete-then-reinsert pattern used elsewhere in this class).
                    var delColumns = new Dictionary<string, Type>
                                {
                                    { "p_UserID", typeof(int) }
                                };
                    DataTable dtdel = ClsShared.CreateDataTable("Delete_UserRoles", delColumns);
                    DataRow drdel = dtdel.NewRow();
                    drdel["p_UserID"] = userId;
                    dtdel.Rows.Add(drdel);
                    objdataaccess.ExecuteNonQuery(dtdel);

                    if (roleTypeIds != null)
                    {
                        foreach (var roleTypeId in roleTypeIds.Distinct())
                        {
                            var insColumns = new Dictionary<string, Type>
                                        {
                                            { "p_UserID", typeof(int) },
                                            { "p_RoleTypeID", typeof(int) }
                                        };
                            DataTable dtins = ClsShared.CreateDataTable("Insert_UserRole", insColumns);
                            DataRow drins = dtins.NewRow();
                            drins["p_UserID"]     = userId;
                            drins["p_RoleTypeID"] = roleTypeId;
                            dtins.Rows.Add(drins);
                            objdataaccess.ExecuteNonQuery(dtins);
                        }
                    }

                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    LogError("SaveUserRoles: not supported in remote/hybrid mode yet.");
                    return false;
                }

                return false;
            }
            catch (Exception ex)
            {
                LogError("Error occurred while saving user roles: " + ex.Message);
                return false;
            }
        }

        public UserLoginDetails ValidateUserByID(LoginRequest loginRequest)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "get_userloginbyid";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_userID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "UserID", typeof(int) },
                                { "CustomerID", typeof(int) },
                                { "HashSalt", typeof(string) },
                                { "SaltGuid", typeof(Guid) },
                                { "UserType", typeof(int) }
                            };

                    DataTable dtuser = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtuser.NewRow();
                    drrow["p_userID"] = UserSession.UserID;
                    dtuser.Rows.Add(drrow);

                    DataTable dtuserloginresponse = ClsShared.CreateDataTable("UserLoginDetails", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtuser, ref dtuserloginresponse);
                    UserLoginDetails userLoginDetails = new UserLoginDetails();
                    userLoginDetails = ClsAuth.DataTableToUserLogin(dtuserloginresponse);

                    if (userLoginDetails == null || string.IsNullOrEmpty(userLoginDetails.HashSalt) || string.IsNullOrEmpty(userLoginDetails.HashSalt))
                    {
                        return null;
                    }
                    SecurityFactory objsec = new SecurityFactory();
                    string checkString = objsec.Hash(loginRequest.Password + userLoginDetails.SaltGuid);

                    if (userLoginDetails.HashSalt == checkString)
                    {
                        return userLoginDetails;
                    }
                    else
                    {
                        return null;
                    }

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.ValidateUserByID(loginRequest, UserSession.UserID);
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new ApplicationException("Error validating user", ex);
            }
        }

        public bool UpdateUserPasswordByID(UpdateUserPassword UserDetails)
        {
            try
            {
                bool result = false;
                if (isLocalServer)
                {
                    string tableName = "update_passwordbyUserid";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) },
                                { "p_HashSalt", typeof(string) },
                                { "p_SaltGuid", typeof(Guid) }
                            };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();

                    Guid saltGuid = Guid.NewGuid();
                    SecurityFactory _securityFactory = new SecurityFactory();
                    string hashSalt = _securityFactory.Hash(UserDetails.PassWord + saltGuid.ToString());
                    UserDetails.HashSalt = hashSalt;

                    drrow["p_UserID"] = UserDetails.UserID;
                    drrow["p_HashSalt"] = UserDetails.HashSalt;
                    drrow["p_SaltGuid"] = saltGuid;
                    dtFile.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int resultobj = objdataaccess.ExecuteNonQuery(dtFile);
                    return resultobj != 0;


                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    return dataHelper.UpdateUserPassword(UserDetails);
                }
                return result;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public int ValidateDeviceNameByID(int deviceItemID, string devicename, string deviceid, string displaydeviceid, int CustomerID)
        {
            try
            {
                if (isLocalServer)
                {
                    try
                    {
                        string tableName = "get_validatedevicenamebyid";
                        var columnDefinitions = new Dictionary<string, Type>
                      {
                          { "p_DeviceItemID", typeof(int) },
                          { "p_DeviceName", typeof(string) },
                          { "p_deviceid", typeof(string) },
                          { "p_displaydeviceid", typeof(string) },
                          { "p_CustomerID", typeof(int) },
                      };

                        DataTable dtuser = ClsShared.CreateDataTable(tableName, columnDefinitions);
                        DataRow drrow = dtuser.NewRow();
                        drrow["p_DeviceItemID"] = deviceItemID;
                        drrow["p_DeviceName"] = devicename;
                        drrow["p_deviceid"] = deviceid;
                        drrow["p_displaydeviceid"] = displaydeviceid;
                        drrow["p_CustomerID"] = CustomerID;

                        dtuser.Rows.Add(drrow);
                        DataAccess objcls = new DataAccess();
                        IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                        object result = obj.ExecuteScalar(dtuser);
                        if (result != null)
                        {
                            if (result is int intValue)
                            {
                                return (int)result;
                            }
                        }


                    }
                    catch (Exception ex)
                    {
                        // Handle or log the exception as needed
                        throw new Exception("Error executing stored procedure: " + ex.Message, ex);
                    }
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.ValidateDeviceNameByID(deviceItemID, devicename, deviceid, displaydeviceid, CustomerID);
                }
            }
            catch (Exception)
            {

                throw;
            }
            return -1;
        }

        public DataTable GetDevicesByCustomerID(int customerID)
        {
            try
            {
                if (isLocalServer)
                {
                    DataTable dtOwnedDevices = new DataTable();
                    string tableName = "Get_DevicesByCustomerID";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_CustomerID", typeof(int) }
                            };

                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_CustomerID"] = customerID;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtOwnedDevices);
                    return dtOwnedDevices;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    // Server logic - Call SqlDataHelper to fetch data from the API
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    return dataHelper.Get_DevicesByCustomerID(customerID);
                }

                throw new InvalidOperationException("Invalid operation: neither isLocalServer nor isServer is true.");
            }
            catch (Exception ex)
            {
                throw new Exception(ex.ToString());
            }
        }

        public DataTable Get_SettingsByCustomerKey(string CustomerKey)
        {
            DataTable dtCaptionData = new DataTable();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_SettingsByCustomerKey";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_customerkey", typeof(string) }
                            };

                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_customerkey"] = CustomerKey;
                    dtcustomer.Rows.Add(drrow);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dtCaptionData);
                    return dtCaptionData;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable dataTable = apicallobj.Get_SettingsByCustomerKey(CustomerKey);
                    return dataTable;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting the caption details :" + ex.Message, ex);
            }
        }

        public Customer GetCustomerDetailsByID(int CustomerID)
        {
            Customer objCustomer = new Customer();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "get_Customerdetailsbyid";
                    var columnDefinitions = new Dictionary<string, Type>
                      {
                          { "p_CustomerID", typeof(int) }
                      };

                    var columnresultDefinitions = new Dictionary<string, Type>
                      {
                          { "CustomerID", typeof(int) },
                          { "FirstName", typeof(string) },
                          { "LastName", typeof(string) },
                          { "JobTitle", typeof(string) },
                          { "Email", typeof(string) },
                          { "Phone", typeof(string) },
                          { "StreetAddress", typeof(string) } ,
                          { "City", typeof(string) },
                          { "State", typeof(string) },
                          { "Zip", typeof(string) },
                      };


                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_CustomerID"] = CustomerID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("UserResponse", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);

                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        objCustomer.CustomerID = dr["CustomerID"] != DBNull.Value ? Convert.ToInt32(dr["CustomerID"]) : 0; // Set a default value if needed
                        objCustomer.FirstName = dr["FirstName"] != DBNull.Value ? Convert.ToString(dr["FirstName"]) : string.Empty; // Default to empty string
                        objCustomer.LastName = dr["LastName"] != DBNull.Value ? Convert.ToString(dr["LastName"]) : string.Empty; // Default to empty string
                        objCustomer.JobTitle = dr["JobTitle"] != DBNull.Value ? Convert.ToString(dr["JobTitle"]) : string.Empty; // Default to empty string
                        objCustomer.Email = dr["Email"] != DBNull.Value ? Convert.ToString(dr["Email"]) : string.Empty; // Default to empty string
                        objCustomer.Phone = dr["Phone"] != DBNull.Value ? Convert.ToString(dr["Phone"]) : string.Empty; // Default to empty string
                        objCustomer.StreetAddress = dr["StreetAddress"] != DBNull.Value ? Convert.ToString(dr["StreetAddress"]) : string.Empty; // Default to empty string
                        objCustomer.City = dr["City"] != DBNull.Value ? Convert.ToString(dr["City"]) : string.Empty; // Default to empty string
                        objCustomer.State = dr["State"] != DBNull.Value ? Convert.ToString(dr["State"]) : string.Empty; // Default to empty string
                        objCustomer.Zip = dr["Zip"] != DBNull.Value ? Convert.ToString(dr["Zip"]) : string.Empty; // Default to empty string
                    }

                    return objCustomer;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    return dataHelper.GetCustomerDetailsByID(CustomerID);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting video details.", ex);
            }

            return objCustomer;
        }

        public bool UpdateCustomerData(AegentDataLibrary.DataModels.Customer objcustomer)
        {
            try
            {
                if (isLocalServer)
                {

                    DataTable dtCustomer = ClsCustomer.UpdateCustomer(objcustomer);
                    DataAccess objcls = new DataAccess();
                    IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int result = obj.ExecuteNonQuery(dtCustomer);
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    apicallobj.UpdateCustomer(objcustomer);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
                //throw;
            }
        }

        public DataTable SearchDeviceList(DeviceListSearchRequest request)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "get_devicelist";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_devicegroupid", typeof(int) },
                                { "p_devicetypeid", typeof(int) },
                                { "p_devicename", typeof(string) },
                                { "p_internalid", typeof(string) },
                                { "p_startdate", typeof(DateTime) },
                                { "p_enddate", typeof(DateTime) },
                                { "p_customerid", typeof(int) }

                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "deviceitemid", typeof(int) },
                                { "deviceid", typeof(string) },
                                { "displaydeviceid", typeof(string) },
                                { "devicename", typeof(string) },
                                { "groupname", typeof(string) },
                                { "serialnumber", typeof(string) },
                                { "internalid", typeof(string) },
                                { "isportable", typeof(string) },
                                { "videofolder", typeof(string) },
                                { "islivefeed", typeof(string) },
                                { "isactive", typeof(string) },
                                { "itemname", typeof(string) },

                            };

                    DataTable dtDeviceUserRequest = ClsShared.CreateDataTable(tableName, columnDefinitions);

                    DataRow row = dtDeviceUserRequest.NewRow();
                    row["p_devicegroupid"] = request.DeviceGroupID;
                    row["p_devicetypeid"] = request.DeviceTypeID;
                    row["p_devicename"] = request.DeviceName;
                    row["p_internalid"] = request.InternalID;
                    row["p_startdate"] = request.StartDate;
                    row["p_enddate"] = request.EndDate;
                    row["p_customerid"] = UserSession.CustomerID;

                    // Add the DataRow to the DataTable
                    dtDeviceUserRequest.Rows.Add(row);

                    DataTable dtDeviceUserResponse = ClsShared.CreateDataTable("DeviceListSearchRequest", columnresultDefinitions);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtDeviceUserRequest, ref dtDeviceUserResponse);

                    return dtDeviceUserResponse;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.SearchDeviceList(request);
                }
                return new DataTable();
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while retrieving device user details.", ex);
            }
        }

        public DataTable GetUserSettingsByID(int customerId, int userId)
        {
            DataTable dtCaptionData = new DataTable();
            try
            {
                if (isLocalServer)
                {
                    string tableName = "Get_UserSettings";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) },
                                { "p_CustomerID", typeof(int) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "SettingID", typeof(int) },
                                { "CustomerID", typeof(int) },
                                { "TypeID", typeof(string) },
                                { "Data1", typeof(string) },
                                { "Data2", typeof(string) },
                                { "Data3", typeof(string) },
                                { "Data4", typeof(string) },
                                { "Data5", typeof(string) },
                                { "Data6", typeof(string) },
                                { "Data7", typeof(string) },
                                { "Data8", typeof(string) }
            };


                    DataTable dtuser = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtuser.NewRow();
                    drrow["p_UserID"] = userId;
                    drrow["p_CustomerID"] = customerId;
                    dtuser.Rows.Add(drrow);

                    DataTable dtuserresponse = ClsShared.CreateDataTable("UserLoginDetails", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtuser, ref dtuserresponse);
                    return dtuserresponse;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable dataTable = apicallobj.GetUserSettingsByID(customerId, userId);
                    return dataTable;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting the caption details :" + ex.Message, ex);
            }
        }

        public bool DeleteDeviceFileDetails(DeviceLog deviceLog)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "delete_devicefiledetails";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) },
                                { "p_filefullpath", typeof(string) },
                                { "p_FileID", typeof(int) }

                            };

                    DataTable dtdeviceLog = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdeviceLog.NewRow();
                    row["p_UserID"] = deviceLog.UserID;
                    row["p_FileFullPath"] = deviceLog.FilePath;
                    row["p_FileID"] = deviceLog.FileID;

                    // Add the DataRow to the DataTable
                    dtdeviceLog.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtdeviceLog);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    apicallobj.DeleteDeviceFileDetails(deviceLog);
                    return true;
                }
                return false;
            }
            catch (Exception)
            {

                throw;

            }
        }
        public bool DeleteReserveFileDetails(DeviceLog deviceLog)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "delete_reservefiledetails";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) },
                                { "p_filefullpath", typeof(string) },
                                { "p_FileID", typeof(int) }

                            };

                    DataTable dtdeviceLog = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdeviceLog.NewRow();
                    row["p_UserID"] = deviceLog.UserID;
                    row["p_FileFullPath"] = deviceLog.FilePath;
                    row["p_FileID"] = deviceLog.FileID;

                    // Add the DataRow to the DataTable
                    dtdeviceLog.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtdeviceLog);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    apicallobj.DeleteReserveFileDetails(deviceLog);
                    return true;
                }
                return false;
            }
            catch (Exception)
            {

                throw;

            }
        }

        public IEnumerable<DictionaryEntry> GetLogType()
        {
            try
            {
                if (isLocalServer)
                {
                    string SpName = "get_logtype";

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "DictionaryEntryID", typeof(int) },
                                { "DictionaryEntryName", typeof(string) },
                                 { "DictionaryEntrySort", typeof(int) }
                            };


                    DataTable dttagresponse = ClsShared.CreateDataTable("DeviceFiles", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    DataTable dtdictionary = objdataaccess.ExecuteQuery(SpName, ref dttagresponse);
                    var DictionaryEntrys = new List<DictionaryEntry>();
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        DictionaryEntry entryobj = new DictionaryEntry();
                        entryobj.DictionaryEntryID = Convert.ToInt16(dr["DictionaryEntryID"]);
                        entryobj.DictionaryEntryName = Convert.ToString(dr["DictionaryEntryName"]);
                        entryobj.DictionaryEntrySort = Convert.ToInt16(dr["DictionaryEntrySort"]);
                        DictionaryEntrys.Add(entryobj);
                    }

                    return DictionaryEntrys;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    var dictionaryEntries = dataHelper.GetLogType(); // Calling the API method for server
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

        public int ValidateFileinReserveGroup(int GroupID, int FileID)
        {
            try
            {
                if (isLocalServer)
                {
                    try
                    {
                        string tableName = "get_validatefileinreservegroup";
                        var columnDefinitions = new Dictionary<string, Type>
                      {
                          { "p_FileID", typeof(int) },
                          { "p_GroupID", typeof(int) },

                      };

                        DataTable dtuser = ClsShared.CreateDataTable(tableName, columnDefinitions);
                        DataRow drrow = dtuser.NewRow();
                        drrow["p_FileID"] = FileID;
                        drrow["p_GroupID"] = GroupID;

                        dtuser.Rows.Add(drrow);
                        DataAccess objcls = new DataAccess();
                        IDataAccess obj = objcls.GetDataAccess(DBModelType, ConnectionString);
                        object result = obj.ExecuteScalar(dtuser);
                        if (result != null)
                        {
                            if (result is int intValue)
                            {
                                return (int)result;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        // Handle or log the exception as needed
                        throw new Exception("Error executing stored procedure: " + ex.Message, ex);
                    }
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    return apicallobj.ValidateFileinReserveGroup(GroupID, FileID);
                }
            }
            catch (Exception)
            {

                throw;
            }
            return -1;
        }

        public IEnumerable<DictionaryEntry> GetDictionaryEntryByCategory(string category)
        {
            try
            {
                if (isLocalServer)
                {

                    string tableName = "get_dictionaryentrybycategory";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_category", typeof(string) }
                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                               { "DictionaryEntryID", typeof(int) },
                                { "DictionaryEntryName", typeof(string) },
                                 { "DictionaryEntrySort", typeof(int) }
                            };



                    DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtcustomer.NewRow();
                    drrow["p_category"] = category;
                    dtcustomer.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("Dictionary", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtcustomer, ref dttagresponse);
                    var DictionaryEntrys = new List<DictionaryEntry>();
                    foreach (DataRow dr in dttagresponse.Rows)
                    {
                        DictionaryEntry entryobj = new DictionaryEntry();
                        entryobj.DictionaryEntryID = Convert.ToInt16(dr["DictionaryEntryID"]);
                        entryobj.DictionaryEntryName = Convert.ToString(dr["DictionaryEntryName"]);
                        entryobj.DictionaryEntrySort = Convert.ToInt16(dr["DictionaryEntrySort"]);
                        DictionaryEntrys.Add(entryobj);
                    }

                    return DictionaryEntrys;

                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    var dictionaryEntries = dataHelper.GetDictionaryEntryByCategory(category); // Calling the API method for server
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


        public bool DeleteReserveFileByID(DeviceLog deviceLog)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "delete_reservefilebyid";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_UserID", typeof(int) },
                                { "p_filefullpath", typeof(string) },
                                { "p_FileID", typeof(int) }

                            };

                    DataTable dtdeviceLog = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdeviceLog.NewRow();
                    row["p_UserID"] = deviceLog.UserID;
                    row["p_FileFullPath"] = deviceLog.FilePath;
                    row["p_FileID"] = deviceLog.FileID;

                    // Add the DataRow to the DataTable
                    dtdeviceLog.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteNonQuery(dtdeviceLog);
                    return true;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    apicallobj.DeleteReserveFileByID(deviceLog);
                    return true;
                }
                return false;
            }
            catch (Exception)
            {

                throw;

            }
        }


        public DataTable GetRegisteredDevices(int CustomerID, string[] devices)
        {
            if (isLocalServer)
            {
                DataTable dtregisteredDevices = new DataTable();
                string tableName = "get_registereddevices";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_customerid", typeof(int) },
                                { "p_deviceids", typeof(string[]) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "FileName", typeof(string) },
                            };
                DataTable dtdevices = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtdevices.NewRow();
                drrow["p_CustomerID"] = CustomerID;
                drrow["p_deviceids"] = devices;
                dtdevices.Rows.Add(drrow);

                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtdevices, ref dtregisteredDevices);
                return dtregisteredDevices;

            }
            else if (isRemoteServer || isHybridServer)
            {
                string devicelist = string.Empty;
                if (devices.Length > 0)
                {
                    foreach (var item in devices)
                    {
                        devicelist += item + ",";
                    }
                    if (devices.Length == 1)
                    {
                        devicelist = devicelist.Replace(",", "");
                    }
                }


                ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                return apicallobj.GetRegisteredDevices(CustomerID, devicelist);
            }

            return null;
        }

        public DataTable GetCameraSettings(int DeviceTypeID)
        {
            if (isLocalServer)
            {
                DataTable dtsettings = new DataTable();
                string tableName = "get_camerasettings";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_devicetypeid", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                 { "DictionaryEntryID", typeof(int) },
                                 { "DictionaryEntryName", typeof(string) },
                                 { "DictionaryEntrySort", typeof(int) },
                                 { "Category", typeof(string) }
                            };
                DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtcustomer.NewRow();
                drrow["p_devicetypeid"] = DeviceTypeID;
                dtcustomer.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("Dictionary", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtcustomer, ref dtsettings);
                return dtsettings;

            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                return apicallobj.GetCameraSettings(DeviceTypeID);
            }

            return null;
        }

        public DataTable GetDeviceDefaultSettings(int customerid, int DeviceTypeID)
        {
            if (isLocalServer)
            {
                DataTable dtsettings = new DataTable();
                string tableName = "get_devicedefaultsettings";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_customerid", typeof(int) },
                                { "p_devicetypeid", typeof(int) }
                            };

                var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                 { "settingsid", typeof(int) },
                                 { "customerid", typeof(int) },
                                 { "devicetype", typeof(int) },
                                 { "devicedata", typeof(string)},
                                 { "data1", typeof(string) },
                                 { "data2", typeof(string) },
                                 { "data3", typeof(string) },
                                 { "data4", typeof(string) },
                                 { "data5", typeof(string) }
                            };
                DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtcustomer.NewRow();
                drrow["p_customerid"] = customerid;
                drrow["p_devicetypeid"] = DeviceTypeID;
                dtcustomer.Rows.Add(drrow);

                DataTable dttagresponse = ClsShared.CreateDataTable("DeviceSettings", columnresultDefinitions);
                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtcustomer, ref dtsettings);
                return dtsettings;

            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                return apicallobj.GetDeviceDefaultSettings(customerid, DeviceTypeID);
            }

            return null;
        }

        public bool SaveDefaultDeviceSettings(int customerID, int devicetypeid, string devicedata)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "save_devicesettings";
                    var columnDefinitions = new Dictionary<string, Type>
                      {
                          { "p_customerid", typeof(int) },
                          { "p_devicetypeid", typeof(int) },
                           { "p_devicedata", typeof(string) }
                      };

                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdevicefiles.NewRow();
                    row["p_customerid"] = customerID;
                    row["p_devicetypeid"] = devicetypeid;
                    row["p_devicedata"] = devicedata;

                    // Add the DataRow to the DataTable
                    dtdevicefiles.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int result = objdataaccess.ExecuteNonQuery(dtdevicefiles);
                    return result != 0;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    dataHelper.SaveDefaultDeviceSettings(customerID, devicetypeid, devicedata);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while updating video details.", ex);
            }
        }
        public bool UpdateDeviceLiveDetails(int customerID, string deviceId, string liveDetails)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "update_deviceliveDetails";
                    var columnDefinitions = new Dictionary<string, Type>
                      {
                          { "p_customerid", typeof(int) },
                          { "p_deviceId", typeof(string) },
                           { "p_liveDetails", typeof(string) }
                      };

                    DataTable dtdevicefiles = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow row = dtdevicefiles.NewRow();
                    row["p_customerid"] = customerID;
                    row["p_deviceId"] = deviceId;
                    row["p_liveDetails"] = liveDetails;

                    // Add the DataRow to the DataTable
                    dtdevicefiles.Rows.Add(row);

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    int result = objdataaccess.ExecuteNonQuery(dtdevicefiles);
                    return result != 0;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper dataHelper = new ClsAPICallHelper();
                    dataHelper.UpdateDeviceLiveDetails(customerID, deviceId, liveDetails);
                }
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while updating video details.", ex);
            }
        }

        public string Get_DeviceListByVehicleType(int CustomerID, int VehicleTypeID)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "get_devicelistbyvehicletype";
                    var columnDefinitions = new Dictionary<string, Type>
                    {
                        { "p_CustomerID", typeof(int) },
                        { "p_VehicleTypeID", typeof(int) }
                    };

                    var columnresultDefinitions = new Dictionary<string, Type>
                    {
                        { "DeviceID", typeof(string) },
                        { "DeviceName", typeof(string) },
                        { "VideoFolder", typeof(string) },
                        { "VideoScanFolder", typeof(string) }
                    };

                    DataTable dtFile = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtFile.NewRow();
                    drrow["p_CustomerID"] = CustomerID;
                    drrow["p_VehicleTypeID"] = VehicleTypeID;
                    dtFile.Rows.Add(drrow);

                    DataTable dttagresponse = ClsShared.CreateDataTable("GetDeviceList", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtFile, ref dttagresponse);

                    // Build XML from all rows
                    XElement xml = new XElement("DeviceList",
                        from DataRow dr in dttagresponse.Rows
                        select new XElement("Device",
                            new XElement("DeviceID", Convert.ToString(dr["DeviceID"])),
                            new XElement("DeviceName", Convert.ToString(dr["DeviceName"])),
                            new XElement("VideoFolder", Convert.ToString(dr["VideoFolder"])),
                            new XElement("VideoScanFolder", Convert.ToString(dr["VideoScanFolder"]))
                        )
                    );

                    return xml.ToString();
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable dttagresponse = apicallobj.Get_DeviceListByVehicleType(CustomerID, VehicleTypeID);

                    // Build XML from all rows
                    XElement xml = new XElement("DeviceList",
                        from DataRow dr in dttagresponse.Rows
                        select new XElement("Device",
                            new XElement("DeviceID", Convert.ToString(dr["DeviceID"])),
                            new XElement("DeviceName", Convert.ToString(dr["DeviceName"])),
                            new XElement("VideoFolder", Convert.ToString(dr["VideoFolder"])),
                            new XElement("VideoScanFolder", Convert.ToString(dr["VideoScanFolder"]))
                        )
                    );

                    return xml.ToString();
                }
                else
                {
                    throw new InvalidOperationException("Neither local nor server mode is enabled.");
                }
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public DataTable GetLiveDeviceList(int customerid)
        {
            DataTable dtDevices = new DataTable();
            if (isLocalServer)
            {
                string tableName = "get_livedevicedata";
                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_customerid", typeof(int) }
                            };

                DataTable dtcustomer = ClsShared.CreateDataTable(tableName, columnDefinitions);
                DataRow drrow = dtcustomer.NewRow();
                drrow["p_customerid"] = customerid;
                dtcustomer.Rows.Add(drrow);

                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                objdataaccess.ExecuteQuery(dtcustomer, ref dtDevices);
                return dtDevices;

            }
            else if (isRemoteServer || isHybridServer)
            {
                ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                return apicallobj.GetLiveDeviceList(customerid);
            }

            return null;
        }
        public DataTable GetReviewVideoDetails(DateTime dateFrom, DateTime dateTo, string selectedDevices, int CustomerID)
        {
            try
            {
                if (isLocalServer)
                {

                    string tableName = "Get_ReviewVideoDetails";
                    var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_DateFrom", typeof(DateTime) },
                                { "p_DateTo", typeof(DateTime) },
                            { "p_DeviceName", typeof(string) },
                                { "p_CustomerID", typeof(int) }

                            };

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "FileID", typeof(int) },
                                { "FileName", typeof(string) },
                                { "FilePath", typeof(string) },
                                { "FileDate", typeof(DateTime) },
                                { "IsReserve", typeof(bool) },
                                { "FullName", typeof(string) },
                                { "DeviceName", typeof(string) },
                                { "RestoreDate", typeof(DateTime) },
                                { "FileLength", typeof(string) },
                                { "FileSize", typeof(string) },
                                { "DeviceTypeID", typeof(int) }
                            };
                    DataTable dtSearchcriteria = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtSearchcriteria.NewRow();
                    drrow["p_DateFrom"] = dateFrom;
                    drrow["p_DateTo"] = dateTo;
                    //drrow["p_DeviceName"] = selectedDevices;
                    drrow["p_DeviceName"] = string.Join(",", selectedDevices).Replace(" ", "");
                    drrow["p_CustomerID"] = CustomerID;
                    dtSearchcriteria.Rows.Add(drrow);

                    DataTable dtsearchresponse = ClsShared.CreateDataTable("ReviewVideoDetails", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtSearchcriteria, ref dtsearchresponse);
                    return dtsearchresponse;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    //ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    //DataTable results = apicallobj.SearchUserDeviceFileDetails(request);
                    //return results;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting review video details.", ex);
            }
        }

        public DataTable SearchUserDeviceFileDetailsByObjects(SearchVideoRequest request)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "get_userdevicefiledetails_byobjects";

                    var columnDefinitions = new Dictionary<string, Type>
             {
                 { "p_DateFrom", typeof(DateTime) },
                 { "p_DateTo", typeof(DateTime) },
                 { "p_DeviceItemID", typeof(int) },
                 { "p_UserID", typeof(int) },
                 { "p_FileName", typeof(string) },
                 { "p_Tag", typeof(string) },
                 { "p_CustomField1", typeof(string) },
                 { "p_CustomField2", typeof(string) },
                 { "p_CustomField3", typeof(string) },
                 { "p_SearchLiveRecord", typeof(bool) },
                 { "p_ObjectClasses", typeof(string) }
             };

                    DataTable dtSearchcriteria = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtSearchcriteria.NewRow();

                    drrow["p_DateFrom"] = request.DateFrom ?? (object)DBNull.Value;
                    drrow["p_DateTo"] = request.DateTo ?? (object)DBNull.Value;
                    drrow["p_DeviceItemID"] = request.DeviceItemID ?? (object)DBNull.Value;
                    drrow["p_UserID"] = request.UserID ?? (object)DBNull.Value;
                    drrow["p_FileName"] = request.FileName ?? (object)DBNull.Value;
                    drrow["p_Tag"] = request.Tag ?? (object)DBNull.Value;
                    drrow["p_CustomField1"] = request.CustomField1 ?? (object)DBNull.Value;
                    drrow["p_CustomField2"] = request.CustomField2 ?? (object)DBNull.Value;
                    drrow["p_CustomField3"] = request.CustomField3 ?? (object)DBNull.Value;
                    drrow["p_SearchLiveRecord"] = request.SearchLiveRecord;
                    drrow["p_ObjectClasses"] = request.ObjectClasses != null ? string.Join(",", request.ObjectClasses) : (object)DBNull.Value;
                    dtSearchcriteria.Rows.Add(drrow);

                    DataTable dtsearchresponse = new DataTable();

                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtSearchcriteria, ref dtsearchresponse);
                    return dtsearchresponse;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable results =
                        apicallobj.SearchUserDeviceFileDetailsByObjects(request);
                    return results;
                }
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while searching device files by AI objects.", ex);
            }
        }


        public DataTable GetVideoObjectsByFileID(int fileId)
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "get_video_objects_by_fileid";

                    var columnDefinitions = new Dictionary<string, Type>
             {
                 { "p_fileid", typeof(int) }
             };

                    DataTable dtSearchcriteria = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    DataRow drrow = dtSearchcriteria.NewRow();
                    drrow["p_fileid"] = fileId;
                    dtSearchcriteria.Rows.Add(drrow);
                    DataTable dtsearchresponse = new DataTable();
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtSearchcriteria, ref dtsearchresponse);
                    return dtsearchresponse;
                }
                else if (isRemoteServer || isHybridServer)
                {
                    ClsAPICallHelper apicallobj = new ClsAPICallHelper();
                    DataTable results =
                        apicallobj.GetVideoObjectsByFileID(fileId);
                    return results;
                }

                return null;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while getting video objects by FileID.", ex);
            }
        }

        // ── ONVIF camera health monitor (OnvifCameraHealthService) ──────────────

        /// <summary>Registered live-feed ONVIF cameras currently flagged Inactive —
        /// wraps public.get_inactiveonvifcameras().</summary>
        public DataTable GetInactiveOnvifCameras()
        {
            try
            {
                if (isLocalServer)
                {
                    string tableName = "get_inactiveonvifcameras";
                    var columnDefinitions = new Dictionary<string, Type>();   // no parameters

                    var columnresultDefinitions = new Dictionary<string, Type>
                            {
                                { "deviceitemid",      typeof(int) },
                                { "deviceid",          typeof(string) },
                                { "fcol01",            typeof(string) },
                                { "devicename",        typeof(string) },
                                { "protocoltype",      typeof(string) },
                                { "rtspurl",           typeof(string) },
                                { "username",          typeof(string) },
                                { "password",          typeof(string) },
                                { "transportprotocol", typeof(string) },
                                { "uuid",              typeof(string) },
                                { "macaddress",        typeof(string) },
                                { "serialnumber",      typeof(string) }
                            };

                    DataTable dtinput = ClsShared.CreateDataTable(tableName, columnDefinitions);
                    dtinput.Rows.Add(dtinput.NewRow());

                    DataTable dtresult = ClsShared.CreateDataTable("GetInactiveOnvifCameras", columnresultDefinitions);
                    DataAccess objcls = new DataAccess();
                    IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                    objdataaccess.ExecuteQuery(dtinput, ref dtresult);
                    return dtresult;
                }
                // Remote / hybrid: no API endpoint yet — the monitor only runs on local servers.
                return new DataTable();
            }
            catch (Exception ex)
            {
                LogError("GetInactiveOnvifCameras: " + ex.Message);
                return new DataTable();
            }
        }

        /// <summary>Rewrites a camera's LiveDetails XML (new RTSP URL after an IP change)
        /// and sets its status — wraps public.update_onvifcamera_details().
        /// Keyed on DeviceItemID (device.deviceid is a VARCHAR business id).</summary>
        public bool UpdateOnvifCameraDetails(int customerid, int deviceItemId, string liveDetails)
        {
            try
            {
                if (!isLocalServer) return false;

                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_customerid", typeof(int) },
                                { "p_deviceitemid", typeof(int) },
                                { "p_livedetails",  typeof(string) }
                            };
                DataTable dtinput = ClsShared.CreateDataTable("update_onvifcamera_details", columnDefinitions);
                DataRow drrow = dtinput.NewRow();
                drrow["p_customerid"] = customerid;
                drrow["p_deviceitemid"] = deviceItemId;
                drrow["p_livedetails"]  = liveDetails ?? string.Empty;
                dtinput.Rows.Add(drrow);

                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                DataTable dtresult = new DataTable();
                objdataaccess.ExecuteQuery(dtinput, ref dtresult);
                return true;
            }
            catch (Exception ex)
            {
                LogError("UpdateOnvifCameraDetails: " + ex.Message);
                return false;
            }
        }

        /// <summary>Sets a device's status column (e.g. "Offline") —
        /// wraps public.update_device_status().
        /// Keyed on DeviceItemID (device.deviceid is a VARCHAR business id).</summary>
        public bool UpdateDeviceStatus(int deviceItemId, string status)
        {
            try
            {
                if (!isLocalServer) return false;

                var columnDefinitions = new Dictionary<string, Type>
                            {
                                { "p_deviceitemid", typeof(int) },
                                { "p_status",       typeof(string) }
                            };
                DataTable dtinput = ClsShared.CreateDataTable("update_device_status", columnDefinitions);
                DataRow drrow = dtinput.NewRow();
                drrow["p_deviceitemid"] = deviceItemId;
                drrow["p_status"]       = status ?? string.Empty;
                dtinput.Rows.Add(drrow);

                DataAccess objcls = new DataAccess();
                IDataAccess objdataaccess = objcls.GetDataAccess(DBModelType, ConnectionString);
                DataTable dtresult = new DataTable();
                objdataaccess.ExecuteQuery(dtinput, ref dtresult);
                return true;
            }
            catch (Exception ex)
            {
                LogError("UpdateDeviceStatus: " + ex.Message);
                return false;
            }
        }
    }
    //public class AegentBusinessAccess
    //{
    //    private readonly bool _local;
    //    private readonly bool _remote;
    //    private readonly bool _hybrid;
    //    private readonly string _connectionString;
    //    private readonly int _dbModelType;

    //    public AegentBusinessAccess(bool localServer, bool remoteServer, bool hybridServer)
    //    {
    //        _local  = localServer;
    //        _remote = remoteServer;
    //        _hybrid = hybridServer;

    //        string raw = ConfigurationManager.ConnectionStrings["vmsdbconn"]?.ConnectionString ?? string.Empty;
    //        try   { _connectionString = ClsAegentCommon.GenerateLogo(raw, 2); }
    //        catch { _connectionString = raw; }

    //        _dbModelType = Convert.ToInt16(ConfigurationManager.AppSettings["DBModelType"] ?? "1");
    //    }

    //    // ── Auth ────────────────────────────────────────────────────────────────

    //    public UserLoginDetails ValidateUser(LoginRequest request)
    //        => GetBAL().ValidateUser(request);

    //    public async Task<IEnumerable<CustomerDto>> GetLoginUserDetails(LoginUserDetails details)
    //        => await GetBAL().GetLoginUserDetails(details);

    //    public bool ChangePassword(int userID, string newPassword)
    //    {
    //        try
    //        {
    //            return false;
    //            //var details = new UpdateUserPassword
    //            //{
    //            //    UserID   = userID,
    //            //    PassWord = newPassword
    //            //};
    //            //return GetBAL().UpdateUserPasswordByID(details);
    //        }
    //        catch { return false; }
    //    }

    //    // ── Devices ─────────────────────────────────────────────────────────────

    //    public DataTable GetDevicesByCustomerID(int customerID)
    //        => GetBAL().GetDevicesByCustomerID(customerID);

    //    public DataTable GetDevicesByID(int customerID, int userID)
    //        => GetBAL().GetDevicesByID(customerID, userID);

    //    public List<DeviceDetails> GetDevices(int customerID, int userID)
    //        => GetBAL().GetDevices(customerID, userID);

    //    public int RegisterDevice(Device device)
    //        => GetBAL().RegisterDevice(device);

    //    public DeviceItemInfo GetDeviceItemInfo(int deviceItemID)
    //        => GetBAL().GetDeviceItemInfo(deviceItemID);

    //    // ── Videos ──────────────────────────────────────────────────────────────

    //    public DataTable SearchUserDeviceFileDetails(SearchVideoRequest request)
    //        => GetBAL().SearchUserDeviceFileDetails(request);

    //    public bool InsertDeviceFile(DeviceFiles fileDetails)
    //        => GetBAL().InsertDeviceFile(fileDetails);

    //    public async Task<List<string>> GetDeviceFileNamesAsync(DeviceFileRequest request)
    //        => await GetBAL().GetDeviceFileNamesAsync(request);

    //    public bool UpdateVideoDetails(VideoDetails videoDetails)
    //        => GetBAL().UpdateVideoDetails(videoDetails);

    //    // ── Users ───────────────────────────────────────────────────────────────

    //    public List<UserDto> GetUsers(int customerID)
    //        => GetBAL().GetUsers(customerID);

    //    public int InsertUpdateDeviceUser(DeviceUserRequest request, out string errorMessage)
    //        => GetBAL().InsertUpdateDeviceUser(request, out errorMessage);

    //    public UserDetails GetUserDetails(int userID)
    //        => GetBAL().GetUserDetails(userID);

    //    public bool UpdateUserDetails(UpdateUserDetail userDetails)
    //        => GetBAL().UpdateUserDetails(userDetails);

    //    // ── User Device Access ───────────────────────────────────────────────────

    //    public bool InsertDeviceUserAccess(DeviceUserAccessParams accessParams)
    //        => GetBAL().InsertDeviceUserAccess(accessParams);

    //    public bool DeleteUserDeviceAccess(DeviceUserAccessParams accessParams)
    //        => GetBAL().DeleteUserDeviceAccess(accessParams);

    //    public List<DeviceUserAccess> GetUserDeviceAccess(int userID)
    //        => GetBAL().GetUserDeviceAccess(userID);

    //    // ── Logs ────────────────────────────────────────────────────────────────

    //    public void InsertDeviceLog(DeviceLog log)
    //        => GetBAL().InsertDeviceLog(log);

    //    public DataTable SearchLog(DeviceLogSearchRequest request)
    //        => GetBAL().SearchLog(request);

    //    // ── Device List / Search ─────────────────────────────────────────────────

    //    public DataTable SearchDevice(DeviceUserSearchRequest request)
    //        => GetBAL().SearchDevice(request);

    //    public DataTable SearchDeviceList(DeviceListSearchRequest request)
    //        => GetBAL().SearchDeviceList(request);

    //    // ── Settings / Module ────────────────────────────────────────────────────

    //    public Customer GetCustomerDetailsByID(int customerID)
    //        => GetBAL().GetCustomerDetailsByID(customerID);

    //    public bool UpdateCustomerData(AegentDataLibrary.DataModels.Customer customer)
    //        => GetBAL().UpdateCustomerData(customer);

    //    public ModuleFields GetModuleByCustomerID(int customerID)
    //        => GetBAL().GetModuleByCustomerID(customerID);

    //    public void SaveModuleFields(ModuleFields details)
    //        => GetBAL().SaveModuleFields(details);

    //    public bool SaveCustomerSettings(CustomerSettingsKey keyDetails)
    //        => GetBAL().SaveCustomerSettings(keyDetails);

    //    // ── Lookup ───────────────────────────────────────────────────────────────

    //    public List<Tag> GetFileTags(int customerID)
    //        => GetBAL().GetFileTags(customerID);

    //    public List<Groups> GetGroupsByType(int groupID, int customerID)
    //        => GetBAL().GetGroupsByType(groupID, customerID);

    //    // ── Live / Reserve ───────────────────────────────────────────────────────

    //    public List<DeviceDetails> GetLiveDevices(int customerID, int userID)
    //        => GetBAL().GetLiveDevices(customerID, userID);

    //    public List<ReserveGroup> Get_AllReserveGroup(int customerID)
    //        => GetBAL().Get_AllReserveGroup(customerID);

    //    // ── Error Log ────────────────────────────────────────────────────────────

    //    public void LogError(string message)
    //    {
    //        try { GetBAL().InsertDeviceLog(new DeviceLog { LogNotes = message, LogAction = "Error", UserID = AegentDataLibrary.DataModels.UserSession.UserID, LogDate = DateTime.Now }); }
    //        catch { }
    //    }

    //    // ── Private ──────────────────────────────────────────────────────────────

    //    private AegentVMS.WPF.BAL.AegentBusinessAccess GetBAL()
    //        => new AegentVMS.WPF.BAL.AegentBusinessAccess(_local, _remote, _hybrid);
    //}
}
