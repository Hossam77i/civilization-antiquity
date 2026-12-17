using Game.Economy.Commerce;
using Game.Time;

namespace Game.Economy.Logistics
{
    /// <summary>
    /// Active cargo shipment physically traversing edges of the logistics graph.
    /// Tracks daily movement progress, cargo integrity, feed consumption, and security escorts.
    /// </summary>
    public sealed class ActiveTransitShipment
    {
        public uint ShipmentId { get; init; }
        public uint AssociatedContractId { get; init; }
        public TransportMode Mode { get; init; }
        public uint OriginMarketId { get; init; }
        public uint DestinationMarketId { get; init; }
        public uint OriginSettlementId { get; set; }
        public uint DestinationSettlementId { get; set; }
        public uint SenderKingdomId { get; set; } = 1;
        public CommodityType Commodity { get; init; }
        public uint DispatchedQuantity { get; init; }
        public uint RemainingCargoQuantity { get; set; }
        public uint CurrentEdgeId { get; set; }
        public float EdgeTraversedKm { get; set; }
        public float TargetDistanceKm { get; set; } = 100f;
        public float ExpectedSilverRevenueDeben { get; set; }
        public float TransitCostDeben { get; set; }
        public float RouteRisk01 { get; set; }
        public HistoricalDate DispatchedDate { get; init; }
        public ushort EscortSoldiers { get; set; }
        public float DailyGrainConsumptionKg { get; init; }
        public bool IsDelivered { get; set; }
        public bool IsLostOrPlundered { get; set; }

        public float Progress01 => TargetDistanceKm > 0f ? System.Math.Clamp(EdgeTraversedKm / TargetDistanceKm, 0f, 1f) : 1f;

        public ActiveTransitShipment(
            uint shipmentId,
            uint contractId,
            TransportMode mode,
            uint originMarketId,
            uint destMarketId,
            CommodityType commodity,
            uint quantity,
            uint initialEdgeId,
            HistoricalDate dispatchedDate,
            ushort escortSoldiers,
            float dailyGrainFeedKg)
        {
            ShipmentId = shipmentId;
            AssociatedContractId = contractId;
            Mode = mode;
            OriginMarketId = originMarketId;
            DestinationMarketId = destMarketId;
            Commodity = commodity;
            DispatchedQuantity = quantity;
            RemainingCargoQuantity = quantity;
            CurrentEdgeId = initialEdgeId;
            EdgeTraversedKm = 0f;
            DispatchedDate = dispatchedDate;
            EscortSoldiers = escortSoldiers;
            DailyGrainConsumptionKg = dailyGrainFeedKg;
            IsDelivered = false;
            IsLostOrPlundered = false;
        }

        public void ApplyCasualtyLoss(float lossRatio)
        {
            if (lossRatio <= 0f) return;
            if (lossRatio >= 1f)
            {
                RemainingCargoQuantity = 0;
                IsLostOrPlundered = true;
                return;
            }

            uint lostUnits = (uint)(RemainingCargoQuantity * lossRatio);
            RemainingCargoQuantity = (RemainingCargoQuantity > lostUnits) ? RemainingCargoQuantity - lostUnits : 0;
            if (RemainingCargoQuantity == 0)
            {
                IsLostOrPlundered = true;
            }
        }
    }
}
