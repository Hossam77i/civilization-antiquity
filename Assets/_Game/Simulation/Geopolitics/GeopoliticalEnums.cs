using System;

namespace Game.Simulation.Geopolitics
{
    /// <summary>
    /// Historically authentic political and organizational actor classifications.
    /// Excludes modern nation-state anachronisms.
    /// </summary>
    public enum CivilizationActorType : byte
    {
        Kingdom = 0,
        CityState = 1,
        Empire = 2,
        TribalConfederation = 3,
        NomadicConfederation = 4,
        Chiefdom = 5,
        TemplePolity = 6,
        MerchantLeague = 7,
        PirateNetwork = 8,
        MercenaryHost = 9,
        RebelFront = 10,
        AutonomousSettlement = 11
    }

    /// <summary>
    /// Emergent global geopolitical system order states.
    /// Analytical classifications; do NOT directly mutate state.
    /// </summary>
    public enum WorldOrderState : byte
    {
        FragmentedAnarchy = 0,
        RegionalBalanceOfPower = 1,
        HegemonicDominance = 2,
        BipolarContention = 3,
        MultipolarSystem = 4,
        CommercialMaritimeOrder = 5,
        MilitarizedCrisis = 6,
        TransitionalUpheaval = 7
    }

    /// <summary>
    /// Evaluated credibility of an international treaty or alliance obligation.
    /// </summary>
    public enum AllianceCredibility : byte
    {
        Collapsing = 0,
        Weak = 1,
        Conditional = 2,
        High = 3
    }

    /// <summary>
    /// Relational geopolitical posture between two sovereign or non-state entities.
    /// </summary>
    public enum GeopoliticalPosture : byte
    {
        SovereignPeer = 0,
        OverlordSuzerain = 1,
        ImperialVassalage = 1,
        VassalTributary = 2,
        TributaryClient = 2,
        ClientSatellite = 3,
        DefensiveAlly = 4,
        DefensiveBalancing = 4,
        HarmoniousAlliance = 4,
        CoalitionPartner = 5,
        CommercialPartner = 6,
        NeutralDisengaged = 7,
        NeutralWatch = 7,
        ArmedCoexistence = 7,
        RivalSuspect = 8,
        CautiousSuspicion = 8,
        RevanchistClaims = 8,
        HostileAdversary = 9,
        AggressiveExpansion = 9,
        ActiveBelligerent = 10,
        ExistentialEnemy = 10
    }

    /// <summary>
    /// Current physical and legal status of a border corridor.
    /// </summary>
    public enum BorderStatus : byte
    {
        StableDemarcated = 0,
        ContestedTension = 1,
        MilitarizedGarrison = 2,
        PorousFrontier = 3,
        RaidedDisputed = 4,
        OccupiedAnnexation = 5
    }

    /// <summary>
    /// Strategic objective of a formal military campaign.
    /// </summary>
    public enum WarObjective : byte
    {
        TerritorialDefense = 0,
        BorderCorrection = 1,
        TributeEnforcement = 2,
        Vassalization = 2,
        ResourceAccess = 3,
        TradeCorridorControl = 4,
        TradeDominance = 4,
        DynasticClaim = 5,
        SuccessionDispute = 5,
        AllyProtection = 6,
        Liberation = 6,
        PunitiveExpedition = 7,
        PlunderAndRaid = 7,
        StrategicCityCapture = 8,
        Conquest = 8,
        Containment = 9
    }

    /// <summary>
    /// Phase of an active geopolitical war.
    /// </summary>
    public enum WarPhase : byte
    {
        Mobilizing = 0,
        ActiveHostilities = 1,
        Stalemated = 2,
        NegotiationsOpen = 3,
        Concluded = 4
    }

    /// <summary>
    /// Key geographic chokepoints and corridors.
    /// </summary>
    public enum StrategicCorridorType : byte
    {
        RiverValleyCorridor = 0,
        MountainPass = 1,
        DesertCaravanTrail = 2,
        MaritimeStraitChokepoint = 3,
        CoastalHighway = 4
    }

    /// <summary>
    /// Emergent macro-geographic regions.
    /// </summary>
    public enum RegionalSystemId : byte
    {
        NileValley = 0,
        EasternMediterranean = 1,
        Levant = 2,
        LevantCorridor = 2,
        Mesopotamia = 3,
        MesopotamiaTigrisEuphrates = 3,
        Anatolia = 4,
        AnatolianHighlands = 4,
        Aegean = 5,
        Nubia = 6,
        RedSeaCorridor = 7,
        WesternDesert = 8,
        NorthAfricanCoast = 8
    }
}
