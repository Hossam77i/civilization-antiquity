using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Presentation.Map;
using Game.Presentation.Views;

namespace Game.Presentation.World.Settlements
{
    public sealed class DistrictVisualModel
    {
        public UrbanDistrictType DistrictType { get; init; }
        public string Name { get; init; }
        public MapPoint2D CenterOffset { get; init; }
        public float RadiusMeters { get; init; }
        public int EstimatedBuildingCount { get; set; }
        public float ActivityDensity { get; set; } // 0.0 to 1.0
        public float MaintenanceCondition { get; set; } // 1.0 pristine to 0.0 ruined
    }

    public sealed class SettlementDecayDescriptor
    {
        public int AbandonedStructuresCount { get; set; }
        public float RubbleDensity { get; set; }
        public float VegetationOvergrowth { get; set; }
        public bool IsQuarantinedPerimeter { get; set; }
    }

    public sealed class SettlementSpatialLayout
    {
        public uint SettlementId { get; init; }
        public string Name { get; init; }
        public MapPoint2D Position { get; init; }
        public float FootprintRadiusMeters { get; set; }
        public SettlementSkylineTier SkylineTier { get; set; }
        public UrbanExpansionState ExpansionState { get; set; }
        public WallFortificationStyle FortificationStyle { get; set; }
        public SpecializationVisualType Specialization { get; set; }
        public uint Population { get; set; }
        public float WealthTier { get; set; }
        public string CulturalTraditionStyle { get; set; } = "Classical Nile Valley";
        public float CulturalPrestigeScore { get; set; }
        public List<DistrictVisualModel> Districts { get; } = new(8);
        public SettlementDecayDescriptor Decay { get; } = new();
    }
}
