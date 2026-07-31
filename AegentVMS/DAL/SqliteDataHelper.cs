using AegentDataLibrary.DataModels;
using AegentVMS.Model;
using AegentDataLibrary.DataModels;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace AegentCamApp.DAL
{
    public class SqliteDataHelper
    {
        private readonly string _connectionString;
        private readonly SecurityFactory _securityFactory;

        public SqliteDataHelper()
        {
            string appDataPath1 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"App_data"); // Adjust the relative path as needed
            //string projectRoot = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName;

            //string appDataPath = Path.Combine(projectRoot, "App_data");
            //string dbFilePath = Path.Combine(appDataPath1, "Aegent.db");
            string dbFilePath = Path.Combine(appDataPath1, "Aegent.db");

            if (!File.Exists(dbFilePath))
            {
                SQLiteConnection.CreateFile(dbFilePath);
            }

            _connectionString = $"Data Source={dbFilePath};Version=3;";
            _securityFactory = new SecurityFactory();
        }

        public bool CheckIfUsernameExists(string username)
        {
            var query = "SELECT COUNT(1) FROM UserDetails WHERE Username = @Username";

            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Username", username);

                        var result = command.ExecuteScalar();
                        if (result != null && int.TryParse(result.ToString(), out int count))
                        {
                            return count > 0;
                        }
                        else
                        {
                            // Log or handle unexpected result
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log or handle the exception
                Console.WriteLine($"An error occurred: {ex.Message}");
                return false;
            }
        }

        public void InsertCustomerData(CustomerRegister customerRegister)
        {
            try
            {
                string username = customerRegister.userDetails.Username;
                string password = customerRegister.userDetails.Password;
                Guid saltGuid = Guid.NewGuid();
                string hashSalt = _securityFactory.Hash(password + saltGuid.ToString());

                customerRegister.userDetails.HashSalt = hashSalt;
                customerRegister.userLogin.SaltGuid = saltGuid.ToString();

                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    using (var transaction = connection.BeginTransaction())
                    {
                        try
                        {
                            using (var command = new SQLiteCommand(connection))
                            {
                                // Insert into Customer
                                command.CommandText = @"
                        INSERT INTO Customer 
                        (FirstName, LastName, Email, Phone, StreetAddress, City, State, Zip, TypeID, JobTitle, CreateDate, LastUpdate) 
                        VALUES 
                        (@FirstName, @LastName, @Email, @Phone, @StreetAddress, @City, @State, @Zip, @TypeID, @JobTitle, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP);
                        SELECT last_insert_rowid();";

                                command.Parameters.AddWithValue("@FirstName", customerRegister.customerDetails.FirstName);
                                command.Parameters.AddWithValue("@LastName", customerRegister.customerDetails.LastName);
                                command.Parameters.AddWithValue("@Email", customerRegister.customerDetails.Email);
                                command.Parameters.AddWithValue("@Phone", customerRegister.customerDetails.Phone);
                                command.Parameters.AddWithValue("@StreetAddress", customerRegister.customerDetails.StreetAddress);
                                command.Parameters.AddWithValue("@City", customerRegister.customerDetails.City);
                                command.Parameters.AddWithValue("@State", customerRegister.customerDetails.State);
                                command.Parameters.AddWithValue("@Zip", customerRegister.customerDetails.Zip);
                                command.Parameters.AddWithValue("@TypeID", customerRegister.customerDetails.TypeID);
                                command.Parameters.AddWithValue("@JobTitle", customerRegister.customerDetails.JobTitle);

                                customerRegister.customerDetails.CustomerID = Convert.ToInt32(command.ExecuteScalar());

                                // Insert into UserDetails
                                command.CommandText = @"
                        INSERT INTO UserDetails 
                        (CustomerID, FirstName, LastName, JobTitle, Phone, Email, StreetAddress, City, State, Zip, InternalNumber, Username, HashSalt, UserType, CreateDate, LastUpdate) 
                        VALUES 
                        (@CustomerID, @UserFirstName, @UserLastName, @UserJobTitle, @UserPhone, @UserEmail, @StreetAddress, @City, @State, @Zip, @InternalNumber, @Username, @HashSalt, @UserType, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP);
                        SELECT last_insert_rowid();";

                                command.Parameters.Clear();
                                command.Parameters.AddWithValue("@CustomerID", customerRegister.customerDetails.CustomerID);
                                command.Parameters.AddWithValue("@UserFirstName", customerRegister.userDetails.FirstName);
                                command.Parameters.AddWithValue("@UserLastName", customerRegister.userDetails.LastName);
                                command.Parameters.AddWithValue("@UserJobTitle", customerRegister.userDetails.JobTitle);
                                command.Parameters.AddWithValue("@UserPhone", customerRegister.userDetails.Phone);
                                command.Parameters.AddWithValue("@UserEmail", customerRegister.userDetails.Email);
                                command.Parameters.AddWithValue("@StreetAddress", customerRegister.userDetails.StreetAddress);
                                command.Parameters.AddWithValue("@City", customerRegister.userDetails.City);
                                command.Parameters.AddWithValue("@State", customerRegister.userDetails.State);
                                command.Parameters.AddWithValue("@Zip", customerRegister.userDetails.Zip);
                                command.Parameters.AddWithValue("@InternalNumber", customerRegister.userDetails.InternalNumber);
                                command.Parameters.AddWithValue("@Username", customerRegister.userDetails.Username);
                                command.Parameters.AddWithValue("@HashSalt", customerRegister.userDetails.HashSalt);
                                command.Parameters.AddWithValue("@UserType", customerRegister.userDetails.UserType);

                                customerRegister.userDetails.UserID = Convert.ToInt32(command.ExecuteScalar());

                                // Insert into UserLogin
                                command.CommandText = @"
                        INSERT INTO UserLogin 
                        (UserID, SaltGuid, CreateDate, LastUpdate) 
                        VALUES 
                        (@UserID, @SaltGuid, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP);";

                                command.Parameters.Clear();
                                command.Parameters.AddWithValue("@UserID", customerRegister.userDetails.UserID);
                                command.Parameters.AddWithValue("@SaltGuid", customerRegister.userLogin.SaltGuid);

                                command.ExecuteNonQuery();
                            }

                            transaction.Commit();
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                              AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                            commonService.LogError("Error occurred while inserting customer data: " + ex.Message);
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Critical error while handling transaction: " + ex.Message);
            }
        }

        public int RegisterDevice(Device device)
        {
            int deviceItemId = device.DeviceItemID;

            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    using (var transaction = connection.BeginTransaction()) // Start transaction
                    {
                        // Check if DeviceItemID already exists
                        string checkQuery = "SELECT DeviceItemID FROM Device WHERE DeviceItemID = @DeviceItemID";
                        using (var checkCommand = new SQLiteCommand(checkQuery, connection, transaction))
                        {
                            checkCommand.Parameters.AddWithValue("@DeviceItemID", device.DeviceItemID);
                            var existingId = checkCommand.ExecuteScalar();

                            if (existingId != null) // Device exists, perform update
                            {
                                string updateQuery = @"
                            UPDATE Device SET 
                                DeviceName = @DeviceName,
                                InternalID = @InternalID,
                                SerialNumber = @SerialNumber,
                                IsPortable = @IsPortable,
                                VideoFolder = @VideoFolder,
                                DeviceGroupID = @DeviceGroupID,
                                IsLiveFeed = @IsLiveFeed,
                                LastUpdate = CURRENT_TIMESTAMP
                            WHERE DeviceItemID = @DeviceItemID";

                                using (var updateCommand = new SQLiteCommand(updateQuery, connection, transaction))
                                {
                                    updateCommand.Parameters.AddWithValue("@DeviceItemID", device.DeviceItemID);
                                    updateCommand.Parameters.AddWithValue("@DeviceName", device.DeviceName);
                                    updateCommand.Parameters.AddWithValue("@InternalID", device.InternalID);
                                    updateCommand.Parameters.AddWithValue("@SerialNumber", device.SerialNumber);
                                    updateCommand.Parameters.AddWithValue("@IsPortable", device.IsPortable);
                                    updateCommand.Parameters.AddWithValue("@VideoFolder", device.VideoFolder);
                                    updateCommand.Parameters.AddWithValue("@DeviceGroupID", device.DeviceGroupID);
                                    updateCommand.Parameters.AddWithValue("@IsLiveFeed", device.IsLiveFeed);
                                    updateCommand.ExecuteNonQuery();
                                }

                                deviceItemId = device.DeviceItemID;
                            }
                            else // Insert new device
                            {
                                string insertQuery = @"
                            INSERT INTO Device (
                                DeviceID, DeviceTypeID, CustomerID, DisplayDeviceID, DeviceName, InternalID, 
                                SerialNumber, IsPortable, VideoFolder, IsActive, DeviceGroupID, IsLiveFeed, CreateDate, LastUpdate
                            ) VALUES (
                                @DeviceID, @DeviceTypeID, @CustomerID, @DisplayDeviceID, @DeviceName, @InternalID, 
                                @SerialNumber, @IsPortable, @VideoFolder, @IsActive, @DeviceGroupID, @IsLiveFeed, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP
                            );
                            SELECT last_insert_rowid();";

                                using (var insertCommand = new SQLiteCommand(insertQuery, connection, transaction))
                                {
                                    insertCommand.Parameters.AddWithValue("@DeviceID", device.DeviceID);
                                    insertCommand.Parameters.AddWithValue("@DeviceTypeID", device.DeviceTypeID);
                                    insertCommand.Parameters.AddWithValue("@CustomerID", device.CustomerID);
                                    insertCommand.Parameters.AddWithValue("@DisplayDeviceID", device.DisplayDeviceID);
                                    insertCommand.Parameters.AddWithValue("@DeviceName", device.DeviceName);
                                    insertCommand.Parameters.AddWithValue("@InternalID", device.InternalID);
                                    insertCommand.Parameters.AddWithValue("@SerialNumber", device.SerialNumber);
                                    insertCommand.Parameters.AddWithValue("@IsPortable", device.IsPortable);
                                    insertCommand.Parameters.AddWithValue("@VideoFolder", device.VideoFolder);
                                    insertCommand.Parameters.AddWithValue("@IsActive", device.IsActive);
                                    insertCommand.Parameters.AddWithValue("@DeviceGroupID", device.DeviceGroupID);
                                    insertCommand.Parameters.AddWithValue("@IsLiveFeed", device.IsLiveFeed);

                                    deviceItemId = Convert.ToInt32(insertCommand.ExecuteScalar()); // Get new ID
                                }
                            }
                        }

                        // Handle DeviceImports
                        if (device.IsAutoImport || device.IsLiveFeed)
                        {
                            string checkImportQuery = "SELECT COUNT(*) FROM DeviceImports WHERE DeviceItemID = @DeviceItemID";
                            using (var checkImportCommand = new SQLiteCommand(checkImportQuery, connection, transaction))
                            {
                                checkImportCommand.Parameters.AddWithValue("@DeviceItemID", deviceItemId);
                                int importCount = Convert.ToInt32(checkImportCommand.ExecuteScalar());

                                if (importCount > 0) // Update existing import
                                {
                                    string updateImportQuery = @"
                                UPDATE DeviceImports SET 
                                    RootFolder = @RootFolder, 
                                    DeviceFolder = @DeviceFolder, 
                                    LiveDetails = CASE WHEN @IsLiveFeed = 1 THEN @LiveDetails ELSE LiveDetails END
                                WHERE DeviceItemID = @DeviceItemID";

                                    using (var updateImportCommand = new SQLiteCommand(updateImportQuery, connection, transaction))
                                    {
                                        updateImportCommand.Parameters.AddWithValue("@DeviceItemID", deviceItemId);
                                        updateImportCommand.Parameters.AddWithValue("@RootFolder", device.RootFolder);
                                        updateImportCommand.Parameters.AddWithValue("@DeviceFolder", device.DeviceFolder);
                                        updateImportCommand.Parameters.AddWithValue("@IsLiveFeed", device.IsLiveFeed);
                                        updateImportCommand.Parameters.AddWithValue("@LiveDetails", device.IsLiveFeed ? device.LiveDetails : (object)DBNull.Value);
                                        updateImportCommand.ExecuteNonQuery();
                                    }
                                }
                                else // Insert new import
                                {
                                    string insertImportQuery = @"
                                INSERT INTO DeviceImports (CustomerID, DeviceItemID, RootFolder, DeviceFolder, IsActive, LiveDetails) 
                                VALUES (@CustomerID, @DeviceItemID, @RootFolder, @DeviceFolder, 1, @LiveDetails)";

                                    using (var insertImportCommand = new SQLiteCommand(insertImportQuery, connection, transaction))
                                    {
                                        insertImportCommand.Parameters.AddWithValue("@CustomerID", device.CustomerID);
                                        insertImportCommand.Parameters.AddWithValue("@DeviceItemID", deviceItemId);
                                        insertImportCommand.Parameters.AddWithValue("@RootFolder", device.RootFolder);
                                        insertImportCommand.Parameters.AddWithValue("@DeviceFolder", device.DeviceFolder);
                                        insertImportCommand.Parameters.AddWithValue("@LiveDetails", device.IsLiveFeed ? device.LiveDetails : (object)DBNull.Value);
                                        insertImportCommand.ExecuteNonQuery();
                                    }
                                }
                            }
                        }

                        transaction.Commit(); // Commit transaction
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"SQLite Error: {ex.Message}");
                return -1; // Return failure code
            }

            return deviceItemId; // Return inserted or updated ID
        }




        public List<string> GetDeviceFileNames(DeviceFileRequest device)
        {
            List<string> fileNames = new List<string>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();
                using (var command = new SQLiteCommand(connection))
                {
                    command.CommandText = @"
                    SELECT FileName
                    FROM DeviceFiles
                    WHERE DeviceItemID = @DeviceItemID AND CustomerID = @CustomerID AND UserID = @UserID AND IsActive = 1";

                    command.Parameters.AddWithValue("@DeviceItemID", device.DeviceItemID);
                    command.Parameters.AddWithValue("@CustomerID", device.CustomerID);
                    command.Parameters.AddWithValue("@UserID", device.UserID);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            fileNames.Add(reader["FileName"].ToString());
                        }
                    }
                }
            }

            return fileNames;
        }

        public DataTable GetUserOwnedDevicesByID(int CustomerID, int UserID)
        {
            var dt = new DataTable();
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    // Determine UserType
                    int userType = 0;
                    string userTypeQuery = "SELECT UserType FROM UserDetails WHERE UserID = @UserID;";

                    using (SQLiteCommand userTypeCmd = new SQLiteCommand(userTypeQuery, conn))
                    {
                        userTypeCmd.Parameters.AddWithValue("@UserID", UserID);
                        object result = userTypeCmd.ExecuteScalar();
                        userType = result != null ? Convert.ToInt32(result) : 0;
                    }

                    string sql;

                    if (userType == 4)  // Matching the original SQL Server logic
                    {
                        // UserType 4: Fetch all active devices for the customer
                        sql = @"SELECT 
                    d.DeviceItemID,
                    d.DeviceTypeID,
                    d.DeviceID,
                    d.DisplayDeviceID,
                    d.DeviceName,
                    d.InternalID,
                    d.SerialNumber,
                    d.IsPortable,
                    d.VideoFolder,
                    d.IsLiveFeed,
                    d.IsActive,
                    d.CreateDate,
                    d.LastUpdate
                FROM Device d
                WHERE d.IsActive = 1 
                AND d.CustomerID = @CustomerID;";
                    }
                    else
                    {
                        // Other UserTypes: Fetch only assigned devices
                        sql = @"SELECT 
                    d.DeviceItemID,
                    d.DeviceTypeID,
                    d.DeviceID,
                    d.DisplayDeviceID,
                    d.DeviceName,
                    d.InternalID,
                    d.SerialNumber,
                    d.IsPortable,
                    d.VideoFolder,
                    d.IsLiveFeed,
                    d.IsActive,
                    d.CreateDate,
                    d.LastUpdate
                FROM Device d
                INNER JOIN DeviceUser du ON du.DeviceItemID = d.DeviceItemID
                WHERE d.IsActive = 1
                AND du.EndDate IS NULL
                AND du.UserID = @UserID;";
                    }

                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerID", CustomerID);
                        cmd.Parameters.AddWithValue("@UserID", UserID);

                        using (SQLiteDataAdapter da = new SQLiteDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"SQLite Error: {ex.Message}");
            }

            return dt;
        }



        public DataTable SearchUserDeviceFileDetails(SearchVideoRequest request)
        {
            var dt = new DataTable();

            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    // Fetch UserType first
                    int userType = 0;
                    using (var cmdUserType = new SQLiteCommand("SELECT UserType FROM UserDetails WHERE UserID = @UserID", conn))
                    {
                        cmdUserType.Parameters.AddWithValue("@UserID", request.UserID);
                        var result = cmdUserType.ExecuteScalar();
                        userType = result != null ? Convert.ToInt32(result) : 0;
                    }

                    // Start building the main query
                    var sql = new StringBuilder(@"
                SELECT 
                    DF.FileID,
                    DF.FileName,
                    DF.FilePath,
                    DF.FileDate,
                    DF.IsReserve,
                    UD.FirstName || ' ' || UD.LastName AS FullName,
                    D.DeviceName,
                    DF.RestoreDate,
                    DF.FileLength,
                    D.DeviceTypeID
                FROM 
                    DeviceFiles DF
                JOIN 
                    UserDetails UD ON DF.UserID = UD.UserID
                JOIN 
                    Device D ON DF.DeviceItemID = D.DeviceItemID
                WHERE 1=1");

                    // Apply UserType logic
                    if (userType != 4)
                    {
                        sql.Append(" AND DF.UserID = @UserID");
                    }

                    // Append conditions dynamically
                    if (request.DateFrom.HasValue)
                        sql.Append(" AND DF.FileDate >= @DateFrom");
                    if (request.DateTo.HasValue)
                        sql.Append(" AND DF.FileDate <= @DateTo");
                    if (request.DeviceItemID.HasValue)
                        sql.Append(" AND DF.DeviceItemID = @DeviceItemID");
                    if (!string.IsNullOrEmpty(request.FileName))
                        sql.Append(" AND DF.FileName LIKE @FileName");
                    if (!string.IsNullOrEmpty(request.Tag))
                        sql.Append(" AND DF.Tag LIKE @Tag");
                    if (!string.IsNullOrEmpty(request.Notes))
                        sql.Append(" AND DF.Notes LIKE @Notes");
                    if (!string.IsNullOrEmpty(request.CustomField1))
                        sql.Append(" AND DF.CustomField1 LIKE @CustomField1");
                    if (!string.IsNullOrEmpty(request.CustomField2))
                        sql.Append(" AND DF.CustomField2 LIKE @CustomField2");
                    if (!string.IsNullOrEmpty(request.CustomField3))
                        sql.Append(" AND DF.CustomField3 LIKE @CustomField3");

                    using (var cmd = new SQLiteCommand(sql.ToString(), conn))
                    {
                        // Add parameters to avoid SQL injection
                        if (request.DateFrom.HasValue)
                            cmd.Parameters.AddWithValue("@DateFrom", request.DateFrom.Value);
                        if (request.DateTo.HasValue)
                            cmd.Parameters.AddWithValue("@DateTo", request.DateTo.Value);
                        if (request.UserID.HasValue)
                            cmd.Parameters.AddWithValue("@UserID", request.UserID.Value);
                        if (request.DeviceItemID.HasValue)
                            cmd.Parameters.AddWithValue("@DeviceItemID", request.DeviceItemID.Value);
                        if (!string.IsNullOrEmpty(request.FileName))
                            cmd.Parameters.AddWithValue("@FileName", $"%{request.FileName}%");
                        if (!string.IsNullOrEmpty(request.Tag))
                            cmd.Parameters.AddWithValue("@Tag", $"%{request.Tag}%");
                        if (!string.IsNullOrEmpty(request.Notes))
                            cmd.Parameters.AddWithValue("@Notes", $"%{request.Notes}%");
                        if (!string.IsNullOrEmpty(request.CustomField1))
                            cmd.Parameters.AddWithValue("@CustomField1", $"%{request.CustomField1}%");
                        if (!string.IsNullOrEmpty(request.CustomField2))
                            cmd.Parameters.AddWithValue("@CustomField2", $"%{request.CustomField2}%");
                        if (!string.IsNullOrEmpty(request.CustomField3))
                            cmd.Parameters.AddWithValue("@CustomField3", $"%{request.CustomField3}%");

                        // Add FileSize column before filling the DataTable
                        dt.Columns.Add("FileSize", typeof(string));

                        using (SQLiteDataAdapter da = new SQLiteDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }

                        // Calculate FileSize dynamically
                        foreach (DataRow row in dt.Rows)
                        {
                            if (row["FileLength"] != DBNull.Value)
                            {
                                long fileLength = Convert.ToInt64(row["FileLength"]);
                                double fileSizeInMB = Math.Round(fileLength / (1024.0 * 1024.0), 2);
                                row["FileSize"] = $"{fileSizeInMB} MB";
                            }
                            else
                            {
                                row["FileSize"] = "N/A";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                new CommonService(UserSession.isLocal, UserSession.isServer)
                    .LogError($"SearchUserDeviceFileDetails Error: {ex.Message} \n {ex.StackTrace}");
            }

            return dt;
        }


        public DataTable SearchDevice(DeviceUserSearchRequest request)
        {
            var dt = new DataTable();
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    string sql = @"SELECT 
                    DU.DeviceUserID,
                    D.DeviceItemID,
                    D.DisplayDeviceID,
                    D.DeviceName,
                    D.InternalID AS InternalNo,
                    UD.UserID,
                    UD.FirstName || ' ' || UD.LastName AS IssuedTo,
                    DU.StartDate,
                    DU.EndDate,
                    DU.IsActive
                   FROM 
                    DeviceUser DU
                   JOIN 
                    Device D ON DU.DeviceItemID = D.DeviceItemID
                   JOIN 
                    UserDetails UD ON DU.UserID = UD.UserID
                   WHERE 
                    (@DeviceName IS NULL OR D.DeviceName LIKE '%' || @DeviceName || '%')
                    AND (@InternalNo IS NULL OR D.InternalID LIKE '%' || @InternalNo || '%')
                    AND (@DisplayDeviceID IS NULL OR D.DisplayDeviceID LIKE '%' || @DisplayDeviceID || '%')
                    AND (@IsActive IS NULL OR DU.IsActive = @IsActive)
                    AND (@StartDate IS NULL OR DU.StartDate >= @StartDate)
                    AND (@EndDate IS NULL OR DU.EndDate <= @EndDate)";

                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@DeviceName", string.IsNullOrEmpty(request.DeviceName) ? (object)DBNull.Value : request.DeviceName);
                        cmd.Parameters.AddWithValue("@InternalNo", string.IsNullOrEmpty(request.InternalNo) ? (object)DBNull.Value : request.InternalNo);
                        cmd.Parameters.AddWithValue("@DisplayDeviceID", string.IsNullOrEmpty(request.DisplayDeviceID) ? (object)DBNull.Value : request.DisplayDeviceID);
                        cmd.Parameters.AddWithValue("@IsActive", request.IsActive.HasValue ? (object)request.IsActive.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@StartDate", request.StartDate.HasValue ? (object)request.StartDate.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@EndDate", request.EndDate.HasValue ? (object)request.EndDate.Value : DBNull.Value);

                        using (SQLiteDataAdapter da = new SQLiteDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"{ex.Message}");
            }

            return dt;
        }

        public DataTable SearchReserveGroup(SearchReserveGroupParameters parameters)
        {
            DataTable dt = new DataTable();

            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    // Get the UserType first
                    int userType = 0;
                    using (var userTypeCmd = new SQLiteCommand("SELECT UserType FROM UserDetails WHERE UserID = @UserID", conn))
                    {
                        userTypeCmd.Parameters.AddWithValue("@UserID", parameters.UserID > 0 ? (object)parameters.UserID : DBNull.Value);
                        var result = userTypeCmd.ExecuteScalar();
                        userType = result != null ? Convert.ToInt32(result) : 0;
                    }

                    string sql = @"
        SELECT 
            RG.ReserveGroupID,    
            RG.ReserveGroupName,    
            RG.UserID,    
            RG.Reason,    
            RG.ReferenceNo,    
            RG.Category,    
            RG.Location,    
            RG.CustomField1,    
            RG.CustomField2,    
            RG.CustomField3,    
            RGF.FileID,
            COALESCE(G.GroupName, '') AS CategoryName
        FROM 
            ReserveGroup RG
        INNER JOIN 
            ReserveGroupFile RGF ON RG.ReserveGroupID = RGF.ReserveGroupID
        INNER JOIN 
            DeviceFiles DF ON RGF.FileID = DF.FileID
        INNER JOIN 
            Device D ON DF.DeviceItemID = D.DeviceItemID
        LEFT JOIN 
            Groups G ON G.GroupID = RG.Category
        WHERE  
            DF.FileDate BETWEEN COALESCE(@DateFrom, '1902-01-01') AND COALESCE(@DateTo, '9999-01-01')
            AND (@ReserveGroupName IS NULL OR RG.ReserveGroupName LIKE '%' || @ReserveGroupName || '%')
            AND (@DeviceItemID IS NULL OR DF.DeviceItemID = @DeviceItemID)
            AND (@Reason IS NULL OR RG.Reason LIKE '%' || @Reason || '%')
            AND (@ReferenceNo IS NULL OR RG.ReferenceNo LIKE '%' || @ReferenceNo || '%')
            AND (@Category IS NULL OR RG.Category = @Category)
            AND (@Location IS NULL OR RG.Location LIKE '%' || @Location || '%')
            AND (@CustomField1 IS NULL OR RG.CustomField1 LIKE '%' || @CustomField1 || '%')
            AND (@CustomField2 IS NULL OR RG.CustomField2 LIKE '%' || @CustomField2 || '%')
            AND (@CustomField3 IS NULL OR RG.CustomField3 LIKE '%' || @CustomField3 || '%')";

                    // Add UserType check: If UserType != 4, filter by UserID
                    if (userType != 4)
                    {
                        sql += " AND RG.UserID = @UserID";
                    }

                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@DateFrom", parameters.FromReserveDate ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@DateTo", parameters.ToReserveDate ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@DeviceItemID", parameters.DeviceItemID > 0 ? (object)parameters.DeviceItemID : DBNull.Value);
                        cmd.Parameters.AddWithValue("@UserID", parameters.UserID > 0 ? (object)parameters.UserID : DBNull.Value);
                        cmd.Parameters.AddWithValue("@ReserveGroupName", !string.IsNullOrEmpty(parameters.ReserveGroupName) ? (object)parameters.ReserveGroupName : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Reason", !string.IsNullOrEmpty(parameters.Reason) ? (object)parameters.Reason : DBNull.Value);
                        cmd.Parameters.AddWithValue("@ReferenceNo", !string.IsNullOrEmpty(parameters.ReferenceNo) ? (object)parameters.ReferenceNo : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Category", parameters.Category > 0 ? (object)parameters.Category : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Location", !string.IsNullOrEmpty(parameters.Location) ? (object)parameters.Location : DBNull.Value);
                        cmd.Parameters.AddWithValue("@CustomField1", !string.IsNullOrEmpty(parameters.CustomField1) ? (object)parameters.CustomField1 : DBNull.Value);
                        cmd.Parameters.AddWithValue("@CustomField2", !string.IsNullOrEmpty(parameters.CustomField2) ? (object)parameters.CustomField2 : DBNull.Value);
                        cmd.Parameters.AddWithValue("@CustomField3", !string.IsNullOrEmpty(parameters.CustomField3) ? (object)parameters.CustomField3 : DBNull.Value);

                        using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                var common = new CommonService(UserSession.isLocal, UserSession.isServer);
                common.LogError($"Error fetching reserve group details: {ex.Message}");
            }

            return dt;
        }



        public DataTable SearchLog(DeviceLogSearchRequest request)
        {
            var dt = new DataTable();

            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    // Get UserType
                    int userType = 0;
                    using (var userTypeCmd = new SQLiteCommand("SELECT UserType FROM UserDetails WHERE UserID = @UserID", conn))
                    {
                        userTypeCmd.Parameters.AddWithValue("@UserID", request.UserID);
                        var result = userTypeCmd.ExecuteScalar();
                        if (result != null)
                        {
                            userType = Convert.ToInt32(result);
                        }
                    }

                    // Base SQL query
                    string sql = @"
                SELECT 
                    dl.LogType,
                    dl.LogDate,
                    dl.LogNotes,
                    ud.FirstName || ' ' || ud.LastName AS UserName
                FROM 
                    DeviceLog dl
                INNER JOIN 
                    UserDetails ud ON dl.UserID = ud.UserID
                INNER JOIN 
                    DeviceFiles df ON df.FileID = dl.FileID
                WHERE 
                    dl.LogDate BETWEEN COALESCE(@FromDate, '1902-01-01') AND COALESCE(@ToDate, '9999-01-01')
                    AND df.DeviceItemID = @DeviceItemID ";

                    // UserType check (replicating IF condition in SQL Server)
                    if (userType == 2)
                    {
                        sql += " AND dl.UserID = @UserID ";
                    }
                    else
                    {
                        sql += " AND (@UserID IS NULL OR dl.UserID = @UserID) ";
                    }

                    // Handling LogType filtering safely
                    if (request.LogTypesSelected != null && request.LogTypesSelected.Any())
                    {
                        var logTypeParams = request.LogTypesSelected
                            .Select((logType, index) => $"@LogType{index}")
                            .ToList();
                        sql += $" AND dl.LogType IN ({string.Join(",", logTypeParams)}) ";
                    }

                    sql += " ORDER BY dl.LogDate DESC;";

                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@FromDate", request.FromDate.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.Parameters.AddWithValue("@ToDate", request.ToDate.ToString("yyyy-MM-dd HH:mm:ss"));
                        cmd.Parameters.AddWithValue("@DeviceItemID", request.DeviceItemID);
                        cmd.Parameters.AddWithValue("@UserID", request.UserID);

                        // Add LogType parameters
                        if (request.LogTypesSelected != null && request.LogTypesSelected.Any())
                        {
                            for (int i = 0; i < request.LogTypesSelected.Count; i++)
                            {
                                cmd.Parameters.AddWithValue($"@LogType{i}", request.LogTypesSelected[i]);
                            }
                        }

                        using (var da = new SQLiteDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                var common = new CommonService(UserSession.isLocal, UserSession.isServer);
                common.LogError($"Error fetching search logs: {ex.Message}");
            }

            return dt;
        }


        public List<UserDeviceDto> GetUserDeviceDetails(int customerId, int userID)
        {
            try
            {
                var userDeviceDetails = new List<UserDeviceDto>();

                using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    string sql = @"
                SELECT 
                    ud.UserID,
                    ud.FirstName || ' ' || ud.LastName AS FullName,
                    d.DeviceItemID,
                    d.DeviceName
                FROM 
                    UserDetails ud
                INNER JOIN 
                    Device d ON d.CustomerID = ud.CustomerID
                WHERE 
                    d.IsActive = 1 
                    AND ud.UserID = @UserID";

                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerID", customerId);
                        cmd.Parameters.AddWithValue("@UserID", userID);

                        using (SQLiteDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var userDeviceDto = new UserDeviceDto
                                {
                                    UserID = Convert.ToInt32(reader["UserID"]),
                                    FullName = reader["FullName"].ToString() ?? "",
                                    DeviceItemID = Convert.ToInt32(reader["DeviceItemID"]),
                                    DeviceName = reader["DeviceName"].ToString() ?? ""
                                };

                                userDeviceDetails.Add(userDeviceDto);
                            }
                        }
                    }
                }

                return userDeviceDetails;
            }
            catch (Exception ex)
            {
                var common = new CommonService(UserSession.isLocal, UserSession.isServer);
                common.LogError($"Error fetching user device details: {ex.Message}");
                return new List<UserDeviceDto>(); // Return an empty list in case of error
            }
        }

        public void InsertDeviceFile(DeviceFiles fileDetails)
        {
            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                    INSERT INTO DeviceFiles (CustomerID, UserID, DeviceItemID, FileName, FileDate, FileType, FileLength, RestoreDate, IsReserve, ReserveDate, IsActive, FilePath)
                    VALUES (@CustomerID, @UserID, @DeviceItemID, @FileName, @FileDate, @FileType, @FileLength, @RestoreDate, @IsReserve, @ReserveDate, @IsActive, @FilePath)";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@CustomerID", fileDetails.CustomerID);
                        command.Parameters.AddWithValue("@UserID", fileDetails.UserID);
                        command.Parameters.AddWithValue("@DeviceItemID", fileDetails.DeviceItemID);
                        command.Parameters.AddWithValue("@FileName", fileDetails.FileName);
                        command.Parameters.AddWithValue("@FileDate", fileDetails.FileDate?.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.Parameters.AddWithValue("@FileType", fileDetails.FileType);
                        command.Parameters.AddWithValue("@FileLength", fileDetails.FileLength);
                        command.Parameters.AddWithValue("@RestoreDate", fileDetails.RestoreDate?.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.Parameters.AddWithValue("@IsReserve", fileDetails.IsReserve);
                        command.Parameters.AddWithValue("@ReserveDate", fileDetails.ReserveDate?.ToString("yyyy-MM-dd HH:mm:ss"));
                        command.Parameters.AddWithValue("@IsActive", fileDetails.IsActive);
                        command.Parameters.AddWithValue("@FilePath", fileDetails.FilePath);

                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "Failed to Insert DeviceFile: " + ex.Message
                };
                InsertErrorLog(errorLog);

                MessageBox.Show("An error occurred while inserting device file: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

            }

        }
        public UserLoginDetails ValidateUser(string username, string password)
        {
            try
            {
                var userLoginDetails = GetUserLoginDetails(username);

                if (userLoginDetails == null || string.IsNullOrEmpty(userLoginDetails.HashSalt) || string.IsNullOrEmpty(userLoginDetails.SaltGuid))
                {
                    return null;
                }

                string checkString = _securityFactory.Hash(password + userLoginDetails.SaltGuid);

                if (userLoginDetails.HashSalt == checkString)
                {
                    UserSession.UserType = userLoginDetails.UserType;
                    UserSession.CustomerID = userLoginDetails.CustomerID;
                    UserSession.UserID = userLoginDetails.UserID;
                    return userLoginDetails;
                }

                return null;
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"{ex.Message}");
                return null;
            }

        }

        public UserLoginDetails GetUserLoginDetails(string username)
        {
            try
            {
                UserLoginDetails userLoginDetails = null;

                using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    string sql = @"SELECT 
                            ud.UserID,
                            ud.CustomerID,
                            ud.HashSalt,
                            ul.SaltGuid,
                            ud.UserType
                       FROM 
                            UserDetails ud
                       INNER JOIN 
                            UserLogin ul ON ud.UserID = ul.UserID
                       WHERE 
                            ud.Username = @Username";

                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);

                        using (SQLiteDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                userLoginDetails = new UserLoginDetails
                                {
                                    UserID = Convert.ToInt32(reader["UserID"]),
                                    CustomerID = Convert.ToInt32(reader["CustomerID"]),
                                    HashSalt = reader["HashSalt"].ToString(),
                                    SaltGuid = reader["SaltGuid"].ToString(),
                                    UserType = Convert.ToInt32(reader["UserType"])
                                };
                            }
                        }
                    }
                }

                return userLoginDetails;

            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while gettings login details: " + ex.Message);
                return null;

            }

        }

        public void InsertFileReserve(ReserveVideoDetails details)
        {
            using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                using (SQLiteTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string insertQuery = "INSERT INTO FileReserve (FileID, Reason, ReferenceNo, Notes) VALUES (@FileID, @Reason, @ReferenceNo, @Notes)";
                        using (SQLiteCommand insertCmd = new SQLiteCommand(insertQuery, conn, transaction))
                        {
                            insertCmd.Parameters.AddWithValue("@FileID", details.FileID);
                            insertCmd.Parameters.AddWithValue("@Reason", details.Reason);
                            insertCmd.Parameters.AddWithValue("@ReferenceNo", details.Reference);
                            //insertCmd.Parameters.AddWithValue("@Notes", details.Notes);
                            insertCmd.ExecuteNonQuery();
                        }

                        string updateQuery = "UPDATE DeviceFiles SET IsReserve = 1 WHERE FileID = @FileID";
                        using (SQLiteCommand updateCmd = new SQLiteCommand(updateQuery, conn, transaction))
                        {
                            updateCmd.Parameters.AddWithValue("@FileID", details.FileID);
                            updateCmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        var errorLog = new ErrorLog
                        {
                            UserID = UserSession.UserID,
                            LogDate = DateTime.Now,
                            ErrorMessage = "Failed to reserve the file: " + ex.Message
                        };
                        InsertErrorLog(errorLog);

                        MessageBox.Show("An error occurred while reserving the file: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        public List<Tag> GetFileTags(int customerID)
        {
            List<Tag> tags = new List<Tag>();

            string query = "SELECT TagID, TagDesc FROM FileTags WHERE CustomerID = @CustomerID ORDER BY Sort;";

            using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (SQLiteDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            tags.Add(new Tag
                            {
                                TagID = reader.GetInt32(0),
                                TagDesc = reader.GetString(1)
                            });
                        }
                    }
                }
            }

            return tags;
        }



        public void GetVideoDetails(VideoDetails videoDetails)
        {
            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();

                    using (var command = new SQLiteCommand(
                        @"SELECT FileID, FileName, FilePath, CustomField1, CustomField2, CustomField3, Tag 
                  FROM DeviceFiles 
                  WHERE FileID = @FileID", connection))
                    {
                        command.Parameters.AddWithValue("@FileID", videoDetails.FileID);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                videoDetails.FileName = reader["FileName"]?.ToString() ?? "";
                                videoDetails.FilePath = reader["FilePath"]?.ToString() ?? "";
                                videoDetails.CustomField1 = reader["CustomField1"]?.ToString() ?? "";
                                videoDetails.CustomField2 = reader["CustomField2"]?.ToString() ?? "";
                                videoDetails.CustomField3 = reader["CustomField3"]?.ToString() ?? "";
                                videoDetails.TagID = reader["Tag"] != DBNull.Value ? Convert.ToInt32(reader["Tag"]) : 0;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Error occurred while getting video details: {ex.Message}");
                throw;
            }
        }


        public void InsertTag(string tagName)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        int nextSortValue;
                        const string selectSortQuery = "SELECT IFNULL(MAX(Sort), 0) + 1 FROM FileTags;";

                        using (var selectCommand = new SQLiteCommand(selectSortQuery, connection, transaction))
                        {
                            nextSortValue = Convert.ToInt32(selectCommand.ExecuteScalar());
                        }

                        const string insertTagQuery = "INSERT INTO FileTags (TagDesc, Sort) VALUES (@tagName, @sort);";
                        using (var insertCommand = new SQLiteCommand(insertTagQuery, connection, transaction))
                        {
                            insertCommand.Parameters.AddWithValue("@tagName", tagName);
                            insertCommand.Parameters.AddWithValue("@sort", nextSortValue);
                            insertCommand.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                          AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        common.LogError($"SQLite InsertTag Error: {ex.Message}");
                        throw;
                    }
                }
            }
        }

        public void UpdateVideoDetails(VideoDetails videoDetails)
        {
            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    using (var command = new SQLiteCommand(connection))
                    {
                        command.CommandText = @"
                UPDATE DeviceFiles
                SET 
                    CustomField1 = @p_CustomField1,
                    CustomField2 = @p_CustomField2,
                    CustomField3 = @p_CustomField3,
                    Tag = @p_Tag,
                    LastUpdate = DATETIME('now')
                WHERE FileID = @p_FileID;";

                        // Adding parameters
                        command.Parameters.AddWithValue("@p_CustomField1", videoDetails.CustomField1 ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@p_CustomField2", videoDetails.CustomField2 ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@p_CustomField3", videoDetails.CustomField3 ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@p_Tag", videoDetails.TagID);
                        command.Parameters.AddWithValue("@p_FileID", videoDetails.FileID);

                        // Execute the command
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError($"Error occurred while updating video details: {ex.Message}");
                throw;
            }
        }


        public bool IsCustomerTableEmpty()
        {
            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    string query = "SELECT COUNT(*) FROM Customer";
                    using (var command = new SQLiteCommand(query, connection))
                    {
                        long count = (long)command.ExecuteScalar();
                        return count == 0;
                    }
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
                var deviceCustomerDetails = new List<DeviceCustomerDetails>();

                using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    string sql = @"SELECT 
                            c.CustomerID,
                            c.FirstName || ' ' || c.LastName AS FullName,
                            d.DeviceItemID,
                            d.DeviceTypeID,
                            d.DeviceID,
                            d.DisplayDeviceID,
                            d.DeviceName,
                            d.InternalID,
                            d.SerialNumber,
                            d.IsActive
                           FROM 
                                Device d
                           INNER JOIN 
                                Customer c ON c.CustomerID = d.CustomerID
                           WHERE 
                                d.IsActive = 1
                                AND d.CustomerID = @CustomerID";

                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerID", customerId);

                        using (SQLiteDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var deviceCustomerDetail = new DeviceCustomerDetails
                                {
                                    CustomerID = Convert.ToInt32(reader["CustomerID"]),
                                    FullName = reader["FullName"].ToString(),
                                    DeviceItemID = Convert.ToInt32(reader["DeviceItemID"]),
                                    DeviceTypeID = Convert.ToInt32(reader["DeviceTypeID"]),
                                    DeviceID = reader["DeviceID"].ToString(),
                                    DisplayDeviceID = reader["DisplayDeviceID"].ToString(),
                                    DeviceName = reader["DeviceName"].ToString(),
                                    InternalID = reader["InternalID"].ToString(),
                                    SerialNumber = reader["SerialNumber"].ToString(),
                                    IsActive = Convert.ToBoolean(reader["IsActive"])
                                };

                                deviceCustomerDetails.Add(deviceCustomerDetail);
                            }
                        }
                    }
                }

                return deviceCustomerDetails;
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "An error occurred while retrieving customers device details: " + ex.Message
                };
                InsertErrorLog(errorLog);

                MessageBox.Show("An error occurred while retrieving customers device details: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return new List<DeviceCustomerDetails>(); // Return an empty list in case of error
            }

        }

        public void InsertDeviceLog(DeviceLog deviceLog)
        {
            string query = @"
                INSERT INTO DeviceLog (
                    UserID,
                    LogType,
                    LogDate,
                    LogNotes,
                    FileID
                )
                VALUES (
                    @UserID,
                    @LogType,
                    @LogDate,
                    @LogNotes,
                    @FileID
                );";

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();
                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@UserID", deviceLog.UserID);
                    command.Parameters.AddWithValue("@LogType", deviceLog.LogType);
                    command.Parameters.AddWithValue("@LogDate", deviceLog.LogDate.HasValue ? (object)deviceLog.LogDate.Value : DBNull.Value);
                    command.Parameters.AddWithValue("@LogNotes", deviceLog.LogNotes);
                    command.Parameters.AddWithValue("@FileID", deviceLog.FileID);
                    command.ExecuteNonQuery();
                }
            }
        }

        public void InsertDeviceUserAccess(DeviceUserAccessParams accessParams)
        {
            using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();

                string query = "INSERT INTO DeviceUserAccess (DeviceItemID, UserID, IsActive) " +
                               "VALUES (@DeviceItemID, @UserID, @IsActive)";

                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@DeviceItemID", accessParams.DeviceItemID);
                    cmd.Parameters.AddWithValue("@UserID", accessParams.UserID);
                    cmd.Parameters.AddWithValue("@IsActive", accessParams.IsActive ? 1 : 0);

                    cmd.ExecuteNonQuery();
                }
            }
        }

        public List<DeviceUserAccess> GetUserDeviceAccess(int userID)
        {
            var accessList = new List<DeviceUserAccess>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();
                using (var command = new SQLiteCommand("SELECT DeviceItemID FROM DeviceUserAccess WHERE UserID = @UserID", connection))
                {
                    command.Parameters.AddWithValue("@UserID", userID);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            accessList.Add(new DeviceUserAccess
                            {
                                DeviceItemID = reader.GetInt32(0) // Retrieve DeviceItemID
                            });
                        }
                    }
                }
            }

            return accessList;
        }

        public bool InsertUpdateDeviceUser(DeviceUserRequest request, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    // Step 1: Check for existing active record with NULL EndDate
                    using (SQLiteCommand checkCmd = new SQLiteCommand(conn))
                    {
                        checkCmd.CommandText = @"SELECT COUNT(1) 
                                         FROM DeviceUser 
                                         WHERE DeviceItemID = @DeviceItemID 
                                           AND UserID = @UserID 
                                           AND EndDate IS NULL";
                        checkCmd.Parameters.AddWithValue("@DeviceItemID", request.DeviceItemID);
                        checkCmd.Parameters.AddWithValue("@UserID", request.UserID);

                        int existingCount = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (existingCount > 0)
                        {
                            errorMessage = "Device is already issued to the user.";
                            return false; // Indicate failure to insert/update
                        }
                    }

                    // Step 2: Insert or Update based on DeviceUserID
                    using (SQLiteCommand cmd = new SQLiteCommand(conn))
                    {
                        if (request.DeviceUserID == null)
                        {
                            // Insert new record
                            cmd.CommandText = @"INSERT INTO DeviceUser (
                            DeviceItemID,
                            UserID,
                            StartDate,
                            EndDate,
                            IsActive
                        )
                        VALUES (
                            @DeviceItemID,
                            @UserID,
                            @StartDate,
                            @EndDate,
                            @IsActive
                        )";
                        }
                        else
                        {
                            // Update existing record
                            cmd.CommandText = @"UPDATE DeviceUser
                        SET 
                            EndDate = @EndDate,
                            LastUpdate = CURRENT_TIMESTAMP
                        WHERE 
                            DeviceUserID = @DeviceUserID";
                            cmd.Parameters.AddWithValue("@DeviceUserID", request.DeviceUserID);
                        }

                        cmd.Parameters.AddWithValue("@DeviceItemID", request.DeviceItemID);
                        cmd.Parameters.AddWithValue("@UserID", request.UserID);
                        cmd.Parameters.AddWithValue("@StartDate", request.StartDate);
                        cmd.Parameters.AddWithValue("@EndDate", (object)request.EndDate ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@IsActive", request.IsActive ? 1 : 0);

                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                errorMessage = "Database error: " + ex.Message;
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"{ex.Message}");
                return false;
            }
        }

        public IEnumerable<CustomerDto> SearchUser(CustomerSearchParameters searchParams)
        {
            List<CustomerDto> customers = new List<CustomerDto>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();
                string query = @"
            SELECT 
                c.CustomerID,
                c.FirstName || ' ' || c.LastName AS CompanyName, 
                u.FirstName || ' ' || u.LastName AS CustomerName, 
                c.Email,
                c.Phone,
                c.StreetAddress || ', ' || c.City || ', ' || c.State || ' ' || c.Zip AS Address,
                u.FirstName 
            FROM 
                Customer c
            LEFT JOIN 
                UserDetails u ON c.CustomerID = u.CustomerID
            WHERE 
                (@CustomerID IS NULL OR c.CustomerID = @CustomerID)";

                if (!string.IsNullOrEmpty(searchParams.CustomerName))
                {
                    query += " AND (u.FirstName || ' ' || u.LastName) LIKE @FullName";
                }
                if (!string.IsNullOrEmpty(searchParams.Email))
                {
                    query += " AND c.Email LIKE @Email";
                }
                if (!string.IsNullOrEmpty(searchParams.Phone))
                {
                    query += " AND c.Phone LIKE @Phone";
                }

                using (var command = new SQLiteCommand(query, connection))
                {
                    // Add parameters to the query
                    command.Parameters.AddWithValue("@CustomerID", (object)searchParams.CustomerID ?? DBNull.Value);

                    if (!string.IsNullOrEmpty(searchParams.CustomerName))
                        command.Parameters.AddWithValue("@FullName", "%" + searchParams.CustomerName + "%");
                    if (!string.IsNullOrEmpty(searchParams.Email))
                        command.Parameters.AddWithValue("@Email", "%" + searchParams.Email + "%");
                    if (!string.IsNullOrEmpty(searchParams.Phone))
                        command.Parameters.AddWithValue("@Phone", "%" + searchParams.Phone + "%");

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            customers.Add(new CustomerDto
                            {
                                companyName = reader.GetString(1),
                                customerName = reader.GetString(2),
                                email = reader.IsDBNull(3) ? null : reader.GetString(3),
                                phone = reader.IsDBNull(4) ? null : reader.GetString(4),
                                address = reader.IsDBNull(5) ? null : reader.GetString(5),
                                firstName = reader.GetString(6)
                            });
                        }
                    }
                }
            }

            return customers;
        }

        public void UpdateDeviceFile(DeviceFiles file)
        {
            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                        UPDATE DeviceFiles
                        SET FilePath = @FilePath,
                            RestoreDate = @RestoreDate
                        WHERE FileID = @FileID;";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@FileID", file.FileID);
                        command.Parameters.AddWithValue("@FilePath", file.FilePath);
                        command.Parameters.AddWithValue("@RestoreDate", file.RestoreDate);

                        command.ExecuteNonQuery();

                    }
                }
            }
            catch (Exception ex)
            {
                var errorLog = new ErrorLog
                {
                    UserID = UserSession.UserID,
                    LogDate = DateTime.Now,
                    ErrorMessage = "An error occurred while updating device file: " + ex.Message
                };
                InsertErrorLog(errorLog);

                MessageBox.Show("An error occurred while updating the device file: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        public IEnumerable<DictionaryEntry> GetDictionaryEntries()
        {
            var entries = new List<DictionaryEntry>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                var command = new SQLiteCommand("SELECT DictionaryEntryID, DictionaryEntryName, DictionaryEntrySort FROM DictionaryEntry", connection);

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var entry = new DictionaryEntry
                        {
                            DictionaryEntryID = reader.GetInt32(0),
                            DictionaryEntryName = reader.GetString(1),
                            DictionaryEntrySort = reader.GetInt32(2),
                        };
                        entries.Add(entry);
                    }
                }
            }

            return entries;
        }
        public void UpdateDevice(UpdateDeviceInfo deviceInfo)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string updateQuery = @"
                UPDATE Device 
                SET 
                    DeviceID = @DeviceID,
                    DisplayDeviceID = @DisplayDeviceID,
                    InternalID = @InternalID,
                    SerialNumber = @SerialNumber,
                    DeviceName = @DeviceName,
                    LastUpdate = CURRENT_TIMESTAMP  
                WHERE DeviceItemID = @DeviceItemID;";

                using (var command = new SQLiteCommand(updateQuery, connection))
                {
                    command.Parameters.AddWithValue("@DeviceID", deviceInfo.DeviceID);
                    command.Parameters.AddWithValue("@DisplayDeviceID", deviceInfo.DisplayDeviceID);
                    command.Parameters.AddWithValue("@InternalID", deviceInfo.InternalID);
                    command.Parameters.AddWithValue("@SerialNumber", deviceInfo.SerialNumber);
                    command.Parameters.AddWithValue("@DeviceName", deviceInfo.DeviceName);
                    command.Parameters.AddWithValue("@DeviceItemID", deviceInfo.DeviceItemID);

                    command.ExecuteNonQuery();
                }
            }
        }

        public void InsertErrorLog(ErrorLog errorLog)
        {
            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    using (var command = new SQLiteCommand(connection))
                    {
                        command.CommandText = @"
                        INSERT INTO ErrorLog (UserID, LogDate, ErrorMessage)
                        VALUES (@UserID, @LogDate, @ErrorMessage);";

                        command.Parameters.AddWithValue("@UserID", errorLog.UserID);
                        command.Parameters.AddWithValue("@LogDate", errorLog.LogDate);
                        command.Parameters.AddWithValue("@ErrorMessage", errorLog.ErrorMessage);
                        command.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                commonService.LogError("Error occurred while gettings login details: " + ex.Message);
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

        public void InsertNotes(NotesMaster details)
        {
            using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                using (SQLiteTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // Insert into NotesMaster
                        string insertNotesQuery = @"
                    INSERT INTO NotesMaster (UserID, Notes, NotesDate) 
                    VALUES (@UserID, @Notes, @NotesDate);
                    SELECT last_insert_rowid();"; // Retrieve the last inserted NotesID

                        int notesID;
                        using (SQLiteCommand insertCmd = new SQLiteCommand(insertNotesQuery, conn, transaction))
                        {
                            insertCmd.Parameters.AddWithValue("@UserID", details.UserID);
                            insertCmd.Parameters.AddWithValue("@Notes", details.Notes);
                            insertCmd.Parameters.AddWithValue("@NotesDate", DateTime.Now);

                            notesID = Convert.ToInt32(insertCmd.ExecuteScalar()); // Get last inserted ID
                        }

                        // Insert into DeviceFileNotes
                        string insertDeviceFileNotesQuery = @"
                    INSERT INTO DeviceFileNotes (FileID, NotesID) 
                    VALUES (@FileID, @NotesID);";

                        using (SQLiteCommand insertDeviceCmd = new SQLiteCommand(insertDeviceFileNotesQuery, conn, transaction))
                        {
                            insertDeviceCmd.Parameters.AddWithValue("@FileID", details.FileID);
                            insertDeviceCmd.Parameters.AddWithValue("@NotesID", notesID);
                            insertDeviceCmd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                          AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        common.LogError($"InsertNotes Error: {ex.Message} \n {ex.StackTrace}");
                    }
                }
            }
        }

        public List<NotesMaster> GetNotesByFileID(int fileID)
        {
            try
            {
                var notesMasterList = new List<NotesMaster>();

                using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    string sql = @"
                SELECT 
                    NM.NotesID,
                    DFN.FileID,
                    NM.Notes,
                    NM.NotesDate
                FROM 
                    NotesMaster NM
                INNER JOIN DeviceFileNotes DFN ON DFN.NotesID = NM.NotesID
                WHERE 
                    DFN.FileID = @FileID
                ORDER BY 
                    NM.CreateDate DESC";

                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@FileID", fileID);

                        using (SQLiteDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var notesList = new NotesMaster
                                {
                                    NotesID = Convert.ToInt32(reader["NotesID"]),
                                    FileID = Convert.ToInt32(reader["FileID"]),
                                    Notes = reader["Notes"].ToString(),
                                    NotesDate = Convert.ToDateTime(reader["NotesDate"]),
                                };

                                notesMasterList.Add(notesList);
                            }
                        }
                    }
                }

                return notesMasterList;
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"GetNotesByFileID Error: {ex.Message} \n {ex.StackTrace}");
                return new List<NotesMaster>(); // Return an empty list in case of error
            }
        }

        public DataTable GetDevicesByID(int CustomerID, int UserID)
        {
            var dt = new DataTable();
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    // Determine UserType
                    int userType = 0;
                    string userTypeQuery = "SELECT UserType FROM UserDetails WHERE UserID = @UserID;";

                    using (SQLiteCommand userTypeCmd = new SQLiteCommand(userTypeQuery, conn))
                    {
                        userTypeCmd.Parameters.AddWithValue("@UserID", UserID);
                        object result = userTypeCmd.ExecuteScalar();
                        userType = result != null ? Convert.ToInt32(result) : 0;
                    }

                    // Define SQL based on UserType
                    string sql;
                    if (userType == 4)
                    {
                        sql = @"SELECT 
                            d.DeviceItemID,
                            d.DeviceTypeID,
                            d.DeviceID,
                            d.DisplayDeviceID,
                            d.DeviceName,
                            d.InternalID,
                            d.SerialNumber,
                            d.IsActive
                        FROM Device d
                        WHERE d.CustomerID = @CustomerID
                        AND d.IsActive = 1;";
                    }
                    else
                    {
                        sql = @"SELECT 
                            d.DeviceItemID,
                            d.DeviceTypeID,
                            d.DeviceID,
                            d.DisplayDeviceID,
                            d.DeviceName,
                            d.InternalID,
                            d.SerialNumber,
                            d.IsActive
                        FROM Device d
                        INNER JOIN DeviceUserAccess DUA ON DUA.DeviceItemID = d.DeviceItemID
                        WHERE DUA.IsActive = 1
                        AND DUA.UserID = @UserID
                        AND d.CustomerID = @CustomerID
                        AND d.IsActive = 1;";
                    }

                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerID", CustomerID);
                        cmd.Parameters.AddWithValue("@UserID", UserID);

                        using (SQLiteDataAdapter da = new SQLiteDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"SQLite Error: {ex.Message}");
            }

            return dt;
        }

        public List<UserDto> GetUsers(int CustomerID)
        {
            var dt = new DataTable();
            List<UserDto> users = new List<UserDto>();
            try
            {
                using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    string sql = @" SELECT 
                    UD.UserID,
                    UD.FirstName || ' ' || UD.LastName AS FullName 
                FROM 
                    UserDetails UD
                WHERE 
                    UD.CustomerID = @CustomerID";

                    using (SQLiteCommand cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@CustomerID", CustomerID);
                        using (SQLiteDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var userDto = new UserDto
                                {
                                    FullName = Convert.ToString(reader["FullName"]),
                                    UserID = Convert.ToInt32(reader["UserID"]),
                                };

                                users.Add(userDto);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"{ex.Message}");
            }

            return users;
        }

        public IEnumerable<CustomerDto> GetLoginUserDetails(LoginUserDetails loginUser)
        {
            List<CustomerDto> customers = new List<CustomerDto>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();
                string query = @"
            SELECT 
                c.CustomerID,
                c.FirstName || ' ' || c.LastName AS CompanyName, 
                u.FirstName || ' ' || u.LastName AS CustomerName, 
                c.Email,
                c.Phone,
                c.StreetAddress || ', ' || c.City || ', ' || c.State || ' ' || c.Zip AS Address,
                u.FirstName 
            FROM 
                Customer c
            INNER JOIN 
                UserDetails u ON c.CustomerID = u.CustomerID
            WHERE 
               c.CustomerID = @CustomerID AND u.UserID=@UserID";


                using (var command = new SQLiteCommand(query, connection))
                {
                    // Add parameters to the query
                    command.Parameters.AddWithValue("@CustomerID", (object)loginUser.CustomerID ?? DBNull.Value);
                    command.Parameters.AddWithValue("@UserID", (object)loginUser.UserID ?? DBNull.Value);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            customers.Add(new CustomerDto
                            {
                                companyName = reader.GetString(1),
                                customerName = reader.GetString(2),
                                email = reader.IsDBNull(3) ? null : reader.GetString(3),
                                phone = reader.IsDBNull(4) ? null : reader.GetString(4),
                                address = reader.IsDBNull(5) ? null : reader.GetString(5),
                                firstName = reader.GetString(6)
                            });
                        }
                    }
                }
            }

            return customers;
        }

        public void DeleteUserDeviceAccess(int userID, List<int> deviceItemIDs)
        {
            using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();

                string query = "DELETE FROM DeviceUserAccess WHERE UserID = @UserID AND DeviceItemID IN (" +
                                string.Join(",", deviceItemIDs.Select(id => $"'{id}'")) + ")";

                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", userID);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public bool ValidateUserNameEmail(string UserName, string UserEmail)
        {
            var query = "SELECT COUNT(1) FROM UserDetails WHERE Username = @Username AND Email = @UserEmail";

            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Username", UserName);

                        command.Parameters.AddWithValue("@UserEmail", UserEmail);

                        var result = command.ExecuteScalar();
                        if (result != null && int.TryParse(result.ToString(), out int count))
                        {
                            return count > 0;
                        }
                        else
                        {
                            // Log or handle unexpected result
                            return false;
                        }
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


        public bool UpdateUserPassword(UpdateUserPassword UserDetails)
        {
            try
            {
                string userName = UserDetails.UserName;
                string passWord = UserDetails.PassWord;
                string userEmail = UserDetails.UserEmail;

                Guid saltGuid = Guid.NewGuid();
                string hashSalt = _securityFactory.Hash(passWord + saltGuid.ToString());

                UserDetails.HashSalt = hashSalt;
                UserDetails.SaltGuid = saltGuid.ToString();

                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    using (var command = new SQLiteCommand(connection))
                    {
                        command.CommandText = @"
                            UPDATE UserDetails
                            SET 
                                HashSalt = @p_HashSalt
                            WHERE 
                                Username = @p_UserName AND Email= @p_Email";

                        // Adding parameters
                        command.Parameters.AddWithValue("@p_HashSalt", UserDetails.HashSalt);

                        command.Parameters.AddWithValue("@p_UserName", userName);
                        command.Parameters.AddWithValue("@p_PassWord", passWord);
                        command.Parameters.AddWithValue("@p_Email", userEmail);

                        // Execute the command
                        command.ExecuteNonQuery();

                        command.CommandText = @"
                        SELECT UserID FROM UserDetails
                        WHERE Username = @p_UserName AND Email = @p_Email";
                        command.Parameters.Clear();
                        command.Parameters.AddWithValue("@p_UserName", userName);
                        command.Parameters.AddWithValue("@p_Email", userEmail);

                        var UserID = command.ExecuteScalar();
                        command.Parameters.Clear();
                        command.CommandText = @"
                            UPDATE UserLogin
                            SET 
                                SaltGuid = @p_SaltGuid
                            WHERE 
                                UserID = @p_UserID";
                        command.Parameters.Clear();
                        // Adding parameters
                        command.Parameters.AddWithValue("@p_UserID", UserID);
                        command.Parameters.AddWithValue("@p_SaltGuid", UserDetails.SaltGuid);

                        // Execute the command
                        command.ExecuteNonQuery();
                        return true;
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

        public IEnumerable<DictionaryEntry> GetAllCameraType()
        {
            var entries = new List<DictionaryEntry>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string query = "SELECT DictionaryEntryID, DictionaryEntryName, DictionaryEntrySort " +
                               "FROM DictionaryEntry " +
                               "WHERE Category = 'Device Type' " +
                               "ORDER BY DictionaryEntrySort";

                using (var command = new SQLiteCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var entry = new DictionaryEntry
                        {
                            DictionaryEntryID = reader.GetInt32(0),
                            DictionaryEntryName = reader.GetString(1),
                            DictionaryEntrySort = reader.GetInt32(2),
                        };
                        entries.Add(entry);
                    }
                }
            }

            return entries;
        }


        public void SaveGroup(string groupName, int groupTypeID)
        {
            int CustomerID = UserSession.CustomerID;
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                using (var transaction = connection.BeginTransaction()) // Start transaction
                {
                    try
                    {
                        // Get the next Sort value based on GroupTypeID
                        string selectSortQuery = "SELECT COALESCE(MAX(Sort), 0) + 1 FROM Groups WHERE GroupTypeID = @GroupTypeID;";
                        int nextSortValue;

                        using (var selectCommand = new SQLiteCommand(selectSortQuery, connection, transaction))
                        {
                            selectCommand.Parameters.AddWithValue("@GroupTypeID", groupTypeID);
                            nextSortValue = Convert.ToInt32(selectCommand.ExecuteScalar());
                        }

                        // Insert new group
                        string insertGroupQuery = "INSERT INTO Groups (GroupName, Sort, GroupTypeID, CustomerID) VALUES (@GroupName, @Sort, @GroupTypeID, @CustomerID);";
                        using (var insertCommand = new SQLiteCommand(insertGroupQuery, connection, transaction))
                        {
                            insertCommand.Parameters.AddWithValue("@GroupName", groupName);
                            insertCommand.Parameters.AddWithValue("@Sort", nextSortValue);
                            insertCommand.Parameters.AddWithValue("@GroupTypeID", groupTypeID);
                            insertCommand.Parameters.AddWithValue("@CustomerID", CustomerID);

                            insertCommand.ExecuteNonQuery();
                        }

                        transaction.Commit(); // Commit the transaction
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback(); // Rollback in case of error

                          AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        common.LogError($"Error inserting group into SQLite: {ex.Message}");

                        throw; // Re-throw the exception for higher-level handling
                    }
                }
            }
        }


        public List<DataContracts.Groups> GetGroupsByType(int groupTypeID, int customerID)
        {
            List<DataContracts.Groups> groups = new List<DataContracts.Groups>();

            string query = "SELECT GroupID, GroupName, Sort FROM Groups WHERE GroupTypeID = @GroupTypeID AND CustomerID = @CustomerID ORDER BY Sort;";

            using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@GroupTypeID", groupTypeID);
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (SQLiteDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            groups.Add(new DataContracts.Groups
                            {
                                GroupID = reader.GetInt32(0),
                                GroupName = reader.GetString(1),
                                Sort = reader.GetInt32(2)
                            });
                        }
                    }
                }
            }

            return groups;
        }


        public List<DataContracts.DeviceDetails> GetDevices(int customerID)
        {
            List<DataContracts.DeviceDetails> devices = new List<DataContracts.DeviceDetails>();

            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                SELECT DeviceItemID, DeviceID, DeviceName, DeviceGroupID 
                FROM Device 
                WHERE CustomerID = @CustomerID;";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@CustomerID", customerID);

                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                devices.Add(new DataContracts.DeviceDetails
                                {
                                    DeviceItemID = reader.GetInt32(0),
                                    DeviceID = reader.GetString(1),
                                    DeviceName = reader.GetString(2),
                                    GroupID = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3) // Handles NULL GroupID
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"SQLite Error: {ex.Message}");
            }

            return devices;
        }
        public DeviceItemInfo GetDeviceItemInfo(int deviceItemID)
        {
            DeviceItemInfo deviceInfo = null;

            try
            {
                using (var connection = new SQLiteConnection(_connectionString))
                {
                    connection.Open();
                    string query = @"
                SELECT 
                    DE.DeviceItemID,
                    DE.DeviceID,
                    DE.DeviceGroupID,
                    DE.DeviceTypeID,
                    DE.DisplayDeviceID,
                    DE.DeviceName,
                    DE.SerialNumber,
                    DE.InternalID,
                    DE.IsLiveFeed,
                    DI.RootFolder,
                    DI.DeviceFolder,
                    DI.LiveDetails
                FROM Device DE
                LEFT JOIN DeviceImports DI ON DE.DeviceItemID = DI.DeviceItemID
                WHERE DE.DeviceItemID = @DeviceItemID;";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@DeviceItemID", deviceItemID);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read()) // Read first row if available
                            {
                                deviceInfo = new DeviceItemInfo
                                {
                                    DeviceItemID = reader.GetInt32(0),
                                    DeviceID = reader.GetString(1),
                                    DeviceGroupID = reader.IsDBNull(2) ? (int?)null : reader.GetInt32(2),
                                    DeviceTypeID = reader.GetInt32(3),
                                    DisplayDeviceID = reader.GetString(4),
                                    DeviceName = reader.GetString(5),
                                    SerialNumber = reader.GetString(6),
                                    InternalID = reader.GetString(7),
                                    IsLiveFeed = reader.GetBoolean(8),
                                    RootFolder = reader.IsDBNull(9) ? null : reader.GetString(9),
                                    DeviceFolder = reader.IsDBNull(10) ? null : reader.GetString(10),
                                    LiveDetails = reader.IsDBNull(10) ? null : reader.GetString(11)
                                };
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"SQLite Error: {ex.Message}");
            }

            return deviceInfo;
        }
        public List<ReserveGroup> Get_AllReserveGroup(int CustomerID)
        {
            List<ReserveGroup> groups = new List<ReserveGroup>();

            using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();

                string query = @"
            SELECT 
                ReserveGroupID, 
                ReserveGroupName
            FROM 
                ReserveGroup
         
            ORDER BY CreateDate DESC;"; // Assuming 'CreateDate' is the correct column name in SQLite

                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    using (SQLiteDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            groups.Add(new ReserveGroup
                            {
                                ReserveGroupID = Convert.ToInt32(reader["ReserveGroupID"]),
                                ReserveGroupName = reader["ReserveGroupName"].ToString()
                            });
                        }
                    }
                }
            }

            return groups;
        }
        public void Get_ReserveGroupByFileID(ReserveGroupResponse objReserveGroup, int FileID)
        {
            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"SELECT 
                                RG.ReserveGroupID,
                                RG.ReserveGroupName,
                                RG.UserID,
                                RG.Reason,
                                RG.ReferenceNo,
                                RG.Category,
                                RG.Location,
                                RG.CustomField1,
                                RG.CustomField2,
                                RG.CustomField3
                             FROM ReserveGroup RG
                             INNER JOIN ReserveGroupFile RGF ON RGF.ReserveGroupID = RG.ReserveGroupID
                             WHERE RGF.FileID = @FileID";

                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FileID", FileID);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) // Assuming one result, otherwise use while(reader.Read())
                            {
                                objReserveGroup.ReserveGroupID = reader.GetInt32(reader.GetOrdinal("ReserveGroupID"));
                                objReserveGroup.ReserveGroupName = reader.GetString(reader.GetOrdinal("ReserveGroupName"));
                                objReserveGroup.UserID = reader.GetInt32(reader.GetOrdinal("UserID"));
                                objReserveGroup.Reason = reader.GetString(reader.GetOrdinal("Reason"));
                                objReserveGroup.ReferenceNo = reader.GetString(reader.GetOrdinal("ReferenceNo"));
                                objReserveGroup.Category = reader.GetInt32(reader.GetOrdinal("Category"));
                                objReserveGroup.Location = reader.GetString(reader.GetOrdinal("Location"));
                                objReserveGroup.CustomField1 = reader.IsDBNull(reader.GetOrdinal("CustomField1")) ? null : reader.GetString(reader.GetOrdinal("CustomField1"));
                                objReserveGroup.CustomField2 = reader.IsDBNull(reader.GetOrdinal("CustomField2")) ? null : reader.GetString(reader.GetOrdinal("CustomField2"));
                                objReserveGroup.CustomField3 = reader.IsDBNull(reader.GetOrdinal("CustomField3")) ? null : reader.GetString(reader.GetOrdinal("CustomField3"));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"{ex.Message}");
            }
        }
        public void Get_ReserveGroupByID(ReserveGroupResponse objReserveGroup, int ReserveGroupID)
        {
            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();
                    string query = @"SELECT 
                                ReserveGroupID,
                                ReserveGroupName,
                                UserID,
                                Reason,
                                ReferenceNo,
                                Category,
                                Location,
                                CustomField1,
                                CustomField2,
                                CustomField3
                             FROM ReserveGroup
                             WHERE ReserveGroupID = @ReserveGroupID";

                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ReserveGroupID", ReserveGroupID);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read()) // Assuming only one result
                            {
                                objReserveGroup.ReserveGroupID = reader.GetInt32(reader.GetOrdinal("ReserveGroupID"));
                                objReserveGroup.ReserveGroupName = reader.GetString(reader.GetOrdinal("ReserveGroupName"));
                                objReserveGroup.UserID = reader.GetInt32(reader.GetOrdinal("UserID"));
                                objReserveGroup.Reason = reader.GetString(reader.GetOrdinal("Reason"));
                                objReserveGroup.ReferenceNo = reader.GetString(reader.GetOrdinal("ReferenceNo"));
                                objReserveGroup.Category = reader.GetInt32(reader.GetOrdinal("Category"));
                                objReserveGroup.Location = reader.GetString(reader.GetOrdinal("Location"));
                                objReserveGroup.CustomField1 = reader.IsDBNull(reader.GetOrdinal("CustomField1")) ? null : reader.GetString(reader.GetOrdinal("CustomField1"));
                                objReserveGroup.CustomField2 = reader.IsDBNull(reader.GetOrdinal("CustomField2")) ? null : reader.GetString(reader.GetOrdinal("CustomField2"));
                                objReserveGroup.CustomField3 = reader.IsDBNull(reader.GetOrdinal("CustomField3")) ? null : reader.GetString(reader.GetOrdinal("CustomField3"));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                  AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                common.LogError($"{ex.Message}");
            }
        }
        public void SaveReserveGroup(ReserveGroupRequest details)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                using (var transaction = connection.BeginTransaction()) // Start transaction
                {
                    try
                    {
                        int? reserveGroupID = details.ReserveGroupID;

                        if (reserveGroupID > 0)
                        {
                            // Check if ReserveGroup exists for the given CustomerID
                            string checkGroupQuery = "SELECT COUNT(1) FROM ReserveGroup WHERE ReserveGroupID = @ReserveGroupID AND CustomerID = @CustomerID;";
                            using (var checkCmd = new SQLiteCommand(checkGroupQuery, connection, transaction))
                            {
                                checkCmd.Parameters.AddWithValue("@ReserveGroupID", reserveGroupID);
                                checkCmd.Parameters.AddWithValue("@CustomerID", details.CustomerID);
                                int exists = Convert.ToInt32(checkCmd.ExecuteScalar());

                                if (exists > 0)
                                {
                                    // Update existing ReserveGroup
                                    string updateGroupQuery = @"
                            UPDATE ReserveGroup
                            SET ReserveGroupName = @ReserveGroupName,
                                UserID = @UserID,
                                Reason = @Reason,
                                ReferenceNo = @ReferenceNo,
                                Category = @Category,
                                Location = @Location,
                                CustomField1 = @CustomField1,
                                CustomField2 = @CustomField2,
                                CustomField3 = @CustomField3,
                                LastUpdate = CURRENT_TIMESTAMP
                            WHERE ReserveGroupID = @ReserveGroupID AND CustomerID = @CustomerID;";

                                    using (var updateCmd = new SQLiteCommand(updateGroupQuery, connection, transaction))
                                    {
                                        updateCmd.Parameters.AddWithValue("@ReserveGroupName", details.ReserveGroupName);
                                        updateCmd.Parameters.AddWithValue("@UserID", details.UserID);
                                        updateCmd.Parameters.AddWithValue("@Reason", details.Reason);
                                        updateCmd.Parameters.AddWithValue("@ReferenceNo", details.ReferenceNo);
                                        updateCmd.Parameters.AddWithValue("@Category", details.Category);
                                        updateCmd.Parameters.AddWithValue("@Location", details.Location);
                                        updateCmd.Parameters.AddWithValue("@CustomField1", details.CustomField1);
                                        updateCmd.Parameters.AddWithValue("@CustomField2", details.CustomField2);
                                        updateCmd.Parameters.AddWithValue("@CustomField3", details.CustomField3);
                                        updateCmd.Parameters.AddWithValue("@ReserveGroupID", reserveGroupID);
                                        updateCmd.Parameters.AddWithValue("@CustomerID", details.CustomerID);

                                        updateCmd.ExecuteNonQuery();
                                    }
                                }
                                else
                                {
                                    throw new Exception("ReserveGroupID not found for update.");
                                }
                            }
                        }
                        else
                        {
                            // Insert new ReserveGroup
                            string insertGroupQuery = @"
                    INSERT INTO ReserveGroup 
                    (ReserveGroupName, CustomerID, UserID, Reason, ReferenceNo, Category, Location, CustomField1, CustomField2, CustomField3) 
                    VALUES 
                    (@ReserveGroupName, @CustomerID, @UserID, @Reason, @ReferenceNo, @Category, @Location, @CustomField1, @CustomField2, @CustomField3);
                    SELECT last_insert_rowid();";

                            using (var insertCmd = new SQLiteCommand(insertGroupQuery, connection, transaction))
                            {
                                insertCmd.Parameters.AddWithValue("@ReserveGroupName", details.ReserveGroupName);
                                insertCmd.Parameters.AddWithValue("@CustomerID", details.CustomerID);
                                insertCmd.Parameters.AddWithValue("@UserID", details.UserID);
                                insertCmd.Parameters.AddWithValue("@Reason", details.Reason);
                                insertCmd.Parameters.AddWithValue("@ReferenceNo", details.ReferenceNo);
                                insertCmd.Parameters.AddWithValue("@Category", details.Category);
                                insertCmd.Parameters.AddWithValue("@Location", details.Location);
                                insertCmd.Parameters.AddWithValue("@CustomField1", details.CustomField1);
                                insertCmd.Parameters.AddWithValue("@CustomField2", details.CustomField2);
                                insertCmd.Parameters.AddWithValue("@CustomField3", details.CustomField3);

                                reserveGroupID = Convert.ToInt32(insertCmd.ExecuteScalar());
                            }
                        }

                        // Handle ReserveGroupFile mapping
                        string checkFileQuery = "SELECT COUNT(1) FROM ReserveGroupFile WHERE FileID = @FileID;";
                        using (var checkFileCmd = new SQLiteCommand(checkFileQuery, connection, transaction))
                        {
                            checkFileCmd.Parameters.AddWithValue("@FileID", details.FileID);
                            int fileExists = Convert.ToInt32(checkFileCmd.ExecuteScalar());

                            if (fileExists > 0)
                            {
                                // Update ReserveGroupFile
                                string updateFileQuery = @"
                        UPDATE ReserveGroupFile
                        SET ReserveGroupID = @ReserveGroupID,
                            LastUpdate = CURRENT_TIMESTAMP
                        WHERE FileID = @FileID;";

                                using (var updateFileCmd = new SQLiteCommand(updateFileQuery, connection, transaction))
                                {
                                    updateFileCmd.Parameters.AddWithValue("@ReserveGroupID", reserveGroupID);
                                    updateFileCmd.Parameters.AddWithValue("@FileID", details.FileID);
                                    updateFileCmd.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                // Insert into ReserveGroupFile
                                string insertFileQuery = @"
                        INSERT INTO ReserveGroupFile (ReserveGroupID, FileID) 
                        VALUES (@ReserveGroupID, @FileID);";

                                using (var insertFileCmd = new SQLiteCommand(insertFileQuery, connection, transaction))
                                {
                                    insertFileCmd.Parameters.AddWithValue("@ReserveGroupID", reserveGroupID);
                                    insertFileCmd.Parameters.AddWithValue("@FileID", details.FileID);
                                    insertFileCmd.ExecuteNonQuery();
                                }
                            }
                        }

                        // Update DeviceFiles table
                        string updateDeviceFileQuery = @"
                UPDATE DeviceFiles
                SET IsReserve = 1,
                    LastUpdate = CURRENT_TIMESTAMP
                WHERE FileID = @FileID;";

                        using (var updateDeviceCmd = new SQLiteCommand(updateDeviceFileQuery, connection, transaction))
                        {
                            updateDeviceCmd.Parameters.AddWithValue("@FileID", details.FileID);
                            updateDeviceCmd.ExecuteNonQuery();
                        }

                        transaction.Commit(); // Commit the transaction
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback(); // Rollback on error

                          AegentBusinessAccess commonService = new AegentBusinessAccess(UserSession.isLocalServer, UserSession.isRemoteServer, UserSession.isHybridServer);
                        common.LogError($"Error saving ReserveGroup in SQLite: {ex.Message}");

                        throw;
                    }
                }
            }
        }
        public async Task<IEnumerable<ReserveGroupNotes>> GetNotesByReserveGroupID(int ReserveGroupID)
        {
            var notesList = new List<ReserveGroupNotes>();

            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    string sql = @"
            SELECT 
                NM.NotesID,
                RGN.ReserveGroupID,
                NM.Notes,
                NM.NotesDate
            FROM 
                NotesMaster NM
            INNER JOIN 
                ReserveGroupNotes RGN ON RGN.NotesID = NM.NotesID
            WHERE 
                RGN.ReserveGroupID = @ReserveGroupID
            ORDER BY 
                NM.CreateDate DESC";

                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ReserveGroupID", ReserveGroupID);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                notesList.Add(new ReserveGroupNotes
                                {
                                    NotesID = reader.GetInt32(0),
                                    ReserveGroupID = reader.GetInt32(1),
                                    Notes = reader.GetString(2),
                                    NotesDate = reader.GetDateTime(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                var common = new CommonService(UserSession.isLocal, UserSession.isServer);
                common.LogError($"Error fetching notes for ReserveGroupID {ReserveGroupID}: {ex.Message}");
            }

            return notesList;
        }
        public bool SaveReserveNotes(ReserveGroupNotes request)
        {
            bool isSuccess = false;

            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();
                    using (var transaction = conn.BeginTransaction()) // Start transaction
                    {
                        try
                        {
                            // Insert into NotesMaster
                            string insertNotesSql = @"
                    INSERT INTO NotesMaster (UserID, Notes, NotesDate)
                    VALUES (@UserID, @Notes, @NotesDate);
                    SELECT last_insert_rowid();"; // SQLite way to get last inserted ID

                            int notesID;
                            using (var cmd = new SQLiteCommand(insertNotesSql, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@UserID", request.UserID);
                                cmd.Parameters.AddWithValue("@Notes", request.Notes);
                                cmd.Parameters.AddWithValue("@NotesDate", DateTime.Now);
                                notesID = Convert.ToInt32(cmd.ExecuteScalar());
                            }

                            // Insert into ReserveGroupNotes
                            string insertReserveNotesSql = @"
                    INSERT INTO ReserveGroupNotes (ReserveGroupID, NotesID)
                    VALUES (@ReserveGroupID, @NotesID);";

                            using (var cmd = new SQLiteCommand(insertReserveNotesSql, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@ReserveGroupID", request.ReserveGroupID);
                                cmd.Parameters.AddWithValue("@NotesID", notesID);
                                cmd.ExecuteNonQuery();
                            }

                            transaction.Commit(); // Commit transaction
                            isSuccess = true;
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback(); // Rollback in case of error
                            var common = new CommonService(UserSession.isLocal, UserSession.isServer);
                            common.LogError($"Error saving reserve notes: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                var common = new CommonService(UserSession.isLocal, UserSession.isServer);
                common.LogError($"Database connection error: {ex.Message}");
            }

            return isSuccess;
        }
        public async Task<IEnumerable<ReserveGroupDoc>> Get_ReserveDocsByGroupID(int ReserveGroupID)
        {
            List<ReserveGroupDoc> documents = new List<ReserveGroupDoc>();

            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    await conn.OpenAsync();

                    string sql = @"
                SELECT 
                    DocID,
                    DocPath,
                    DocName,
                    DocDescription,
                    ReserveGroupID,
                    CreateDate,
                    LastUpdate
                FROM 
                    ReserveGroupDocs
                WHERE 
                    ReserveGroupID = @ReserveGroupID";

                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ReserveGroupID", ReserveGroupID);

                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                documents.Add(new ReserveGroupDoc
                                {
                                    DocID = reader.GetInt32(0),
                                    DocPath = reader.GetString(1),
                                    DocName = reader.GetString(2),
                                    DocDescription = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                                    ReserveGroupID = reader.GetInt32(4),
                                    CreateDate = reader.IsDBNull(5) ? DateTime.MinValue : reader.GetDateTime(5),  // ✅ Default value if NULL
                                    LastUpdate = reader.IsDBNull(6) ? DateTime.MinValue : reader.GetDateTime(6)   // ✅ Default value if NULL
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                var common = new CommonService(UserSession.isLocal, UserSession.isServer);
                common.LogError($"Error fetching reserve docs: {ex.Message}");
            }

            return documents;
        }
        public void SaveReserveDocument(ReserveGroupDoc docParams)
        {
            try
            {
                using (var conn = new SQLiteConnection(_connectionString))
                {
                    conn.Open();

                    string sql = @"
                INSERT INTO ReserveGroupDocs 
                    (DocPath, DocName, DocDescription, ReserveGroupID, CreateDate, LastUpdate) 
                VALUES 
                    (@DocPath, @DocName, @DocDescription, @ReserveGroupID, @CreateDate, @LastUpdate)";

                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@DocPath", docParams.DocPath);
                        cmd.Parameters.AddWithValue("@DocName", docParams.DocName);

                        if (string.IsNullOrEmpty(docParams.DocDescription))
                            cmd.Parameters.AddWithValue("@DocDescription", DBNull.Value);
                        else
                            cmd.Parameters.AddWithValue("@DocDescription", docParams.DocDescription);

                        cmd.Parameters.AddWithValue("@ReserveGroupID", docParams.ReserveGroupID);
                        cmd.Parameters.AddWithValue("@CreateDate", DateTime.UtcNow);
                        cmd.Parameters.AddWithValue("@LastUpdate", DateTime.UtcNow);

                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                var common = new CommonService(UserSession.isLocal, UserSession.isServer);
                common.LogError($"Error inserting reserve document: {ex.Message}");
            }
        }

        public DataTable Get_DeviceReserveDetails(int groupID, int DeviceItemID)
        {
            DataTable dataTable = new DataTable();

            string query = @"
                SELECT 
                    DF.FileID,
                    DF.FileName,
                    DF.FilePath,
                    DF.FileDate,
                    DF.IsReserve,
                    UD.FirstName || ' ' || UD.LastName AS FullName,
                    D.DeviceName,
                    DF.RestoreDate,
                    DF.FileLength,
                    CAST(ROUND(DF.FileLength / 1024.0 / 1024, 0) AS INT) || ' MB' AS FileSize,
                    D.DeviceTypeID
                FROM 
                    ReserveGroup RG
                    INNER JOIN ReserveGroupFile RGF ON RG.ReserveGroupID = RGF.ReserveGroupID
                    INNER JOIN DeviceFiles DF ON RGF.FileID = DF.FileID
                    INNER JOIN Device D ON DF.DeviceItemID = D.DeviceItemID
                    LEFT JOIN UserDetails UD ON DF.UserID = UD.UserID
                WHERE  
                    RG.ReserveGroupID = @GroupID AND D.DeviceItemID=@DeviceItemID";

            using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();
                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@GroupID", groupID);
                    cmd.Parameters.AddWithValue("@DeviceItemID", DeviceItemID);

                    using (SQLiteDataAdapter adapter = new SQLiteDataAdapter(cmd))
                    {
                        adapter.Fill(dataTable);
                    }
                }
            }

            return dataTable;
        }

        public IEnumerable<DictionaryEntry> GetAllProtocolTypes()
        {
            var entries = new List<DictionaryEntry>();

            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                string query = "SELECT DictionaryEntryID, DictionaryEntryName, DictionaryEntrySort " +
                               "FROM DictionaryEntry " +
                               "WHERE Category = 'Protocol Type' " +
                               "ORDER BY DictionaryEntrySort";

                using (var command = new SQLiteCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var entry = new DictionaryEntry
                        {
                            DictionaryEntryID = reader.GetInt32(0),
                            DictionaryEntryName = reader.GetString(1),
                            DictionaryEntrySort = reader.GetInt32(2),
                        };
                        entries.Add(entry);
                    }
                }
            }

            return entries;
        }
        public void SaveModuleFields(ModuleFields details)
        {
            using (var connection = new SQLiteConnection(_connectionString))
            {
                connection.Open();

                // Check if the CustomerID already exists
                var checkCmd = new SQLiteCommand("SELECT CustomerID FROM CustomerModule WHERE CustomerID = @CustomerID", connection);
                checkCmd.Parameters.AddWithValue("@CustomerID", details.CustomerID);

                var existingCustomerID = checkCmd.ExecuteScalar();

                if (existingCustomerID != null)
                {
                    // Update existing record
                    var updateCmd = new SQLiteCommand("UPDATE CustomerModule SET ModuleName = @ModuleName, LastUpdate = @LastUpdate WHERE CustomerID = @CustomerID", connection);
                    updateCmd.Parameters.AddWithValue("@ModuleName", details.ModuleName);
                    updateCmd.Parameters.AddWithValue("@LastUpdate", DateTime.UtcNow);
                    updateCmd.Parameters.AddWithValue("@CustomerID", details.CustomerID);

                    updateCmd.ExecuteNonQuery();
                }
                else
                {
                    // Insert new record
                    var insertCmd = new SQLiteCommand("INSERT INTO CustomerModule (ModuleName, CustomerID) VALUES (@ModuleName, @CustomerID)", connection);
                    insertCmd.Parameters.AddWithValue("@ModuleName", details.ModuleName);
                    insertCmd.Parameters.AddWithValue("@CustomerID", details.CustomerID);

                    insertCmd.ExecuteNonQuery();
                }
            }
        }


        public ModuleFields GetModuleByCustomerID(int customerID)
        {
            ModuleFields module = null;

            using (SQLiteConnection conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();

                string query = @"
                SELECT ModuleID, ModuleName, CustomerID, CreateDate, LastUpdate 
                FROM CustomerModule 
                WHERE CustomerID = @CustomerID";

                using (SQLiteCommand cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@CustomerID", customerID);

                    using (SQLiteDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            module = new ModuleFields
                            {
                                ModuleID = reader.GetInt32(0),
                                ModuleName = reader.GetString(1),
                                CustomerID = reader.GetInt32(2),
                                CreateDate = reader.GetDateTime(3),
                                LastUpdate = reader.GetDateTime(4)
                            };
                        }
                    }
                }
            }

            return module; // Returns null if no matching record is found
        }

    }
}
