using System;
using System.Collections.Generic;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Engines
{
    /// <summary>
    /// Inductively synthesizes hypotheses from empirical observations,
    /// tracks confidence, and evaluates experimental evidence to support or refute propositions.
    /// </summary>
    public sealed class HypothesisEngine
    {
        private uint _nextHypothesisId;

        public HypothesisEngine(uint initialHypothesisId = 1)
        {
            _nextHypothesisId = initialHypothesisId;
        }

        public uint NextHypothesisId => _nextHypothesisId;

        public void RestoreNextId(uint nextId)
        {
            _nextHypothesisId = Math.Max(_nextHypothesisId, nextId);
        }

        /// <summary>
        /// Inductively formulates a new hypothesis from an ensemble of initial observations.
        /// </summary>
        public ScientificHypothesis FormulateHypothesis(
            IndividualAgentState proposer,
            IReadOnlyList<ScientificObservation> observations,
            ScientificDomain domain,
            string propositionTag,
            string proposedMechanism,
            HistoricalDate formulatedDate,
            string targetTechniqueTag = "")
        {
            if (observations == null || observations.Count == 0)
                throw new ArgumentException("Cannot formulate hypothesis without observations.", nameof(observations));

            uint id = _nextHypothesisId++;

            // Calculate aggregate initial confidence
            float sumQuality = 0f;
            var obsIds = new uint[observations.Count];
            for (int i = 0; i < observations.Count; i++)
            {
                sumQuality += observations[i].ObservationQuality;
                obsIds[i] = observations[i].ObservationId;
            }

            float meanQuality = sumQuality / observations.Count;
            float proposerAcumen = proposer != null ? (byte)proposer.SkillTier / 5.0f : 0.40f;
            float initialConfidence = Math.Clamp((meanQuality * 0.60f) + (proposerAcumen * 0.40f), 0.15f, 0.75f);

            return new ScientificHypothesis(
                id,
                obsIds,
                proposer?.AgentId ?? 0,
                propositionTag,
                proposedMechanism,
                domain,
                formulatedDate,
                initialConfidence,
                targetTechniqueTag);
        }

        /// <summary>
        /// Evaluates new empirical evidence against an active hypothesis.
        /// </summary>
        public void EvaluateEvidence(
            ScientificHypothesis hypothesis,
            ScientificObservation observation,
            float toleranceThreshold = 0.25f)
        {
            if (hypothesis == null || observation == null) return;

            float deviation = MathF.Abs(observation.MeasuredValue - observation.ExpectedValue);
            float normalizedError = observation.ExpectedValue != 0f ? deviation / MathF.Abs(observation.ExpectedValue) : deviation;

            if (normalizedError <= toleranceThreshold)
            {
                // Supporting observation
                float weight = observation.ObservationQuality * 0.20f;
                hypothesis.AddSupportingObservation(observation.ObservationId, weight);
            }
            else
            {
                // Contradictory observation
                float weight = observation.ObservationQuality * 0.25f;
                hypothesis.AddContradictoryObservation(observation.ObservationId, weight);
            }
        }
    }
}
