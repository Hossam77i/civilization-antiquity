using System;
using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Views;

namespace Game.Presentation.World.Terrain
{
    public sealed class HydrologyVisualState
    {
        public PresentationSeason CurrentSeason { get; set; }
        public PresentationInundationPhase InundationPhase { get; set; }
        public float FloodSurgeLevel { get; set; } // 0.0 (low water) to 1.0 (peak flood)
        public float RiverWidthMultiplier { get; set; } // 1.0 (dry season) to 2.5 (flood crest)
        public float SiltDepositionIntensity { get; set; } // 0.0 to 1.0
        public float WaterTurbidity { get; set; } // Silt muddiness
    }

    public sealed class RiverSegmentVisualData
    {
        public uint SegmentId { get; init; }
        public string RiverName { get; init; }
        public MapPoint2D StartPoint { get; init; }
        public MapPoint2D EndPoint { get; init; }
        public float BaseWidthMeters { get; init; }
        public float CurrentWidthMeters { get; set; }
        public RiverNavigabilityTier Navigability { get; init; }
        public bool IsFlooded { get; set; }
    }

    public sealed class TerrainChunkVisualData
    {
        public int ChunkX { get; init; }
        public int ChunkY { get; init; }
        public BiomeVisualType DominantBiome { get; set; }
        public TerrainElevationClass ElevationClass { get; set; }
        public float AverageElevationMeters { get; set; }
        public float VegetationDensity { get; set; } // 0.0 (desert) to 1.0 (lush floodplain)
        public float MoistureSaturation { get; set; } // 0.0 (parched) to 1.0 (saturated/muddy)
        public bool IsInundatedAlluvialBasin { get; set; }
    }
}
