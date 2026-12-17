using System;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Temporal planning horizon for a sovereign strategic intent or plan.
    /// </summary>
    public enum StrategicHorizon : byte
    {
        Immediate = 0,     // Days to months (crisis response, mobilization, relief)
        MediumTerm = 1,    // 1 to 5 years (irrigation expansion, army drill, port development)
        LongTerm = 2,      // 5 to 25 years (capital development, frontier line, academic institution)
        Generational = 3   // 25 to 100+ years (dynastic legacy, durable institutions, cultural transformation)
    }

    /// <summary>
    /// Functional domains of long-horizon statecraft and national strategy.
    /// </summary>
    public enum StrategicDomain : byte
    {
        Agriculture = 0,
        Economy = 1,
        Trade = 2,
        Infrastructure = 3,
        Military = 4,
        Diplomacy = 5,
        Science = 6,
        Technology = 7,
        Culture = 8,
        Health = 9,
        Population = 10,
        Urbanization = 11,
        Maritime = 12,
        Security = 13,
        Administration = 14,
        GreatProjects = 15
    }

    /// <summary>
    /// Weight level assigned to a national statecraft priority.
    /// </summary>
    public enum StrategicPriorityLevel : byte
    {
        Low = 0,
        Moderate = 1,
        High = 2,
        Paramount = 3
    }

    /// <summary>
    /// Operational status of a strategic intent.
    /// </summary>
    public enum IntentStatus : byte
    {
        Formulating = 0,
        Active = 1,
        Suspended = 2,
        Completed = 3,
        Abandoned = 4,
        Failed = 5
    }

    /// <summary>
    /// Execution status of an individual step within a strategic plan.
    /// </summary>
    public enum PlanStepStatus : byte
    {
        Pending = 0,
        Ready = 1,
        Executing = 2,
        Completed = 3,
        Blocked = 4,
        Failed = 5,
        Skipped = 6
    }

    /// <summary>
    /// Strategic archetype governing sovereign decision weighting.
    /// Influences resource allocation preferences without magical multipliers.
    /// </summary>
    public enum StrategicPersonality : byte
    {
        Balanced = 0,
        Expansionist = 1,
        Defensive = 2,
        Mercantile = 3,
        Scholarly = 4,
        Religious = 5,
        Administrative = 6,
        Maritime = 7,
        Agrarian = 8,
        Militaristic = 9,
        Isolationist = 10,
        Opportunistic = 11,
        Commercial = 12,
        Bureaucratic = 13
    }

    /// <summary>
    /// Measurable sacrifice or systemic cost incurred by prioritizing a strategy.
    /// </summary>
    public enum TradeoffType : byte
    {
        FiscalStrain = 0,        // Treasury depleted / high upkeep
        LaborDeficit = 1,        // Corvée labor pulled from agriculture/harvest
        DomesticUnrest = 2,      // Factions aggrieved by heavy taxation or conscription
        MilitaryExposure = 3,    // Frontier under-garrisoned due to civil focus
        SunkCostLoss = 4,        // Resources lost upon strategic abandonment
        DiplomaticFriction = 5,  // Neighbors threatened by militarization or tariffs
        TechStagnation = 6       // Research neglected for short-term consumption
    }

    /// <summary>
    /// Macro-historical or systemic shock that challenges active strategy.
    /// </summary>
    public enum ShockType : byte
    {
        DroughtFamine = 0,
        PestilenceOutbreak = 1,
        FrontierInvasion = 2,
        TradeBlockade = 3,
        CivilUnrest = 4,
        CorruptionLeakage = 5,
        SuccessionCrisis = 6
    }

    /// <summary>
    /// Strategic indicators measuring actual civilizational health and capability.
    /// </summary>
    public enum IndicatorMetricType : byte
    {
        FoodSecurity = 0,
        FiscalStability = 1,
        AdministrativeCapacity = 2,
        MilitaryReadiness = 3,
        TradeConnectivity = 4,
        ScientificCapability = 5,
        InfrastructureResilience = 6,
        PublicHealth = 7,
        DiplomaticSecurity = 8,
        CulturalCohesion = 9
    }
}
