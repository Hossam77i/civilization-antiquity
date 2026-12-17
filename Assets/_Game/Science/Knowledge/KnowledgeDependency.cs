using System;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Directed edge in the knowledge dependency graph.
    /// Supports both direct strict prerequisites and alternative convergent discovery paths.
    /// </summary>
    public readonly struct KnowledgeDependency : IEquatable<KnowledgeDependency>
    {
        public readonly uint TargetKnowledgeId;
        public readonly KnowledgeDependencyType DependencyType;
        public readonly uint AlternativeGroupId; // If > 0, satisfying ANY dependency in the group satisfies the requirement
        public readonly float MinimumRequiredConfidence;
        public readonly float MinimumRequiredMastery;

        public KnowledgeDependency(
            uint targetKnowledgeId,
            KnowledgeDependencyType dependencyType = KnowledgeDependencyType.DirectRequired,
            uint alternativeGroupId = 0,
            float minConfidence = 0.30f,
            float minMastery = 0.0f)
        {
            TargetKnowledgeId = targetKnowledgeId;
            DependencyType = dependencyType;
            AlternativeGroupId = alternativeGroupId;
            MinimumRequiredConfidence = Math.Clamp(minConfidence, 0.0f, 1.0f);
            MinimumRequiredMastery = Math.Clamp(minMastery, 0.0f, 1.0f);
        }

        public bool Equals(KnowledgeDependency other)
        {
            return TargetKnowledgeId == other.TargetKnowledgeId &&
                   DependencyType == other.DependencyType &&
                   AlternativeGroupId == other.AlternativeGroupId &&
                   MathF.Abs(MinimumRequiredConfidence - other.MinimumRequiredConfidence) < 0.001f &&
                   MathF.Abs(MinimumRequiredMastery - other.MinimumRequiredMastery) < 0.001f;
        }

        public override bool Equals(object obj) => obj is KnowledgeDependency other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(TargetKnowledgeId, (int)DependencyType, AlternativeGroupId);

        public static bool operator ==(in KnowledgeDependency left, in KnowledgeDependency right) => left.Equals(right);
        public static bool operator !=(in KnowledgeDependency left, in KnowledgeDependency right) => !left.Equals(right);
    }
}
