using System;

namespace Game.Science.Technology
{
    /// <summary>
    /// Quantitative physical performance envelope defining expected output parameters,
    /// cycle times, defect rates, and energetic efficiencies.
    /// Immutable value type; zero heap allocation.
    /// </summary>
    public readonly struct TechnologyPerformanceEnvelope : IEquatable<TechnologyPerformanceEnvelope>
    {
        public readonly float YieldRatio;
        public readonly float OutputPurity;
        public readonly float ProcessCycleHours;
        public readonly float DefectRate;
        public readonly float EnergyEfficiencySavingsRatio;
        public readonly TechnologyScalabilityTier ScalabilityTier;

        public static readonly TechnologyPerformanceEnvelope Default = new(
            yieldRatio: 0.80f,
            outputPurity: 0.85f,
            processCycleHours: 8.0f,
            defectRate: 0.05f,
            energySavings: 0.0f,
            scalability: TechnologyScalabilityTier.WorkshopScale);

        public TechnologyPerformanceEnvelope(
            float yieldRatio,
            float outputPurity,
            float processCycleHours,
            float defectRate,
            float energySavings,
            TechnologyScalabilityTier scalability)
        {
            YieldRatio = Math.Clamp(yieldRatio, 0.05f, 0.99f);
            OutputPurity = Math.Clamp(outputPurity, 0.10f, 0.99f);
            ProcessCycleHours = MathF.Max(0.5f, processCycleHours);
            DefectRate = Math.Clamp(defectRate, 0.005f, 0.95f);
            EnergyEfficiencySavingsRatio = Math.Clamp(energySavings, -0.50f, 0.80f);
            ScalabilityTier = scalability;
        }

        public bool Equals(TechnologyPerformanceEnvelope other)
        {
            return MathF.Abs(YieldRatio - other.YieldRatio) < 0.0001f &&
                   MathF.Abs(OutputPurity - other.OutputPurity) < 0.0001f &&
                   MathF.Abs(ProcessCycleHours - other.ProcessCycleHours) < 0.0001f &&
                   MathF.Abs(DefectRate - other.DefectRate) < 0.0001f &&
                   MathF.Abs(EnergyEfficiencySavingsRatio - other.EnergyEfficiencySavingsRatio) < 0.0001f &&
                   ScalabilityTier == other.ScalabilityTier;
        }

        public override bool Equals(object obj) => obj is TechnologyPerformanceEnvelope other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(YieldRatio, OutputPurity, ProcessCycleHours, DefectRate, EnergyEfficiencySavingsRatio, (int)ScalabilityTier);
        }

        public static bool operator ==(in TechnologyPerformanceEnvelope left, in TechnologyPerformanceEnvelope right) => left.Equals(right);
        public static bool operator !=(in TechnologyPerformanceEnvelope left, in TechnologyPerformanceEnvelope right) => !left.Equals(right);
    }
}
