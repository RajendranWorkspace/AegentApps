using AegentDataLibrary.DataModels;
using AegentVMS.Common;
using AegentVMS.WPF.BAL;
using AegentVMS.WPF.Common;
using LibVLCSharp.Shared;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Management;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;
using UserControl = System.Windows.Controls.UserControl;

namespace AegentVMS.WPF.Views
{
    public partial class DeviceRegistrationView : UserControl
    {
        private readonly AegentBusinessAccess _biz;
        private bool _protocolLoaded = false;
        private string _formName = "DeviceRegistration";
        private int _deviceItemID = 0;

        // Which module's Create/Update permission governs the Submit button here.
        // Defaults to "DeviceRegistration" (the main Register Device screen and the
        // P3000 discovery flow). Device List and Live Devices both host this same
        // view/window to edit an existing device, but per the role spec Submit there
        // is gated by THAT screen's own Update permission instead — see the
        // (formName, deviceItemID, permissionModuleKey) constructor below.
        private string _permissionModuleKey = "DeviceRegistration";

        /// <summary>
        /// Last known PTZ capability for the camera on this form:
        /// set from Device Discovery (ONVIF GetCapabilities), from the saved
        /// &lt;PTZ&gt; element when editing, or from Refresh RTSP. Used as the
        /// fallback when the live ONVIF probe at save time cannot reach the camera.
        /// </summary>
        private bool? _knownPtz;

        // ── ONVIF verification state ──────────────────────────────────────────
        // Requirement: ONVIF Validation During Device Registration.
        // _onvifVerified is true when the ONVIF status of the camera currently on
        // the form has already been established — by Device Discovery, by the
        // saved <IsONVIF> flag when editing, or by a previous probe at Submit.
        // While true, Submit reuses _onvifVerifiedResult instead of running
        // another ONVIF discovery. Anything that could invalidate the result
        // (URL edited, live feed turned off, manual checkbox toggle, form clear)
        // resets the flag so the next Submit verifies again.
        private bool _onvifVerified;
        private bool _onvifVerifiedResult;

        /// <summary>Guards chkIsOnvif_CheckedChanged while the checkbox is being set from code.</summary>
        private bool _settingOnvifCheck;

        // ── Device Discovery XML section state ────────────────────────────────
        // Requirement: Device Discovery XML Storage. The details of the device
        // picked in the Device Discovery popup are saved at Submit as their own
        // <DeviceDiscovery> XML section — a sibling of <LiveDetails> in the same
        // column, never nested inside it (see LiveDetailsXml).

        /// <summary>The device picked in the Device Discovery popup this session
        /// (selected device only) — source of the &lt;DeviceDiscovery&gt; section.</summary>
        private AegentVMS.WPF.Windows.DeviceDiscoveryResult? _discoveryResult;

        /// <summary>A &lt;DeviceDiscovery&gt; section already stored for this device
        /// (edit mode) — carried over unchanged when no new discovery is run.</summary>
        private XElement? _savedDiscoveryXml;

        /// <summary>Raised after a successful save in EditDevice mode so the host dialog can close itself.</summary>
        public event EventHandler? SaveCompleted;

        public DeviceRegistrationView()
        {
            InitializeComponent();
            _biz = new AegentBusinessAccess(
                UserSession.isLocalServer,
                UserSession.isRemoteServer,
                UserSession.isHybridServer);

            // A different URL means a (potentially) different camera — any earlier
            // ONVIF verification no longer applies and Submit must check again.
            txtURL.TextChanged += (_, __) => _onvifVerified = false;
        }

        /// <summary>
        /// Edit mode constructor — mirrors WinForms:
        /// new DeviceRegistration("EditDevice", deviceItemID, "", "")
        /// </summary>
        public DeviceRegistrationView(string formName, int deviceItemID) : this()
        {
            _formName     = formName;
            _deviceItemID = deviceItemID;
        }

        /// <summary>
        /// Same as above, but lets the caller say which module's permissions govern
        /// the Submit button — used when Device List / Live Devices open this as
        /// their own "Edit Device" popup (Submit gated on THEIR Update permission,
        /// not DeviceRegistration's).
        /// </summary>
        public DeviceRegistrationView(string formName, int deviceItemID, string permissionModuleKey) : this(formName, deviceItemID)
        {
            if (!string.IsNullOrWhiteSpace(permissionModuleKey))
                _permissionModuleKey = permissionModuleKey;
        }

        // Pre-populated fields for P3000 registration
        private string? _p3000DeviceID;
        private string? _p3000DeviceName;

        /// <summary>
        /// P3000 new-device registration: opens the form pre-filled with discovered device details.
        /// </summary>
        public DeviceRegistrationView(string formName, string deviceId, string deviceName) : this()
        {
            _formName        = formName;   // "P3000Setup"
            _p3000DeviceID   = deviceId;
            _p3000DeviceName = deviceName;
        }

        // ── Startup ───────────────────────────────────────────────────────────

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Role-based action visibility (single source: ClsRoleAccessControl)
                ClsRoleAccessControl.ApplyActionVisibility(btnAddGroup, "DeviceRegistration", RoleAction.Create);
                ClsRoleAccessControl.ApplyActionVisibility(btnAddServer, "DeviceRegistration", RoleAction.Create);
                ClsRoleAccessControl.ApplyActionVisibility(btnAddVehicle, "DeviceRegistration", RoleAction.Create);

                // Submit doubles as Add (new device) and Update (EditDevice mode).
                // When hosted as Device List's / Live Devices' own "Edit Device"
                // popup (_permissionModuleKey set to "SearchDeviceList"/"LiveDetails"),
                // it's gated on THAT screen's Update permission and stays visible but
                // greyed out per the role spec's Enabled/Disabled pair for those two.
                // In the normal Device Registration / P3000 case, only one state was
                // ever specified, so it's hidden outright when denied (default).
                bool isSharedEditContext = _formName == "EditDevice" && _permissionModuleKey != "DeviceRegistration";
                if (isSharedEditContext)
                {
                    ClsRoleAccessControl.ApplyActionVisibility(btnSubmit, _permissionModuleKey, RoleAction.Update, collapseWhenDenied: false);
                }
                else
                {
                    ClsRoleAccessControl.ApplyActionVisibility(btnSubmit, _permissionModuleKey,
                        _formName == "EditDevice" ? RoleAction.Update : RoleAction.Create);
                }

                FillGroupComboBox();
                FillServerComboBox();
                LoadProtocolTypes();
                LoadDeviceTypes();
                FillVehicleComboBox();

                rdoImportNo.IsChecked    = true;
                rdoPortableNo.IsChecked  = true;
                rdoLivefeedNo.IsChecked  = true;
                rdoIsvehicleno.IsChecked = true;

                // Load all captions + page header from database
                LoadCaptions();

                // Device Discovery runs a live network scan — gate it on Create same as
                // btnAddGroup/btnAddServer/btnAddVehicle above. Re-applied here (after
                // LoadCaptions, which unconditionally shows it for the "new device" form
                // names) so the permission check is what actually wins.
                if (btnDeviceDiscovery.Visibility == Visibility.Visible)
                    ClsRoleAccessControl.ApplyActionVisibility(btnDeviceDiscovery, "DeviceRegistration", RoleAction.Create);

                // P3000 new-device pre-population
                if (!string.IsNullOrWhiteSpace(_p3000DeviceID))
                {
                    if (txtDeviceID        != null) txtDeviceID.Text        = _p3000DeviceID;
                    if (txtDisplayDeviceID != null) txtDisplayDeviceID.Text = _p3000DeviceID;
                }
                if (!string.IsNullOrWhiteSpace(_p3000DeviceName))
                {
                    if (txtDeviceName != null) txtDeviceName.Text = _p3000DeviceName;
                }

