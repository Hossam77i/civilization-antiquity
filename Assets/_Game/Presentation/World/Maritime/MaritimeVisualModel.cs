using System;
using Game.Economy.Commerce;
using Game.Presentation.Map;

namespace Game.Presentation.World.Maritime
{
    public sealed class PortVisualData
    {
        public uint PortId { get; set; }
        public uint SettlementId { get; set; }
        public string Name { get; set; }
        public MapPoint2D Position { get; set; }
        public PortFacilityTier FacilityTier { get; set; }
        public int BerthCapacity { get; set; }
        public int DockedShipsCount { get; set; }
        public float MonthlyCargoThroughputTons { get; set; }
        public bool IsBlockaded { get; set; }
    }

    public sealed class VesselVisualData
    {
        public uint VesselId { get; set; }
        public uint RouteId { get; set; }
        public VesselVisualType VesselType { get; set; }
        public CommodityType PrimaryCargo { get; set; }
        public MapPoint2D CurrentPosition { get; set; }
        public MapPoint2D Destination { get; set; }
        public float Progress01 { get; set; } // 0.0 at origin to 1.0 at destination
        public bool IsUnderPirateAttack { get; set; }
    }
}
