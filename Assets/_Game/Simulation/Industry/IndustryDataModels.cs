using System;
using System.Collections.Generic;

namespace Game.Simulation.Industry
{
    public sealed class IndustrialResourceDepositRecord
    {
        public uint DepositId { get; set; }
        public string Name { get; set; } = string.Empty;
        public RawResourceCategory Category { get; set; }
        public RawResourceType ResourceType { get; set; }
        public uint ProvinceId { get; set; }
        public uint SettlementId { get; set; }
        public int GridX { get; set; }
        public int GridY { get; set; }

        public float TotalReservesTons { get; set; }
        public float RemainingReservesTons { get; set; }
        public float ExtractedReservesTons { get; set; }

        public float Purity { get; set; }
        public ResourceGrade Grade { get; set; }
        public float AccessibilityFactor { get; set; }
        public float WaterTableDepthMeters { get; set; }
        public float OverburdenRatio { get; set; }

        public bool IsDiscovered { get; set; }
        public float SurveyConfidence { get; set; }
    }

    public sealed class MaterialStockRecord
    {
        public uint SettlementId { get; set; }
        public MaterialType Material { get; set; }
        public float StockTons { get; set; }
        public float QualityRating { get; set; }
        public float UnitCostDeben { get; set; }
    }

    public sealed class EnergyGridNodeRecord
    {
        public uint NodeId { get; set; }
        public uint SettlementId { get; set; }
        public string Name { get; set; } = string.Empty;
        public EnergySourceType SourceType { get; set; }
        public EnergyCarrierType CarrierType { get; set; }

        public float InstalledCapacityMJ { get; set; }
        public float DailyGenerationMJ { get; set; }
        public float DailyConsumptionMJ { get; set; }
        public float StorageCapacityMJ { get; set; }
        public float StoredMJ { get; set; }

        public float Efficiency { get; set; }
        public float LossRatePerKm { get; set; }
        public bool IsOperational { get; set; }
    }

    public sealed class MachineToolAssetRecord
    {
        public uint AssetId { get; set; }
        public uint FacilityId { get; set; }
        public MachineToolType ToolType { get; set; }
        public ToolTier Tier { get; set; }
        public float ToleranceMillimeters { get; set; }

        public float DurabilityMax { get; set; }
        public float CurrentDurability { get; set; }
        public float MaintenanceLevel { get; set; }
        public float ProductivityMultiplier { get; set; }
    }

    public sealed class IndustrialFacilityRecord
    {
        public uint FacilityId { get; set; }
        public uint SettlementId { get; set; }
        public string Name { get; set; } = string.Empty;
        public IndustrialFacilityType FacilityType { get; set; }
        public IndustrialScaleTier ScaleTier { get; set; }

        public int WorkforceAssigned { get; set; }
        public int WorkforceCapacity { get; set; }
        public MaterialType PrimaryMaterialInput { get; set; }
        public MaterialType SecondaryMaterialInput { get; set; }
        public MaterialType PrimaryMaterialOutput { get; set; }

        public float DailyThroughputCapacityTons { get; set; }
        public float CurrentUtilizationRate { get; set; }
        public float MaintenanceCondition { get; set; }
        public float BreakdownRisk { get; set; }

        public float CapitalValueDeben { get; set; }
        public float RequiredEnergyDailyMJ { get; set; }
        public int ActiveMachineToolsCount { get; set; }
    }

    public sealed class SupplyChainNodeRecord
    {
        public uint NodeId { get; set; }
        public uint FacilityId { get; set; }
        public uint SettlementId { get; set; }
        public MaterialType ConstrainingInput { get; set; }
        public float BottleneckSeverity { get; set; }
        public float DaysOfBufferStock { get; set; }
        public bool HasShortage { get; set; }
    }

    public sealed class IndustrialClusterRecord
    {
        public uint ClusterId { get; set; }
        public uint ProvinceId { get; set; }
        public uint SettlementId { get; set; }
        public string ClusterName { get; set; } = string.Empty;

        public MaterialCategory Specialization { get; set; }
        public float AgglomerationFactor { get; set; }
        public int LaborPoolSpecialists { get; set; }
        public float SupplierSynergyBonus { get; set; }
        public float KnowledgeSpilloverBonus { get; set; }
    }

    public sealed class IndustrialPollutionRecord
    {
        public uint ProvinceId { get; set; }
        public uint SettlementId { get; set; }
        public float AirSmogLevel { get; set; }
        public float WaterEffluentLevel { get; set; }
        public float SoilHeavyMetalToxicity { get; set; }
        public float SlagHeapTons { get; set; }
        public float HealthDragFactor { get; set; }
        public float AgriculturalYieldPenalty { get; set; }
        public IndustrialPollutionSeverity Severity { get; set; }
    }

    public sealed class IndustrialStandardRecord
    {
        public uint StandardId { get; set; }
        public string StandardName { get; set; } = string.Empty;
        public StandardizationLevel Level { get; set; }
        public float ToleranceGaugeMillimeters { get; set; }
        public float AdoptionRateCivilizationWide { get; set; }
    }

    public sealed class IndustrialCrisisRecord
    {
        public uint CrisisId { get; set; }
        public IndustrialCrisisType CrisisType { get; set; }
        public uint SettlementId { get; set; }
        public string Description { get; set; } = string.Empty;
        public float Severity { get; set; }
        public int ActiveYear { get; set; }
        public bool IsResolved { get; set; }
    }
}
