#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class RouteNetworkSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, RouteSegmentRecord> _routes = new(64);
        private readonly List<RouteSegmentRecord> _routesList = new(64);
        private readonly Dictionary<uint, List<uint>> _adjacencyList = new(32);
        private uint _nextRouteId = 1;

        public IReadOnlyList<RouteSegmentRecord> Routes => _routesList;

        public RouteNetworkSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _routes.Clear();
            _routesList.Clear();
            _adjacencyList.Clear();
            _nextRouteId = 1;
        }

        public RouteSegmentRecord CreateRoute(
            uint originSettlementId,
            uint destinationSettlementId,
            string name,
            RouteType routeType,
            RoadClass roadClass,
            TerrainType terrain,
            float lengthKm,
            float slopePercent,
            float dailyCapacityTons,
            float baseSpeedKmh,
            float operatingCostPerTonKm)
        {
            var route = new RouteSegmentRecord
            {
                RouteId = _nextRouteId++,
                OriginSettlementId = originSettlementId,
                DestinationSettlementId = destinationSettlementId,
                Name = string.IsNullOrWhiteSpace(name) ? $"Corridor {originSettlementId}-{destinationSettlementId}" : name,
                RouteType = routeType,
                RoadClass = roadClass,
                Terrain = terrain,
                LengthKm = Math.Max(1.0f, lengthKm),
                SlopePercent = slopePercent,
                BaseSpeedKmh = Math.Max(1.0f, baseSpeedKmh),
                EffectiveSpeedKmh = Math.Max(1.0f, baseSpeedKmh),
                DailyCapacityTons = Math.Max(10.0f, dailyCapacityTons),
                OperatingCostPerTonKm = Math.Max(0.001f, operatingCostPerTonKm),
                PhysicalCondition = 1.0f,
                IsOperational = true,
                ConstructionYear = _world.Clock.CurrentDate.Year,
                LastMaintainedYear = _world.Clock.CurrentDate.Year
            };

            _routes[route.RouteId] = route;
            _routesList.Add(route);

            AddAdjacency(originSettlementId, route.RouteId);
            AddAdjacency(destinationSettlementId, route.RouteId);

            EvaluateChokepoint(route);
            return route;
        }

        public void RegisterExistingRoute(RouteSegmentRecord route)
        {
            if (route == null) return;
            if (route.RouteId >= _nextRouteId)
                _nextRouteId = route.RouteId + 1;

            _routes[route.RouteId] = route;
            _routesList.Add(route);

            AddAdjacency(route.OriginSettlementId, route.RouteId);
            AddAdjacency(route.DestinationSettlementId, route.RouteId);
        }

        private void AddAdjacency(uint settlementId, uint routeId)
        {
            if (!_adjacencyList.TryGetValue(settlementId, out var list))
            {
                list = new List<uint>(8);
                _adjacencyList[settlementId] = list;
            }
            if (!list.Contains(routeId))
                list.Add(routeId);
        }

        public RouteSegmentRecord? GetRoute(uint routeId)
        {
            _routes.TryGetValue(routeId, out var route);
            return route;
        }

        public RouteSegmentRecord? FindDirectRoute(uint originId, uint destId)
        {
            if (!_adjacencyList.TryGetValue(originId, out var routes))
                return null;

            for (int i = 0; i < routes.Count; i++)
            {
                var r = _routes[routes[i]];
                if ((r.OriginSettlementId == originId && r.DestinationSettlementId == destId) ||
                    (r.OriginSettlementId == destId && r.DestinationSettlementId == originId))
                {
                    return r;
                }
            }
            return null;
        }

        public IReadOnlyList<uint> GetConnectedRoutes(uint settlementId)
        {
            if (_adjacencyList.TryGetValue(settlementId, out var routes))
                return routes;
            return Array.Empty<uint>();
        }

        public void EvaluateChokepoint(RouteSegmentRecord route)
        {
            // Bridge, mountain pass cut, tunnel, or single connector
            if (route.BridgeType != BridgeType.None)
            {
                route.IsChokepoint = true;
                route.ChokepointType = ChokepointType.RiverBridge;
            }
            else if (route.Terrain == TerrainType.Mountains && route.SlopePercent > 8.0f)
            {
                route.IsChokepoint = true;
                route.ChokepointType = ChokepointType.MountainPass;
            }
            else if (route.RouteType == RouteType.ArtificialCanal)
            {
                route.IsChokepoint = true;
                route.ChokepointType = ChokepointType.CanalStrait;
            }
            else if (route.TunnelType != TunnelType.None)
            {
                route.IsChokepoint = true;
                route.ChokepointType = ChokepointType.MountainPass;
            }
            else
            {
                route.IsChokepoint = false;
                route.ChokepointType = ChokepointType.None;
            }
        }

        public float CalculateTravelDays(uint routeId, float vehicleSpeedKmh)
        {
            var route = GetRoute(routeId);
            if (route == null || !route.IsOperational) return float.PositiveInfinity;

            float speed = Math.Min(route.EffectiveSpeedKmh, vehicleSpeedKmh);
            float travelHours = route.LengthKm / Math.Max(0.5f, speed);
            return travelHours / 12.0f; // 12 travel hours per marching day
        }
    }
}
