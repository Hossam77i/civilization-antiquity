using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Governs knowledge maintenance, physical document decay, tacit degradation through disuse,
    /// and causal technological obsolescence.
    /// Stage 2.1-C-H: Maintenance, Depreciation & Obsolescence.
    /// Pure domain engine; zero-allocation in steady-state.
    /// </summary>
    public sealed class KnowledgeLifecycleEngine
    {
        public const int DaysPerHistoricalYear = 360;

        /// <summary>
        /// Annual step evaluating maintenance, decay, and obsolescence of holdings and artifacts.
        /// </summary>
        public void StepAnnualLifecycle(
            KnowledgeRepository repo,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (repo == null) return;

            // 1. Evaluate Holding Disuse & Tacit Decay
            for (int i = 0; i < repo.Holdings.Count; i++)
            {
                var holding = repo.Holdings[i];
                if (!holding.IsActive) continue;

                int daysSincePractice = (currentDate.Year - holding.LastPracticedDate.Year) * DaysPerHistoricalYear +
                                        (currentDate.Month - holding.LastPracticedDate.Month) * 30 +
                                        (currentDate.Day - holding.LastPracticedDate.Day);

                // If disused for more than 5 years (1800 days)
                if (daysSincePractice > 1800)
                {
                    float decayRate = 0.05f;
                    float newTacit = Math.Max(0.05f, holding.TacitDepth - decayRate);
                    float newMastery = Math.Max(0.05f, holding.PracticalMastery - decayRate);

                    holding.UpdateDepths(newTacit, holding.ExplicitDepth, holding.CodificationLevel);
                    holding.UpdateMastery(newMastery, holding.TheoreticalUnderstanding);

                    // Condition degradation
                    if (daysSincePractice > 7200 && holding.Condition < KnowledgeCondition.Fragmentary)
                    {
                        holding.SetCondition(KnowledgeCondition.Fragmentary);
                        chronicle?.RecordEvent(
                            holding.HoldingId,
                            InternationalEventType.KnowledgeHoldingDegraded,
                            holding.Holder.KingdomId,
                            holding.Holder.SettlementId,
                            1,
                            currentDate,
                            1,
                            $"Knowledge holding #{holding.HoldingId} has degraded to Fragmentary due to 20+ years of disuse.");
                    }
                    else if (daysSincePractice > 3600 && holding.Condition < KnowledgeCondition.Degraded)
                    {
                        holding.SetCondition(KnowledgeCondition.Degraded);
                    }
                }
            }

            // 2. Evaluate Codified Knowledge Physical Artifact Decay
            for (int a = 0; a < repo.Artifacts.Count; a++)
            {
                var artifact = repo.Artifacts[a];
                if (artifact.PreservationQuality <= 0.0f) continue;

                artifact.DecayPreservation(0.01f); // 1 year decay

                if (artifact.PreservationQuality <= 0.0f)
                {
                    chronicle?.RecordEvent(
                        artifact.ArtifactId,
                        InternationalEventType.CodifiedArtifactDecayed,
                        1,
                        1,
                        1,
                        currentDate,
                        1,
                        $"Codified Artifact #{artifact.ArtifactId} ('{artifact.Title}') has disintegrated completely.");
                }
            }
        }

        /// <summary>
        /// Explicitly marks a holding obsolescent due to economic displacement by a superior validated technology.
        /// </summary>
        public void MarkHoldingObsolescent(
            KnowledgeHolding holding,
            uint supersedingKnowledgeId,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (holding == null) return;

            holding.SetCondition(KnowledgeCondition.Degraded);
            chronicle?.RecordEvent(
                holding.HoldingId,
                InternationalEventType.KnowledgeHoldingObsolescent,
                holding.Holder.KingdomId,
                holding.Holder.SettlementId,
                1,
                currentDate,
                1,
                $"Holding #{holding.HoldingId} for Knowledge #{holding.KnowledgeId} rendered obsolescent by Knowledge #{supersedingKnowledgeId}.");
        }
    }
}
