using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;

namespace NghiLe
{
    internal sealed class PersonalDatesPage : StackPanel
    {
        private readonly Settings settings;
        private readonly Func<PersonalDate[], bool> save;
        private readonly Action<PersonalDate> openTimer;
        private readonly ComboBox type;
        private readonly ComboBox calendar;
        private readonly ComboBox lunarMonth;
        private readonly ComboBox shortMonth;
        private readonly StackPanel lunarOptions;
        private readonly TextBlock dateHint;
        private readonly ComboBox day;
        private readonly ComboBox month;
        private readonly TextBox name;
        private readonly TextBox time;
        private readonly HolidayScene preview;
        private readonly Border previewFrame;
        private readonly TextBlock heading;
        private readonly TextBlock status;
        private readonly StackPanel list = new StackPanel();
        private readonly StackPanel actions;
        private readonly StackPanel confirmation;
        private readonly Button submit;
        private readonly Button cancelEdit;
        private readonly Button delete;
        private readonly Button confirmDelete;
        private Guid? editingId;

        internal PersonalDatesPage(Settings settings, ResourceDictionary theme, Func<PersonalDate[], bool> save,
            Action<PersonalDate> openTimer)
        {
            this.settings = settings;
            this.save = save;
            this.openTimer = openTimer;
            Resources.MergedDictionaries.Add(theme);

            var title = PanelPage.SectionHeading("Thêm ngày cá nhân", this, 0);
            heading = (TextBlock)title.Children[0];
            Children.Add(title);

            type = Picker("PersonalDateType", PersonalDate.BirthdayName, PersonalDate.SpecialDayName);
            name = new TextBox
            {
                Name = "PersonalDateName", MaxLength = PersonalDate.MaxNameLength,
                Style = (Style)FindResource("SettingsTextInput")
            };
            time = new TextBox { Name = "PersonalDateTime", MaxLength = 5,
                Style = (Style)FindResource("SettingsTextInput") };
            calendar = Picker("PersonalDateCalendar", "Dương lịch", "Âm lịch Việt Nam");
            lunarMonth = Picker("PersonalDateLunarMonth", "Tháng thường", "Chỉ tháng nhuận", "Tháng thường và tháng nhuận");
            shortMonth = Picker("PersonalDateShortMonth", "Dùng ngày cuối tháng (29)", "Chờ tháng có ngày 30");
            day = Picker("PersonalDateDay", DateChoices("Chọn ngày", 31));
            month = Picker("PersonalDateMonth", DateChoices("Chọn tháng", 12));

            var fields = new StackPanel();
            fields.Children.Add(Field("Loại ngày", type));
            fields.Children.Add(Field("Lịch", calendar));
            fields.Children.Add(Field("Tên hiển thị (không bắt buộc)", name));
            var dateFields = new Grid();
            dateFields.ColumnDefinitions.Add(new ColumnDefinition());
            dateFields.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            dateFields.ColumnDefinitions.Add(new ColumnDefinition());
            dateFields.Children.Add(Field("Ngày", day));
            var monthField = Field("Tháng", month);
            Grid.SetColumn(monthField, 2);
            dateFields.Children.Add(monthField);
            fields.Children.Add(dateFields);
            fields.Children.Add(Field("Giờ sự kiện (HH:mm, giờ Việt Nam)", time));

            lunarOptions = new StackPanel();
            lunarOptions.Children.Add(Field("Lặp theo tháng âm", lunarMonth));
            lunarOptions.Children.Add(Field("Khi tháng chỉ có 29 ngày", shortMonth));
            fields.Children.Add(lunarOptions);
            dateHint = Copy("", 12);
            dateHint.Margin = new Thickness(0, 7, 0, 0);
            fields.Children.Add(dateHint);
            SelectionChangedEventHandler updateDateHint = (s, e) => UpdateDateHint();
            calendar.SelectionChanged += updateDateHint;
            lunarMonth.SelectionChanged += updateDateHint;
            shortMonth.SelectionChanged += updateDateHint;
            day.SelectionChanged += updateDateHint;
            month.SelectionChanged += updateDateHint;

            preview = new HolidayScene(true) { Name = "PersonalDatePreview", Height = 91, ClipToBounds = true };
            previewFrame = new Border
            {
                Child = preview, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1),
                BorderBrush = BrushFor("PanelLine")
            };
            var previewPanel = new StackPanel();
            var previewLabel = Copy("Xem trước trên widget", 12);
            previewLabel.FontWeight = FontWeights.SemiBold;
            previewLabel.Margin = new Thickness(0, 0, 0, 8);
            previewPanel.Children.Add(previewLabel);
            previewPanel.Children.Add(previewFrame);
            var previewCard = new Border { Child = previewPanel, Width = 182, VerticalAlignment = VerticalAlignment.Top,
                CornerRadius = new CornerRadius(10), Padding = new Thickness(9), Margin = new Thickness(18, 0, 0, 0),
                BorderThickness = new Thickness(1), BorderBrush = BrushFor("PanelDivider"), Background = BrushFor("PanelInset") };
            var fieldsAndPreview = new DockPanel();
            DockPanel.SetDock(previewCard, Dock.Right);
            fieldsAndPreview.Children.Add(previewCard);
            fieldsAndPreview.Children.Add(fields);
            fieldsAndPreview.SizeChanged += (s, e) =>
            {
                bool narrow = e.NewSize.Width < 520;
                previewCard.Width = narrow ? 144 : 182;
                previewCard.Margin = new Thickness(narrow ? 12 : 18, 0, 0, 0);
            };
            Children.Add(new Border { Child = fieldsAndPreview, CornerRadius = new CornerRadius(12), Padding = new Thickness(13),
                Background = BrushFor("PanelRail"), BorderBrush = BrushFor("PanelDivider"), BorderThickness = new Thickness(1) });

