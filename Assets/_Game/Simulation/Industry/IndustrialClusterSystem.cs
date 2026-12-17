#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class IndustrialClusterSystem
    {
        private readonly SimulationWorld _world;
        private readonly List<IndustrialClusterRecord> _clusters = new(32);
        private uint _nextClusterId = 1;

        public IReadOnlyList<IndustrialClusterRecord> Clusters => _clusters;

        public IndustrialClusterSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _clusters.Clear();
            _nextClusterId = 1;
        }

        public IndustrialClusterRecord? GetCluster(uint settlementId)
        {
            for (int i = 0; i < _clusters.Count; i++)
            {
                if (_clusters[i].SettlementId == settlementId)
                    return _clusters[i];
            }
            return null;
        }

        public void StepAnnual(ProductionFacilitySystem facilities)
        {
            // Evaluate facility density per settlement
            var facCounts = new Dictionary<uint, (int Count, int TotalWorkers)>();
            for (int i = 0; i < facilities.Facilities.Count; i++)
            {
                var fac = facilities.Facilities[i];
                if (!facCounts.ContainsKey(fac.SettlementId))
                    facCounts[fac.SettlementId] = (0, 0);

                var cur = facCounts[fac.SettlementId];
                facCounts[fac.SettlementId] = (cur.Count + 1, cur.TotalWorkers + fac.WorkforceAssigned);
            }

            foreach (var kvp in facCounts)
            {
                uint settlementId = kvp.Key;
                int count = kvp.Value.Count;
                int workers = kvp.Value.TotalWorkers;

                if (count >= 2)
                {
                    var existing = GetCluster(settlementId);
                    if (existing == null)
                    {
                        existing = new IndustrialClusterRecord
                        {
                            ClusterId = _nextClusterId++,
                            ProvinceId = 1,
                            SettlementId = settlementId,
                            ClusterName = $"Industrial District of Settlement {settlementId}",
                            Specialization = MaterialCategory.RefinedMetal,
                            AgglomerationFactor = 1.0f,
                            LaborPoolSpecialists = workers,
                            SupplierSynergyBonus = 0.05f,
                            KnowledgeSpilloverBonus = 0.05f
                        };
                        _clusters.Add(existing);
                    }

                    // Update agglomeration metrics
                    float scaleFactor = (float)Math.Log(1.0 + count);
                    existing.AgglomerationFactor = Math.Clamp(1.0f + scaleFactor * 0.20f, 1.0f, 2.5f);
                    existing.LaborPoolSpecialists = workers;
                    existing.SupplierSynergyBonus = Math.Clamp(scaleFactor * 0.15f, 0.05f, 0.40f);
                    existing.KnowledgeSpilloverBonus = Math.Clamp(scaleFactor * 0.12f, 0.05f, 0.35f);
                }
            }
        }
    }
}
