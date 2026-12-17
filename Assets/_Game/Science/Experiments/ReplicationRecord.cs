using System;

namespace Game.Science.Experiments
{
    /// <summary>
    /// Value-type recording an empirical replication trial.
    /// Tracks causal continuity, lead researcher identity, institution, and outcome consistency.
    /// </summary>
    public readonly struct ReplicationRecord : IEquatable<ReplicationRecord>
    {
        public readonly uint PriorExperimentId;
        public readonly int TrialIndex;
        public readonly ReplicationTier Tier;
        public readonly bool IsConsistentWithPrior;
        public readonly uint LeadResearcherId;
        public readonly uint InstitutionId;

        public ReplicationRecord(
            uint priorExperimentId,
            int trialIndex,
            ReplicationTier tier,
            bool isConsistent,
            uint leadResearcherId,
            uint institutionId)
        {
            PriorExperimentId = priorExperimentId;
            TrialIndex = Math.Max(1, trialIndex);
            Tier = tier;
            IsConsistentWithPrior = isConsistent;
            LeadResearcherId = leadResearcherId;
            InstitutionId = institutionId;
        }

        public bool Equals(ReplicationRecord other)
        {
            return PriorExperimentId == other.PriorExperimentId &&
                   TrialIndex == other.TrialIndex &&
                   Tier == other.Tier &&
                   IsConsistentWithPrior == other.IsConsistentWithPrior &&
                   LeadResearcherId == other.LeadResearcherId &&
                   InstitutionId == other.InstitutionId;
        }

        public override bool Equals(object obj) => obj is ReplicationRecord other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(PriorExperimentId, TrialIndex, (int)Tier, IsConsistentWithPrior, LeadResearcherId, InstitutionId);
        }

        public static bool operator ==(ReplicationRecord left, ReplicationRecord right) => left.Equals(right);
        public static bool operator !=(ReplicationRecord left, ReplicationRecord right) => !left.Equals(right);
    }
}
