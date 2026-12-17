#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Infrastructure
{
    public sealed class CanalAndWaterwaySystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, WaterwayCorridorRecord> _waterways = new(32);
        private readonly List<WaterwayCorridorRecord> _waterwaysList = new(32);
        private uint _nextWaterwayId = 1;

        public IReadOnlyList<WaterwayCorridorRecord> Waterways => _waterwaysList;

        public CanalAndWaterwaySystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _waterways.Clear();
            _waterwaysList.Clear();
            _nextWaterwayId = 1;
        }

        public WaterwayCorridorRecord CreateWaterway(
            uint routeId,
            string name,
            bool isCanal,
            WaterwayNavigability navigability,
            CanalLockType lockType,
            int lockCount,
            float minDepthMeters,
            float currentFlowSpeedKmh)
        {
            var waterway = new WaterwayCorridorRecord
            {
                WaterwayId = _nextWaterwayId++,
                RouteId = routeId,
                Name = string.IsNullOrWhiteSpace(name) ? $"Waterway {routeId}" : name,
                IsArtificialCanal = isCanal,
                Navigability = navigability,
                LockType = lockType,
                LockCount = lockCount,
                MinWaterDepthMeters = Math.Max(0.5f, minDepthMeters),
                CurrentFlowSpeedKmh = currentFlowSpeedKmh,
                SedimentationLevel = 0.0f,
                IsFrozenOrDry = false,
                SeasonalNavigabilityFactor = 1.0f
            };

            _waterways[waterway.WaterwayId] = waterway;
            _waterwaysList.Add(waterway);

            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            if (route != null)
            {
                route.RouteType = isCanal ? RouteType.ArtificialCanal : RouteType.WaterwayRiver;
                route.OperatingCostPerTonKm = 0.003f; // ~10x cheaper than overland cartage
                route.DailyCapacityTons = isCanal ? 800.0f : 2000.0f;
                route.BaseSpeedKmh = 8.0f;
                route.EffectiveSpeedKmh = 8.0f;
                _world.Infrastructure?.Routes?.EvaluateChokepoint(route);
            }

            return waterway;
        }

        public void RegisterExistingWaterway(WaterwayCorridorRecord waterway)
        {
            if (waterway == null) return;
            if (waterway.WaterwayId >= _nextWaterwayId)
                _nextWaterwayId = waterway.WaterwayId + 1;

            _waterways[waterway.WaterwayId] = waterway;
            _waterwaysList.Add(waterway);
        }

        public WaterwayCorridorRecord? GetWaterway(uint waterwayId)
        {
            _waterways.TryGetValue(waterwayId, out var w);
            return w;
        }

        public WaterwayCorridorRecord? FindByRouteId(uint routeId)
        {
            for (int i = 0; i < _waterwaysList.Count; i++)
            {
                if (_waterwaysList[i].RouteId == routeId)
                    return _waterwaysList[i];
            }
            return null;
        }

        public void StepSeasonalWaterwayConditions(WaterwayCorridorRecord waterway, NileSeason season)
        {
            if (waterway == null) return;

            switch (season)
            {
                case NileSeason.Akhet: // Flooding / Inundation
                    waterway.SeasonalNavigabilityFactor = 1.25f; // Deep water, heavy barge draft supported
                    waterway.SedimentationLevel = Math.Min(1.0f, waterway.SedimentationLevel + 0.02f);
                    break;
                case NileSeason.Peret: // Emergence / Moderate flow
                    waterway.SeasonalNavigabilityFactor = 1.0f;
                    break;
                case NileSeason.Shemu: // Low water / Harvest drought
                    waterway.SeasonalNavigabilityFactor = Math.Max(0.40f, 1.0f - (waterway.SedimentationLevel * 0.60f));
                    break;
            }

            var route = _world.Infrastructure?.Routes?.GetRoute(waterway.RouteId);
            if (route != null)
            {
                route.EffectiveSpeedKmh = route.BaseSpeedKmh * waterway.SeasonalNavigabilityFactor;
            }
        }

        public void DredgeWaterway(WaterwayCorridorRecord waterway, float dredgingEffort)
        {
            waterway.SedimentationLevel = Math.Max(0.0f, waterway.SedimentationLevel - dredgingEffort);
            waterway.SeasonalNavigabilityFactor = Math.Min(1.25f, waterway.SeasonalNavigabilityFactor + (dredgingEffort * 0.5f));
        }
    }
}
