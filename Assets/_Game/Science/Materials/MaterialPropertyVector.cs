using System;

namespace Game.Science.Materials
{
    /// <summary>
    /// Immutable 10-dimensional quantitative property vector characterizing physical materials.
    /// Replaces arbitrary RPG "quality" integers with physically grounded engineering attributes.
    /// Pure struct; zero managed heap allocations.
    /// </summary>
    public readonly struct MaterialPropertyVector : IEquatable<MaterialPropertyVector>
    {
        public readonly float HardnessMohs;          // 1.0 (Talc) to 10.0 (Diamond)
        public readonly float TensileStrengthMpa;     // Tensile fracture limit in MPa
        public readonly float CompressiveStrengthMpa; // Compression fracture limit in MPa
        public readonly float Ductility;              // 0.0 (Brittle) to 1.0 (Highly Malleable/Ductile)
        public readonly float MeltingPointCelsius;    // Solidus/Liquidus liquefaction threshold
        public readonly float CorrosionResistance;    // 0.0 (Rapid oxidation) to 1.0 (Inert/Noble)
        public readonly float ThermalConductivity;    // Heat transfer in W/(m·K)
        public readonly float ElectricalConductivity; // Electrical transport relative index
        public readonly float DensityGramsPerCm3;     // Specific gravity (g/cm³)
        public readonly float HeatResistanceCelsius;  // Maximum sustained structural temp before creep/failure

        public MaterialPropertyVector(
            float hardnessMohs,
            float tensileStrengthMpa,
            float compressiveStrengthMpa,
            float ductility,
            float meltingPointCelsius,
            float corrosionResistance,
            float thermalConductivity,
            float electricalConductivity,
            float densityGramsPerCm3,
            float heatResistanceCelsius)
        {
            HardnessMohs = Math.Clamp(hardnessMohs, 0.1f, 10.0f);
            TensileStrengthMpa = Math.Max(0f, tensileStrengthMpa);
            CompressiveStrengthMpa = Math.Max(0f, compressiveStrengthMpa);
            Ductility = Math.Clamp(ductility, 0f, 1.0f);
            MeltingPointCelsius = meltingPointCelsius;
            CorrosionResistance = Math.Clamp(corrosionResistance, 0f, 1.0f);
            ThermalConductivity = Math.Max(0f, thermalConductivity);
            ElectricalConductivity = Math.Max(0f, electricalConductivity);
            DensityGramsPerCm3 = Math.Max(0.01f, densityGramsPerCm3);
            HeatResistanceCelsius = heatResistanceCelsius;
        }

        /// <summary>
        /// Linearly or metallurgically blends two property vectors according to mass fractions.
        /// Accounts for solid-solution hardening and ductility tradeoffs.
        /// </summary>
        public MaterialPropertyVector Blend(MaterialPropertyVector other, float weightSelf, float weightOther)
        {
            float total = weightSelf + weightOther;
            if (total <= 0f) return this;

            float w1 = weightSelf / total;
            float w2 = weightOther / total;

            // Solid solution hardening bonus: combining solute into matrix increases hardness beyond linear average
            float solutionHardeningBonus = 1.25f * MathF.Sqrt(Math.Max(0f, w1 * w2));
            float blendedHardness = (HardnessMohs * w1) + (other.HardnessMohs * w2) + solutionHardeningBonus;

            // Eutectic melting depression approximation
            float blendedMelt = ((MeltingPointCelsius * w1) + (other.MeltingPointCelsius * w2)) - (60.0f * (w1 * w2));

            // Ductility suffers if brittle solute is added
            float blendedDuctility = (Ductility * w1) + (other.Ductility * w2);
            if (other.Ductility < 0.20f && w2 > 0.10f)
            {
                blendedDuctility *= 0.70f;
            }

            return new MaterialPropertyVector(
                blendedHardness,
                (TensileStrengthMpa * w1) + (other.TensileStrengthMpa * w2) + (solutionHardeningBonus * 20f),
                (CompressiveStrengthMpa * w1) + (other.CompressiveStrengthMpa * w2),
                blendedDuctility,
                Math.Max(50f, blendedMelt),
                (CorrosionResistance * w1) + (other.CorrosionResistance * w2),
                (ThermalConductivity * w1) + (other.ThermalConductivity * w2),
                (ElectricalConductivity * w1) + (other.ElectricalConductivity * w2),
                (DensityGramsPerCm3 * w1) + (other.DensityGramsPerCm3 * w2),
                (HeatResistanceCelsius * w1) + (other.HeatResistanceCelsius * w2)
            );
        }

        /// <summary>
        /// Returns a degraded copy of this property vector reflecting contamination by impurities.
        /// </summary>
        public MaterialPropertyVector WithImpurityPenalty(float penaltyRatio)
        {
            float factor = Math.Clamp(1.0f - penaltyRatio, 0.10f, 1.0f);
            return new MaterialPropertyVector(
                HardnessMohs * (1.0f - penaltyRatio * 0.20f),
                TensileStrengthMpa * factor,
                CompressiveStrengthMpa * factor,
                Ductility * (factor * 0.85f), // Ductility suffers most from impurities
                MeltingPointCelsius,
                CorrosionResistance * factor,
                ThermalConductivity * factor,
                ElectricalConductivity * factor,
                DensityGramsPerCm3,
                HeatResistanceCelsius * factor
            );
        }

        public bool MeetsRequirements(
            float minHardness,
            float minTensile,
            float minDuctility,
            float minCorrosionRes)
        {
            return HardnessMohs >= minHardness &&
                   TensileStrengthMpa >= minTensile &&
                   Ductility >= minDuctility &&
                   CorrosionResistance >= minCorrosionRes;
        }

        public bool Equals(MaterialPropertyVector other)
        {
            return MathF.Abs(HardnessMohs - other.HardnessMohs) < 0.001f &&
                   MathF.Abs(TensileStrengthMpa - other.TensileStrengthMpa) < 0.01f &&
                   MathF.Abs(CompressiveStrengthMpa - other.CompressiveStrengthMpa) < 0.01f &&
                   MathF.Abs(Ductility - other.Ductility) < 0.001f &&
                   MathF.Abs(MeltingPointCelsius - other.MeltingPointCelsius) < 0.1f &&
                   MathF.Abs(CorrosionResistance - other.CorrosionResistance) < 0.001f &&
                   MathF.Abs(ThermalConductivity - other.ThermalConductivity) < 0.01f &&
                   MathF.Abs(ElectricalConductivity - other.ElectricalConductivity) < 0.01f &&
                   MathF.Abs(DensityGramsPerCm3 - other.DensityGramsPerCm3) < 0.001f &&
                   MathF.Abs(HeatResistanceCelsius - other.HeatResistanceCelsius) < 0.1f;
        }

        public override bool Equals(object obj) => obj is MaterialPropertyVector other && Equals(other);

        public override int GetHashCode()
        {
            HashCode hash = new();
            hash.Add(HardnessMohs);
            hash.Add(TensileStrengthMpa);
            hash.Add(CompressiveStrengthMpa);
            hash.Add(Ductility);
            hash.Add(MeltingPointCelsius);
            hash.Add(CorrosionResistance);
            hash.Add(ThermalConductivity);
            hash.Add(ElectricalConductivity);
            hash.Add(DensityGramsPerCm3);
            hash.Add(HeatResistanceCelsius);
            return hash.ToHashCode();
        }

        public static bool operator ==(MaterialPropertyVector left, MaterialPropertyVector right) => left.Equals(right);
        public static bool operator !=(MaterialPropertyVector left, MaterialPropertyVector right) => !left.Equals(right);
    }
}
