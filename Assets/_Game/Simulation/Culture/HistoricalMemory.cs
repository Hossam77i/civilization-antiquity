using System;
using Game.International.Chronicle;
using Game.Time;

namespace Game.Simulation.Culture
{
    /// <summary>
    /// Persistent historical memory preserved by a settlement or civic institution.
    /// Retains collective memory of wars, victories, famines, natural disasters, and discoveries.
    /// Shapes civic identity, grievances, and collective resilience.
    /// </summary>
    public sealed class HistoricalMemory
    {
        public uint MemoryId { get; init; }
        public uint SettlementId { get; init; }
        public InternationalEventType EventType { get; init; }
        public uint CauseChronicleRecordId { get; init; }
        public HistoricalDate OccurrenceDate { get; init; }
        public float ImpactMagnitude { get; set; } // Positive for triumphs/discoveries, negative for famines/disasters
        public float DecayRatePerYear { get; init; } // e.g. 0.02 (fades over ~50 years)
        public string Narrative { get; init; }

        public HistoricalMemory(
            uint memoryId,
            uint settlementId,
            InternationalEventType eventType,
            uint causeChronicleRecordId,
            HistoricalDate occurrenceDate,
            float impactMagnitude,
            float decayRatePerYear = 0.02f,
            string narrative = "")
        {
            MemoryId = memoryId;
            SettlementId = settlementId;
            EventType = eventType;
            CauseChronicleRecordId = causeChronicleRecordId;
            OccurrenceDate = occurrenceDate;
            ImpactMagnitude = impactMagnitude;
            DecayRatePerYear = decayRatePerYear;
            Narrative = narrative;
        }

        public void StepMonthly()
        {
            // Monthly decay rate = yearly / 12
            float decay = (DecayRatePerYear / 12.0f);
            if (ImpactMagnitude > 0f)
            {
                ImpactMagnitude = Math.Max(0f, ImpactMagnitude - decay);
            }
            else if (ImpactMagnitude < 0f)
            {
                ImpactMagnitude = Math.Min(0f, ImpactMagnitude + decay);
            }
        }
    }
}
