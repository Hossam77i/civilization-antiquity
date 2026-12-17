namespace Game.Time
{
    /// <summary>
    /// Read-only interface exposing the chronological simulation state to presentation,
    /// UI dashboards, camera controllers, and sky/lighting systems.
    /// Prevents presentation code from directly mutating simulation clock variables.
    /// </summary>
    public interface ITimeView
    {
        HistoricalDate CurrentDate { get; }
        SimulationSpeed CurrentSpeed { get; }
        bool IsPaused { get; }
        ulong TotalDaysElapsed { get; }
        float DayProgress { get; } // Normalized 0.0 to 1.0 within current in-game day
        float SecondsPerDay { get; }
    }

    /// <summary>
    /// Event dispatched when an in-game day completes.
    /// </summary>
    public readonly struct DayPassedEvent
    {
        public readonly HistoricalDate NewDate;
        public readonly ulong TotalDaysElapsed;

        public DayPassedEvent(HistoricalDate newDate, ulong totalDaysElapsed)
        {
            NewDate = newDate;
            TotalDaysElapsed = totalDaysElapsed;
        }
    }

    /// <summary>
    /// Event dispatched when an in-game month boundary is crossed.
    /// </summary>
    public readonly struct MonthPassedEvent
    {
        public readonly HistoricalDate NewDate;
        public readonly byte PreviousMonth;

        public MonthPassedEvent(HistoricalDate newDate, byte previousMonth)
        {
            NewDate = newDate;
            PreviousMonth = previousMonth;
        }
    }

    /// <summary>
    /// Event dispatched when an in-game year boundary is crossed.
    /// </summary>
    public readonly struct YearPassedEvent
    {
        public readonly HistoricalDate NewDate;
        public readonly int PreviousYear;

        public YearPassedEvent(HistoricalDate newDate, int previousYear)
        {
            NewDate = newDate;
            PreviousYear = previousYear;
        }
    }

    /// <summary>
    /// Event dispatched when the player or system changes simulation speed or pauses.
    /// </summary>
    public readonly struct SpeedChangedEvent
    {
        public readonly SimulationSpeed PreviousSpeed;
        public readonly SimulationSpeed NewSpeed;

        public SpeedChangedEvent(SimulationSpeed previousSpeed, SimulationSpeed newSpeed)
        {
            PreviousSpeed = previousSpeed;
            NewSpeed = newSpeed;
        }
    }
}
