using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace AegentVMS.WPF.Common
{
    public partial class DateTimePicker : UserControl
    {
        // ── Dependency property ───────────────────────────────────────────────

        public static readonly DependencyProperty SelectedDateTimeProperty =
            DependencyProperty.Register(
                nameof(SelectedDateTime),
                typeof(DateTime?),
                typeof(DateTimePicker),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedDateTimeChanged));

        public DateTime? SelectedDateTime
        {
            get => (DateTime?)GetValue(SelectedDateTimeProperty);
            set => SetValue(SelectedDateTimeProperty, value);
        }

        private static void OnSelectedDateTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DateTimePicker dtp)
                dtp.SyncFromProperty();
        }

        // ── State ─────────────────────────────────────────────────────────────

        private int  _hour   = 12;   // 1..12
        private int  _minute = 0;    // 0..59
        private bool _isAm   = true;
        private bool _suppressCalendarEvent = false;
        private bool _navButtonsSetup = false;

        // ── Init ──────────────────────────────────────────────────────────────

        public DateTimePicker()
        {
            InitializeComponent();
            UpdateDisplay();
        }

        // ── Popup events ─────────────────────────────────────────────────────
        //
        //  The ToggleButton (PART_Toggle) drives Popup.IsOpen via a TwoWay binding.
        //  This is the same pattern WPF's ComboBox uses — it prevents the
        //  StaysOpen=False dismiss from racing against our own open call.
        //  popup_Opened is the right place to sync the calendar.

        private void popup_Opened(object sender, EventArgs e)
        {
            // Sync calendar selection & display to current value
            _suppressCalendarEvent = true;
            var dt = SelectedDateTime;
            if (dt.HasValue)
            {
                cal.SelectedDate = dt.Value.Date;
                cal.DisplayDate  = dt.Value.Date;
            }
            else
            {
                cal.SelectedDate = null;
                cal.DisplayDate  = DateTime.Today;
            }
            cal.DisplayMode = CalendarMode.Month;
            _suppressCalendarEvent = false;

            // Ensure nav buttons start hidden each time the picker opens
            Dispatcher.BeginInvoke(
                new Action(HideNavButtons),
                System.Windows.Threading.DispatcherPriority.Loaded);

            // Accent border while open
            mainBorder.BorderBrush = FindResource("AccentBrush") as System.Windows.Media.Brush
                                     ?? mainBorder.BorderBrush;
        }

        private void popup_Closed(object sender, EventArgs e)
        {
            // Restore normal border
            mainBorder.BorderBrush = FindResource("BorderBrush") as System.Windows.Media.Brush
                                     ?? mainBorder.BorderBrush;
        }

        // ── Calendar ─────────────────────────────────────────────────────────

        private void cal_Loaded(object sender, RoutedEventArgs e)
        {
            if (_navButtonsSetup) return;
            _navButtonsSetup = true;

            // Register hover events once — handlers do a fresh lookup each time
            // so stale references after CalendarItem recreation are not an issue.
            cal.MouseEnter += (s, _) => SetNavButtonsOpacity(1);
            cal.MouseLeave += (s, _) => SetNavButtonsOpacity(0);

            // Hide after first layout pass. NOTE: this deferral (DispatcherPriority.Loaded)
            // is required — CalendarItem is generated lazily by Calendar's own template and
            // is not yet in the visual tree at the moment cal_Loaded fires, so a synchronous
            // lookup here would silently find nothing.
            Dispatcher.BeginInvoke(
                new Action(() => SetNavButtonsOpacity(0)),
                System.Windows.Threading.DispatcherPriority.Loaded);
        }

        // Called from popup_Opened so buttons are hidden each time the picker opens.
        private void HideNavButtons() => SetNavButtonsOpacity(0);

        private void SetNavButtonsOpacity(double opacity)
        {
            var item = FindVisualChild<CalendarItem>(cal);
            if (item == null) return;

            // Calendar doesn't support key-based style lookup for its Previous/Next
            // buttons (unlike e.g. DayTitleTemplateResourceKey), so the themed arrow
            // styles from InputStyles.xaml have to be applied directly here. Re-applied
            // on every call (cheap) since CalendarItem can be regenerated, e.g. when
            // switching between Month/Year/Decade DisplayMode.
            if (item.Template?.FindName("PART_PreviousButton", item) is Button prev)
            {
                prev.Style = TryFindResource("CalendarPreviousButtonStyle") as Style ?? prev.Style;
                prev.Opacity = opacity;
            }
            if (item.Template?.FindName("PART_NextButton", item) is Button next)
            {
                next.Style = TryFindResource("CalendarNextButtonStyle") as Style ?? next.Style;
                next.Opacity = opacity;
            }
        }

        private static T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T t) return t;
                var found = FindVisualChild<T>(child);
                if (found != null) return found;
            }
            return null;
        }

        private void cal_SelectedDatesChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressCalendarEvent) return;
            CommitValue();
            // Close after picking a date (user can still spin time)
            popup.IsOpen = false;
        }

        // ── Hour spinner ─────────────────────────────────────────────────────

        private void btnHourUp_Click(object sender, RoutedEventArgs e)
        {
            _hour = _hour % 12 + 1;
            RefreshTimeDisplay();
            CommitValue();
        }

        private void btnHourDown_Click(object sender, RoutedEventArgs e)
        {
            _hour = (_hour - 2 + 12) % 12 + 1;
            RefreshTimeDisplay();
            CommitValue();
        }

        // ── Minute spinner ───────────────────────────────────────────────────

        private void btnMinUp_Click(object sender, RoutedEventArgs e)
        {
            _minute = (_minute + 1) % 60;
            RefreshTimeDisplay();
            CommitValue();
        }

        private void btnMinDown_Click(object sender, RoutedEventArgs e)
        {
            _minute = (_minute - 1 + 60) % 60;
            RefreshTimeDisplay();
            CommitValue();
        }

        // ── AM / PM toggle ───────────────────────────────────────────────────

        private void btnAmPm_Click(object sender, RoutedEventArgs e)
        {
            _isAm = !_isAm;
            btnAmPm.Content = _isAm ? "AM" : "PM";
            CommitValue();
        }

        // ── Helpers ──────────────────────────────────────────────────────────

        private void CommitValue()
        {
            var date   = cal.SelectedDate ?? DateTime.Today;
            int hour24 = To24Hour(_hour, _isAm);
            SelectedDateTime = date.Date.AddHours(hour24).AddMinutes(_minute);
            UpdateDisplay();
        }

        private void SyncFromProperty()
        {
            var dt = SelectedDateTime;
            if (dt.HasValue)
            {
                int h = dt.Value.Hour;
                _isAm   = h < 12;
                _hour   = h % 12 == 0 ? 12 : h % 12;
                _minute = dt.Value.Minute;
            }
            else
            {
                _hour = 12; _minute = 0; _isAm = true;
            }
            RefreshTimeDisplay();
            UpdateDisplay();
        }

        private void RefreshTimeDisplay()
        {
            txtHour.Text    = _hour.ToString();
            txtMin.Text     = _minute.ToString("D2");
            btnAmPm.Content = _isAm ? "AM" : "PM";
        }

        private void UpdateDisplay()
        {
            var dt = SelectedDateTime;
            txtDisplay.Text = dt.HasValue
                ? dt.Value.ToString("MM/dd/yyyy hh:mm tt")
                : string.Empty;
        }

        private static int To24Hour(int hour12, bool isAm)
        {
            if (isAm) return hour12 == 12 ? 0  : hour12;
            else      return hour12 == 12 ? 12 : hour12 + 12;
        }
    }
}
