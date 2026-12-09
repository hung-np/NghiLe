using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NghiLe
{
    public enum TimerScheduleKind { Once, Weekly, PersonalReminder, PersonalCountdown }
    public enum TimerSound { Default, Asterisk, Beep, Hand, Silent }

    public sealed class TimerStage
    {
        public string Name { get; set; }
        public int Seconds { get; set; }
        public bool AutoNext { get; set; }
        public bool TrackFocus { get; set; }

        internal static TimerStage[] Normalize(TimerStage[] stages)
        {
            return (stages ?? new TimerStage[0]).Where(stage => stage != null &&
                !string.IsNullOrWhiteSpace(stage.Name) && stage.Seconds > 0 && stage.Seconds <= TimerSession.MaximumSeconds)
                .Select(stage => new TimerStage { Name = TimerSession.CleanName(stage.Name), Seconds = stage.Seconds,
                    AutoNext = stage.AutoNext, TrackFocus = stage.TrackFocus }).ToArray();
        }
    }

    public sealed class TimerSchedule
    {
        public TimerScheduleKind Kind { get; set; }
        public bool Enabled { get; set; }
        public long DateTicks { get; set; }
        public int TimeMinutes { get; set; }
        public int Weekdays { get; set; }
        public Guid PersonalId { get; set; }
        public int LeadMinutes { get; set; }
        public long StartUtcTicks { get; set; }
        public long LastUtcTicks { get; set; }
        public long SkipUtcTicks { get; set; }

        internal static TimerSchedule Normalize(TimerSchedule schedule)
        {
            if (schedule == null || !Enum.IsDefined(typeof(TimerScheduleKind), schedule.Kind) ||
                schedule.TimeMinutes < 0 || schedule.TimeMinutes >= 1440 || schedule.LeadMinutes < 0 ||
                schedule.LeadMinutes > TimerSession.MaximumSeconds / 60 ||
                (schedule.Kind == TimerScheduleKind.Once && !ValidTicks(schedule.DateTicks)) ||
                (schedule.Kind == TimerScheduleKind.Weekly && (schedule.Weekdays < 1 || schedule.Weekdays > 127)) ||
                ((schedule.Kind == TimerScheduleKind.PersonalReminder || schedule.Kind == TimerScheduleKind.PersonalCountdown) &&
                    schedule.PersonalId == Guid.Empty))
                return null;
            if (!ValidTicks(schedule.StartUtcTicks)) schedule.StartUtcTicks = DateTime.UtcNow.Ticks;
            if (!ValidTicks(schedule.LastUtcTicks)) schedule.LastUtcTicks = 0;
            if (!ValidTicks(schedule.SkipUtcTicks)) schedule.SkipUtcTicks = 0;
            return schedule;
        }

        internal static bool ValidTicks(long ticks)
        {
            return ticks > 0 && ticks <= DateTime.MaxValue.Ticks;
        }

        internal static bool TryTime(string text, out int minutes)
        {
            DateTime value;
            bool valid = DateTime.TryParseExact(text.Trim(), new[] { "H:mm", "HH:mm" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out value);
            minutes = valid ? value.Hour * 60 + value.Minute : 0;
            return valid;
        }

        internal static string FormatTime(int minutes)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", minutes / 60, minutes % 60);
        }

        internal DateTime? Due(DateTime utc, PersonalDate entry, TimeZoneInfo zone)
        {
            var first = new DateTime(Math.Max(StartUtcTicks, LastUtcTicks), DateTimeKind.Utc);
            if (utc <= first) return null;
            return Occurrences(first, utc, entry, zone)
                .Where(d => d.Ticks != SkipUtcTicks).OrderByDescending(d => d)
                .Select(d => (DateTime?)d).FirstOrDefault();
        }

        internal DateTime? Next(DateTime utc, PersonalDate entry, TimeZoneInfo zone)
        {
            var first = new DateTime(Math.Max(utc.Ticks, Math.Max(StartUtcTicks, LastUtcTicks)), DateTimeKind.Utc);
            return NextAfter(first, entry, zone);
        }

        private DateTime? NextAfter(DateTime first, PersonalDate entry, TimeZoneInfo zone)
        {
            if (Kind == TimerScheduleKind.Once)
            {
                var date = ToUtc(new DateTime(DateTicks).Date.AddMinutes(TimeMinutes), zone);
                return date > first && date.Ticks != SkipUtcTicks ? (DateTime?)date : null;
            }
            int days = Kind == TimerScheduleKind.Weekly ? 8 : 366 * 11;
            var until = first.AddDays(Math.Min(days, (DateTime.MaxValue.Date - first.Date).Days));
            return Occurrences(first, until, entry, zone)
                .Where(d => d.Ticks != SkipUtcTicks).OrderBy(d => d)
                .Select(d => (DateTime?)d).FirstOrDefault();
        }

        internal DateTime? CountdownTarget(PersonalDate entry)
        {
            var target = NextAfter(new DateTime(StartUtcTicks, DateTimeKind.Utc), entry, TimeZoneInfo.Utc);
            return target.HasValue && target.Value.Ticks != LastUtcTicks ? target : null;
        }

        private IEnumerable<DateTime> Occurrences(DateTime after, DateTime until, PersonalDate entry, TimeZoneInfo zone)
        {
            if (Kind == TimerScheduleKind.Once)
            {
                var wall = new DateTime(DateTicks).Date.AddMinutes(TimeMinutes);
                var date = ToUtc(wall, zone);
                if (date > after && date <= until) yield return date;
                yield break;
            }

            if (Kind == TimerScheduleKind.Weekly)
            {
                var first = TimeZoneInfo.ConvertTimeFromUtc(after, zone).Date;
                var last = TimeZoneInfo.ConvertTimeFromUtc(until, zone).Date;
                // A resumed app only launches the latest missed weekly occurrence.
                if ((last - first).TotalDays > 8) first = last.AddDays(-8);
                for (int offset = 0; offset <= (last - first).Days; offset++)
                {
                    var day = first.AddDays(offset);
                    if ((Weekdays & (1 << (int)day.DayOfWeek)) == 0) continue;
                    var date = ToUtc(day.AddMinutes(TimeMinutes), zone);
                    if (date > after && date <= until) yield return date;
                }
                yield break;
            }

            if (entry == null || !entry.Enabled) yield break;
            var lead = TimeSpan.FromMinutes(Kind == TimerScheduleKind.PersonalReminder ? LeadMinutes : 0);
            var from = PersonalDateRange(after, lead);
            var to = PersonalDateRange(until, lead);
            var dates = entry.IsLunar ? VietnameseCalendar.Occurrences(entry, from.Date, to.Date) : SolarDates(entry, from, to);
            foreach (var day in dates)
            {
                var stamp = day.AddMinutes(entry.TimeMinutes ?? 0).Ticks - HolidayCountdown.VietnamOffset.Ticks - lead.Ticks;
                if (stamp > after.Ticks && stamp <= until.Ticks) yield return new DateTime(stamp, DateTimeKind.Utc);
            }
        }

        private static DateTime PersonalDateRange(DateTime utc, TimeSpan lead)
        {
            long offset = HolidayCountdown.VietnamOffset.Ticks + lead.Ticks;
            return utc.Ticks > DateTime.MaxValue.Ticks - offset ? DateTime.MaxValue.Date : utc.AddTicks(offset).Date;
        }

        private static IEnumerable<DateTime> SolarDates(PersonalDate entry, DateTime from, DateTime to)
        {
            for (int year = from.Year; year <= to.Year; year++)
                if (entry.Day <= DateTime.DaysInMonth(year, entry.Month))
                    yield return new DateTime(year, entry.Month, entry.Day);
        }

        private static DateTime ToUtc(DateTime wallTime, TimeZoneInfo zone)
        {
            wallTime = DateTime.SpecifyKind(wallTime, DateTimeKind.Unspecified);
            while (zone.IsInvalidTime(wallTime)) wallTime = wallTime.AddMinutes(1);
            return TimeZoneInfo.ConvertTimeToUtc(wallTime, zone);
        }
    }

    public sealed class TimerAlert
    {
        public Guid Id { get; set; }
        public Guid TimerId { get; set; }
        public string Label { get; set; }
        public long SnoozeUtcTicks { get; set; }
    }

    public sealed class TimerFocusRecord
    {
        public string Label { get; set; }
        public long StartUtcTicks { get; set; }
        public long EndUtcTicks { get; set; }
        public int PlannedSeconds { get; set; }
        public int ActiveSeconds { get; set; }
        public bool Completed { get; set; }
    }

    public sealed class TimerShortcut
    {
        public int FunctionKey { get; set; }
        public string PresetName { get; set; }
    }

    internal sealed partial class CountdownTimer
    {
        internal static bool CheckAdvanced()
        {
            var now = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
            var warnings = new List<int>();
            var history = new List<TimerFocusRecord>();
            using (var timer = new CountdownTimer(() => now))
            {
                timer.Warning += warnings.Add;
                timer.FocusRecorded += history.Add;
                timer.ConfigureChain(true, new[]
                {
                    new TimerStage { Name = "Viết", Seconds = 600, AutoNext = true, TrackFocus = true },
                    new TimerStage { Name = "Đọc", Seconds = 60 },
                    new TimerStage { Name = "Kiểm tra", Seconds = 60, TrackFocus = true },
                    new TimerStage { Name = "Nghỉ", Seconds = 60 }
                });
                timer.ConfigureWarnings(new[] { 1, 5, 1 }, TimerSound.Silent);
                timer.Toggle();
                now = now.AddMinutes(5);
                timer.Refresh();
                now = now.AddMinutes(4);
                timer.Refresh();
                timer.Toggle();
                now = now.AddMinutes(8);
                timer.Refresh();
                timer.Toggle();
                now = now.AddMinutes(1);
                timer.Refresh();
                if (!warnings.SequenceEqual(new[] { 5, 1 }) || history.Count != 1 ||
                    history[0].PlannedSeconds != 600 || history[0].ActiveSeconds != 600 ||
                    !history[0].Completed || timer.State != TimerState.Running || timer.PhaseName != "Đọc") return false;
                now = now.AddMinutes(1);
                timer.Refresh();
                if (timer.State != TimerState.Finished || timer.PhaseName != "Đọc") return false;
                timer.Toggle();
                now = now.AddSeconds(12);
                timer.SkipStage();
                if (timer.PhaseName != "Nghỉ" || history.Count != 2 || history[1].ActiveSeconds != 12 ||
                    history[1].Completed) return false;

                timer.Toggle();
                var snapshot = timer.Profile.Copy();
                timer.SaveTo(snapshot);
                using (var restored = new CountdownTimer(() => now, snapshot))
                {
                    if (restored.State != TimerState.Paused || restored.PhaseName != "Nghỉ" || restored.Seconds != 60)
                        return false;
                }
            }

            var monday = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
            var zone = TimeZoneInfo.CreateCustomTimeZone("Test +07", TimeSpan.FromHours(7), "Test", "Test");
            var workdays = new TimerSchedule { Kind = TimerScheduleKind.Weekly, Weekdays = 62, TimeMinutes = 510,
                StartUtcTicks = monday.Ticks };
            var first = workdays.Next(monday, null, zone);
            if (first != monday.AddMinutes(90)) return false;
            workdays.SkipUtcTicks = first.Value.Ticks;
            if (workdays.Due(monday.AddHours(2), null, zone).HasValue ||
                workdays.Next(monday, null, zone) != monday.AddDays(1).AddMinutes(90) ||
                workdays.Due(monday.AddDays(1).AddHours(2), null, zone) != monday.AddDays(1).AddMinutes(90)) return false;
            var single = new TimerSchedule { Kind = TimerScheduleKind.Once, DateTicks = monday.Date.Ticks,
                TimeMinutes = 510, StartUtcTicks = monday.Ticks };
            if (single.Due(monday.AddDays(1), null, zone) != first) return false;
            single.LastUtcTicks = first.Value.Ticks;
            if (single.Due(monday.AddDays(1), null, zone).HasValue) return false;

            var anchor = monday.AddHours(15);
            var entry = new PersonalDate { Id = Guid.NewGuid(), Enabled = true, Day = 8, Month = 12, TimeMinutes = 15 };
            var personal = new TimerSchedule { Kind = TimerScheduleKind.PersonalReminder, LeadMinutes = 30,
                PersonalId = entry.Id, StartUtcTicks = anchor.Ticks };
            if (personal.Next(anchor, entry, zone) != monday.AddMinutes(1005) ||
                personal.Due(monday.AddHours(17), entry, zone) != monday.AddMinutes(1005)) return false;
            personal.Kind = TimerScheduleKind.PersonalCountdown;
            if (personal.CountdownTarget(entry) != monday.AddMinutes(1035)) return false;
            now = anchor;
            using (var linked = new CountdownTimer(() => now, new TimerSession { Schedule = personal }))
            {
                linked.SetCalendarTarget(personal.CountdownTarget(entry).Value);
                if (linked.CanToggle || linked.CanExtend || linked.Seconds != 8100) return false;
                entry.TimeMinutes = 60;
                linked.SetCalendarTarget(personal.CountdownTarget(entry).Value);
                if (linked.Seconds != 10800) return false;
                now = monday.AddHours(18);
                linked.Refresh();
                if (linked.State != TimerState.Finished || linked.Profile.PendingAlerts.Length != 1) return false;
                personal.LastUtcTicks = now.Ticks;
                if (personal.CountdownTarget(entry).HasValue) return false;
                entry.TimeMinutes = 61;
                return personal.CountdownTarget(entry) == now.AddMinutes(1);
            }
        }

        internal bool HasChain { get { return Profile.ChainEnabled && Profile.Stages.Length > 0; } }
        internal bool IsCalendarCountdown { get { return Profile.CalendarTargetUtcTicks != 0; } }
        internal bool HasNextStage { get { return HasChain && Profile.StageIndex < Profile.Stages.Length - 1; } }
        internal TimerStage CurrentStage { get { return HasChain ? Profile.Stages[Profile.StageIndex] : null; } }
        internal bool CanSkip { get { return HasNextStage && State != TimerState.Ready && !IsCalendarCountdown; } }
        internal event Action<int> Warning;
        internal event Action<TimerFocusRecord> FocusRecorded;

        internal void ConfigureChain(bool enabled, TimerStage[] stages)
        {
            if (!CanStartNew || IsCalendarCountdown) return;
            Profile.Stages = TimerStage.Normalize(stages);
            Profile.ChainEnabled = enabled && Profile.Stages.Length > 0;
            if (Profile.ChainEnabled) Profile.FocusMode = false;
            Reset();
        }

        internal void ConfigureWarnings(int[] minutes, TimerSound sound)
        {
            Profile.WarningMinutes = NormalizeWarnings(minutes);
            Profile.DeliveredWarningMinutes = Profile.DeliveredWarningMinutes.Intersect(Profile.WarningMinutes).ToArray();
            Profile.Sound = sound;
            PublishSession();
        }

        internal static int[] NormalizeWarnings(int[] minutes)
        {
            return (minutes ?? new int[0]).Where(n => n > 0 && n <= TimerSession.MaximumSeconds / 60)
                .Distinct().OrderByDescending(n => n).ToArray();
        }

        internal void SkipStage()
        {
            if (!CanSkip) return;
            if (State == TimerState.Running)
            {
                var previousDeadline = deadline;
                Refresh();
                if (State != TimerState.Running || deadline != previousDeadline) return;
            }
            RecordFocus(utcNow(), false, remaining);
            AdvanceChain();
            BeginStage(utcNow());
            PublishSession();
        }

        internal void SetCalendarTarget(DateTime utc)
        {
            if (Profile.CalendarTargetUtcTicks == utc.Ticks && State == TimerState.Running) return;
            var now = utcNow();
            var delta = utc - now;
            Profile.CalendarTargetUtcTicks = utc.Ticks;
            Profile.DurationSeconds = (int)Math.Min(int.MaxValue, Math.Max(1, Math.Ceiling(delta.TotalSeconds)));
            Duration = TimeSpan.FromSeconds(Profile.DurationSeconds);
            BeginStage(now);
            deadline = utc;
            PublishSession();
            Refresh();
        }

        internal void ClearCalendarTarget(bool markHandled = true)
        {
            if (!IsCalendarCountdown) return;
            if (!markHandled) Profile.CalendarTargetUtcTicks = 0;
            Reset();
        }

        private void AdvanceChain()
        {
            Profile.StageIndex = HasNextStage ? Profile.StageIndex + 1 : 0;
            Duration = TimeSpan.FromSeconds(CurrentStage.Seconds);
        }

        private void BeginStage(DateTime now)
        {
            Profile.PhaseStartedUtcTicks = now.Ticks;
            Profile.PlannedSeconds = (int)Duration.TotalSeconds;
            Profile.DeliveredWarningMinutes = new int[0];
            remaining = Duration;
            StartAt(now);
        }

        private void CheckWarnings(TimeSpan delta)
        {
            if (Warning == null || Profile.WarningMinutes.Length == 0) return;
            var reached = Profile.WarningMinutes.Where(n => n * 60.0 < Duration.TotalSeconds &&
                delta.TotalSeconds <= n * 60.0 && !Profile.DeliveredWarningMinutes.Contains(n)).ToArray();
            if (reached.Length == 0) return;
            Profile.DeliveredWarningMinutes = Profile.DeliveredWarningMinutes.Concat(reached).ToArray();
            if (SessionChanged != null) SessionChanged();
            Warning(reached[reached.Length - 1]);
        }

        private void RecordFocus(DateTime end, bool completed, TimeSpan left)
        {
            if (FocusRecorded == null || Profile.PhaseStartedUtcTicks == 0 || IsCalendarCountdown ||
                !(HasChain ? CurrentStage.TrackFocus : Profile.FocusMode && !Profile.RestPhase)) return;
            int active = (int)Math.Max(0, Math.Floor(Duration.TotalSeconds - left.TotalSeconds));
            if (active == 0 && !completed) return;
            FocusRecorded(new TimerFocusRecord
            {
                Label = Label, StartUtcTicks = Profile.PhaseStartedUtcTicks,
                EndUtcTicks = Math.Max(end.Ticks, Profile.PhaseStartedUtcTicks),
                PlannedSeconds = Profile.PlannedSeconds, ActiveSeconds = active, Completed = completed
            });
            Profile.PhaseStartedUtcTicks = 0;
        }
    }
}
