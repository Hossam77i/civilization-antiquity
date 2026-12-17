#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class ProductionFacilitySystem
    {
        private readonly SimulationWorld _world;
        private readonly List<IndustrialFacilityRecord> _facilities = new(64);
        private uint _nextFacilityId = 1;

        public IReadOnlyList<IndustrialFacilityRecord> Facilities => _facilities;

        public ProductionFacilitySystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _facilities.Clear();
            _nextFacilityId = 1;
        }

        public IndustrialFacilityRecord EstablishFacility(
            uint settlementId,
            string name,
            IndustrialFacilityType facilityType,
            IndustrialScaleTier scaleTier,
            int workforceCapacity,
            MaterialType primaryInput,
            MaterialType primaryOutput,
            float dailyThroughputCapacityTons,
            float requiredEnergyDailyMJ,
            float capitalValueDeben)
        {
            var fac = new IndustrialFacilityRecord
            {
                FacilityId = _nextFacilityId++,
                SettlementId = settlementId,
                Name = name,
                FacilityType = facilityType,
                ScaleTier = scaleTier,
                WorkforceAssigned = workforceCapacity / 2,
                WorkforceCapacity = workforceCapacity,
                PrimaryMaterialInput = primaryInput,
                SecondaryMaterialInput = primaryInput,
                PrimaryMaterialOutput = primaryOutput,
                DailyThroughputCapacityTons = dailyThroughputCapacityTons,
                CurrentUtilizationRate = 0.5f,
                MaintenanceCondition = 1.0f,
                BreakdownRisk = 0.01f,
                CapitalValueDeben = capitalValueDeben,
                RequiredEnergyDailyMJ = requiredEnergyDailyMJ,
                ActiveMachineToolsCount = 0
            };

            _facilities.Add(fac);
            _world.Industry?.MarkActiveDaily();
            _world.Industry?.MarkActiveMonthly();
            _world.Industry?.MarkActiveAnnual();
            return fac;
        }

        public IndustrialFacilityRecord? GetFacility(uint facilityId)
        {
            for (int i = 0; i < _facilities.Count; i++)
            {
                if (_facilities[i].FacilityId == facilityId)
                    return _facilities[i];
            }
            return null;
        }

        public void StepDay(
            EnergyAndPowerSystem energy,
            ToolAndMachineSystem tools,
            MaterialTransformationSystem materials,
            IndustrialEcologyAndWasteSystem ecology,
            uint provinceId)
        {
            for (int i = 0; i < _facilities.Count; i++)
            {
                var fac = _facilities[i];

                // Labor ratio
                float laborRatio = fac.WorkforceCapacity > 0 ? ((float)fac.WorkforceAssigned / fac.WorkforceCapacity) : 0f;
                if (laborRatio <= 0.01f)
                {
                    fac.CurrentUtilizationRate = 0f;
                    continue;
                }

                // Energy fulfillment
                float energyFulfilled = 1.0f;
                if (fac.RequiredEnergyDailyMJ > 0f)
                {
                    energyFulfilled = energy.RequestPower(fac.SettlementId, fac.RequiredEnergyDailyMJ);
                }

                // Tool productivity
                float toolMult = tools.GetFacilityToolMultiplier(fac.FacilityId);

                // Maintenance drag
                float conditionFactor = Math.Clamp(fac.MaintenanceCondition, 0.1f, 1.0f);

                // Effective throughput target
                float targetThroughput = fac.DailyThroughputCapacityTons * laborRatio * energyFulfilled * conditionFactor * (toolMult > 0 ? (float)Math.Sqrt(toolMult) : 1f);

                // Check and consume primary inputs
                float availInput = materials.GetStock(fac.SettlementId, fac.PrimaryMaterialInput);
                float actualInputProcessed = Math.Min(targetThroughput, availInput);

                if (actualInputProcessed > 0.0001f)
                {
                    materials.ConsumeStock(fac.SettlementId, fac.PrimaryMaterialInput, actualInputProcessed);

                    // Conversion efficiency (mass conservation: output = input * yield, remainder is slag/loss)
                    float yieldRate = GetBaseYieldRate(fac.PrimaryMaterialInput, fac.PrimaryMaterialOutput);
                    float outputProduced = actualInputProcessed * yieldRate;
                    float byproductSlag = actualInputProcessed * (1.0f - yieldRate);

                    materials.AddStock(fac.SettlementId, fac.PrimaryMaterialOutput, outputProduced);
                    ecology.RecordIndustrialEmissions(provinceId, fac.SettlementId, byproductSlag * 0.3f, byproductSlag * 0.7f);

                    fac.CurrentUtilizationRate = fac.DailyThroughputCapacityTons > 0.001f ? (actualInputProcessed / fac.DailyThroughputCapacityTons) : 0f;
                }
                else
                {
                    fac.CurrentUtilizationRate = 0f;
                }

                // Daily wear & maintenance condition decay
                fac.MaintenanceCondition = Math.Max(0.05f, fac.MaintenanceCondition - 0.003f * fac.CurrentUtilizationRate);
                fac.BreakdownRisk = Math.Clamp((1.0f - fac.MaintenanceCondition) * 0.5f, 0.01f, 0.95f);
            }
        }

        public void MaintainFacility(uint facilityId, float maintenanceFunding)
        {
            var fac = GetFacility(facilityId);
            if (fac == null) return;

            fac.MaintenanceCondition = Math.Clamp(fac.MaintenanceCondition + maintenanceFunding * 0.2f, 0.05f, 1.0f);
            fac.BreakdownRisk = Math.Clamp((1.0f - fac.MaintenanceCondition) * 0.5f, 0.01f, 0.95f);
        }

        public static float GetBaseYieldRate(MaterialType input, MaterialType output)
        {
            // Physical conversion ratios
            if (input == MaterialType.TimberLogs && output == MaterialType.Charcoal) return 0.25f;
            if (input == MaterialType.CopperOreRaw && output == MaterialType.RefinedCopper) return 0.30f;
            if (input == MaterialType.IronOreRaw && output == MaterialType.PigIron) return 0.50f;
            if (input == MaterialType.IronOreRaw && output == MaterialType.WroughtIron) return 0.25f;
            if (input == MaterialType.PigIron && output == MaterialType.BessemerSteel) return 0.92f;
            if (input == MaterialType.RefinedCopper && output == MaterialType.BronzeIngot) return 0.95f;
            if (input == MaterialType.BronzeIngot && output == MaterialType.HandToolsBronze) return 0.95f;
            if (input == MaterialType.WroughtIron && output == MaterialType.HandToolsIron) return 0.95f;
            if (input == MaterialType.BessemerSteel && output == MaterialType.HandToolsSteel) return 0.95f;
            if (input == MaterialType.BessemerSteel && output == MaterialType.MachinePartsPrecision) return 0.90f;
            return 0.80f;
        }
    }
}
