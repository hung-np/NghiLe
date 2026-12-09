using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Microsoft.Win32;

namespace NghiLe
{
    internal sealed partial class TimerAdvancedWindow
    {
        private StackPanel BuildSchedule()
        {
            var body = Body();
            var original = timer == null ? null : timer.Profile.Schedule;
            var type = Picker(new[] { "Chạy một lần", "Lặp theo ngày trong tuần", "Nhắc trước ngày cá nhân",
                "Đếm đến giờ sự kiện cá nhân" }, initialPersonal != null && original == null ? 2 :
                original == null ? 0 : (int)original.Kind);
            var date = new DatePicker
            {
                MinHeight = 32, SelectedDate = original != null && original.DateTicks != 0
                    ? new DateTime(original.DateTicks).Date : DateTime.Today
            };
            var time = Input(TimerSchedule.FormatTime(original == null ? 8 * 60 + 30 : original.TimeMinutes), 5);
            var lead = Input((original == null ? 30 : original.LeadMinutes).ToString(CultureInfo.InvariantCulture), 5);
            var enabled = Check("Bật lịch", original == null || original.Enabled);
            var weekdays = new WrapPanel { Margin = new Thickness(0, 6, 0, 4) };
            int[] dayIndices = { 1, 2, 3, 4, 5, 6, 0 };
            var dayNames = new[] { "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy", "Chủ nhật" };
            var boxes = dayIndices.Select((day, i) => Check(dayNames[i],
                ((original == null ? 62 : original.Weekdays) & (1 << day)) != 0)).ToArray();
            foreach (var box in boxes) weekdays.Children.Add(box);
            var entries = settings.PersonalDates;
            Guid selectedId = initialPersonal != null ? initialPersonal.Id : original == null ? Guid.Empty : original.PersonalId;
            int entryIndex = Array.FindIndex(entries, entry => entry.Id == selectedId);
            var entryPicker = Picker(entries.Select(entry => entry.Name + " · " +
                entry.Day.ToString("00") + "/" + entry.Month.ToString("00") +
                (entry.IsLunar ? " ÂL" : "")).ToArray(), entryIndex < 0 && entries.Length > 0 ? 0 : entryIndex);
            body.Children.Add(Field("Loại lịch", type));
            var dateField = Field("Ngày chạy", date);
            var timeField = Field("Giờ chạy theo đồng hồ Windows (HH:mm)", time);
            var leadField = Field("Báo trước (phút)", lead);
            var personalField = Field("Sự kiện trong Ngày cá nhân", entryPicker);
            var eventTime = Note();
            foreach (var field in new FrameworkElement[] { dateField, weekdays, timeField, personalField, eventTime, leadField, enabled })
                body.Children.Add(field);
            var status = Status();
            var scheduleInfo = Note();
            var note = Note();
            body.Children.Add(note);
            body.Children.Add(scheduleInfo);
            Action updateFields = () =>
            {
                bool personal = type.SelectedIndex >= 2;
                dateField.Visibility = type.SelectedIndex == 0 ? Visibility.Visible : Visibility.Collapsed;
                weekdays.Visibility = type.SelectedIndex == 1 ? Visibility.Visible : Visibility.Collapsed;
                timeField.Visibility = personal ? Visibility.Collapsed : Visibility.Visible;
                personalField.Visibility = eventTime.Visibility = personal ? Visibility.Visible : Visibility.Collapsed;
                leadField.Visibility = type.SelectedIndex == 2 ? Visibility.Visible : Visibility.Collapsed;
                var entry = entryPicker.SelectedIndex < 0 ? null : entries[entryPicker.SelectedIndex];
                eventTime.Text = entry == null ? "Thêm sự kiện trong tab Thêm ngày." :
                    "Giờ sự kiện " + TimerSchedule.FormatTime(entry.TimeMinutes ?? 0) + " theo giờ Việt Nam." +
                    (!entry.Enabled ? " Bật theo dõi sự kiện để lịch hoạt động." : "");
                note.Text = personal ? "Khi đổi ngày hoặc giờ trong lịch cá nhân, mốc hẹn tự cập nhật." :
                    "Nếu đến giờ khi ứng dụng đã thoát, Nghỉ Lễ xử lý lần gần nhất khi mở lại. " +
                    "Phiên đang chạy được giữ nguyên.";
            };
            type.SelectionChanged += (s, e) => updateFields();
            entryPicker.SelectionChanged += (s, e) => updateFields();
            updateFields();

            Button skip = null;
            Button pause = null;
            Button delete = null;
            Action displayPlan = () =>
            {
                var schedule = timer == null ? null : timer.Profile.Schedule;
                bool exists = schedule != null;
                skip.IsEnabled = pause.IsEnabled = delete.IsEnabled = exists;
                if (!exists)
                {
                    scheduleInfo.Text = "Chưa lưu lịch cho bộ hẹn giờ.";
                    return;
                }
                pause.Content = schedule.Enabled ? "Tạm dừng lịch" : "Bật lại lịch";
                var entry = personalDateFor(schedule);
                var now = DateTime.UtcNow;
                bool calendarCountdown = schedule.Kind == TimerScheduleKind.PersonalCountdown;
                var next = calendarCountdown ? schedule.CountdownTarget(entry) : schedule.Next(now, entry, TimeZoneInfo.Local);
                skip.IsEnabled = schedule.Enabled && next.HasValue && !calendarCountdown && schedule.SkipUtcTicks <= now.Ticks;
                if (!schedule.Enabled) scheduleInfo.Text = "Lịch đang tạm dừng.";
                else if (!next.HasValue) scheduleInfo.Text = schedule.SkipUtcTicks != 0
                    ? "Đã bỏ qua lần chạy đã chọn." : "Chưa có lần chạy tiếp theo.";
                else
                {
                    var local = calendarCountdown || schedule.Kind == TimerScheduleKind.PersonalReminder
                        ? new DateTimeOffset(next.Value).ToOffset(HolidayCountdown.VietnamOffset)
                        : new DateTimeOffset(next.Value).ToLocalTime();
                    scheduleInfo.Text = "Mốc kế tiếp " + local.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) +
                        (schedule.SkipUtcTicks > now.Ticks ? " · Đã bỏ qua một lần." : "");
                }
            };
            var save = Button("Lưu lịch", () =>
            {
                int timeOfDay = 0;
                int leadMinutes = 0;
                int days = 0;
                var kind = (TimerScheduleKind)type.SelectedIndex;
                bool personal = type.SelectedIndex >= 2;
                if ((!personal && !TimerSchedule.TryTime(time.Text, out timeOfDay)) ||
                    (kind == TimerScheduleKind.Once && !date.SelectedDate.HasValue))
                {
                    status.Text = "Chọn ngày và nhập giờ hợp lệ theo dạng HH:mm.";
                    return;
                }
                for (int i = 0; i < boxes.Length; i++)
                    if (boxes[i].IsChecked == true) days |= 1 << dayIndices[i];
                if (kind == TimerScheduleKind.Weekly && days == 0)
                {
                    status.Text = "Chọn ít nhất một ngày trong tuần.";
                    return;
                }
                if (personal && entryPicker.SelectedIndex < 0)
                {
                    status.Text = "Chọn một sự kiện trong lịch cá nhân.";
                    return;
                }
                if (kind == TimerScheduleKind.PersonalReminder &&
                    (!int.TryParse(lead.Text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out leadMinutes) ||
                     leadMinutes > TimerSession.MaximumSeconds / 60))
                {
                    status.Text = "Nhập số phút báo trước hợp lệ. Nhập 0 để báo đúng giờ sự kiện.";
                    return;
                }
                var entry = personal ? entries[entryPicker.SelectedIndex] : null;
                var now = DateTime.UtcNow;
                var schedule = new TimerSchedule
                {
                    Kind = kind, Enabled = enabled.IsChecked == true, StartUtcTicks = now.Ticks,
                    DateTicks = kind == TimerScheduleKind.Once ? date.SelectedDate.Value.Ticks : 0,
                    TimeMinutes = timeOfDay, Weekdays = days,
                    PersonalId = entry == null ? Guid.Empty : entry.Id, LeadMinutes = leadMinutes
                };
                if (kind == TimerScheduleKind.Once && !schedule.Next(now, null, TimeZoneInfo.Local).HasValue)
                {
                    status.Text = "Chọn giờ chạy trong tương lai.";
                    return;
                }
                if (timer == null)
                {
                    timer = create(new TimerSession { Name = initialPersonal.Name });
                    SetAvailableTabs();
                }
                saveSchedule(timer, schedule);
                status.Text = "Đã lưu lịch.";
                displayPlan();
            }, true);
            skip = Button("Bỏ qua lần tới", () =>
            {
                var current = timer.Profile.Schedule;
                var next = current.Next(DateTime.UtcNow, personalDateFor(current), TimeZoneInfo.Local);
                if (!next.HasValue) return;
                current.SkipUtcTicks = next.Value.Ticks;
                saveSchedule(timer, current);
                displayPlan();
            });
            pause = Button("Tạm dừng lịch", () =>
            {
                var current = timer.Profile.Schedule;
                current.Enabled = !current.Enabled;
                enabled.IsChecked = current.Enabled;
                if (current.Enabled)
                {
                    current.StartUtcTicks = DateTime.UtcNow.Ticks;
                    if (current.Kind == TimerScheduleKind.PersonalCountdown) current.LastUtcTicks = 0;
                    if (current.SkipUtcTicks < current.StartUtcTicks) current.SkipUtcTicks = 0;
                }
                saveSchedule(timer, current);
                displayPlan();
            });
            delete = Button("Gỡ lịch", () =>
            {
                saveSchedule(timer, null);
                displayPlan();
                status.Text = "Đã gỡ lịch.";
            });
            body.Children.Add(Actions(save, skip, pause, delete));
            body.Children.Add(status);
            displayPlan();
            return body;
        }

