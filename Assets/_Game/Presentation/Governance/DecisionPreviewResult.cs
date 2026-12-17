using System;
using System.Collections.Generic;
using Game.Presentation.Commands;
using Game.Presentation.Views;

namespace Game.Presentation.Governance
{
    /// <summary>
    /// Comprehensive causal preview of a player decision prior to issuance.
    /// Segregates certain outcomes, estimated projections, systemic risks, and fog-obscured factors.
    /// </summary>
    public sealed class DecisionPreviewResult
    {
        public string DecisionId { get; set; } = string.Empty;
        public bool IsValid { get; set; }
        public CommandStatus Status { get; set; } = CommandStatus.Success;
        public string StatusExplanation { get; set; } = string.Empty;

        // Structured Causal Breakdown
        public List<string> KnownEffects { get; } = new(8);
        public List<string> EstimatedEffects { get; } = new(8);
        public List<string> IdentifiedRisks { get; } = new(8);
        public List<string> HiddenFactors { get; } = new(8);
        public List<string> Prerequisites { get; } = new(8);

        // Economic & Institutional Cost Ledger
        public string ImmediateCosts { get; set; } = string.Empty;
        public string RecurringCosts { get; set; } = string.Empty;
        public string OpportunityCosts { get; set; } = string.Empty;

        // Governance Quality Projections
        public float ImplementationFriction { get; set; }
        public float ProjectedQuality { get; set; }
        public InformationConfidenceLevel ConfidenceLevel { get; set; } = InformationConfidenceLevel.DirectObservation;
    }
}
