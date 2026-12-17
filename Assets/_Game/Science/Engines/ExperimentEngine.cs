using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Engines
{
    /// <summary>
    /// Executes controlled experimental science projects through a deterministic lifecycle.
    /// Manages trial progression, pyrotechnic apparatus wear, and empirical outcome resolution.
    /// </summary>
    public sealed class ExperimentEngine
    {
        private uint _nextExperimentId;

        public ExperimentEngine(uint initialExperimentId = 1)
        {
            _nextExperimentId = initialExperimentId;
        }

        public uint NextExperimentId => _nextExperimentId;

        public void RestoreNextId(uint nextId)
        {
            _nextExperimentId = Math.Max(_nextExperimentId, nextId);
        }

        public ResearchExperiment ProposeExperiment(
            IndividualAgentState leadResearcher,
            IReadOnlyCollection<IndividualAgentState> assistants,
            ResearchInstitution institution,
            ScientificHypothesis hypothesis,
            ScientificDomain domain,
            string procedure,
            HistoricalDate startDate,
            ushort durationDays = 30,
            float fundingSilver = 20f,
            float laborHours = 120f,
            float expectedValue = 1.0f,
            uint linkedMaterialProcessId = 0)
        {
            if (hypothesis == null) throw new ArgumentNullException(nameof(hypothesis));
            if (institution == null) throw new ArgumentNullException(nameof(institution));

            uint id = _nextExperimentId++;

            var assistantIds = new List<uint>();
            if (assistants != null)
            {
                foreach (var a in assistants)
                {
                    if (a != null) assistantIds.Add(a.AgentId);
                }
            }

            var exp = new ResearchExperiment(
                id,
                leadResearcher?.AgentId ?? 0,
                assistantIds,
                institution.InstitutionId,
                hypothesis.HypothesisId,
                domain,
                procedure,
                startDate,
                durationDays,
                fundingSilver,
                laborHours,
                institution.ApparatusTier,
                expectedValue,
                linkedMaterialProcessId);

            exp.TransitionLifecycle(ExperimentLifecycle.Prepared);
            return exp;
        }

        public void StepExperiment(
            ResearchExperiment experiment,
            ResearchInstitution institution,
            IndividualAgentState leadResearcher,
            ScientificHypothesis hypothesis,
            ObservationEngine observationEngine,
            HistoricalDate currentDate,
            IRandomStream random,
            IList<ScientificObservation> observationsSink = null)
        {
            if (experiment == null || experiment.Lifecycle == ExperimentLifecycle.Completed) return;

            bool readyForAnalysis = experiment.AdvanceDay();
            if (readyForAnalysis && experiment.Lifecycle == ExperimentLifecycle.Analysis)
            {
                ResolveExperimentOutcome(
                    experiment,
                    institution,
                    leadResearcher,
                    hypothesis,
                    observationEngine,
                    currentDate,
                    random,
                    observationsSink);
            }
        }

        private void ResolveExperimentOutcome(
            ResearchExperiment experiment,
            ResearchInstitution institution,
            IndividualAgentState leadResearcher,
            ScientificHypothesis hypothesis,
            ObservationEngine observationEngine,
            HistoricalDate currentDate,
            IRandomStream random,
            IList<ScientificObservation> observationsSink = null)
        {
            float leadSkill = leadResearcher != null ? (byte)leadResearcher.SkillTier / 5.0f : 0.40f;
            float apparatus = institution?.ApparatusTier ?? experiment.ApparatusTier;
            float fundingRatio = Math.Clamp(experiment.AllocatedFundingSilver / 20.0f, 0.20f, 1.50f);
            float baseChance = (leadSkill * 0.40f) + (apparatus * 0.35f) + (hypothesis.Confidence * 0.15f) + (fundingRatio * 0.10f);
            baseChance = Math.Clamp(baseChance, 0.05f, 0.95f);

            float pSuccess = baseChance * 0.70f;
            float pPartial = baseChance * 0.20f;
            float pUnexpected = 0.04f;
            float pInconclusive = 0.04f;

            float thresholdSuccess = pSuccess;
            float thresholdPartial = thresholdSuccess + pPartial;
            float thresholdFailure = 1.0f - pUnexpected - pInconclusive;
            float thresholdInconclusive = 1.0f - pUnexpected;

            float roll = (float)random.NextDouble();

            ExperimentOutcome outcome;
            float actualValue;
            float knowledgeDelta;

            if (roll < thresholdSuccess)
            {
                // Full Success
                outcome = ExperimentOutcome.Success;
                actualValue = experiment.ExpectedObservationValue * (0.95f + (float)random.NextDouble() * 0.10f);
                knowledgeDelta = 0.20f + leadSkill * 0.15f;
            }
            else if (roll < thresholdPartial)
            {
                // Partial Success
                outcome = ExperimentOutcome.PartialSuccess;
                actualValue = experiment.ExpectedObservationValue * (0.75f + (float)random.NextDouble() * 0.35f);
                knowledgeDelta = 0.08f + leadSkill * 0.08f;
            }
            else if (roll < thresholdFailure)
            {
                // Controlled Failure
                outcome = ExperimentOutcome.Failure;
                actualValue = 0f;

                // Failure Knowledge Scaling Formula:
                // Delta Q_neg = K_fail * (0.50 + 0.50 * S_investigator) * E_apparatus * D_documentation
                float kFail = 0.08f;
                float docQuality = institution != null && institution.ArchiveScrollCount > 20 ? 0.90f : 0.50f;
                knowledgeDelta = kFail * (0.50f + 0.50f * leadSkill) * apparatus * docQuality;
            }
            else if (roll < thresholdInconclusive)
            {
                // Inconclusive / Interrupted
                outcome = ExperimentOutcome.Inconclusive;
                actualValue = experiment.ExpectedObservationValue * 0.50f;
                knowledgeDelta = 0.02f;
            }
            else
            {
                // Serendipitous Unexpected Result
                outcome = ExperimentOutcome.UnexpectedResult;
                actualValue = experiment.ExpectedObservationValue * 1.85f;
                knowledgeDelta = 0.18f + leadSkill * 0.10f;
            }

            experiment.Complete(outcome, actualValue, knowledgeDelta, currentDate);

            // Apparatus wear
            institution?.DegradeApparatus(0.015f);

            // Generate resulting observation
            if (observationEngine != null)
            {
                string tag = outcome == ExperimentOutcome.Failure 
                    ? $"{experiment.ExperimentalProcedure}.NegativeBoundary" 
                    : $"{experiment.ExperimentalProcedure}.TrialResult";

                var obs = observationEngine.RecordObservation(
                    leadResearcher,
                    experiment.TargetDomain,
                    institution?.SettlementId ?? 1,
                    1,
                    currentDate,
                    tag,
                    actualValue,
                    experiment.ExpectedObservationValue,
                    apparatus,
                    environmentalContext: 0.5f,
                    documentationQuality: institution?.ArchiveScrollCount > 10 ? 0.8f : 0.5f,
                    provenance: $"Experiment#{experiment.ExperimentId}.{outcome}",
                    parentExperimentId: experiment.ExperimentId);

                experiment.AddObservation(obs.ObservationId);
                observationsSink?.Add(obs);
            }
        }
    }
}
