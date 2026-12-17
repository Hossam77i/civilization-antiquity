using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.Crafts;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public readonly struct ProductionBottleneckSnapshot
    {
        public readonly uint FacilityId;
        public readonly uint SettlementId;
        public readonly string FacilityName;
        public readonly WorkshopOperationalStatus Status;
        public readonly float Severity;
        public readonly CommodityType MissingCommodity;
        public readonly string ReasonCode;

        public ProductionBottleneckSnapshot(
            uint facilityId,
            uint settlementId,
            string facilityName,
            WorkshopOperationalStatus status,
            float severity,
            CommodityType missingCommodity,
            string reasonCode)
        {
            FacilityId = facilityId;
            SettlementId = settlementId;
            FacilityName = facilityName ?? string.Empty;
            Status = status;
            Severity = severity;
            MissingCommodity = missingCommodity;
            ReasonCode = reasonCode ?? string.Empty;
        }
    }

    public sealed class SupplyChainAndBottleneckSystem
    {
        private readonly SimulationWorld _world;
        private readonly List<SupplyChainNodeRecord> _nodes = new(64);
        private uint _nextNodeId = 1;

        public IReadOnlyList<SupplyChainNodeRecord> Nodes => _nodes;

        public SupplyChainAndBottleneckSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _nodes.Clear();
            _nextNodeId = 1;
        }

        public void StepMonthly(
            ProductionFacilitySystem facilities,
            MaterialTransformationSystem materials)
        {
            _nodes.Clear();
            _nextNodeId = 1;

            for (int i = 0; i < facilities.Facilities.Count; i++)
            {
                var fac = facilities.Facilities[i];
                float dailyNeed = fac.DailyThroughputCapacityTons * fac.CurrentUtilizationRate;
                float currentStock = materials.GetStock(fac.SettlementId, fac.PrimaryMaterialInput);

                float daysBuffer = dailyNeed > 0.0001f ? (currentStock / dailyNeed) : 99f;
                bool isShortage = daysBuffer < 5.0f;
                float severity = isShortage ? Math.Clamp((5.0f - daysBuffer) / 5.0f, 0f, 1.0f) : 0f;

                var node = new SupplyChainNodeRecord
                {
                    NodeId = _nextNodeId++,
                    FacilityId = fac.FacilityId,
                    SettlementId = fac.SettlementId,
                    ConstrainingInput = fac.PrimaryMaterialInput,
                    BottleneckSeverity = severity,
                    DaysOfBufferStock = daysBuffer,
                    HasShortage = isShortage
                };

                _nodes.Add(node);
            }
        }

        public int GetActiveBottlenecksCount()
        {
            int count = 0;
            for (int i = 0; i < _nodes.Count; i++)
            {
                if (_nodes[i].HasShortage) count++;
            }
            return count;
        }

        public float GetAverageCivilizationBottleneckSeverity()
        {
            if (_nodes.Count == 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < _nodes.Count; i++)
            {
                sum += _nodes[i].BottleneckSeverity;
            }
            return sum / _nodes.Count;
        }

        /// <summary>
        /// Zero-GC aggregator surfacing real-time bottlenecks from both Bronze Age workshops
        /// (workers, inputs, funds, storage, under-construction) and heavy industrial facilities.
        /// </summary>
        public static void CollectLiveBottlenecks(
            SimulationWorld world,
            uint settlementIdFilter,
            List<ProductionBottleneckSnapshot> results)
        {
            if (world == null || results == null) return;
            results.Clear();

            var workshops = world.Workshops;
            for (int i = 0; i < workshops.Count; i++)
            {
                var ws = workshops[i];
                if (settlementIdFilter > 0 && ws.SettlementId != settlementIdFilter) continue;

                if (ws.OperationalStatus != WorkshopOperationalStatus.Operating)
                {
                    float sev = ws.OperationalStatus switch
                    {
                        WorkshopOperationalStatus.MissingRawMaterials => 0.85f,
                        WorkshopOperationalStatus.MissingWorkers => 0.80f,
                        WorkshopOperationalStatus.StorageFull => 0.70f,
                        WorkshopOperationalStatus.InsufficientFunds => 0.90f,
                        _ => 0.45f
                    };
                    results.Add(new ProductionBottleneckSnapshot(
                        ws.WorkshopId,
                        ws.SettlementId,
                        ws.Name,
                        ws.OperationalStatus,
                        sev,
                        ws.ConstrainingInputCommodity,
                        ws.BlockedReason));
                }
            }

            if (world.Industry?.SupplyChain != null && world.Industry.Facilities != null)
            {
                var nodes = world.Industry.SupplyChain.Nodes;
                for (int i = 0; i < nodes.Count; i++)
                {
                    var n = nodes[i];
                    if (settlementIdFilter > 0 && n.SettlementId != settlementIdFilter) continue;
                    if (!n.HasShortage) continue;

                    var fac = world.Industry.Facilities.GetFacility(n.FacilityId);
                    results.Add(new ProductionBottleneckSnapshot(
                        n.FacilityId,
                        n.SettlementId,
                        fac != null ? fac.Name : $"Facility #{n.FacilityId}",
                        WorkshopOperationalStatus.MissingRawMaterials,
                        n.BottleneckSeverity,
                        CommodityType.None,
                        $"LowInput:{n.ConstrainingInput}"));
                }
            }
        }
    }
}
