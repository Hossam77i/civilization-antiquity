namespace Game.Economy.Commerce
{
    /// <summary>
    /// Core commodities traded across historical markets in the Bronze Age slice and beyond.
    /// </summary>
    public enum CommodityType : ushort
    {
        None = 0,
        GrainEmmerWheat = 1,
        GrainBarley = 2,
        FlaxFiber = 3,
        PapyrusReeds = 4,
        Dates = 5,
        OliveOil = 6,
        Wine = 7,
        CedarTimber = 8,
        CopperOre = 9,
        CopperIngot = 10,
        BronzeIngot = 11,
        SilverDeben = 12,
        GoldUnits = 13,
        IncenseMyrrh = 14,
        LimestoneFlux = 15,
        BronzeTools = 16,
        BronzeWeapons = 17,
        SlagByproduct = 18,
        Pottery = 19,
        LinenTextiles = 20,
        TinOre = 21,
        TinIngot = 22,
        LivestockCattle = 23,
        LivestockSheep = 24,
        LivestockGoats = 25,
        LivestockHorses = 26,
        WoolRaw = 27,
        HidesLeather = 28,
        MeatPreserved = 29,
        LapisLazuli = 30,
        IvoryTusks = 31,
        SaltPreservation = 32,
        BitumenAsphalt = 33,
        IronBloom = 34,
        IronWeapons = 35,
        GlassVessels = 36,
        ChariotsComposite = 37,
        GraniteAshlar = 38,
        WheatFlour = 39,
        BreadLoaves = 40,
        PapyrusGoods = 41,
        ClayRaw = 42,
        CutTimber = 43
    }

    /// <summary>
    /// Standard settlement and legal payment methods.
    /// </summary>
    public enum PaymentMethod : byte
    {
        BarterInKind = 0,
        SilverWeightDeben = 1,
        GrainWarehouseReceipt = 2,
        LetterOfCredit = 3
    }

    /// <summary>
    /// Explicit state machine lifecycle for trade negotiations and binding contracts.
    /// </summary>
    public enum ContractState : byte
    {
        Proposed = 0,
        Evaluating = 1,
        CounterOffered = 2,
        Accepted = 3,
        Active = 4,
        InTransit = 5,
        Delivered = 6,
        Completed = 7,
        Breached = 8,
        CancelledForceMajeure = 9
    }
}