        private StackPanel BuildAlerts()
        {
            var body = Body();
            var thresholds = Input(string.Join(", ", timer.Profile.WarningMinutes));
            var sound = Picker(new[] { "Âm báo hết giờ mặc định", "Chuông thông tin", "Bíp", "Chuông cảnh báo", "Im lặng" },
                (int)timer.Profile.Sound);
            body.Children.Add(Field("Nhắc trước (phút, phân cách bằng dấu phẩy)", thresholds));
            body.Children.Add(Field("Âm báo của bộ hẹn giờ", sound));
            var message = Status();
            body.Children.Add(Actions(Button("Nghe thử", () => playSound((TimerSound)sound.SelectedIndex)),
                Button("Lưu cảnh báo", () =>
                {
                    var values = thresholds.Text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    var minutes = new int[values.Length];
                    for (int i = 0; i < values.Length; i++)
                    {
                        if (!int.TryParse(values[i].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out minutes[i]) ||
                            minutes[i] < 1 || minutes[i] > TimerSession.MaximumSeconds / 60)
                        {
                            message.Text = "Nhập số phút nguyên dương, ví dụ 5, 1.";
                            return;
                        }
                    }
                    timer.ConfigureWarnings(minutes, (TimerSound)sound.SelectedIndex);
                    thresholds.Text = string.Join(", ", timer.Profile.WarningMinutes);
                    message.Text = "Đã lưu cảnh báo.";
                }, true)));
            body.Children.Add(message);
            body.Children.Add(PanelPage.SectionHeading("Cảnh báo chưa xác nhận", this, 12));
            var alerts = new StackPanel();
            Action refresh = null;
            refresh = () =>
            {
                alerts.Children.Clear();
                var items = settings.TimerAlerts.Reverse().OrderByDescending(item => item == initialAlert).ToArray();
                if (items.Length == 0) alerts.Children.Add(Note("Bạn đã xử lý hết cảnh báo."));
                foreach (var entry in items)
                {
                    var label = Note(entry.Label);
                    if (entry.SnoozeUtcTicks != 0)
                        label.Text += " · Nhắc lại lúc " +
                            new DateTime(entry.SnoozeUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm");
                    if (entry == initialAlert) label.FontWeight = FontWeights.Bold;
                    alerts.Children.Add(label);
                    alerts.Children.Add(Actions(Button("Đã xong", () => { updateAlert(entry, false); refresh(); }),
                        Button("Nhắc lại sau 5 phút", () => { updateAlert(entry, true); refresh(); })));
                }
            };
            body.Children.Add(alerts);
            body.Children.Add(Actions(Button("Làm mới", refresh)));
            refresh();
            return body;
        }

        private StackPanel BuildShortcut()
        {
            var body = Body();
            var current = settings.TimerShortcut;
            var enabled = Check("Bật phím tắt toàn hệ thống", current != null);
            var key = Picker(Enumerable.Range(6, 7).Select(n => "Ctrl + Alt + F" + n).ToArray(),
                current == null ? 3 : current.FunctionKey - 6);
            var presets = settings.TimerPresets;
            int index = current == null ? -1 : Array.FindIndex(presets, preset =>
                string.Equals(preset.Name, current.PresetName, StringComparison.OrdinalIgnoreCase));
            var presetPicker = Picker(presets, index < 0 && presets.Length > 0 ? 0 : index);
            body.Children.Add(Note("Phím tắt chạy một mốc đã lưu khi Nghỉ Lễ đang mở, kể cả lúc widget đang ẩn."));
            if (presets.Length == 0) body.Children.Add(Note("Tạo mốc đã lưu trong tab Hẹn giờ trước khi bật phím tắt."));
            body.Children.Add(enabled);
            body.Children.Add(Field("Tổ hợp phím", key));
            body.Children.Add(Field("Mốc chạy bằng phím tắt", presetPicker));
            var status = Status();
            if (current != null && !hotkeyRegistered()) status.Text = "Tổ hợp đã lưu hiện không đăng ký được trên Windows.";
            body.Children.Add(Actions(Button("Lưu phím tắt", () =>
            {
                var preset = presetPicker.SelectedItem as TimerPreset;
                if (enabled.IsChecked == true && preset == null)
                {
                    status.Text = "Chọn một mốc đã lưu trước.";
                    return;
                }
                var shortcut = enabled.IsChecked == true
                    ? new TimerShortcut { FunctionKey = key.SelectedIndex + 6, PresetName = preset.Name } : null;
                status.Text = saveShortcut(shortcut) ? "Đã lưu phím tắt." :
                    "Windows không đăng ký được tổ hợp này. Hãy chọn tổ hợp khác.";
            }, true)));
            body.Children.Add(status);
            return body;
        }

        private StackPanel BuildHistory()
        {
            var body = Body();
            var rows = new ListBox { MinHeight = 155, MaxHeight = 310, Margin = new Thickness(0, 6, 0, 0) };
            AutomationProperties.SetName(rows, "Các phiên tập trung");
            var summary = Note();
            var status = Status();
            var period = Picker(new[] { "Hôm nay", "7 ngày qua", "Toàn bộ" }, 0);
            body.Children.Add(Field("Khoảng thời gian", period));
            body.Children.Add(summary);
            body.Children.Add(Actions(Button("Xuất CSV…", () => ExportHistory(HistoryFor(period.SelectedIndex), status)),
                Button("Làm mới", () => RenderHistory(rows, summary, period.SelectedIndex))));
            body.Children.Add(status);
            body.Children.Add(rows);
            period.SelectionChanged += (s, e) => RenderHistory(rows, summary, period.SelectedIndex);
            RenderHistory(rows, summary, 0);
            return body;
        }

        private TimerFocusRecord[] HistoryFor(int period)
        {
            var localStart = period == 0 ? DateTime.Today : period == 1 ? DateTime.Today.AddDays(-6) : DateTime.MinValue;
            long start = period == 2 ? 0 : localStart.ToUniversalTime().Ticks;
            return settings.TimerHistory.Where(item => item.EndUtcTicks >= start).OrderByDescending(item => item.EndUtcTicks).ToArray();
        }

        private void RenderHistory(ListBox rows, TextBlock summary, int period)
        {
            var entries = HistoryFor(period);
            summary.Text = entries.Length == 0 ? "Chưa có phiên tập trung trong khoảng này." :
                "Thực tế " + DurationText(entries.Sum(item => (long)item.ActiveSeconds)) +
                "   ·   Dự kiến " + DurationText(entries.Sum(item => (long)item.PlannedSeconds)) +
                "   ·   " + entries.Count(item => item.Completed) + " / " + entries.Length + " phiên hoàn thành";
            rows.ItemsSource = entries.Select(entry =>
            {
                var end = new DateTime(entry.EndUtcTicks, DateTimeKind.Utc).ToLocalTime();
                return end.ToString("dd/MM/yyyy HH:mm") + "   ·   " + entry.Label + "   ·   " +
                    DurationText(entry.ActiveSeconds) + " / " + DurationText(entry.PlannedSeconds) +
                    (entry.Completed ? "" : "   ·   Dừng sớm");
            }).ToArray();
        }

        private void ExportHistory(TimerFocusRecord[] entries, TextBlock status)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Tệp CSV (*.csv)|*.csv", FileName = "nhat-ky-tap-trung.csv",
                DefaultExt = ".csv", AddExtension = true
            };
            if (dialog.ShowDialog(this) != true) return;
            try
            {
                File.WriteAllText(dialog.FileName, HistoryCsv(entries), new UTF8Encoding(true));
                status.Text = "Đã xuất nhật ký.";
            }
            catch (IOException) { status.Text = "Không ghi được tệp CSV. Hãy thử một vị trí khác."; }
            catch (UnauthorizedAccessException) { status.Text = "Không có quyền ghi tệp CSV ở vị trí này."; }
        }

        internal static string HistoryCsv(TimerFocusRecord[] entries)
        {
            var csv = new StringBuilder("Phiên,Bắt đầu (UTC),Kết thúc (UTC),Dự kiến (giây),Thực tế (giây),Hoàn thành\r\n");
            foreach (var entry in entries)
            {
                string label = entry.Label;
                string trimmed = label.TrimStart();
                if ((trimmed.Length > 0 && "=+-@".IndexOf(trimmed[0]) >= 0) ||
                    (label.Length > 0 && "\t\r\n".IndexOf(label[0]) >= 0)) label = "'" + label;
                csv.Append('"').Append(label.Replace("\"", "\"\"")).Append("\",")
                    .Append(new DateTime(entry.StartUtcTicks, DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture)).Append(',')
                    .Append(new DateTime(entry.EndUtcTicks, DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture)).Append(',')
                    .Append(entry.PlannedSeconds.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(entry.ActiveSeconds.ToString(CultureInfo.InvariantCulture)).Append(',')
                    .Append(entry.Completed ? "Có" : "Không").Append("\r\n");
            }
            return csv.ToString();
        }
    }
}
