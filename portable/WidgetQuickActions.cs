using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace NghiLe
{
    internal sealed partial class Widget
    {
        private void BuildWidgetMenu()
        {
            var menu = new ContextMenu();
            ContextMenuOpening += (s, e) => PopulateWidgetMenu(menu);
            ContextMenu = menu;
        }

        private void PopulateWidgetMenu(ContextMenu menu)
        {
            var local = DateTimeOffset.UtcNow.ToOffset(HolidayCountdown.VietnamOffset);
            var current = GetHoliday(local);
            var primary = host ?? this;
            string id = current.HasValue ? current.Value.Id : null;
            bool pinned = id != null && primary.config.PinnedOccasionIds.Contains(id);

            menu.Items.Clear();
            var occasions = new MenuItem { Header = "Đổi dịp" };
            if (IsCompanion)
            {
                foreach (var occasion in primary.WidgetOccasions())
                    occasions.Items.Add(WidgetMenuAction(occasion.Value.Replace("_", "__"), () => SelectCompanionOccasion(occasion.Key),
                        occasion.Key == profile.OccasionId));
            }
            else
            {
                foreach (var occasion in HolidayCountdown.UpcomingTracked(config, local))
                    occasions.Items.Add(WidgetMenuAction(occasion.Name.Replace("_", "__"), () => SelectWidgetOccasion(occasion),
                        current.HasValue && current.Value.Key == occasion.Key));
            }
            occasions.IsEnabled = occasions.Items.Count != 0;
            menu.Items.Add(occasions);

            var pin = WidgetMenuAction(pinned ? "Bỏ ghim dịp này" : "Ghim dịp này", () =>
            {
                if (!primary.SavePin(id, !pinned))
                {
                    MessageBox.Show(this, "Không lưu được thay đổi ghim. Hãy thử lại.", ProductName,
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (primary.settingsWindow != null) primary.settingsWindow.RefreshUpcoming(local, force: true);
            });
            bool tracked = id != null && PinnedOccasions.IsTracked(primary.config, id);
            pin.IsEnabled = tracked && (pinned || primary.config.PinnedOccasionIds.Length < PinnedOccasions.Limit);
            if (!pin.IsEnabled)
            {
                pin.ToolTip = tracked ? "Đã ghim tối đa ba dịp." : "Hãy theo dõi dịp này trước khi ghim.";
                ToolTipService.SetShowOnDisabled(pin, true);
            }
            menu.Items.Add(pin);
            menu.Items.Add(WidgetMenuAction("Mở lịch tháng", primary.OpenWidgetCalendar));
            menu.Items.Add(new Separator());
            menu.Items.Add(WidgetMenuAction("Khóa vị trí widget", TogglePositionLock, config.PositionLocked));
        }

        private static MenuItem WidgetMenuAction(string label, Action action, bool selected = false)
        {
            var item = new MenuItem { Header = label, IsChecked = selected };
            item.Click += (s, e) => action();
            return item;
        }

        private void SelectWidgetOccasion(HolidayOccurrence occasion)
        {
            config.DisplayedOccurrenceKey = occasion.Key;
            UpdateClock();
            ScheduleSave();
        }

        private void OpenWidgetCalendar()
        {
            if (!IsVisible) ShowWidget();
            OpenSettings(true, showMonthCalendar: true);
        }

        private void TogglePositionLock()
        {
            config.PositionLocked = !config.PositionLocked;
            if (!Persist())
            {
                config.PositionLocked = !config.PositionLocked;
                if (IsCompanion) profile.PositionLocked = config.PositionLocked;
                MessageBox.Show(this, "Không lưu được trạng thái khóa widget. Hãy thử lại.", ProductName,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            SetResizeCursor(WidgetEdge.None);
        }

        private void SnapToScreenEdge()
        {
            var source = PresentationSource.FromVisual(this);
            if (source == null) return;
            var area = Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;
            var inverse = source.CompositionTarget.TransformFromDevice;
            var start = inverse.Transform(new Point(area.Left, area.Top));
            var end = inverse.Transform(new Point(area.Right, area.Bottom));
            Left = SnapCoordinate(Left, start.X, end.X - Width);
            Top = SnapCoordinate(Top, start.Y, end.Y - Height);
        }

        private static double SnapCoordinate(double position, double near, double far)
        {
            const double threshold = 10;
            if (far < near) return position;
            if (Math.Abs(position - near) <= threshold) return near;
            if (Math.Abs(position - far) <= threshold) return far;
            return position;
        }

        private void AddSecondDisplayOption(StackPanel fields)
        {
            var input = CreateSwitch("Ẩn giây", "Chỉ hiện giờ và phút trên widget", config.HideSeconds);
            input.Name = "HideSeconds";
            AutomationProperties.SetName(input, "Ẩn giây");
            RoutedEventHandler savePreference = (s, e) =>
            {
                bool hide = input.IsChecked == true;
                if (config.HideSeconds == hide) return;
                config.HideSeconds = hide;
                if (Persist())
                {
                    ApplySecondVisibility();
                    return;
                }
                config.HideSeconds = !hide;
                if (IsCompanion) profile.HideSeconds = config.HideSeconds;
                input.IsChecked = config.HideSeconds;
                MessageBox.Show(settingsWindow ?? (Window)companionSettings ?? this,
                    "Không lưu được tùy chọn ẩn giây. Hãy thử lại.", ProductName, MessageBoxButton.OK, MessageBoxImage.Warning);
            };
            input.Checked += savePreference;
            input.Unchecked += savePreference;
            AddOptionRow(fields, input);
        }

        private int CheckWidgetQuickActions()
        {
            var selection = config.SelectedHolidays;
            var displayed = config.DisplayedOccurrenceKey;
            config.SelectedHolidays = new[] { HolidaySetting.LunarNewYear, HolidaySetting.NewYear };
            UpdateClock();

            PopulateWidgetMenu(ContextMenu);
            var choose = (MenuItem)ContextMenu.Items[0];
            if (choose.Items.Count != 2) return 184;
            var newYear = choose.Items.Cast<MenuItem>().Single(item => Equals(item.Header, "Tết Dương lịch"));
            newYear.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if (displayedTheme != HolidayTheme.NewYear) return 185;

            PopulateWidgetMenu(ContextMenu);
            ((MenuItem)ContextMenu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if (!file.Read().PinnedOccasionIds.Contains(HolidaySetting.NewYear)) return 186;
            PopulateWidgetMenu(ContextMenu);
            var unpin = (MenuItem)ContextMenu.Items[1];
            if (!Equals(unpin.Header, "Bỏ ghim dịp này")) return 187;
            unpin.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if (file.Read().PinnedOccasionIds.Contains(HolidaySetting.NewYear)) return 187;

            ((MenuItem)ContextMenu.Items[2]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            var calendarTab = (TabItem)LogicalTreeHelper.FindLogicalNode(settingsWindow, "UpcomingTab");
            var view = (Button)LogicalTreeHelper.FindLogicalNode(calendarTab.Content as DependencyObject, "SwitchUpcomingView");
            if (!calendarTab.IsSelected || view == null || !Equals(view.Content, "Xem danh sách")) return 188;

            ((MenuItem)ContextMenu.Items[4]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if (!config.PositionLocked || !file.Read().PositionLocked) return 189;
            StartEdgeResize(WidgetEdge.Right, PointToScreen(new Point(Width, Height / 2)));
            if (resizing || IsMouseCaptured) return 190;
            trayMenu.MenuItems.Cast<Forms.MenuItem>().Single(item => item.Text == "Khóa vị trí widget").PerformClick();
            if (config.PositionLocked || file.Read().PositionLocked ||
                SnapCoordinate(11, 0, 100) != 11 || SnapCoordinate(9, 0, 100) != 0 ||
                SnapCoordinate(95, 0, 100) != 100) return 191;

            var options = (TabItem)LogicalTreeHelper.FindLogicalNode(settingsWindow, "OptionsTab");
            options.IsSelected = true;
            var seconds = (CheckBox)LogicalTreeHelper.FindLogicalNode(optionsPage, "HideSeconds");
            if (seconds == null || seconds.IsChecked != false) return 192;
            seconds.IsChecked = true;
            if (!file.Read().HideSeconds || clock.Children[2].Visibility != Visibility.Collapsed ||
                clock.ColumnDefinitions[2].Width.Value != 0 || clock.Children[1].Visibility != Visibility.Visible) return 193;
            seconds.IsChecked = false;
            if (file.Read().HideSeconds || clock.Children[2].Visibility != Visibility.Visible ||
                !clock.ColumnDefinitions[2].Width.IsStar) return 194;
            config.SelectedHolidays = selection;
            config.DisplayedOccurrenceKey = displayed;
            UpdateClock();
            return 0;
        }

        private void ApplySecondVisibility()
        {
            clock.Children[2].Visibility = config.HideSeconds ? Visibility.Collapsed : Visibility.Visible;
            clock.ColumnDefinitions[2].Width = config.HideSeconds ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        }
    }
}
