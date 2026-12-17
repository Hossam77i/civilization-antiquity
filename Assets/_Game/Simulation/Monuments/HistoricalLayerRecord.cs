using System;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Represents an immutable historical layer in the physical and cultural archaeology of a monument.
    /// Captures original construction, renovations, expansions, foreign occupation modifications, and restorations.
    /// Preserves full historical memory across multi-century generational transitions.
    /// </summary>
    public sealed class HistoricalLayerRecord
    {
        public uint LayerId { get; set; }
        public HistoricalDate Date { get; set; }
        public uint SponsoringKingdomId { get; set; }
        public string ActionSummary { get; set; }
        public float QualityContribution { get; set; }
        public float SignificanceContribution { get; set; }

        public HistoricalLayerRecord() { }

        public HistoricalLayerRecord(
            uint layerId,
            HistoricalDate date,
            uint sponsoringKingdomId,
            string actionSummary,
            float qualityContribution = 0f,
            float significanceContribution = 0f)
        {
            LayerId = layerId;
            Date = date;
            SponsoringKingdomId = sponsoringKingdomId;
            ActionSummary = actionSummary ?? "Architectural Modification";
            QualityContribution = qualityContribution;
            SignificanceContribution = significanceContribution;
        }
    }
}
