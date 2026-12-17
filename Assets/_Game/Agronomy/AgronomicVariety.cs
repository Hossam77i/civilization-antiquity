using System;
using Game.Economy.Agriculture;

namespace Game.Agronomy
{
    /// <summary>
    /// Data-driven definition for a specific agricultural crop variety, landrace, wild relative, or improved cultivar.
    /// Extends CropDefinition with physiological trade-offs, regional acclimatization scores, and breeding lineage.
    /// Trait improvements strictly enforce historical tradeoffs: higher yield increases water and fertilizer demand.
    /// </summary>
    public sealed class AgronomicVariety
    {
        public uint VarietyId { get; init; }
        public ushort BaseCropId { get; init; } // References CropDefinition.CropId
        public string Identifier { get; init; } // e.g. "variety.emmer.theban_heavy_grain"
        public string DisplayName { get; init; }
        public AgronomicVarietyType VarietyType { get; init; }
        public uint OriginKingdomId { get; init; }

        // Trait Modifiers & Strict Tradeoffs
        public float BaseYieldMultiplier { get; set; }           // e.g. 1.30 = +30% yield under ideal conditions
        public float WaterRequirementMultiplier { get; set; }     // e.g. 1.25 = requires 25% more water
        public float FertilizerDemandMultiplier { get; set; }     // e.g. 1.30 = demands 30% more organic silt/manure
        public float DroughtTolerance { get; set; }              // 0.0 to 1.0 (Hardy strains sacrifice optimal yield)
        public float SalinityTolerance { get; set; }             // 0.0 to 1.0 (Halophytic adaptation)
        public float FloodTolerance { get; set; }                // 0.0 to 1.0 (Survives prolonged standing floodwater)
        public float GDDRequirementMultiplier { get; set; }       // 0.80 = fast-maturing, escapes late-season stress
        public float YieldStabilityFactor { get; set; }          // 0.0 to 1.0 (Resilience against seasonal weather variance)
        public float PerishabilityMultiplier { get; set; }        // 0.80 = dense hull stores longer; 1.30 = spoils faster
        public float NutritionalDensityFactor { get; set; }       // 1.0 = baseline; 1.20 = higher protein/caloric yield
        public float SeedRetentionRate { get; set; }             // Fraction of harvest retained as seed (typically 0.10 - 0.15)

        // Environmental & Commercial State
        public SoilType PreferredSoil { get; set; }
        public float RegionalAdaptationScore { get; set; }       // 0.0 to 1.0 (Local acclimatization in host territory)
        public bool IsLocallyAdapted { get; set; }
        public bool IsCommercialized { get; set; }               // Approved for general sowing across standard field parcels
        public string TradeoffSummary { get; init; }

        public AgronomicVariety(
            uint varietyId,
            ushort baseCropId,
            string identifier,
            string displayName,
            AgronomicVarietyType varietyType,
            uint originKingdomId = 1,
            float yieldMult = 1.0f,
            float waterMult = 1.0f,
            float fertMult = 1.0f,
            float drought = 0.5f,
            float salinity = 0.2f,
            float flood = 0.5f,
            float gddMult = 1.0f,
            float stability = 0.7f,
            float perishability = 1.0f,
            float nutrition = 1.0f,
            float seedRetention = 0.12f,
            SoilType preferredSoil = SoilType.AlluvialSilt,
            float adaptationScore = 0.5f,
            bool isLocallyAdapted = false,
            bool isCommercialized = false,
            string tradeoffSummary = "Baseline historical cultivar balance.")
        {
            VarietyId = varietyId;
            BaseCropId = baseCropId;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            DisplayName = displayName ?? identifier;
            VarietyType = varietyType;
            OriginKingdomId = originKingdomId;

            BaseYieldMultiplier = Math.Max(0.2f, yieldMult);
            WaterRequirementMultiplier = Math.Max(0.5f, waterMult);
            FertilizerDemandMultiplier = Math.Max(0.5f, fertMult);
            DroughtTolerance = Math.Clamp(drought, 0.0f, 1.0f);
            SalinityTolerance = Math.Clamp(salinity, 0.0f, 1.0f);
            FloodTolerance = Math.Clamp(flood, 0.0f, 1.0f);
            GDDRequirementMultiplier = Math.Clamp(gddMult, 0.5f, 1.5f);
            YieldStabilityFactor = Math.Clamp(stability, 0.1f, 1.0f);
            PerishabilityMultiplier = Math.Max(0.3f, perishability);
            NutritionalDensityFactor = Math.Max(0.5f, nutrition);
            SeedRetentionRate = Math.Clamp(seedRetention, 0.05f, 0.40f);

            PreferredSoil = preferredSoil;
            RegionalAdaptationScore = Math.Clamp(adaptationScore, 0.0f, 1.0f);
            IsLocallyAdapted = isLocallyAdapted;
            IsCommercialized = isCommercialized;
            TradeoffSummary = tradeoffSummary ?? "None";
        }

