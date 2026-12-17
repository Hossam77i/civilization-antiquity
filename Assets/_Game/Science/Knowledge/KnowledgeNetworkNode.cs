using System;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Represents a discrete topological node in the potential knowledge transmission network (Stage 2.1-C-G-D).
    /// Bound to an individual agent, workshop, research institution, academy, temple, settlement, or polity.
    /// </summary>
    public sealed class KnowledgeNetworkNode
    {
        public uint NodeId { get; init; }
        public KnowledgeHolderRef Holder { get; init; }
        public NetworkNodeType NodeType { get; init; }
        public string Name { get; init; }
        public uint KingdomId { get; init; }
        public uint SettlementId { get; init; }
        public ushort TerritoryId { get; init; }
        public bool IsActive { get; private set; }

        public KnowledgeNetworkNode(
            uint nodeId,
            KnowledgeHolderRef holder,
            NetworkNodeType nodeType,
            string name = "",
            uint kingdomId = 0,
            uint settlementId = 0,
            ushort territoryId = 0,
            bool isActive = true)
        {
            NodeId = nodeId;
            Holder = holder;
            NodeType = nodeType;
            Name = !string.IsNullOrEmpty(name) ? name : $"Node #{nodeId} ({nodeType})";
            KingdomId = kingdomId > 0 ? kingdomId : holder.KingdomId;
            SettlementId = settlementId > 0 ? settlementId : holder.SettlementId;
            TerritoryId = territoryId;
            IsActive = isActive;
        }

        public void SetActive(bool active)
        {
            IsActive = active;
        }
    }
}
