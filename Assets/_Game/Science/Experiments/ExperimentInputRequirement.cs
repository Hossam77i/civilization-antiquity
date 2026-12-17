using System;

namespace Game.Science.Experiments
{
    /// <summary>
    /// Immutable value-type representation of a physical input required by an experiment.
    /// Strictly conserves mass and enforces purity thresholds.
    /// </summary>
    public readonly struct ExperimentInputRequirement : IEquatable<ExperimentInputRequirement>
    {
        public readonly uint MaterialId;
        public readonly float RequiredMassKg;
        public readonly float MinPurity;
        public readonly bool IsSubstitute;
        public readonly uint SubstitutedMaterialId;

        public ExperimentInputRequirement(
            uint materialId,
            float requiredMassKg,
            float minPurity = 0.50f,
            bool isSubstitute = false,
            uint substitutedMaterialId = 0)
        {
            MaterialId = materialId;
            RequiredMassKg = MathF.Max(0.001f, requiredMassKg);
            MinPurity = Math.Clamp(minPurity, 0.01f, 1.0f);
            IsSubstitute = isSubstitute;
            SubstitutedMaterialId = substitutedMaterialId;
        }

        public bool Equals(ExperimentInputRequirement other)
        {
            return MaterialId == other.MaterialId &&
                   MathF.Abs(RequiredMassKg - other.RequiredMassKg) < 0.001f &&
                   MathF.Abs(MinPurity - other.MinPurity) < 0.001f &&
                   IsSubstitute == other.IsSubstitute &&
                   SubstitutedMaterialId == other.SubstitutedMaterialId;
        }

        public override bool Equals(object obj) => obj is ExperimentInputRequirement other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(MaterialId, RequiredMassKg, MinPurity, IsSubstitute, SubstitutedMaterialId);
        }

        public static bool operator ==(ExperimentInputRequirement left, ExperimentInputRequirement right) => left.Equals(right);
        public static bool operator !=(ExperimentInputRequirement left, ExperimentInputRequirement right) => !left.Equals(right);
    }
}
