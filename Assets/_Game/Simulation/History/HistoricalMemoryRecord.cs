using System;
using Game.Time;

namespace Game.Simulation.History
{
    /// <summary>
    /// Represents a subjective, localized historical memory of a discrete chronicle event.
    /// Supports multi-perspective historical interpretations (e.g., liberation vs conquest).
    /// Decays over time unless preserved through active civic, religious, or state commemoration.
    /// </summary>
    public sealed class HistoricalMemoryRecord
    {
        public uint MemoryId { get; set; }
        public uint OriginEventId { get; set; }
        public HistoricalDate Date { get; set; }
        public uint SettlementId { get; set; }
        public ushort TerritoryId { get; set; }
        public uint KingdomId { get; set; }
        public string PerspectiveTitle { get; set; }
        public string Narrative { get; set; }
        public float Sentiment { get; set; } // -1.0f (deep trauma/hatred) to +1.0f (triumph/glory)
        public float Salience { get; set; }  // 0.0f (forgotten) to 1.0f (central to collective identity)
        public int CommemorationCount { get; set; }
        public HistoricalMemoryTier Tier { get; set; }

        public HistoricalMemoryRecord() { }

        public HistoricalMemoryRecord(
            uint memoryId,
            uint originEventId,
            HistoricalDate date,
            uint settlementId,
            ushort territoryId,
            uint kingdomId,
            string perspectiveTitle,
            string narrative,
            float sentiment,
            float salience,
            HistoricalMemoryTier tier)
        {
            MemoryId = memoryId;
            OriginEventId = originEventId;
            Date = date;
            SettlementId = settlementId;
            TerritoryId = territoryId;
            KingdomId = kingdomId;
            PerspectiveTitle = perspectiveTitle ?? "Historical Memory";
            Narrative = narrative ?? string.Empty;
            Sentiment = Math.Clamp(sentiment, -1.0f, 1.0f);
            Salience = Math.Clamp(salience, 0.0f, 1.0f);
            CommemorationCount = 0;
            Tier = tier;
        }

        public void Commemorate(float salienceBoost = 0.20f)
        {
            CommemorationCount++;
            Salience = Math.Clamp(Salience + salienceBoost, 0.0f, 1.0f);
        }

        public void DecaySalience(float decayAmount = 0.005f)
        {
            Salience = Math.Max(0.0f, Salience - decayAmount);
        }
    }
}
