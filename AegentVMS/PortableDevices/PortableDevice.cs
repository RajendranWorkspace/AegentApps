using System;
using System.IO;
using PortableDeviceApiLib;
using PortableDeviceTypesLib;
using _tagpropertykey = PortableDeviceApiLib._tagpropertykey;
using IPortableDeviceKeyCollection = PortableDeviceApiLib.IPortableDeviceKeyCollection;
using IPortableDeviceValues = PortableDeviceApiLib.IPortableDeviceValues;
using System.Runtime.InteropServices;
using AegentVMS.Common;

// Portable Device
namespace PortableDevices
{
    public class PortableDevice
    {        
        public bool _isConnected = false;
        public readonly IPortableDevice _device = new PortableDeviceApiLib.PortableDevice();
        public static string IS_PHONE_PLUGGED_IN = "Ensure that your Phone is plugged into this PC's usb port.";
        PortableDeviceFolder _root = null;

        private readonly object _connectionLock = new object();

       
        /**
         * Constructor.
         */
        public PortableDevice (string deviceId, string name, string manufacturer, string description)
        {
            this.DeviceId = deviceId;
            this.Name = name;
            this.Manufacturer = manufacturer;
            this.Description = description;
        }

        /**
         * Device Id
         */
        public string DeviceId { get; private set; }
        public string Name { get; private set; }
        public string Manufacturer { get; private set; }
        public string Description { get; private set; }

        internal IPortableDevice PortableDeviceClass
        {
            get
            {
                return this._device;
            }
        }

        /// <summary>
        /// Connect to the portable device
        /// </summary>
        public void Connect()
        {
            lock (_connectionLock)
            {
                if (_isConnected)
                {
                    return;
                }

                IPortableDeviceValues clientInfo = null;

                try
                {
                    clientInfo = (IPortableDeviceValues)new PortableDeviceTypesLib.PortableDeviceValues();

                    // Create local variables for ref parameters
                    var clientName = WPDConstants.WPD_CLIENT_NAME;
                    var majorVersion = WPDConstants.WPD_CLIENT_MAJOR_VERSION;
                    var minorVersion = WPDConstants.WPD_CLIENT_MINOR_VERSION;
                    var revision = WPDConstants.WPD_CLIENT_REVISION;

                    clientInfo.SetStringValue(ref clientName, "YourAppName");
                    clientInfo.SetUnsignedIntegerValue(ref majorVersion, 1);
                    clientInfo.SetUnsignedIntegerValue(ref minorVersion, 0);
                    clientInfo.SetUnsignedIntegerValue(ref revision, 0);

                    _device.Open(DeviceId, clientInfo);
                    _root = new PortableDeviceFolder("DEVICE", "DEVICE");
                    _isConnected = true;
                }
                catch (Exception ex)
                {
                    _isConnected = false;
                    _root = null;
                    throw new InvalidOperationException($"Failed to connect to device '{DeviceId}'", ex);
                }
                finally
                {
                    if (clientInfo != null)
                    {
                        Marshal.ReleaseComObject(clientInfo);
                    }
                }
            }
        }



        /// <summary>
        /// Disconnect from the portable device
        /// </summary>
        public void Disconnect()
        {
            lock (_connectionLock)
            {
                if (!_isConnected)
                {
                    return;
                }

                try
                {
                    _device?.Close();
                }
                catch (Exception ex)
                {
                    // Log but don't throw - we're disconnecting anyway
                    ClsCommon.LogError($"Error during disconnect: {ex.Message}");
                }
                finally
                {
                    _isConnected = false;
                    _root = null;
                }
            }
        }

        /// <summary>
        /// Ensure the device is connected
        /// </summary>
        public void EnsureConnected()
        {
            if (!_isConnected)
            {
                Connect();
            }
        }

        /// <summary>
        /// Reconnect to the device (disconnect if connected, then connect)
        /// </summary>
        public void Reconnect()
        {
            lock (_connectionLock)
            {
                Disconnect();
                Connect();
            }
        }

