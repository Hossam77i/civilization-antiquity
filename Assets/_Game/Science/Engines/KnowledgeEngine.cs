using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Science.Engines
{
    /// <summary>
    /// Manages the formalization, quality aggregation, Bayesian updating,
    /// accessibility regimes, and historical decay of scientific knowledge.
    /// </summary>
    public sealed class KnowledgeEngine
    {
        private uint _nextKnowledgeId;

        public KnowledgeEngine(uint initialKnowledgeId = 1)
        {
            _nextKnowledgeId = initialKnowledgeId;
        }

        public uint NextKnowledgeId => _nextKnowledgeId;

        public void RestoreNextId(uint nextId)
        {
            _nextKnowledgeId = Math.Max(_nextKnowledgeId, nextId);
        }

        /// <summary>
        /// Formalizes verified experimental findings and a supported hypothesis into formal scientific knowledge.
        /// </summary>
        public ScientificKnowledge SynthesizeKnowledge(
            ScientificHypothesis hypothesis,
            IReadOnlyCollection<ScientificObservation> observations,
            uint primaryDiscovererId,
            uint originInstitutionId,
            HistoricalDate discoveredDate,
            float initialCodificationLevel = 0.30f)
        {
            if (hypothesis == null) throw new ArgumentNullException(nameof(hypothesis));

            uint id = _nextKnowledgeId++;

            // Initial quality vector derived from hypothesis confidence and observation mean
            float completeness = Math.Clamp(hypothesis.Confidence * 0.85f, 0.20f, 0.95f);
            float accuracy = Math.Clamp(hypothesis.Confidence * 0.90f, 0.20f, 0.95f);
            float specificity = Math.Clamp(initialCodificationLevel * 0.70f + 0.30f, 0.20f, 0.95f);
            float reproducibility = 0.50f; // Baseline until independent testing

            var quality = new QualityVector(completeness, accuracy, specificity, reproducibility);

            var obsIds = new List<uint>();
            if (observations != null)
            {
                foreach (var obs in observations) obsIds.Add(obs.ObservationId);
            }

            return new ScientificKnowledge(
                id,
                hypothesis.Domain,
                hypothesis.PropositionTag,
                new[] { hypothesis.HypothesisId },
                obsIds,
                quality,
                primaryDiscovererId,
                originInstitutionId,
                discoveredDate,
                hypothesis.Confidence,
                initialCodificationLevel);
        }

        /// <summary>
        /// Synthesizes formal scientific knowledge directly from empirical experiment observations.
        /// </summary>
        public ScientificKnowledge SynthesizeEmpiricalKnowledge(
            ScientificDomain domain,
            string canonicalTag,
            uint primaryDiscovererId,
            uint originInstitutionId,
            HistoricalDate discoveredDate,
            IReadOnlyCollection<uint> observationIds,
            QualityVector initialQuality,
            float initialConfidence = 0.60f,
            float initialCodificationLevel = 0.30f)
        {
            uint id = _nextKnowledgeId++;
            return new ScientificKnowledge(
                id,
                domain,
                canonicalTag,
                Array.Empty<uint>(),
                observationIds,
                initialQuality,
                primaryDiscovererId,
                originInstitutionId,
                discoveredDate,
                initialConfidence,
                initialCodificationLevel);
        }

        /// <summary>
        /// Updates an existing knowledge record with independent experimental evidence.
        /// </summary>
        public void IncorporateReplicationEvidence(
            ScientificKnowledge knowledge,
            QualityVector replicationQuality,
            bool isIndependentInstitution)
        {
            if (knowledge == null || knowledge.IsFalsified) return;

            knowledge.RecordReplication(replicationQuality, isIndependentInstitution);
        }

        /// <summary>
        /// Executes annual knowledge decay for unpracticed or oral traditions.
        /// </summary>
        public void ExecuteAnnualDecay(
            IEnumerable<ScientificKnowledge> knowledgeRecords,
            float baseDecayRate = 0.05f)
        {
            if (knowledgeRecords == null) return;

            foreach (var k in knowledgeRecords)
            {
                if (k.Accessibility != KnowledgeAccessibility.LostLocally && !k.IsFalsified)
                {
                    k.ApplyDecay(baseDecayRate);
                }
            }
        }

        /// <summary>
        /// Rediscover lost or obscured historical knowledge from archaeological/scriptorium study.
        /// </summary>
        public bool TryRediscoverKnowledge(
            ScientificKnowledge knowledge,
            ResearchInstitution studyingInstitution,
            float scholarAcumen)
        {
            if (knowledge == null || knowledge.Accessibility != KnowledgeAccessibility.LostLocally)
                return false;

            if (studyingInstitution != null && studyingInstitution.ArchiveScrollCount >= 15 && scholarAcumen >= 0.60f)
            {
                knowledge.SetAccessibility(KnowledgeAccessibility.Accessible);
                return true;
            }

            return false;
        }
    }
}
