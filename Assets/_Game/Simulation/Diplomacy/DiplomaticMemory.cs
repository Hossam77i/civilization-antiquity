using System;
using Game.Time;

namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Represents a discrete historical event remembered by a polity, influencing bilateral relations.
    /// Memories attenuate over time via exponential decay, modeling generational forgetting.
    /// </summary>
    public sealed class DiplomaticMemory
    {
        public uint MemoryId { get; set; }
        public DiplomaticMemoryType MemoryType { get; set; }
        public HistoricalDate IncurredDate { get; set; }
        public float Impact { get; set; } // -1.0f (deep grudge/betrayal) to +1.0f (heroic alliance/aid)
        public float DecayRatePerYear { get; set; } // e.g. 0.05f = ~14-year half-life
        public string Description { get; set; }

        public DiplomaticMemory() { }

        public DiplomaticMemory(
            uint memoryId,
            DiplomaticMemoryType memoryType,
            HistoricalDate incurredDate,
            float impact,
            float decayRatePerYear = 0.05f,
            string description = "")
        {
            MemoryId = memoryId;
            MemoryType = memoryType;
            IncurredDate = incurredDate;
            Impact = Math.Clamp(impact, -1.0f, 1.0f);
            DecayRatePerYear = decayRatePerYear;
            Description = description;
        }

        /// <summary>
        /// Computes the current effective weight of this memory given the current simulation date.
        /// Zero allocations.
        /// </summary>
        public float GetEffectiveWeight(HistoricalDate currentDate)
        {
            int elapsedYears = currentDate.Year - IncurredDate.Year;
            if (elapsedYears < 0) elapsedYears = 0;

            float decayMultiplier = MathF.Exp(-DecayRatePerYear * elapsedYears);
            return Impact * decayMultiplier;
        }
    }
}
