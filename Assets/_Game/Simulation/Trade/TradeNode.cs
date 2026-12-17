using System;

namespace Game.Simulation.Trade
{
    /// <summary>
    /// Topological vertex in the regional trade network graph.
    /// Can represent municipal market squares, seaports, desert caravan oases, mountain passes, or frontier customs posts.
    /// </summary>
    public sealed class TradeNode
    {
        public uint NodeId { get; set; }
        public TradeNodeType Type { get; set; }
        public uint SettlementId { get; set; }
        public ushort TerritoryId { get; set; }
        public string Name { get; set; }
        public uint AssociatedPortId { get; set; }
        public uint AssociatedStorageId { get; set; }
        public uint AssociatedCustomsPostId { get; set; }
        public bool IsChokepoint { get; set; }
        public ChokepointType Chokepoint { get; set; }
        public float MapCoordX { get; set; }
        public float MapCoordY { get; set; }

        public TradeNode() { }

        public TradeNode(
            uint nodeId,
            TradeNodeType type,
            uint settlementId,
            ushort territoryId,
            string name,
            float x = 0f,
            float y = 0f,
            bool isChokepoint = false,
            ChokepointType chokepoint = ChokepointType.None)
        {
            NodeId = nodeId;
            Type = type;
            SettlementId = settlementId;
            TerritoryId = territoryId;
            Name = name ?? "Trade Station";
            AssociatedPortId = 0;
            AssociatedStorageId = 0;
            AssociatedCustomsPostId = 0;
            IsChokepoint = isChokepoint;
            Chokepoint = chokepoint;
            MapCoordX = x;
            MapCoordY = y;
        }
    }
}