            submit = Action("Thêm ngày", "SavePersonalDate", true);
            submit.Click += (s, e) => SaveEntry();
            cancelEdit = Action("Hủy sửa", "CancelPersonalDate");
            cancelEdit.Click += (s, e) => ResetEditor(true);
            delete = Action("Xóa ngày", "DeletePersonalDate");
            delete.Click += (s, e) =>
            {
                SetConfirmation(true);
                Announce("Xóa “" + CurrentEntry().Name + "” khỏi danh sách?");
                confirmDelete.Focus();
            };
            actions = ActionRow(submit, cancelEdit, delete);
            Children.Add(actions);

            confirmDelete = Action("Xác nhận xóa", "ConfirmDeletePersonalDate", true);
            confirmDelete.Click += (s, e) => DeleteEntry();
            var keep = Action("Giữ lại", "KeepPersonalDate");
            keep.Click += (s, e) =>
            {
                SetConfirmation(false);
                Announce("");
                delete.Focus();
            };
            confirmation = ActionRow(keep, confirmDelete);
            Children.Add(confirmation);

            status = Copy("", 13);
            status.Name = "PersonalDateStatus";
            status.MinHeight = 22;
            status.Margin = new Thickness(0, 4, 0, 0);
            AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
            Children.Add(status);

            Children.Add(PanelPage.SectionHeading("Ngày của bạn", this, 12));
            var listHint = Copy("Widget đếm đến dịp được theo dõi gần nhất.", 12);
            listHint.Margin = new Thickness(0, 2, 0, 8);
            Children.Add(listHint);
            Children.Add(list);

            type.SelectionChanged += (s, e) => UpdatePreview();
            preview.IsVisibleChanged += (s, e) =>
            {
                if (!preview.IsVisible)
                {
                    preview.SetMotion(false);
                    return;
                }
                preview.SetMotionVersion(settings.MotionV2);
                preview.SetMotion(settings.Motion);
            };
            ResetEditor(false);
            RenderList();
        }

