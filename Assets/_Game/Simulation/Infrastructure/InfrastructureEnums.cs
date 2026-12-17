#nullable enable
using System;

namespace Game.Simulation.Infrastructure
{
    /// <summary>
    /// Physical terrain category dictating traversal friction, construction difficulty, and seasonal degradation.
    /// </summary>
    public enum TerrainType : byte
    {
        Plains = 0,
        Foothills = 1,
        Mountains = 2,
        Wetlands = 3,
        Desert = 4,
        Forest = 5,
        RiverCrossing = 6,
        Coastal = 7,
        Tundra = 8
    }

    /// <summary>
    /// Primary modal transport corridor type.
    /// </summary>
    public enum RouteType : byte
    {
        FootpathTrail = 0,
        PackedEarthTrack = 1,
        GravelRoad = 2,
        PavedRoad = 3,
        EngineeredHighway = 4,
        WaterwayRiver = 5,
        ArtificialCanal = 6,
        RailwayLine = 7,
        MaritimeSeaLane = 8
    }

    /// <summary>
    /// Technological standard and construction layer of roads.
    /// </summary>
    public enum RoadClass : byte
    {
        PrimitiveTrail = 0,
        PackedEarthTrack = 1,
        GravelRoad = 2,
        RomanPavedRoad = 3,
        MacadamTurnpike = 4,
        ModernAsphaltRoad = 5,
        MultiLaneHighway = 6
    }

    /// <summary>
    /// Structural bridge typology crossing hydrological or chasm obstacles.
    /// </summary>
    public enum BridgeType : byte
    {
        None = 0,
        TimberTrestle = 1,
        MasonryStoneArch = 2,
        IronTruss = 3,
        SteelSuspension = 4,
        ReinforcedConcrete = 5
    }

    /// <summary>
    /// Subterranean excavation typology through mountain massifs.
    /// </summary>
    public enum TunnelType : byte
    {
        None = 0,
        NaturalPassCut = 1,
        RockCutTunnel = 2,
        DeepEngineeredTunnel = 3
    }

    /// <summary>
    /// Hydrological draft and navigable vessel capacity of a river corridor.
    /// </summary>
    public enum WaterwayNavigability : byte
    {
        NonNavigable = 0,
        ShallowRaftAndCanoe = 1,
        RiverBarge = 2,
        DeepDraftRiverVessel = 3,
        OceanGoingVessel = 4
    }

    /// <summary>
    /// Mechanical lock architecture for artificial canal elevation changes.
    /// </summary>
    public enum CanalLockType : byte
    {
        None = 0,
        FlashLock = 1,
        PoundLock = 2,
        TieredLockFlight = 3
    }

    /// <summary>
    /// Harbor capacity, quay length, and docking facility scale tier.
    /// </summary>
    public enum PortScale : byte
    {
        MinorRiverLanding = 0,
        RiverPort = 1,
        CoastalHarbor = 2,
        DeepwaterPort = 3,
        MajorCommercialTerminal = 4
    }

    /// <summary>
    /// Physical rail track gauge dictating rolling stock interoperability.
    /// </summary>
    public enum RailwayGauge : byte
    {
        None = 0,
        Standard_1435mm = 1,
        Broad_1676mm = 2,
        Narrow_1067mm = 3
    }

    /// <summary>
    /// Propulsion and technological category of transport vehicles.
    /// </summary>
    public enum VehicleCategory : byte
    {
        HumanPorter = 0,
        PackAnimal = 1,
        DraftCartWagon = 2,
        RiverBarge = 3,
        SailingShip = 4,
        SteamLocomotive = 5,
        Steamship = 6,
        MotorTruck = 7
    }

    /// <summary>
    /// Physical classification of transported cargo.
    /// </summary>
    public enum CargoCommodity : byte
    {
        GrainStaple = 0,
        TimberFuel = 1,
        StoneMineral = 2,
        MetalIngot = 3,
        ManufacturedGoods = 4,
        MilitaryOrdnance = 5,
        LuxuryExotic = 6
    }

    /// <summary>
    /// Physical lifecycle phase of an infrastructure engineering project.
    /// </summary>
    public enum ProjectPhase : byte
    {
        Proposal = 0,
        FeasibilityStudy = 1,
        SurveyAndDesign = 2,
        LandAcquisition = 3,
        ActiveConstruction = 4,
        InspectionTesting = 5,
        CommissionedOperational = 6,
        Abandoned = 7
    }

    /// <summary>
    /// Sovereign fiscal maintenance prioritization policy.
    /// </summary>
    public enum MaintenancePriority : byte
    {
        Neglected = 0,
        MinimalSafety = 1,
        RoutineStandard = 2,
        HighReliabilityPriority = 3,
        EmergencyReconstruction = 4
    }

    /// <summary>
    /// Physical casualty and structural impairment category of infrastructure.
    /// </summary>
    public enum InfrastructureDamageType : byte
    {
        None = 0,
        WearAndTear = 1,
        SeasonalFlood = 2,
        SevereEarthquake = 3,
        WartimeSabotage = 4,
        FireOrExplosion = 5,
        NeglectCollapse = 6
    }

    /// <summary>
    /// Municipal urban utility and municipal network asset class.
    /// </summary>
    public enum UrbanInfrastructureType : byte
    {
        AqueductWaterSupply = 0,
        SewageDrainage = 1,
        PavedStreets = 2,
        PublicWharf = 3,
        GranaryDepot = 4,
        StreetLighting = 5,
        FireWatchStation = 6
    }

    /// <summary>
    /// Strategic geographic or infrastructural bottleneck type.
    /// </summary>
    public enum ChokepointType : byte
    {
        None = 0,
        MountainPass = 1,
        RiverBridge = 2,
        CanalStrait = 3,
        RailwayJunction = 4,
        DeepwaterNarrows = 5
    }
}
