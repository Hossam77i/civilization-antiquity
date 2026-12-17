using System;
using Game.Economy.Commerce;
using Game.Economy.Logistics;

namespace Game.Simulation.Trade
{
    /// <summary>
    /// Discrete physical cargo shipment traversing trade routes.
    /// Tracks inventory quantity, owner, route traversal, transit spoilage, and security status.
    /// </summary>
    public sealed class TradeCargo
    {
        public uint CargoId { get; set; }
        public uint OwnerCompanyId { get; set; }
        public CommodityType Commodity { get; set; }
        public float QuantityTons { get; set; }
        public uint OriginNodeId { get; set; }
        public uint DestinationNodeId { get; set; }
        public uint CurrentRouteId { get; set; }
        public float DistanceTraversedKm { get; set; }
        public float TargetDistanceKm { get; set; }
        public TransportMode Mode { get; set; }
        public SpoilageCategory Spoilage { get; set; }
        public int DaysInTransit { get; set; }
        public float Quality { get; set; } // 0.0f to 1.0f
        public bool IsSmuggled { get; set; }
        public ushort EscortSoldiers { get; set; }
        public TradeCargoStatus Status { get; set; }

        public TradeCargo() { }

        public TradeCargo(
            uint cargoId,
            uint ownerCompanyId,
            CommodityType commodity,
            float quantityTons,
            uint originNodeId,
            uint destNodeId,
            uint routeId,
            float targetDistanceKm,
            TransportMode mode,
            bool isSmuggled = false,
            ushort escortSoldiers = 0)
        {
            CargoId = cargoId;
            OwnerCompanyId = ownerCompanyId;
            Commodity = commodity;
            QuantityTons = Math.Max(0.1f, quantityTons);
            OriginNodeId = originNodeId;
            DestinationNodeId = destNodeId;
            CurrentRouteId = routeId;
            DistanceTraversedKm = 0f;
            TargetDistanceKm = Math.Max(1f, targetDistanceKm);
            Mode = mode;
            Spoilage = StorageFacility.GetSpoilageCategory(commodity);
            DaysInTransit = 0;
            Quality = 1.0f;
            IsSmuggled = isSmuggled;
            EscortSoldiers = escortSoldiers;
            Status = TradeCargoStatus.InTransit;
        }

        public void Reset(
            uint cargoId,
            uint ownerCompanyId,
            CommodityType commodity,
            float quantityTons,
            uint originNodeId,
            uint destNodeId,
            uint routeId,
            float targetDistanceKm,
            TransportMode mode,
            bool isSmuggled = false,
            ushort escortSoldiers = 0)
        {
            CargoId = cargoId;
            OwnerCompanyId = ownerCompanyId;
            Commodity = commodity;
            QuantityTons = Math.Max(0.1f, quantityTons);
            OriginNodeId = originNodeId;
            DestinationNodeId = destNodeId;
            CurrentRouteId = routeId;
            DistanceTraversedKm = 0f;
            TargetDistanceKm = Math.Max(1f, targetDistanceKm);
            Mode = mode;
            Spoilage = StorageFacility.GetSpoilageCategory(commodity);
            DaysInTransit = 0;
            Quality = 1.0f;
            IsSmuggled = isSmuggled;
            EscortSoldiers = escortSoldiers;
            Status = TradeCargoStatus.InTransit;
        }

        /// <summary>
        /// Daily advance in transit. Returns true if destination reached.
        /// Zero allocations.
        /// </summary>
        public bool StepDaily(float dailySpeedKm)
        {
            if (Status != TradeCargoStatus.InTransit) return false;

            DaysInTransit++;
            DistanceTraversedKm += dailySpeedKm;

            // Apply transit spoilage for perishables
            if (Spoilage == SpoilageCategory.HighlyPerishable)
            {
                float dailyLoss = QuantityTons * 0.005f;
                QuantityTons = Math.Max(0f, QuantityTons - dailyLoss);
            }
            else if (Spoilage == SpoilageCategory.ModeratelyPerishable)
            {
                float dailyLoss = QuantityTons * 0.0004f;
                QuantityTons = Math.Max(0f, QuantityTons - dailyLoss);
            }

            if (QuantityTons <= 0.01f)
            {
                Status = TradeCargoStatus.Spoiled;
                return false;
            }

            if (DistanceTraversedKm >= TargetDistanceKm)
            {
                Status = TradeCargoStatus.Delivered;
                return true;
            }

            return false;
        }

        public void ApplyCasualtyLoss(float lossRatio)
        {
            if (lossRatio <= 0f) return;
            if (lossRatio >= 1.0f)
            {
                QuantityTons = 0f;
                Status = TradeCargoStatus.Plundered;
                return;
            }

            QuantityTons -= (QuantityTons * lossRatio);
            if (QuantityTons <= 0.01f)
            {
                QuantityTons = 0f;
                Status = TradeCargoStatus.Plundered;
            }
        }
    }
}
