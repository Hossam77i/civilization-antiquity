using System;

namespace Game.Gameplay.Campaign
{
    /// <summary>
    /// Explicit campaign lifecycle states.
    /// </summary>
    public enum CampaignLifecycleStatus : byte
    {
        MainMenu = 0,
        ScenarioSelection = 1,
        Active = 2,
        Paused = 3,
        Victory = 4,
        Defeat = 5,
        Completed = 6,
        Abandoned = 7
    }

    /// <summary>
    /// Data-driven campaign difficulty modifiers.
    /// Invariant: Difficulty affects AI intelligence, information uncertainty, and crisis frequency,
    /// but NEVER secretly breaks physical/financial conservation laws.
    /// </summary>
    public enum CampaignDifficulty : byte
    {
        CasualNarrative = 0,    // High information transparency, lower crisis volatility, rich tutorial hints
        HistoricalRealistic = 1,// Authentic historical friction, realistic information asymmetry, balanced AI
        CrisisIronman = 2       // High geopolitical pressure, harsh climatic volatility, fog of knowledge
    }

    /// <summary>
    /// Functional category of a civilizational objective.
    /// </summary>
    public enum ObjectiveCategory : byte
    {
        Survival = 0,
        Economic = 1,
        Infrastructure = 2,
        Military = 3,
        Political = 4,
        Scientific = 5,
        Diplomatic = 6,
        Civilizational = 7
    }

    /// <summary>
    /// Hierarchical classification of an objective.
    /// </summary>
    public enum ObjectiveClass : byte
    {
        Primary = 0,          // Mandatory for campaign victory
        Secondary = 1,        // Optional achievement / prestige booster
        HistoricalContext = 2,// Era-defining contextual goal
        StrategicIntent = 3   // Player-formulated intent
    }

    /// <summary>
    /// Explicit state machine for individual objectives.
    /// </summary>
    public enum ObjectiveStatus : byte
    {
        Locked = 0,
        Available = 1,
        Active = 2,
        Progressing = 3,
        Completed = 4,
        Failed = 5,
        Expired = 6,
        Optional = 7,
        Abandoned = 8
    }

    /// <summary>
    /// Data-driven campaign victory paths.
    /// </summary>
    public enum VictoryType : byte
    {
        None = 0,
        SurvivalVictory = 1,      // Endure defined historical epoch with state intact
        DevelopmentVictory = 2,   // Achieve high population and institutional maturity
        EconomicDominance = 3,    // Control regional markets, granaries, and trade routes
        MilitarySecurity = 4,     // Pacify borders, defeat hostile coalitions
        DiplomaticOrder = 5,      // Form regional hegemon or durable treaty network
        CulturalInstitution = 6,  // Construct wonders and elevate cultural syncretism
        ScientificBreakthrough = 7,// Validate advanced production capabilities and institutions
        HistoricalVictory = 8,    // Fulfill scenario-specific New Kingdom Pharaoh destiny
        Sandbox = 9               // Open-ended continuous simulation
    }

    /// <summary>
    /// Causally verified defeat conditions.
    /// </summary>
    public enum DefeatType : byte
    {
        None = 0,
        StateCollapse = 1,        // Loss of institutional legitimacy and public order
        CapitalFallen = 2,        // Sovereign capital captured by hostile force
        PopulationCollapse = 3,   // Demographic collapse below minimum viable threshold
        ProlongedFamine = 4,      // Unmitigated multi-year starvation and mass mortality
        FiscalInsolvency = 5,     // State bankruptcy and inability to maintain basic administration
        MilitaryAnnihilation = 6, // Total destruction of defensive formations
        PoliticalRebellion = 7,   // Palace coup or civil war fragmenting the realm
        SovereigntyLost = 8,      // Enforced vassalage to foreign empire
        HistoricalFailure = 9     // Scenario-specific historical threshold missed
    }

    /// <summary>
    /// Multidimensional score criteria avoiding single-number gamification.
    /// </summary>
    public enum CampaignScoreDimension : byte
    {
        PopulationResilience = 0,
        InstitutionalHealth = 1,
        EconomicCapacity = 2,
        TechnologicalReach = 3,
        MilitarySecurity = 4,
        DiplomaticPrestige = 5,
        InfrastructureScale = 6,
        CulturalLegacy = 7
    }
}
