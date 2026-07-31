using AegentVMS.WPF.Views;
using System.Windows;

namespace AegentVMS.WPF.Windows
{
    /// <summary>
    /// Dialog wrapper for <see cref="DeviceRegistrationView"/>.
    /// Mirrors WinForms: new DeviceRegistration("EditDevice", deviceItemID, "", "").ShowDialog();
    /// </summary>
    public partial class DeviceRegistrationWindow : Window
    {
        public DeviceRegistrationWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Opens the registration form in edit mode for an existing device.
        /// </summary>
        public DeviceRegistrationWindow(string formName, int deviceItemID) : this()
        {
            var view = new DeviceRegistrationView(formName, deviceItemID);
            view.SaveCompleted += (_, __) => Close();
            ((System.Windows.Controls.Grid)Content).Children.Clear();
            ((System.Windows.Controls.Grid)Content).Children.Add(view);
        }

        /// <summary>
        /// Same as above, but lets the caller say which module's permissions govern
        /// the Submit button — e.g. Live Devices opens this passing "LiveDetails" so
        /// Submit is gated on Live Devices' own Update permission, not
        /// DeviceRegistration's.
        /// </summary>
        public DeviceRegistrationWindow(string formName, int deviceItemID, string permissionModuleKey) : this()
        {
            var view = new DeviceRegistrationView(formName, deviceItemID, permissionModuleKey);
            view.SaveCompleted += (_, __) => Close();
            ((System.Windows.Controls.Grid)Content).Children.Clear();
            ((System.Windows.Controls.Grid)Content).Children.Add(view);
        }

        /// <summary>
        /// Opens the registration form for a newly discovered P3000 device,
        /// pre-filling Device ID and Device Name from the scan result.
        /// </summary>
        public DeviceRegistrationWindow(string formName, string deviceId, string deviceName) : this()
        {
            var view = new DeviceRegistrationView(formName, deviceId, deviceName);
            view.SaveCompleted += (_, __) => Close();
            ((System.Windows.Controls.Grid)Content).Children.Clear();
            ((System.Windows.Controls.Grid)Content).Children.Add(view);
        }
    }
}
