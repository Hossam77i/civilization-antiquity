#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class ExtractionOperation
    {
        public uint OperationId { get; set; }
        public uint DepositId { get; set; }
        public uint SettlementId { get; set; }
        public ExtractionMethod Method { get; set; }
        public ToolTier Tools { get; set; }
        public int Workforce { get; set; }
        public bool HasAdequatePumping { get; set; }
        public bool ShoringTimberMaintained { get; set; }
        public float DailyOutputTons { get; set; }
        public float CumulativeTonsExtracted { get; set; }
    }

    public sealed class ExtractionSystem
    {
        private readonly SimulationWorld _world;
        private readonly List<ExtractionOperation> _operations = new(32);
        private uint _nextOpId = 1;

        public IReadOnlyList<ExtractionOperation> Operations => _operations;

        public ExtractionSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _operations.Clear();
            _nextOpId = 1;
        }

        public ExtractionOperation EstablishMine(
            uint depositId,
            uint settlementId,
            ExtractionMethod method,
            ToolTier tools,
            int workforce)
        {
            var op = new ExtractionOperation
            {
                OperationId = _nextOpId++,
                DepositId = depositId,
                SettlementId = settlementId,
                Method = method,
                Tools = tools,
                Workforce = Math.Max(1, workforce),
                HasAdequatePumping = true,
                ShoringTimberMaintained = true,
                DailyOutputTons = 0f,
                CumulativeTonsExtracted = 0f
            };

            _operations.Add(op);
            _world.Industry?.MarkActiveDaily();
            _world.Industry?.MarkActiveMonthly();
            return op;
        }

        public ExtractionOperation? GetOperation(uint operationId)
        {
            for (int i = 0; i < _operations.Count; i++)
            {
                if (_operations[i].OperationId == operationId)
                    return _operations[i];
            }
            return null;
        }

        public void StepDay(
            ResourceAndExplorationSystem exploration,
            MaterialTransformationSystem materials,
            IndustrialEcologyAndWasteSystem ecology)
        {
            for (int i = 0; i < _operations.Count; i++)
            {
                var op = _operations[i];
                var dep = exploration.GetDeposit(op.DepositId);
                if (dep == null || dep.RemainingReservesTons <= 0.001f)
                {
                    op.DailyOutputTons = 0f;
                    continue;
                }

                float toolMultiplier = GetToolTierProductivity(op.Tools);
                float gradeMultiplier = GetGradeMultiplier(dep.Grade);

                // Deep water table drainage penalty
                float pumpingFactor = 1.0f;
                if (dep.WaterTableDepthMeters > 30f && !op.HasAdequatePumping)
                {
                    pumpingFactor = Math.Max(0.2f, 1.0f - (dep.WaterTableDepthMeters - 30f) * 0.02f);
                }

                // Shoring penalty
                float shoringFactor = op.ShoringTimberMaintained ? 1.0f : 0.6f;

                float grossDemand = op.Workforce * 0.05f * toolMultiplier * gradeMultiplier * dep.AccessibilityFactor * pumpingFactor * shoringFactor;
                float actualExtracted = exploration.DepleteDeposit(dep.DepositId, grossDemand);

                op.DailyOutputTons = actualExtracted;
                op.CumulativeTonsExtracted += actualExtracted;

                if (actualExtracted > 0.0001f)
                {
                    // Strict Mass Conservation: Gross = Useful Ore + Tailings Slag
                    float usefulOre = actualExtracted * dep.Purity;
                    float tailings = actualExtracted * (1.0f - dep.Purity);

                    MaterialType oreType = MapRawResourceToMaterial(dep.ResourceType);
                    materials.AddStock(op.SettlementId, oreType, usefulOre);
                    ecology.RecordExtractionTailings(dep.ProvinceId, op.SettlementId, tailings);
                }
            }
        }

        public static float GetToolTierProductivity(ToolTier tier)
        {
            return tier switch
            {
                ToolTier.PrimitiveStoneBone => 1.0f,
                ToolTier.CastCopperBronze => 1.8f,
                ToolTier.ForgedWroughtIron => 2.8f,
                ToolTier.HardenedSteel => 4.2f,
                ToolTier.MachineToolPioneer => 7.0f,
                ToolTier.HighPrecisionInterchangeable => 12.0f,
                ToolTier.AutomatedCNC => 25.0f,
                _ => 1.0f
            };
        }

        public static float GetGradeMultiplier(ResourceGrade grade)
        {
            return grade switch
            {
                ResourceGrade.Trace => 0.4f,
                ResourceGrade.LowGrade => 0.7f,
                ResourceGrade.MediumGrade => 1.0f,
                ResourceGrade.HighGrade => 1.4f,
                ResourceGrade.RichVein => 2.0f,
                ResourceGrade.UltraPure => 3.0f,
                _ => 1.0f
            };
        }

        public static MaterialType MapRawResourceToMaterial(RawResourceType res)
        {
            return res switch
            {
                RawResourceType.CopperOre => MaterialType.CopperOreRaw,
                RawResourceType.TinOre => MaterialType.TinOreRaw,
                RawResourceType.IronOre => MaterialType.IronOreRaw,
                RawResourceType.CoalBituminous => MaterialType.CoalLump,
                RawResourceType.CoalAnthracite => MaterialType.CoalLump,
                RawResourceType.TimberHardwood => MaterialType.TimberLogs,
                RawResourceType.Limestone => MaterialType.Quicklime,
                RawResourceType.ClaySedimentary => MaterialType.ClayBrick,
                _ => MaterialType.TimberLogs
            };
        }
    }
}
