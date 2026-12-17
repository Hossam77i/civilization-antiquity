using System;

namespace Game.Economy.Logistics
{
    /// <summary>
    /// Topological waypoint in the world logistics network (city gate, river quay, desert oasis, mountain pass).
    /// </summary>
    public sealed class LogisticsNode
    {
        public uint NodeId { get; init; }
        public ushort TerritoryId { get; init; }
        public uint AssociatedMarketId { get; init; } // 0 if waypoint/oasis only
        public string Name { get; init; }
        public float MapCoordX { get; init; }
        public float MapCoordY { get; init; }

        public LogisticsNode(uint nodeId, ushort territoryId, uint marketId, string name, float x, float y)
        {
            NodeId = nodeId;
            TerritoryId = territoryId;
            AssociatedMarketId = marketId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            MapCoordX = x;
            MapCoordY = y;
        }
    }

    /// <summary>
    /// Directed transportation connection between two logistics nodes.
    /// Tracks distance, operational cost per ton-km, travel speed, and security hazard.
    /// </summary>
    public sealed class LogisticsEdge
    {
        public uint EdgeId { get; init; }
        public uint OriginNodeId { get; init; }
        public uint DestinationNodeId { get; init; }
        public float DistanceKm { get; init; }
        public EdgeTerrainType TerrainType { get; init; }
        public float BaseCostPerTonKm { get; set; }
        public float BaseSpeedKmPerDay { get; set; }
        public float InsecurityRisk { get; set; }       // 0.0 to 1.0 (Bandit/pirate presence)
        public bool IsSeasonalInundation { get; init; } // Flooded in Akhet (closed to carts, open to barges)
        public bool IsPassable { get; set; }

        public LogisticsEdge(
            uint edgeId,
            uint originId,
            uint destId,
            float distanceKm,
            EdgeTerrainType terrain,
            float costPerTonKm,
            float speedKmPerDay,
            float insecurityRisk,
            bool isSeasonalInundation = false)
        {
            EdgeId = edgeId;
            OriginNodeId = originId;
            DestinationNodeId = destId;
            DistanceKm = distanceKm;
            TerrainType = terrain;
            BaseCostPerTonKm = costPerTonKm;
            BaseSpeedKmPerDay = speedKmPerDay;
            InsecurityRisk = insecurityRisk;
            IsSeasonalInundation = isSeasonalInundation;
            IsPassable = true;
        }
    }
}
