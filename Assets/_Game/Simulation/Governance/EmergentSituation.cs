using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Governance
{
    /// <summary>
    /// An actionable emergent situation, crisis, or opportunity surfaced dynamically
    /// from authoritative simulation state. Never hardcoded as a scripted event.
    /// Bridges raw simulation state to consequential player decisions.
    /// </summary>
    public sealed class EmergentSituation
    {
        public uint SituationId { get; init; }
        public SituationCategory Category { get; init; }
        public SituationSeverity Severity { get; init; }
        public string Title { get; init; }
        public string Summary { get; init; }
        public uint SettlementId { get; init; }
        public HistoricalDate DetectedDate { get; init; }
        public IReadOnlyList<string> RootCauses { get; init; }
        public bool IsResolved { get; set; } = false;

        public EmergentSituation(
            uint situationId,
            SituationCategory category,
            SituationSeverity severity,
            string title,
            string summary,
            uint settlementId,
            HistoricalDate detectedDate,
            IReadOnlyList<string> rootCauses = null)
        {
            SituationId = situationId;
            Category = category;
            Severity = severity;
            Title = title ?? "Emergent Situation";
            Summary = summary ?? string.Empty;
            SettlementId = settlementId;
            DetectedDate = detectedDate;
            RootCauses = rootCauses ?? Array.Empty<string>();
        }
    }
}