        /// <summary>
        /// Computes the effective seed retention rate for this variety.
        /// Considers baseline variety rate, base species seed requirement ratio,
        /// and systemic agricultural practice efficiency bonuses.
        /// Zero allocations.
        /// </summary>
        public float ComputeEffectiveSeedRetentionRate(CropDefinition baseCrop = null, float practiceEfficiencyBonus = 0f)
        {
            float rate = SeedRetentionRate > 0f ? SeedRetentionRate : 0.12f;

            if (baseCrop != null && baseCrop.BaseYieldKgPerHectare > 0f && SeedRetentionRate <= 0.05f)
            {
                rate = baseCrop.SeedRequiredKgPerHectare / baseCrop.BaseYieldKgPerHectare;
            }

            if (practiceEfficiencyBonus > 0f)
            {
                rate *= Math.Max(0.50f, 1.0f - practiceEfficiencyBonus);
            }

            return Math.Clamp(rate, 0.04f, 0.35f);
        }

        /// <summary>
        /// Calculates the net yield multiplier of this variety under given environmental conditions.
        /// Zero allocations. Evaluates drought, salinity, and soil compatibility tradeoffs.
        /// </summary>
        public float ComputeEffectiveYieldMultiplier(
            SoilType soil,
            float moistureStressFactor, // 0.0 = severe drought, 1.0 = optimal water, >1.0 = excessive/flood
            float salinityFactor)       // 0.0 = pure water, 1.0 = severe brackish salt
        {
            float yield = BaseYieldMultiplier;

            // Soil compatibility penalty
            if (soil != PreferredSoil)
            {
                yield *= 0.85f;
            }

            // Drought / Moisture stress
            if (moistureStressFactor < 0.8f)
            {
                // Hardy strains suffer less from low water
                float droughtDeficit = (0.8f - moistureStressFactor) / 0.8f;
                float penalty = droughtDeficit * (1.0f - DroughtTolerance);
                yield *= Math.Max(0.10f, 1.0f - penalty);
            }
            else if (moistureStressFactor > 1.2f)
            {
                // Excessive standing water / flood stress
                float floodExcess = Math.Min(1.0f, (moistureStressFactor - 1.2f) / 0.8f);
                float penalty = floodExcess * (1.0f - FloodTolerance);
                yield *= Math.Max(0.10f, 1.0f - penalty);
            }

            // Salinity stress
            if (salinityFactor > SalinityTolerance)
            {
                float saltExcess = salinityFactor - SalinityTolerance;
                yield *= Math.Max(0.05f, 1.0f - (saltExcess * 1.5f));
            }

            // Local adaptation factor: unadapted foreign varieties suffer up to 30% yield loss
            float adaptModifier = 0.70f + (RegionalAdaptationScore * 0.30f);
            yield *= adaptModifier;

            return (float)Math.Round(Math.Max(0.05f, yield), 3);
        }
    }
}