                //SetStatus("Ready");
            }
            catch (Exception ex)
            {
                _biz.LogError("DeviceRegistrationView Load: " + ex.Message);
                //SetStatus("Load error: " + ex.Message);
            }
        }

        // ── Caption loading ───────────────────────────────────────────────────
        // Mirrors: ClsCommon.LoadCaption(this, UserSession.UserCaptions, "DeviceRegistration")
        //      and ClsCommon.LoadFormHeaderValue("DeviceRegistration", 39, "FormDeviceRegistration", ...)

        private void LoadCaptions()
        {
            try
            {
                if (UserSession.UserCaptions == null) return;

                if (_formName == "DeviceRegistration" || _formName == "P3000Setup" || _formName == "E1000Setup")
                {
                    // CaptionType=27 — all label TextBlocks found by x:Name
                    ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "DeviceRegistration");
                    // CaptionType=39 — page title
                    string header = ClsCommon.LoadFormHeaderValueWPF(
                        "DeviceRegistration", "FormDeviceRegistration", UserSession.UserCaptions);
                    //this. = header;
                    btnDeviceDiscovery.Visibility = Visibility.Visible;
                    _formName = "DeviceRegistration";
                    if (pnlIsActive != null) pnlIsActive.Visibility = Visibility.Collapsed;

                    string devicediscoverytip = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "btnDeviceDiscovery", UserSession.UserCaptions);
                    btnDeviceDiscovery.ToolTip = devicediscoverytip;
                }
                else if (_formName == "EditDevice")
                {
                    ClsCommon.LoadCaptionWPF(this, UserSession.UserCaptions, "EditDevice");

                    if (pnlIsActive != null) pnlIsActive.Visibility = Visibility.Visible;

                    if (_formName == "EditDevice" && _deviceItemID > 0)
                        LoadDeviceForEdit();
                    btnDeviceDiscovery.Visibility = Visibility.Collapsed;
                    
                          string refreshrtsptip = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "btnRefreshRtsp", UserSession.UserCaptions);
                    btnRefreshRtsp.ToolTip = refreshrtsptip;

                }
                string tip = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "btnAddGroup", UserSession.UserCaptions);
                btnAddGroup.ToolTip = tip;
                string addVehicletip = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "btnAddVehicle", UserSession.UserCaptions);
                btnAddVehicle.ToolTip = addVehicletip;
                string addServertip = ClsCommon.LoadDropDownDefaultValue("DeviceRegistration", 38, "btnAddServer", UserSession.UserCaptions);
                if (!string.IsNullOrWhiteSpace(addServertip)) btnAddServer.ToolTip = addServertip;
             
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadCaptions: " + ex.Message);
            }
        }

        // ── Edit mode: populate form from existing device ─────────────────────
        // Mirrors WinForms: DeviceRegistration("EditDevice", deviceItemID, "", "")

        private void LoadDeviceForEdit()
        {
            string AlertCaption = string.Empty;
            string AlertMessage = string.Empty;
            try
            {
                var info = _biz.GetDeviceItemInfo(_deviceItemID, out bool isActive);
                if (info == null) { /*SetStatus("Device not found.");*/ return; }

                if (chkIsActive != null) chkIsActive.IsChecked = isActive;

                // ── Text fields ───────────────────────────────────────────────
                if (txtDeviceID        != null) txtDeviceID.Text        = info.DeviceID        ?? "";
                if (txtDisplayDeviceID != null) txtDisplayDeviceID.Text = info.DisplayDeviceID ?? "";
                if (txtDeviceName      != null) txtDeviceName.Text      = info.DeviceName      ?? "";
                if (txtInternalID      != null) txtInternalID.Text      = info.InternalID      ?? "";
                if (txtSerialNumber    != null) txtSerialNumber.Text    = info.SerialNumber    ?? "";
                if (txtVideoFolder     != null) txtVideoFolder.Text     = info.VideoFolder     ?? "";
                if (txtVideoScanFolder != null) txtVideoScanFolder.Text = info.VideoScanFolder ?? "";
                if (txtRootServer      != null) txtRootServer.Text      = info.RootFolder      ?? "";
                if (txtDeviceFolderName != null) txtDeviceFolderName.Text = info.DeviceFolder  ?? "";
                // ── Server (match saved name against the Server dropdown) ─────
                if (cbServer != null && !string.IsNullOrWhiteSpace(info.fcol01))
                {
                    var srvItem = cbServer.Items.OfType<ComboItem>()
                                          .FirstOrDefault(x => x.Id == Convert.ToInt32(info.fcol01));
                    if (srvItem != null) cbServer.SelectedItem = srvItem;
                }
                // ── Device Group ──────────────────────────────────────────────
                if (cbGroup != null)
                {
                    var grpItem = cbGroup.Items.OfType<ComboItem>()
                                         .FirstOrDefault(x => x.Id == info.DeviceGroupID);
                    if (grpItem != null) cbGroup.SelectedItem = grpItem;
                }

                // ── Device Type ───────────────────────────────────────────────
                if (cbDeviceType != null)
                {
                    var typeItem = cbDeviceType.Items.OfType<ComboItem>()
                                              .FirstOrDefault(x => x.Id == info.DeviceTypeID);
                    if (typeItem != null) cbDeviceType.SelectedItem = typeItem;
                }

                // ── Radio buttons ─────────────────────────────────────────────

                if (!string.IsNullOrEmpty(txtRootServer.Text))
                {
                    rdoImportYes.IsChecked = true;
                    rdoImportNo.IsChecked = false;
                }


                if (rdoLivefeedyes  != null) rdoLivefeedyes.IsChecked  = (info.IsLiveFeed      == true);
                if (rdoLivefeedNo   != null) rdoLivefeedNo.IsChecked   = (info.IsLiveFeed      != true);
                if (rdoIsvehicleyes != null) rdoIsvehicleyes.IsChecked = (info.IsVehicleDevice == true);
                if (rdoIsvehicleno  != null) rdoIsvehicleno.IsChecked  = (info.IsVehicleDevice != true);

                // ── Vehicle type ──────────────────────────────────────────────
                if (info.IsVehicleDevice == true && cbVehicle != null)
                {
                    var vehItem = cbVehicle.Items.OfType<ComboItem>()
                                          .FirstOrDefault(x => x.Id == info.VehicleTypeID);
                    if (vehItem != null) cbVehicle.SelectedItem = vehItem;
                }

                // ── LiveDetails (XML → Protocol fields) ───────────────────────
                if (!string.IsNullOrWhiteSpace(info.LiveDetails))
                {
                    try
                    {
                        // The stored value may hold <LiveDetails> plus a sibling
                        // <DeviceDiscovery> section — XElement.Parse would throw
                        // "multiple root elements" on it; extract each section
                        // separately instead (see LiveDetailsXml).
                        _savedDiscoveryXml = LiveDetailsXml.TryGetDeviceDiscovery(info.LiveDetails);

                        var xml = LiveDetailsXml.TryGetLiveDetails(info.LiveDetails);
                        if (xml == null && _savedDiscoveryXml == null)
                            throw new System.Xml.XmlException("No recognizable XML section in LiveDetails.");
                        if (xml == null) xml = new XElement(LiveDetailsXml.LiveSectionName);
                        int protocolId = (int?)xml.Element("ProtocolType") ?? 0;

                        // Select protocol in combo
                        if (cbProtocolType != null)
                        {
                            var protoItem = cbProtocolType.Items.OfType<ComboItem>()
                                                          .FirstOrDefault(x => x.Id == protocolId);
                            if (protoItem != null) cbProtocolType.SelectedItem = protoItem;
                        }

                        // WebRTC fields
                        if (txtSignalServer   != null) txtSignalServer.Text     = (string?)xml.Element("SignalServer") ?? "";
                        if (txtTurnServer     != null) txtTurnServer.Text       = (string?)xml.Element("TurnServer")   ?? "";
                        if (txtStreamId       != null) txtStreamId.Text         = (string?)xml.Element("StreamId")     ?? "";
                        if (txtWebRTCPassword != null) txtWebRTCPassword.Password = (string?)xml.Element("Password")  ?? "";

                        // RTSP fields
                        if (txtURL      != null) txtURL.Text          = (string?)xml.Element("URL")      ?? "";
                        if (txtUsername != null) txtUsername.Text     = (string?)xml.Element("Username") ?? "";
                        if (txtPassword != null) txtPassword.Password = (string?)xml.Element("Password") ?? "";
                        if (cbTransportProtocol != null)
                        {
                            // Older devices have no TransportProtocol element — default to TCP
                            string transport = (string?)xml.Element("TransportProtocol") ?? "TCP";
                            cbTransportProtocol.SelectedIndex =
                                transport.Trim().Equals("UDP", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                        }
                        if (txtRtspUuid   != null) txtRtspUuid.Text   = (string?)xml.Element("UUID")         ?? "";
                        if (txtRtspMac    != null) txtRtspMac.Text    = (string?)xml.Element("MACAddress")   ?? "";
                        if (txtRtspSerial != null) txtRtspSerial.Text = (string?)xml.Element("SerialNumber") ?? "";

                        // PTZ capability saved by a previous registration/refresh —
                        // kept as the fallback if the camera is offline at save time.
                        string ptzSaved = ((string?)xml.Element("PTZ") ?? "").Trim();
                        if (ptzSaved.Length > 0 && bool.TryParse(ptzSaved, out bool ptzVal))
                            _knownPtz = ptzVal;

                        // IsONVIF saved by a previous registration / RTSP refresh —
                        // that status was verified at the time it was written, so
                        // reuse it at Submit unless the user changes the URL or
                        // toggles the checkbox. (Set after txtURL.Text above: the
                        // TextChanged handler clears the verified flag.)
                        string onvifSaved = ((string?)xml.Element("IsONVIF") ?? "").Trim();
                        if (onvifSaved.Length > 0 && bool.TryParse(onvifSaved, out bool onvifVal))
                        {
                            SetOnvifCheck(onvifVal);
                            _onvifVerified       = true;
                            _onvifVerifiedResult = onvifVal;
                        }
                    }
                    catch (Exception ex) { _biz.LogError("LoadDeviceForEdit LiveDetails parse: " + ex.Message);
                        AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "LiveDetailsXML", UserSession.UserCaptions, ref AlertCaption);
                        ModernAlert.Show(AlertMessage + " " + ex.Message, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }


                //SetStatus($"Editing: {info.DeviceName}");
            }
            catch (Exception ex)
            {
                _biz.LogError("LoadDeviceForEdit: " + ex.Message);
              
                AlertMessage = ClsCommon.LoadAlertMessage("EditDevice", 28, "DeviceInfoError", UserSession.UserCaptions, ref AlertCaption);
                ModernAlert.Show(AlertMessage, AlertCaption, MessageBoxButton.OK, MessageBoxImage.Error);
                //SetStatus("Error loading device: " + ex.Message);
            }
        }

        // ── Data loading ──────────────────────────────────────────────────────

        private void FillGroupComboBox()
        {
            try
            {
                int groupType = Convert.ToInt32(AegentConstants.DeviceGroup);
                var groups    = _biz.GetGroupsByType(groupType, UserSession.CustomerID);

                // CaptionType=38 — placeholder text from database
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "DeviceRegistration", 38, "DeviceGroup", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Group --";

                var list = (groups ?? Enumerable.Empty<Groups>())
                            .Select(g => new ComboItem { Id = g.GroupID, Name = g.GroupName ?? "" })
                            .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = placeholder });
                cbGroup.ItemsSource   = list;
                cbGroup.SelectedIndex = 0;
            }
            catch (Exception ex) { _biz.LogError("FillGroupComboBox: " + ex.Message); }
        }

        // Server dropdown — same pattern as Device Group, group type = DeviceServerName (98)
        private void FillServerComboBox()
        {
            try
            {
                int serverType = Convert.ToInt32(AegentConstants.DeviceServerName);
                var servers    = _biz.GetGroupsByType(serverType, UserSession.CustomerID);

                // CaptionType=38 — placeholder text from database
                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "DeviceRegistration", 38, "Server", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Server --";

                var list = (servers ?? Enumerable.Empty<Groups>())
                            .Select(g => new ComboItem { Id = g.GroupID, Name = g.GroupName ?? "" })
                            .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = placeholder });
                cbServer.ItemsSource   = list;
                cbServer.SelectedIndex = 0;
            }
            catch (Exception ex) { _biz.LogError("FillServerComboBox: " + ex.Message); }
        }

        private void LoadDeviceTypes()
        {
            try
            {
                var entries = _biz.GetDictionaryEntryByCategory(AegentConstants.DeviceType);

                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "DeviceRegistration", 38, "DeviceType", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Device --";

                var list = (entries ?? Enumerable.Empty<DictionaryEntry>())
                            .Select(en => new ComboItem
                            {
                                Id   = en.DictionaryEntryID,
                                Name = en.DictionaryEntryName ?? ""
                            }).ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = placeholder });
                cbDeviceType.ItemsSource   = list;
                cbDeviceType.SelectedIndex = 0;
            }
            catch (Exception ex) { _biz.LogError("LoadDeviceTypes: " + ex.Message); }
        }

        private void LoadProtocolTypes()
        {
            try
            {
                var entries = _biz.GetDictionaryEntryByCategory(AegentConstants.ProtocolType);

                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "DeviceRegistration", 38, "Protocol", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Protocol --";

                var list = (entries ?? Enumerable.Empty<DictionaryEntry>())
                            .Select(en => new ComboItem
                            {
                                Id   = en.DictionaryEntryID,
                                Name = en.DictionaryEntryName ?? ""
                            }).ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = placeholder });
                cbProtocolType.ItemsSource   = list;
                cbProtocolType.SelectedIndex = 0;
                _protocolLoaded = true;
                ApplyProtocolUI();
            }
            catch (Exception ex) { _biz.LogError("LoadProtocolTypes: " + ex.Message); }
        }

        private void FillVehicleComboBox()
        {
            try
            {
                int vehicleType = Convert.ToInt32(AegentConstants.VehicleType);
                var groups      = _biz.GetGroupsByType(vehicleType, UserSession.CustomerID);

                string placeholder = ClsCommon.LoadDropDownDefaultValue(
                    "DeviceRegistration", 38, "Vehicle", UserSession.UserCaptions);
                if (string.IsNullOrWhiteSpace(placeholder)) placeholder = "-- Select Vehicle --";

                var list = (groups ?? Enumerable.Empty<Groups>())
                            .Select(g => new ComboItem { Id = g.GroupID, Name = g.GroupName ?? "" })
                            .ToList();
                list.Insert(0, new ComboItem { Id = 0, Name = placeholder });
                cbVehicle.ItemsSource   = list;
                cbVehicle.SelectedIndex = 0;
            }
            catch (Exception ex) { _biz.LogError("FillVehicleComboBox: " + ex.Message); }
        }

        // ── Device Type change ────────────────────────────────────────────────

        private void cbDeviceType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = cbDeviceType.SelectedItem as ComboItem;
            if (selected == null || pnlAutoImport == null) return;
            int typeId = selected.Id;

            if (typeId == 0) { txtDeviceID.Text = ""; ApplyProtocolUI(); return; }

            pnlAutoImport.Visibility = Visibility.Visible;

            if (typeId == 11) // FITT360PB
            {
                btnDetect.Visibility     = Visibility.Visible;
                txtDeviceID.IsEnabled    = false;
                rdoImportNo.IsChecked    = true;
                rdoPortableYes.IsChecked = true;
                if (_formName != "EditDevice")
                {
                    txtDeviceID.Text        = "";
                    txtVideoFolder.Text     = "record";
                    txtVideoScanFolder.Text = "";
                }
            }
            else if (typeId == 13 || typeId == 83) // P3000 / BOLD
            {
                btnDetect.Visibility     = Visibility.Collapsed;
                txtDeviceID.IsEnabled    = true;
                rdoImportNo.IsChecked    = true;
                rdoPortableYes.IsChecked = true;
                if (_formName != "EditDevice")
                {
                    txtVideoFolder.Text     = "DCIM";
                    txtVideoScanFolder.Text = "video";
                }
            }
            else if (typeId == 97) // CCTV
            {
                btnDetect.Visibility    = Visibility.Collapsed;
                txtDeviceID.IsEnabled   = true;
                rdoImportYes.IsChecked  = true;   // Auto Import defaults to Yes for CCTV
                rdoPortableNo.IsChecked = true;
                if (_formName != "EditDevice")
                {
                    txtVideoFolder.Text     = "";
                    txtVideoScanFolder.Text = "";
                }
            }
            else if (typeId == 14) // Other
            {
                btnDetect.Visibility    = Visibility.Collapsed;
                txtDeviceID.IsEnabled   = true;
                rdoImportNo.IsChecked   = true;
                rdoPortableNo.IsChecked = true;
                if (_formName != "EditDevice")
                {
                    txtVideoFolder.Text     = "";
                    txtVideoScanFolder.Text = "";
                }
            }
            else
            {
                btnDetect.Visibility    = Visibility.Collapsed;
                txtDeviceID.IsEnabled   = true;
                rdoImportNo.IsChecked   = true;
                rdoPortableNo.IsChecked = true;
                if (_formName != "EditDevice")
                {
                    txtVideoFolder.Text     = "";
                    txtVideoScanFolder.Text = "";
                }
            }

            // Device identity / Refresh RTSP visibility depends on the device type (CCTV only)
            ApplyProtocolUI();
        }

        // ── Panel toggles ─────────────────────────────────────────────────────

        private void PortableOption_Changed(object sender, RoutedEventArgs e)
        {
            if (pnlVideoFolder == null || pnlVideoScanFolder == null) return;
            bool yes = rdoPortableYes.IsChecked == true;
            pnlVideoFolder.Visibility     = yes ? Visibility.Visible : Visibility.Collapsed;
            pnlVideoScanFolder.Visibility = yes ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ImportOption_Changed(object sender, RoutedEventArgs e)
        {
            if (pnl_P300_RootServer == null || pnl_P300_DeviceFolder == null) return;
            bool yes = rdoImportYes.IsChecked == true;
            pnl_P300_RootServer.Visibility   = yes ? Visibility.Visible : Visibility.Collapsed;
            pnl_P300_DeviceFolder.Visibility = yes ? Visibility.Visible : Visibility.Collapsed;
            if (!yes && txtRootServer != null) { txtRootServer.Text = ""; txtDeviceFolderName.Text = ""; }
        }

        private void LiveFeedOption_Changed(object sender, RoutedEventArgs e)
        {
            if (pnlLiveFeed == null) return;
            bool yes = rdoLivefeedyes.IsChecked == true;
            pnlLiveFeed.Visibility = yes ? Visibility.Visible : Visibility.Collapsed;
            if (yes)
            {
                ApplyProtocolUI();
            }
            else
            {
                HideProtocolPanels();
                if (cbProtocolType?.Items.Count > 0) cbProtocolType.SelectedIndex = 0;
                if (txtURL      != null) { txtURL.Text = ""; txtUsername.Text = ""; }
                if (txtPassword != null) { txtPassword.Password = ""; txtWebRTCPassword.Password = ""; }
                if (cbTransportProtocol != null) cbTransportProtocol.SelectedIndex = 1;   // TCP default
                if (txtRtspUuid   != null) txtRtspUuid.Text   = "";
                if (txtRtspMac    != null) txtRtspMac.Text    = "";
                if (txtRtspSerial != null) txtRtspSerial.Text = "";
                if (txtIpRange    != null) txtIpRange.Text    = "";
                _ipRangeRevealed = false;   // Refresh RTSP fallback no longer applies

                // No live feed — the ONVIF status no longer applies to this form.
                SetOnvifCheck(false);
                _onvifVerified = false;
            }
        }

        private void VehicleOption_Changed(object sender, RoutedEventArgs e)
        {
            if (pnlVehicle == null) return;
            pnlVehicle.Visibility = rdoIsvehicleyes.IsChecked == true
                ? Visibility.Visible : Visibility.Collapsed;
        }

        // ── Protocol UI ───────────────────────────────────────────────────────

        private void cbProtocolType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (rdoLivefeedyes.IsChecked == true) ApplyProtocolUI();
        }

        private void ApplyProtocolUI()
        {
            HideProtocolPanels();
            if (!_protocolLoaded || rdoLivefeedyes.IsChecked != true) return;

            int id = (cbProtocolType.SelectedItem as ComboItem)?.Id ?? 0;
            if (id == 90) // WebRTC
            {
                pnlWebRTSPConfig_Signal.Visibility = Visibility.Visible;
                pnlWebRTSPConfig_Turn.Visibility   = Visibility.Visible;
                pnlWebRTSPConfig_Stream.Visibility = Visibility.Visible;
                pnlWebRTSPConfig_Pwd.Visibility    = Visibility.Visible;
            }
            else if (id != 0) // RTSP / RTMP
            {
                pnlRTSPConfig_URL.Visibility    = Visibility.Visible;
                pnlRTSPConfig_User.Visibility   = Visibility.Visible;
                pnlRTSPConfig_Pwd.Visibility    = Visibility.Visible;

                // Device identity (UUID / MAC / Device SN) — CCTV device type only
                bool isCctv = IsCctvSelected();
                pnlRTSPConfig_Uuid.Visibility   =
                pnlRTSPConfig_Mac.Visibility    =
                pnlRTSPConfig_Serial.Visibility = isCctv ? Visibility.Visible : Visibility.Collapsed;

                // Transport (UDP/TCP) only applies to RTSP — RTMP always runs over TCP
                bool isRtsp = ((cbProtocolType.SelectedItem as ComboItem)?.Name ?? "")
                                  .IndexOf("RTSP", StringComparison.OrdinalIgnoreCase) >= 0;
                pnlRTSPConfig_Transport.Visibility = isRtsp ? Visibility.Visible : Visibility.Collapsed;

                // Refresh RTSP — CCTV only, when editing an existing device with a live RTSP
                // feed, AND only when the role editing here has Update on whichever module
                // this popup is gated under (DeviceRegistration, or SearchDeviceList/
                // LiveDetails when hosted as their Edit Device popup — see _permissionModuleKey).
                // This button writes camera credentials/URL straight to the DB on click, so
                // it needs the same Update gate as btnSubmit, not just the device-type check.
                pnlRTSPConfig_Refresh.Visibility =
                    isRtsp && isCctv && _formName == "EditDevice" && _deviceItemID > 0 &&
                    ClsRoleAccessControl.CanUpdate(_permissionModuleKey)
                        ? Visibility.Visible : Visibility.Collapsed;

                // IP Range — revealed after a failed Refresh RTSP so the camera's
                // IP range can be verified and the refresh retried; it follows the
                // Refresh RTSP button's visibility once revealed.
                pnlRTSPConfig_IpRange.Visibility =
                    _ipRangeRevealed && pnlRTSPConfig_Refresh.Visibility == Visibility.Visible
                        ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        /// <summary>True when the selected Device Type is CCTV (ID 97 or name "CCTV").</summary>
        private bool IsCctvSelected()
        {
            var item = cbDeviceType?.SelectedItem as ComboItem;
            if (item == null) return false;
            return item.Id == 97 ||
                   string.Equals((item.Name ?? "").Trim(), "CCTV", StringComparison.OrdinalIgnoreCase);
        }

        private void HideProtocolPanels()
        {
            pnlWebRTSPConfig_Signal.Visibility =
            pnlWebRTSPConfig_Turn.Visibility   =
            pnlWebRTSPConfig_Stream.Visibility =
            pnlWebRTSPConfig_Pwd.Visibility    =
            pnlRTSPConfig_URL.Visibility        =
            pnlRTSPConfig_User.Visibility       =
            pnlRTSPConfig_Pwd.Visibility        =
            pnlRTSPConfig_Transport.Visibility  =
            pnlRTSPConfig_Uuid.Visibility       =
            pnlRTSPConfig_Mac.Visibility        =
            pnlRTSPConfig_Serial.Visibility     =
            pnlRTSPConfig_Refresh.Visibility    =
            pnlRTSPConfig_IpRange.Visibility    = Visibility.Collapsed;
        }

        // ── Detect ────────────────────────────────────────────────────────────

        private void btnDetect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                bool found = false;
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity");
                foreach (ManagementObject dev in searcher.Get())
                {
                    string name = dev["Name"]?.ToString() ?? "";
                    string id   = dev["DeviceID"]?.ToString() ?? "";
                    if (!string.IsNullOrEmpty(name) && (name.Contains("LF") || name.Contains("PB")))
                    {
                        string[] parts = id.Split('\\');
                        string last = parts.Length > 0 ? parts[parts.Length - 1] : "";
                        txtDeviceName.Text      = name;
                        txtDeviceID.Text        = last;
                        txtDisplayDeviceID.Text = last;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    string cap = string.Empty;
                    string msg = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "ValidDeviceConnectivity",
                                     UserSession.UserCaptions, ref cap);
                    if (string.IsNullOrWhiteSpace(msg)) msg = "No compatible device detected. Check device connectivity.";
                    if (string.IsNullOrWhiteSpace(cap)) cap = "Device Detection";
                    ShowAlert(msg, cap, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError("Detect: " + ex.Message);
                string cap = string.Empty;
                string msg = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "DetectingDevice",
                                 UserSession.UserCaptions, ref cap);
                if (string.IsNullOrWhiteSpace(msg)) msg = "Error detecting device: " + ex.Message;
                if (string.IsNullOrWhiteSpace(cap)) cap = "Error";
                ShowAlert(msg + " " + ex.Message, cap, MessageBoxImage.Error);
            }
        }

        // ── Add Group / Vehicle ───────────────────────────────────────────────

        private void btnAddGroup_Click(object sender, RoutedEventArgs e)
        {
            var popup = new AddTypePopupWindow(AegentConstants.DeviceGroup)
            {
                Owner = Window.GetWindow(this)
            };
            if (popup.ShowDialog() == true)
                FillGroupComboBox(); // refresh dropdown after save
        }

        private void btnAddServer_Click(object sender, RoutedEventArgs e)
        {
            var popup = new AddTypePopupWindow(AegentConstants.DeviceServerName)
            {
                Owner = Window.GetWindow(this)
            };
            if (popup.ShowDialog() == true)
            {
                FillServerComboBox(); // refresh dropdown after save

                // Auto-select the server that was just added
                if (!string.IsNullOrWhiteSpace(popup.SavedName))
                {
                    var newItem = cbServer.Items.OfType<ComboItem>()
                                          .FirstOrDefault(x => string.Equals((x.Name ?? "").Trim(),
                                              popup.SavedName.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (newItem != null) cbServer.SelectedItem = newItem;
                }
            }
        }

        private void btnAddVehicle_Click(object sender, RoutedEventArgs e)
        {
            var popup = new AddTypePopupWindow(AegentConstants.VehicleType)
            {
                Owner = Window.GetWindow(this)
            };
            if (popup.ShowDialog() == true)
                FillVehicleComboBox(); // refresh dropdown after save
        }

        // ── Device Discovery ──────────────────────────────────────────────────
        // Opens the ONVIF network-discovery popup (same workflow as P3000Setup).
        // When the user picks a device, its details pre-fill the registration form.

        private void btnDeviceDiscovery_Click(object sender, RoutedEventArgs e)
        {
            // Role gate re-checked here too, not just the button's visibility.
            if (!ClsRoleAccessControl.CanCreate("DeviceRegistration")) return;

            string alertMessage = string.Empty;
            string alertCaption = string.Empty;
            try
            {
                var win = new AegentVMS.WPF.Windows.DeviceDiscoveryWindow
                {
                    Owner = Window.GetWindow(this)
                };

                if (win.ShowDialog() != true || win.SelectedResult == null) return;

                var result = win.SelectedResult;

                // Keep the full discovery details of the selected device — written
                // at Submit as the <DeviceDiscovery> XML section (sibling of
                // <LiveDetails>, selected device only). Replaces any section
                // loaded from a previous save in edit mode.
                _discoveryResult = result;

                if (!string.IsNullOrWhiteSpace(result.DeviceID))
                {
                    txtDeviceID.Text        = result.DeviceID;
                    txtDisplayDeviceID.Text = result.DeviceID;
                }
                if (!string.IsNullOrWhiteSpace(result.DeviceName))
                    txtDeviceName.Text = result.DeviceName;
                if (!string.IsNullOrWhiteSpace(result.SerialNumber))
                    txtSerialNumber.Text = result.SerialNumber;

                // Discovered RTSP stream → enable Live Feed and pre-fill the protocol panel
                if (!string.IsNullOrWhiteSpace(result.RtspUri))
                {
                    rdoLivefeedyes.IsChecked = true;   // shows pnlLiveFeed via LiveFeedOption_Changed

                    var rtspItem = cbProtocolType.Items.OfType<ComboItem>()
                        .FirstOrDefault(x => (x.Name ?? "").IndexOf("RTSP", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (rtspItem != null) cbProtocolType.SelectedItem = rtspItem;

                    txtURL.Text = result.RtspUri;
                    if (!string.IsNullOrWhiteSpace(result.Username))
                        txtUsername.Text = result.Username;
                    if (!string.IsNullOrWhiteSpace(result.Password))
                        txtPassword.Password = result.Password;
                    if (cbTransportProtocol != null)
                        cbTransportProtocol.SelectedIndex =
                            string.Equals(result.TransportProtocol, "UDP", StringComparison.OrdinalIgnoreCase)
                                ? 0 : 1;   // match how discovery reached the device (TCP when unsure)

                    // Device identity from discovery — shown read-only in the RTSP panel
                    if (txtRtspUuid   != null) txtRtspUuid.Text   = result.Uuid;
                    if (txtRtspMac    != null) txtRtspMac.Text    = result.MacAddress;
                    if (txtRtspSerial != null) txtRtspSerial.Text = result.SerialNumber;

                    // PTZ capability from ONVIF GetCapabilities during discovery —
                    // saved into LiveDetails at submit time.
                    _knownPtz = result.HasPtz;
                }

                // Device Discovery already established whether this device is
                // ONVIF-enabled — pre-select the Is ONVIF checkbox and keep the
                // result so Submit reuses it without running another discovery.
                // (Set after the fields above: assigning txtURL.Text clears the
                // verified flag via its TextChanged handler.)
                SetOnvifCheck(result.IsOnvif);
                _onvifVerified       = true;
                _onvifVerifiedResult = result.IsOnvif;
            }
            catch (Exception ex)
            {
                _biz.LogError("btnDeviceDiscovery_Click: " + ex.Message);
                //ShowAlert("Error opening Device Discovery: " + ex.Message,
                //          "Device Discovery", MessageBoxImage.Error);

                alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ErrorOpeningDeviceDiscovery",
                                     UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the server.";
                ShowAlert(alertMessage + ex.Message, alertCaption);
               
            }
        }

        // ── Refresh RTSP (EditDevice only) ────────────────────────────────────
        // Re-discovers the camera on the network — identified by MAC Address, or
        // by Serial Number when the MAC is blank — pulls a fresh RTSP stream URI
        // with the on-screen credentials, updates LiveDetails in the database and
        // reloads the Live RTSP section on the screen.

        private const int RtspRefreshDiscoveryTimeoutMs = 15000;   // WS-Discovery sweep — 15 s
        private const int RtspRefreshSoapTimeoutMs      = 8000;
        private const int RtspRefreshRangeConnectTimeoutMs = 1200; // per-host TCP probe in the IP-range scan

        /// <summary>True once Refresh RTSP failed to find the camera and the IP Range
        /// box was revealed — it stays visible for retries until the form resets.</summary>
        private bool _ipRangeRevealed;

        private async void btnRefreshRtsp_Click(object sender, RoutedEventArgs e)
        {
            // Role gate re-checked here too, not just the button/panel's visibility —
            // this writes camera details straight to the DB (UpdateOnvifCameraDetails).
            if (!ClsRoleAccessControl.CanUpdate(_permissionModuleKey)) return;

            string alertMessage = string.Empty;
            string alertCaption = string.Empty;
            // Credentials come from the screen (requirement: pass username/password).
            string user = txtUsername.Text.Trim();
            string pwd  = txtPassword.Password.Trim();
            if (user.Length == 0 || pwd.Length == 0)
            {
                //ShowAlert("Please enter the Username and Password before refreshing the RTSP details.",
                //          "Refresh RTSP");
                alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidUsernamePasswordRTSP",
                                    UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the Username and Password before refreshing the RTSP details.";
                ShowAlert(alertMessage, alertCaption);
                return;
            }

            // Identity from the screen: MAC preferred, Serial Number when MAC is blank.
            string regMac    = NormalizeMac(txtRtspMac.Text);
            string regSerial = txtRtspSerial.Text.Trim();
            if (regMac.Length == 0 && regSerial.Length == 0)
            {
                alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidMacSerial",
                                    UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "This device has no MAC Address or Serial Number on record — it cannot be identified on the network.";
                ShowAlert(alertMessage, alertCaption);

                //ShowAlert("This device has no MAC Address or Serial Number on record — it cannot be identified on the network.", "Refresh RTSP");
                return;
            }

            // IP range from the screen — the box is revealed after a failed refresh
            // so the user can verify the camera's IP range (requirement: Camera not
            // found → verify the range in the IP Range text box, then update).
            // When present, the range is scanned in addition to the multicast sweep.
            string rangeText = _ipRangeRevealed ? (txtIpRange.Text?.Trim() ?? string.Empty) : string.Empty;
            List<System.Net.IPAddress>? rangeHosts = null;
            if (rangeText.Length > 0)
            {
                if (!IpRangeScanner.TryParseRange(rangeText, out var hosts, out string rangeError))
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "InvalidIpRange",
                                        UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = rangeError;
                    ShowAlert(alertMessage, alertCaption);
                    txtIpRange.Focus(); txtIpRange.SelectAll();
                    return;
                }
                rangeHosts = hosts;
            }

            btnRefreshRtsp.IsEnabled = false;
            string discoveringCam = ClsCommon.LoadAlertMessage(_formName, 38, "DiscoveringCam",
                                   UserSession.UserCaptions, ref alertCaption);
            ShowRtspRefreshLoader(discoveringCam);
            try
            {
                // 1) WS-Discovery sweep (same OnvifDiscoveredDevice flow as Device
                //    Discovery) — plus a unicast scan of the verified IP range when
                //    one is on screen. Multicast probes never cross VPN/routed
                //    subnets, so a camera on e.g. 10.20.20.* can be alive yet
                //    invisible to the sweep — the range scan reaches it directly.
                var bag = new ConcurrentBag<OnvifDiscoveredDevice>();
                var svc = new OnvifDiscoveryService();
                var scanTasks = new List<Task>
                {
                    svc.DiscoverAsync(RtspRefreshDiscoveryTimeoutMs,
                        _ => { },
                        dev => { if (dev.DeviceKind == "ONVIF") bag.Add(dev); },
                        CancellationToken.None)
                };
                if (rangeHosts != null)
                {
                    var range = new IpRangeScanner();
                    scanTasks.Add(range.ScanAsync(rangeHosts, rangeText,
                        RtspRefreshRangeConnectTimeoutMs,
                        _ => { },
                        dev => { if (dev.DeviceKind == "ONVIF") bag.Add(dev); },
                        CancellationToken.None));
                }
                await Task.WhenAll(scanTasks);

                // 2) Identify the camera among the discovered devices.
                string identifyingCam = ClsCommon.LoadAlertMessage(_formName, 38, "IdentifyingCam",
                                 UserSession.UserCaptions, ref alertCaption);
                ShowRtspRefreshLoader(identifyingCam);
                OnvifDiscoveredDevice? match = null;
                foreach (var dev in bag)
                {
                    // MAC / serial come from GetDeviceInformation — needs the creds.
                    if (!dev.DetailsLoaded)
                    {
                        try { await OnvifDiscoveryService.LoadDeviceDetailsAsync(dev, user, pwd, RtspRefreshSoapTimeoutMs); }
                        catch { /* wrong creds or unreachable — match with what we have */ }
                    }

                    // MAC still unknown (e.g. wrong creds blocked GetNetworkInterfaces)
                    // — try an ARP lookup for directly attached subnets before comparing.
                    if (regMac.Length > 0 && string.IsNullOrWhiteSpace(dev.MacAddress) &&
                        !string.IsNullOrWhiteSpace(dev.IPAddress))
                    {
                        string ipForArp = dev.IPAddress;
                        string arpMac = await Task.Run(() => OnvifDiscoveryService.TryGetMacFromArp(ipForArp));
                        if (!string.IsNullOrEmpty(arpMac)) dev.MacAddress = arpMac;
                    }

                    if (regMac.Length > 0)
                    {
                        if (NormalizeMac(dev.MacAddress) == regMac) { match = dev; break; }
                    }
                    else if (!string.IsNullOrWhiteSpace(dev.SerialNumber) &&
                             string.Equals(dev.SerialNumber.Trim(), regSerial,
                                           StringComparison.OrdinalIgnoreCase))
                    {
                        match = dev;
                        break;
                    }
                }
                if (match == null)
                {
                    HideRtspRefreshLoader();
                    if (rangeHosts == null)
                    {
                        // Not found by the multicast sweep and no range was scanned —
                        // reveal the IP Range box (pre-filled from the camera URL's
                        // subnet) so the user can verify the camera's IP range and
                        // click Refresh RTSP again to scan it.
                        RevealIpRangeBox();
                        alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "CameraNotFoundVerifyRange",
                                  UserSession.UserCaptions, ref alertCaption);
                        if (string.IsNullOrWhiteSpace(alertMessage))
                            alertMessage = "Camera not found on the network. Verify the camera's IP range in the IP Range box below, then click Refresh RTSP again to scan that range.";
                    }
                    else
                    {
                        alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "CameraNotFound",
                                  UserSession.UserCaptions, ref alertCaption);
                        if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Camera not found on the network. Check that it is powered on and reachable.";
                    }
                    ShowAlert(alertMessage, alertCaption);
                    return;
                }

                // 3) Fresh RTSP stream URI using the on-screen credentials.
                string retrievingRTSP = ClsCommon.LoadAlertMessage(_formName, 39, "RetrievingRTSP",
                              UserSession.UserCaptions, ref alertCaption);
                ShowRtspRefreshLoader(retrievingRTSP);
                //ShowRtspRefreshLoader("Retrieving RTSP stream details…");
                string newUrl = string.Empty;
                try
                {
                    var profiles = await OnvifDiscoveryService.LoadStreamProfilesAsync(
                        match, user, pwd, RtspRefreshSoapTimeoutMs + 2000);
                    newUrl = profiles.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.StreamUri))?.StreamUri
                             ?? string.Empty;
                }
                catch { /* handled below */ }
                if (string.IsNullOrWhiteSpace(newUrl))
                {
                    HideRtspRefreshLoader();
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "RTSPNotRetrieved",
                            UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Camera found, but no RTSP stream details could be retrieved - Check the Username and Password.";
                    ShowAlert(alertMessage, alertCaption);

                    return;
                }

                // 4) Rebuild LiveDetails and update the table.
                string uuid = match.EndpointUuid ?? string.Empty;
                if (uuid.StartsWith("urn:uuid:", StringComparison.OrdinalIgnoreCase))
                    uuid = uuid.Substring("urn:uuid:".Length);
                if (uuid.Length == 0) uuid = txtRtspUuid.Text.Trim();

                string mac    = !string.IsNullOrWhiteSpace(match.MacAddress)   ? match.MacAddress   : txtRtspMac.Text.Trim();
                string serial = !string.IsNullOrWhiteSpace(match.SerialNumber) ? match.SerialNumber : regSerial;

                int protocolId   = (cbProtocolType.SelectedItem as ComboItem)?.Id ?? 0;
                string transport = (cbTransportProtocol.SelectedItem as ComboBoxItem)?
                                       .Content?.ToString()?.Trim() ?? "TCP";

                // PTZ capability from GetCapabilities on the re-discovered device
                // (loaded during identification above). Remember it for Submit too.
                _knownPtz = match.HasPtz;

                var xml = new XElement("LiveDetails",
                    new XElement("ProtocolType", protocolId),
                    new XElement("URL",      newUrl),
                    new XElement("Username", user),
                    new XElement("Password", pwd),
                    new XElement("TransportProtocol", transport),
                    new XElement("UUID",         uuid),
                    new XElement("MACAddress",   mac),
                    new XElement("SerialNumber", serial),
                    new XElement("PTZ",          match.HasPtz ? "true" : "false"),
                    new XElement("IsONVIF",      "true"));   // camera was matched via ONVIF WS-Discovery

                string updatingRTSP = ClsCommon.LoadAlertMessage(_formName, 38, "UpdatingRTSP",
                            UserSession.UserCaptions, ref alertCaption);
                ShowRtspRefreshLoader(updatingRTSP);
                // Rebuild only the <LiveDetails> section — an existing
                // <DeviceDiscovery> sibling section is carried over unchanged.
                XElement? refreshDiscoveryXml = _discoveryResult != null
                    ? BuildDeviceDiscoveryXml(_discoveryResult)
                    : _savedDiscoveryXml;
                bool ok = _biz.UpdateOnvifCameraDetails(UserSession.CustomerID,
                    _deviceItemID, LiveDetailsXml.Combine(xml, refreshDiscoveryXml));

                // 5) Reload the Live RTSP section on the screen.
                txtURL.Text        = newUrl;
                txtRtspUuid.Text   = uuid;
                txtRtspMac.Text    = mac;
                txtRtspSerial.Text = serial;

                // The camera was just matched via ONVIF WS-Discovery, so its ONVIF
                // status is verified — Submit can reuse it without re-discovering.
                // (Set after txtURL.Text above: TextChanged clears the flag.)
                SetOnvifCheck(true);
                _onvifVerified       = true;
                _onvifVerifiedResult = true;

                HideRtspRefreshLoader();
                if (ok) {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "RefreshRTSP",
                             UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = $"RTSP details refreshed from {match.IPAddress}.";
                    ShowAlert(alertMessage + match.IPAddress, alertCaption);
                }

                else
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "FailedRefreshRTSP",
                             UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "RTSP details were retrieved but the database update failed.";
                    ShowAlert(alertMessage, alertCaption);

                    //ShowAlert("RTSP details were retrieved but the database update failed.",
                    //         "Refresh RTSP", MessageBoxImage.Error);
                }
                   
            }
            catch (Exception ex)
            {
                _biz.LogError("btnRefreshRtsp_Click: " + ex.Message);
                alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ErrorRefreshRTSP",
                             UserSession.UserCaptions, ref alertCaption);
                if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Error refreshing RTSP details: " + ex.Message;
                ShowAlert(alertMessage, alertCaption);
            }
            finally
            {
                btnRefreshRtsp.IsEnabled = true;
                HideRtspRefreshLoader();
            }
        }

        // ── IP Range (Refresh RTSP fallback) ──────────────────────────────────
        // Requirement: when Refresh RTSP reports "Camera not found on the
        // network", the IP Range text box lets the user verify the camera's IP
        // range (e.g. a VPN subnet that multicast WS-Discovery cannot reach).
        // The next Refresh RTSP also scans that range and then proceeds with the
        // normal device-details update.

        /// <summary>Shows the IP Range box, pre-filled from the camera URL's
        /// subnet when empty, and moves focus to it.</summary>
        private void RevealIpRangeBox()
        {
            _ipRangeRevealed = true;
            pnlRTSPConfig_IpRange.Visibility = Visibility.Visible;
            if (string.IsNullOrWhiteSpace(txtIpRange.Text))
                txtIpRange.Text = SuggestIpRangeFromUrl(txtURL.Text);
            txtIpRange.Focus();
            txtIpRange.SelectAll();
        }

        /// <summary>"rtsp://10.20.20.175:554/…" → "10.20.20.*" (empty when the URL
        /// has no IPv4 host to derive a range from).</summary>
        private static string SuggestIpRangeFromUrl(string? url)
        {
            try
            {
                string raw = (url ?? "").Trim();
                if (raw.Length == 0) return "";
                if (!raw.Contains("://")) raw = "rtsp://" + raw;
                string host = new Uri(raw).Host;
                if (System.Net.IPAddress.TryParse(host, out var ip) &&
                    ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    byte[] b = ip.GetAddressBytes();
                    return $"{b[0]}.{b[1]}.{b[2]}.*";
                }
            }
            catch { /* no usable host in the URL */ }
            return "";
        }

        /// <summary>Enter in the IP Range box runs Refresh RTSP with the new range.</summary>
        private void txtIpRange_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter && btnRefreshRtsp.IsEnabled)
            {
                e.Handled = true;
                btnRefreshRtsp_Click(btnRefreshRtsp, new RoutedEventArgs());
            }
        }

        // ── IP-range input filtering (mirrors DeviceDiscoveryWindow) ──────────
        // Only characters that can appear in an IP range are accepted:
        // digits, '.' (octets), '-' (range), '/' (CIDR) and '*' (wildcard subnet).

        private static bool IsIpRangeChar(char c)
            => (c >= '0' && c <= '9') || c == '.' || c == '-' || c == '/' || c == '*';

        private void txtIpRange_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
            => e.Handled = !e.Text.All(IsIpRangeChar);

        private void txtIpRange_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            // Space never fires PreviewTextInput, so it has to be blocked here.
            if (e.Key == System.Windows.Input.Key.Space) e.Handled = true;
        }

        private void txtIpRange_Pasting(object sender, System.Windows.DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)))
            {
                e.CancelCommand();
                return;
            }

            // Strip anything invalid from the pasted text (copied ranges often carry
            // spaces or line breaks); block the paste entirely if nothing survives.
            string text = (string)e.DataObject.GetData(typeof(string))!;
            string cleaned = new string(text.Where(IsIpRangeChar).ToArray());
            if (cleaned.Length == 0)
                e.CancelCommand();
            else if (cleaned != text)
                e.DataObject = new System.Windows.DataObject(System.Windows.DataFormats.UnicodeText, cleaned);
        }

        private void ShowRtspRefreshLoader(string message)
        {
            if (lblRtspRefreshMsg     != null) lblRtspRefreshMsg.Text = message;
            if (pnlRtspRefreshOverlay != null) pnlRtspRefreshOverlay.Visibility = Visibility.Visible;
            if (lblStatus             != null) lblStatus.Text = message;
        }

        private void HideRtspRefreshLoader()
        {
            if (pnlRtspRefreshOverlay != null) pnlRtspRefreshOverlay.Visibility = Visibility.Collapsed;
            if (lblStatus             != null) lblStatus.Text = "";
        }

        private static string NormalizeMac(string? mac)
            => new string((mac ?? "").Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();

        // ── Is ONVIF checkbox ─────────────────────────────────────────────────

        /// <summary>Sets the Is ONVIF checkbox from code (verified result) without
        /// treating the change as a manual edit by the user.</summary>
        private void SetOnvifCheck(bool value)
        {
            if (chkIsOnvif == null) return;
            _settingOnvifCheck = true;
            try { chkIsOnvif.IsChecked = value; }
            finally { _settingOnvifCheck = false; }
        }

        /// <summary>A manual toggle by the user is not a verification — clear the
        /// verified state so the next Submit re-checks the camera with an ONVIF
        /// discovery probe and corrects the checkbox from the actual result.</summary>
        private void chkIsOnvif_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!_settingOnvifCheck) _onvifVerified = false;
        }

        // ── ONVIF + PTZ detection at save time ────────────────────────────────
        // Requirement: when the user clicks Submit, check whether the device
        // supports ONVIF using ONVIF discovery, and save the result as an
        // IsONVIF flag in the LiveDetails XML — alongside the existing PTZ
        // capability flag (both come from the same probe, so one network
        // round-trip answers both questions).
        //   • Device answers as an ONVIF device on any probed port → IsONVIF = true.
        //   • No ONVIF answer (offline / not ONVIF-compatible)     → IsONVIF = false.
        // For PTZ, when the camera cannot be reached as an ONVIF device the
        // last known value (discovery / edit / refresh) is used, as before.

        private async Task<(bool IsOnvif, bool HasPtz)> DetectOnvifForSaveAsync(string url, string user, string pwd)
        {
            string host = string.Empty;
            try
            {
                string u = url.Contains("://") ? url : "rtsp://" + url;
                host = new Uri(u).Host;
            }
            catch { /* unparsable URL — fall back below */ }

            if (host.Length > 0)
            {
                try
                {
                    var dev = await OnvifDiscoveryService.ProbeOnvifHostAsync(host, user, pwd);
                    if (dev != null)
                    {
                        _knownPtz = dev.HasPtz;
                        return (true, dev.HasPtz);
                    }
                }
                catch (Exception ex) { _biz.LogError("DetectOnvifForSave: " + ex.Message); }
            }
            return (false, _knownPtz ?? false);
        }

        // ── Submit ────────────────────────────────────────────────────────────

        private async void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            string liveDetails  = string.Empty;
            string alertMessage = string.Empty;
            string alertCaption = string.Empty;

            btnSubmit.IsEnabled = false;   // re-entrancy guard: PTZ probe below is awaited
            try
            {
                // ── Device limit check ────────────────────────────────────────
                if (_formName == "DeviceRegistration")
                {
                    var dt = _biz.ValidateDeviceUserLimit(UserSession.CustomerID);
                    int used = (dt != null && dt.Rows.Count > 0 && dt.Rows[0]["NoofDevices"] != null)
                               ? Convert.ToInt32(dt.Rows[0]["NoofDevices"]) : 0;
                    if (UserSession.NoofDevices <= used)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "ValidateNoofDevice",
                                           UserSession.UserCaptions, ref alertCaption);
                        if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Device limit reached. Cannot register more devices.";
                        ShowAlert(alertMessage, alertCaption, MessageBoxImage.Information);
                        return;
                    }
                }

                int groupId = (cbGroup.SelectedItem as ComboItem)?.Id ?? 0;
                int typeId  = (cbDeviceType.SelectedItem as ComboItem)?.Id ?? 0;
                int cctvserverId = (cbServer.SelectedItem as ComboItem)?.Id ?? 0;

                // ── Group validation ──────────────────────────────────────────
                if (groupId == 0)
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidGroupType",
                                       UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please select a Device Group.";
                    ShowAlert(alertMessage, alertCaption); return;
                }

                // ── Device type validation ────────────────────────────────────
                if (typeId == 0)
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidDeviceType",
                                       UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please select a Device Type.";
                    ShowAlert(alertMessage, alertCaption); return;
                }

                // ── Required fields ───────────────────────────────────────────
                if (string.IsNullOrWhiteSpace(txtDeviceName.Text)      ||
                    string.IsNullOrWhiteSpace(txtDeviceID.Text)         ||
                    string.IsNullOrWhiteSpace(txtDisplayDeviceID.Text) ||
                    string.IsNullOrWhiteSpace(txtSerialNumber.Text))
                {
                    alertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, "ValidFields",
                                       UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage))
                        alertMessage = "Device Name, Device ID, Display Device ID and Serial Number are required.";
                    ShowAlert(alertMessage, alertCaption); return;
                }

                // ── Video folder (portable) ───────────────────────────────────
                if (rdoPortableYes.IsChecked == true && string.IsNullOrWhiteSpace(txtVideoFolder.Text))
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidVideoFolderPath",
                                       UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the Video Folder path.";
                    ShowAlert(alertMessage, alertCaption); return;
                }

                // ── Video scan folder (P3000/BOLD) ────────────────────────────
                if ((typeId == 13 || typeId == 83) && rdoPortableYes.IsChecked == true
                    && string.IsNullOrWhiteSpace(txtVideoScanFolder.Text))
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidVideoScanFolderPath",
                                       UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the Video Scan Folder path.";
                    ShowAlert(alertMessage, alertCaption); return;
                }
                // ── Server (mandatory for all device types) ───────────────────
                if (((cbServer.SelectedItem as ComboItem)?.Id ?? 0) == 0)
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidCCTVServer",
                                     UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please select the Server.";
                    ShowAlert(alertMessage, alertCaption);
                    return;
                }
                // ── Root server folder (auto-import) ──────────────────────────
                if (rdoImportYes.IsChecked == true && string.IsNullOrWhiteSpace(txtRootServer.Text))
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidRootServerFolderPath",
                                       UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the Root Server Folder path.";
                    ShowAlert(alertMessage, alertCaption); return;
                }

                // ── Device folder (auto-import) ───────────────────────────────
                if (rdoImportYes.IsChecked == true && string.IsNullOrWhiteSpace(txtDeviceFolderName.Text))
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidDeviceFolderPath",
                                       UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the Device Folder Name.";
                    ShowAlert(alertMessage, alertCaption); return;
                }

                // ── Vehicle type ──────────────────────────────────────────────
                if (rdoIsvehicleyes.IsChecked == true && ((cbVehicle.SelectedItem as ComboItem)?.Id ?? 0) == 0)
                {
                    alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidVehicleType",
                                       UserSession.UserCaptions, ref alertCaption);
                    if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please select a Vehicle Type.";
                    ShowAlert(alertMessage, alertCaption); return;
                }

                // ── Device Discovery XML section ──────────────────────────────
                // Details of the device picked in the Device Discovery popup —
                // written as an independent <DeviceDiscovery> section beside
                // <LiveDetails>, never inside it. A device picked this session
                // wins; otherwise a previously saved section (edit mode) is
                // carried over unchanged.
                XElement? discoveryXml = _discoveryResult != null
                    ? BuildDeviceDiscoveryXml(_discoveryResult)
                    : _savedDiscoveryXml;

                // ── Live feed ─────────────────────────────────────────────────
                if (rdoLivefeedyes.IsChecked == true)
                {
                    int protocolId = (cbProtocolType.SelectedItem as ComboItem)?.Id ?? 0;
                    if (protocolId == 0)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidProtocolType",
                                           UserSession.UserCaptions, ref alertCaption);
                        if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please select a Protocol Type.";
                        ShowAlert(alertMessage, alertCaption); return;
                    }

                    XElement xml;
                    if (protocolId == 90) // WebRTC
                    {
                        if (string.IsNullOrWhiteSpace(txtSignalServer.Text))
                        {
                            alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidSignalServer",
                                               UserSession.UserCaptions, ref alertCaption);
                            if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the Signal Server.";
                            ShowAlert(alertMessage, alertCaption); return;
                        }
                        if (string.IsNullOrWhiteSpace(txtStreamId.Text))
                        {
                            alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidStreamId",
                                               UserSession.UserCaptions, ref alertCaption);
                            if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the Stream ID.";
                            ShowAlert(alertMessage, alertCaption); return;
                        }
                        if (string.IsNullOrWhiteSpace(txtWebRTCPassword.Password))
                        {
                            alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidWebRTCPassword",
                                               UserSession.UserCaptions, ref alertCaption);
                            if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the WebRTC Password.";
                            ShowAlert(alertMessage, alertCaption); return;
                        }
                        xml = new XElement("LiveDetails",
                            new XElement("ProtocolType", protocolId),
                            new XElement("SignalServer", txtSignalServer.Text.Trim()),
                            new XElement("TurnServer",   txtTurnServer.Text.Trim()),
                            new XElement("StreamId",     txtStreamId.Text.Trim()),
                            new XElement("Password",     txtWebRTCPassword.Password.Trim()),
                            new XElement("PTZ",          "false"),    // PTZ is ONVIF/RTSP-only
                            new XElement("IsONVIF",      "false"));   // WebRTC devices are not ONVIF endpoints
                        SetOnvifCheck(false);                         // keep the checkbox in step with what is saved
                    }
                    else // RTSP / RTMP
                    {
                        if (string.IsNullOrWhiteSpace(txtURL.Text))
                        {
                            alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidLiveFeedURL",
                                               UserSession.UserCaptions, ref alertCaption);
                            if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the live feed URL.";
                            ShowAlert(alertMessage, alertCaption); return;
                        }
                        // Username required only if password is filled, and vice-versa
                        if (string.IsNullOrWhiteSpace(txtUsername.Text) && !string.IsNullOrWhiteSpace(txtPassword.Password))
                        {
                            alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidUsername",
                                               UserSession.UserCaptions, ref alertCaption);
                            if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the Username.";
                            ShowAlert(alertMessage, alertCaption); return;
                        }
                        if (string.IsNullOrWhiteSpace(txtPassword.Password) && !string.IsNullOrWhiteSpace(txtUsername.Text))
                        {
                            alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, "ValidPassword",
                                               UserSession.UserCaptions, ref alertCaption);
                            if (string.IsNullOrWhiteSpace(alertMessage)) alertMessage = "Please enter the Password.";
                            ShowAlert(alertMessage, alertCaption); return;
                        }
                        string transport = (cbTransportProtocol.SelectedItem as ComboBoxItem)?
                                               .Content?.ToString()?.Trim() ?? "TCP";

                        // ── ONVIF + PTZ verification ──────────────────────────
                        // Submit must not save until the ONVIF status has been
                        // verified. When it was already verified — device picked
                        // through Device Discovery, or <IsONVIF> loaded in edit
                        // mode — reuse that result without another discovery.
                        // Otherwise run the ONVIF discovery probe now.
                        bool isOnvif, hasPtz;
                        if (_onvifVerified)
                        {
                            isOnvif = _onvifVerifiedResult;
                            hasPtz  = _knownPtz ?? false;
                        }
                        else
                        {
                            string detectingPtz = ClsCommon.LoadAlertMessage(_formName, 38, "DetectingPTZ",
                                                      UserSession.UserCaptions, ref alertCaption);
                            if (string.IsNullOrWhiteSpace(detectingPtz)) detectingPtz = "Detecting ONVIF / PTZ support…";
                            ShowRtspRefreshLoader(detectingPtz);
                            try
                            {
                                (isOnvif, hasPtz) = await DetectOnvifForSaveAsync(txtURL.Text.Trim(),
                                             txtUsername.Text.Trim(), txtPassword.Password.Trim());
                            }
                            finally { HideRtspRefreshLoader(); }
                            _onvifVerified       = true;
                            _onvifVerifiedResult = isOnvif;
                        }

                        // Confirmed ONVIF → Is ONVIF = true; not ONVIF → false.
                        // The checkbox always shows the verified result being saved.
                        SetOnvifCheck(isOnvif);

                        xml = new XElement("LiveDetails",
                            new XElement("ProtocolType", protocolId),
                            new XElement("URL",      txtURL.Text.Trim()),
                            new XElement("Username", txtUsername.Text.Trim()),
                            new XElement("Password", txtPassword.Password.Trim()),
                            new XElement("TransportProtocol", transport),
                            new XElement("UUID",         txtRtspUuid.Text.Trim()),
                            new XElement("MACAddress",   txtRtspMac.Text.Trim()),
                            new XElement("SerialNumber", txtRtspSerial.Text.Trim()),
                            new XElement("PTZ",          hasPtz  ? "true" : "false"),
                            new XElement("IsONVIF",      isOnvif ? "true" : "false"));
                    }
                    // <LiveDetails> plus the independent <DeviceDiscovery>
                    // section, stored side by side in the same column.
                    liveDetails = LiveDetailsXml.Combine(xml, discoveryXml);
                }
                else if (discoveryXml != null)
                {
                    // No live feed — the DeviceDiscovery section is still saved
                    // on its own so the selected device's discovery details are
                    // not lost.
                    liveDetails = LiveDetailsXml.Combine(discoveryXml);
                }

                // ── Duplicate check ───────────────────────────────────────────
                if (_formName == "DeviceRegistration")
                {
                    int dup = _biz.ValidateDeviceDetails(txtDeviceID.Text,
                                  txtDisplayDeviceID.Text, txtDeviceName.Text, UserSession.CustomerID);
                    if (dup != 0)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage(_formName, 28, dup.ToString(),
                                           UserSession.UserCaptions, ref alertCaption);
                        if (string.IsNullOrWhiteSpace(alertMessage))
                            alertMessage = "A device with this ID, Display ID, or Name already exists.";
                        ShowAlert(alertMessage, alertCaption); return;
                    }
                }
                else if (_formName == "EditDevice")
                {
                    int dup = _biz.ValidateDeviceNameByID(_deviceItemID, txtDeviceName.Text,
                                  txtDeviceID.Text, txtDisplayDeviceID.Text, UserSession.CustomerID);
                    if (dup != 0)
                    {
                        alertMessage = ClsCommon.LoadAlertMessage("DeviceRegistration", 28, dup.ToString(),
                                           UserSession.UserCaptions, ref alertCaption);
                        if (string.IsNullOrWhiteSpace(alertMessage))
                            alertMessage = "A device with this ID, Display ID, or Name already exists.";
                        ShowAlert(alertMessage, alertCaption); return;
                    }
                }

                // ── Save ──────────────────────────────────────────────────────
                var device = new Device
                {
                    DeviceItemID = _deviceItemID,
                    DeviceTypeID = typeId,
                    DeviceID = txtDeviceID.Text,
                    DisplayDeviceID = txtDisplayDeviceID.Text,
                    DeviceName = txtDeviceName.Text,
                    InternalID = txtInternalID.Text,
                    SerialNumber = txtSerialNumber.Text,
                    IsActive = chkIsActive == null || chkIsActive.IsChecked != false,
                    RootFolder = txtRootServer.Text,
                    DeviceFolder = txtDeviceFolderName.Text,
                    IsAutoImport = rdoImportYes.IsChecked == true,
                    IsPortable = rdoPortableYes.IsChecked == true,
                    VideoFolder = rdoPortableYes.IsChecked == true ? txtVideoFolder.Text : "",
                    VideoScanFolder = rdoPortableYes.IsChecked == true ? txtVideoScanFolder.Text : "",
                    IsLiveFeed = rdoLivefeedyes.IsChecked == true,
                    DeviceGroupID = groupId,
                    LiveDetails = liveDetails,
                    AddedByID = UserSession.UserID,
                    IsVehicleDevice = rdoIsvehicleyes.IsChecked == true,
                    VehicleTypeID = (cbVehicle.SelectedItem as ComboItem)?.Id ?? 0,
                    fcol01 = Convert.ToString(cctvserverId)
                };

                int newId = _biz.RegisterDevice(device);
                if (newId != -1)
                {
                    // Update session state (mirrors WinForms)
                    UserSession.DeviceItemID  = newId;
                    UserSession.DeviceID      = txtDisplayDeviceID.Text;
                    UserSession.DeviceTypeID  = typeId;

                    try
                    {
                        _biz.InsertDeviceLog(new DeviceLog
                        {
                            UserID    = UserSession.UserID,
                            LogType   = 8,
                            LogDate   = DateTime.Now,
                            LogNotes  = $"Device:{txtDeviceName.Text}|DeviceID:{txtDeviceID.Text}",
                            LogAction = _formName,
                            FilePath  = "",
                            FileID    = 0
                        });
                    }
                    catch (Exception logEx)
                    {
                        _biz.LogError("InsertDeviceLog: " + logEx.Message);
                    }

                    // Use same caption keys as WinForms: "DeviceRegister" for new, "DeviceUpdate" for edit
                    string successCaption = "";
                    string successMsgKey  = _formName == "EditDevice" ? "DeviceUpdate" : "DeviceRegister";
                    string successMsg = ClsCommon.LoadAlertMessage(
                        _formName == "EditDevice" ? "EditDevice" : _formName,
                        28, successMsgKey, UserSession.UserCaptions, ref successCaption);
                    if (string.IsNullOrWhiteSpace(successMsg))
                        successMsg = _formName == "EditDevice"
                            ? "Device updated successfully."
                            : "Device registered successfully.";

                    ShowAlert(successMsg, successCaption, MessageBoxImage.Information);

                    // Close dialog only when editing from a popup (SearchDeviceList).
                    // For new registrations, return to the Home screen.
                    if (_formName == "EditDevice")
                    {
                        SaveCompleted?.Invoke(this, EventArgs.Empty);
                    }
                    else
                    {
                        var win = System.Windows.Window.GetWindow(this);
                        if (win is AegentVMS.WPF.Windows.MainWindow mainWindow)
                            mainWindow.ShowHome();   // navigate to Home after successful registration
                        else
                            ClearForm();             // fallback when hosted outside the MainWindow
                    }
                }
                else
                {
                    string failCaption = "";
                    string failMsg = ClsCommon.LoadAlertMessage(_formName, 28, "FailRegister",
                                         UserSession.UserCaptions, ref failCaption);
                    if (string.IsNullOrWhiteSpace(failMsg)) failMsg = "Failed to save device. Please try again.";
                    ShowAlert(failMsg, failCaption, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                _biz.LogError($"btnSubmit_Click: {ex.Message}");
                string failCaption = "";
                string failMsg = ClsCommon.LoadAlertMessage(_formName, 28, "LogError",
                                     UserSession.UserCaptions, ref failCaption);
                if (string.IsNullOrWhiteSpace(failMsg)) failMsg = "Error occurred while registering device:";
                ShowAlert(failMsg + ex.Message, failCaption, MessageBoxImage.Error);

            }
            finally
            {
                btnSubmit.IsEnabled = true;
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            var win = System.Windows.Window.GetWindow(this);
            if (win is AegentVMS.WPF.Windows.MainWindow mainWindow)
                mainWindow.ShowHome();
            else if (win != null)
            {
                try { win.DialogResult = false; }
                catch { win.Close(); }
            }
        }

        // ── Close parent dialog window ────────────────────────────────────────
        // Called after Save or Cancel so the popup closes and returns to the grid.

        private void CloseParentDialog()
        {
            var win = (this.Tag as System.Windows.Window)
                      ?? System.Windows.Window.GetWindow(this);

            if (win == null || win == System.Windows.Application.Current.MainWindow)
                return;

            // Defer to the next dispatcher frame so the nested ShowDialog() (success
            // alert) fully unwinds before we close the parent popup. Calling Close()
            // synchronously while a nested modal is still on the stack is silently
            // ignored in WPF release builds.
            win.Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Normal,
                new Action(() =>
                {
                    try { win.DialogResult = true; }
                    catch { win.Close(); }
                }));
        }

        // ── Alert / Status helpers ────────────────────────────────────────────

        private void ShowAlert(string message, string caption = "",
                               MessageBoxImage icon = MessageBoxImage.Warning)
        {
            if (string.IsNullOrWhiteSpace(caption)) caption = "AegentVMS";
            ModernAlert.Show(message, caption,
                System.Windows.MessageBoxButton.OK, icon);
        }

        private void ClearForm()
        {
            txtDeviceID.Text        = "";
            txtDisplayDeviceID.Text = "";
            txtDeviceName.Text      = "";
            txtInternalID.Text      = "";
            txtSerialNumber.Text    = "";
            txtVideoFolder.Text     = "";
            txtVideoScanFolder.Text = "";
            txtRootServer.Text      = "";
            txtDeviceFolderName.Text = "";
            cbServer.SelectedIndex  = 0;
            cbGroup.SelectedIndex      = 0;
            cbDeviceType.SelectedIndex = 0;
            rdoImportNo.IsChecked    = true;
            rdoPortableNo.IsChecked  = true;
            rdoLivefeedNo.IsChecked  = true;
            rdoIsvehicleno.IsChecked = true;
            SetOnvifCheck(false);
            _onvifVerified = false;
            _ipRangeRevealed = false;                    // hide the Refresh RTSP fallback
            if (txtIpRange != null) txtIpRange.Text = "";
            if (pnlRTSPConfig_IpRange != null) pnlRTSPConfig_IpRange.Visibility = Visibility.Collapsed;
            _discoveryResult   = null;   // a new form has no discovered device
            _savedDiscoveryXml = null;
            //SetStatus("Ready");
        }

        // ── Device Discovery XML ──────────────────────────────────────────────

        /// <summary>
        /// Builds the &lt;DeviceDiscovery&gt; XML section for the device the user
        /// selected in the Device Discovery popup — one dedicated tag per piece
        /// of information retrieved during discovery. Written beside
        /// &lt;LiveDetails&gt; in the same column, never nested inside it
        /// (see <see cref="LiveDetailsXml"/>).
        /// </summary>
        private static XElement BuildDeviceDiscoveryXml(AegentVMS.WPF.Windows.DeviceDiscoveryResult r)
            => new XElement(LiveDetailsXml.DiscoverySectionName,
                new XElement("UUID",              r.Uuid),
                new XElement("MACAddress",        r.MacAddress),
                new XElement("SerialNumber",      r.SerialNumber),
                new XElement("Manufacturer",      r.Manufacturer),
                new XElement("Model",             r.Model),
                new XElement("FirmwareVersion",   r.FirmwareVersion),
                new XElement("HardwareId",        r.HardwareId),
                new XElement("IPAddress",         r.IPAddress),
                new XElement("ScopeName",         r.ScopeName),
                new XElement("Location",          r.Location),
                new XElement("DeviceKind",        r.DeviceKind),
                new XElement("DiscoveredVia",     r.DiscoveredVia),
                new XElement("OnvifServiceUri",   r.OnvifServiceUri),
                new XElement("OnvifProfiles",     r.OnvifProfiles),
                new XElement("RtspUri",           r.RtspUri),
                new XElement("TransportProtocol", r.TransportProtocol),
                new XElement("IsONVIF",           r.IsOnvif      ? "true" : "false"),
                new XElement("PTZ",               r.HasPtz       ? "true" : "false"),
                new XElement("Media",             r.HasMedia     ? "true" : "false"),
                new XElement("Imaging",           r.HasImaging   ? "true" : "false"),
                new XElement("Analytics",         r.HasAnalytics ? "true" : "false"),
                new XElement("Events",            r.HasEvents    ? "true" : "false"),
                new XElement("DiscoveredAt",      r.DiscoveredAt.ToString("yyyy-MM-dd HH:mm:ss")));

        //private void SetStatus(string msg)
        //{
        //    if (lblStatus != null) lblStatus.Text = msg;
        //}
    }
}
