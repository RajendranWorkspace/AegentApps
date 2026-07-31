using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace AegentVMS.WPF.Common
{
    /// <summary>
    /// A ComboBox that shows a live search/filter TextBox at the top of its dropdown.
    /// Works with any ItemsSource — compares against the DisplayMemberPath or ToString().
    /// Usage in XAML:  <common:FilteredComboBox ... />
    /// </summary>
    public class FilteredComboBox : ComboBox
    {
        // ── Dependency property for the filter placeholder text ───────────────
        public static readonly DependencyProperty FilterPlaceholderProperty =
            DependencyProperty.Register(nameof(FilterPlaceholder), typeof(string),
                typeof(FilteredComboBox), new PropertyMetadata("Search…"));

        public string FilterPlaceholder
        {
            get => (string)GetValue(FilterPlaceholderProperty);
            set => SetValue(FilterPlaceholderProperty, value);
        }

        // ── Private state ─────────────────────────────────────────────────────

        private TextBox?        _filterBox;
        private ICollectionView? _view;
        private string          _filterText = "";

        // ── Constructor ───────────────────────────────────────────────────────

        static FilteredComboBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(FilteredComboBox),
                new FrameworkPropertyMetadata(typeof(ComboBox)));
        }

        public FilteredComboBox()
        {
            DropDownOpened  += OnDropDownOpened;
            DropDownClosed  += OnDropDownClosed;
        }

        // ── Template / part wiring ────────────────────────────────────────────

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // Find the filter TextBox injected by the style
            _filterBox = GetTemplateChild("PART_FilterBox") as TextBox;
            if (_filterBox != null)
            {
                _filterBox.TextChanged   += FilterBox_TextChanged;
                _filterBox.PreviewKeyDown+= FilterBox_PreviewKeyDown;
            }
        }

        // ── ItemsSource binding ───────────────────────────────────────────────

        protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
        {
            base.OnItemsSourceChanged(oldValue, newValue);
            _view = newValue != null
                ? CollectionViewSource.GetDefaultView(newValue)
                : null;
        }

        // ── Dropdown open/close ───────────────────────────────────────────────

        private void OnDropDownOpened(object? sender, EventArgs e)
        {
            _filterText = "";
            if (_filterBox != null)
            {
                _filterBox.Text = "";
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,
                    new Action(() => _filterBox.Focus()));
            }
            ApplyFilter();
        }

        private void OnDropDownClosed(object? sender, EventArgs e)
        {
            _filterText = "";
            ApplyFilter();
            if (_filterBox != null) _filterBox.Text = "";
        }

        // ── Filter logic ──────────────────────────────────────────────────────

        private void FilterBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _filterText = _filterBox?.Text ?? "";
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            if (_view == null) return;

            if (string.IsNullOrWhiteSpace(_filterText))
            {
                _view.Filter = null;
            }
            else
            {
                string lower = _filterText.ToLowerInvariant();
                _view.Filter = item =>
                {
                    if (item == null) return false;

                    // Try DisplayMemberPath first
                    string display = GetDisplayText(item);
                    return display.ToLowerInvariant().Contains(lower);
                };
            }
        }

        private string GetDisplayText(object item)
        {
            if (!string.IsNullOrEmpty(DisplayMemberPath))
            {
                try
                {
                    var prop = TypeDescriptor.GetProperties(item)[DisplayMemberPath];
                    if (prop != null)
                        return prop.GetValue(item)?.ToString() ?? "";
                }
                catch { }
            }
            return item.ToString() ?? "";
        }

        // ── Keyboard: Escape closes, Enter/arrows move to list ────────────────

        private void FilterBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                IsDropDownOpen = false;
                e.Handled = true;
            }
            else if (e.Key == Key.Down || e.Key == Key.Enter)
            {
                // Move focus into the item list
                MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                e.Handled = true;
            }
        }
    }
}
