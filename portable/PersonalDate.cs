using System;
using System.Linq;

namespace NghiLe
{
    public enum LunarMonthMode { Regular, LeapOnly, Both }

    public sealed class PersonalDate
    {
        internal const string BirthdayName = "Sinh nhật";
        internal const string SpecialDayName = "Ngày đặc biệt";
        internal const int MaxNameLength = 80;

        public Guid Id { get; set; }
        public string Name { get; set; }
        public int Day { get; set; }
        public int Month { get; set; }
        public bool IsLunar { get; set; }
        public LunarMonthMode LunarMonthMode { get; set; }
        public bool SkipShortLunarMonth { get; set; }
        public bool Birthday { get; set; }
        public bool Enabled { get; set; }
        public int? TimeMinutes { get; set; }

        internal static bool IsTheme(HolidayTheme? theme)
        {
            return theme == HolidayTheme.Birthday || theme == HolidayTheme.PersonalDay;
        }

        internal static bool IsValidDay(int month, int day, bool lunar = false)
        {
            return month >= 1 && month <= 12 && day >= 1 && day <= (lunar ? 30 : DateTime.DaysInMonth(2000, month));
        }

        internal static PersonalDate[] Normalize(PersonalDate[] dates)
        {
            if (dates == null) return new PersonalDate[0];
            return dates.Where(date => date != null && date.Id != Guid.Empty &&
                    !string.IsNullOrWhiteSpace(date.Name) && date.Name.Length <= MaxNameLength &&
                    IsValidDay(date.Month, date.Day, date.IsLunar) &&
                    Enum.IsDefined(typeof(LunarMonthMode), date.LunarMonthMode))
                .Select(date =>
                {
                    if (date.TimeMinutes < 0 || date.TimeMinutes >= 1440) date.TimeMinutes = null;
                    return date;
                })
                .GroupBy(date => date.Id)
                .Select(group => group.First())
                .ToArray();
        }

        internal PersonalDate WithEnabled(bool enabled)
        {
            var next = (PersonalDate)MemberwiseClone();
            next.Enabled = enabled;
            return next;
        }
    }
}
