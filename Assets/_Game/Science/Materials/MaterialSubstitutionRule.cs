using System;

namespace Game.Science.Materials
{
    /// <summary>
    /// Explicit rule defining the physical, operational, and quality tradeoffs
    /// when substituting an unavailable preferred material with an alternative.
    /// Governs metallurgical alternatives (e.g. arsenic or lead for tin in copper alloys),
    /// ceramic grog substitutes, or flux substitutes (e.g. bone ash or wood ash for limestone).
    /// </summary>
    public sealed class MaterialSubstitutionRule
    {
        public uint OriginalMaterialId { get; }
        public uint SubstituteMaterialId { get; }
        public float MassRatio { get; }                  // e.g. 1.25x if more substitute is required to achieve effect
        public float MinRequiredCompatibility { get; }  // 0.0 to 1.0 threshold
        public float QualityPenalty { get; }            // Direct penalty to final product quality
        public float EfficiencyPenalty { get; }         // Additional labor/time overhead ratio
        public float AdditionalFuelMultiplier { get; }  // Extra fuel needed if substitute requires higher temperature
        public string Rationale { get; }

        public MaterialSubstitutionRule(
            uint originalMaterialId,
            uint substituteMaterialId,
            float massRatio = 1.0f,
            float minRequiredCompatibility = 0.50f,
            float qualityPenalty = 0.15f,
            float efficiencyPenalty = 0.10f,
            float additionalFuelMultiplier = 1.0f,
            string rationale = "EmergencyAlternative")
        {
            OriginalMaterialId = originalMaterialId;
            SubstituteMaterialId = substituteMaterialId;
            MassRatio = Math.Max(0.1f, massRatio);
            MinRequiredCompatibility = Math.Clamp(minRequiredCompatibility, 0f, 1.0f);
            QualityPenalty = Math.Clamp(qualityPenalty, 0f, 1.0f);
            EfficiencyPenalty = Math.Clamp(efficiencyPenalty, 0f, 2.0f);
            AdditionalFuelMultiplier = Math.Max(0.5f, additionalFuelMultiplier);
            Rationale = rationale ?? "Alternative Pathway";
        }

        /// <summary>
        /// Computes compatibility between original and substitute property vectors.
        /// </summary>
        public float CalculateCompatibility(
            MaterialPropertyVector originalProps,
            MaterialPropertyVector substituteProps)
        {
            // Compare key properties: melting point closeness and chemical/mechanical parity
            float meltDiff = MathF.Abs(originalProps.MeltingPointCelsius - substituteProps.MeltingPointCelsius);
            float meltScore = Math.Clamp(1.0f - (meltDiff / 1000f), 0.20f, 1.0f);

            float densityDiff = MathF.Abs(originalProps.DensityGramsPerCm3 - substituteProps.DensityGramsPerCm3);
            float densityScore = Math.Clamp(1.0f - (densityDiff / 15f), 0.30f, 1.0f);

            return (meltScore * 0.50f) + (densityScore * 0.50f);
        }
    }
}
