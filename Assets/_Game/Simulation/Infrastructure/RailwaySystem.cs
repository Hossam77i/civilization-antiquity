#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class RailwaySystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, RailwayLineRecord> _railways = new(32);
        private readonly List<RailwayLineRecord> _railwaysList = new(32);
        private uint _nextRailwayId = 1;

        public IReadOnlyList<RailwayLineRecord> Railways => _railwaysList;

        public RailwaySystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _railways.Clear();
            _railwaysList.Clear();
            _nextRailwayId = 1;
        }

        public RailwayLineRecord LayRailwayLine(
            uint routeId,
            string name,
            RailwayGauge gauge,
            float maxGradientPercent,
            float trackWeightCapacityTons)
        {
            var rail = new RailwayLineRecord
            {
                RailwayId = _nextRailwayId++,
                RouteId = routeId,
                Name = string.IsNullOrWhiteSpace(name) ? $"Railway Line {routeId}" : name,
                Gauge = gauge,
                MaxGradientPercent = maxGradientPercent,
                TrackWeightCapacityTons = Math.Max(20.0f, trackWeightCapacityTons),
                SignalingLevel = 1.0f,
                MaintenanceDepotCount = 1,
                PhysicalCondition = 1.0f,
                IsElectrified = false
            };

            _railways[rail.RailwayId] = rail;
            _railwaysList.Add(rail);

            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            if (route != null)
            {
                route.RouteType = RouteType.RailwayLine;
                route.BaseSpeedKmh = 45.0f;
                route.EffectiveSpeedKmh = 45.0f;
                route.DailyCapacityTons = 5000.0f;
                route.OperatingCostPerTonKm = 0.004f; // Extremely low bulk transport cost
                _world.Infrastructure?.Routes?.EvaluateChokepoint(route);
            }

            return rail;
        }

        public void RegisterExistingRailway(RailwayLineRecord rail)
        {
            if (rail == null) return;
            if (rail.RailwayId >= _nextRailwayId)
                _nextRailwayId = rail.RailwayId + 1;

            _railways[rail.RailwayId] = rail;
            _railwaysList.Add(rail);
        }

        public RailwayLineRecord? GetRailway(uint railId)
        {
            _railways.TryGetValue(railId, out var r);
            return r;
        }

        public RailwayLineRecord? FindByRouteId(uint routeId)
        {
            for (int i = 0; i < _railwaysList.Count; i++)
            {
                if (_railwaysList[i].RouteId == routeId)
                    return _railwaysList[i];
            }
            return null;
        }

        public bool AreGaugesCompatible(RailwayGauge gaugeA, RailwayGauge gaugeB)
        {
            return gaugeA == gaugeB;
        }

        public float CalculateBreakOfGaugePenalty(RailwayGauge gaugeA, RailwayGauge gaugeB)
        {
            if (gaugeA == gaugeB) return 0.0f;
            return 0.40f; // 40% cost increase due to transshipment labor & delay
        }
    }
}
