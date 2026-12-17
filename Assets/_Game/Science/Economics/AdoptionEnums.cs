using System;

namespace Game.Science.Economics
{
    /// <summary>
    /// Outcome classification of an economic feasibility evaluation.
    /// </summary>
    public enum EconomicEvaluationResult : byte
    {
        Profitable = 0,
        Marginal = 1,
        Unprofitable = 2,
        BlockedByCapital = 3,
        BlockedByWorkingCapital = 4,
        BlockedByMaterials = 5,
        BlockedByLabor = 6,
        BlockedByDemand = 7,
        BlockedByRisk = 8
    }

    /// <summary>
    /// Lifecycle states for an enterprise investment decision.
    /// </summary>
    public enum InvestmentDecisionStatus : byte
    {
        Evaluating = 0,
        Promising = 1,
        InvestmentProposed = 2,
        CapitalCommitted = 3,
        AdoptionUnderway = 4,
        Operational = 5,
        Suspended = 6,
        Rejected = 7,
        Abandoned = 8
    }

    /// <summary>
    /// Operational status of an adopted technology at a specific workshop.
    /// </summary>
    public enum AdoptionStatus : byte
    {
        Evaluating = 0,
        Active = 1,
        Suspended = 2,
        Inactive = 3,
        Terminated = 4
    }

    /// <summary>
    /// Archetype classification for economic actors making investment and adoption decisions.
    /// </summary>
    public enum EconomicActorType : byte
    {
        WorkshopOwner = 0,
        MerchantHouse = 1,
        StateKingdom = 2,
        TempleInstitution = 3,
        ForeignEnterprise = 4
    }

    /// <summary>
    /// Primary strategic objective governing an actor's hurdle rates and decision calculus.
    /// </summary>
    public enum StrategicPriority : byte
    {
        CommercialProfit = 0,
        StateCapacityAndDefense = 1,
        ImportSubstitution = 2,
        InstitutionalSelfSufficiency = 3,
        ExportExpansion = 4
    }

    /// <summary>
    /// Discrete rationale for suspending an active economic adoption.
    /// </summary>
    public enum AdoptionSuspensionReason : byte
    {
        None = 0,
        NegativeMargin = 1,
        DemandCollapse = 2,
        InputPriceSurge = 3,
        WorkingCapitalDepleted = 4,
        RawMaterialExhaustion = 5,
        LaborShortage = 6,
        EquipmentBreakdown = 7
    }
}
