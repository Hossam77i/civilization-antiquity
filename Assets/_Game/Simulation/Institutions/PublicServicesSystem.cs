using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Manages state-funded civic services: granaries, irrigation maintenance,
    /// road/bridge repair, municipal sanitation, and emergency disaster relief.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class PublicServicesSystem
    {
        private readonly List<PublicServiceRecord> _services = new(32);
        private uint _nextServiceId = 1;

        public IReadOnlyList<PublicServiceRecord> Services => _services;

        public float TotalMonthlyServiceCostsDeben { get; set; }

        public PublicServicesSystem()
        {
        }

        public void Clear()
        {
            _services.Clear();
            _nextServiceId = 1;
            TotalMonthlyServiceCostsDeben = 0f;
        }

        public PublicServiceRecord RegisterService(
            uint kingdomId,
            uint settlementId,
            PublicServiceType serviceType,
            float monthlyCostDeben,
            float initialCondition,
            float coverageRate,
            int populationServed)
        {
            // If already exists, update
            for (int i = 0; i < _services.Count; i++)
            {
                if (_services[i].KingdomId == kingdomId &&
                    _services[i].SettlementId == settlementId &&
                    _services[i].ServiceType == serviceType)
                {
                    var existing = _services[i];
                    existing.MonthlyOperatingCostDeben = Math.Max(0.1f, monthlyCostDeben);
                    existing.MaintenanceCondition = Math.Clamp(initialCondition, 0.05f, 1.0f);
                    existing.EffectiveCoverageRate = Math.Clamp(coverageRate, 0.05f, 1.0f);
                    existing.PopulationServed = populationServed;
                    return existing;
                }
            }

            var record = new PublicServiceRecord(
                _nextServiceId++,
                kingdomId,
                settlementId,
                serviceType,
                Math.Max(0.1f, monthlyCostDeben),
                Math.Clamp(initialCondition, 0.05f, 1.0f),
                Math.Clamp(coverageRate, 0.05f, 1.0f),
                populationServed);

            _services.Add(record);
            return record;
        }

        public PublicServiceRecord GetService(uint kingdomId, uint settlementId, PublicServiceType serviceType)
        {
            for (int i = 0; i < _services.Count; i++)
            {
                if (_services[i].KingdomId == kingdomId &&
                    _services[i].SettlementId == settlementId &&
                    _services[i].ServiceType == serviceType)
                    return _services[i];
            }
            return null;
        }

        public float GetAverageInfrastructureCondition(uint kingdomId)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < _services.Count; i++)
            {
                if (_services[i].KingdomId == kingdomId)
                {
                    sum += _services[i].MaintenanceCondition;
                    count++;
                }
            }
            return count > 0 ? (sum / count) : 0.50f;
        }

        public float CalculateTotalMonthlyCost(uint kingdomId)
        {
            float total = 0f;
            for (int i = 0; i < _services.Count; i++)
            {
                if (_services[i].KingdomId == kingdomId)
                {
                    total += _services[i].MonthlyOperatingCostDeben;
                }
            }
            return total;
        }

        /// <summary>
        /// Monthly step: decays or maintains infrastructure conditions based on treasury budget funding ratio.
        /// Zero managed allocations.
        /// </summary>
        public void StepMonthly(uint kingdomId, float fundingRatio)
        {
            float funding = Math.Clamp(fundingRatio, 0f, 1.5f);

            for (int i = 0; i < _services.Count; i++)
            {
                var s = _services[i];
                if (s.KingdomId != kingdomId) continue;

                if (funding >= 1.0f)
                {
                    // Fully funded: gradual restoration towards perfect condition
                    float recovery = (funding - 0.9f) * 0.02f;
                    s.MaintenanceCondition = Math.Clamp(s.MaintenanceCondition + recovery, 0.05f, 1.0f);
                }
                else
                {
                    // Underfunded: physical decay
                    float decay = (1.0f - funding) * 0.035f;
                    s.MaintenanceCondition = Math.Clamp(s.MaintenanceCondition - decay, 0.05f, 1.0f);
                }

                // Effective coverage equals theoretical coverage scaled by condition
                s.EffectiveCoverageRate = Math.Clamp(s.MaintenanceCondition * funding, 0.05f, 1.0f);
            }
        }
    }
}
