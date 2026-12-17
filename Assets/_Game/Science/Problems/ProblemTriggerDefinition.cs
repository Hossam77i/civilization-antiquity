namespace Game.Science.Problems
{
    /// <summary>
    /// Base configuration data contract for data-driven problem trigger definitions.
    /// Eliminates hardcoded magic numbers inside the problem generation engine.
    /// </summary>
    public abstract class ProblemTriggerDefinition
    {
        public ProblemCategory Category { get; init; }
        public ProblemDomain DefaultDomains { get; init; }
        public int MinimumDurationDays { get; init; }
        public float MinimumEconomicImpactDeben { get; init; }
        public float BaseUrgency { get; init; }
        public float EscalationRatePerCycle { get; init; }
        public int CooldownDays { get; init; }
    }

    /// <summary>
    /// Configuration for detecting commodity scarcity and price inflation.
    /// </summary>
    public sealed class ResourceScarcityTriggerDefinition : ProblemTriggerDefinition
    {
        public float ScarcityRatioThreshold { get; init; } // e.g. Stock / Demand < 0.50
        public float PriceSpikeMultiplierThreshold { get; init; } // e.g. SpotPrice / BaselinePrice > 1.50

        public ResourceScarcityTriggerDefinition()
        {
            Category = ProblemCategory.ResourceScarcity;
            DefaultDomains = ProblemDomain.Materials | ProblemDomain.Economy;
            ScarcityRatioThreshold = 0.50f;
            PriceSpikeMultiplierThreshold = 1.50f;
            MinimumDurationDays = 14;
            MinimumEconomicImpactDeben = 15f;
            BaseUrgency = 0.40f;
            EscalationRatePerCycle = 0.05f;
            CooldownDays = 30;
        }
    }

    /// <summary>
    /// Configuration for detecting strategic commodity abundance or market glut.
    /// </summary>
    public sealed class ResourceSurplusTriggerDefinition : ProblemTriggerDefinition
    {
        public float SurplusRatioThreshold { get; init; } // e.g. Stock / Demand > 3.00
        public float PriceDepressionMultiplierThreshold { get; init; } // e.g. SpotPrice / BaselinePrice < 0.60

        public ResourceSurplusTriggerDefinition()
        {
            Category = ProblemCategory.ResourceSurplus;
            DefaultDomains = ProblemDomain.Economy | ProblemDomain.Materials;
            SurplusRatioThreshold = 3.00f;
            PriceDepressionMultiplierThreshold = 0.60f;
            MinimumDurationDays = 30;
            MinimumEconomicImpactDeben = 5f;
            BaseUrgency = 0.20f;
            EscalationRatePerCycle = 0.02f;
            CooldownDays = 60;
        }
    }

    /// <summary>
    /// Configuration for detecting workshop capacity deficits, high defect rates, or tool wear.
    /// </summary>
    public sealed class ProductionBottleneckTriggerDefinition : ProblemTriggerDefinition
    {
        public float CapacityDeficitRatioThreshold { get; init; } // e.g. (Demand - Capacity) / Demand > 0.35
        public float MaxDefectRateThreshold { get; init; } // e.g. DefectRate > 0.20

        public ProductionBottleneckTriggerDefinition()
        {
            Category = ProblemCategory.ProductionBottleneck;
            DefaultDomains = ProblemDomain.Craft | ProblemDomain.Economy;
            CapacityDeficitRatioThreshold = 0.35f;
            MaxDefectRateThreshold = 0.20f;
            MinimumDurationDays = 21;
            MinimumEconomicImpactDeben = 25f;
            BaseUrgency = 0.50f;
            EscalationRatePerCycle = 0.08f;
            CooldownDays = 30;
        }
    }

    /// <summary>
    /// Configuration for detecting military equipment deficits or weapon breakage in combat.
    /// </summary>
    public sealed class MilitaryShortfallTriggerDefinition : ProblemTriggerDefinition
    {
        public float EquipmentDeficitRatioThreshold { get; init; } // e.g. MissingEquipment / RequiredEquipment > 0.25
        public float WeaponBreakageRateThreshold { get; init; } // e.g. Breakage > 0.15

        public MilitaryShortfallTriggerDefinition()
        {
            Category = ProblemCategory.MilitaryRequirement;
            DefaultDomains = ProblemDomain.Military | ProblemDomain.Materials;
            EquipmentDeficitRatioThreshold = 0.25f;
            WeaponBreakageRateThreshold = 0.15f;
            MinimumDurationDays = 7;
            MinimumEconomicImpactDeben = 50f;
            BaseUrgency = 0.65f;
            EscalationRatePerCycle = 0.10f;
            CooldownDays = 14;
        }
    }

    /// <summary>
    /// Configuration for detecting agricultural crop stress, soil salinization, or harvest failures.
    /// </summary>
    public sealed class AgriculturalStressTriggerDefinition : ProblemTriggerDefinition
    {
        public float YieldDeficitRatioThreshold { get; init; } // e.g. (Expected - Actual) / Expected > 0.30
        public float EnvironmentalLossRatioThreshold { get; init; } // e.g. Loss > 0.20

        public AgriculturalStressTriggerDefinition()
        {
            Category = ProblemCategory.AgriculturalConstraint;
            DefaultDomains = ProblemDomain.Agronomy | ProblemDomain.Economy;
            YieldDeficitRatioThreshold = 0.30f;
            EnvironmentalLossRatioThreshold = 0.20f;
            MinimumDurationDays = 30;
            MinimumEconomicImpactDeben = 40f;
            BaseUrgency = 0.60f;
            EscalationRatePerCycle = 0.08f;
            CooldownDays = 60;
        }
    }

    /// <summary>
    /// Configuration for detecting transport congestion, caravan delays, or transit losses.
    /// </summary>
    public sealed class InfrastructureBottleneckTriggerDefinition : ProblemTriggerDefinition
    {
        public float CongestionRatioThreshold { get; init; } // e.g. Volume / Capacity > 0.80
        public int DelayDaysThreshold { get; init; } // e.g. Delay > 7 days

        public InfrastructureBottleneckTriggerDefinition()
        {
            Category = ProblemCategory.InfrastructureConstraint;
            DefaultDomains = ProblemDomain.Infrastructure | ProblemDomain.Logistics;
            CongestionRatioThreshold = 0.80f;
            DelayDaysThreshold = 7;
            MinimumDurationDays = 14;
            MinimumEconomicImpactDeben = 20f;
            BaseUrgency = 0.35f;
            EscalationRatePerCycle = 0.04f;
            CooldownDays = 30;
        }
    }
}
