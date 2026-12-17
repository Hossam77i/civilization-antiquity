using System;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Explicit mass and material requirement proposed by a CapabilityCandidate.
    /// Pure readonly struct; zero heap allocations.
    /// </summary>
    public readonly struct CandidateInput : IEquatable<CandidateInput>
    {
        public readonly uint MaterialId;
        public readonly float MassKg;
        public readonly float MinPurity;
        public readonly bool IsSubstitute;
        public readonly uint SubstitutedMaterialId;

        public CandidateInput(
            uint materialId,
            float massKg,
            float minPurity = 0.50f,
            bool isSubstitute = false,
            uint substitutedMaterialId = 0)
        {
            MaterialId = materialId;
            MassKg = MathF.Max(0.0001f, massKg);
            MinPurity = Math.Clamp(minPurity, 0.01f, 1.0f);
            IsSubstitute = isSubstitute;
            SubstitutedMaterialId = substitutedMaterialId;
        }

        public bool Equals(CandidateInput other)
        {
            return MaterialId == other.MaterialId &&
                   MathF.Abs(MassKg - other.MassKg) < 0.0001f &&
                   MathF.Abs(MinPurity - other.MinPurity) < 0.001f &&
                   IsSubstitute == other.IsSubstitute &&
                   SubstitutedMaterialId == other.SubstitutedMaterialId;
        }

        public override bool Equals(object obj) => obj is CandidateInput other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(MaterialId, MassKg, MinPurity, IsSubstitute, SubstitutedMaterialId);

        public static bool operator ==(CandidateInput left, CandidateInput right) => left.Equals(right);
        public static bool operator !=(CandidateInput left, CandidateInput right) => !left.Equals(right);
    }
}
