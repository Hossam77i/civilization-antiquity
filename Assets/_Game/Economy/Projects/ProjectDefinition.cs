using System;

namespace Game.Economy.Projects
{
    /// <summary>
    /// Data-driven definition for a reproducible infrastructure project or public work.
    /// Specifies total capital, engineering requirements, labor hours, and systemic multipliers.
    /// </summary>
    public sealed class ProjectDefinition
    {
        public ushort DefinitionId { get; init; }
        public string Identifier { get; init; } // e.g. "project.fayum_irrigation_canal"
        public string DisplayName { get; init; }
        public InfrastructureCategory Category { get; init; }
        public float TargetTotalCapital { get; init; }           // e.g. In Deben of copper/silver
        public float TargetLaborHoursTotal { get; init; }        // Total worker hours required
        public float TargetEngineeringHoursTotal { get; init; }  // Skilled architect/surveyor hours
        public float AnnualMaintenanceBudgetRate { get; init; }  // Percentage of capital per year for upkeep
        
        // Systemic Topographical Network Multipliers
        public float ArableLandExpansionHectares { get; init; }
        public float RouteTransportCostReductionRatio { get; init; } // e.g. 0.40 = 40% transport cost reduction
        public float AdditionalStorageCapacityUnits { get; init; }
        public float CommercialThroughputBonusRatio { get; init; }

        public ProjectDefinition(
            ushort definitionId,
            string identifier,
            string displayName,
            InfrastructureCategory category,
            float totalCapital,
            float totalLaborHours,
            float totalEngineeringHours,
            float maintenanceRate,
            float arableExpansionHectares = 0f,
            float transportCostReduction = 0f,
            float storageCapacityUnits = 0f,
            float commercialBonus = 0f)
        {
            DefinitionId = definitionId;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            DisplayName = displayName ?? identifier;
            Category = category;
            TargetTotalCapital = totalCapital;
            TargetLaborHoursTotal = totalLaborHours;
            TargetEngineeringHoursTotal = totalEngineeringHours;
            AnnualMaintenanceBudgetRate = maintenanceRate;
            ArableLandExpansionHectares = arableExpansionHectares;
            RouteTransportCostReductionRatio = transportCostReduction;
            AdditionalStorageCapacityUnits = storageCapacityUnits;
            CommercialThroughputBonusRatio = commercialBonus;
        }
    }
}