        /// <summary>
        /// Check if currently connected
        /// </summary>
        public bool IsConnected
        {
            get
            {
                lock (_connectionLock)
                {
                    return _isConnected;
                }
            }
        }
        /**
         * Get the contents of the device.
         */
        public IPortableDeviceContent getContents()
        {
            IPortableDeviceContent contents = null;

            try
            {
                Connect();
                _device.Content (out contents);
            }
            catch (Exception ex)
            {
              
                throw ex;
            }
            
            return contents;
        }

        /**
         * The root folder on the device, also enumerate all files and folders on device.
         */
        public PortableDeviceFolder Root
        {
            get
            {
                return _root;
            }
        }


        /**
         * Get required properties.
         */
        private IPortableDeviceValues GetRequiredPropertiesForContentType(
            string fileName,
            string parentObjectId)
        {
            IPortableDeviceValues values = new PortableDeviceTypesLib.PortableDeviceValues() as IPortableDeviceValues;

            var WPD_OBJECT_PARENT_ID = new _tagpropertykey();
            WPD_OBJECT_PARENT_ID.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_PARENT_ID.pid = 3;
            values.SetStringValue(ref WPD_OBJECT_PARENT_ID, parentObjectId);

            FileInfo fileInfo = new FileInfo(fileName);
            var WPD_OBJECT_SIZE = new _tagpropertykey();
            WPD_OBJECT_SIZE.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_SIZE.pid = 11;
            values.SetUnsignedLargeIntegerValue(WPD_OBJECT_SIZE, (ulong)fileInfo.Length);

            var WPD_OBJECT_ORIGINAL_FILE_NAME = new _tagpropertykey();
            WPD_OBJECT_ORIGINAL_FILE_NAME.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_ORIGINAL_FILE_NAME.pid = 12;
            values.SetStringValue(WPD_OBJECT_ORIGINAL_FILE_NAME, Path.GetFileName(fileName));

            var WPD_OBJECT_NAME = new _tagpropertykey();
            WPD_OBJECT_NAME.fmtid = new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_NAME.pid = 4;
            values.SetStringValue(WPD_OBJECT_NAME, Path.GetFileName(fileName));

            return values;
        }

        /**
         * String to Prop Variant
         */
        private static void StringToPropVariant(
            string value,
            out PortableDeviceApiLib.tag_inner_PROPVARIANT propvarValue)
        {
            PortableDeviceApiLib.IPortableDeviceValues pValues =
                (PortableDeviceApiLib.IPortableDeviceValues)
                    new PortableDeviceTypesLib.PortableDeviceValues();

            var WPD_OBJECT_ID = new _tagpropertykey();
            WPD_OBJECT_ID.fmtid =
                new Guid(0xEF6B490D, 0x5CD8, 0x437A, 0xAF, 0xFC, 0xDA, 0x8B, 0x60, 0xEE, 0x4A, 0x3C);
            WPD_OBJECT_ID.pid = 2;

            pValues.SetStringValue(ref WPD_OBJECT_ID, value);

            pValues.GetValue(ref WPD_OBJECT_ID, out propvarValue);
        }

        /**
         * Friendly Name
         */
        public string FriendlyName
        {
            get
            {
                string propertyValue = "";

                try
                {
                    // make sure that we are not holding on to a file.
                    //DisconnectConnect();
                    // Simply ensure we're connected - don't disconnect/reconnect unnecessarily
                    EnsureConnected();
                    if (!this._isConnected)
                    {
                        throw new InvalidOperationException("Not connected to device.");
                    }

                    // Retrieve the properties of the device
                    IPortableDeviceContent content = getContents();
                    IPortableDeviceProperties properties;
                    content.Properties(out properties);

                    // Retrieve the values for the properties
                    IPortableDeviceValues propertyValues;
                    properties.GetValues("DEVICE", null, out propertyValues);

                    // Identify the property to retrieve
                    var property = new _tagpropertykey();
                    property.fmtid = new Guid(0x26D4979A, 0xE643, 0x4626, 0x9E, 0x2B, 0x73, 0x6D, 0xC0, 0xC9, 0x2F, 0xDC);
                    property.pid = 12;

                    // Retrieve the friendly name
                    
                    propertyValues.GetStringValue(ref property, out propertyValue);
                }
                catch (Exception ex)
                {
                  
                    throw ex;
                }
                finally
                {
                    Disconnect();
                }
                return propertyValue;
            }
        }

