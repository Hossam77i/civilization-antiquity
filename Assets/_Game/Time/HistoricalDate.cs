using System;

namespace Game.Time
{
    /// <summary>
    /// Compact, deterministic historical date struct using astronomical year numbering.
    /// Astronomical year 0 = 1 BCE, -1 = 2 BCE, -1249 = 1250 BCE.
    /// Uses a uniform 360-day administrative calendar (12 months of 30 days) as the historical baseline.
    /// </summary>
    [Serializable]
    public struct HistoricalDate : IEquatable<HistoricalDate>, IComparable<HistoricalDate>
    {
        public const int DaysPerMonth = 30;
        public const int MonthsPerYear = 12;
        public const int DaysPerYear = MonthsPerYear * DaysPerMonth; // 360

        public int Year;
        public byte Month;
        public byte Day;

        public HistoricalDate(int astronomicalYear, byte month, byte day)
        {
            Year = astronomicalYear;
            Month = month < 1 ? (byte)1 : (month > 12 ? (byte)12 : month);
            Day = day < 1 ? (byte)1 : (day > 30 ? (byte)30 : day);
        }

        #region Factory Methods

        /// <summary>
        /// Creates a HistoricalDate from a historical BCE year (e.g., 1250 BCE -> astronomical year -1249).
        /// Year 1 BCE -> astronomical year 0.
        /// </summary>
        public static HistoricalDate FromBce(int bceYear, byte month = 1, byte day = 1)
        {
            if (bceYear < 1)
                throw new ArgumentOutOfRangeException(nameof(bceYear), "BCE year must be >= 1.");

            int astroYear = -(bceYear - 1);
            return new HistoricalDate(astroYear, month, day);
        }

        /// <summary>
        /// Creates a HistoricalDate from a historical CE year (e.g., 1247 CE -> astronomical year 1247).
        /// </summary>
        public static HistoricalDate FromCe(int ceYear, byte month = 1, byte day = 1)
        {
            if (ceYear < 1)
                throw new ArgumentOutOfRangeException(nameof(ceYear), "CE year must be >= 1.");

            return new HistoricalDate(ceYear, month, day);
        }

        /// <summary>
        /// Reconstructs a date from an absolute continuous day index.
        /// </summary>
        public static HistoricalDate FromAbsoluteDayIndex(long absoluteIndex)
        {
            long year = absoluteIndex >= 0
                ? absoluteIndex / DaysPerYear
                : (absoluteIndex - (DaysPerYear - 1)) / DaysPerYear;

            long dayOfYear = absoluteIndex - (year * DaysPerYear); // 0 .. 359
            byte month = (byte)((dayOfYear / DaysPerMonth) + 1);   // 1 .. 12
            byte day = (byte)((dayOfYear % DaysPerMonth) + 1);      // 1 .. 30

            return new HistoricalDate((int)year, month, day);
        }

        #endregion

        #region Properties

        /// <summary> True if the date falls in the Before Common Era (BCE) period. </summary>
        public bool IsBce => Year <= 0;

        /// <summary> Human-readable historical BCE year number (1 BCE to N BCE). Returns 0 if CE. </summary>
        public int BceYear => Year <= 0 ? 1 - Year : 0;

        /// <summary> Human-readable historical CE year number (1 CE to N CE). Returns 0 if BCE. </summary>
        public int CeYear => Year > 0 ? Year : 0;

        /// <summary> Standard 4-season cycle. </summary>
        public Season CurrentSeason => SeasonExtensions.GetStandardSeason(Month);

        /// <summary> Nile River valley 3-season cycle (Akhet, Peret, Shemu). </summary>
        public NileSeason CurrentNileSeason => SeasonExtensions.GetNileSeason(Month);

        /// <summary>
        /// Absolute continuous 64-bit day index across all history.
        /// Guaranteed continuous and monotonic without zero-year gaps.
        /// </summary>
        public long AbsoluteDayIndex => ((long)Year * DaysPerYear) + ((Month - 1) * DaysPerMonth) + (Day - 1);

        #endregion

        #region Arithmetic & Rollovers

        public HistoricalDate AddDays(int days)
        {
            if (days == 0) return this;
            return FromAbsoluteDayIndex(AbsoluteDayIndex + days);
        }

        public HistoricalDate SubtractDays(int days)
        {
            return AddDays(-days);
        }

        public long DaysBetween(HistoricalDate other)
        {
            return other.AbsoluteDayIndex - AbsoluteDayIndex;
        }

        #endregion

        #region Formatting

        /// <summary> Formats the year as "1250 BCE" or "1247 CE". </summary>
        public string ToEraString()
        {
            return IsBce ? $"{BceYear} BCE" : $"{CeYear} CE";
        }

        /// <summary> Formats the date as "1250 BCE, Month 3, Day 15". </summary>
        public string ToFormattedString()
        {
            return $"{ToEraString()}, Month {Month}, Day {Day}";
        }

        /// <summary> Formats the date with seasonal and historical context. </summary>
        public string ToFullSeasonString()
        {
            return $"{ToFormattedString()} ({CurrentSeason} / {CurrentNileSeason})";
        }

        public override string ToString() => ToFormattedString();

        #endregion

        #region Operators & Comparisons

        public static HistoricalDate operator +(HistoricalDate date, int days) => date.AddDays(days);
        public static HistoricalDate operator -(HistoricalDate date, int days) => date.SubtractDays(days);
        public static long operator -(HistoricalDate a, HistoricalDate b) => a.AbsoluteDayIndex - b.AbsoluteDayIndex;

        public static bool operator ==(HistoricalDate a, HistoricalDate b) => a.AbsoluteDayIndex == b.AbsoluteDayIndex;
        public static bool operator !=(HistoricalDate a, HistoricalDate b) => a.AbsoluteDayIndex != b.AbsoluteDayIndex;
        public static bool operator <(HistoricalDate a, HistoricalDate b) => a.AbsoluteDayIndex < b.AbsoluteDayIndex;
        public static bool operator <=(HistoricalDate a, HistoricalDate b) => a.AbsoluteDayIndex <= b.AbsoluteDayIndex;
        public static bool operator >(HistoricalDate a, HistoricalDate b) => a.AbsoluteDayIndex > b.AbsoluteDayIndex;
        public static bool operator >=(HistoricalDate a, HistoricalDate b) => a.AbsoluteDayIndex >= b.AbsoluteDayIndex;

        public bool Equals(HistoricalDate other) => AbsoluteDayIndex == other.AbsoluteDayIndex;
        public override bool Equals(object obj) => obj is HistoricalDate other && Equals(other);
        public override int GetHashCode() => AbsoluteDayIndex.GetHashCode();

        public int CompareTo(HistoricalDate other) => AbsoluteDayIndex.CompareTo(other.AbsoluteDayIndex);

        #endregion
    }
}
