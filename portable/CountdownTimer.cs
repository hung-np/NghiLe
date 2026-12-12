using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace NghiLe
{
    public enum TimerState { Ready, Running, Paused, Finished }

    public sealed class TimerSession
    {
        internal const double MinimumScale = .6;

        internal const int MaximumSeconds = 999 * 3600 + 59 * 60 + 59;
        internal const int DefaultSeconds = 30 * 60;
        internal const string DefaultName = "Hẹn giờ";
        internal const int MaxNameLength = 48;
        internal const int DefaultFocusMinutes = 25;
        internal const int DefaultRestMinutes = 5;
        internal const int MaximumPhaseMinutes = 240;
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool ChainEnabled { get; set; }
        public TimerStage[] Stages { get; set; }
        public int StageIndex { get; set; }
        public TimerSchedule Schedule { get; set; }
        public long CalendarTargetUtcTicks { get; set; }
        public int[] WarningMinutes { get; set; }
        public int[] DeliveredWarningMinutes { get; set; }
        public TimerSound Sound { get; set; }
        public long PhaseStartedUtcTicks { get; set; }
        public int PlannedSeconds { get; set; }
        public int DurationSeconds { get; set; }
        public int CountdownSeconds { get; set; }
        public bool FocusMode { get; set; }
        public int FocusMinutes { get; set; }
        public int RestMinutes { get; set; }
        public bool AutoAdvance { get; set; }
        public bool RestPhase { get; set; }
        public string[] PendingAlerts { get; set; }
        public TimerState State { get; set; }
        public long DeadlineUtcTicks { get; set; }
        public long PausedTicks { get; set; }
        public double? X { get; set; }
        public double? Y { get; set; }
        public double Scale { get; set; }
        public bool Compact { get; set; }
        public double? CompactWidth { get; set; }
        public double? CompactHeight { get; set; }
        public bool Visible { get; set; }

        public TimerSession()
        {
            DurationSeconds = DefaultSeconds;
            FocusMinutes = DefaultFocusMinutes;
            RestMinutes = DefaultRestMinutes;
            Scale = 1;
        }

        internal static string CleanName(string name)
        {
            name = (name ?? "").Trim();
            return name.Length <= MaxNameLength ? name : name.Substring(0, MaxNameLength).TrimEnd();
        }

        internal static bool ValidPhase(int minutes)
        {
            return minutes >= 1 && minutes <= MaximumPhaseMinutes;
        }

        internal TimerSession Copy() { return (TimerSession)MemberwiseClone(); }

        internal static void Normalize(TimerSession session)
        {
            if (session == null) return;
            if (session.Id == Guid.Empty) session.Id = Guid.NewGuid();
            if (!TimerSchedule.ValidTicks(session.CalendarTargetUtcTicks)) session.CalendarTargetUtcTicks = 0;
            if (session.DurationSeconds < 1 || (session.CalendarTargetUtcTicks == 0 && session.DurationSeconds > MaximumSeconds))
                session.DurationSeconds = DefaultSeconds;
            session.Stages = TimerStage.Normalize(session.Stages);
            session.ChainEnabled = session.ChainEnabled && session.Stages.Length > 0;
            session.StageIndex = Math.Max(0, Math.Min(session.StageIndex, session.Stages.Length - 1));
            if (session.ChainEnabled) session.FocusMode = false;
            session.Schedule = TimerSchedule.Normalize(session.Schedule);
            session.WarningMinutes = CountdownTimer.NormalizeWarnings(session.WarningMinutes);
            session.DeliveredWarningMinutes = CountdownTimer.NormalizeWarnings(session.DeliveredWarningMinutes);
            if (!Enum.IsDefined(typeof(TimerSound), session.Sound)) session.Sound = TimerSound.Default;
            if (!TimerSchedule.ValidTicks(session.PhaseStartedUtcTicks)) session.PhaseStartedUtcTicks = 0;
            if (session.PlannedSeconds < 1) session.PlannedSeconds = session.DurationSeconds;
            session.Name = CleanName(session.Name);
            if (session.Name.Length == 0) session.Name = DefaultName;
            if (session.CountdownSeconds < 1 || session.CountdownSeconds > MaximumSeconds)
                session.CountdownSeconds = session.FocusMode || session.ChainEnabled || session.CalendarTargetUtcTicks != 0
                    ? DefaultSeconds : session.DurationSeconds;
            if (!ValidPhase(session.FocusMinutes)) session.FocusMinutes = DefaultFocusMinutes;
            if (!ValidPhase(session.RestMinutes)) session.RestMinutes = DefaultRestMinutes;
            if (!session.FocusMode) session.RestPhase = false;
            session.PendingAlerts = (session.PendingAlerts ?? new string[0])
                .Where(label => !string.IsNullOrWhiteSpace(label)).ToArray();
            if (!ValidCoordinate(session.X) || !ValidCoordinate(session.Y)) session.X = session.Y = null;
            session.Scale = WidgetSize.Clamp(session.Scale, MinimumScale);
            if (!ValidCoordinate(session.CompactWidth) || !ValidCoordinate(session.CompactHeight) ||
                session.CompactWidth <= 0 || session.CompactHeight <= 0)
                session.CompactWidth = session.CompactHeight = null;
            switch (session.State)
            {
                case TimerState.Running:
                case TimerState.Finished:
                    if (session.DeadlineUtcTicks > 0 && session.DeadlineUtcTicks <= DateTime.MaxValue.Ticks) return;
                    break;
                case TimerState.Paused:
                    if (session.PausedTicks > 0 && session.PausedTicks <= TimeSpan.FromSeconds(session.DurationSeconds).Ticks) return;
                    break;
            }
            session.State = TimerState.Ready;
        }

        private static bool ValidCoordinate(double? value)
        {
            return value.HasValue && Math.Abs(value.Value) < int.MaxValue;
        }
    }

    internal sealed partial class CountdownTimer : IDisposable
    {
        private readonly Func<DateTime> utcNow;
        private readonly DispatcherTimer tick = new DispatcherTimer();
        private DateTime deadline;
        private TimeSpan remaining;

        internal TimerSession Profile { get; private set; }
        internal TimeSpan Duration { get; private set; }
        internal string PhaseName
        {
            get
            {
                if (IsCalendarCountdown) return "Đếm tới sự kiện";
                if (HasChain) return CurrentStage.Name;
                if (Profile.FocusMode) return Profile.RestPhase ? "Nghỉ" : "Tập trung";
                return "";
            }
        }
        internal string Label { get { return PhaseName.Length > 0 ? Profile.Name + " · " + PhaseName : Profile.Name; } }
        internal bool CanToggle { get { return !IsCalendarCountdown || State == TimerState.Finished; } }
        internal bool CanExtend { get { return (State == TimerState.Running || State == TimerState.Paused) &&
            !IsCalendarCountdown && Duration.TotalSeconds < TimerSession.MaximumSeconds; } }
        internal string PrimaryAction
        {
            get
            {
                if (!CanToggle) return "Đếm tới giờ sự kiện";
                if (IsCalendarCountdown) return "Đặt lại";
                if (State == TimerState.Running) return "Tạm dừng";
                if (State == TimerState.Finished && HasNextStage) return "Chạy chặng kế tiếp";
                if (State == TimerState.Paused) return "Tiếp tục";
                if (State == TimerState.Finished) return Profile.FocusMode ? (Profile.RestPhase ? "Bắt đầu tập trung" : "Bắt đầu nghỉ") : "Bắt đầu lại";
                return "Bắt đầu";
            }
        }
        internal TimerState State { get; private set; }
        internal int Seconds { get; private set; }
        internal long OvertimeSeconds { get; private set; }
        internal string DisplayTime
        {
            get
            {
                long value = State == TimerState.Finished ? OvertimeSeconds : Seconds;
                return string.Format(CultureInfo.InvariantCulture, "{0}{1:00}:{2:00}:{3:00}",
                    State == TimerState.Finished ? "+" : "", value / 3600, value / 60 % 60, value % 60);
            }
        }
        internal double Progress { get { return Math.Max(0, Math.Min(1, 1 - Seconds / Duration.TotalSeconds)); } }
        internal bool CanStartNew { get { return State == TimerState.Ready || State == TimerState.Finished; } }
        internal event Action Changed;
        internal event Action SessionChanged;
        internal event Action Finished;

        internal CountdownTimer(Func<DateTime> clock = null, TimerSession session = null, bool deferTracking = false)
        {
            utcNow = clock ?? (() => DateTime.UtcNow);
            Profile = session == null ? new TimerSession() : session.Copy();
            TimerSession.Normalize(Profile);
            Duration = TimeSpan.FromSeconds(Profile.DurationSeconds);
            remaining = Duration;
            Seconds = (int)Duration.TotalSeconds;
            tick.Tick += (s, e) => Refresh();

            State = Profile.State;
            if (State == TimerState.Paused)
            {
                remaining = TimeSpan.FromTicks(Profile.PausedTicks);
                Seconds = (int)Math.Ceiling(remaining.TotalSeconds);
            }
            if (State == TimerState.Running || State == TimerState.Finished)
                deadline = new DateTime(Profile.DeadlineUtcTicks, DateTimeKind.Utc);
            if (!deferTracking) ResumeTracking();
        }

        internal void ResumeTracking()
        {
            if (State != TimerState.Running && State != TimerState.Finished) return;
            Refresh();
            tick.Start();
        }

        internal void SaveTo(TimerSession session)
        {
            session.DurationSeconds = (int)Duration.TotalSeconds;
            session.State = State;
            session.DeadlineUtcTicks = State == TimerState.Running || State == TimerState.Finished ? deadline.Ticks : 0;
            session.PausedTicks = State == TimerState.Paused ? remaining.Ticks : 0;
        }

        internal void SetName(string name)
        {
            name = TimerSession.CleanName(name);
            if (name.Length == 0 || name == Profile.Name) return;
            Profile.Name = name;
            PublishSession();
        }

        internal void ConfigureFocus(bool enabled, int focusMinutes, int restMinutes, bool autoAdvance)
        {
            if (!TimerSession.ValidPhase(focusMinutes) || !TimerSession.ValidPhase(restMinutes)) return;
            bool modeChanged = enabled != Profile.FocusMode;
            if (IsCalendarCountdown || (modeChanged && !CanStartNew)) return;
            if (enabled) Profile.ChainEnabled = false;
            Profile.FocusMode = enabled;
            Profile.FocusMinutes = focusMinutes;
            Profile.RestMinutes = restMinutes;
            Profile.AutoAdvance = autoAdvance;
            if (modeChanged || (enabled && State == TimerState.Ready)) Reset();
            else PublishSession();
        }

        private TimeSpan PhaseDuration()
        {
            return TimeSpan.FromMinutes(Profile.RestPhase ? Profile.RestMinutes : Profile.FocusMinutes);
        }

        internal void ExtendOneMinute()
        {
            if (!CanExtend) return;
            if (State == TimerState.Running)
            {
                var previousDeadline = deadline;
                Refresh();
                if (!CanExtend || deadline != previousDeadline) return;
            }
            var extension = TimeSpan.FromSeconds(Math.Min(60, TimerSession.MaximumSeconds - Duration.TotalSeconds));
            Duration += extension;
            remaining += extension;
            if (State == TimerState.Running)
            {
                deadline = deadline.Add(extension);
                ScheduleBoundary(deadline - utcNow());
            }
            PublishSession();
        }

        internal void SetDuration(TimeSpan duration)
        {
            if (Profile.FocusMode || HasChain || IsCalendarCountdown || duration.TotalSeconds < 1 || duration.TotalSeconds > TimerSession.MaximumSeconds) return;
            Profile.CountdownSeconds = (int)duration.TotalSeconds;
            Duration = remaining = duration;
            if (State == TimerState.Running)
            {
                BeginStage(utcNow());
            }
            if (State == TimerState.Finished)
            {
                State = TimerState.Ready;
                tick.Stop();
            }
            PublishSession();
        }

        internal void Toggle()
        {
            if (!CanToggle) return;
            if (IsCalendarCountdown)
            {
                ClearCalendarTarget();
                return;
            }
            if (State == TimerState.Running)
            {
                var previousDeadline = deadline;
                Refresh();
                if (State != TimerState.Running || deadline != previousDeadline) return;
                State = TimerState.Paused;
                tick.Stop();
                PublishSession();
                return;
            }

            if (State == TimerState.Finished)
            {
                if (HasChain) AdvanceChain();
                else
                {
                    if (Profile.FocusMode) Profile.RestPhase = !Profile.RestPhase;
                    Duration = Profile.FocusMode ? PhaseDuration() : TimeSpan.FromSeconds(Profile.CountdownSeconds);
                }
            }
            if (State == TimerState.Paused) StartAt(utcNow());
            else BeginStage(utcNow());
            PublishSession();
        }

        private void StartAt(DateTime now)
        {
            deadline = now.Add(remaining);
            State = TimerState.Running;
            ScheduleBoundary(remaining);
            tick.Start();
        }

        internal void Reset()
        {
            var now = utcNow();
            if (State == TimerState.Running || State == TimerState.Paused)
            {
                var left = State == TimerState.Running ? deadline - now : remaining;
                RecordFocus(now, false, left > TimeSpan.Zero ? left : TimeSpan.Zero);
            }
            tick.Stop();
            State = TimerState.Ready;
            if (IsCalendarCountdown && Profile.Schedule != null)
                Profile.Schedule.LastUtcTicks = Profile.CalendarTargetUtcTicks;
            Profile.CalendarTargetUtcTicks = 0;
            Profile.PhaseStartedUtcTicks = 0;
            Profile.StageIndex = 0;
            Profile.RestPhase = false;
            Duration = HasChain ? TimeSpan.FromSeconds(CurrentStage.Seconds) :
                Profile.FocusMode ? PhaseDuration() : TimeSpan.FromSeconds(Profile.CountdownSeconds);
            remaining = Duration;
            PublishSession();
        }

        internal void Refresh()
        {
            if (State != TimerState.Running && State != TimerState.Finished) return;
            var now = utcNow();
            var delta = deadline - now;
            if (State == TimerState.Finished)
            {
                ScheduleBoundary(delta);
                long overtime = Math.Max(0, (long)Math.Floor(-delta.TotalSeconds));
                if (Seconds == 0 && overtime == OvertimeSeconds) return;
                remaining = TimeSpan.Zero;
                OvertimeSeconds = overtime;
                Publish();
                return;
            }
            if (delta <= TimeSpan.Zero)
            {
                RecordFocus(deadline, true, TimeSpan.Zero);
                Profile.PendingAlerts = Profile.PendingAlerts.Concat(new[] { Label }).ToArray();
                if (!IsCalendarCountdown && HasNextStage && CurrentStage.AutoNext)
                {
                    AdvanceChain();
                    BeginStage(now);
                }
                else if (!IsCalendarCountdown && Profile.FocusMode && Profile.AutoAdvance)
                {
                    Profile.RestPhase = !Profile.RestPhase;
                    Duration = PhaseDuration();
                    BeginStage(now);
                }
                else
                {
                    remaining = TimeSpan.Zero;
                    State = TimerState.Finished;
                    OvertimeSeconds = (long)Math.Floor(-delta.TotalSeconds);
                    ScheduleBoundary(delta);
                }
                PublishSession();
                if (Finished != null) Finished();
                return;
            }

            ScheduleBoundary(delta);
            remaining = delta < Duration ? delta : Duration;
            CheckWarnings(delta);
            if (Seconds != (int)Math.Ceiling(remaining.TotalSeconds)) Publish();
        }

        private void ScheduleBoundary(TimeSpan delta)
        {
            const long second = TimeSpan.TicksPerSecond;
            long ticks = State == TimerState.Finished
                ? second - Math.Max(0, -delta.Ticks) % second
                : (delta.Ticks - 1) % second + 1;
            tick.Interval = TimeSpan.FromMilliseconds(Math.Ceiling((double)ticks / TimeSpan.TicksPerMillisecond));
        }

        private void PublishSession()
        {
            if (State != TimerState.Finished) OvertimeSeconds = 0;
            Publish();
            if (SessionChanged != null) SessionChanged();
        }

        private void Publish()
        {
            Seconds = (int)Math.Ceiling(remaining.TotalSeconds);
            if (Changed != null) Changed();
        }

        internal static bool Check()
        {
            var now = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            using (var timer = new CountdownTimer(() => now))
            {
                int completions = 0;
                timer.Finished += () => completions++;
                timer.SetDuration(TimeSpan.FromHours(7));
                if (timer.Seconds != 25200 || timer.State != TimerState.Ready) return false;
                timer.Toggle();
                now = now.AddMinutes(10);
                timer.SetDuration(TimeSpan.FromMinutes(30));
                if (timer.Seconds != 1800 || timer.State != TimerState.Running) return false;
                now = now.AddSeconds(60.5);
                timer.Toggle();
                if (timer.Seconds != 1740 || timer.State != TimerState.Paused) return false;
                now = now.AddHours(1);
                timer.Refresh();
                if (timer.Seconds != 1740) return false;
                timer.SetDuration(TimeSpan.FromMinutes(3));
                if (timer.Seconds != 180 || timer.State != TimerState.Paused) return false;
                timer.Toggle();
                now = now.AddSeconds(180);
                timer.Refresh();
                timer.Refresh();
                if (timer.Seconds != 0 || timer.State != TimerState.Finished || completions != 1) return false;
                timer.Reset();
                return timer.State == TimerState.Ready && timer.Seconds == 180 && CheckRestore() && CheckFocusAndExtension();
            }
        }

        private static bool CheckRestore()
        {
            var now = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var session = new TimerSession();
            using (var timer = new CountdownTimer(() => now))
            {
                timer.SetDuration(TimeSpan.FromMinutes(1));
                timer.Toggle();
                timer.SaveTo(session);
            }
            now = now.AddSeconds(25);
            using (var resumed = new CountdownTimer(() => now, session))
            {
                if (resumed.State != TimerState.Running || resumed.DisplayTime != "00:00:35") return false;
                now = now.AddMilliseconds(250);
                resumed.Toggle();
                resumed.SaveTo(session);
            }
            now = now.AddMinutes(10);
            using (var resumed = new CountdownTimer(() => now, session))
            {
                if (resumed.State != TimerState.Paused || resumed.DisplayTime != "00:00:35") return false;
                resumed.Toggle();
                now = now.AddMilliseconds(34750);
                resumed.Refresh();
                if (resumed.DisplayTime != "+00:00:00") return false;
                now = now.AddSeconds(138);
                resumed.Refresh();
                if (resumed.DisplayTime != "+00:02:18" || resumed.Progress != 1) return false;
                resumed.SaveTo(session);
            }
            now = now.AddHours(1);
            using (var resumed = new CountdownTimer(() => now, session))
            {
                if (resumed.State != TimerState.Finished || resumed.DisplayTime != "+01:02:18") return false;
            }

            session.State = TimerState.Running;
            using (var resumed = new CountdownTimer(() => now, session))
            {
                if (resumed.State != TimerState.Finished || resumed.DisplayTime != "+01:02:18") return false;
                resumed.Toggle();
                if (resumed.State != TimerState.Running || resumed.DisplayTime != "00:01:00") return false;
            }

            session.DeadlineUtcTicks = -1;
            using (var resumed = new CountdownTimer(() => now, session))
            {
                return resumed.State == TimerState.Ready && resumed.DisplayTime == "00:01:00";
            }
        }

        private static bool CheckFocusAndExtension()
        {
            var now = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            TimerSession saved;
            using (var focus = new CountdownTimer(() => now))
            using (var other = new CountdownTimer(() => now))
            {
                focus.SetName("Đọc sách");
                focus.ConfigureFocus(true, 2, 1, false);
                focus.Toggle();
                other.SetName("Pha trà");
                other.SetDuration(TimeSpan.FromMinutes(3));
                other.Toggle();
                now = now.AddSeconds(30);
                focus.ExtendOneMinute();
                other.Refresh();
                if (focus.Seconds != 150 || other.Seconds != 150) return false;
                focus.Toggle();
                focus.ExtendOneMinute();
                if (focus.State != TimerState.Paused || focus.Seconds != 210) return false;
                now = now.AddMinutes(4);
                focus.Toggle();
                other.Refresh();
                if (other.State != TimerState.Finished || focus.Seconds != 210 ||
                    !other.Profile.PendingAlerts.SequenceEqual(new[] { "Pha trà" })) return false;
                now = now.AddSeconds(210);
                focus.Refresh();
                focus.Refresh();
                if (focus.State != TimerState.Finished || focus.Profile.RestPhase ||
                    !focus.Profile.PendingAlerts.SequenceEqual(new[] { "Đọc sách · Tập trung" })) return false;
                focus.Toggle();
                if (!focus.Profile.RestPhase || focus.Seconds != 60) return false;
                focus.ConfigureFocus(true, 3, 2, true);
                if (focus.Seconds != 60) return false;
                saved = focus.Profile.Copy();
                saved.PendingAlerts = new string[0];
                focus.SaveTo(saved);
            }

            now = now.AddHours(3);
            using (var restored = new CountdownTimer(() => now, saved, true))
            {
                int alerts = 0;
                restored.Finished += () => alerts++;
                restored.ResumeTracking();
                restored.Refresh();
                if (restored.State != TimerState.Running || restored.Profile.RestPhase || restored.Seconds != 180 ||
                    alerts != 1 || !restored.Profile.PendingAlerts.SequenceEqual(new[] { "Đọc sách · Nghỉ" })) return false;
                restored.Reset();
                restored.ConfigureFocus(false, 3, 2, true);
                return restored.State == TimerState.Ready && restored.Seconds == TimerSession.DefaultSeconds;
            }
        }

        public void Dispose() { tick.Stop(); }
    }

    internal sealed class TimerReadout : StackPanel
    {
        private readonly CountdownTimer timer;
        private readonly TextBlock digits;
        private readonly TextBlock status;
        private readonly Button primary;
        private readonly Button reset;
        private readonly bool compact;
        private readonly TextBlock primaryLabel;
        private readonly Path arc;
        private double paintedProgress = -1;

        internal TimerReadout(CountdownTimer timer, FrameworkElement theme, bool compact, Action toggle)
        {
            this.timer = timer;
            this.compact = compact;
            digits = new TextBlock
            {
                FontFamily = Widget.CounterFont, FontSize = 43,
                TextAlignment = TextAlignment.Center
            };
            digits.SetResourceReference(TextBlock.ForegroundProperty, "PanelInk");
            Typography.SetNumeralAlignment(digits, FontNumeralAlignment.Tabular);
            status = new TextBlock
            {
                Height = 22, FontSize = 13, TextAlignment = TextAlignment.Center
            };
            status.SetResourceReference(TextBlock.ForegroundProperty, "PanelGold");
            AutomationProperties.SetLiveSetting(status, AutomationLiveSetting.Polite);
            var numbers = new Viewbox { Child = digits, StretchDirection = StretchDirection.DownOnly,
                HorizontalAlignment = HorizontalAlignment.Center };
            if (compact)
            {
                Children.Add(numbers);
                Children.Add(status);
            }
            else
            {
                numbers.MaxWidth = 172;
                var dial = new Grid { Width = 216, Height = 216, HorizontalAlignment = HorizontalAlignment.Center };
                dial.Children.Add(DialOutline(205, 6, .19));
                dial.Children.Add(DialOutline(183, 1, .24));
                dial.Children.Add(DialTicks());
                arc = new Path
                {
                    StrokeThickness = 6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
                    IsHitTestVisible = false
                };
                arc.SetResourceReference(Shape.StrokeProperty, "PanelGold");
                dial.Children.Add(arc);
                var reading = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
                reading.Children.Add(numbers);
                reading.Children.Add(status);
                dial.Children.Add(reading);
                Children.Add(dial);
            }

            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, compact ? 6 : 10, 0, 0) };
            primary = ActionButton(theme, "", 44, true);
            primary.FontSize = 19;
            primary.Click += (s, e) => toggle();
            reset = ActionButton(theme, "↺", 44);
            reset.FontSize = 21;
            reset.Click += (s, e) => timer.Reset();
            AutomationProperties.SetName(reset, "Đặt lại");
            reset.ToolTip = "Đặt lại về thời lượng đã chọn";
            if (compact)
            {
                reset.Margin = new Thickness(8, 0, 0, 0);
                actions.Children.Add(primary);
                actions.Children.Add(reset);
            }
            else
            {
                var round = (Style)theme.FindResource("TimerRoundAction");
                primary.Style = reset.Style = round;
                primary.Width = reset.Width = primary.Height = reset.Height = 44;
                primaryLabel = ActionLabel("");
                actions.Children.Add(LabeledAction(primary, primaryLabel));
                actions.Children.Add(LabeledAction(reset, ActionLabel("Đặt lại")));
            }
            Children.Add(actions);
            Refresh();
        }

        private static Ellipse DialOutline(double size, double thickness, double opacity)
        {
            var outline = new Ellipse { Width = size, Height = size, StrokeThickness = thickness, Opacity = opacity,
                IsHitTestVisible = false };
            outline.SetResourceReference(Shape.StrokeProperty, "PanelGold");
            return outline;
        }

        private static Path DialTicks()
        {
            const double center = 108;
            var geometry = new StreamGeometry();
            using (var marks = geometry.Open())
            {
                for (int i = 0; i < 12; i++)
                {
                    double angle = i * Math.PI / 6;
                    double x = Math.Sin(angle), y = -Math.Cos(angle);
                    double inner = i % 3 == 0 ? 79 : 83;
                    marks.BeginFigure(new Point(center + x * inner, center + y * inner), false, false);
                    marks.LineTo(new Point(center + x * 87, center + y * 87), true, false);
                }
            }
            geometry.Freeze();
            var ticks = new Path { Data = geometry, StrokeThickness = 1, StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round, Opacity = .48, IsHitTestVisible = false };
            ticks.SetResourceReference(Shape.StrokeProperty, "PanelGold");
            return ticks;
        }

        private static TextBlock ActionLabel(string text)
        {
            var label = new TextBlock { Text = text, FontSize = 12, TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0) };
            label.SetResourceReference(TextBlock.ForegroundProperty, "PanelInk");
            return label;
        }

        private static StackPanel LabeledAction(Button button, TextBlock label)
        {
            var stack = new StackPanel { Width = 82 };
            button.HorizontalAlignment = HorizontalAlignment.Center;
            stack.Children.Add(button);
            stack.Children.Add(label);
            return stack;
        }

        private void PaintProgress(double progress)
        {
            if (arc == null || progress == paintedProgress) return;
            paintedProgress = progress;
            const double center = 108;
            const double radius = 99.5;
            if (progress == 0) { arc.Data = Geometry.Empty; return; }
            if (progress == 1) { arc.Data = new EllipseGeometry(new Point(center, center), radius, radius); return; }
            double angle = progress * 2 * Math.PI;
            var path = new StreamGeometry();
            using (var context = path.Open())
            {
                context.BeginFigure(new Point(center, center - radius), false, false);
                context.ArcTo(new Point(center + Math.Sin(angle) * radius, center - Math.Cos(angle) * radius),
                    new Size(radius, radius), 0, progress > .5, SweepDirection.Clockwise, true, false);
            }
            path.Freeze();
            arc.Data = path;
        }

        internal bool CanStart { set { primary.IsEnabled = value; } }

        internal void Refresh()
        {
            digits.Text = timer.DisplayTime;

            bool running = timer.State == TimerState.Running;
            bool paused = timer.State == TimerState.Paused;
            bool finished = timer.State == TimerState.Finished;
            string action = timer.PrimaryAction;
            string message = finished ? "Hết giờ" : paused ? "Đã tạm dừng" : compact ? "" : running ? "Đang đếm" : "Sẵn sàng";
            if (timer.PhaseName.Length > 0)
                message = string.IsNullOrEmpty(message) ? timer.PhaseName : timer.PhaseName + " · " + message;
            PaintProgress(timer.Progress);
            if (status.Text != message)
            {
                status.Text = message;
                if (message.Length > 0)
                {
                    var peer = UIElementAutomationPeer.FromElement(status);
                    if (peer != null) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
                }
            }
            primary.Content = running ? "Ⅱ" : "▶";
            if (primaryLabel != null) primaryLabel.Text = action;
            AutomationProperties.SetName(primary, action);
            primary.IsEnabled = timer.CanToggle;
            primary.ToolTip = action;
            reset.IsEnabled = timer.State != TimerState.Ready;
        }

        internal static Button ActionButton(FrameworkElement theme, string text, double width, bool primary = false)
        {
            var button = new Button
            {
                Style = (Style)theme.FindResource(primary ? (object)"PanelPrimary" : typeof(Button)),
                Content = text, MinWidth = width, MinHeight = 38, FontSize = 14
            };
            button.SetResourceReference(Control.BackgroundProperty, primary ? "PanelGold" : "PanelField");
            button.SetResourceReference(Control.ForegroundProperty, primary ? "PanelOnGold" : "PanelInk");
            button.SetResourceReference(Control.BorderBrushProperty, primary ? "PanelGold" : "PanelLine");
            return button;
        }
    }

    internal sealed class TimerSettingsPage : StackPanel
    {
        private readonly CountdownTimer timer;
        private readonly TextBox[] fields = new TextBox[3];
        private readonly TextBlock error;
        private readonly TimerReadout readout;
        private readonly Button apply;
        private readonly StackPanel durationControls;
        private readonly StackPanel focusControls;
        private readonly Button modeButton;
        private readonly TextBox focusMinutes;
        private readonly TextBox restMinutes;
        private readonly CheckBox autoAdvance;
        private readonly Button applyFocus;
        private readonly Button skipStage;
        private readonly TimerPresetEditor presetEditor;
        private TimeSpan? draft;
        private bool hasChanges;
        private bool fillingFields;

        internal TimerSettingsPage(CountdownTimer timer, FrameworkElement theme, ResourceDictionary palette,
            Action<bool> showWidget, Func<TimerPreset[]> loadPresets, Action<TimerPreset[]> savePresets)
        {
            this.timer = timer;
            readout = new TimerReadout(timer, theme, false, Toggle);
            readout.Margin = new Thickness(0, 4, 0, 4);
            var panel = new Grid();
            panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            panel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            panel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            panel.Children.Add(readout);
            var face = new Border
            {
                Child = panel, MaxWidth = 680, Padding = new Thickness(16),
                CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1)
            };
            face.Resources.MergedDictionaries.Add(palette);
            face.SetResourceReference(Border.BackgroundProperty, "TimerFaceBackground");
            face.SetResourceReference(Border.BorderBrushProperty, "PanelLine");
            Children.Add(face);

            var controls = new StackPanel { MaxWidth = 274 };
            var durationPanel = new Border
            {
                Child = controls, CornerRadius = new CornerRadius(12), Padding = new Thickness(12),
                BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };
            durationPanel.SetResourceReference(Border.BackgroundProperty, "PanelField");
            durationPanel.SetResourceReference(Border.BorderBrushProperty, "PanelLine");
            Grid.SetColumn(durationPanel, 1);
            panel.Children.Add(durationPanel);
            panel.SizeChanged += (s, e) =>
            {
                bool stacked = e.NewSize.Width < 438;
                Grid.SetRow(durationPanel, stacked ? 1 : 0);
                Grid.SetColumn(durationPanel, stacked ? 0 : 1);
                Grid.SetColumnSpan(durationPanel, stacked ? 2 : 1);
                Grid.SetColumnSpan(readout, stacked ? 2 : 1);
                durationPanel.Margin = stacked ? new Thickness(0, 16, 0, 0) : new Thickness(6, 0, 0, 0);
            };

            modeButton = TimerReadout.ActionButton(theme, "", 0);
            modeButton.MinHeight = 30;
            modeButton.FontSize = 13;
            modeButton.Name = "TimerModeButton";
            modeButton.HorizontalAlignment = HorizontalAlignment.Left;
            ToolTipService.SetShowOnDisabled(modeButton, true);
            modeButton.Click += (s, e) =>
            {
                var profile = timer.Profile;
                timer.ConfigureFocus(!profile.FocusMode, profile.FocusMinutes, profile.RestMinutes, profile.AutoAdvance);
                FillFields();
                FillFocusFields();
            };
            controls.Children.Add(modeButton);
            skipStage = TimerReadout.ActionButton(theme, "Bỏ qua chặng", 0);
            skipStage.MinHeight = 30;
            skipStage.FontSize = 13;
            skipStage.HorizontalAlignment = HorizontalAlignment.Left;
            skipStage.Margin = new Thickness(0, 6, 0, 0);
            skipStage.Click += (s, e) => timer.SkipStage();
            controls.Children.Add(skipStage);

            durationControls = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            controls.Children.Add(durationControls);
            var heading = new TextBlock { Text = "Thời lượng", FontFamily = Widget.DisplayFont, FontSize = 20 };
            heading.SetResourceReference(TextBlock.ForegroundProperty, "PanelInk");
            durationControls.Children.Add(heading);
            var units = new Grid { Margin = new Thickness(0, 7, 0, 0) };
            var labels = new[] { "Giờ", "Phút", "Giây" };
            var names = new[] { "TimerHours", "TimerMinutes", "TimerSeconds" };
            for (int i = 0; i < fields.Length; i++)
            {
                units.ColumnDefinitions.Add(new ColumnDefinition());
                var column = new StackPanel { Margin = new Thickness(i == 0 ? 0 : 5, 0, i == 2 ? 0 : 5, 0) };
                var input = new TextBox
                {
                    Name = names[i], Height = 36,
                    MaxLength = i == 0 ? 3 : 2, TextAlignment = TextAlignment.Center,
                    FontFamily = Widget.CounterFont, FontSize = 18, Style = (Style)theme.FindResource("SettingsTextInput")
                };
                input.SetResourceReference(Control.BorderBrushProperty, "PanelLine");
                input.SetResourceReference(Control.BackgroundProperty, "PanelSelected");
                input.SetResourceReference(Control.ForegroundProperty, "PanelInk");
                input.SetResourceReference(TextBox.CaretBrushProperty, "PanelInk");
                fields[i] = input;
                AutomationProperties.SetName(input, labels[i]);
                input.GotKeyboardFocus += (s, e) => input.SelectAll();
                input.PreviewMouseLeftButtonDown += (s, e) =>
                {
                    if (input.IsKeyboardFocusWithin || !input.Focus()) return;
                    e.Handled = true;
                };
                input.TextChanged += (s, e) =>
                {
                    if (fillingFields) return;
                    hasChanges = true;
                    ValidateDraft();
                };
                input.KeyDown += (s, e) =>
                {
                    if (e.Key != Key.Enter) return;
                    e.Handled = true;
                    if (apply.IsEnabled) Commit(draft.Value);
                };
                column.Children.Add(new Label
                {
                    Content = labels[i], Target = input, HorizontalAlignment = HorizontalAlignment.Center,
                    Padding = new Thickness(2, 0, 2, 5), FontSize = 12,
                    Foreground = (Brush)theme.FindResource("PanelMuted")
                });
                column.Children.Add(input);
                Grid.SetColumn(column, i);
                units.Children.Add(column);
            }
            durationControls.Children.Add(units);
            apply = TimerReadout.ActionButton(theme, "Áp dụng", 88, true);
            apply.MinHeight = 32;
            apply.HorizontalAlignment = HorizontalAlignment.Right;
            apply.Margin = new Thickness(0, 8, 0, 0);
            apply.Click += (s, e) => Commit(draft.Value);
            durationControls.Children.Add(apply);

            var presets = new Grid { Margin = new Thickness(0, 11, 0, 0) };
            foreach (int minutes in new[] { 5, 30, 60 })
            {
                int index = presets.Children.Count;
                presets.ColumnDefinitions.Add(new ColumnDefinition());
                var preset = TimerReadout.ActionButton(theme, minutes == 60 ? "1 giờ" : minutes + " phút", 0);
                preset.MinHeight = 30;
                preset.FontSize = 12;
                preset.Margin = new Thickness(index == 0 ? 0 : 4, 0, index == 2 ? 0 : 4, 0);
                preset.Click += (s, e) => Commit(TimeSpan.FromMinutes(minutes));
                Grid.SetColumn(preset, index);
                presets.Children.Add(preset);
            }
            durationControls.Children.Add(presets);
            error = new TextBlock
            {
                FontSize = 12, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0), Foreground = (Brush)theme.FindResource("PanelError"),
                Visibility = Visibility.Collapsed
            };
            AutomationProperties.SetLiveSetting(error, AutomationLiveSetting.Polite);
            durationControls.Children.Add(error);
            presetEditor = new TimerPresetEditor(theme, loadPresets, savePresets, () => draft,
                preset => { timer.SetName(preset.Name); Commit(TimeSpan.FromSeconds(preset.Seconds)); });
            durationControls.Children.Add(presetEditor);

            focusControls = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            controls.Children.Add(focusControls);
            var stages = new Grid();
            stages.ColumnDefinitions.Add(new ColumnDefinition());
            stages.ColumnDefinitions.Add(new ColumnDefinition());
            focusMinutes = AddPhaseField(stages, theme, 0, "Tập trung (phút)");
            restMinutes = AddPhaseField(stages, theme, 1, "Nghỉ (phút)");
            focusControls.Children.Add(stages);
            autoAdvance = new CheckBox { Content = "Tự chuyển chặng", Margin = new Thickness(0, 9, 0, 0) };
            autoAdvance.SetResourceReference(Control.ForegroundProperty, "PanelInk");
            focusControls.Children.Add(autoAdvance);
            applyFocus = TimerReadout.ActionButton(theme, "Lưu chu kỳ", 0, true);
            applyFocus.MinHeight = 30;
            applyFocus.HorizontalAlignment = HorizontalAlignment.Right;
            applyFocus.Margin = new Thickness(0, 8, 0, 0);
            applyFocus.Click += (s, e) =>
            {
                int focus, rest;
                if (ReadPhaseFields(out focus, out rest))
                    timer.ConfigureFocus(true, focus, rest, autoAdvance.IsChecked == true);
            };
            focusControls.Children.Add(applyFocus);
            var phaseHint = new TextBlock
            {
                Text = "Mỗi chặng từ 1 đến 240 phút. Thời lượng mới áp dụng từ chặng kế tiếp khi đang đếm.",
                FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0)
            };
            phaseHint.SetResourceReference(TextBlock.ForegroundProperty, "PanelInk");
            focusControls.Children.Add(phaseHint);
            focusMinutes.TextChanged += (s, e) => RefreshFocusAction();
            restMinutes.TextChanged += (s, e) => RefreshFocusAction();
            autoAdvance.Checked += (s, e) => RefreshFocusAction();
            autoAdvance.Unchecked += (s, e) => RefreshFocusAction();

            var divider = new Border { Height = 1, Opacity = .54, Margin = new Thickness(0, 13, 0, 11) };
            divider.SetResourceReference(Border.BackgroundProperty, "PanelLine");
            controls.Children.Add(divider);
            var layouts = new Grid();
            layouts.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
            layouts.ColumnDefinitions.Add(new ColumnDefinition());
            var openWidget = TimerReadout.ActionButton(theme, "Mở widget nổi", 0);
            openWidget.MinHeight = 34;
            openWidget.FontSize = 12;
            openWidget.Margin = new Thickness(0, 0, 4, 0);
            openWidget.Click += (s, e) => showWidget(false);
            layouts.Children.Add(openWidget);
            var openCompact = TimerReadout.ActionButton(theme, "Thu gọn", 0);
            openCompact.Name = "OpenCompactTimer";
            openCompact.MinHeight = 34;
            openCompact.FontSize = 12;
            openCompact.Margin = new Thickness(4, 0, 0, 0);
            Grid.SetColumn(openCompact, 1);
            openCompact.ToolTip = "Mở dải hẹn giờ thu gọn";
            openCompact.Click += (s, e) => showWidget(true);
            layouts.Children.Add(openCompact);
            controls.Children.Add(layouts);

            FillFields();
            FillFocusFields();
            Refresh();
            Loaded += (s, e) => { timer.Changed += Refresh; Refresh(); };
            Unloaded += (s, e) => timer.Changed -= Refresh;
        }

        private static TextBox AddPhaseField(Grid stages, FrameworkElement theme, int column, string label)
        {
            var field = new StackPanel { Margin = column == 0 ? new Thickness(0, 0, 5, 0) : new Thickness(5, 0, 0, 0) };
            var input = new TextBox
            {
                Style = (Style)theme.FindResource("SettingsTextInput"),
                Height = 34, MaxLength = 3, TextAlignment = TextAlignment.Center, FontSize = 15
            };
            AutomationProperties.SetName(input, label);
            var caption = new TextBlock { Text = label, FontSize = 12, Margin = new Thickness(0, 0, 0, 4) };
            caption.SetResourceReference(TextBlock.ForegroundProperty, "PanelInk");
            field.Children.Add(caption);
            field.Children.Add(input);
            Grid.SetColumn(field, column);
            stages.Children.Add(field);
            return input;
        }

        private bool ReadPhaseFields(out int focus, out int rest)
        {
            bool validFocus = TryRead(focusMinutes, TimerSession.MaximumPhaseMinutes, out focus);
            bool validRest = TryRead(restMinutes, TimerSession.MaximumPhaseMinutes, out rest);
            return validFocus && validRest && TimerSession.ValidPhase(focus) && TimerSession.ValidPhase(rest);
        }

        private void RefreshFocusAction()
        {
            int focus, rest;
            applyFocus.IsEnabled = ReadPhaseFields(out focus, out rest) &&
                (focus != timer.Profile.FocusMinutes || rest != timer.Profile.RestMinutes ||
                (autoAdvance.IsChecked == true) != timer.Profile.AutoAdvance);
        }

        private void FillFocusFields()
        {
            focusMinutes.Text = timer.Profile.FocusMinutes.ToString(CultureInfo.InvariantCulture);
            restMinutes.Text = timer.Profile.RestMinutes.ToString(CultureInfo.InvariantCulture);
            autoAdvance.IsChecked = timer.Profile.AutoAdvance;
            RefreshFocusAction();
        }

        private void FillFields()
        {
            fillingFields = true;
            var duration = TimeSpan.FromSeconds(timer.Profile.CountdownSeconds);
            fields[0].Text = ((int)duration.TotalHours).ToString("00", CultureInfo.InvariantCulture);
            fields[1].Text = duration.Minutes.ToString("00", CultureInfo.InvariantCulture);
            fields[2].Text = duration.Seconds.ToString("00", CultureInfo.InvariantCulture);
            fillingFields = false;
            hasChanges = false;
            ValidateDraft();
        }

        private static bool TryRead(TextBox input, int max, out int value)
        {
            value = 0;
            return input.Text.Length == 0 ||
                (int.TryParse(input.Text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value <= max);
        }

        private TimeSpan? ReadDraft()
        {
            int hours, minutes, seconds;
            if (!TryRead(fields[0], 999, out hours) || !TryRead(fields[1], 59, out minutes) ||
                !TryRead(fields[2], 59, out seconds)) return null;
            var duration = new TimeSpan(hours, minutes, seconds);
            return duration == TimeSpan.Zero ? (TimeSpan?)null : duration;
        }

        private void ValidateDraft()
        {
            draft = ReadDraft();
            if (presetEditor != null) presetEditor.RefreshSave();
            apply.IsEnabled = hasChanges && draft.HasValue;
            readout.CanStart = timer.CanToggle && (!timer.CanStartNew || draft.HasValue);
            string message = draft.HasValue ? "" : "Nhập thời lượng lớn hơn 0. Phút và giây từ 0 đến 59.";
            if (error.Text == message) return;
            error.Text = message;
            error.Visibility = draft.HasValue ? Visibility.Collapsed : Visibility.Visible;
            var peer = UIElementAutomationPeer.FromElement(error);
            if (!draft.HasValue && peer != null) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }

        private void Commit(TimeSpan duration)
        {
            timer.SetDuration(duration);
            FillFields();
        }

        internal void Toggle()
        {
            if (!timer.Profile.FocusMode && !timer.HasChain && !timer.IsCalendarCountdown && timer.CanStartNew && hasChanges)
            {
                if (!draft.HasValue) return;
                Commit(draft.Value);
            }
            timer.Toggle();
        }

        private void Refresh()
        {
            readout.Refresh();
            bool focusMode = timer.Profile.FocusMode && !timer.IsCalendarCountdown;
            bool showDuration = !focusMode && !timer.HasChain && !timer.IsCalendarCountdown;
            readout.CanStart = timer.CanToggle && (!showDuration || !timer.CanStartNew || draft.HasValue);
            modeButton.Content = focusMode ? "Dùng hẹn giờ thường" : "Dùng chu kỳ tập trung";
            modeButton.Visibility = showDuration || focusMode ? Visibility.Visible : Visibility.Collapsed;
            modeButton.IsEnabled = timer.CanStartNew && !timer.IsCalendarCountdown && !timer.HasChain;
            skipStage.Visibility = timer.HasChain && !timer.IsCalendarCountdown ? Visibility.Visible : Visibility.Collapsed;
            skipStage.IsEnabled = timer.CanSkip;
            modeButton.ToolTip = timer.CanStartNew ? null : "Đặt lại bộ đếm để đổi chế độ";
            durationControls.Visibility = showDuration ? Visibility.Visible : Visibility.Collapsed;
            focusControls.Visibility = focusMode ? Visibility.Visible : Visibility.Collapsed;
            RefreshFocusAction();
        }
    }

    internal sealed class TimerCompactStrip : Border
    {
        internal static readonly Size DesignSize = new Size(246, 42);
        internal const string Instructions = "Kéo giữa dải để di chuyển, kéo cạnh hoặc góc để đổi kích thước. Dùng Ctrl + dấu cộng hoặc dấu trừ để đổi kích thước bằng bàn phím.";
        private readonly CountdownTimer timer;
        private readonly TextBlock label;
        private readonly TextBlock digits;
        private readonly ProgressBar progress;
        private readonly ColumnDefinition actionColumn;
        private readonly StackPanel actions;
        private readonly Button expand;
        private readonly Button primary;
        private readonly MenuItem extend;
        private readonly MenuItem reset;
        private readonly MenuItem skip;

        internal TimerCompactStrip(CountdownTimer timer, FrameworkElement theme, Action restore)
        {
            this.timer = timer;
            UseLayoutRounding = false;
            SetResourceReference(BackgroundProperty, "TimerFaceBackground");
            SetResourceReference(BorderBrushProperty, "PanelLine");

            var inlay = new Border { IsHitTestVisible = false };
            inlay.SetResourceReference(BorderBrushProperty, "TimerFrameInlay");
            ApplyFrameSize(inlay, DesignSize);
            SizeChanged += (s, e) => ApplyFrameSize(inlay, e.NewSize);

            var layout = new DockPanel { Margin = new Thickness(8, 3, 8, 4), UseLayoutRounding = true };
            progress = new ProgressBar
            {
                Name = "TimerCompactProgress", Maximum = 1, Height = 3,
                Style = (Style)theme.FindResource("TimerCompactProgressBar"),
                Focusable = false, IsHitTestVisible = false
            };
            AutomationProperties.SetName(progress, "Tiến độ hẹn giờ");
            progress.SetResourceReference(Control.BackgroundProperty, "PanelField");
            progress.SetResourceReference(Control.ForegroundProperty, "PanelGold");
            DockPanel.SetDock(progress, Dock.Bottom);
            layout.Children.Add(progress);

            var row = new Grid { Margin = new Thickness(0, 0, 0, 2) };
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            actionColumn = new ColumnDefinition();
            row.ColumnDefinitions.Add(actionColumn);
            actions = new StackPanel { Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(actions, 2);
            actions.SizeChanged += (s, e) =>
            {
                if (actions.Visibility == Visibility.Visible) actionColumn.MinWidth = e.NewSize.Width;
            };
            label = new TextBlock { FontSize = 12, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            label.SetResourceReference(TextBlock.ForegroundProperty, "PanelGold");
            expand = TimerReadout.ActionButton(theme, "⤢", 28);
            expand.MinHeight = 24;
            expand.Margin = new Thickness(3, 0, 0, 0);
            expand.VerticalAlignment = VerticalAlignment.Center;
            expand.ToolTip = "Mở rộng widget (Ctrl + M)";
            AutomationProperties.SetName(expand, "Mở rộng widget");
            expand.Click += (s, e) => restore();
            primary = TimerReadout.ActionButton(theme, "", 26, true);
            primary.Name = "CompactTimerToggle";
            primary.Margin = new Thickness(4, 0, 0, 0);
            primary.MinHeight = 24;
            primary.VerticalAlignment = VerticalAlignment.Center;
            primary.Click += (s, e) => timer.Toggle();
            actions.Children.Add(primary);
            actions.Children.Add(expand);

            digits = new TextBlock
            {
                FontFamily = Widget.CounterFont, FontSize = 19, TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            digits.SetResourceReference(TextBlock.ForegroundProperty, "PanelInk");
            Typography.SetNumeralAlignment(digits, FontNumeralAlignment.Tabular);
            var numbers = new Viewbox { Child = digits, StretchDirection = StretchDirection.DownOnly, MaxWidth = 93,
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(numbers, 1);
            row.Children.Add(label);
            row.Children.Add(numbers);
            row.Children.Add(actions);
            layout.Children.Add(row);
            var surface = new Grid();
            surface.Children.Add(inlay);
            surface.Children.Add(layout);
            Child = surface;
            ToolTip = Instructions;
            extend = new MenuItem { Header = "+1 phút" };
            extend.Click += (s, e) => timer.ExtendOneMinute();
            reset = new MenuItem { Header = "Đặt lại" };
            reset.Click += (s, e) => timer.Reset();
            ContextMenu = new ContextMenu();
            ContextMenu.Items.Add(extend);
            ContextMenu.Items.Add(reset);
            skip = new MenuItem { Header = "Bỏ qua chặng" };
            skip.Click += (s, e) => timer.SkipStage();
            ContextMenu.Items.Add(skip);
            UpdateControls(false);
        }

        internal bool IsActionHovered { get { return expand.IsMouseOver || primary.IsMouseOver; } }

        private void ApplyFrameSize(Border inlay, Size size)
        {
            double scale = Math.Min(size.Width / WidgetSize.HorizontalWidth, size.Height / WidgetSize.HorizontalHeight);
            CornerRadius = new CornerRadius(WidgetSize.HorizontalCornerRadius * scale);
            BorderThickness = new Thickness(scale);
            inlay.Margin = new Thickness(WidgetSize.FrameInset * scale);
            inlay.CornerRadius = new CornerRadius((WidgetSize.HorizontalCornerRadius - WidgetSize.InnerCornerOffset) * scale);
            inlay.BorderThickness = new Thickness(scale);
        }

        internal static Size ClampSize(double width, double height)
        {
            return new Size(Math.Max(180, Math.Min(WidgetSize.HorizontalWidth * WidgetSize.MaximumScale, width)),
                Math.Max(40, Math.Min(WidgetSize.HorizontalHeight * WidgetSize.MaximumScale, height)));
        }

        internal void UpdateControls(bool mouseOver)
        {
            actions.Visibility = mouseOver ? Visibility.Visible : Visibility.Collapsed;
            if (mouseOver) actions.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            actionColumn.MinWidth = mouseOver ? actions.DesiredSize.Width : 0;
            actionColumn.Width = mouseOver ? new GridLength(1, GridUnitType.Star) : GridLength.Auto;
        }

        internal void Refresh()
        {
            label.Text = timer.Label;
            label.ToolTip = timer.State == TimerState.Finished ? "Hết giờ · " + timer.Label : timer.Label;
            digits.Text = timer.DisplayTime;
            digits.ToolTip = timer.State == TimerState.Paused ? "Đã tạm dừng" :
                timer.State == TimerState.Finished ? "Hết giờ" : null;
            primary.Content = timer.State == TimerState.Running ? "Ⅱ" : timer.State == TimerState.Finished ? "↻" : "▶";
            primary.IsEnabled = timer.CanToggle;
            primary.ToolTip = timer.PrimaryAction;
            AutomationProperties.SetName(primary, timer.PrimaryAction);
            extend.IsEnabled = timer.CanExtend;
            reset.IsEnabled = timer.State != TimerState.Ready;
            skip.Visibility = timer.HasChain && !timer.IsCalendarCountdown ? Visibility.Visible : Visibility.Collapsed;
            skip.IsEnabled = timer.CanSkip;
            progress.Value = timer.Progress;
        }
    }

    internal sealed class TimerWidgetWindow : Window
    {
        private static readonly Size designSize = new Size(286, 184);
        private readonly Button editButton;
        private readonly Button closeButton;
        private readonly Button compactButton;
        private readonly TimerReadout readout;
        private readonly Viewbox expandedFace;
        private readonly TextBlock timerTitle;
        private readonly CountdownTimer timer;
        private readonly TimerCompactStrip compactStrip;
        private readonly string expandedHelp;
        private bool compactMode;
        private Size expandedSize;
        private Size defaultCompactSize = TimerCompactStrip.DesignSize;
        private Size? customCompactSize;
        private Rect resizeBounds;
        private WidgetEdge resizeEdge;
        private Point resizeStart;
        private Matrix resizeFromDevice;
        private readonly FrameResizeQueue frameResize;

        internal bool IsResizing { get { return resizeEdge != WidgetEdge.None; } }
        internal event Action ResizeCompleted;

        internal TimerWidgetWindow(CountdownTimer timer, ResourceDictionary theme, ResourceDictionary palette, Action edit)
        {
            this.timer = timer;
            frameResize = new FrameResizeQueue(ResizeAt);
            Width = designSize.Width;
            Height = designSize.Height;
            ShowInTaskbar = false;
            Topmost = true;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            FontFamily = new FontFamily("Segoe UI");
            UseLayoutRounding = true;
            Resources.MergedDictionaries.Add(theme);
            Resources.MergedDictionaries.Add(palette);

            var content = new StackPanel();
            var header = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            editButton = TimerReadout.ActionButton(this, "↗", 34);
            editButton.MinHeight = 30;
            editButton.ToolTip = "Mở tab Hẹn giờ";
            AutomationProperties.SetName(editButton, "Mở tab Hẹn giờ");
            editButton.Click += (s, e) => edit();

            closeButton = TimerReadout.ActionButton(this, "×", 34);
            closeButton.MinHeight = 30;
            closeButton.ToolTip = "Ẩn widget";
            AutomationProperties.SetName(closeButton, "Ẩn widget");
            closeButton.Click += (s, e) => Hide();

            compactButton = TimerReadout.ActionButton(this, "▁", 34);
            compactButton.MinHeight = 30;
            compactButton.Margin = new Thickness(0, 0, 4, 0);
            compactButton.ToolTip = "Thu gọn widget (Ctrl + M)";
            AutomationProperties.SetName(compactButton, "Thu gọn");
            compactButton.Click += (s, e) => SetCompactMode(true);
            DockPanel.SetDock(compactButton, Dock.Right);
            DockPanel.SetDock(editButton, Dock.Left);
            DockPanel.SetDock(closeButton, Dock.Right);
            header.Children.Add(editButton);
            header.Children.Add(closeButton);
            header.Children.Add(compactButton);
            timerTitle = new TextBlock
            {
                FontSize = 14, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = "Kéo mặt đồng hồ để di chuyển. Kéo cạnh hoặc góc để đổi kích thước. Dùng Ctrl + phím mũi tên để di chuyển bằng bàn phím."
            };
            timerTitle.SetResourceReference(TextBlock.ForegroundProperty, "PanelGold");
            expandedHelp = (string)timerTitle.ToolTip;
            AutomationProperties.SetHelpText(this, expandedHelp);
            header.Children.Add(timerTitle);
            content.Children.Add(header);
            readout = new TimerReadout(timer, this, true, timer.Toggle);
            content.Children.Add(readout);
            var frame = new Border
            {
                Width = designSize.Width, Height = designSize.Height, Child = content,
                CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 10, 12, 12)
            };
            frame.SetResourceReference(Border.BackgroundProperty, "TimerFaceBackground");
            frame.SetResourceReference(Border.BorderBrushProperty, "PanelLine");
            expandedFace = new Viewbox { Child = frame, Stretch = Stretch.Fill };
            compactStrip = new TimerCompactStrip(timer, this, () => SetCompactMode(false));
            Content = expandedFace;
            MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                DragMove();
            };

            var area = SystemParameters.WorkArea;
            Left = Math.Max(area.Left, area.Right - Width - 24);
            Top = Math.Max(area.Top, area.Bottom - Height - 24);
            MouseEnter += (s, e) => UpdateHeaderControls();
            MouseLeave += (s, e) =>
            {
                if (resizeEdge == WidgetEdge.None) Cursor = null;
                UpdateHeaderControls();
            };
            editButton.IsKeyboardFocusedChanged += (s, e) => UpdateHeaderControls();
            closeButton.IsKeyboardFocusedChanged += (s, e) => UpdateHeaderControls();
            compactButton.IsKeyboardFocusedChanged += (s, e) => UpdateHeaderControls();
            UpdateHeaderControls();

            PreviewMouseLeftButtonDown += (s, e) =>
            {
                var point = e.GetPosition(this);
                var edge = ResizeEdgeAt(point);
                var source = PresentationSource.FromVisual(this);
                if (edge == WidgetEdge.None || source == null || !CaptureMouse()) return;
                resizeEdge = edge;
                resizeStart = PointToScreen(point);
                resizeBounds = Bounds;
                resizeFromDevice = source.CompositionTarget.TransformFromDevice;
                Cursor = WidgetSize.ResizeCursor(edge);
                e.Handled = true;
            };
            PreviewMouseMove += (s, e) =>
            {
                var point = e.GetPosition(this);
                if (resizeEdge == WidgetEdge.None)
                {
                    Cursor = WidgetSize.ResizeCursor(ResizeEdgeAt(point));
                    return;
                }
                frameResize.Queue(PointToScreen(point));
                e.Handled = true;
            };
            PreviewMouseLeftButtonUp += (s, e) =>
            {
                if (resizeEdge == WidgetEdge.None) return;
                frameResize.Queue(PointToScreen(e.GetPosition(this)));
                EndResize();
                e.Handled = true;
            };
            LostMouseCapture += (s, e) => { if (e.OriginalSource == this) EndResize(); };
            PreviewKeyDown += HandleKey;
            timer.Changed += Refresh;
            IsVisibleChanged += (s, e) => { if (!IsVisible) EndResize(); };
            Closing += (s, e) => EndResize();
            Closed += (s, e) =>
            {
                frameResize.Cancel();
                timer.Changed -= Refresh;
            };
            Refresh();
        }

        private Rect Bounds { get { return new Rect(Left, Top, Width, Height); } }

        internal void SetCompactMode(bool enabled)
        {
            if (compactMode == enabled) return;
            EndResize();
            double right = Left + Width;
            if (enabled) expandedSize = new Size(Width, Height);
            var size = enabled ? (customCompactSize ?? defaultCompactSize) : expandedSize;
            compactMode = enabled;
            Width = size.Width;
            Height = size.Height;
            Left = right - Width;
            Content = enabled ? (UIElement)compactStrip : expandedFace;
            KeepInWorkArea();

            AutomationProperties.SetHelpText(this, enabled ? TimerCompactStrip.Instructions : expandedHelp);
            Refresh();
            UpdateHeaderControls();
        }

        internal void UpdateDefaultCompactSize(Size size)
        {
            defaultCompactSize = TimerCompactStrip.ClampSize(size.Width, size.Height);
            if (compactMode && !customCompactSize.HasValue &&
                ResizeTo(defaultCompactSize, Bounds, WidgetEdge.Left | WidgetEdge.Bottom))
                KeepInWorkArea();
        }

        internal void RestorePlacement(TimerSession session)
        {
            if (session == null) return;
            Width = designSize.Width * session.Scale;
            Height = designSize.Height * session.Scale;
            if (session.CompactWidth.HasValue && session.CompactHeight.HasValue)
                customCompactSize = TimerCompactStrip.ClampSize(session.CompactWidth.Value, session.CompactHeight.Value);
            SetCompactMode(session.Compact);
            if (session.X.HasValue && session.Y.HasValue)
            {
                Left = session.X.Value;
                Top = session.Y.Value;
            }
        }

        internal void SavePlacement(TimerSession session)
        {
            frameResize.Flush();
            session.X = Left;
            session.Y = Top;
            session.Scale = WidgetSize.Clamp((compactMode ? expandedSize.Width : Width) / designSize.Width, TimerSession.MinimumScale);
            session.Compact = compactMode;
            session.CompactWidth = customCompactSize.HasValue ? (double?)customCompactSize.Value.Width : null;
            session.CompactHeight = customCompactSize.HasValue ? (double?)customCompactSize.Value.Height : null;
            session.Visible = IsVisible;
        }

        internal void KeepInWorkArea()
        {
            var area = GetWorkArea();
            Left = Math.Max(area.Left, Math.Min(Left, area.Right - Width));
            Top = Math.Max(area.Top, Math.Min(Top, area.Bottom - Height));
        }

        private Rect GetWorkArea()
        {
            var source = PresentationSource.FromVisual(this);
            if (source == null) return SystemParameters.WorkArea;
            var work = Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;
            var fromDevice = source.CompositionTarget.TransformFromDevice;
            return new Rect(fromDevice.Transform(new Point(work.Left, work.Top)),
                fromDevice.Transform(new Point(work.Right, work.Bottom)));
        }

        private bool MoveByKey(Key key)
        {
            const int step = 12;
            switch (key)
            {
                case Key.Left: Left -= step; break;
                case Key.Right: Left += step; break;
                case Key.Up: Top -= step; break;
                case Key.Down: Top += step; break;
                default: return false;
            }
            KeepInWorkArea();
            return true;
        }

        private void Refresh()
        {
            Title = timer.Profile.Name + " · " + Widget.ProductName;
            if (compactMode) compactStrip.Refresh();
            else
            {
                timerTitle.Text = timer.Profile.Name;
                readout.Refresh();
            }
        }

        private WidgetEdge ResizeEdgeAt(Point point)
        {
            if (compactMode)
                return compactStrip.IsActionHovered ? WidgetEdge.None : WidgetSize.EdgeAt(point, RenderSize, 6, 11);
            return editButton.IsMouseOver || closeButton.IsMouseOver || compactButton.IsMouseOver
                ? WidgetEdge.None : WidgetSize.EdgeAt(point, RenderSize);
        }

        private void ResizeAt(Point screenPoint)
        {
            var delta = resizeFromDevice.Transform(screenPoint - resizeStart);
            if (compactMode)
            {
                int x = WidgetSize.Direction(resizeEdge, WidgetEdge.Left, WidgetEdge.Right);
                int y = WidgetSize.Direction(resizeEdge, WidgetEdge.Top, WidgetEdge.Bottom);
                var target = TimerCompactStrip.ClampSize(resizeBounds.Width + x * delta.X, resizeBounds.Height + y * delta.Y);
                if (ResizeTo(target, resizeBounds, resizeEdge)) customCompactSize = target;
                return;
            }

            double scale = WidgetSize.ResizeScale(resizeBounds.Width / designSize.Width, delta, resizeEdge, designSize,
                TimerSession.MinimumScale);
            ResizeTo(new Size(designSize.Width * scale, designSize.Height * scale), resizeBounds, resizeEdge);
        }

        private bool ResizeTo(Size target, Rect start, WidgetEdge edge)
        {
            if (Width == target.Width && Height == target.Height) return false;
            var origin = WidgetSize.ResizeOrigin(start, target, edge);
            Width = target.Width;
            Height = target.Height;
            Left = origin.X;
            Top = origin.Y;
            return true;
        }

        private void EndResize()
        {
            if (!IsResizing) return;
            frameResize.Flush();
            resizeEdge = WidgetEdge.None;
            if (IsMouseCaptured) ReleaseMouseCapture();
            Cursor = IsMouseOver ? WidgetSize.ResizeCursor(ResizeEdgeAt(Mouse.GetPosition(this))) : null;
            if (ResizeCompleted != null) ResizeCompleted();
        }

        private void UpdateHeaderControls()
        {
            double opacity = IsMouseOver || editButton.IsKeyboardFocused || closeButton.IsKeyboardFocused ||
                compactButton.IsKeyboardFocused ? 1 : 0;
            editButton.Opacity = closeButton.Opacity = compactButton.Opacity = opacity;
            compactStrip.UpdateControls(IsMouseOver);
        }

        private void HandleKey(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                EndResize();
                Hide();
                e.Handled = true;
                return;
            }

            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0 || resizeEdge != WidgetEdge.None) return;
            if (e.Key == Key.M)
            {
                SetCompactMode(!compactMode);
                e.Handled = true;
                return;
            }
            if (MoveByKey(e.Key))
            {
                e.Handled = true;
                return;
            }

            double adjustment;
            switch (e.Key)
            {
                case Key.OemPlus:
                case Key.Add: adjustment = .1; break;
                case Key.OemMinus:
                case Key.Subtract: adjustment = -.1; break;
                default: return;
            }
            const WidgetEdge keyboardEdge = WidgetEdge.Left | WidgetEdge.Top;
            if (compactMode)
            {
                var target = TimerCompactStrip.ClampSize(Width * (1 + adjustment), Height * (1 + adjustment));
                if (ResizeTo(target, Bounds, keyboardEdge)) customCompactSize = target;
            }
            else
            {
                double scale = WidgetSize.Clamp(Width / designSize.Width + adjustment, TimerSession.MinimumScale);
                ResizeTo(new Size(designSize.Width * scale, designSize.Height * scale), Bounds, keyboardEdge);
            }
            e.Handled = true;
        }
    }

}
