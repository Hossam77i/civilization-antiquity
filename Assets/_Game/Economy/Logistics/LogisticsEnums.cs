namespace Game.Economy.Logistics
{
    /// <summary>
    /// Distinct modes of overland, riverine, and maritime cargo transport.
    /// </summary>
    public enum TransportMode : byte
    {
        HumanPorter = 0,
        PackDonkey = 1,
        OxCart = 2,
        NileRiverBarge = 3,
        NileSailBoat = 4,
        CoastalMerchantGalley = 5,
        Mule = 6,
        HorseCaravan = 7,
        CamelCaravan = 8,
        HeavyOxWagon = 9,
        RiverRaft = 10,
        SailAssistedRiverCraft = 11,
        CoastalTrader = 12,
        DeepSeaMerchantman = 13,
        PhoenicianBireme = 14
    }

    /// <summary>
    /// Physical terrain classification for transportation edges, defining speed and seasonal passability.
    /// </summary>
    public enum EdgeTerrainType : byte
    {
        RiverWaterway = 0,
        CanalChannel = 1,
        PavedRoad = 2,
        GradedDirtRoad = 3,
        DesertCaravanTrack = 4,
        MountainPass = 5,
        CoastalSeaLane = 6,
        OpenSeaLane = 7,
        RiverRapidOrCataract = 8,
        StraitChokepoint = 9
    }
}
