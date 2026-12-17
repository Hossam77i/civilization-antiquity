using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.History
{
    /// <summary>
    /// Represents an emergent macro-historical epoch or trajectory (e.g. Golden Age,
    /// Civil War, Dark Age, Commercial Boom, Reform) recognized dynamically by the simulation.
    /// Synthesizes causes, key milestones, and long-term societal consequences without script-forcing.
    /// </summary>
    public sealed class MacroHistoricalArc
    {
        public uint ArcId { get; set; }
        public MacroHistoricalArcType ArcType { get; set; }
        public uint PrimaryPolityId { get; set; }
        public uint PrimarySettlementId { get; set; }
        public HistoricalDate StartDate { get; set; }
        public HistoricalDate EndDate { get; set; }
        public bool IsActive { get; set; }
        public uint RootCauseEventId { get; set; }
        private readonly List<uint> _keyMilestoneEventIds = new(8);
        public float HistoricalSignificance { get; set; }
        public string NarrativeSummary { get; set; }

        public IReadOnlyList<uint> KeyMilestoneEventIds => _keyMilestoneEventIds;
        public List<uint> MilestoneEventIdsDirect => _keyMilestoneEventIds;

        public MacroHistoricalArc() { }

        public MacroHistoricalArc(
            uint arcId,
            MacroHistoricalArcType arcType,
            uint primaryPolityId,
            uint primarySettlementId,
            HistoricalDate startDate,
            uint rootCauseEventId,
            float initialSignificance,
            string summary)
        {
            ArcId = arcId;
            ArcType = arcType;
            PrimaryPolityId = primaryPolityId;
            PrimarySettlementId = primarySettlementId;
            StartDate = startDate;
            EndDate = default;
            IsActive = true;
            RootCauseEventId = rootCauseEventId;
            HistoricalSignificance = initialSignificance;
            NarrativeSummary = summary ?? string.Empty;

            if (rootCauseEventId > 0)
            {
                _keyMilestoneEventIds.Add(rootCauseEventId);
            }
        }

        public void AddMilestone(uint eventId, float significanceBoost = 5f)
        {
            if (eventId > 0 && !_keyMilestoneEventIds.Contains(eventId))
            {
                _keyMilestoneEventIds.Add(eventId);
                HistoricalSignificance += significanceBoost;
            }
        }

        public void Conclude(HistoricalDate endDate, string conclusionSummary = null)
        {
            IsActive = false;
            EndDate = endDate;
            if (!string.IsNullOrEmpty(conclusionSummary))
            {
                NarrativeSummary = $"{NarrativeSummary} {conclusionSummary}".Trim();
            }
        }
    }
}
