using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// Item model for <see cref="MultiSelectFilteredComboBox"/>.
    /// </summary>
    public class MultiSelectOption : INotifyPropertyChanged
    {
        public object? Value { get; set; }
        public string Text { get; set; } = "";

        private bool _isChecked;
        public bool IsChecked
        {
            get => _isChecked;
            set { if (_isChecked != value) { _isChecked = value; OnPropertyChanged(); } }
        }

        // FilteredComboBox filters on ToString()
        public override string ToString() => Text;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>
    /// A FilteredComboBox whose dropdown shows CheckBox items and stays open
    /// while the user toggles them. The closed box shows the checked item
    /// names (or <see cref="AllItemsText"/> when nothing is checked).
    /// ItemsSource must be a collection of <see cref="MultiSelectOption"/>.
    /// Usage in XAML:  <common:MultiSelectFilteredComboBox ... />
    /// </summary>
    public class MultiSelectFilteredComboBox : FilteredComboBox
    {
        static MultiSelectFilteredComboBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(MultiSelectFilteredComboBox),
                new FrameworkPropertyMetadata(typeof(MultiSelectFilteredComboBox)));
        }

        // ── DisplayText (read in the control template) ────────────────────────
        public static readonly DependencyProperty DisplayTextProperty =
            DependencyProperty.Register(nameof(DisplayText), typeof(string),
                typeof(MultiSelectFilteredComboBox), new PropertyMetadata(""));

        public string DisplayText
        {
            get => (string)GetValue(DisplayTextProperty);
            set => SetValue(DisplayTextProperty, value);
        }

        // ── DisplayToolTip (full list of checked names, for the closed box) ───
        public static readonly DependencyProperty DisplayToolTipProperty =
            DependencyProperty.Register(nameof(DisplayToolTip), typeof(string),
                typeof(MultiSelectFilteredComboBox), new PropertyMetadata(""));

        public string DisplayToolTip
        {
            get => (string)GetValue(DisplayToolTipProperty);
            set => SetValue(DisplayToolTipProperty, value);
        }

        // ── AllItemsText (shown when nothing is checked) ──────────────────────
        public static readonly DependencyProperty AllItemsTextProperty =
            DependencyProperty.Register(nameof(AllItemsText), typeof(string),
                typeof(MultiSelectFilteredComboBox),
                new PropertyMetadata("", (d, e) => ((MultiSelectFilteredComboBox)d).UpdateDisplayText()));

        public string AllItemsText
        {
            get => (string)GetValue(AllItemsTextProperty);
            set => SetValue(AllItemsTextProperty, value);
        }

        // ── Footer button captions ────────────────────────────────────────────
        public static readonly DependencyProperty ClearButtonTextProperty =
            DependencyProperty.Register(nameof(ClearButtonText), typeof(string),
                typeof(MultiSelectFilteredComboBox), new PropertyMetadata("Clear"));

        public string ClearButtonText
        {
            get => (string)GetValue(ClearButtonTextProperty);
            set => SetValue(ClearButtonTextProperty, value);
        }

        public static readonly DependencyProperty OkButtonTextProperty =
            DependencyProperty.Register(nameof(OkButtonText), typeof(string),
                typeof(MultiSelectFilteredComboBox), new PropertyMetadata("OK"));

        public string OkButtonText
        {
            get => (string)GetValue(OkButtonTextProperty);
            set => SetValue(OkButtonTextProperty, value);
        }

        // ── Template parts (Clear / OK footer) ────────────────────────────────

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();   // FilteredComboBox wires PART_FilterBox

            if (GetTemplateChild("PART_ClearButton") is System.Windows.Controls.Button clear)
                clear.Click += (_, __) => ClearSelection();   // stays open so the user sees it

            if (GetTemplateChild("PART_OkButton") is System.Windows.Controls.Button ok)
                ok.Click += (_, __) => IsDropDownOpen = false;
        }

        // ── Public API ────────────────────────────────────────────────────────

        public IEnumerable<MultiSelectOption> Options
            => (ItemsSource as IEnumerable)?.OfType<MultiSelectOption>()
               ?? Enumerable.Empty<MultiSelectOption>();

        public IEnumerable<MultiSelectOption> CheckedOptions
            => Options.Where(o => o.IsChecked);

        public IEnumerable<object?> CheckedValues
            => CheckedOptions.Select(o => o.Value);

        public void ClearSelection()
        {
            foreach (var o in Options) o.IsChecked = false;
        }

        // ── ItemsSource wiring ────────────────────────────────────────────────

        protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
        {
            base.OnItemsSourceChanged(oldValue, newValue);

            if (oldValue != null)
                foreach (var o in oldValue.OfType<MultiSelectOption>())
                    o.PropertyChanged -= Option_PropertyChanged;

            if (newValue != null)
                foreach (var o in newValue.OfType<MultiSelectOption>())
                    o.PropertyChanged += Option_PropertyChanged;

            UpdateDisplayText();
        }

        private void Option_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MultiSelectOption.IsChecked))
                UpdateDisplayText();
        }

        /// <summary>Names shown in the closed box before collapsing to "+N more".</summary>
        private const int MaxNamesShown = 2;

        private void UpdateDisplayText()
        {
            var names = CheckedOptions.Select(o => o.Text).ToList();
            DisplayToolTip = names.Count > 0 ? string.Join(", ", names) : AllItemsText;
            if (names.Count == 0)
                DisplayText = AllItemsText;
            else if (names.Count <= MaxNamesShown)
                DisplayText = string.Join(", ", names);
            else
                DisplayText = string.Join(", ", names.Take(MaxNamesShown))
                              + $" +{names.Count - MaxNamesShown} more";
        }

        // ── Item click toggles the checkbox without closing the dropdown ─────

        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);
            if (element is ComboBoxItem cbi)
            {
                cbi.PreviewMouseLeftButtonDown += Item_PreviewMouseLeftButtonDown;
                cbi.PreviewMouseLeftButtonUp += Item_PreviewMouseLeftButtonUp;
                cbi.PreviewKeyDown += Item_PreviewKeyDown;
            }
        }

        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            base.ClearContainerForItemOverride(element, item);
            if (element is ComboBoxItem cbi)
            {
                cbi.PreviewMouseLeftButtonDown -= Item_PreviewMouseLeftButtonDown;
                cbi.PreviewMouseLeftButtonUp -= Item_PreviewMouseLeftButtonUp;
                cbi.PreviewKeyDown -= Item_PreviewKeyDown;
            }
        }

        private void Item_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is ComboBoxItem cbi && cbi.Content is MultiSelectOption opt)
            {
                opt.IsChecked = !opt.IsChecked;
                e.Handled = true;   // keep the dropdown open, no item selection
            }
        }

        private void Item_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // ComboBoxItem commits selection (and closes the popup) on mouse-up,
            // so that has to be swallowed too — Down alone is not enough.
            if (sender is ComboBoxItem cbi && cbi.Content is MultiSelectOption)
                e.Handled = true;
        }

        private void Item_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space && sender is ComboBoxItem cbi && cbi.Content is MultiSelectOption opt)
            {
                opt.IsChecked = !opt.IsChecked;
                e.Handled = true;
            }
        }
    }
}
