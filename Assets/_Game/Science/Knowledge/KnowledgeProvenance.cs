using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Explicit epistemic and historical provenance of a knowledge record.
    /// Preserves discovery origin across experiments, observations, replications, and institutions.
    /// </summary>
    public readonly struct KnowledgeProvenance : IEquatable<KnowledgeProvenance>
    {
        public readonly uint OriginExperimentId;
        public readonly uint OriginObservationId;
        public readonly uint OriginReplicationId;
        public readonly uint OriginValidatedProcessId;
        public readonly uint OriginStandardProcessId;
        public readonly uint ParentKnowledgeId;
        public readonly uint ParentRecordId;
        public readonly HistoricalDate DiscoveryDate;
        public readonly uint OriginResearcherId;
        public readonly uint OriginInstitutionId;
        public readonly uint OriginKingdomId;
        public readonly uint OriginSettlementId;

        public KnowledgeProvenance(
            uint originExperimentId = 0,
            uint originObservationId = 0,
            uint originReplicationId = 0,
            uint originValidatedProcessId = 0,
            uint originStandardProcessId = 0,
            uint parentKnowledgeId = 0,
            uint parentRecordId = 0,
            HistoricalDate discoveryDate = default,
            uint originResearcherId = 0,
            uint originInstitutionId = 0,
            uint originKingdomId = 0,
            uint originSettlementId = 0)
        {
            OriginExperimentId = originExperimentId;
            OriginObservationId = originObservationId;
            OriginReplicationId = originReplicationId;
            OriginValidatedProcessId = originValidatedProcessId;
            OriginStandardProcessId = originStandardProcessId;
            ParentKnowledgeId = parentKnowledgeId;
            ParentRecordId = parentRecordId;
            DiscoveryDate = discoveryDate;
            OriginResearcherId = originResearcherId;
            OriginInstitutionId = originInstitutionId;
            OriginKingdomId = originKingdomId;
            OriginSettlementId = originSettlementId;
        }

        public static KnowledgeProvenance Traditional(HistoricalDate date, uint kingdomId = 0) =>
            new(discoveryDate: date, originKingdomId: kingdomId);

        public bool Equals(KnowledgeProvenance other)
        {
            return OriginExperimentId == other.OriginExperimentId &&
                   OriginObservationId == other.OriginObservationId &&
                   OriginReplicationId == other.OriginReplicationId &&
                   OriginValidatedProcessId == other.OriginValidatedProcessId &&
                   OriginStandardProcessId == other.OriginStandardProcessId &&
                   ParentKnowledgeId == other.ParentKnowledgeId &&
                   ParentRecordId == other.ParentRecordId &&
                   DiscoveryDate == other.DiscoveryDate &&
                   OriginResearcherId == other.OriginResearcherId &&
                   OriginInstitutionId == other.OriginInstitutionId &&
                   OriginKingdomId == other.OriginKingdomId &&
                   OriginSettlementId == other.OriginSettlementId;
        }

        public override bool Equals(object obj) => obj is KnowledgeProvenance other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(OriginExperimentId, OriginObservationId, OriginValidatedProcessId, OriginResearcherId);
        }

        public static bool operator ==(in KnowledgeProvenance left, in KnowledgeProvenance right) => left.Equals(right);
        public static bool operator !=(in KnowledgeProvenance left, in KnowledgeProvenance right) => !left.Equals(right);
    }
}
