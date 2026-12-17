using System;
using Game.Economy.Logistics;

namespace Game.Simulation.Trade
{
    /// <summary>
    /// Directed or bidirectional corridor connecting trade nodes across land, river, or open sea.
    /// Manages physical distance, operational cost per ton-km, daily transit capacity, and security hazards.
    /// </summary>
    public sealed class TradeRoute
    {
        public uint RouteId { get; set; }
        public uint OriginNodeId { get; set; }
        public uint DestinationNodeId { get; set; }
        public float DistanceKm { get; set; }
        public EdgeTerrainType Terrain { get; set; }
        public TransportMode PreferredTransport { get; set; }
        public float BaseSpeedKmPerDay { get; set; }
        public float CostPerTonKm { get; set; }
        public float InsecurityRisk { get; set; } // 0.0f (safe) to 1.0f (infested by bandits/pirates)
        public float TollRate { get; set; }
        public float DailyCapacityTons { get; set; }
        public float CurrentThroughputTons { get; set; }
        public bool IsPassable { get; set; }
        public bool IsBlockedByWar { get; set; }
        public bool IsBlockaded { get; set; }

        public TradeRoute() { }

        public TradeRoute(
            uint routeId,
            uint originId,
            uint destId,
            float distanceKm,
            EdgeTerrainType terrain,
            TransportMode preferredTransport,
            float speedKmPerDay,
            float costPerTonKm,
            float insecurityRisk = 0.05f,
            float dailyCapacityTons = 200f)
        {
            RouteId = routeId;
            OriginNodeId = originId;
            DestinationNodeId = destId;
            DistanceKm = Math.Max(1f, distanceKm);
            Terrain = terrain;
            PreferredTransport = preferredTransport;
            BaseSpeedKmPerDay = Math.Max(5f, speedKmPerDay);
            CostPerTonKm = Math.Max(0.001f, costPerTonKm);
            InsecurityRisk = Math.Clamp(insecurityRisk, 0.0f, 1.0f);
            TollRate = 0f;
            DailyCapacityTons = Math.Max(10f, dailyCapacityTons);
            CurrentThroughputTons = 0f;
            IsPassable = true;
            IsBlockedByWar = false;
            IsBlockaded = false;
        }

        public bool IsOpen => IsPassable && !IsBlockedByWar && !IsBlockaded;

        /// <summary>
        /// Computes total economic friction impedance for pathfinding and route evaluation.
        /// Zero allocations.
        /// </summary>
        public float ComputeFriction(float escortSecurityFactor = 0f, float tariffRate = 0f)
        {
            if (!IsOpen) return float.MaxValue;

            float effectiveRisk = Math.Max(0f, InsecurityRisk - escortSecurityFactor);
            float baseTransportCost = DistanceKm * CostPerTonKm;
            float riskImpedance = baseTransportCost * (1.0f + (effectiveRisk * 2.5f));
            float tollImpedance = DistanceKm * TollRate;
            float tariffImpedance = baseTransportCost * tariffRate;

            return riskImpedance + tollImpedance + tariffImpedance;
        }
    }
}
