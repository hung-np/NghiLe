using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace NghiLe
{
    internal sealed partial class TimerAdvancedWindow : Window
    {
        private CountdownTimer timer;
        private readonly PersonalDate initialPersonal;
        private readonly TimerAlert initialAlert;
        private readonly Settings settings;
        private readonly Action<CountdownTimer, TimerSchedule> saveSchedule;
        private readonly Func<TimerShortcut, bool> saveShortcut;
        private readonly Action<TimerAlert, bool> updateAlert;
        private readonly Action<TimerSound> playSound;
        private readonly Func<bool> hotkeyRegistered;
        private readonly Func<TimerSession, CountdownTimer> create;
        private readonly Func<TimerSchedule, PersonalDate> personalDateFor;
        private readonly TabControl tabs;

        internal TimerAdvancedWindow(Window owner, ResourceDictionary theme, CountdownTimer timer,
            PersonalDate personal, TimerAlert alert, Settings settings, Action<CountdownTimer, TimerSchedule> saveSchedule,
            Func<TimerShortcut, bool> saveShortcut, Action<TimerAlert, bool> updateAlert, Action<TimerSound> playSound,
            Func<bool> hotkeyRegistered, Func<TimerSession, CountdownTimer> create, Func<TimerSchedule, PersonalDate> personalDateFor)
        {
            this.timer = timer;
            initialPersonal = personal;
            initialAlert = alert;
            this.settings = settings;
            this.saveSchedule = saveSchedule;
            this.saveShortcut = saveShortcut;
            this.updateAlert = updateAlert;
            this.playSound = playSound;
            this.hotkeyRegistered = hotkeyRegistered;
            this.create = create;
            this.personalDateFor = personalDateFor;
            Owner = owner;
            Title = "Hẹn giờ nâng cao · " + (timer == null ? personal.Name : timer.Profile.Name);
            Width = Math.Min(705, SystemParameters.WorkArea.Width);
            Height = Math.Min(610, SystemParameters.WorkArea.Height);
            MinWidth = Math.Min(480, Width);
            MinHeight = Math.Min(350, Height);
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FontFamily = new FontFamily("Segoe UI");
            FontSize = 14;
            UseLayoutRounding = true;
            Resources.MergedDictionaries.Add(theme);
            SetResourceReference(BackgroundProperty, "PanelCanvas");
            SetResourceReference(ForegroundProperty, "PanelInk");

            var shell = new DockPanel();
            var headerText = new StackPanel();
            var heading = new TextBlock { Text = "Hẹn giờ nâng cao", FontFamily = Widget.DisplayFont, FontSize = 24 };
            AutomationProperties.SetHeadingLevel(heading, AutomationHeadingLevel.Level1);
            headerText.Children.Add(heading);
            var target = new TextBlock { Text = timer == null ? personal.Name : timer.Profile.Name, FontSize = 13,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) };
            target.SetResourceReference(TextBlock.ForegroundProperty, "PanelMuted");
            headerText.Children.Add(target);
            var header = new Border { Child = headerText, Padding = new Thickness(13, 9, 13, 9),
                Margin = new Thickness(22, 15, 22, 12), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1) };
            header.SetResourceReference(Border.BackgroundProperty, "PanelCalendar");
            header.SetResourceReference(Border.BorderBrushProperty, "PanelDivider");
            DockPanel.SetDock(header, Dock.Top);
            shell.Children.Add(header);
            var close = Button("Đóng", () => Close());
            close.IsCancel = true;
            close.HorizontalAlignment = HorizontalAlignment.Right;
            close.Margin = new Thickness(22, 0, 22, 12);
            DockPanel.SetDock(close, Dock.Bottom);
            shell.Children.Add(close);
            tabs = new TabControl { Style = (Style)FindResource("SettingsTabs") };
            foreach (var title in new[] { "Chuỗi", "Lịch chạy", "Cảnh báo", "Phím tắt", "Nhật ký" })
                tabs.Items.Add(new TabItem { Header = title, Style = (Style)FindResource("SettingsTab") });
            SetAvailableTabs();
            tabs.SelectionChanged += (s, e) =>
            {
                if (e.OriginalSource == tabs) LoadTab();
            };
            shell.Children.Add(tabs);
            Content = shell;
        }

        private void SetAvailableTabs()
        {
            ((TabItem)tabs.Items[0]).IsEnabled = timer != null;
            ((TabItem)tabs.Items[2]).IsEnabled = timer != null;
        }

        internal void OpenTab(int index)
        {
            tabs.SelectedIndex = index;
            LoadTab();
        }

        private void LoadTab()
        {
            var tab = tabs.SelectedItem as TabItem;
            if (tab == null || tab.Content != null || !tab.IsEnabled) return;
            StackPanel content;
            switch (tabs.SelectedIndex)
            {
                case 0: content = BuildChain(); break;
                case 1: content = BuildSchedule(); break;
                case 2: content = BuildAlerts(); break;
                case 3: content = BuildShortcut(); break;
                default: content = BuildHistory(); break;
            }
            tab.Content = PanelPage.Scroll(content);
        }

        private StackPanel Body()
        {
            return new StackPanel { Margin = new Thickness(0, 10, 9, 0) };
        }

        private Button Button(string text, Action action, bool primary = false)
        {
            var button = TimerReadout.ActionButton(this, text, 0, primary);
            button.MinHeight = 32;
            button.FontSize = 13;
            button.Click += (s, e) => action();
            return button;
        }

        private static WrapPanel Actions(params Button[] buttons)
        {
            var row = new WrapPanel { Margin = new Thickness(0, 9, 0, 0) };
            foreach (var button in buttons)
            {
                button.Margin = new Thickness(0, 0, 7, 5);
                row.Children.Add(button);
            }
            return row;
        }

        private TextBox Input(string value, int max = 0)
        {
            return new TextBox { Text = value, MaxLength = max,
                Style = (Style)FindResource("SettingsTextInput") };
        }

        private static ComboBox Picker(System.Collections.IEnumerable items, int selected)
        {
            return new ComboBox { ItemsSource = items,
                SelectedIndex = selected, FontSize = 14, MinHeight = 32, MaxDropDownHeight = 240 };
        }

        private static StackPanel Field(string title, Control field)
        {
            var label = new Label { Content = title, Target = field, Padding = new Thickness(0, 0, 0, 4), FontSize = 13 };
            label.SetResourceReference(ForegroundProperty, "PanelInk");
            var stack = new StackPanel { Margin = new Thickness(0, 6, 0, 3) };
            AutomationProperties.SetLabeledBy(field, label);
            stack.Children.Add(label);
            stack.Children.Add(field);
            return stack;
        }

        private static TextBlock Note(string value = "")
        {
            var text = new TextBlock { Text = value, TextWrapping = TextWrapping.Wrap, FontSize = 13,
                Margin = new Thickness(0, 7, 0, 4) };
            text.SetResourceReference(TextBlock.ForegroundProperty, "PanelInk");
            return text;
        }

        private static TextBlock Status()
        {
            var text = Note();
            AutomationProperties.SetLiveSetting(text, AutomationLiveSetting.Polite);
            return text;
        }

        private static CheckBox Check(string label, bool value)
        {
            var box = new CheckBox { Content = label, IsChecked = value, Margin = new Thickness(0, 5, 12, 5) };
            box.SetResourceReference(ForegroundProperty, "PanelInk");
            return box;
        }

        private static string DurationText(long seconds)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}",
                seconds / 3600, seconds / 60 % 60, seconds % 60);
        }

        private static bool ReadStageDuration(string text, out int duration)
        {
            duration = 0;
            var parts = text.Trim().Split(':');
            int hours, minutes, seconds;
            if (parts.Length == 1)
            {
                if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out minutes) ||
                    minutes > TimerSession.MaximumSeconds / 60) return false;
                duration = minutes * 60;
                return duration > 0;
            }
            if (parts.Length != 3 ||
                !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out hours) || hours > 999 ||
                !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out minutes) || minutes > 59 ||
                !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out seconds) || seconds > 59)
                return false;
            duration = (hours * 60 + minutes) * 60 + seconds;
            return duration > 0;
        }

        private StackPanel BuildChain()
        {
            var body = Body();
            var stages = timer.Profile.Stages.ToList();
            var enabled = Check("Dùng chuỗi cho bộ hẹn giờ này", timer.HasChain);
            body.Children.Add(enabled);
            body.Children.Add(Note("Kéo thả các chặng hoặc dùng Lên và Xuống để đổi thứ tự."));
            var list = new ListBox { MinHeight = 105, MaxHeight = 175, AllowDrop = true };
            AutomationProperties.SetName(list, "Các chặng hẹn giờ");
            body.Children.Add(list);
            var name = Input("", TimerSession.MaxNameLength);
            var length = Input("5", 9);
            var autoNext = Check("Tự bắt đầu chặng kế tiếp", true);
            var track = Check("Ghi vào nhật ký tập trung", false);
            var message = Status();

            Action<int> redraw = index =>
            {
                list.ItemsSource = stages.Select(stage => stage.Name + "   ·   " + DurationText(stage.Seconds)).ToArray();
                list.SelectedIndex = Math.Max(-1, Math.Min(index, stages.Count - 1));
            };
            list.SelectionChanged += (s, e) =>
            {
                if (list.SelectedIndex < 0) return;
                var stage = stages[list.SelectedIndex];
                name.Text = stage.Name;
                length.Text = DurationText(stage.Seconds);
                autoNext.IsChecked = stage.AutoNext;
                track.IsChecked = stage.TrackFocus;
            };
            Action<int, int> move = (from, to) =>
            {
                if (from < 0 || to < 0 || to >= stages.Count || from == to) return;
                var stage = stages[from];
                stages.RemoveAt(from);
                stages.Insert(to, stage);
                redraw(to);
            };
            EnableStageReordering(list, stages, move);

            Func<TimerStage> readStage = () =>
            {
                int seconds;
                string title = TimerSession.CleanName(name.Text);
                if (title.Length == 0 || !ReadStageDuration(length.Text, out seconds))
                {
                    message.Text = "Nhập tên và thời lượng lớn hơn 0. Dùng số phút hoặc HH:mm:ss.";
                    return null;
                }
                message.Text = "";
                return new TimerStage { Name = title, Seconds = seconds,
                    AutoNext = autoNext.IsChecked == true, TrackFocus = track.IsChecked == true };
            };
            body.Children.Add(Actions(
                Button("Lên", () => move(list.SelectedIndex, list.SelectedIndex - 1)),
                Button("Xuống", () => move(list.SelectedIndex, list.SelectedIndex + 1)),
                Button("Xóa chặng", () =>
                {
                    int index = list.SelectedIndex;
                    if (index < 0) return;
                    stages.RemoveAt(index);
                    redraw(index);
                })));
            body.Children.Add(Field("Tên chặng", name));
            body.Children.Add(Field("Thời lượng (phút hoặc HH:mm:ss)", length));
            body.Children.Add(autoNext);
            body.Children.Add(track);
            body.Children.Add(Actions(
                Button("Thêm chặng", () =>
                {
                    var stage = readStage();
                    if (stage == null) return;
                    stages.Add(stage);
                    enabled.IsChecked = true;
                    redraw(stages.Count - 1);
                }),
                Button("Cập nhật chặng", () =>
                {
                    int index = list.SelectedIndex;
                    if (index < 0) return;
                    var stage = readStage();
                    if (stage == null) return;
                    stages[index] = stage;
                    redraw(index);
                }),
                Button("Lưu chuỗi", () =>
                {
                    if (!timer.CanStartNew || timer.IsCalendarCountdown)
                    {
                        message.Text = "Đặt lại bộ hẹn giờ trước khi thay đổi chuỗi đang chạy.";
                        return;
                    }
                    if (enabled.IsChecked == true && stages.Count == 0)
                    {
                        message.Text = "Thêm ít nhất một chặng.";
                        return;
                    }
                    timer.ConfigureChain(enabled.IsChecked == true, stages.ToArray());
                    message.Text = "Đã lưu chuỗi.";
                }, true)));
            body.Children.Add(message);
            redraw(stages.Count == 0 ? -1 : 0);
            return body;
        }

        private static void EnableStageReordering(ListBox list, List<TimerStage> stages, Action<int, int> move)
        {
            Point origin = new Point();
            TimerStage source = null;
            list.PreviewMouseLeftButtonDown += (s, e) =>
            {
                source = null;
                var row = ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject);
                if (row == null) return;
                int index = list.ItemContainerGenerator.IndexFromContainer(row);
                if (index < 0 || index >= stages.Count) return;
                source = stages[index];
                origin = e.GetPosition(list);
            };
            list.PreviewMouseMove += (s, e) =>
            {
                if (source == null || e.LeftButton != MouseButtonState.Pressed) return;
                var offset = e.GetPosition(list) - origin;
                if (Math.Abs(offset.X) < SystemParameters.MinimumHorizontalDragDistance &&
                    Math.Abs(offset.Y) < SystemParameters.MinimumVerticalDragDistance) return;
                var item = source;
                source = null;
                DragDrop.DoDragDrop(list, new DataObject(typeof(TimerStage), item), DragDropEffects.Move);
            };
            list.DragOver += (s, e) =>
            {
                e.Effects = e.Data.GetDataPresent(typeof(TimerStage)) ? DragDropEffects.Move : DragDropEffects.None;
                e.Handled = true;
            };
            list.Drop += (s, e) =>
            {
                var stage = e.Data.GetData(typeof(TimerStage)) as TimerStage;
                if (stage == null) return;
                var row = ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject);
                int end = row == null ? stages.Count - 1 : list.ItemContainerGenerator.IndexFromContainer(row);
                move(stages.IndexOf(stage), end);
                e.Handled = true;
            };
        }
    }
}
