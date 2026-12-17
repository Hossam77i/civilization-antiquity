using System;

namespace Game.Simulation.Military
{
    public enum MilitaryCommandRank : byte
    {
        SquadLeader = 0,        // Decurion / Squad Corporal (10 men)
        CompanyCommander = 1,   // Centurion / Captain (100 men)
        BattalionCommander = 2, // Tribune / Major (500-1,000 men)
        RegimentCommander = 3,  // Colonel / Chariot Master (2,000 men)
        DivisionCommander = 4,  // General / Legatus (5,000 men)
        CorpsCommander = 5,     // Wing Marshal / Strategos (15,000 men)
        ArmyCommander = 6,      // Field Marshal / General of the Host (30,000+ men)
        SupremeCommander = 7    // Sovereign / Wanax / Pharaoh / Emperor
    }

    public enum MilitaryBranch : byte
    {
        Infantry = 0,
        Archers = 1,
        Cavalry = 2,
        Chariotry = 3,
        SiegeEngineers = 4,
        Navy = 5,
        Guards = 6
    }

    public enum MilitaryDoctrineType : byte
    {
        ShockAssault = 0,       // Frontal impact, line break, heavy offensive damage, morale shock
        DefenseInDepth = 1,     // Elastic defense, absorb charge, minimize casualties
        AttritionWarfare = 2,   // Grind enemy stamina, inflict continuous fatigue
        MobileEncirclement = 3, // Flanking priority, high pursuit damage, requires mobility
        AmbushAndSkirmish = 4,  // Terrain concealment, opening salvo shock, low sustained melee
        CombinedArms = 5        // Cross-branch synergy (Infantry + Archers + Chariots)
    }

    public enum BattleTerrainType : byte
    {
        Plains = 0,         // Open ground, optimal for cavalry and chariots
        Hills = 1,          // Elevation defense bonus, uphill charge fatigue
        DenseForest = 2,    // High cover for skirmishers, severe cavalry/chariot movement penalty
        RiverCrossing = 3,  // Critical crossing bottleneck, heavy attacker penalty
        Marshland = 4,      // Mud and bog, disorganizes heavy formations and wheels
        DesertSand = 5,     // Arid heat, doubles water consumption and wheel wear
        MountainPass = 6    // Extreme defile bottleneck, negates numeric superiority
    }

    public enum BattleWeather : byte
    {
        Clear = 0,
        HeavyRain = 1,      // Mud degrades chariots, dampens bowstrings
        Sandstorm = 2,      // Blinding dust, suppresses ranged fire, accelerates exhaustion
        DenseFog = 3,       // Obscures vision, communication delays, favors surprise ambushes
        ExtremeHeat = 4     // Rapid dehydration, accelerates fatigue accumulation
    }

    public enum TacticalStance : byte
    {
        FrontalAssault = 0,
        FlankingManeuver = 1,
        DefensiveStand = 2,
        FeignedRetreat = 3,
        Encirclement = 4
    }

    public enum EngagementPhase : byte
    {
        Skirmish = 0,
        Clash = 1,
        MeleeAttrition = 2,
        BreakthroughOrRout = 3,
        Concluded = 4
    }

    public enum BattleOutcome : byte
    {
        Ongoing = 0,
        DecisiveVictoryAttacker = 1,
        PyrrhicVictoryAttacker = 2,
        DecisiveVictoryDefender = 3,
        PyrrhicVictoryDefender = 4,
        MutualStalemate = 5,
        OrderlyRetreat = 6
    }
}
