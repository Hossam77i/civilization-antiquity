#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class SettlementExpansionSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, SettlementSpatialRecord> _spatialRecords = new(16);
        private readonly List<UrbanInfrastructureRecord> _urbanUtilities = new(32);
        private uint _nextUtilityId = 1;

        public IReadOnlyList<UrbanInfrastructureRecord> UrbanUtilities => _urbanUtilities;

        public SettlementExpansionSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _spatialRecords.Clear();
            _urbanUtilities.Clear();
            _nextUtilityId = 1;
        }

        public SettlementSpatialRecord GetOrCreateSpatialRecord(uint settlementId, int initialPopulation)
        {
            if (_spatialRecords.TryGetValue(settlementId, out var existing))
                return existing;

            int housing = Math.Max(100, initialPopulation);
            var record = new SettlementSpatialRecord
            {
                SettlementId = settlementId,
                BuiltUpAreaSqKm = Math.Max(0.5f, initialPopulation / 4000.0f),
                TotalHousingUnits = housing,
                PopulationHoused = initialPopulation,
                OvercrowdingRatio = 1.0f,
                InformalSettlementPopulation = 0,
                SanitationCoverageRatio = 0.50f,
                CleanWaterCoverageRatio = 0.50f,
                UrbanDiseasePenalty = 0.0f
            };

            _spatialRecords[settlementId] = record;
            return record;
        }

        public void RegisterExistingSpatialRecord(SettlementSpatialRecord record)
        {
            if (record == null) return;
            _spatialRecords[record.SettlementId] = record;
        }

        public UrbanInfrastructureRecord AddUrbanUtility(
            uint settlementId,
            UrbanInfrastructureType type,
            int capacityPop,
            float operatingCostDeben)
        {
            var util = new UrbanInfrastructureRecord
            {
                InfrastructureId = _nextUtilityId++,
                SettlementId = settlementId,
                Type = type,
                CapacityServicePopulation = Math.Max(100, capacityPop),
                CurrentPopulationServed = 0,
                ConditionRating = 1.0f,
                MonthlyOperatingCostDeben = operatingCostDeben,
                IsOperational = true
            };

            _urbanUtilities.Add(util);
            RecalculateUrbanCoverage(settlementId);
            return util;
        }

        public void RegisterExistingUtility(UrbanInfrastructureRecord util)
        {
            if (util == null) return;
            if (util.InfrastructureId >= _nextUtilityId)
                _nextUtilityId = util.InfrastructureId + 1;

            _urbanUtilities.Add(util);
        }

        public void StepSettlementHousingAndDensity(uint settlementId, int currentPopulation)
        {
            var spatial = GetOrCreateSpatialRecord(settlementId, currentPopulation);

            spatial.PopulationHoused = Math.Min(currentPopulation, spatial.TotalHousingUnits);
            if (currentPopulation > spatial.TotalHousingUnits)
            {
                int unhoused = currentPopulation - spatial.TotalHousingUnits;
                spatial.InformalSettlementPopulation = unhoused;
                spatial.OvercrowdingRatio = (float)currentPopulation / Math.Max(1, spatial.TotalHousingUnits);
            }
            else
            {
                spatial.InformalSettlementPopulation = 0;
                spatial.OvercrowdingRatio = (float)currentPopulation / Math.Max(1, spatial.TotalHousingUnits);
            }

            RecalculateUrbanCoverage(settlementId);
        }

        public void ConstructHousing(uint settlementId, int addedUnits, float builtAreaSqKm)
        {
            var spatial = GetOrCreateSpatialRecord(settlementId, 1000);
            spatial.TotalHousingUnits += addedUnits;
            spatial.BuiltUpAreaSqKm += builtAreaSqKm;
            spatial.OvercrowdingRatio = (float)spatial.PopulationHoused / Math.Max(1, spatial.TotalHousingUnits);
        }

        public void RecalculateUrbanCoverage(uint settlementId)
        {
            if (!_spatialRecords.TryGetValue(settlementId, out var spatial))
                return;

            int pop = (spatial.PopulationHoused + spatial.InformalSettlementPopulation);
            if (pop <= 0) pop = 1000;

            int waterCap = 0;
            int sanCap = 0;

            for (int i = 0; i < _urbanUtilities.Count; i++)
            {
                var u = _urbanUtilities[i];
                if (u.SettlementId == settlementId && u.IsOperational)
                {
                    if (u.Type == UrbanInfrastructureType.AqueductWaterSupply)
                        waterCap += u.CapacityServicePopulation;
                    else if (u.Type == UrbanInfrastructureType.SewageDrainage)
                        sanCap += u.CapacityServicePopulation;
                }
            }

            spatial.CleanWaterCoverageRatio = Math.Clamp((float)waterCap / pop, 0.10f, 1.0f);
            spatial.SanitationCoverageRatio = Math.Clamp((float)sanCap / pop, 0.10f, 1.0f);

            float waterDeficit = Math.Max(0f, 0.60f - spatial.CleanWaterCoverageRatio);
            float sanDeficit = Math.Max(0f, 0.60f - spatial.SanitationCoverageRatio);
            spatial.UrbanDiseasePenalty = (waterDeficit * 0.35f) + (sanDeficit * 0.45f);
        }
    }
}
