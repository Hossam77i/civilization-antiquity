using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science
{
    /// <summary>
    /// Systematically verified scientific knowledge entity (Tier 3).
    /// Grounded in causal observations and validated hypotheses.
    /// Tracks multidimensional quality, verification state, and historical accessibility.
    /// </summary>
    public sealed class ScientificKnowledge
    {
        public uint KnowledgeId { get; init; }
        public ScientificDomain Domain { get; init; }
        public EpistemologicalTier Tier { get; private set; }
        public string CanonicalTag { get; init; }
        public List<uint> SourceHypothesisIds { get; }
        public List<uint> SourceObservationIds { get; }
        public float Confidence { get; private set; }
        public QualityVector Quality { get; private set; }
        public uint PrimaryDiscovererAgentId { get; init; }
        public uint OriginInstitutionId { get; init; }
        public HistoricalDate DiscoveredDate { get; init; }
        public VerificationState VerificationState { get; private set; }
        public KnowledgeAccessibility Accessibility { get; private set; }
        public int TotalReplications { get; private set; }
        public float CodificationLevel { get; set; }
        public float ActivePracticeFrequency { get; set; }
        public bool IsFalsified { get; private set; }

        public ScientificKnowledge(
            uint knowledgeId,
            ScientificDomain domain,
            string canonicalTag,
            IReadOnlyCollection<uint> sourceHypothesisIds,
            IReadOnlyCollection<uint> sourceObservationIds,
            QualityVector initialQuality,
            uint primaryDiscovererAgentId,
            uint originInstitutionId,
            HistoricalDate discoveredDate,
            float initialConfidence = 0.50f,
            float codificationLevel = 0.20f)
        {
            KnowledgeId = knowledgeId;
            Domain = domain;
            Tier = EpistemologicalTier.ScientificKnowledge;
            CanonicalTag = canonicalTag ?? throw new ArgumentNullException(nameof(canonicalTag));
            SourceHypothesisIds = new List<uint>(sourceHypothesisIds ?? Array.Empty<uint>());
            SourceObservationIds = new List<uint>(sourceObservationIds ?? Array.Empty<uint>());
            Quality = initialQuality;
            PrimaryDiscovererAgentId = primaryDiscovererAgentId;
            OriginInstitutionId = originInstitutionId;
            DiscoveredDate = discoveredDate;
            Confidence = Math.Clamp(initialConfidence, 0.10f, 0.99f);
            VerificationState = VerificationState.Unverified;
            Accessibility = KnowledgeAccessibility.Accessible;
            TotalReplications = 0;
            CodificationLevel = Math.Clamp(codificationLevel, 0.0f, 1.0f);
            ActivePracticeFrequency = 1.0f;
            IsFalsified = false;
        }

        public void RecordReplication(in QualityVector newEvidence, bool isIndependent)
        {
            TotalReplications++;
            float weight = isIndependent ? 0.35f : 0.15f;
            Quality = Quality.Blend(in newEvidence, weight);

            Confidence = Math.Min(0.99f, Confidence + (isIndependent ? 0.08f : 0.03f) * (1.0f - Confidence));

            if (TotalReplications >= 3 && VerificationState < VerificationState.PeerVerified)
            {
                VerificationState = VerificationState.PeerVerified;
            }
            if (TotalReplications >= 6 && VerificationState < VerificationState.Replicated)
            {
                VerificationState = VerificationState.Replicated;
            }
        }

        public void AdvanceTier(EpistemologicalTier newTier)
        {
            if (newTier > Tier)
            {
                Tier = newTier;
            }
        }

        public void SetAccessibility(KnowledgeAccessibility accessibility)
        {
            Accessibility = accessibility;
        }

        public void ApplyDecay(float decayRate)
        {
            // Tacit knowledge unpracticed and unwritten decays
            float vulnerability = (1.0f - CodificationLevel) * (1.0f - ActivePracticeFrequency);
            float qualityLoss = decayRate * vulnerability;

            if (qualityLoss > 0.001f)
            {
                Quality = new QualityVector(
                    Quality.Completeness * (1.0f - qualityLoss),
                    Quality.Accuracy * (1.0f - qualityLoss * 0.5f),
                    Quality.Specificity * (1.0f - qualityLoss),
                    Quality.Reproducibility * (1.0f - qualityLoss * 0.75f)
                );

                Confidence = Math.Max(0.05f, Confidence - qualityLoss);

                if (Confidence < 0.20f && Accessibility == KnowledgeAccessibility.Accessible)
                {
                    Accessibility = KnowledgeAccessibility.LostLocally;
                }
            }
        }

        public void MarkFalsified()
        {
            IsFalsified = true;
            Confidence = 0.01f;
        }
    }
}
