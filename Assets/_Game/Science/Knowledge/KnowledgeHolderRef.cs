using System;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Explicit reference identifying an entity that holds knowledge.
    /// Supports individuals, institutions, workshops, guilds, temples, and archives.
    /// </summary>
    public readonly struct KnowledgeHolderRef : IEquatable<KnowledgeHolderRef>
    {
        public readonly KnowledgeHolderType HolderType;
        public readonly uint HolderId;
        public readonly uint KingdomId;
        public readonly uint SettlementId;

        public KnowledgeHolderRef(
            KnowledgeHolderType holderType,
            uint holderId,
            uint kingdomId = 0,
            uint settlementId = 0)
        {
            HolderType = holderType;
            HolderId = holderId;
            KingdomId = kingdomId;
            SettlementId = settlementId;
        }

        public static KnowledgeHolderRef Agent(uint agentId, uint kingdomId = 0, uint settlementId = 0) =>
            new(KnowledgeHolderType.IndividualAgent, agentId, kingdomId, settlementId);

        public static KnowledgeHolderRef Institution(uint institutionId, uint kingdomId = 0, uint settlementId = 0) =>
            new(KnowledgeHolderType.ResearchInstitution, institutionId, kingdomId, settlementId);

        public static KnowledgeHolderRef Workshop(uint workshopId, uint kingdomId = 0, uint settlementId = 0) =>
            new(KnowledgeHolderType.Workshop, workshopId, kingdomId, settlementId);

        public bool Equals(KnowledgeHolderRef other)
        {
            return HolderType == other.HolderType &&
                   HolderId == other.HolderId &&
                   KingdomId == other.KingdomId &&
                   SettlementId == other.SettlementId;
        }

        public override bool Equals(object obj) => obj is KnowledgeHolderRef other && Equals(other);

        public override int GetHashCode() => HashCode.Combine((int)HolderType, HolderId, KingdomId, SettlementId);

        public static bool operator ==(in KnowledgeHolderRef left, in KnowledgeHolderRef right) => left.Equals(right);
        public static bool operator !=(in KnowledgeHolderRef left, in KnowledgeHolderRef right) => !left.Equals(right);
    }
}
