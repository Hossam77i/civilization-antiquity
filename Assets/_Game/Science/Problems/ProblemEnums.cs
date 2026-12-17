using System;

namespace Game.Science.Problems
{
    /// <summary>
    /// Generic, data-driven categorization of problems that emerge from simulation conditions.
    /// Replaces hardcoded technology trees with causal, simulation-grounded friction.
    /// </summary>
    public enum ProblemCategory : byte
    {
        ResourceScarcity = 0,
        ResourceSurplus = 1,
        ProductionBottleneck = 2,
        HighProductionCost = 3,
        LowProductionYield = 4,
        QualityDeficiency = 5,
        EnergyConstraint = 6,
        MaterialConstraint = 7,
        AgriculturalConstraint = 8,
        EnvironmentalConstraint = 9,
        MilitaryRequirement = 10,
        InfrastructureConstraint = 11,
        HealthConstraint = 12,
        LogisticsConstraint = 13,
        MarketDemand = 14,
        ForeignCompetition = 15,
        MaintenanceConstraint = 16,
        SafetyConstraint = 17,
        StrategicOpportunity = 18,
        KnowledgeGap = 19
    }

    /// <summary>
    /// Cross-domain taxonomy supporting multi-domain classification of research problems.
    /// Bitwise flags allow a single problem to span multiple interconnected domains
    /// (e.g. Metallurgy | Military | Economy).
    /// </summary>
    [Flags]
    public enum ProblemDomain : uint
    {
        None            = 0,
        Agronomy        = 1 << 0,
        Materials       = 1 << 1,
        Craft           = 1 << 2,
        Economy         = 1 << 3,
        Military        = 1 << 4,
        Infrastructure  = 1 << 5,
        Energy          = 1 << 6,
        Health          = 1 << 7,
        Logistics       = 1 << 8,
        Science         = 1 << 9,
        Government      = 1 << 10,
        Diplomacy       = 1 << 11
    }

    /// <summary>
    /// Lifecycle state machine for an emergent research problem.
    /// </summary>
    public enum ProblemLifecycleState : byte
    {
        Detected = 0,    // Newly observed condition
        Evaluated = 1,   // Formally verified and prioritized
        Active = 2,      // Available in problem queue for investigation
        Escalating = 3,  // Worsening impact, urgency elevated
        Stable = 4,      // Chronic background condition, steady urgency
        Resolved = 5,    // Successfully mitigated or eliminated
        Archived = 6     // Inactive historical record (can be reactivated if condition recurs)
    }

    /// <summary>
    /// Discrete severity tier derived from quantitative empirical evidence.
    /// </summary>
    public enum ProblemSeverityTier : byte
    {
        Latent = 0,      // Minor friction, low economic/strategic drag
        Moderate = 1,    // Noticeable bottleneck, measurable production/military loss
        Acute = 2,       // Severe scarcity or failure, idling workshops, rising unrest
        Existential = 3  // Imminent famine, military conquest vulnerability, systemic collapse
    }

    /// <summary>
    /// Level of societal/spatial ownership affected by the problem.
    /// </summary>
    public enum ProblemOwnershipScope : byte
    {
        Individual = 0,
        Workshop = 1,
        Institution = 2,
        Settlement = 3,
        Territory = 4,
        Kingdom = 5,
        Region = 6
    }

    /// <summary>
    /// Mechanism through which a research problem was resolved.
    /// </summary>
    public enum ProblemResolutionType : byte
    {
        Unresolved = 0,
        TechnologyDiscovery = 1,
        TradeImport = 2,
        PolicyAdjustment = 3,
        ResourceSubstitution = 4,
        EcologicalRecovery = 5,
        InfrastructureInvestment = 6,
        StrategicReorientation = 7
    }

    /// <summary>
    /// Immutable value-type deduplication key for research problems.
    /// Eliminates string allocation churn during periodic simulation telemetry evaluation.
    /// </summary>
    public readonly struct ProblemDeduplicationKey : IEquatable<ProblemDeduplicationKey>
    {
        public readonly ProblemCategory Category;
        public readonly ProblemDomain Domains;
        public readonly uint SettlementId;
        public readonly uint TargetCommodityId;
        public readonly uint TargetEntityId;

        public ProblemDeduplicationKey(
            ProblemCategory category,
            ProblemDomain domains,
            uint settlementId,
            uint targetCommodityId,
            uint targetEntityId)
        {
            Category = category;
            Domains = domains;
            SettlementId = settlementId;
            TargetCommodityId = targetCommodityId;
            TargetEntityId = targetEntityId;
        }

        public bool Equals(ProblemDeduplicationKey other)
        {
            return Category == other.Category &&
                   Domains == other.Domains &&
                   SettlementId == other.SettlementId &&
                   TargetCommodityId == other.TargetCommodityId &&
                   TargetEntityId == other.TargetEntityId;
        }

        public override bool Equals(object obj)
        {
            return obj is ProblemDeduplicationKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine((byte)Category, (uint)Domains, SettlementId, TargetCommodityId, TargetEntityId);
        }

        public override string ToString()
        {
            return $"Cat_{(byte)Category}_Dom_{(uint)Domains}_Sett_{SettlementId}_Comm_{TargetCommodityId}_Ent_{TargetEntityId}";
        }
    }
}
