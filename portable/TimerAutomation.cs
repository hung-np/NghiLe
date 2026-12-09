using System;
using System.Globalization;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace NghiLe
{
    internal sealed partial class Widget
    {
        private const int TimerHotkeyId = 0x4A23;
        private const int HotkeyMessage = 0x0312;
        private const uint CtrlAltNoRepeat = 0x4003;
        private readonly DispatcherTimer timerScheduleTick = new DispatcherTimer();
        private HwndSource timerHotkeySource;
        private bool timerHotkeyRegistered;
        private bool timerScheduleInitialized;
        private Forms.MenuItem timerQuickMenu;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr handle, int id, uint modifiers, uint virtualKey);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr handle, int id);

        private void InitializeAdvancedTimers()
        {
            if (timerScheduleInitialized) return;
            timerScheduleInitialized = true;
            timerScheduleTick.Tick += (s, e) => CheckTimerSchedules();
            timerHotkeySource = PresentationSource.FromVisual(this) as HwndSource;
            if (timerHotkeySource != null)
            {
                timerHotkeySource.AddHook(HandleTimerHotkey);
                RegisterTimerShortcut(config.TimerShortcut);
            }
            CheckTimerSchedules();
        }

        private void DisposeAdvancedTimers()
        {
            timerScheduleTick.Stop();
            if (timerHotkeySource == null) return;
            if (!timerHotkeySource.IsDisposed)
            {
                if (timerHotkeyRegistered) UnregisterHotKey(timerHotkeySource.Handle, TimerHotkeyId);
                timerHotkeySource.RemoveHook(HandleTimerHotkey);
            }
            timerHotkeySource = null;
            timerHotkeyRegistered = false;
        }

        private bool RegisterTimerShortcut(TimerShortcut shortcut)
        {
            if (timerHotkeySource == null) return shortcut == null;
            if (timerHotkeyRegistered)
                UnregisterHotKey(timerHotkeySource.Handle, TimerHotkeyId);
            timerHotkeyRegistered = shortcut != null && RegisterHotKey(timerHotkeySource.Handle, TimerHotkeyId,
                CtrlAltNoRepeat, (uint)(0x70 + shortcut.FunctionKey - 1));
            return shortcut == null || timerHotkeyRegistered;
        }

        private bool SaveTimerShortcut(TimerShortcut shortcut)
        {
            if (!RegisterTimerShortcut(shortcut))
            {
                RegisterTimerShortcut(config.TimerShortcut);
                return false;
            }
            config.TimerShortcut = shortcut;
            ScheduleSave();
            return true;
        }

        private IntPtr HandleTimerHotkey(IntPtr handle, int message, IntPtr param, IntPtr data, ref bool handled)
        {
            if (message != HotkeyMessage || param.ToInt64() != TimerHotkeyId) return IntPtr.Zero;
            handled = true;
            var shortcut = config.TimerShortcut;
            var preset = shortcut == null ? null : config.TimerPresets.FirstOrDefault(item =>
                string.Equals(item.Name, shortcut.PresetName, StringComparison.OrdinalIgnoreCase));
            if (preset != null) StartTimerPreset(preset);
            return IntPtr.Zero;
        }

        private void StartTimerPreset(TimerPreset preset)
        {
            EnsureCountdownTimers();
            var timer = timers.FirstOrDefault(item => item.CanStartNew && !item.Profile.FocusMode && !item.HasChain &&
                !item.IsCalendarCountdown && item.Profile.Schedule == null &&
                string.Equals(item.Profile.Name, preset.Name, StringComparison.OrdinalIgnoreCase));
            if (timer == null) timer = AddTimer(new TimerSession { Name = preset.Name });
            timer.SetDuration(TimeSpan.FromSeconds(preset.Seconds));
            timer.Toggle();
            if (timerPage != null) timerPage.Select(selectedTimer);
        }

        private void RefreshTimerQuickMenu()
        {
            EnsureCountdownTimers();
            timerQuickMenu.MenuItems.Clear();
            foreach (var timer in timers.OrderBy(item => item.State == TimerState.Running ? 0 : 1).ThenBy(item => item.Seconds))
            {
                string label = timer.Label.Replace("&", "&&") + " · " + timer.DisplayTime;
                if (timer.State == TimerState.Paused) label += " · Tạm dừng";
                var item = timerQuickMenu.MenuItems.Add(label);
                item.MenuItems.Add("Mở bộ hẹn giờ", (s, e) => OpenTimerSettings(timer));
                item.MenuItems.Add(timer.PrimaryAction, (s, e) => timer.Toggle()).Enabled = timer.CanToggle;
                item.MenuItems.Add("+1 phút", (s, e) => timer.ExtendOneMinute()).Enabled = timer.CanExtend;
                if (timer.CanSkip) item.MenuItems.Add("Bỏ qua chặng", (s, e) => timer.SkipStage());
            }
            if (config.TimerAlerts.Length > 0)
                timerQuickMenu.MenuItems.Add("Cảnh báo chưa xác nhận", (s, e) => OpenAdvancedTimer(selectedTimer, 2));
        }

        private PersonalDate ScheduledPersonalDate(TimerSchedule schedule)
        {
            return config.PersonalDates.FirstOrDefault(entry => entry.Id == schedule.PersonalId);
        }

        private void CheckTimerSchedules()
        {
            if (quitting || !timerScheduleInitialized) return;
            timerScheduleTick.Stop();
            var utc = DateTime.UtcNow;
            var refreshBy = utc.AddDays(1);
            var zone = TimeZoneInfo.Local;
            DateTime? nextCheck = null;
            foreach (var timer in timers)
            {
                var schedule = timer.Profile.Schedule;
                if (schedule == null || !schedule.Enabled) continue;
                var entry = schedule.Kind == TimerScheduleKind.PersonalCountdown ||
                    schedule.Kind == TimerScheduleKind.PersonalReminder ? ScheduledPersonalDate(schedule) : null;
                if (schedule.Kind == TimerScheduleKind.PersonalCountdown)
                {
                    var target = schedule.CountdownTarget(entry);
                    if (target.HasValue && (timer.CanStartNew || timer.IsCalendarCountdown))
                        timer.SetCalendarTarget(target.Value);
                    else if (!target.HasValue && timer.IsCalendarCountdown && timer.State == TimerState.Running)
                    {
                        timer.ClearCalendarTarget(false);
                    }
                    // A linked countdown may become available after a manual timer finishes or is reset.
                    if (schedule.LastUtcTicks == 0) KeepEarlier(ref nextCheck, utc.AddSeconds(3));
                    continue;
                }

                var due = schedule.Due(utc, entry, zone);
                if (due.HasValue)
                {
                    if (schedule.Kind == TimerScheduleKind.Once || schedule.Kind == TimerScheduleKind.Weekly)
                        timer.Refresh();
                    schedule.LastUtcTicks = due.Value.Ticks;
                    ScheduleSave();
                    if (schedule.Kind == TimerScheduleKind.PersonalReminder)
                    {
                        string text = entry.Name + " · " + TimerSchedule.FormatTime(entry.TimeMinutes ?? 0) + " (giờ Việt Nam)";
                        EnqueueTrayNotice(ProductName + " · Sắp tới sự kiện", text, () => OpenTimerSettings(timer));
                        PlayTimerSound(timer.Profile.Sound);
                    }
                    else if (timer.CanStartNew)
                    {
                        timer.Reset();
                        timer.Toggle();
                    }
                    else
                    {
                        EnqueueTrayNotice(ProductName + " · Đến giờ chạy", timer.Profile.Name + " đang có phiên hẹn giờ.",
                            () => OpenTimerSettings(timer));
                    }
                }
                var next = schedule.Next(utc, entry, zone);
                if (next.HasValue) KeepEarlier(ref nextCheck, next.Value);
                else if (schedule.Kind == TimerScheduleKind.Weekly)
                    KeepEarlier(ref nextCheck, refreshBy); // Skipping the next run can put the following one beyond the search window.
            }

            foreach (var alert in config.TimerAlerts.Where(item => item.SnoozeUtcTicks != 0).ToArray())
            {
                if (alert.SnoozeUtcTicks > utc.Ticks)
                {
                    KeepEarlier(ref nextCheck, new DateTime(alert.SnoozeUtcTicks, DateTimeKind.Utc));
                    continue;
                }
                alert.SnoozeUtcTicks = 0;
                ScheduleSave();
                var timer = timers.FirstOrDefault(item => item.Profile.Id == alert.TimerId);
                PlayTimerSound(timer == null ? TimerSound.Default : timer.Profile.Sound);
                EnqueueTrayNotice(ProductName + " · Nhắc lại", alert.Label, () => OpenTimerAlert(alert),
                    () => config.TimerAlerts.Contains(alert) && alert.SnoozeUtcTicks == 0);
            }
            if (!nextCheck.HasValue) return;
            var wake = nextCheck.Value < refreshBy ? nextCheck.Value : refreshBy;
            var delay = wake - DateTime.UtcNow;
            timerScheduleTick.Interval = TimeSpan.FromMilliseconds(Math.Max(1, Math.Ceiling(delay.TotalMilliseconds)));
            timerScheduleTick.Start();
        }

        private static void KeepEarlier(ref DateTime? next, DateTime candidate)
        {
            if (!next.HasValue || candidate < next.Value) next = candidate;
        }

        private void NotifyTimerWarning(CountdownTimer timer, int minutes)
        {
            string label = timer.Label;
            PlayTimerSound(timer.Profile.Sound);
            EnqueueTrayNotice(ProductName + " · Còn " + minutes + " phút", label, () => OpenTimerSettings(timer),
                () => timers.Contains(timer) && timer.State == TimerState.Running && timer.Label == label);
        }

        private void OnTimerCompletion(CountdownTimer timer)
        {
            if (timer.IsCalendarCountdown && timer.Profile.Schedule != null)
                timer.Profile.Schedule.LastUtcTicks = timer.Profile.CalendarTargetUtcTicks;
            QueueTimerAlerts(timer);
        }

        private void RecordTimerFocus(TimerFocusRecord entry)
        {
            config.TimerHistory = config.TimerHistory.Concat(new[] { entry }).ToArray();
            ScheduleSave();
        }

        private static void PlayTimerSound(TimerSound sound)
        {
            switch (sound)
            {
                case TimerSound.Asterisk: SystemSounds.Asterisk.Play(); break;
                case TimerSound.Beep: SystemSounds.Beep.Play(); break;
                case TimerSound.Hand: SystemSounds.Hand.Play(); break;
                case TimerSound.Silent: break;
                default: SystemSounds.Exclamation.Play(); break;
            }
        }

        private void SaveTimerSchedule(CountdownTimer timer, TimerSchedule schedule)
        {
            if (timer.IsCalendarCountdown) timer.ClearCalendarTarget(false);
            timer.Profile.Schedule = schedule;
            ScheduleSave();
            CheckTimerSchedules();
        }

        private void UpdateTimerAlert(TimerAlert alert, bool snooze)
        {
            if (!config.TimerAlerts.Contains(alert)) return;
            if (snooze) alert.SnoozeUtcTicks = DateTime.UtcNow.AddMinutes(5).Ticks;
            else config.TimerAlerts = config.TimerAlerts.Where(item => item != alert).ToArray();
            ScheduleSave();
            CheckTimerSchedules();
        }

        private void OpenTimerAlert(TimerAlert alert)
        {
            if (!config.TimerAlerts.Contains(alert)) return;
            var timer = timers.FirstOrDefault(item => item.Profile.Id == alert.TimerId);
            if (timer != null) SelectTimer(timer);
            OpenAdvancedTimer(timer ?? selectedTimer, 2, alert: alert);
        }

        private void OpenPersonalTimer(PersonalDate entry)
        {
            EnsureCountdownTimers();
            var timer = timers.FirstOrDefault(item => item.Profile.Schedule != null && item.Profile.Schedule.PersonalId == entry.Id);
            OpenAdvancedTimer(timer, 1, entry);
        }

        private void OpenAdvancedTimer(CountdownTimer timer, int tab = 0, PersonalDate personal = null, TimerAlert alert = null)
        {
            if (!IsVisible) ShowWidget();
            var editor = CreateTimerAdvancedWindow(timer, personal, alert);
            editor.OpenTab(tab);
            editor.ShowDialog();
        }

        private TimerAdvancedWindow CreateTimerAdvancedWindow(CountdownTimer timer, PersonalDate personal = null, TimerAlert alert = null)
        {
            Window owner = settingsWindow != null && settingsWindow.IsVisible ? (Window)settingsWindow : this;
            return new TimerAdvancedWindow(owner, EnsureSettingsTheme(), timer, personal, alert, config,
                SaveTimerSchedule, SaveTimerShortcut, UpdateTimerAlert, PlayTimerSound, () => timerHotkeyRegistered,
                session =>
                {
                    var added = AddTimer(session);
                    SelectTimer(added);
                    ScheduleSave();
                    return added;
                }, ScheduledPersonalDate);
        }
    }
}
