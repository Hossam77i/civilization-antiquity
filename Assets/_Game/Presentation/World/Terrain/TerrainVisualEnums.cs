using System;

namespace Game.Presentation.World.Terrain
{
    public enum BiomeVisualType : byte
    {
        AlluvialRiverBasin = 0,
        AridSandDesert = 1,
        RockyHighlandPlateau = 2,
        MountainRange = 3,
        DeltaWetlandMarsh = 4,
        CoastalScrub = 5,
        FertileOasis = 6
    }

    public enum TerrainElevationClass : byte
    {
        Depression = 0,      // Below sea level (e.g. Qattara)
        LowlandRiverPlane = 1, // 0 - 50m
        AlluvialTerrace = 2,   // 50 - 150m
        PlateauMesa = 3,       // 150 - 500m
        RuggedHighlands = 4,   // 500 - 1200m
        AlpinePeaks = 5        // 1200m+
    }

    public enum RiverNavigabilityTier : byte
    {
        ImpassableCataract = 0,
        ShallowSkiffOnly = 1,
        NavigableCargoBarge = 2,
        DeepWaterChannel = 3
    }
}
