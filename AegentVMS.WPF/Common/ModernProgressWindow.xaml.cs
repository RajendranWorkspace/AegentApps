using System;
using System.Windows;
using System.Windows.Input;

namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// Modern themed replacement for a WinForms progress dialog.
    /// Usage:
    ///   var dlg = new ModernProgressWindow("Copying files...");
    ///   dlg.CancelRequested += () => worker.CancelAsync();
    ///   dlg.Owner = ModernAlert.GetOwner();
    ///   dlg.Show();
    ///   ...
    ///   dlg.SetProgress(percent);
    ///   dlg.SetStatus("Copying file 3 of 10...");
    ///   ...
    ///   dlg.Close();
    /// </summary>
    public partial class ModernProgressWindow : Window
    {
        public event Action? CancelRequested;

        public ModernProgressWindow(string title, string initialStatus = "")
        {
            InitializeComponent();
            TitleText.Text = string.IsNullOrWhiteSpace(title) ? "Working..." : title;
            StatusText.Text = initialStatus;

            // Allow dragging the borderless dialog
            MouseLeftButtonDown += (s, e) => DragMove();
        }

        /// <summary>Updates the fill and the percentage label (0-100).</summary>
        public void SetProgress(int percent)
        {
            percent = Math.Max(0, Math.Min(100, percent));
            ColFill.Width = new GridLength(percent, GridUnitType.Star);
            ColRemain.Width = new GridLength(100 - percent, GridUnitType.Star);
            PercentText.Text = $"{percent}%";
        }

        /// <summary>Updates the status line under the progress bar.</summary>
        public void SetStatus(string status)
        {
            StatusText.Text = status ?? string.Empty;
        }

        /// <summary>Hides the Cancel button for non-cancellable operations.</summary>
        public void HideCancel()
        {
            btnCancel.Visibility = Visibility.Collapsed;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            btnCancel.IsEnabled = false;
            btnCancel.Content = "Cancelling...";
            CancelRequested?.Invoke();
        }
    }
}
