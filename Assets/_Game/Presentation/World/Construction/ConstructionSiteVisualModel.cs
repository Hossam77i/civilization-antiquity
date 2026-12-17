using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Presentation.Map;
using Game.Simulation.Monuments;

namespace Game.Presentation.World.Construction
{
    public sealed class MaterialTransitCorridorData
    {
        public string SourceQuarryName { get; init; }
        public MapPoint2D SourcePosition { get; init; }
        public MapPoint2D DestinationPosition { get; init; }
        public CommodityType MaterialType { get; init; }
        public float MonthlyDeliveryTons { get; set; }
    }

    public sealed class ConstructionSiteVisualData
    {
        public uint ProjectId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; init; }
        public MonumentCategory Category { get; init; }
        public MapPoint2D SitePosition { get; init; }
        public ProjectVisualStage VisualStage { get; set; }
        public float CompletionPercentage { get; set; }
        public ConstructionCampActivityLevel CampActivity { get; set; }
        public int AssignedCorvéeWorkers { get; set; }
        public int MudbrickRampsCount { get; set; }
        public float StoneStockpileTons { get; set; }
        public List<MaterialTransitCorridorData> InboundMaterialRoutes { get; } = new(4);
    }
}