        /**
         * Device Dump
         */
        public void DumpDevices()
        {

            try
            {
                // make sure that we are not holding on to a file.
                //DisconnectConnect();
                // Simply ensure we're connected - don't disconnect/reconnect unnecessarily
                EnsureConnected();
                var folder = Root;
                foreach (var item in folder.Files)
                {
                    item.DisplayObject();
                }

                Disconnect();
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                Disconnect();
            }

        }

        /**
         * Delete a file.
         */
        public void DeleteFile(PortableDeviceFile file)
        {
            try
            {
                // make sure that we are not holding on to a file.
                //DisconnectConnect();
                // Simply ensure we're connected - don't disconnect/reconnect unnecessarily
                EnsureConnected();

                IPortableDeviceContent content = getContents();

                var variant = new PortableDeviceApiLib.tag_inner_PROPVARIANT();
                StringToPropVariant(file.Id, out variant);

                PortableDeviceApiLib.IPortableDevicePropVariantCollection objectIds =
                    new PortableDeviceTypesLib.PortableDevicePropVariantCollection()
                    as PortableDeviceApiLib.IPortableDevicePropVariantCollection;
                objectIds.Add(variant);

                content.Delete(0, objectIds, null);
            }
            catch (Exception ex)
            {
                throw (ex);
            }
            Disconnect();
        }

        /**
         * Copy To PC
         */
        public bool TransferContentFromDevice(PortableDeviceFile file, string saveToPath, string fileName)
        {
            if (file == null) throw new ArgumentNullException(nameof(file));
            if (string.IsNullOrWhiteSpace(saveToPath)) throw new ArgumentException("Save path cannot be empty", nameof(saveToPath));
            if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("File name cannot be empty", nameof(fileName));

            IPortableDeviceContent content = null;
            IPortableDeviceResources resources = null;
            PortableDeviceApiLib.IStream wpdStream = null;
            FileStream targetStream = null;

            try
            {
                // Simply ensure we're connected - don't disconnect/reconnect unnecessarily
                EnsureConnected();
                System.IO.Directory.CreateDirectory(saveToPath);
                content = getContents();
                content.Transfer(out resources);
                uint optimalTransferSize = 0;

                // Create local variable for ref parameter
                var resourceKey = new _tagpropertykey
                {
                    fmtid = new Guid(0xE81E79BE, 0x34F0, 0x41BF, 0xB5, 0x3F, 0xF1, 0xA0, 0x6A, 0xE8, 0x78, 0x42),
                    pid = 0
                };
                resources.GetStream(file.Id, ref resourceKey, 0, ref optimalTransferSize, out wpdStream);
                System.Runtime.InteropServices.ComTypes.IStream sourceStream =
                    (System.Runtime.InteropServices.ComTypes.IStream)wpdStream;

                string fullPath = Path.Combine(saveToPath, fileName);
                targetStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write);

                int bufferSize = optimalTransferSize > 0 ? (int)optimalTransferSize : 2048 * 1024;
                byte[] buffer = new byte[bufferSize];

                IntPtr bytesReadPtr = Marshal.AllocCoTaskMem(sizeof(int));
                try
                {
                    int bytesRead;
                    do
                    {
                        sourceStream.Read(buffer, buffer.Length, bytesReadPtr);
                        bytesRead = Marshal.ReadInt32(bytesReadPtr);

                        if (bytesRead > 0)
                        {
                            targetStream.Write(buffer, 0, bytesRead);
                        }
                    } while (bytesRead > 0);
                }
                finally
                {
                    Marshal.FreeCoTaskMem(bytesReadPtr);
                }

                return true;
            }
            catch (Exception ex)
            {
                ClsCommon.LogError($"Error transferring file '{fileName}': {ex.Message}");
                return false;
            }
            finally
            {
                targetStream?.Dispose();

                if (wpdStream != null) Marshal.ReleaseComObject(wpdStream);
                if (resources != null) Marshal.ReleaseComObject(resources);
                if (content != null) Marshal.ReleaseComObject(content);

                // Don't disconnect after every transfer - keep connection alive
                // Only disconnect when you're completely done with the device
            }
        }

