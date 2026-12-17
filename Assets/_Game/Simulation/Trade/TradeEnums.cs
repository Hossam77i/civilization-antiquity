namespace Game.Simulation.Trade
{
    public enum TradeNodeType : byte
    {
        MarketCenter = 1,
        PortHarbor = 2,
        MaritimeAnchorage = 3,
        RiverQuay = 4,
        CaravanStation = 5,
        RoadJunction = 6,
        MountainPass = 7,
        BorderCustomsPost = 8,
        GranarySiloDepot = 9,
        WarehouseHub = 10,
        MiningDepot = 11,
        WorkshopHub = 12,
        StraitChokepoint = 13,
        CanalTerminal = 14
    }

    public enum StorageFacilityType : byte
    {
        RoyalGranary = 1,
        MerchantWarehouse = 2,
        PortTransitShed = 3,
        CaravanDepot = 4,
        MilitaryDepot = 5,
        PrivateStorehouse = 6
    }

    public enum SpoilageCategory : byte
    {
        HighlyPerishable = 1,      // Fresh dairy, fish, vegetables, fresh fruit (~2-5% per week)
        ModeratelyPerishable = 2,  // Grain, dried dates, preserved meat, wine, oil (~0.2-0.5% per week)
        DurableOrganic = 3,        // Flax, timber, hides, textiles, papyrus (~0.05% per week)
        IndestructibleMineral = 4  // Copper, bronze, tin, gold, silver, stone, ceramics (0% per week)
    }

    public enum PortQualityTier : byte
    {
        NaturalShelteredBay = 1,
        RiverEstuaryWharf = 2,
        EngineeredBreakwaterHarbor = 3,
        DeepWaterPortComplex = 4
    }

    public enum CustomsPolicyMode : byte
    {
        FreeTrade = 0,
        LightTariff = 1,
        StandardProtectionist = 2,
        HighMercantilist = 3,
        TotalEmbargo = 4
    }

    public enum SmugglingMethod : byte
    {
        HiddenContraband = 1,
        UnpatrolledBypass = 2,
        BribedCustomsOfficer = 3,
        FalseManifestUnderreporting = 4
    }

    public enum TradeCargoStatus : byte
    {
        InTransit = 1,
        Delivered = 2,
        Spoiled = 3,
        Confiscated = 4,
        Plundered = 5
    }

    public enum ChokepointType : byte
    {
        None = 0,
        MountainPass = 1,
        RiverCrossing = 2,
        MaritimeStrait = 3,
        DesertWell = 4,
        CanalLock = 5
    }
}
