using System;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Structured representation of the empirical subject matter and physical phenomenon
    /// that a knowledge definition describes.
    /// Replaces free-form strings with content-addressable simulation identifiers.
    /// </summary>
    public readonly struct KnowledgeSubject : IEquatable<KnowledgeSubject>
    {
        public readonly KnowledgeDomain Domain;
        public readonly string PrimaryMaterial;
        public readonly string SecondaryMaterial;
        public readonly string ProcessTag;
        public readonly string TargetPhenomenon;
        public readonly string ToolOrEquipment;
        public readonly string EnvironmentalEnvelope;
        public readonly string MeasurementMetric;

        public KnowledgeSubject(
            KnowledgeDomain domain,
            string primaryMaterial = "",
            string secondaryMaterial = "",
            string processTag = "",
            string targetPhenomenon = "",
            string toolOrEquipment = "",
            string environmentalEnvelope = "",
            string measurementMetric = "")
        {
            Domain = domain;
            PrimaryMaterial = primaryMaterial ?? string.Empty;
            SecondaryMaterial = secondaryMaterial ?? string.Empty;
            ProcessTag = processTag ?? string.Empty;
            TargetPhenomenon = targetPhenomenon ?? string.Empty;
            ToolOrEquipment = toolOrEquipment ?? string.Empty;
            EnvironmentalEnvelope = environmentalEnvelope ?? string.Empty;
            MeasurementMetric = measurementMetric ?? string.Empty;
        }

        public static KnowledgeSubject Default(KnowledgeDomain domain) => new(domain);

        /// <summary>
        /// Generates a deterministic canonical signature for subject equivalence checks.
        /// </summary>
        public string GenerateSubjectSignature()
        {
            return $"{Domain}:{PrimaryMaterial}:{SecondaryMaterial}:{ProcessTag}:{ToolOrEquipment}";
        }

        public bool Equals(KnowledgeSubject other)
        {
            return Domain == other.Domain &&
                   string.Equals(PrimaryMaterial, other.PrimaryMaterial, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(SecondaryMaterial, other.SecondaryMaterial, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(ProcessTag, other.ProcessTag, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(TargetPhenomenon, other.TargetPhenomenon, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(ToolOrEquipment, other.ToolOrEquipment, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object obj) => obj is KnowledgeSubject other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(
                (int)Domain,
                StringComparer.OrdinalIgnoreCase.GetHashCode(PrimaryMaterial),
                StringComparer.OrdinalIgnoreCase.GetHashCode(ProcessTag),
                StringComparer.OrdinalIgnoreCase.GetHashCode(ToolOrEquipment));
        }

        public static bool operator ==(in KnowledgeSubject left, in KnowledgeSubject right) => left.Equals(right);
        public static bool operator !=(in KnowledgeSubject left, in KnowledgeSubject right) => !left.Equals(right);
    }
}