        /**
         * Copy To portable device
         */
        public void TransferContentToDevice (PortableDeviceFolder parentFolder, string filePath)
        {
            PortableDeviceApiLib.IStream tempStream = null;
            System.Runtime.InteropServices.ComTypes.IStream targetStream = null;
            try
            {                
                string fileName = PortableDeviceFolder.last(filePath, "\\");

                // Remove existing remote file, if it exists.
                parentFolder.DeleteFile (this, fileName);

                // make sure that we are not holding on to a file.
                //DisconnectConnect();
                // Simply ensure we're connected - don't disconnect/reconnect unnecessarily
                EnsureConnected();

                string parentObjectId = parentFolder.Id;

                IPortableDeviceContent content = getContents();
                IPortableDeviceValues values = GetRequiredPropertiesForContentType(filePath, parentObjectId);

                uint optimalTransferSizeBytes = 0;
                content.CreateObjectWithPropertiesAndData(
                    values,
                    out tempStream,
                    ref optimalTransferSizeBytes,
                    null);

                targetStream = (System.Runtime.InteropServices.ComTypes.IStream)tempStream;

                long length = new System.IO.FileInfo(filePath).Length;
                long written = 0;
                long lPCt = 0;

                using (var sourceStream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    var buffer = new byte[optimalTransferSizeBytes];
                    int bytesRead;
                    do
                    {
                        bytesRead = sourceStream.Read(buffer, 0, (int)optimalTransferSizeBytes);
                        IntPtr PCbWritten = IntPtr.Zero;
                        targetStream.Write(buffer, bytesRead, PCbWritten);

                        written += bytesRead;
                        long PCt = length > 0 ? (100 * written) / length : 100;
                        if (PCt != lPCt)
                        {
                            lPCt = PCt;
                        }
                    } while (bytesRead > 0);
                }
                targetStream.Commit(0);
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                if (null != targetStream) Marshal.ReleaseComObject(targetStream);
                if (null != tempStream) Marshal.ReleaseComObject(tempStream);
                Disconnect();
            }
        }

    }

    public static class WPDConstants
    {
        // Use properties instead of fields
        public static _tagpropertykey WPD_CLIENT_NAME => new _tagpropertykey
        {
            fmtid = new Guid(0x204D9F0C, 0x2292, 0x4080, 0x9F, 0x42, 0x40, 0x66, 0x4E, 0x70, 0xF8, 0x59),
            pid = 2
        };

        public static _tagpropertykey WPD_CLIENT_MAJOR_VERSION => new _tagpropertykey
        {
            fmtid = new Guid(0x204D9F0C, 0x2292, 0x4080, 0x9F, 0x42, 0x40, 0x66, 0x4E, 0x70, 0xF8, 0x59),
            pid = 3
        };

        public static _tagpropertykey WPD_CLIENT_MINOR_VERSION => new _tagpropertykey
        {
            fmtid = new Guid(0x204D9F0C, 0x2292, 0x4080, 0x9F, 0x42, 0x40, 0x66, 0x4E, 0x70, 0xF8, 0x59),
            pid = 4
        };

        public static _tagpropertykey WPD_CLIENT_REVISION => new _tagpropertykey
        {
            fmtid = new Guid(0x204D9F0C, 0x2292, 0x4080, 0x9F, 0x42, 0x40, 0x66, 0x4E, 0x70, 0xF8, 0x59),
            pid = 5
        };

        public static _tagpropertykey WPD_RESOURCE_DEFAULT => new _tagpropertykey
        {
            fmtid = new Guid(0xE81E79BE, 0x34F0, 0x41BF, 0xB5, 0x3F, 0xF1, 0xA0, 0x6A, 0xE8, 0x78, 0x42),
            pid = 0
        };
    }


}