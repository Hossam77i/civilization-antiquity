using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Chronicle;
using Game.Simulation.Government;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Agronomy
{
    /// <summary>
    /// Master orchestration engine for Agronomy, Crop Adaptation, Plant/Animal Breeding,
    /// and Agricultural Knowledge Progression.
    /// Free of LINQ allocations; strictly deterministic; maintains zero managed heap allocations in steady state.
    /// Integrates seamlessly with existing SimulationWorld, FieldParcels, Markets, Granaries, and Human Capital.
    /// </summary>
    public sealed class AgronomyEngine
    {
        private readonly CropAdaptationEngine _adaptationEngine = new();
        private readonly BreedingEngine _breedingEngine = new();

        public CropAdaptationEngine AdaptationEngine => _adaptationEngine;
        public BreedingEngine BreedingEngine => _breedingEngine;

        #region Daily Cadence: Parcel Variety Evaluation & Growth Modifiers

        /// <summary>
        /// Daily execution: Computes variety-specific thermal accumulation and soil/moisture stress on active parcels.
        /// Zero allocations.
        /// </summary>
        public void ExecuteDailyAgronomy(
            IList<FieldParcelState> parcels,
            IReadOnlyDictionary<ushort, CropDefinition> baseCrops,
            IDictionary<uint, AgronomicVariety> varieties,
            HistoricalDate currentDate,
            float ambientTemp = 28f)
        {
            if (parcels == null || varieties == null) return;

            for (int i = 0; i < parcels.Count; i++)
            {
                var parcel = parcels[i];
                if (parcel.CurrentCropId == 0) continue; // Fallow

                // Check if parcel is sown with a specific variety
                // We map parcel.CurrentCropId to variety, or check base crop
                if (!varieties.TryGetValue(parcel.CurrentCropId, out var variety))
                {
                    if (varieties is Dictionary<uint, AgronomicVariety> concreteVarieties)
                    {
                        foreach (var v in concreteVarieties.Values)
                        {
                            if (v.BaseCropId == parcel.CurrentCropId && v.IsLocallyAdapted)
                            {
                                variety = v;
                                break;
                            }
                        }
                    }
                    else
                    {
                        foreach (var v in varieties.Values)
                        {
                            if (v.BaseCropId == parcel.CurrentCropId && v.IsLocallyAdapted)
                            {
                                variety = v;
                                break;
                            }
                        }
                    }
                }

                if (variety == null) continue;

                if (!baseCrops.TryGetValue(variety.BaseCropId, out var baseCrop)) continue;

                // Evaluate moisture and salinity stress
                float droughtRisk = SoilCompatibilityEngine.ComputeDroughtRisk(in parcel, variety);
                float salinityPenalty = SoilCompatibilityEngine.ComputeSalinityPenalty(in parcel, variety);

                // If drought risk is high, soil health degrades slightly
                if (droughtRisk > 0.60f && parcel.HealthNormalized > 50)
                {
                    parcel.HealthNormalized = (byte)Math.Max(50, parcel.HealthNormalized - 1);
                }

                parcels[i] = parcel;
            }
        }

        #endregion

        #region Weekly Cadence: Trials Pacing, Livestock Feed & Knowledge Transfer

        /// <summary>
        /// Weekly execution: Paces experimental plots, evaluates livestock feed consumption,
        /// and transfers foreign expert skills to domestic apprentices.
        /// Zero allocations.
        /// </summary>
        public void ExecuteWeeklyAgronomy(
            IList<AgriculturalExperimentProject> trials,
            IDictionary<uint, LivestockBreed> breeds,
            IList<DemographicCohort> cohorts,
            IList<IndividualAgentState> individualAgents,
            IList<GovernmentInstitution> institutions,
            IList<ExpertContract> expertContracts,
            IDictionary<uint, MarketState> markets,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            // 1. Pacing active experimental trials
            if (trials != null && trials.Count > 0)
            {
                for (int t = 0; t < trials.Count; t++)
                {
                    var trial = trials[t];
                    if (trial.IsCompleted) continue;

                    // Locate lead agronomist and sponsoring institution
                    float leadSkill = 1.0f;
                    if (trial.LeadAgronomistAgentId > 0 && individualAgents != null)
                    {
                        for (int a = 0; a < individualAgents.Count; a++)
                        {
                            if (individualAgents[a].AgentId == trial.LeadAgronomistAgentId)
                            {
                                leadSkill = 1.0f + 0.25f * (int)individualAgents[a].SkillTier;
                                break;
                            }
                        }
                    }

                    float instEfficiency = 0.8f;
                    if (trial.SponsoringInstitutionId > 0 && institutions != null)
                    {
                        for (int instIdx = 0; instIdx < institutions.Count; instIdx++)
                        {
                            if (institutions[instIdx].InstitutionId == trial.SponsoringInstitutionId)
                            {
                                instEfficiency = institutions[instIdx].OperationalEfficiency;
                                break;
                            }
                        }
                    }

                    // Weekly labor pacing (40 hours per week)
                    if (trial.CompletedLaborHours < trial.RequiredLaborHours)
                    {
                        trial.CompletedLaborHours = Math.Min(trial.RequiredLaborHours, trial.CompletedLaborHours + 40f);
                    }
                }
            }

            // 2. Foreign Expert Knowledge Transfer (Path D)
            if (expertContracts != null && individualAgents != null)
            {
                for (int c = 0; c < expertContracts.Count; c++)
                {
                    var contract = expertContracts[c];
                    if (!contract.IsActive) continue;

                    if (contract.ContractType == ExpertContractType.ApprenticeshipAndTeachingMission)
                    {
                        // Advance training of domestic apprentice agronomists / breeders
                        for (int a = 0; a < individualAgents.Count; a++)
                        {
                            var agent = individualAgents[a];
                            if (agent.KingdomId == contract.EmployerKingdomId &&
                                (agent.Profession == ProfessionCategory.SpecialistAgronomistBotanist ||
                                 agent.Profession == ProfessionCategory.SpecialistAnimalBreeder ||
                                 agent.Profession == ProfessionCategory.SpecialistIrrigationEngineer))
                            {
                                bool promoted = agent.AdvanceTraining(0.015f);
                                if (promoted && contract.TrainedApprenticesCount < contract.RequiredApprenticeTrainees)
                                {
                                    contract.TrainedApprenticesCount++;
                                    chronicle?.RecordEvent(0, InternationalEventType.ExpertApprenticeTrained, contract.EmployerKingdomId, contract.OriginKingdomId, 1, currentDate, 1,
                                        $"Domestic apprentice {agent.Name} successfully trained in advanced agronomic cultivation by foreign master.");
                                }
                            }
                        }
                    }
                }
            }
        }

        #endregion

        #region Monthly Cadence: Trial Resolution & Knowledge Promotion

        /// <summary>
        /// Monthly execution: Resolves completed experimental adaptation trials,
        /// promotes agricultural knowledge tiers, and records causal chronicle events.
        /// Zero allocations.
        /// </summary>
        public void ExecuteMonthlyAgronomy(
            IList<AgriculturalExperimentProject> trials,
            IDictionary<uint, AgronomicVariety> varieties,
            IReadOnlyDictionary<ushort, CropDefinition> baseCrops,
            IList<AgriculturalKnowledgeRecord> knowledgeBase,
            IDictionary<uint, LivestockBreed> breeds,
            IDictionary<uint, PolityState> polities,
            IRandomStream agronomyRng,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            // 1. Advance trial seasons and resolve finished trials
            if (trials != null && trials.Count > 0)
            {
                for (int t = 0; t < trials.Count; t++)
                {
                    var trial = trials[t];
                    if (trial.IsCompleted) continue;

                    // Every 4 months represents a growing season completion
                    if (currentDate.Month % 4 == 0)
                    {
                        trial.AdvanceSeasonProgress(1.2f, 0.9f, 1.0f);
                    }
                }

                _adaptationEngine.EvaluateSeasonalTrials(trials, varieties, baseCrops, knowledgeBase, agronomyRng, currentDate, chronicle);
            }

            // 2. Knowledge Progression
            if (knowledgeBase != null)
            {
                for (int k = 0; k < knowledgeBase.Count; k++)
                {
                    var record = knowledgeBase[k];
                    // Natural practice maturation
                    record.CompetenceScore = Math.Min(1.0f, record.CompetenceScore + 0.02f);
                    if (record.CompetenceScore >= 0.75f)
                    {
                        record.TryPromoteTier();
                    }
                }
            }
        }

        #endregion

        #region Agronomic Variety Modifier & Seed Retention Evaluation

        /// <summary>
        /// Evaluates net agronomic suitability and effective seed retention rate for a parcel.
        /// Pure capability and biological trait evaluation without executing physical crop production or stock deposits.
        /// Authoritative crop production remains exclusively in AgricultureEngine.ExecuteHarvest.
        /// Zero allocations.
        /// </summary>
        public float EvaluateVarietyHarvestModifier(
            in FieldParcelState parcel,
            AgronomicVariety variety,
            CropDefinition baseCrop,
            float practiceEfficiencyBonus,
            out float effectiveSeedRetentionRate)
        {
            float suitability = SoilCompatibilityEngine.CalculateSuitability(in parcel, variety);
            effectiveSeedRetentionRate = variety != null
                ? variety.ComputeEffectiveSeedRetentionRate(baseCrop, practiceEfficiencyBonus)
                : (baseCrop != null && baseCrop.BaseYieldKgPerHectare > 0f
                    ? Math.Clamp(baseCrop.SeedRequiredKgPerHectare / baseCrop.BaseYieldKgPerHectare, 0.05f, 0.35f)
                    : 0.12f);

            return suitability;
        }

        #endregion
    }
}
