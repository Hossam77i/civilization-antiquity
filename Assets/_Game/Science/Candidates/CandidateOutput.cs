using System;

namespace Game.Science.Candidates
{
    /// <summary>
    /// Explicit mass, material, and target classification produced by a candidate process.
    /// Pure readonly struct; zero heap allocations.
    /// </summary>
    public readonly struct CandidateOutput : IEquatable<CandidateOutput>
    {
        public readonly uint MaterialId;
        public readonly float MassKg;
        public readonly bool IsPrimaryTarget;
        public readonly bool IsByproduct;
        public readonly float ExpectedPurity;

        public CandidateOutput(
            uint materialId,
            float massKg,
            bool isPrimaryTarget = true,
            bool isByproduct = false,
            float expectedPurity = 0.90f)
        {
            MaterialId = materialId;
            MassKg = MathF.Max(0.0001f, massKg);
            IsPrimaryTarget = isPrimaryTarget;
            IsByproduct = isByproduct;
            ExpectedPurity = Math.Clamp(expectedPurity, 0.01f, 1.0f);
        }

        public bool Equals(CandidateOutput other)
        {
            return MaterialId == other.MaterialId &&
                   MathF.Abs(MassKg - other.MassKg) < 0.0001f &&
                   IsPrimaryTarget == other.IsPrimaryTarget &&
                   IsByproduct == other.IsByproduct &&
                   MathF.Abs(ExpectedPurity - other.ExpectedPurity) < 0.001f;
        }

        public override bool Equals(object obj) => obj is CandidateOutput other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(MaterialId, MassKg, IsPrimaryTarget, IsByproduct, ExpectedPurity);

        public static bool operator ==(CandidateOutput left, CandidateOutput right) => left.Equals(right);
        public static bool operator !=(CandidateOutput left, CandidateOutput right) => !left.Equals(right);
    }
}
