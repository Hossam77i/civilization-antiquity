using System;
using System.Collections.Generic;
using Game.Simulation.Strategy;
using Game.Time;

namespace Game.Gameplay.Content
{
    public sealed class HistoricalTechnologyDefinition
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string HistoricalEra { get; init; } = "Bronze Age";
        public float ResearchCost { get; init; } = 100f;
        public string HistoricalDescription { get; init; } = string.Empty;
        public List<string> Prerequisites { get; } = new();
        public List<string> UnlockedWorkshops { get; } = new();
        public List<string> UnlockedFormations { get; } = new();
        public List<string> UnlockedCrops { get; } = new();
    }

    public sealed class HistoricalCropDefinition
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string HistoricalEra { get; init; } = "Bronze Age";
        public int ThermalDays { get; init; } = 120;
        public float YieldMultiplier { get; init; } = 1.0f;
        public float DroughtTolerance { get; init; } = 0.5f;
        public float SiltDemand { get; init; } = 0.7f;
        public float NutritionalValuePerTon { get; init; } = 1000f;
        public string SecondaryProducts { get; init; } = string.Empty;
    }

    public sealed class HistoricalMaterialDefinition
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Category { get; init; } = "Metal";
        public float DensityKgM3 { get; init; } = 8900f;
        public float Durability { get; init; } = 0.7f;
        public string ExtractionMethod { get; init; } = "Shaft Mining";
        public string PrimarySourceRegion { get; init; } = "Sinai Peninsula";
    }

    public sealed class HistoricalWorkshopDefinition
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string PrimaryInputMaterial { get; init; } = string.Empty;
        public string SecondaryInputMaterial { get; init; } = string.Empty;
        public string OutputGood { get; init; } = string.Empty;
        public float ThroughputTonsPerMonth { get; init; } = 2.0f;
        public float CapitalCostDeben { get; init; } = 50f;
    }

    public sealed class HistoricalInstitutionDefinition
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string InstitutionType { get; init; } = "Bureaucratic";
        public float AuthorityDemand { get; init; } = 0.3f;
        public float MaintenanceDebenMonthly { get; init; } = 10f;
        public float LegitimacyBonus { get; init; } = 0.05f;
        public float AdministrativeReach { get; init; } = 0.8f;
    }

    public sealed class HistoricalMilitaryUnitDefinition
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Branch { get; init; } = "Infantry";
        public float ArmorLevel { get; init; } = 0.3f;
        public float CombatPower { get; init; } = 100f;
        public float FoodConsumptionDailyKg { get; init; } = 1.2f;
        public float EquipmentCostDeben { get; init; } = 25f;
        public float RangeMeters { get; init; } = 0f;
    }

    public sealed class HistoricalBuildingDefinition
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Category { get; init; } = "Civic";
        public float ConstructionCostDeben { get; init; } = 80f;
        public float MaintenanceCostDeben { get; init; } = 2f;
        public float CivicCapacity { get; init; } = 500f;
        public float PublicOrderBonus { get; init; } = 0.05f;
    }

    public sealed class HistoricalMonumentDefinition
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string HistoricalEra { get; init; } = "Bronze Age";
        public int StoneBlocksRequired { get; init; } = 5000;
        public int WorkforceSize { get; init; } = 2000;
        public float PrestigeValue { get; init; } = 0.35f;
        public string HistoricalSignificance { get; init; } = string.Empty;
    }

    public sealed class HistoricalTradeGoodDefinition
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public float BaseDebenValue { get; init; } = 10f;
        public float BulkWeightKg { get; init; } = 50f;
        public string OriginRegion { get; init; } = "Nile Valley";
        public string DestinationDemand { get; init; } = "Levant";
    }

    public sealed class HistoricalActorDefinition
    {
        public string ActorId { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string Archetype { get; init; } = "Monarchy";
        public string CapitalName { get; init; } = "Thebes";
        public string PrimaryCulture { get; init; } = "Kemetic";
        public StrategicPersonality BaselinePersonality { get; init; } = StrategicPersonality.Balanced;
        public string HistoricalEra { get; init; } = "Bronze Age";
        public string StartingTerritory { get; init; } = "Upper Egypt";
        public string StrategicInterests { get; init; } = string.Empty;
        public uint StartingPopulation { get; init; } = 15000;
        public float StartingTreasuryDeben { get; init; } = 1500f;
        public float StartingGranaryTons { get; init; } = 1200f;
    }

    public sealed class HistoricalEventDefinition
    {
        public string EventId { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string HistoricalEra { get; init; } = "Bronze Age";
        public int MinYear { get; init; } = -1250;
        public int MaxYear { get; init; } = -1200;
        public float TriggerProbability { get; init; } = 0.10f;
        public string Description { get; init; } = string.Empty;
        public float FloodHeightDeltaCubits { get; init; } = 0f;
        public float GrainDamagePercent { get; init; } = 0f;
        public float TreasuryImpactDeben { get; init; } = 0f;
        public float DiscontentDelta { get; init; } = 0f;
        public float LegitimacyDelta { get; init; } = 0f;
        public string ChronicleNarrative { get; init; } = string.Empty;
    }
}
