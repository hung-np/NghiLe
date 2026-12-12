using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace NghiLe
{
    internal sealed partial class Widget
    {
        private readonly List<CountdownTimer> timers = new List<CountdownTimer>();
        private readonly Dictionary<CountdownTimer, TimerWidgetWindow> timerWindows =
            new Dictionary<CountdownTimer, TimerWidgetWindow>();
        private readonly HashSet<CountdownTimer> timersWithQueuedAlerts = new HashSet<CountdownTimer>();
        private ResourceDictionary timerPalette;
        private TimerWorkspacePage timerPage;
        private TabControl timerModes;
        private LapStopwatch stopwatch;
        private CountdownTimer selectedTimer;
        private bool timersInitialized;

        private void ApplyTimerPalette()
        {
            if (timerPalette == null) return;
            var palette = currentPalette;
            timerPalette["TimerFaceBackground"] = HolidayGlassPaint(palette, true, 1);
            timerPalette["PanelField"] = ColorBrush(palette.To);
            timerPalette["PanelSelected"] = ColorBrush(palette.Middle);
            timerPalette["PanelInk"] = ColorBrush(palette.Ink);
            timerPalette["PanelGold"] = ColorBrush(palette.Accent);
            timerPalette["PanelOnGold"] = timerPalette["PanelField"];
            timerPalette["PanelLine"] = new SolidColorBrush(Tint(palette.Accent, WidgetSize.OuterFrameOpacity));
            timerPalette["TimerFrameInlay"] = new SolidColorBrush(Tint(palette.Accent, WidgetSize.InnerFrameOpacity));
        }

        private void EnsureCountdownTimers()
        {
            if (timersInitialized) return;
            timersInitialized = true;
            stopwatch = new LapStopwatch(config.Stopwatch);
            stopwatch.Changed += ScheduleSave;
            timerPalette = new ResourceDictionary();
            ApplyTimerPalette();

            var sessions = config.TimerSessions;
            if (sessions == null || sessions.Length == 0)
                sessions = new[] { config.TimerSession ?? new TimerSession() };
            foreach (var session in sessions) AddTimer(session);
            selectedTimer = timers[0];
            foreach (var timer in timers)
            {
                timer.ResumeTracking();
                if (timer.Profile.PendingAlerts.Length > 0) QueueTimerAlerts(timer);
            }
        }

        private CountdownTimer AddTimer(TimerSession session)
        {
            var timer = new CountdownTimer(session: session, deferTracking: true);
            timer.SessionChanged += ScheduleSave;
            timer.Finished += () => OnTimerCompletion(timer);
            timer.Warning += minutes => NotifyTimerWarning(timer, minutes);
            timer.FocusRecorded += RecordTimerFocus;
            timers.Add(timer);
            return timer;
        }

        private void CreateTimer()
        {
            int index = 2;
            while (timers.Any(timer => timer.Profile.Name == TimerSession.DefaultName + " " + index)) index++;
            SelectTimer(AddTimer(new TimerSession { Name = TimerSession.DefaultName + " " + index }));
            ScheduleSave();
        }

        private void DeleteTimer(CountdownTimer timer)
        {
            if (timers.Count <= 1) return;
            int index = timers.IndexOf(timer);
            if (index < 0) return;
            timers.RemoveAt(index);
            TimerWidgetWindow window;
            if (timerWindows.TryGetValue(timer, out window)) window.Close();
            timer.Reset();
            timer.Dispose();
            CheckTimerSchedules();
            SelectTimer(timers[Math.Min(index, timers.Count - 1)]);
            ScheduleSave();
        }

        private void SelectTimer(CountdownTimer timer)
        {
            selectedTimer = timer;
            if (timerPage != null) timerPage.Select(timer);
        }

        private FrameworkElement BuildTimerPage()
        {
            EnsureCountdownTimers();
            timerPage = new TimerWorkspacePage(settingsWindow, timers, SelectTimer, CreateTimer, DeleteTimer,
                timer => OpenAdvancedTimer(timer), timer =>
                new TimerSettingsPage(timer, settingsWindow, timerPalette, compact => ShowTimerWidget(timer, compact),
                    () => config.TimerPresets, presets =>
                    {
                        config.TimerPresets = presets;
                        if (config.TimerShortcut != null && !presets.Any(preset => string.Equals(preset.Name,
                            config.TimerShortcut.PresetName, StringComparison.OrdinalIgnoreCase)))
                            SaveTimerShortcut(null);
                        ScheduleSave();
                    }));
            timerPage.Select(selectedTimer);

            timerModes = new TabControl { Style = (Style)settingsWindow.FindResource("SettingsTabs") };
            var tabStyle = (Style)settingsWindow.FindResource("SettingsTab");
            var countdown = new TabItem { Header = "Đếm ngược", Style = tabStyle, Content = PanelPage.Scroll(timerPage) };
            var countUp = new TabItem { Header = "Bấm giờ", Style = tabStyle, Name = "StopwatchTab" };
            timerModes.Items.Add(countdown);
            timerModes.Items.Add(countUp);
            timerModes.SelectionChanged += (s, e) =>
            {
                if (e.Source == timerModes && countUp.IsSelected && countUp.Content == null)
                    countUp.Content = PanelPage.Scroll(new StopwatchPage(stopwatch, settingsWindow, timerPalette));
            };
            timerModes.SelectedItem = countdown;
            return timerModes;
        }

        private void OpenTimerSettings()
        {
            OpenTimerSettings(null);
        }

        private void OpenTimerSettings(CountdownTimer timer)
        {
            EnsureCountdownTimers();
            if (timer != null && timers.Contains(timer)) SelectTimer(timer);
            if (!IsVisible) ShowWidget();
            OpenSettings(false, true);
            if (timerModes != null) timerModes.SelectedIndex = 0;
        }

        private Size DefaultTimerCompactSize()
        {
            return config.Horizontal ? new Size(Width, Height) : TimerCompactStrip.DesignSize;
        }

        private TimerWidgetWindow EnsureTimerWindow(CountdownTimer timer)
        {
            TimerWidgetWindow existing;
            if (timerWindows.TryGetValue(timer, out existing)) return existing;
            var window = new TimerWidgetWindow(timer, EnsureSettingsTheme(), timerPalette, () => OpenTimerSettings(timer));
            window.UpdateDefaultCompactSize(DefaultTimerCompactSize());
            window.RestorePlacement(timer.Profile);
            if (!timer.Profile.X.HasValue)
            {
                int offset = 22 * (timerWindows.Count % 8);
                window.Left -= offset;
                window.Top -= offset;
            }
            window.LocationChanged += (s, e) => { if (!window.IsResizing) ScheduleTimerPlacementSave(); };
            window.SizeChanged += (s, e) => { if (!window.IsResizing) ScheduleTimerPlacementSave(); };
            window.ResizeCompleted += ScheduleTimerPlacementSave;
            window.IsVisibleChanged += (s, e) => ScheduleTimerPlacementSave();
            window.Closed += (s, e) =>
            {
                if (!quitting)
                {
                    window.SavePlacement(timer.Profile);
                    timer.Profile.Visible = false;
                    ScheduleSave();
                }
                timerWindows.Remove(timer);
            };
            timerWindows.Add(timer, window);
            return window;
        }

        private void ScheduleTimerPlacementSave()
        {
            if (!quitting) ScheduleSave();
        }

        private void ShowTimerWidget(CountdownTimer timer, bool compactMode)
        {
            var window = EnsureTimerWindow(timer);
            window.ShowActivated = true;
            if (!window.IsVisible) window.Show();
            window.SetCompactMode(compactMode);
            window.KeepInWorkArea();
            window.Activate();
        }

        private void RestoreTimerSession()
        {
            if (quitting) return;
            EnsureCountdownTimers();
            InitializeAdvancedTimers();
            foreach (var timer in timers.Where(item => item.Profile.Visible))
            {
                var window = EnsureTimerWindow(timer);
                window.ShowActivated = false;
                if (!window.IsVisible) window.Show();
                window.KeepInWorkArea();
            }
        }

        private bool CheckTimerWorkspace()
        {
            OpenTimerSettings();
            settingsWindow.UpdateLayout();
            var first = selectedTimer;
            var add = LogicalTreeHelper.FindLogicalNode(timerPage, "AddTimer") as Button;
            if (add == null) return false;
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var second = selectedTimer;
            if (timers.Count != 2 || second == first) return false;
            settingsWindow.UpdateLayout();

            var presetName = LogicalTreeHelper.FindLogicalNode(timerPage, "TimerPresetName") as TextBox;
            var minutes = LogicalTreeHelper.FindLogicalNode(timerPage, "TimerMinutes") as TextBox;
            var savePreset = LogicalTreeHelper.FindLogicalNode(timerPage, "SaveTimerPreset") as Button;
            var applyPreset = LogicalTreeHelper.FindLogicalNode(timerPage, "ApplyTimerPreset") as Button;
            if (presetName == null || minutes == null || savePreset == null || applyPreset == null) return false;
            minutes.Text = "03";
            presetName.Text = "Pha trà";
            if (!savePreset.IsEnabled) return false;
            savePreset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!applyPreset.IsEnabled || config.TimerPresets.Length != 1) return false;
            applyPreset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (second.Profile.Name != "Pha trà" || second.Seconds != 180 || first.Seconds != TimerSession.DefaultSeconds)
                return false;

            var compact = LogicalTreeHelper.FindLogicalNode(timerPage, "OpenCompactTimer") as Button;
            if (compact == null) return false;
            compact.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var widget = timerWindows[second];
            var strip = widget.Content as TimerCompactStrip;
            if (strip == null || !widget.IsVisible) return false;
            var toggle = LogicalTreeHelper.FindLogicalNode(strip, "CompactTimerToggle") as Button;
            if (toggle == null) return false;
            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var extend = (MenuItem)strip.ContextMenu.Items[0];
            if (!extend.IsEnabled || second.State != TimerState.Paused) return false;
            int remaining = second.Seconds;
            extend.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            if (second.Seconds != remaining + 60) return false;

            OpenTimerSettings(first);
            settingsWindow.UpdateLayout();
            var mode = LogicalTreeHelper.FindLogicalNode(timerPage, "TimerModeButton") as Button;
            if (mode == null || !mode.IsEnabled) return false;
            mode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            first.Toggle();
            if (!first.Profile.FocusMode || first.Seconds != 25 * 60 || !Persist()) return false;
            var saved = file.Read();
            if (saved.TimerSessions.Length != 2 || saved.TimerPresets[0].Name != "Pha trà" ||
                saved.TimerSessions[0].State != TimerState.Running || !saved.TimerSessions[0].FocusMode ||
                saved.TimerSessions[1].Name != "Pha trà" || saved.TimerSessions[1].State != TimerState.Paused ||
                !saved.TimerSessions[1].Visible || !saved.TimerSessions[1].Compact) return false;
            widget.Close();
            first.Reset();
            var advanced = CreateTimerAdvancedWindow(first);
            advanced.OpenTab(0);
            advanced.Show();
            try
            {
                for (int index = 0; index < 5; index++)
                {
                    advanced.OpenTab(index);
                    advanced.UpdateLayout();
                }
                if (advanced.ActualWidth <= 0 || advanced.ActualHeight <= 0) return false;
            }
            finally { advanced.Close(); }

            RefreshTimerQuickMenu();
            if (timerQuickMenu.MenuItems.Count != 2 || !timerQuickMenu.MenuItems[0].Text.Contains("Pha trà")) return false;
            var shortcut = new TimerShortcut { PresetName = "Pha trà", FunctionKey = 9 };
            config.TimerShortcut = shortcut;
            bool handled = false;
            HandleTimerHotkey(IntPtr.Zero, HotkeyMessage, new IntPtr(TimerHotkeyId), IntPtr.Zero, ref handled);
            config.TimerShortcut = null;
            if (!handled || timers.Count != 3 || timers[2].State != TimerState.Running || timers[2].Profile.Name != "Pha trà")
                return false;

            var now = DateTime.UtcNow;
            var wall = now.ToLocalTime().AddMinutes(-1);
            var plan = new TimerSchedule
            {
                Enabled = true, Kind = TimerScheduleKind.Once, DateTicks = wall.Date.Ticks,
                TimeMinutes = wall.Hour * 60 + wall.Minute, StartUtcTicks = now.AddMinutes(-3).Ticks
            };
            SaveTimerSchedule(first, plan);
            if (first.State != TimerState.Running || plan.LastUtcTicks == 0) return false;
            first.Reset();
            CheckTimerSchedules();
            return first.State == TimerState.Ready;
        }

        private int CheckStopwatchWorkspace()
        {
            OpenTimerSettings();
            var tab = (TabItem)timerModes.Items[1];
            timerModes.SelectedItem = tab;
            settingsWindow.UpdateLayout();
            Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.Loaded);
            var scroll = tab.Content as ScrollViewer;
            var page = scroll == null ? null : scroll.Content as DependencyObject;
            if (page == null) return 172;
            var toggle = LogicalTreeHelper.FindLogicalNode(page, "StopwatchToggle") as Button;
            var mark = LogicalTreeHelper.FindLogicalNode(page, "StopwatchLap") as Button;
            var reset = LogicalTreeHelper.FindLogicalNode(page, "StopwatchReset") as Button;
            var list = LogicalTreeHelper.FindLogicalNode(page, "StopwatchLaps") as ListBox;
            if (toggle == null || mark == null || reset == null || list == null || mark.IsEnabled) return 173;

            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            settingsWindow.UpdateLayout();
            if (!stopwatch.Running || !mark.IsEnabled) return 174;
            mark.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (list.Items.Count != 1) return 175;
            OpenTimerSettings(selectedTimer);
            if (timerModes.SelectedIndex != 0 || !stopwatch.Running) return 176;
            timerModes.SelectedItem = tab;
            settingsWindow.UpdateLayout();
            Dispatcher.Invoke(new Action(() => { }), DispatcherPriority.Loaded);
            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (stopwatch.Running || mark.IsEnabled || !Persist()) return 177;
            var saved = file.Read().Stopwatch;
            if (saved == null || saved.RunningSinceUtcTicks != 0 || saved.LapTicks.Length != 1 ||
                saved.ElapsedTicks < saved.LapTicks[0]) return 178;
            reset.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return stopwatch.ElapsedTicks == 0 && list.Items.Count == 0 && !reset.IsEnabled ? 0 : 179;
        }

        private void RefreshTimers()
        {
            foreach (var timer in timers) timer.Refresh();
            CheckTimerSchedules();
        }

        private void DisposeTimers()
        {
            DisposeAdvancedTimers();
            noticeTimeout.Stop();
            foreach (var window in timerWindows.Values.ToArray()) window.Close();
            foreach (var timer in timers) timer.Dispose();
        }

        private void CollectTimerSession()
        {
            if (!timersInitialized) return;
            config.Stopwatch = stopwatch.Snapshot();
            foreach (var pair in timerWindows) pair.Value.SavePlacement(pair.Key.Profile);
            config.TimerSessions = timers.Select(timer =>
            {
                var session = timer.Profile.Copy();
                timer.SaveTo(session);
                return session;
            }).ToArray();
            config.TimerSession = null;
        }

        private void QueueTimerAlerts(CountdownTimer timer)
        {
            if (!timersWithQueuedAlerts.Add(timer)) return;
            ScheduleSave();
            PlayTimerSound(timer.Profile.Sound);
            EnqueueTimerAlert(timer);
        }

        private void EnqueueTimerAlert(CountdownTimer timer)
        {
            string label = timer.Profile.PendingAlerts[0];
            var alert = new TimerAlert { Id = Guid.NewGuid(), TimerId = timer.Profile.Id, Label = label };
            EnqueueTrayNotice(ProductName + " · Hết giờ", label, () => OpenTimerAlert(alert), () =>
            {
                if (!timers.Contains(timer))
                {
                    timersWithQueuedAlerts.Remove(timer);
                    return false;
                }
                timer.Profile.PendingAlerts = timer.Profile.PendingAlerts.Skip(1).ToArray();
                config.TimerAlerts = config.TimerAlerts.Concat(new[] { alert }).ToArray();
                // Persist the consumed alert so a normal restart only reports undelivered completions.
                if (!Persist()) ScheduleSave();
                if (timer.Profile.PendingAlerts.Length > 0) EnqueueTimerAlert(timer);
                else timersWithQueuedAlerts.Remove(timer);
                return true;
            });
        }

        private sealed class TrayNotice
        {
            internal string Title;
            internal string Message;
            internal Action Open;
            internal Func<bool> Prepare;
        }

        private readonly Queue<TrayNotice> trayNotices = new Queue<TrayNotice>();
        private readonly DispatcherTimer noticeTimeout = new DispatcherTimer { Interval = TimeSpan.FromSeconds(25) };
        private TrayNotice activeNotice;

        private void HookTrayNotices()
        {
            tray.BalloonTipClicked += (s, e) => FinishTrayNotice(true);
            tray.BalloonTipClosed += (s, e) => FinishTrayNotice(false);
            noticeTimeout.Tick += (s, e) => FinishTrayNotice(false);
        }

        private void EnqueueTrayNotice(string title, string message, Action open, Func<bool> prepare = null)
        {
            trayNotices.Enqueue(new TrayNotice { Title = title, Message = message, Open = open, Prepare = prepare });
            ShowNextTrayNotice();
        }

        private void ShowNextTrayNotice()
        {
            if (quitting || activeNotice != null) return;
            while (trayNotices.Count > 0)
            {
                activeNotice = trayNotices.Dequeue();
                if (activeNotice.Prepare != null && !activeNotice.Prepare())
                {
                    activeNotice = null;
                    continue;
                }
                tray.ShowBalloonTip(10000, activeNotice.Title, activeNotice.Message, Forms.ToolTipIcon.None);
                noticeTimeout.Start();
                break;
            }
        }

        private void FinishTrayNotice(bool clicked)
        {
            var previous = activeNotice;
            if (previous == null) return;
            activeNotice = null;
            noticeTimeout.Stop();
            Dispatcher.BeginInvoke(new Action(ShowNextTrayNotice), DispatcherPriority.Background);
            if (clicked) previous.Open();
        }
    }
}
