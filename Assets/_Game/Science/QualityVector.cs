using System;

namespace Game.Science
{
    /// <summary>
    /// Multidimensional quality vector for scientific knowledge and empirical observations.
    /// Captures completeness, accuracy, specificity, and reproducibility rather than
    /// arbitrary monolithic research points.
    /// </summary>
    public readonly struct QualityVector : IEquatable<QualityVector>
    {
        public readonly float Completeness;     // 0.0 to 1.0
        public readonly float Accuracy;         // 0.0 to 1.0
        public readonly float Specificity;      // 0.0 to 1.0
        public readonly float Reproducibility;  // 0.0 to 1.0

        public QualityVector(float completeness, float accuracy, float specificity, float reproducibility)
        {
            Completeness = Math.Clamp(completeness, 0.01f, 1.0f);
            Accuracy = Math.Clamp(accuracy, 0.01f, 1.0f);
            Specificity = Math.Clamp(specificity, 0.01f, 1.0f);
            Reproducibility = Math.Clamp(reproducibility, 0.01f, 1.0f);
        }

        public static QualityVector Baseline => new QualityVector(0.5f, 0.5f, 0.5f, 0.5f);

        /// <summary>
        /// Calculates the composite knowledge quality metric:
        /// Q_K = (C * A * S * R)^(1/4) * [0.40 + 0.60 * (N_rep / (N_rep + 5))]
        /// </summary>
        public float ComputeCompositeIndex(int replicationCount)
        {
            float product = Completeness * Accuracy * Specificity * Reproducibility;
            float baseGeom = MathF.Pow(product, 0.25f);
            float repFactor = 0.40f + 0.60f * (replicationCount / (replicationCount + 5.0f));
            return Math.Clamp(baseGeom * repFactor, 0.0f, 1.0f);
        }

        /// <summary>
        /// Blends this quality vector with another vector using Bayesian weighting.
        /// </summary>
        public QualityVector Blend(in QualityVector other, float weight)
        {
            float w = Math.Clamp(weight, 0.0f, 1.0f);
            float inv = 1.0f - w;
            return new QualityVector(
                Completeness * inv + other.Completeness * w,
                Accuracy * inv + other.Accuracy * w,
                Specificity * inv + other.Specificity * w,
                Reproducibility * inv + other.Reproducibility * w
            );
        }

        public bool Equals(QualityVector other)
        {
            return MathF.Abs(Completeness - other.Completeness) < 0.0001f &&
                   MathF.Abs(Accuracy - other.Accuracy) < 0.0001f &&
                   MathF.Abs(Specificity - other.Specificity) < 0.0001f &&
                   MathF.Abs(Reproducibility - other.Reproducibility) < 0.0001f;
        }

        public override bool Equals(object obj) => obj is QualityVector other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(Completeness, Accuracy, Specificity, Reproducibility);
        }

        public static bool operator ==(QualityVector left, QualityVector right) => left.Equals(right);
        public static bool operator !=(QualityVector left, QualityVector right) => !left.Equals(right);
    }
}
