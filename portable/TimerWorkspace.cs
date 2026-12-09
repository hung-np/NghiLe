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
    public sealed class TimerPreset
    {
        public string Name { get; set; }
        public int Seconds { get; set; }

        internal static TimerPreset[] Normalize(TimerPreset[] presets)
        {
            var result = new List<TimerPreset>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var preset in presets ?? new TimerPreset[0])
            {
                if (preset == null || preset.Seconds < 1 || preset.Seconds > TimerSession.MaximumSeconds) continue;
                string name = TimerSession.CleanName(preset.Name);
                if (name.Length != 0 && names.Add(name))
                    result.Add(new TimerPreset { Name = name, Seconds = preset.Seconds });
            }
            return result.ToArray();
        }

        public override string ToString()
        {
            var duration = TimeSpan.FromSeconds(Seconds);
            return string.Format(CultureInfo.CurrentCulture, "{0} · {1:00}:{2:00}:{3:00}",
                Name, (int)duration.TotalHours, duration.Minutes, duration.Seconds);
        }
    }

    internal sealed class TimerPresetEditor : StackPanel
    {
        private readonly TextBox name;
        private readonly ComboBox picker;
        private readonly Button save;
        private readonly Func<TimeSpan?> readDuration;

        internal TimerPresetEditor(FrameworkElement theme, Func<TimerPreset[]> load, Action<TimerPreset[]> store,
            Func<TimeSpan?> readDuration, Action<TimerPreset> apply)
        {
            this.readDuration = readDuration;
            Margin = new Thickness(0, 10, 0, 0);
            Children.Add(PanelPage.SectionHeading("Mốc đã lưu", theme, 0));
            var row = new DockPanel();
            var delete = SmallButton(theme, "Xóa");
            delete.ToolTip = "Xóa mốc đã chọn";
            var use = SmallButton(theme, "Dùng");
            use.Name = "ApplyTimerPreset";
            use.ToolTip = "Áp dụng mốc đã chọn";
            DockPanel.SetDock(delete, Dock.Right);
            DockPanel.SetDock(use, Dock.Right);
            row.Children.Add(delete);
            row.Children.Add(use);
            picker = new ComboBox { MinHeight = 30, MaxDropDownHeight = 240, FontSize = 12 };
            AutomationProperties.SetName(picker, "Mốc đã lưu");
            row.Children.Add(picker);
            Children.Add(row);

            var empty = new TextBlock { Text = "Chưa có mốc đã lưu", FontSize = 12, Margin = new Thickness(0, 0, 0, 4) };
            empty.SetResourceReference(TextBlock.ForegroundProperty, "PanelInk");
            Children.Add(empty);
            var saveRow = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
            save = SmallButton(theme, "Lưu mốc");
            save.Name = "SaveTimerPreset";
            save.ToolTip = "Lưu thời lượng đang nhập vào mốc mới";
            DockPanel.SetDock(save, Dock.Right);
            saveRow.Children.Add(save);
            name = new TextBox
            {
                Style = (Style)theme.FindResource("SettingsTextInput"),
                MaxLength = TimerSession.MaxNameLength, MinHeight = 30, FontSize = 12
            };
            AutomationProperties.SetName(name, "Tên mốc");
            name.Name = "TimerPresetName";
            name.ToolTip = "Tên mốc";
            saveRow.Children.Add(name);
            Children.Add(new Label
            {
                Content = "Tên mốc", Target = name, Padding = new Thickness(0, 6, 0, 0),
                FontSize = 12, Foreground = (Brush)theme.FindResource("PanelInk")
            });
            Children.Add(saveRow);

            Action<string> reload = selectedName =>
            {
                var presets = load();
                picker.ItemsSource = presets;
                int selected = Array.FindIndex(presets, item => item.Name == selectedName);
                picker.SelectedIndex = selected >= 0 ? selected : presets.Length == 0 ? -1 : 0;
                row.Visibility = presets.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                empty.Visibility = presets.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            };
            picker.SelectionChanged += (s, e) => use.IsEnabled = delete.IsEnabled = picker.SelectedItem != null;
            use.Click += (s, e) => apply((TimerPreset)picker.SelectedItem);
            delete.Click += (s, e) =>
            {
                var selected = (TimerPreset)picker.SelectedItem;
                store(load().Where(preset => preset.Name != selected.Name).ToArray());
                reload(null);
            };
            save.Click += (s, e) =>
            {
                var duration = readDuration();
                string title = TimerSession.CleanName(name.Text);
                if (!duration.HasValue || title.Length == 0) return;
                var entry = new TimerPreset { Name = title, Seconds = (int)duration.Value.TotalSeconds };
                var presets = load().ToList();
                int index = presets.FindIndex(preset => string.Equals(preset.Name, title, StringComparison.OrdinalIgnoreCase));
                if (index < 0) presets.Add(entry);
                else presets[index] = entry;
                store(presets.ToArray());
                name.Clear();
                reload(title);
            };
            name.TextChanged += (s, e) => RefreshSave();
            name.KeyDown += (s, e) =>
            {
                if (e.Key != Key.Enter || !save.IsEnabled) return;
                save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                e.Handled = true;
            };
            reload(null);
            RefreshSave();
        }

        private static Button SmallButton(FrameworkElement theme, string label)
        {
            var button = TimerReadout.ActionButton(theme, label, 0);
            button.MinHeight = 30;
            button.FontSize = 12;
            button.Margin = new Thickness(4, 0, 0, 0);
            return button;
        }

        internal void RefreshSave()
        {
            save.IsEnabled = readDuration().HasValue && TimerSession.CleanName(name.Text).Length > 0;
        }
    }

    internal sealed class TimerWorkspacePage : StackPanel
    {
        private readonly FrameworkElement theme;
        private readonly IReadOnlyList<CountdownTimer> timers;
        private readonly Action<CountdownTimer> open;
        private readonly Func<CountdownTimer, TimerSettingsPage> edit;
        private readonly Dictionary<CountdownTimer, Button> choices = new Dictionary<CountdownTimer, Button>();
        private readonly StackPanel rows;
        private readonly ContentControl editor;
        private readonly Button remove;
        private CountdownTimer selected;
        private TimerSettingsPage timerEditor;

        internal TimerWorkspacePage(FrameworkElement theme, IReadOnlyList<CountdownTimer> timers,
            Action<CountdownTimer> open, Action add, Action<CountdownTimer> delete,
            Action<CountdownTimer> advanced, Func<CountdownTimer, TimerSettingsPage> edit)
        {
            this.theme = theme;
            this.timers = timers;
            this.open = open;
            this.edit = edit;
            MaxWidth = 680;
            var header = new DockPanel();
            var addButton = TimerReadout.ActionButton(theme, "+ Thêm bộ hẹn giờ", 0, true);
            addButton.Name = "AddTimer";
            addButton.FontSize = 13;
            addButton.Click += (s, e) => add();
            DockPanel.SetDock(addButton, Dock.Right);
            header.Children.Add(addButton);
            var advancedButton = TimerReadout.ActionButton(theme, "Nâng cao…", 0);
            advancedButton.Name = "OpenTimerAdvanced";
            advancedButton.FontSize = 13;
            advancedButton.Margin = new Thickness(0, 0, 6, 0);
            advancedButton.Click += (s, e) => advanced(selected);
            DockPanel.SetDock(advancedButton, Dock.Right);
            header.Children.Add(advancedButton);
            header.Children.Add(PanelPage.SectionHeading("Bộ hẹn giờ", theme, 8));
            Children.Add(header);

            rows = new StackPanel();
            var scroller = PanelPage.Scroll(rows);
            scroller.MaxHeight = 184;
            scroller.Margin = new Thickness(0, 7, 0, 8);
            Children.Add(scroller);
            editor = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
            Children.Add(editor);
            remove = TimerReadout.ActionButton(theme, "Xóa bộ hẹn giờ", 0);
            remove.FontSize = 12;
            remove.MinHeight = 30;
            remove.HorizontalAlignment = HorizontalAlignment.Right;
            remove.Margin = new Thickness(0, 8, 0, 0);
            remove.Click += (s, e) =>
            {
                if (selected == null) return;
                if ((selected.State == TimerState.Running || selected.State == TimerState.Paused) &&
                    MessageBox.Show(Window.GetWindow(this), "Xóa bộ hẹn giờ “" + selected.Profile.Name + "”?",
                        "Xóa bộ hẹn giờ", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes)
                    return;
                delete(selected);
            };
            Children.Add(remove);
        }

        internal void Select(CountdownTimer timer)
        {
            if (selected != timer)
            {
                selected = timer;
                editor.Content = BuildEditor(timer);
            }
            if (choices.Count != timers.Count)
            {
                choices.Clear();
                rows.Children.Clear();
                foreach (var item in timers) rows.Children.Add(BuildRow(item));
            }
            foreach (var entry in choices)
            {
                bool active = entry.Key == selected;
                entry.Value.SetResourceReference(Control.BackgroundProperty, active ? "PanelGold" : "PanelField");
                entry.Value.SetResourceReference(Control.ForegroundProperty, active ? "PanelOnGold" : "PanelInk");
                entry.Value.SetResourceReference(Control.BorderBrushProperty, active ? "PanelGold" : "PanelLine");
            }
            remove.IsEnabled = timers.Count > 1;
        }

        private FrameworkElement BuildRow(CountdownTimer timer)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var toggle = TimerReadout.ActionButton(theme, "", 36);
            toggle.MinHeight = 37;
            toggle.Margin = new Thickness(4, 0, 0, 0);
            toggle.Click += (s, e) =>
            {
                if (timer == selected) timerEditor.Toggle();
                else timer.Toggle();
            };
            DockPanel.SetDock(toggle, Dock.Right);
            row.Children.Add(toggle);
            var name = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, FontSize = 13 };
            var status = new TextBlock { FontSize = 12, TextAlignment = TextAlignment.Right,
                Margin = new Thickness(10, 0, 0, 0), FontFamily = Widget.CounterFont };
            var text = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(status, Dock.Right);
            text.Children.Add(status);
            text.Children.Add(name);
            var choose = TimerReadout.ActionButton(theme, "", 0);
            choices.Add(timer, choose);
            choose.MinHeight = 37;
            choose.Content = text;
            choose.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            choose.Click += (s, e) => open(timer);
            row.Children.Add(choose);

            Action refresh = () =>
            {
                name.Text = timer.Label;
                if (timer.State == TimerState.Paused)
                    status.Text = "Tạm dừng · " + timer.DisplayTime;
                else if (timer.State == TimerState.Finished)
                    status.Text = "Hết giờ · " + timer.DisplayTime;
                else status.Text = timer.DisplayTime;
                toggle.Content = timer.State == TimerState.Running ? "Ⅱ" : timer.State == TimerState.Finished ? "↻" : "▶";
                toggle.IsEnabled = timer.CanToggle;
                toggle.ToolTip = timer.PrimaryAction;
                AutomationProperties.SetName(toggle, timer.PrimaryAction + " " + timer.Profile.Name);
                AutomationProperties.SetName(choose, "Chọn " + timer.Label);
                choose.ToolTip = timer.Label;
            };
            refresh();
            row.Loaded += (s, e) => { timer.Changed += refresh; refresh(); };
            row.Unloaded += (s, e) => timer.Changed -= refresh;
            return row;
        }

        private FrameworkElement BuildEditor(CountdownTimer timer)
        {
            var content = new StackPanel();
            var nameRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            content.Children.Add(nameRow);
            var save = TimerReadout.ActionButton(theme, "Lưu tên", 0);
            save.MinHeight = 32;
            save.FontSize = 12;
            save.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(save, Dock.Right);
            nameRow.Children.Add(save);
            string savedName = timer.Profile.Name;
            var input = new TextBox { Text = savedName, MinHeight = 32, FontSize = 14,
                MaxLength = TimerSession.MaxNameLength, Style = (Style)theme.FindResource("SettingsTextInput") };
            AutomationProperties.SetName(input, "Tên bộ hẹn giờ");
            var label = new Label { Content = "Tên bộ đếm", Target = input, VerticalAlignment = VerticalAlignment.Center,
                Foreground = (Brush)theme.FindResource("PanelInk"), Padding = new Thickness(0, 0, 8, 0) };
            DockPanel.SetDock(label, Dock.Left);
            nameRow.Children.Add(label);
            nameRow.Children.Add(input);
            Action refresh = () =>
            {
                if (savedName != timer.Profile.Name)
                {
                    savedName = timer.Profile.Name;
                    input.Text = savedName;
                }
                string next = TimerSession.CleanName(input.Text);
                save.IsEnabled = next.Length > 0 && next != savedName;
            };
            input.TextChanged += (s, e) => refresh();
            save.Click += (s, e) => timer.SetName(input.Text);
            input.KeyDown += (s, e) =>
            {
                if (e.Key != Key.Enter || !save.IsEnabled) return;
                timer.SetName(input.Text);
                e.Handled = true;
            };
            refresh();
            nameRow.Loaded += (s, e) => { timer.SessionChanged += refresh; refresh(); };
            nameRow.Unloaded += (s, e) => timer.SessionChanged -= refresh;
            timerEditor = edit(timer);
            content.Children.Add(timerEditor);
            return content;
        }
    }
}
