using System;
using Game.Economy.Agriculture;

namespace Game.Agronomy
{
    /// <summary>
    /// Pure mathematical engine evaluating soil texture, salinity, and hydrological moisture
    /// compatibility against specific crop varieties.
    /// Completely allocation-free.
    /// </summary>
    public static class SoilCompatibilityEngine
    {
        /// <summary>
        /// Evaluates net yield modifier for a crop variety growing on a specific parcel.
        /// Zero allocations.
        /// </summary>
        public static float CalculateSuitability(in FieldParcelState parcel, AgronomicVariety variety)
        {
            if (variety == null) return 1.0f;

            float soilMoistureFactor = parcel.NormalizedMoisture;
            float salinityFactor = parcel.NormalizedSalinity;

            return variety.ComputeEffectiveYieldMultiplier(parcel.SoilType, soilMoistureFactor, salinityFactor);
        }

        /// <summary>
        /// Calculates drought vulnerability index: higher value indicates acute danger of crop failure.
        /// Zero allocations.
        /// </summary>
        public static float ComputeDroughtRisk(in FieldParcelState parcel, AgronomicVariety variety)
        {
            if (variety == null) return 0.5f;

            float moistureDeficit = Math.Max(0f, 0.70f - parcel.NormalizedMoisture);
            float droughtVulnerability = (1.0f - variety.DroughtTolerance) * (variety.WaterRequirementMultiplier * 0.8f);

            return Math.Clamp(moistureDeficit * droughtVulnerability * 2.0f, 0.0f, 1.0f);
        }

        /// <summary>
        /// Calculates salinity toxicity penalty: halophytic strains experience minimal penalty.
        /// Zero allocations.
        /// </summary>
        public static float ComputeSalinityPenalty(in FieldParcelState parcel, AgronomicVariety variety)
        {
            if (variety == null) return 0f;

            float saltLevel = parcel.NormalizedSalinity;
            if (saltLevel <= variety.SalinityTolerance) return 0f;

            float excess = saltLevel - variety.SalinityTolerance;
            return Math.Clamp(excess * 1.5f, 0.0f, 0.90f);
        }
    }
}
