using System;

namespace Game.Science.Materials
{
    /// <summary>
    /// Explicit mass contribution of a specific raw or intermediate material input into a transformation.
    /// Pure struct; zero managed heap allocations.
    /// </summary>
    public readonly struct MassInputComponent : IEquatable<MassInputComponent>
    {
        public readonly uint MaterialId;
        public readonly float MassKg;
        public readonly float MinPurity;
        public readonly bool AllowSubstitution;

        public MassInputComponent(
            uint materialId,
            float massKg,
            float minPurity = 0.50f,
            bool allowSubstitution = true)
        {
            MaterialId = materialId;
            MassKg = Math.Max(0.001f, massKg);
            MinPurity = Math.Clamp(minPurity, 0.01f, 1.0f);
            AllowSubstitution = allowSubstitution;
        }

        public bool Equals(MassInputComponent other)
        {
            return MaterialId == other.MaterialId &&
                   MathF.Abs(MassKg - other.MassKg) < 0.0001f &&
                   MathF.Abs(MinPurity - other.MinPurity) < 0.001f &&
                   AllowSubstitution == other.AllowSubstitution;
        }

        public override bool Equals(object obj) => obj is MassInputComponent other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(MaterialId, MassKg, MinPurity, AllowSubstitution);

        public static bool operator ==(MassInputComponent left, MassInputComponent right) => left.Equals(right);
        public static bool operator !=(MassInputComponent left, MassInputComponent right) => !left.Equals(right);
    }

    /// <summary>
    /// Explicit mass partition of an output, byproduct, or waste stream from a transformation.
    /// Pure struct; zero managed heap allocations.
    /// </summary>
    public readonly struct MassOutputComponent : IEquatable<MassOutputComponent>
    {
        public readonly uint MaterialId;
        public readonly float MassKg;
        public readonly bool IsPrimaryTarget;
        public readonly bool IsByproduct;
        public readonly bool IsGaseousLoss;
        public readonly bool IsSlagWaste;
        public readonly float ExpectedPurity;

        public MassOutputComponent(
            uint materialId,
            float massKg,
            bool isPrimaryTarget = false,
            bool isByproduct = false,
            bool isGaseousLoss = false,
            bool isSlagWaste = false,
            float expectedPurity = 0.95f)
        {
            MaterialId = materialId;
            MassKg = Math.Max(0.0001f, massKg);
            IsPrimaryTarget = isPrimaryTarget;
            IsByproduct = isByproduct;
            IsGaseousLoss = isGaseousLoss;
            IsSlagWaste = isSlagWaste;
            ExpectedPurity = Math.Clamp(expectedPurity, 0.01f, 1.0f);
        }

        public bool Equals(MassOutputComponent other)
        {
            return MaterialId == other.MaterialId &&
                   MathF.Abs(MassKg - other.MassKg) < 0.0001f &&
                   IsPrimaryTarget == other.IsPrimaryTarget &&
                   IsByproduct == other.IsByproduct &&
                   IsGaseousLoss == other.IsGaseousLoss &&
                   IsSlagWaste == other.IsSlagWaste &&
                   MathF.Abs(ExpectedPurity - other.ExpectedPurity) < 0.001f;
        }

        public override bool Equals(object obj) => obj is MassOutputComponent other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(
                MaterialId,
                MassKg,
                IsPrimaryTarget,
                IsByproduct,
                IsGaseousLoss,
                IsSlagWaste,
                ExpectedPurity);
        }

        public static bool operator ==(MassOutputComponent left, MassOutputComponent right) => left.Equals(right);
        public static bool operator !=(MassOutputComponent left, MassOutputComponent right) => !left.Equals(right);
    }
}
