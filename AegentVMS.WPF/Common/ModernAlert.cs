using System.Windows;

namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// Drop-in replacement for MessageBox.Show using the app's modern themed dialog.
    /// Usage: ModernAlert.Show("message", "Title", MessageBoxButton.OK, MessageBoxImage.Information)
    /// </summary>
    public static class ModernAlert
    {
        // ── Primary overload (mirrors MessageBox.Show signature) ─────────────

        public static MessageBoxResult Show(
            string message,
            string title               = "",
            MessageBoxButton buttons   = MessageBoxButton.OK,
            MessageBoxImage icon       = MessageBoxImage.Information)
        {
            var owner  = GetActiveWindow();
            var dialog = new ModernAlertWindow(message, title, buttons, icon);

            if (owner != null)
                dialog.Owner = owner;

            dialog.ShowDialog();
            return dialog.Result;
        }

        // ── Convenience shortcuts ─────────────────────────────────────────────

        public static void Info(string message, string title = "Information")
            => Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

        public static void Warn(string message, string title = "Warning")
            => Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

        public static void Error(string message, string title = "Error")
            => Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

        public static MessageBoxResult Confirm(string message, string title = "Confirm")
            => Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);

        // ── Helper ────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the currently active/focused window.
        /// Use this instead of Application.Current.MainWindow when setting Owner
        /// on a dialog — MainWindow is a fixed reference and can cause
        /// "Cannot set Owner to itself" errors when multiple windows are open.
        ///
        /// IMPORTANT: only ever consider genuine AegentVMS windows here. LibVLCSharp.WPF's
        /// VideoView hosts its native video surface via a private "ForegroundWindow" — a bare
        /// System.Windows.Window sized/positioned to match a single video tile — and toggles it
        /// with Hide()/Show() (see ReviewVideoView.HideForegroundWindow/ShowForegroundWindow).
        /// Calling Show() on it briefly makes Windows treat it as the active window, so a naive
        /// "first IsActive window" scan can pick that tile-sized helper window as the Owner
        /// instead of MainWindow — which centers the alert over one video tile instead of the
        /// app (this is what caused the "No video found" alert to appear over the 4th tile in
        /// ReviewVideoView instead of screen-center). Filtering to our own namespace excludes it.
        /// </summary>
        public static Window? GetOwner()
        {
            foreach (Window w in Application.Current.Windows)
                if (w.IsActive && IsAppWindow(w)) return w;
            return Application.Current.MainWindow;
        }

        private static bool IsAppWindow(Window w) =>
            w.GetType().Namespace?.StartsWith("AegentVMS.WPF") == true;

        private static Window? GetActiveWindow() => GetOwner();
    }
}
