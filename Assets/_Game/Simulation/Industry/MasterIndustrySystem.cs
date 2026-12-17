using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class MasterIndustrySystem
    {
        private readonly SimulationWorld _world;

        public ResourceAndExplorationSystem Exploration { get; }
        public ExtractionSystem Extraction { get; }
        public MaterialTransformationSystem Materials { get; }
        public EnergyAndPowerSystem Energy { get; }
        public ToolAndMachineSystem Tools { get; }
        public ProductionFacilitySystem Facilities { get; }
        public SupplyChainAndBottleneckSystem SupplyChain { get; }
        public IndustrialClusterSystem Clusters { get; }
        public IndustrialLaborAndSafetySystem LaborAndSafety { get; }
        public IndustrialEcologyAndWasteSystem Ecology { get; }
        public IndustrialPolicyAndStandardizationSystem Policy { get; }

        private readonly List<IndustrialCrisisRecord> _crises = new(16);
        private uint _nextCrisisId = 1;

        private bool _hasActiveDailyOperations;
        private bool _hasActiveWeeklyTools;
        private bool _hasActiveMonthly;
        private bool _hasActiveAnnual;

        public IReadOnlyList<IndustrialCrisisRecord> Crises => _crises;

        public MasterIndustrySystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));

            Exploration = new ResourceAndExplorationSystem(world);
            Extraction = new ExtractionSystem(world);
            Materials = new MaterialTransformationSystem(world);
            Energy = new EnergyAndPowerSystem(world);
            Tools = new ToolAndMachineSystem(world);
            Facilities = new ProductionFacilitySystem(world);
            SupplyChain = new SupplyChainAndBottleneckSystem(world);
            Clusters = new IndustrialClusterSystem(world);
            LaborAndSafety = new IndustrialLaborAndSafetySystem(world);
            Ecology = new IndustrialEcologyAndWasteSystem(world);
            Policy = new IndustrialPolicyAndStandardizationSystem(world);
        }

        public void ClearAll()
        {
            Exploration.ClearAll();
            Extraction.ClearAll();
            Materials.ClearAll();
            Energy.ClearAll();
            Tools.ClearAll();
            Facilities.ClearAll();
            SupplyChain.ClearAll();
            Clusters.ClearAll();
            LaborAndSafety.ClearAll();
            Ecology.ClearAll();
            Policy.ClearAll();
            _crises.Clear();
            _nextCrisisId = 1;

            _hasActiveDailyOperations = false;
            _hasActiveWeeklyTools = false;
            _hasActiveMonthly = false;
            _hasActiveAnnual = false;
        }

        public void MarkActiveDaily() => _hasActiveDailyOperations = true;
        public void MarkActiveWeekly() => _hasActiveWeeklyTools = true;
        public void MarkActiveMonthly() => _hasActiveMonthly = true;
        public void MarkActiveAnnual() => _hasActiveAnnual = true;

        public void StepDay()
        {
            if (!_hasActiveDailyOperations)
                return;

            // 1. Energy Generation & Storage
            Energy.StepDay(Materials);

            // 2. Resource Extraction
            Extraction.StepDay(Exploration, Materials, Ecology);

            // 3. Facility Production Transformations
            uint provId = 1; // Default sovereign province
            Facilities.StepDay(Energy, Tools, Materials, Ecology, provId);
        }

        public void StepWeekly()
        {
            if (!_hasActiveWeeklyTools)
                return;

            // Machine Tool Wear & Calibration
            Tools.StepWeekly();
        }

        public void StepMonthly()
        {
            if (!_hasActiveMonthly)
                return;

            // 1. Supply Chain Bottlenecks
            SupplyChain.StepMonthly(Facilities, Materials);

            // 2. Labor Safety & Mechanization Unrest
            LaborAndSafety.StepMonthly(Facilities, Extraction);

            // 3. Environmental Ecology & Dispersion
            Ecology.StepMonthly();

            // 4. Crises Evaluation
            EvaluateCrises();
        }

        public void StepAnnual()
        {
            if (!_hasActiveAnnual)
                return;

            // 1. Geological Exploration Survey Decay
            Exploration.StepAnnual();

            // 2. Industrial Cluster Agglomeration Spillovers
            Clusters.StepAnnual(Facilities);

            // 3. Technical Standards Diffusion
            Policy.StepAnnual();
        }

        private void EvaluateCrises()
        {
            // Check critical ore depletion
            for (int i = 0; i < Exploration.Deposits.Count; i++)
            {
                var dep = Exploration.Deposits[i];
                if (dep.IsDiscovered && dep.RemainingReservesTons <= 0.01f && dep.ExtractedReservesTons > 10f)
                {
                    bool exists = false;
                    for (int c = 0; c < _crises.Count; c++)
                    {
                        if (_crises[c].CrisisType == IndustrialCrisisType.CriticalOreDepletion && _crises[c].SettlementId == dep.SettlementId)
                        {
                            exists = true;
                            break;
                        }
                    }

                    if (!exists)
                    {
                        _crises.Add(new IndustrialCrisisRecord
                        {
                            CrisisId = _nextCrisisId++,
                            CrisisType = IndustrialCrisisType.CriticalOreDepletion,
                            SettlementId = dep.SettlementId,
                            Description = $"Deposit {dep.Name} completely exhausted.",
                            Severity = 0.75f,
                            ActiveYear = _world.Clock.CurrentDate.Year,
                            IsResolved = false
                        });
                    }
                }
            }

            // Check fuel exhaustion
            for (int i = 0; i < Facilities.Facilities.Count; i++)
            {
                var fac = Facilities.Facilities[i];
                if (fac.FacilityType == IndustrialFacilityType.BlastFurnaceFoundry || fac.FacilityType == IndustrialFacilityType.SteamPoweredFactory)
                {
                    float coalOrWood = Materials.GetStock(fac.SettlementId, MaterialType.CoalLump) + Materials.GetStock(fac.SettlementId, MaterialType.Charcoal);
                    if (coalOrWood <= 0.001f && fac.CurrentUtilizationRate <= 0.01f)
                    {
                        bool exists = false;
                        for (int c = 0; c < _crises.Count; c++)
                        {
                            if (_crises[c].CrisisType == IndustrialCrisisType.FuelExhaustionFamine && _crises[c].SettlementId == fac.SettlementId)
                            {
                                exists = true;
                                break;
                            }
                        }

                        if (!exists)
                        {
                            _crises.Add(new IndustrialCrisisRecord
                            {
                                CrisisId = _nextCrisisId++,
                                CrisisType = IndustrialCrisisType.FuelExhaustionFamine,
                                SettlementId = fac.SettlementId,
                                Description = $"Facility {fac.Name} halted due to severe fuel exhaustion.",
                                Severity = 0.85f,
                                ActiveYear = _world.Clock.CurrentDate.Year,
                                IsResolved = false
                            });
                        }
                    }
                }
            }
        }
    }
}
