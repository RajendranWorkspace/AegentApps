using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace AegentVMS.WPF.Common
{
    public partial class ModernAlertWindow : Window
    {
        public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

        // Icon characters + colours
        private static readonly string InfoIcon    = "i";
        private static readonly string SuccessIcon = "✓";
        private static readonly string WarnIcon    = "!";
        private static readonly string ErrorIcon   = "✕";
        private static readonly string QuestionIcon= "?";

        private static readonly Color InfoColor    = Color.FromRgb(59,  130, 246);  // blue
        private static readonly Color SuccessColor = Color.FromRgb(34,  197, 94);   // green
        private static readonly Color WarnColor    = Color.FromRgb(245, 158, 11);   // amber
        private static readonly Color ErrorColor   = Color.FromRgb(239, 68,  68);   // red
        private static readonly Color QuestionColor= Color.FromRgb(139, 92,  246);  // purple

        public ModernAlertWindow(string message, string title,
            MessageBoxButton buttons, MessageBoxImage icon)
        {
            InitializeComponent();
            TitleText.Text   = string.IsNullOrWhiteSpace(title) ? GetDefaultTitle(icon) : title;
            MessageText.Text = message;
            ApplyIcon(icon);
            BuildButtons(buttons);

            // Allow dragging the dialog
            MouseLeftButtonDown += (s, e) => DragMove();

            // WindowStartupLocation="CenterOwner" centers against the owner's
            // RestoreBounds, not its actual on-screen bounds. When the owner is
            // maximized (as MainWindow always is), that puts the dialog off in a
            // corner/quadrant of the screen instead of the true center. Position
            // it manually once we know our own rendered size.
            Loaded += ModernAlertWindow_Loaded;
        }

        private void ModernAlertWindow_Loaded(object sender, RoutedEventArgs e)
        {
            CenterOnScreen();
        }

        /// <summary>
        /// Centers the dialog on the monitor's actual working area (taskbar
        /// excluded), instead of trusting Owner.Left/Top/ActualWidth/ActualHeight.
        /// Those owner properties are unreliable for a maximized/chromed window —
        /// they can include off-screen resize-border overflow or reflect stale
        /// RestoreBounds — which previously caused the dialog to land off-center
        /// (observed drifting toward the bottom-right of the screen). Going
        /// straight to the physical monitor's work area guarantees the dialog is
        /// always centered on screen regardless of the owner window's geometry.
        /// </summary>
        private void CenterOnScreen()
        {
            var referenceWindow = Owner ?? Application.Current?.MainWindow;

            System.Windows.Forms.Screen screen;
            try
            {
                IntPtr hwnd = referenceWindow != null
                    ? new WindowInteropHelper(referenceWindow).Handle
                    : IntPtr.Zero;

                screen = hwnd != IntPtr.Zero
                    ? System.Windows.Forms.Screen.FromHandle(hwnd)
                    : System.Windows.Forms.Screen.PrimaryScreen;
            }
            catch
            {
                screen = System.Windows.Forms.Screen.PrimaryScreen;
            }

            // Screen.WorkingArea is in device pixels — convert to WPF DIUs using
            // this window's own DPI transform so the math is correct on scaled displays.
            double dpiX = 1.0, dpiY = 1.0;
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
            {
                dpiX = source.CompositionTarget.TransformToDevice.M11;
                dpiY = source.CompositionTarget.TransformToDevice.M22;
            }

            var wa = screen.WorkingArea;
            double areaLeft   = wa.Left   / dpiX;
            double areaTop    = wa.Top    / dpiY;
            double areaWidth  = wa.Width  / dpiX;
            double areaHeight = wa.Height / dpiY;

            Left = areaLeft + (areaWidth  - ActualWidth)  / 2;
            Top  = areaTop  + (areaHeight - ActualHeight) / 2;
        }

        // ── Icon / colour ─────────────────────────────────────────────────────

        private static string GetDefaultTitle(MessageBoxImage icon) => icon switch
        {
            MessageBoxImage.Information => "Information",
            MessageBoxImage.Warning     => "Warning",
            MessageBoxImage.Error       => "Error",
            MessageBoxImage.Question    => "Confirm",
            _                           => "Alert"
        };

        private void ApplyIcon(MessageBoxImage icon)
        {
            Color clr;
            string glyph;
            switch (icon)
            {
                case MessageBoxImage.Information:
                    clr = InfoColor;    glyph = InfoIcon;     break;
                case MessageBoxImage.Warning:
                    clr = WarnColor;    glyph = WarnIcon;     break;
                case MessageBoxImage.Error:   // Error = Stop = 16
                    clr = ErrorColor;   glyph = ErrorIcon;    break;
                case MessageBoxImage.Question:
                    clr = QuestionColor; glyph = QuestionIcon; break;
                default:
                    clr = InfoColor;    glyph = InfoIcon;     break;
            }

            var brush        = new SolidColorBrush(clr);
            IconCircle.Background = brush;
            TopBar.Background     = brush;
            IconText.Text         = glyph;
        }

        // ── Buttons ───────────────────────────────────────────────────────────

        private void BuildButtons(MessageBoxButton buttons)
        {
            switch (buttons)
            {
                case MessageBoxButton.OK:
                    AddButton("OK", MessageBoxResult.OK,
                        new SolidColorBrush(Color.FromRgb(59, 130, 246)), isDefault: true);
                    break;

                case MessageBoxButton.OKCancel:
                    AddButton("Cancel", MessageBoxResult.Cancel,
                         new SolidColorBrush(Color.FromRgb(220, 38, 38)));
                    AddButton("OK", MessageBoxResult.OK,
                        new SolidColorBrush(Color.FromRgb(59, 130, 246)), isDefault: true);
                    break;

                case MessageBoxButton.YesNo:
                    AddButton("No", MessageBoxResult.No,
                       new SolidColorBrush(Color.FromRgb(220, 38, 38)));
                    AddButton("Yes", MessageBoxResult.Yes,
                        new SolidColorBrush(Color.FromRgb(59, 130, 246)), isDefault: true);
                    break;

                case MessageBoxButton.YesNoCancel:
                    AddButton("Cancel", MessageBoxResult.Cancel,
                         new SolidColorBrush(Color.FromRgb(220, 38, 38)));
                    AddButton("No", MessageBoxResult.No,
                        new SolidColorBrush(Color.FromRgb(239, 68, 68)));
                    AddButton("Yes", MessageBoxResult.Yes,
                        new SolidColorBrush(Color.FromRgb(59, 130, 246)), isDefault: true);
                    break;
            }
        }

        private void AddButton(string label, MessageBoxResult result,
            SolidColorBrush bg, bool isDefault = false)
        {
            var btn = new Button
            {
                Content    = label,
                Background = bg,
                Style      = (Style)FindResource("AlertOkBtn"),
                Margin     = new Thickness(8, 0, 0, 0),
                IsDefault  = isDefault
            };
            btn.Click += (s, e) =>
            {
                Result       = result;
                DialogResult = (result == MessageBoxResult.OK || result == MessageBoxResult.Yes);
            };
            ButtonPanel.Children.Add(btn);
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Result       = MessageBoxResult.Cancel;
            DialogResult = false;
        }
    }
}