        private static string[] DateChoices(string label, int count)
        {
            return new[] { label }.Concat(Enumerable.Range(1, count)
                .Select(value => value.ToString("00", CultureInfo.InvariantCulture))).ToArray();
        }

        private static ComboBox Picker(string controlName, params string[] items)
        {
            return new ComboBox { Name = controlName, ItemsSource = items, FontSize = 14, MinHeight = 32, MaxDropDownHeight = 220 };
        }

        private Brush BrushFor(string key) { return (Brush)FindResource(key); }

        private TextBlock Copy(string text, double size)
        {
            return new TextBlock { Text = text, FontSize = size, Foreground = BrushFor("PanelMuted"), TextWrapping = TextWrapping.Wrap };
        }

        private StackPanel Field(string caption, Control input)
        {
            var label = new Label
            {
                Content = caption, Target = input, Foreground = BrushFor("PanelInk"), FontSize = 13,
                Padding = new Thickness(0, 0, 0, 4)
            };
            AutomationProperties.SetLabeledBy(input, label);
            var field = new StackPanel { Margin = new Thickness(0, 0, 0, 8) };
            field.Children.Add(label);
            field.Children.Add(input);
            return field;
        }

        private Button Action(string title, string controlName, bool primary = false)
        {
            return new Button
            {
                Content = title, Name = controlName, FontSize = 13, MinHeight = 32,
                Style = primary ? (Style)FindResource("PanelPrimary") : (Style)FindResource(typeof(Button))
            };
        }

