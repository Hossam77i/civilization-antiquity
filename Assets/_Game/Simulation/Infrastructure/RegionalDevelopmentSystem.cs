#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class RegionalDevelopmentSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, RegionalConnectivityRecord> _regionalRecords = new(16);

        public RegionalDevelopmentSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _regionalRecords.Clear();
        }

        public RegionalConnectivityRecord GetOrCreateRegionalRecord(uint regionId)
        {
            if (_regionalRecords.TryGetValue(regionId, out var existing))
                return existing;

            var record = new RegionalConnectivityRecord
            {
                RegionId = regionId,
                MarketAccessibilityScore = 0.50f,
                AverageTravelTimeToCapitalDays = 3.0f,
                FreightCostIndex = 1.0f,
                NetworkResilienceScore = 0.50f,
                ChokepointExposureScore = 0.20f,
                TotalRouteKm = 100.0f
            };

            _regionalRecords[regionId] = record;
            return record;
        }

        public void RegisterExistingRegionalRecord(RegionalConnectivityRecord record)
        {
            if (record == null) return;
            _regionalRecords[record.RegionId] = record;
        }

        public void EvaluateRegionalDivergence(uint regionId, float infrastructureInvestmentDeben, bool hasMajorHub)
        {
            var record = GetOrCreateRegionalRecord(regionId);

            if (infrastructureInvestmentDeben > 500f || hasMajorHub)
            {
                record.MarketAccessibilityScore = Math.Min(1.0f, record.MarketAccessibilityScore + 0.25f);
                record.FreightCostIndex = Math.Max(0.25f, record.FreightCostIndex - 0.55f);
                record.AverageTravelTimeToCapitalDays = Math.Max(0.5f, record.AverageTravelTimeToCapitalDays - 0.4f);
                record.NetworkResilienceScore = Math.Min(1.0f, record.NetworkResilienceScore + 0.10f);
            }
            else
            {
                // Stagnant / bypassed region
                record.MarketAccessibilityScore = Math.Max(0.10f, record.MarketAccessibilityScore - 0.02f);
                record.FreightCostIndex = Math.Min(2.5f, record.FreightCostIndex + 0.03f);
            }
        }
    }
}
