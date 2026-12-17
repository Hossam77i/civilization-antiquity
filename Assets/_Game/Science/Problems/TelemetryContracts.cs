namespace Game.Science.Problems
{
    /// <summary>
    /// Telemetry snapshot of workshop performance fed into ProblemGenerationEngine.
    /// Pure value type; zero allocations.
    /// </summary>
    public readonly struct CraftTelemetry
    {
        public readonly uint WorkshopId;
        public readonly uint SettlementId;
        public readonly uint KingdomId;
        public readonly ushort CraftId;
        public readonly uint PrimaryOutputCommodityId;
        public readonly float CapacityUnits;
        public readonly float DemandUnits;
        public readonly float DefectRate;
        public readonly float UnitOperatingCostDeben;
        public readonly float ToolWearRate;

        public CraftTelemetry(
            uint workshopId,
            uint settlementId,
            uint kingdomId,
            ushort craftId,
            uint primaryOutputCommodityId,
            float capacityUnits,
            float demandUnits,
            float defectRate,
            float unitOperatingCostDeben,
            float toolWearRate)
        {
            WorkshopId = workshopId;
            SettlementId = settlementId;
            KingdomId = kingdomId;
            CraftId = craftId;
            PrimaryOutputCommodityId = primaryOutputCommodityId;
            CapacityUnits = capacityUnits;
            DemandUnits = demandUnits;
            DefectRate = defectRate;
            UnitOperatingCostDeben = unitOperatingCostDeben;
            ToolWearRate = toolWearRate;
        }
    }

    /// <summary>
    /// Telemetry snapshot of military formation equipment status.
    /// Pure value type; zero allocations.
    /// </summary>
    public readonly struct MilitaryTelemetry
    {
        public readonly uint FormationId;
        public readonly uint SettlementId;
        public readonly uint KingdomId;
        public readonly uint RequiredWeaponCommodityId;
        public readonly float RequiredEquipmentUnits;
        public readonly float AvailableEquipmentUnits;
        public readonly float WeaponBreakageRate;
        public readonly float ArmorPenetrationDeficit;

        public MilitaryTelemetry(
            uint formationId,
            uint settlementId,
            uint kingdomId,
            uint requiredWeaponCommodityId,
            float requiredEquipmentUnits,
            float availableEquipmentUnits,
            float weaponBreakageRate,
            float armorPenetrationDeficit)
        {
            FormationId = formationId;
            SettlementId = settlementId;
            KingdomId = kingdomId;
            RequiredWeaponCommodityId = requiredWeaponCommodityId;
            RequiredEquipmentUnits = requiredEquipmentUnits;
            AvailableEquipmentUnits = availableEquipmentUnits;
            WeaponBreakageRate = weaponBreakageRate;
            ArmorPenetrationDeficit = armorPenetrationDeficit;
        }
    }

    /// <summary>
    /// Telemetry snapshot of agricultural parcels and harvest stress.
    /// Pure value type; zero allocations.
    /// </summary>
    public readonly struct AgriculturalTelemetry
    {
        public readonly uint SettlementId;
        public readonly uint KingdomId;
        public readonly uint CropCommodityId;
        public readonly float ExpectedYieldUnits;
        public readonly float ActualYieldUnits;
        public readonly float SoilSalinityRatio;
        public readonly float DroughtLossRatio;

        public AgriculturalTelemetry(
            uint settlementId,
            uint kingdomId,
            uint cropCommodityId,
            float expectedYieldUnits,
            float actualYieldUnits,
            float soilSalinityRatio,
            float droughtLossRatio)
        {
            SettlementId = settlementId;
            KingdomId = kingdomId;
            CropCommodityId = cropCommodityId;
            ExpectedYieldUnits = expectedYieldUnits;
            ActualYieldUnits = actualYieldUnits;
            SoilSalinityRatio = soilSalinityRatio;
            DroughtLossRatio = droughtLossRatio;
        }
    }

    /// <summary>
    /// Telemetry snapshot of transport corridor or trade route congestion.
    /// Pure value type; zero allocations.
    /// </summary>
    public readonly struct InfrastructureTelemetry
    {
        public readonly ushort CorridorId;
        public readonly uint SettlementId;
        public readonly uint KingdomId;
        public readonly float TransportCapacityUnits;
        public readonly float ActiveVolumeUnits;
        public readonly int AverageDelayDays;
        public readonly float LossRate;

        public InfrastructureTelemetry(
            ushort corridorId,
            uint settlementId,
            uint kingdomId,
            float transportCapacityUnits,
            float activeVolumeUnits,
            int averageDelayDays,
            float lossRate)
        {
            CorridorId = corridorId;
            SettlementId = settlementId;
            KingdomId = kingdomId;
            TransportCapacityUnits = transportCapacityUnits;
            ActiveVolumeUnits = activeVolumeUnits;
            AverageDelayDays = averageDelayDays;
            LossRate = lossRate;
        }
    }
}
