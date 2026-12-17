using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science
{
    /// <summary>
    /// Proposed explanation or relationship formulated by an educated researcher (Tier 2).
    /// Tracks confidence, supporting observations, and contradictory falsifications.
    /// </summary>
    public sealed class ScientificHypothesis
    {
        public uint HypothesisId { get; init; }
        public List<uint> OriginatingObservationIds { get; }
        public uint ProposerAgentId { get; init; }
        public string PropositionTag { get; init; }
        public string ProposedMechanism { get; init; }
        public ScientificDomain Domain { get; init; }
        public float Confidence { get; private set; }
        public HypothesisStatus Status { get; private set; }
        public List<uint> SupportingObservationIds { get; }
        public List<uint> ContradictoryObservationIds { get; }
        public string TargetTechniqueTag { get; init; }
        public HistoricalDate FormulatedDate { get; init; }

        public ScientificHypothesis(
            uint hypothesisId,
            IReadOnlyCollection<uint> originatingObservationIds,
            uint proposerAgentId,
            string propositionTag,
            string proposedMechanism,
            ScientificDomain domain,
            HistoricalDate formulatedDate,
            float initialConfidence = 0.40f,
            string targetTechniqueTag = "")
        {
            HypothesisId = hypothesisId;
            OriginatingObservationIds = new List<uint>(originatingObservationIds ?? Array.Empty<uint>());
            ProposerAgentId = proposerAgentId;
            PropositionTag = propositionTag ?? throw new ArgumentNullException(nameof(propositionTag));
            ProposedMechanism = proposedMechanism ?? string.Empty;
            Domain = domain;
            Confidence = Math.Clamp(initialConfidence, 0.05f, 0.95f);
            Status = HypothesisStatus.Proposed;
            SupportingObservationIds = new List<uint>(originatingObservationIds ?? Array.Empty<uint>());
            ContradictoryObservationIds = new List<uint>(4);
            TargetTechniqueTag = targetTechniqueTag;
            FormulatedDate = formulatedDate;
        }

        public void AddSupportingObservation(uint observationId, float evidenceWeight)
        {
            if (!SupportingObservationIds.Contains(observationId))
            {
                SupportingObservationIds.Add(observationId);
            }

            float delta = Math.Clamp(evidenceWeight, 0.01f, 0.30f) * (1.0f - Confidence);
            Confidence = Math.Min(0.99f, Confidence + delta);

            if (Confidence >= 0.70f && Status == HypothesisStatus.UnderTesting)
            {
                Status = HypothesisStatus.Supported;
            }
        }

        public void AddContradictoryObservation(uint observationId, float evidenceWeight)
        {
            if (!ContradictoryObservationIds.Contains(observationId))
            {
                ContradictoryObservationIds.Add(observationId);
            }

            float penalty = Math.Clamp(evidenceWeight, 0.05f, 0.40f);
            Confidence = Math.Max(0.01f, Confidence - penalty);

            if (Confidence < 0.20f)
            {
                Status = HypothesisStatus.Refuted;
            }
        }

        public void SetStatus(HypothesisStatus status)
        {
            Status = status;
        }
    }
}
