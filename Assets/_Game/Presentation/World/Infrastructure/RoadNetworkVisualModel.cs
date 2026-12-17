using System;
using Game.Presentation.Map;

namespace Game.Presentation.World.Infrastructure
{
    public sealed class RoadSegmentVisualData
    {
        public uint SegmentId { get; set; }
        public uint OriginSettlementId { get; set; }
        public uint DestinationSettlementId { get; set; }
        public MapPoint2D StartPoint { get; set; }
        public MapPoint2D EndPoint { get; set; }
        public float DistanceKm { get; set; }
        public RoadVisualTier RoadTier { get; set; }
        public RoadWearCondition WearCondition { get; set; }
        public float TrafficVolumeTonsPerMonth { get; set; }
        public bool IsFlooded { get; set; }
    }

    public sealed class StorageDepotVisualData
    {
        public uint DepotId { get; init; }
        public uint SettlementId { get; init; }
        public string DepotName { get; init; }
        public float CapacityTons { get; init; }
        public float CurrentStockTons { get; set; }
        public float FullnessPercentage => CapacityTons > 0f ? (CurrentStockTons / CapacityTons) * 100f : 0f;
    }
}
