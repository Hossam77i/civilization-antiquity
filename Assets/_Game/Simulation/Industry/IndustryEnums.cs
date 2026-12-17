using System;

namespace Game.Simulation.Industry
{
    public enum RawResourceCategory : byte
    {
        MetallicOre = 0,
        FuelResource = 1,
        ConstructionMineral = 2,
        ChemicalPrecursor = 3,
        AgriculturalFiber = 4,
        PreciousSubstance = 5,
        WaterResource = 6
    }

    public enum RawResourceType : byte
    {
        CopperOre = 0,
        TinOre = 1,
        IronOre = 2,
        CoalBituminous = 3,
        CoalAnthracite = 4,
        TimberHardwood = 5,
        Limestone = 6,
        ClaySedimentary = 7,
        SaltRock = 8,
        SulfurNative = 9,
        SandQuartz = 10,
        PetroleumCrude = 11,
        PeatFuel = 12
    }

    public enum ResourceGrade : byte
    {
        Trace = 0,
        LowGrade = 1,
        MediumGrade = 2,
        HighGrade = 3,
        RichVein = 4,
        UltraPure = 5
    }

    public enum ExtractionMethod : byte
    {
        SurfaceGathering = 0,
        PlacerMining = 1,
        OpenPitQuarry = 2,
        ShallowShaft = 3,
        DeepAditMining = 4,
        DriftMining = 5,
        LoggingCamp = 6,
        PeatCutting = 7,
        PumpingDrilling = 8,
        SolarEvaporationPan = 9
    }

    public enum MaterialCategory : byte
    {
        RawMaterial = 0,
        RefinedMetal = 1,
        Alloy = 2,
        ChemicalCompound = 3,
        TextileYarn = 4,
        ConstructionMaterial = 5,
        FuelRefined = 6,
        SyntheticComposite = 7
    }

    public enum MaterialType : byte
    {
        TimberLogs = 0,
        Charcoal = 1,
        Firewood = 2,
        CoalLump = 3,
        CokeMetallurgical = 4,
        CopperOreRaw = 5,
        TinOreRaw = 6,
        IronOreRaw = 7,
        RefinedCopper = 8,
        RefinedTin = 9,
        BronzeIngot = 10,
        PigIron = 11,
        WroughtIron = 12,
        CrucibleSteel = 13,
        BessemerSteel = 14,
        Quicklime = 15,
        SlakedLime = 16,
        CementMortar = 17,
        ClayBrick = 18,
        CeramicTile = 19,
        RawFlax = 20,
        LinenYarn = 21,
        LinenCloth = 22,
        RawWool = 23,
        WoolenCloth = 24,
        SodaAsh = 25,
        SulfuricAcid = 26,
        Gunpowder = 27,
        HandToolsBronze = 28,
        HandToolsIron = 29,
        HandToolsSteel = 30,
        MachinePartsPrecision = 31,
        SteamEngineBoiler = 32,
        InterchangeableFirearm = 33,
        IndustrialMachinery = 34
    }

    public enum EnergySourceType : byte
    {
        HumanMuscle = 0,
        DraughtAnimal = 1,
        BiomassWood = 2,
        Charcoal = 3,
        HydropowerWaterwheel = 4,
        WindPower = 5,
        Peat = 6,
        BituminousCoal = 7,
        Anthracite = 8,
        SteamEngine = 9,
        PetroleumKerosene = 10,
        TownGas = 11,
        Electricity = 12
    }

    public enum EnergyCarrierType : byte
    {
        MechanicalShaft = 0,
        SteamPiping = 1,
        HydraulicHead = 2,
        CompressedAir = 3,
        FuelTransport = 4,
        HighVoltageWire = 5
    }

    public enum ToolTier : byte
    {
        PrimitiveStoneBone = 0,
        CastCopperBronze = 1,
        ForgedWroughtIron = 2,
        HardenedSteel = 3,
        MachineToolPioneer = 4,
        HighPrecisionInterchangeable = 5,
        AutomatedCNC = 6
    }

    public enum MachineToolType : byte
    {
        HandLathe = 0,
        WaterPoweredBoringMill = 1,
        ScrewCuttingLathe = 2,
        MetalPlaner = 3,
        Shaper = 4,
        MillingMachine = 5,
        DropHammer = 6,
        RollingMill = 7,
        PrecisionMicrometerGauge = 8,
        TurretLathe = 9
    }

    public enum IndustrialFacilityType : byte
    {
        DomesticWorkshop = 0,
        ArtisanGuildShop = 1,
        WaterPoweredMill = 2,
        BloomeryFurnace = 3,
        BlastFurnaceFoundry = 4,
        ReverberatoryFurnace = 5,
        RollingMillComplex = 6,
        SteamPoweredFactory = 7,
        ChemicalWorks = 8,
        TextileMill = 9,
        MachineToolWorks = 10,
        IntegratedIndustrialComplex = 11
    }

    public enum IndustrialScaleTier : byte
    {
        HouseholdArtisan = 0,
        WorkshopGuild = 1,
        ManufactoryConcentrated = 2,
        MechanizedMill = 3,
        FactoryCentralized = 4,
        IndustrialConglomerate = 5
    }

    public enum StandardizationLevel : byte
    {
        NonStandardCustom = 0,
        GuildTradition = 1,
        MunicipalStandard = 2,
        NationalBureauWeightsMeasures = 3,
        IndustrialInterchangeableParts = 4
    }

    public enum IndustrialPollutionSeverity : byte
    {
        Negligible = 0,
        MildLocalHaze = 1,
        ModerateEffluent = 2,
        SevereSmogAndAcidification = 3,
        CatastrophicBioaccumulation = 4
    }

    public enum IndustrialCrisisType : byte
    {
        FuelExhaustionFamine = 0,
        CriticalOreDepletion = 1,
        MachineToolBreakdownBottleneck = 2,
        IndustrialFireExplosion = 3,
        ToxicEffluentSpill = 4,
        WorkerLudditeRevolt = 5,
        StandardMismatchGridlock = 6
    }
}
