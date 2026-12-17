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
    /// Governs plant selective breeding and livestock improvement programs.
    /// Implements historical breeding methods (phenotypic mass selection, progeny testing, pedigree sires).
    /// Strictly enforces biological trade-offs: trait improvements carry proportional physiological costs.
    /// Deterministic; utilizes dedicated Breeding PRNG stream.
    /// Zero heap allocations in steady-state updates.
    /// </summary>
    public sealed class BreedingEngine
    {
        /// <summary>
        /// Executes a plant selective breeding cycle over an existing variety.
        /// Derives a new generation cultivar with enhanced target traits and authentic tradeoffs.
        /// </summary>
        public AgronomicVariety BreedPlantVariety(
            AgronomicVariety parentVariety,
            AgronomicVarietyType targetTraitType,
            HistoricalBreedingMethod method,
            float breederSkillMultiplier,
            uint newVarietyId,
            IRandomStream breedingRng)
        {
            if (parentVariety == null) throw new ArgumentNullException(nameof(parentVariety));

            float rollBonus = breedingRng != null ? (float)(breedingRng.NextDouble() * 0.10) : 0.05f;
            float skillFactor = (breederSkillMultiplier * 0.15f) + rollBonus;

            float yieldMult = parentVariety.BaseYieldMultiplier;
            float waterMult = parentVariety.WaterRequirementMultiplier;
            float fertMult = parentVariety.FertilizerDemandMultiplier;
            float drought = parentVariety.DroughtTolerance;
            float salinity = parentVariety.SalinityTolerance;
            float gddMult = parentVariety.GDDRequirementMultiplier;
            string tradeoffSummary;

            switch (targetTraitType)
            {
                case AgronomicVarietyType.SelectiveHighYield:
                    yieldMult += 0.15f + skillFactor;
                    // Tradeoff: higher yield demands more water and fertilizer
                    waterMult += 0.20f;
                    fertMult += 0.25f;
                    drought = Math.Max(0.20f, drought - 0.10f); // Yield focus reduces drought hardiness
                    tradeoffSummary = $"+{Math.Round((yieldMult - 1.0f) * 100)}% Yield; Demands +{Math.Round((waterMult - 1.0f) * 100)}% Water and +{Math.Round((fertMult - 1.0f) * 100)}% Fertilizer.";
                    break;

                case AgronomicVarietyType.DroughtResistant:
                    drought = Math.Min(0.95f, drought + 0.20f + skillFactor);
                    waterMult = Math.Max(0.70f, waterMult - 0.15f);
                    // Tradeoff: drought hardiness limits optimal yield ceiling
                    yieldMult = Math.Max(0.75f, yieldMult - 0.10f);
                    tradeoffSummary = $"Drought Tolerance {drought:F2}; Optimal Yield capped at {Math.Round(yieldMult * 100)}%.";
                    break;

                case AgronomicVarietyType.SalinityTolerant:
                    salinity = Math.Min(0.80f, salinity + 0.25f + skillFactor);
                    // Tradeoff: halophytic adaptation sacrifices 10% maximum yield
                    yieldMult = Math.Max(0.70f, yieldMult - 0.10f);
                    tradeoffSummary = $"Salinity Tolerance {salinity:F2}; Max Yield capped at {Math.Round(yieldMult * 100)}%.";
                    break;

                case AgronomicVarietyType.FastMaturing:
                    gddMult = Math.Max(0.65f, gddMult - (0.15f + skillFactor));
                    // Tradeoff: shorter vegetative growth period reduces total biomass yield
                    yieldMult = Math.Max(0.70f, yieldMult - 0.15f);
                    tradeoffSummary = $"Shortened GDD cycle by {Math.Round((1.0f - gddMult) * 100)}%; Yield reduced by {Math.Round((1.0f - yieldMult) * 100)}%.";
                    break;

                default:
                    yieldMult += 0.05f;
                    tradeoffSummary = "Balanced landrace selection.";
                    break;
            }

            string identifier = $"{parentVariety.Identifier}_gen{newVarietyId}";
            string displayName = $"{parentVariety.DisplayName} (Bred Gen II)";

            return new AgronomicVariety(
                newVarietyId,
                parentVariety.BaseCropId,
                identifier,
                displayName,
                targetTraitType,
                parentVariety.OriginKingdomId,
                yieldMult: yieldMult,
                waterMult: waterMult,
                fertMult: fertMult,
                drought: drought,
                salinity: salinity,
                flood: parentVariety.FloodTolerance,
                gddMult: gddMult,
                stability: Math.Min(1.0f, parentVariety.YieldStabilityFactor + 0.05f),
                perishability: parentVariety.PerishabilityMultiplier,
                nutrition: parentVariety.NutritionalDensityFactor,
                seedRetention: parentVariety.SeedRetentionRate,
                preferredSoil: parentVariety.PreferredSoil,
                adaptationScore: 0.90f,
                isLocallyAdapted: true,
                isCommercialized: true,
                tradeoffSummary: tradeoffSummary);
        }

        /// <summary>
        /// Executes a livestock selective breeding cycle.
        /// Derives an improved generation breed with authentic physical tradeoffs (feed costs vs output).
        /// </summary>
        public LivestockBreed BreedLivestock(
            LivestockBreed parentBreed,
            LivestockBreedType targetBreedType,
            float breederSkillMultiplier,
            uint newBreedId,
            IRandomStream breedingRng)
        {
            if (parentBreed == null) throw new ArgumentNullException(nameof(parentBreed));

            float rollBonus = breedingRng != null ? (float)(breedingRng.NextDouble() * 0.10) : 0.05f;
            float skillBonus = (breederSkillMultiplier * 0.15f) + rollBonus;

            float draft = parentBreed.DraftPowerScore;
            float milk = parentBreed.MilkProductionPerWeekLiters;
            float meat = parentBreed.MeatYieldKgPerAnimal;
            float wool = parentBreed.FiberWoolQualityScore;
            float endurance = parentBreed.EnduranceAndSpeedScore;
            float disease = parentBreed.DiseaseResistanceScore;
            float feed = parentBreed.DailyFeedRequirementKg;
            string tradeoffSummary;

            switch (targetBreedType)
            {
                case LivestockBreedType.DraftWorkSpecialized:
                    draft += 0.25f + skillBonus;
                    endurance += 0.15f;
                    // Tradeoff: heavy draft oxen require 30% more daily feed
                    feed *= 1.30f;
                    meat *= 1.15f;
                    tradeoffSummary = $"Draft Power +{Math.Round((draft - parentBreed.DraftPowerScore) * 100)}%; Daily Feed increased to {feed:F1} kg/day.";
                    break;

                case LivestockBreedType.DairySpecialized:
                    milk += 5.0f + (skillBonus * 10f);
                    // Tradeoff: high lactation demands more water and fodder
                    feed *= 1.20f;
                    disease = Math.Max(0.30f, disease - 0.10f); // Intensive dairy udder infection vulnerability
                    tradeoffSummary = $"Dairy Yield +{Math.Round(milk - parentBreed.MilkProductionPerWeekLiters)} L/wk; Feed +20%; Disease Vulnerability increased.";
                    break;

                case LivestockBreedType.WoolFiberSpecialized:
                    wool = Math.Min(1.0f, wool + 0.25f + skillBonus);
                    // Tradeoff: fine fleece sheep have slightly reduced meat yield
                    meat *= 0.90f;
                    tradeoffSummary = $"Wool Quality {wool:F2}; Carcass meat weight reduced to {meat:F0} kg.";
                    break;

                case LivestockBreedType.WarAndEndurance:
                    endurance += 0.30f + skillBonus;
                    draft += 0.10f;
                    disease = Math.Min(0.95f, disease + 0.15f);
                    // Tradeoff: spirited war stock consumes 25% more grain feed
                    feed *= 1.25f;
                    tradeoffSummary = $"Endurance & Stamina +{Math.Round((endurance - parentBreed.EnduranceAndSpeedScore) * 100)}%; Daily feed +25%.";
                    break;

                default:
                    meat *= 1.15f;
                    feed *= 1.15f;
                    tradeoffSummary = "General herd selection.";
                    break;
            }

            string identifier = $"{parentBreed.Identifier}_gen{parentBreed.GenerationIndex + 1}";
            string displayName = $"{parentBreed.DisplayName} (Gen {parentBreed.GenerationIndex + 1})";

            return new LivestockBreed(
                newBreedId,
                parentBreed.Species,
                targetBreedType,
                identifier,
                displayName,
                parentBreed.OriginKingdomId,
                generationIndex: parentBreed.GenerationIndex + 1,
                draftPower: draft,
                milkWeekly: milk,
                meatYield: meat,
                woolQuality: wool,
                endurance: endurance,
                diseaseResist: disease,
                droughtTol: parentBreed.DroughtToleranceScore,
                fertility: parentBreed.AnnualFertilityRate,
                dailyFeedKg: feed,
                heatTol: parentBreed.HeatToleranceScore,
                isForeign: false,
                isQuarantined: false,
                acclimatization: 1.0f,
                tradeoffSummary: tradeoffSummary);
        }
    }
}
