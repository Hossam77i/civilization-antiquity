using System;
using System.Collections.Generic;
using Game.Simulation.Industry;
using Game.Simulation.World;

namespace Game.Presentation.Industry
{
    public struct IndustrialCapacityReadModel
    {
        public int TotalDepositsCount;
        public int ActiveMinesCount;
        public float TotalDailyExtractionTons;
        public float TotalRefinedMetalStockTons;
        public float TotalEnergyGeneratedMJ;
        public float TotalEnergyConsumedMJ;
        public int ActiveFactoriesCount;
        public int TotalIndustrialWorkforce;
        public int TotalMachineToolsCount;
        public int InterchangeablePartsReadyCount;
        public int BottleneckFacilitiesCount;
        public int TotalIndustrialClustersCount;
        public IndustrialPollutionSeverity CivilizationPollutionSeverity;
    }

    public struct DepositProjectionModel
    {
        public uint DepositId;
        public string Name;
        public RawResourceCategory Category;
        public RawResourceType ResourceType;
        public float RemainingReservesTons;
        public float AccessibilityFactor;
        public bool IsDiscovered;
        public float SurveyConfidence;
    }

    public struct FacilityProjectionModel
    {
        public uint FacilityId;
        public uint SettlementId;
        public string Name;
        public IndustrialFacilityType FacilityType;
        public IndustrialScaleTier ScaleTier;
        public int WorkforceAssigned;
        public float DailyThroughputCapacityTons;
        public float CurrentUtilizationRate;
        public float MaintenanceCondition;
        public float BreakdownRisk;
    }

    public struct SupplyChainBottleneckProjectionModel
    {
        public uint FacilityId;
        public uint SettlementId;
        public MaterialType ConstrainingInput;
        public float BottleneckSeverity;
        public float DaysOfBufferStock;
    }

    public sealed class IndustryProjectionEngine
    {
        public IndustrialCapacityReadModel ProjectCapacity(SimulationWorld world)
        {
            var ind = world.Industry;
            if (ind == null) return default;

            float dailyExtraction = 0f;
            for (int i = 0; i < ind.Extraction.Operations.Count; i++)
            {
                dailyExtraction += ind.Extraction.Operations[i].DailyOutputTons;
            }

            float energyGen = 0f;
            float energyCon = 0f;
            for (int i = 0; i < ind.Energy.Nodes.Count; i++)
            {
                energyGen += ind.Energy.Nodes[i].DailyGenerationMJ;
                energyCon += ind.Energy.Nodes[i].DailyConsumptionMJ;
            }

            int workforce = 0;
            int interchangeableReady = 0;
            for (int i = 0; i < ind.Facilities.Facilities.Count; i++)
            {
                var f = ind.Facilities.Facilities[i];
                workforce += f.WorkforceAssigned;
                if (ind.Tools.IsInterchangeablePartsCapable(f.FacilityId))
                    interchangeableReady++;
            }

            return new IndustrialCapacityReadModel
            {
                TotalDepositsCount = ind.Exploration.Deposits.Count,
                ActiveMinesCount = ind.Extraction.Operations.Count,
                TotalDailyExtractionTons = dailyExtraction,
                TotalRefinedMetalStockTons = ind.Materials.GetStock(1, MaterialType.RefinedCopper) + ind.Materials.GetStock(1, MaterialType.PigIron),
                TotalEnergyGeneratedMJ = energyGen,
                TotalEnergyConsumedMJ = energyCon,
                ActiveFactoriesCount = ind.Facilities.Facilities.Count,
                TotalIndustrialWorkforce = workforce,
                TotalMachineToolsCount = ind.Tools.Tools.Count,
                InterchangeablePartsReadyCount = interchangeableReady,
                BottleneckFacilitiesCount = ind.SupplyChain.GetActiveBottlenecksCount(),
                TotalIndustrialClustersCount = ind.Clusters.Clusters.Count,
                CivilizationPollutionSeverity = IndustrialPollutionSeverity.Negligible
            };
        }
    }
}
