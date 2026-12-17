namespace Game.Time
{
    public interface ICalendar
    {
        string CalendarName { get; }
        int MonthsPerYear { get; }
        int DaysPerMonth(int year, byte month);
        int DaysInYear(int year);
        Season GetSeason(HistoricalDate date);
        bool IsValidDate(int year, byte month, byte day);
        HistoricalDate AddDays(HistoricalDate date, int days);
        int DaysBetween(HistoricalDate startDate, HistoricalDate endDate);
        string FormatDate(HistoricalDate date);
    }

    /// <summary>
    /// Standard uniform 360-day historical civil/administrative calendar (12 months of 30 days).
    /// Used as the primary baseline for Bronze Age Nile and ancient world simulation.
    /// Eliminates leap-year rounding drift in economic and demographic calculations.
    /// </summary>
    public sealed class StandardHistoricalCalendar : ICalendar
    {
        public static readonly StandardHistoricalCalendar Instance = new();

        public string CalendarName => "Standard Historical 360-Day Calendar";
        public int MonthsPerYear => 12;
        public int DaysPerMonth(int year, byte month) => 30;
        public int DaysInYear(int year) => 360;

        public Season GetSeason(HistoricalDate date) => SeasonExtensions.GetStandardSeason(date.Month);

        public bool IsValidDate(int year, byte month, byte day)
        {
            return month >= 1 && month <= 12 && day >= 1 && day <= 30;
        }

        public HistoricalDate AddDays(HistoricalDate date, int days)
        {
            if (days == 0) return date;

            long totalDays = date.AbsoluteDayIndex + days;
            return HistoricalDate.FromAbsoluteDayIndex(totalDays);
        }

        public int DaysBetween(HistoricalDate startDate, HistoricalDate endDate)
        {
            return (int)(endDate.AbsoluteDayIndex - startDate.AbsoluteDayIndex);
        }

        public string FormatDate(HistoricalDate date)
        {
            return date.ToFormattedString();
        }
    }
}
