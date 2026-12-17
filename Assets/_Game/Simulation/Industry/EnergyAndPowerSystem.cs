using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class EnergyAndPowerSystem
    {
        private readonly SimulationWorld _world;
        private readonly List<EnergyGridNodeRecord> _nodes = new(64);
        private uint _nextNodeId = 1;

        public IReadOnlyList<EnergyGridNodeRecord> Nodes => _nodes;

        public EnergyAndPowerSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _nodes.Clear();
            _nextNodeId = 1;
        }

        public EnergyGridNodeRecord BuildPowerFacility(
            uint settlementId,
            string name,
            EnergySourceType sourceType,
            EnergyCarrierType carrierType,
            float installedCapacityMJ,
            float storageCapacityMJ,
            float efficiency)
        {
            var node = new EnergyGridNodeRecord
            {
                NodeId = _nextNodeId++,
                SettlementId = settlementId,
                Name = name,
                SourceType = sourceType,
                CarrierType = carrierType,
                InstalledCapacityMJ = installedCapacityMJ,
                DailyGenerationMJ = 0f,
                DailyConsumptionMJ = 0f,
                StorageCapacityMJ = storageCapacityMJ,
                StoredMJ = storageCapacityMJ * 0.5f,
                Efficiency = Math.Clamp(efficiency, 0.01f, 0.98f),
                LossRatePerKm = GetDefaultLossRate(carrierType),
                IsOperational = true
            };

            _nodes.Add(node);
            _world.Industry?.MarkActiveDaily();
            return node;
        }

        public static float GetDefaultLossRate(EnergyCarrierType carrier)
        {
            return carrier switch
            {
                EnergyCarrierType.MechanicalShaft => 0.40f, // 40% loss per km; cannot transmit beyond local mill
                EnergyCarrierType.SteamPiping => 0.25f,
                EnergyCarrierType.HydraulicHead => 0.10f,
                EnergyCarrierType.CompressedAir => 0.15f,
                EnergyCarrierType.FuelTransport => 0.02f, // Fuel can travel far
                EnergyCarrierType.HighVoltageWire => 0.03f,
                _ => 0.10f
            };
        }

        public float GetTotalAvailableEnergyMJ(uint settlementId)
        {
            float total = 0f;
            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                if (n.SettlementId == settlementId && n.IsOperational)
                {
                    total += n.DailyGenerationMJ + n.StoredMJ;
                }
            }
            return total;
        }

        public void StepDay(MaterialTransformationSystem materials)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                if (!n.IsOperational)
                {
                    n.DailyGenerationMJ = 0f;
                    continue;
                }

                float generated = 0f;
                switch (n.SourceType)
                {
                    case EnergySourceType.HumanMuscle:
                        // Muscle labor capacity
                        generated = n.InstalledCapacityMJ * n.Efficiency;
                        break;

                    case EnergySourceType.HydropowerWaterwheel:
                        // Continuous water flow
                        generated = n.InstalledCapacityMJ * n.Efficiency;
                        break;

                    case EnergySourceType.BiomassWood:
                    case EnergySourceType.Charcoal:
                    case EnergySourceType.BituminousCoal:
                    case EnergySourceType.Anthracite:
                    case EnergySourceType.SteamEngine:
                        // Requires fuel from settlement stock
                        MaterialType neededFuel = n.SourceType switch
                        {
                            EnergySourceType.Charcoal => MaterialType.Charcoal,
                            EnergySourceType.BituminousCoal => MaterialType.CoalLump,
                            EnergySourceType.Anthracite => MaterialType.CoalLump,
                            _ => MaterialType.TimberLogs
                        };

                        float energyDensityMJPerTon = neededFuel switch
                        {
                            MaterialType.Charcoal => 30000f,
                            MaterialType.CoalLump => 27000f,
                            _ => 15000f
                        };

                        float fuelTonsNeeded = n.InstalledCapacityMJ / (energyDensityMJPerTon * Math.Max(0.01f, n.Efficiency));
                        float availFuel = materials.GetStock(n.SettlementId, neededFuel);
                        float fuelToBurn = Math.Min(fuelTonsNeeded, availFuel);

                        if (fuelToBurn > 0.0001f)
                        {
                            materials.ConsumeStock(n.SettlementId, neededFuel, fuelToBurn);
                            generated = fuelToBurn * energyDensityMJPerTon * n.Efficiency;
                        }
                        break;

                    default:
                        generated = n.InstalledCapacityMJ * n.Efficiency;
                        break;
                }

                n.DailyGenerationMJ = generated;

                // Buffer into storage if available
                if (n.StorageCapacityMJ > 0f)
                {
                    float room = n.StorageCapacityMJ - n.StoredMJ;
                    float excess = Math.Max(0f, generated - n.DailyConsumptionMJ);
                    float toStore = Math.Min(room, excess);
                    n.StoredMJ = Math.Clamp(n.StoredMJ + toStore, 0f, n.StorageCapacityMJ);
                }

                // Reset daily consumption counter
                n.DailyConsumptionMJ = 0f;
            }
        }

        public float RequestPower(uint settlementId, float requiredMJ)
        {
            if (requiredMJ <= 0f) return 1.0f;

            float allocated = 0f;
            for (int i = 0; i < _nodes.Count; i++)
            {
                var n = _nodes[i];
                if (n.SettlementId != settlementId || !n.IsOperational)
                    continue;

                float availFromGeneration = Math.Max(0f, n.DailyGenerationMJ - n.DailyConsumptionMJ);
                float fromGen = Math.Min(availFromGeneration, requiredMJ - allocated);
                n.DailyConsumptionMJ += fromGen;
                allocated += fromGen;

                if (allocated < requiredMJ && n.StoredMJ > 0f)
                {
                    float fromStore = Math.Min(n.StoredMJ, requiredMJ - allocated);
                    n.StoredMJ -= fromStore;
                    allocated += fromStore;
                }

                if (allocated >= requiredMJ)
                    break;
            }

            return requiredMJ > 0.001f ? (allocated / requiredMJ) : 1.0f;
        }
    }
}