        private static StackPanel ActionRow(params Button[] buttons)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 13, 0, 0) };
            foreach (var button in buttons)
            {
                button.Margin = new Thickness(0, 0, 8, 0);
                row.Children.Add(button);
            }
            return row;
        }

        private void UpdateDateHint()
        {
            bool lunar = calendar.SelectedIndex == 1;
            lunarOptions.Visibility = lunar ? Visibility.Visible : Visibility.Collapsed;
            shortMonth.IsEnabled = day.SelectedIndex == 30;
            if (!PersonalDate.IsValidDay(month.SelectedIndex, day.SelectedIndex, lunar))
            {
                dateHint.Text = lunar ? "Âm lịch Việt Nam · Dữ liệu 2026–2036" : "Dương lịch · Lặp lại hằng năm";
                return;
            }
            var entry = new PersonalDate { Day = day.SelectedIndex, Month = month.SelectedIndex,
                IsLunar = lunar, LunarMonthMode = (LunarMonthMode)Math.Max(0, lunarMonth.SelectedIndex),
                SkipShortLunarMonth = shortMonth.SelectedIndex == 1 };
            var next = HolidayCountdown.NextPersonalDate(entry, DateTimeOffset.Now.ToOffset(HolidayCountdown.VietnamOffset));
            dateHint.Text = next.HasValue ? "Lần tới: " + next.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) +
                " dương lịch" + (lunar ? " · Dữ liệu 2026–2036" : "") :
                "Không còn ngày phù hợp trong dữ liệu âm lịch 2026–2036.";
        }

        private void UpdatePreview()
        {
            var theme = type.SelectedIndex == 0 ? HolidayTheme.Birthday : HolidayTheme.PersonalDay;
            previewFrame.Background = Widget.HolidayGlassPaint(theme);
            preview.ShowTheme(theme, false);
        }

        private void SetConfirmation(bool visible)
        {
            confirmation.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            actions.Visibility = visible ? Visibility.Collapsed : Visibility.Visible;
            type.IsEnabled = name.IsEnabled = time.IsEnabled = day.IsEnabled = month.IsEnabled = !visible;
            calendar.IsEnabled = lunarMonth.IsEnabled = !visible;
            shortMonth.IsEnabled = !visible && day.SelectedIndex == 30;
            list.IsEnabled = !visible;
            list.Opacity = visible ? .55 : 1;
        }

        private void Announce(string message, bool error = false)
        {
            status.Text = message;
            status.Foreground = BrushFor(error ? "PanelError" : "PanelMuted");
            var peer = UIElementAutomationPeer.FromElement(status);
            if (peer != null) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        private PersonalDate CurrentEntry()
        {
            return settings.PersonalDates.FirstOrDefault(date => date.Id == editingId);
        }

        private void ResetEditor(bool focus)
        {
            editingId = null;
            heading.Text = "Thêm ngày cá nhân";
            type.SelectedIndex = 0;
            name.Clear();
            time.Clear();
            calendar.SelectedIndex = lunarMonth.SelectedIndex = shortMonth.SelectedIndex = 0;
            day.SelectedIndex = month.SelectedIndex = 0;
            submit.Content = "Thêm ngày";
            cancelEdit.Visibility = delete.Visibility = Visibility.Collapsed;
            SetConfirmation(false);
            Announce("");
            if (focus) FocusName();
        }

        private void EditEntry(PersonalDate entry)
        {
            editingId = entry.Id;
            heading.Text = "Sửa ngày cá nhân";
            type.SelectedIndex = entry.Birthday ? 0 : 1;
            name.Text = entry.Name;
            time.Text = entry.TimeMinutes.HasValue ? TimerSchedule.FormatTime(entry.TimeMinutes.Value) : "";
            calendar.SelectedIndex = entry.IsLunar ? 1 : 0;
            lunarMonth.SelectedIndex = (int)entry.LunarMonthMode;
            shortMonth.SelectedIndex = entry.SkipShortLunarMonth ? 1 : 0;
            day.SelectedIndex = entry.Day;
            month.SelectedIndex = entry.Month;
            submit.Content = "Lưu thay đổi";
            cancelEdit.Visibility = delete.Visibility = Visibility.Visible;
            SetConfirmation(false);
            Announce("");
            FocusName();
        }

        private void FocusName()
        {
            heading.BringIntoView();
            name.Focus();
        }

        private bool TrySave(PersonalDate[] dates)
        {
            if (save(dates)) return true;
            Announce("Không lưu được ngày cá nhân. Hãy thử lại.", true);
            return false;
        }

        private void SaveEntry()
        {
            if (month.SelectedIndex <= 0 || !PersonalDate.IsValidDay(month.SelectedIndex, day.SelectedIndex, calendar.SelectedIndex == 1))
            {
                bool missing = day.SelectedIndex <= 0 || month.SelectedIndex <= 0;
                Announce(missing ? "Chọn ngày và tháng." : "Ngày này không có trong tháng đã chọn. Hãy chọn lại ngày.", true);
                (day.SelectedIndex > 0 && month.SelectedIndex <= 0 ? month : day).Focus();
                return;
            }

            int minutes;
            int? eventTime = null;
            if (time.Text.Trim().Length > 0)
            {
                if (!TimerSchedule.TryTime(time.Text, out minutes))
                {
                    Announce("Nhập giờ hợp lệ, ví dụ 08:30, hoặc để trống.", true);
                    time.Focus();
                    return;
                }
                eventTime = minutes;
            }
            var original = CurrentEntry();
            bool birthday = type.SelectedIndex == 0;
            string title = name.Text.Trim();
            var entry = new PersonalDate
            {
                Id = original == null ? Guid.NewGuid() : original.Id,
                Name = title.Length > 0 ? title : birthday ? PersonalDate.BirthdayName : PersonalDate.SpecialDayName,
                Day = day.SelectedIndex,
                Month = month.SelectedIndex,
                IsLunar = calendar.SelectedIndex == 1,
                LunarMonthMode = (LunarMonthMode)Math.Max(0, lunarMonth.SelectedIndex),
                SkipShortLunarMonth = shortMonth.SelectedIndex == 1,
                Birthday = birthday,
                TimeMinutes = eventTime,
                Enabled = original == null || original.Enabled
            };
            var dates = original == null ? settings.PersonalDates.Concat(new[] { entry }).ToArray() :
                settings.PersonalDates.Select(date => date.Id == entry.Id ? entry : date).ToArray();
            if (!TrySave(dates)) return;
            Finish(original == null ? "Đã thêm “" + entry.Name + "”." : "Đã lưu thay đổi.");
        }

        private void DeleteEntry()
        {
            var dates = settings.PersonalDates.Where(date => date.Id != editingId).ToArray();
            if (TrySave(dates)) Finish("Đã xóa ngày.");
        }

        private void Finish(string message)
        {
            ResetEditor(true);
            RenderList();
            Announce(message);
        }

        private void RenderList()
        {
            list.Children.Clear();
            if (settings.PersonalDates.Length == 0)
                list.Children.Add(Copy("Bạn chưa thêm ngày nào.", 14));
            foreach (var entry in settings.PersonalDates)
            {
                string stamp = string.Format(CultureInfo.InvariantCulture, "{0:00}/{1:00}", entry.Day, entry.Month);
                var edit = Action("Sửa", "EditPersonalDate");
                edit.Margin = new Thickness(8, 0, 0, 0);
                edit.VerticalAlignment = VerticalAlignment.Center;
                AutomationProperties.SetName(edit, "Sửa " + entry.Name + ", " + stamp);
                edit.Click += (s, e) => EditEntry(settings.PersonalDates.First(date => date.Id == entry.Id));
                var timer = Action("Hẹn giờ", "OpenPersonalTimer");
                timer.Margin = new Thickness(8, 0, 0, 0);
                timer.VerticalAlignment = VerticalAlignment.Center;
                AutomationProperties.SetName(timer, "Hẹn giờ cho " + entry.Name);
                timer.Click += (s, e) => openTimer(entry);
                var rowContent = new DockPanel();
                if (entry.IsLunar) stamp += entry.LunarMonthMode == LunarMonthMode.LeapOnly ? " ÂL nhuận" :
                    entry.LunarMonthMode == LunarMonthMode.Both ? " ÂL cả hai" : " ÂL";
                if (entry.TimeMinutes.HasValue) stamp += " · " + TimerSchedule.FormatTime(entry.TimeMinutes.Value);
                var dateLabel = Copy(stamp, 13);
                dateLabel.MinWidth = 47;
                dateLabel.Margin = new Thickness(8, 0, 0, 0);
                dateLabel.ToolTip = entry.IsLunar && entry.Day == 30 ?
                    (entry.SkipShortLunarMonth ? "Chờ tháng có ngày 30" : "Dùng ngày 29 khi tháng thiếu") : null;
                DockPanel.SetDock(dateLabel, Dock.Right);
                rowContent.Children.Add(dateLabel);
                var title = Copy(entry.Name, 15);
                title.Foreground = BrushFor("PanelInk");
                title.FontWeight = FontWeights.SemiBold;
                title.TextWrapping = TextWrapping.NoWrap;
                title.TextTrimming = TextTrimming.CharacterEllipsis;
                title.ToolTip = entry.Name;
                rowContent.Children.Add(title);
                var toggle = new CheckBox
                {
                    Name = "TrackPersonalDate", Content = rowContent, IsChecked = entry.Enabled,
                    Style = (Style)FindResource("HolidayRow")
                };
                AutomationProperties.SetName(toggle, "Theo dõi " + entry.Name + ", " + stamp);
                toggle.Click += (s, e) =>
                {
                    bool enabled = toggle.IsChecked == true;
                    var dates = settings.PersonalDates.Select(date => date.Id == entry.Id ? date.WithEnabled(enabled) : date).ToArray();
                    if (!TrySave(dates)) toggle.IsChecked = !enabled;
                    else Announce(enabled ? "Đang theo dõi “" + entry.Name + "”." : "Đã ngừng theo dõi “" + entry.Name + "”.");
                };
                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 3) };
                DockPanel.SetDock(edit, Dock.Right);
                row.Children.Add(edit);
                DockPanel.SetDock(timer, Dock.Right);
                row.Children.Add(timer);
                row.Children.Add(toggle);
                list.Children.Add(row);
            }
        }
    }
}
