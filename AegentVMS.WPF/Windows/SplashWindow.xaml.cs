using System.Reflection;
using System.Windows;

namespace AegentVMS.WPF.Windows
{
    /// <summary>
    /// Lightweight splash screen shown immediately when the exe is clicked.
    /// Keeps the UI responsive while heavy startup work (LibVLC init, DB open,
    /// update check) runs on a background thread.
    ///
    /// Usage:
    /// <code>
    ///   var splash = new SplashWindow();
    ///   splash.Show();
    ///   splash.SetStatus("Initialising video engine…");
    ///   // ... do work ...
    ///   splash.Close();
    /// </code>
    ///
    /// <para>All <see cref="SetStatus"/> calls are safe to make from any thread —
    /// they dispatch to the UI thread internally.</para>
    /// </summary>
    public partial class SplashWindow : Window
    {
        public SplashWindow()
        {
            InitializeComponent();

            // Show the running version number in the footer.
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            if (version != null)
                VersionText.Text = $"v{version.Major}.{version.Minor}.{version.Build}";
        }

        /// <summary>
        /// Updates the status message shown below the progress bar.
        /// Thread-safe — dispatches to the UI thread when called from a background thread.
        /// </summary>
        public void SetStatus(string message)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.Invoke(() => SetStatus(message));
                return;
            }
            StatusText.Text = message;
        }
    }
}
