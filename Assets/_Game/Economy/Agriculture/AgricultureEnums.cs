namespace Game.Economy.Agriculture
{
    /// <summary>
    /// Soil classification determining baseline fertility, moisture retention, and drainage.
    /// </summary>
    public enum SoilType : byte
    {
        AlluvialSilt = 0,
        SandyLoam = 1,
        HeavyClay = 2,
        AridGravel = 3,
        Calcareous = 4
    }

    /// <summary>
    /// Level of irrigation infrastructure servicing agricultural land.
    /// </summary>
    public enum IrrigationAccessLevel : byte
    {
        None = 0,
        NaturalBasin = 1,
        Shadoof = 2,
        CanalDitchNetwork = 3
    }

    /// <summary>
    /// Discrete physiological development stages for crop growth.
    /// </summary>
    public enum CropGrowthStage : byte
    {
        Fallow = 0,
        SeedSown = 1,
        Germination = 2,
        Seedling = 3,
        VegetativeGrowth = 4,
        Flowering = 5,
        Ripening = 6,
        HarvestReady = 7,
        Harvested = 8
    }

    /// <summary>
    /// Tripartite hydrological calendar seasons for the Bronze Age Nile Valley.
    /// </summary>
    public enum NileSeason : byte
    {
        Akhet = 0, // Inundation (Months 1-4, Days 1-120)
        Peret = 1, // Emergence / Sowing (Months 5-8, Days 121-240)
        Shemu = 2  // Harvest / Low Nile (Months 9-12, Days 241-360)
    }
}
