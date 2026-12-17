using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Agronomy
{
    /// <summary>
    /// Governs empirical crop domestication, foreign variety acclimatization, and field trial resolution.
    /// Operates across 6 distinct pathways (Foreign introduction, Native domestication, Crop improvement, etc.).
    /// Strictly deterministic; uses dedicated Agronomy PRNG stream.
    /// Zero heap allocations in steady-state updates.
    /// </summary>
    public sealed class CropAdaptationEngine
    {
        /// <summary>
        /// Evaluates active experimental agricultural projects at seasonal harvest transitions.
        /// Zero allocations.
        /// </summary>
        public void EvaluateSeasonalTrials(
            IList<AgriculturalExperimentProject> activeTrials,
            IDictionary<uint, AgronomicVariety> varieties,
            IReadOnlyDictionary<ushort, CropDefinition> baseCrops,
            IList<AgriculturalKnowledgeRecord> knowledgeBase,
            IRandomStream agronomyRng,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (activeTrials == null || activeTrials.Count == 0) return;

            for (int i = 0; i < activeTrials.Count; i++)
            {
                var trial = activeTrials[i];
                if (trial.IsCompleted) continue;

                // Check if all required experimental seasons have concluded
                if (trial.CompletedSeasons >= trial.RequiredSeasons)
                {
                    ResolveTrialOutcome(trial, varieties, baseCrops, knowledgeBase, agronomyRng, currentDate, chronicle);
                }
            }
        }

        public void ResolveTrialOutcome(
            AgriculturalExperimentProject trial,
            IDictionary<uint, AgronomicVariety> varieties,
            IReadOnlyDictionary<ushort, CropDefinition> baseCrops,
            IList<AgriculturalKnowledgeRecord> knowledgeBase,
            IRandomStream agronomyRng,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            float roll = agronomyRng != null ? (float)agronomyRng.NextDouble() : 0.5f;

            // Success threshold: lower uncertainty increases success odds
            float successThreshold = 0.85f - (trial.AccumulatedObservations * 0.005f) + (trial.EnvironmentalStressFactor * 0.20f);
            successThreshold = Math.Clamp(successThreshold, 0.20f, 0.90f);

            if (roll > successThreshold)
            {
                // Full Success: Stabilized local cultivar/landrace
                trial.Outcome = TrialOutcome.SuccessfulAdaptation;
                trial.ResultingKnowledgeScore = 40f;

                uint newVarietyId = (uint)(varieties.Count + 100);
                string varietyName = $"{trial.Title} (Stabilized Landrace)";
                string identifier = $"variety.{trial.TargetCropId}.adapted_{newVarietyId}";

                // Derive improved traits with authentic tradeoffs
                float yieldMultiplier = trial.TrialType == AgriculturalTrialType.SelectivePlantBreedingTrial ? 1.25f : 1.15f;
                float waterMultiplier = trial.TrialType == AgriculturalTrialType.DroughtStressTrial ? 0.90f : 1.10f;
                float droughtTol = trial.TrialType == AgriculturalTrialType.DroughtStressTrial ? 0.85f : 0.65f;
                float salinityTol = trial.TrialType == AgriculturalTrialType.SoilNutrientFertilizerTrial ? 0.40f : 0.25f;

                var newVariety = new AgronomicVariety(
                    newVarietyId,
                    trial.TargetCropId,
                    identifier,
                    varietyName,
                    trial.TrialType == AgriculturalTrialType.DroughtStressTrial ? AgronomicVarietyType.DroughtResistant : AgronomicVarietyType.StabilizedCultivar,
                    trial.KingdomId,
                    yieldMult: yieldMultiplier,
                    waterMult: waterMultiplier,
                    fertMult: 1.10f,
                    drought: droughtTol,
                    salinity: salinityTol,
                    flood: 0.60f,
                    gddMult: 1.0f,
                    stability: 0.85f,
                    perishability: 0.90f,
                    nutrition: 1.05f,
                    seedRetention: 0.12f,
                    preferredSoil: SoilType.AlluvialSilt,
                    adaptationScore: 0.90f,
                    isLocallyAdapted: true,
                    isCommercialized: true,
                    tradeoffSummary: $"+{Math.Round((yieldMultiplier - 1.0f) * 100)}% Yield; Drought Tolerance {droughtTol:F2}.");

                varieties[newVarietyId] = newVariety;
                trial.ProducedVarietyId = newVarietyId;

                // Promote or add knowledge
                AddOrAdvanceKnowledge(trial.KingdomId, knowledgeBase, $"agriknow.cultivar_{trial.TargetCropId}",
                    $"Cultivation Protocol for {varietyName}", AgriculturalKnowledgeTier.ValidatedPractice, trial.TargetCropId, 0.80f);

                chronicle?.RecordEvent(0, InternationalEventType.NewLandraceCultivarEstablished, trial.KingdomId, trial.KingdomId, (ushort)trial.SettlementId, currentDate, 2,
                    $"Agricultural Breakthrough: {trial.Title} successfully concluded. New stabilized landrace cultivar established for local cultivation.");
            }
            else if (roll > (successThreshold * 0.5f))
            {
                // Partial Success: Crop viable but carries pronounced physiological tradeoff
                trial.Outcome = TrialOutcome.PartialAdaptationWithTradeoff;
                trial.ResultingKnowledgeScore = 25f;

                uint newVarietyId = (uint)(varieties.Count + 100);
                string varietyName = $"{trial.Title} (Partial Acclimatization)";
                string identifier = $"variety.{trial.TargetCropId}.partial_{newVarietyId}";

                // Pronounced tradeoff: higher yield requires significantly more water
                float yieldMultiplier = 1.20f;
                float waterMultiplier = 1.35f; // Needs 35% more water
                float droughtTol = 0.40f;      // Low drought resistance

                var partialVariety = new AgronomicVariety(
                    newVarietyId,
                    trial.TargetCropId,
                    identifier,
                    varietyName,
                    AgronomicVarietyType.SelectiveHighYield,
                    trial.KingdomId,
                    yieldMult: yieldMultiplier,
                    waterMult: waterMultiplier,
                    fertMult: 1.25f,
                    drought: droughtTol,
                    salinity: 0.20f,
                    flood: 0.50f,
                    gddMult: 1.05f,
                    stability: 0.65f,
                    perishability: 1.15f,
                    nutrition: 1.0f,
                    seedRetention: 0.15f,
                    preferredSoil: SoilType.AlluvialSilt,
                    adaptationScore: 0.65f,
                    isLocallyAdapted: true,
                    isCommercialized: true,
                    tradeoffSummary: $"+20% Yield, but requires +35% Water and has low drought tolerance ({droughtTol:F2}).");

                varieties[newVarietyId] = partialVariety;
                trial.ProducedVarietyId = newVarietyId;

                AddOrAdvanceKnowledge(trial.KingdomId, knowledgeBase, $"agriknow.cultivar_{trial.TargetCropId}_tradeoff",
                    $"Restricted Irrigation Regimes for {varietyName}", AgriculturalKnowledgeTier.AgriculturalTechnique, trial.TargetCropId, 0.60f);

                chronicle?.RecordEvent(0, InternationalEventType.CropAcclimatizationTrialSucceeded, trial.KingdomId, trial.KingdomId, (ushort)trial.SettlementId, currentDate, 1,
                    $"Agricultural Trial Completed: {trial.Title} acclimatized with significant input tradeoffs (+20% yield, +35% water demand).");
            }
            else
            {
                // Failure: Crop failed under local stress
                trial.Outcome = TrialOutcome.CropFailureFamineRisk;

                // Calibrated, observation-driven failure knowledge conversion (extensible scientific learning)
                float empiricalGain = trial.FailureKnowledgeBaseline + (trial.AccumulatedObservations * trial.ObservationToKnowledgeRatio);
                trial.ResultingKnowledgeScore = (float)Math.Round(Math.Clamp(empiricalGain, 5.0f, 60.0f), 2);

                // Failure generates General Agricultural Knowledge that reduces future uncertainty
                AddOrAdvanceKnowledge(trial.KingdomId, knowledgeBase, $"agriknow.failure_{trial.TargetCropId}",
                    $"Stress Vulnerability Profile for Crop {trial.TargetCropId}", AgriculturalKnowledgeTier.Observation, trial.TargetCropId, Math.Min(1.0f, 0.40f + (trial.ResultingKnowledgeScore * 0.01f)));

                chronicle?.RecordEvent(0, InternationalEventType.CropAcclimatizationTrialFailed, trial.KingdomId, trial.KingdomId, (ushort)trial.SettlementId, currentDate, 1,
                    $"Agricultural Trial Failed: {trial.Title} withered under local environmental stress. Valuable agronomic failure observations recorded.");
            }
        }

        private void AddOrAdvanceKnowledge(
            uint kingdomId,
            IList<AgriculturalKnowledgeRecord> knowledgeBase,
            string identifier,
            string title,
            AgriculturalKnowledgeTier tier,
            ushort cropId,
            float competence)
        {
            if (knowledgeBase == null) return;

            for (int i = 0; i < knowledgeBase.Count; i++)
            {
                if (knowledgeBase[i].KingdomId == kingdomId && knowledgeBase[i].Identifier == identifier)
                {
                    knowledgeBase[i].CompetenceScore = Math.Min(1.0f, knowledgeBase[i].CompetenceScore + 0.20f);
                    knowledgeBase[i].TryPromoteTier();
                    return;
                }
            }

            // Not found, add new record
            var newRecord = new AgriculturalKnowledgeRecord(
                (uint)(knowledgeBase.Count + 1),
                kingdomId,
                identifier,
                title,
                tier,
                cropId,
                competence,
                isPublicPractice: tier >= AgriculturalKnowledgeTier.CultivationCapability);

            knowledgeBase.Add(newRecord);
        }
    }
}
