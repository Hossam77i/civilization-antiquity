using System;

namespace Game.Science.Materials
{
    /// <summary>
    /// Quantifies an impurity trace element or contaminant trapped within a material batch.
    /// Impurities alter melting points, embrittle metals, or produce slag inclusions.
    /// Pure struct; zero managed heap allocations.
    /// </summary>
    public readonly struct MaterialImpurity : IEquatable<MaterialImpurity>
    {
        public readonly ImpurityType Type;
        public readonly float Concentration; // Mass fraction (0.0001 to 0.50)
        public readonly float Harmfulness;   // Degradation coefficient on mechanical properties (0.0 to 1.0)

        public MaterialImpurity(ImpurityType type, float concentration, float harmfulness = 0.5f)
        {
            Type = type;
            Concentration = Math.Clamp(concentration, 0f, 1.0f);
            Harmfulness = Math.Clamp(harmfulness, 0f, 1.0f);
        }

        public bool Equals(MaterialImpurity other)
        {
            return Type == other.Type &&
                   MathF.Abs(Concentration - other.Concentration) < 0.0001f &&
                   MathF.Abs(Harmfulness - other.Harmfulness) < 0.001f;
        }

        public override bool Equals(object obj) => obj is MaterialImpurity other && Equals(other);

        public override int GetHashCode() => HashCode.Combine((byte)Type, Concentration, Harmfulness);

        public static bool operator ==(MaterialImpurity left, MaterialImpurity right) => left.Equals(right);
        public static bool operator !=(MaterialImpurity left, MaterialImpurity right) => !left.Equals(right);
    }
}
