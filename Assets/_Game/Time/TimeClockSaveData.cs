using System;

namespace Game.Time
{
    /// <summary>
    /// Explicit, versioned serializable state DTO for the Time subsystem.
    /// Captures the full deterministic mid-day state of the clock, including
    /// fractional accumulators, to ensure zero lost time across save/load cycles.
    /// </summary>
    [Serializable]
    public sealed class TimeClockSaveData
    {
        public int Version = 1;
        public int Year;
        public byte Month;
        public byte Day;
        public byte Speed;
        public double TimeAccumulator;
        public ulong TotalDaysElapsed;

        public HistoricalDate ToDate() => new HistoricalDate(Year, Month, Day);
        public SimulationSpeed ToSpeed() => (SimulationSpeed)Speed;
    }
}
