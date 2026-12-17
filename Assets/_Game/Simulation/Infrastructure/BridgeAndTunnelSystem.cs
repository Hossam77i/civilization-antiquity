#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class BridgeAndTunnelSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, BridgeRecord> _bridges = new(32);
        private readonly List<BridgeRecord> _bridgesList = new(32);
        private readonly Dictionary<uint, TunnelRecord> _tunnels = new(16);
        private readonly List<TunnelRecord> _tunnelsList = new(16);
        private uint _nextBridgeId = 1;
        private uint _nextTunnelId = 1;

        public IReadOnlyList<BridgeRecord> Bridges => _bridgesList;
        public IReadOnlyList<TunnelRecord> Tunnels => _tunnelsList;

        public BridgeAndTunnelSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _bridges.Clear();
            _bridgesList.Clear();
            _tunnels.Clear();
            _tunnelsList.Clear();
            _nextBridgeId = 1;
            _nextTunnelId = 1;
        }

        public BridgeRecord ConstructBridge(
            uint routeId,
            string name,
            BridgeType type,
            float spanMeters,
            float floodRiskFactor)
        {
            float weightCapacity = type switch
            {
                BridgeType.TimberTrestle => 6.0f,
                BridgeType.MasonryStoneArch => 35.0f,
                BridgeType.IronTruss => 120.0f,
                BridgeType.SteelSuspension => 600.0f,
                BridgeType.ReinforcedConcrete => 1000.0f,
                _ => 2.0f
            };

            var bridge = new BridgeRecord
            {
                BridgeId = _nextBridgeId++,
                RouteId = routeId,
                Name = string.IsNullOrWhiteSpace(name) ? $"Bridge on Route {routeId}" : name,
                Type = type,
                SpanLengthMeters = Math.Max(5.0f, spanMeters),
                WeightCapacityTons = weightCapacity,
                PhysicalCondition = 1.0f,
                FloodRiskFactor = Math.Clamp(floodRiskFactor, 0.0f, 1.0f),
                IsNavigableUnderneath = type != BridgeType.TimberTrestle,
                IsCollapsed = false,
                ConstructionYear = _world.Clock.CurrentDate.Year
            };

            _bridges[bridge.BridgeId] = bridge;
            _bridgesList.Add(bridge);

            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            if (route != null)
            {
                route.BridgeType = type;
                _world.Infrastructure?.Routes?.EvaluateChokepoint(route);
            }

            return bridge;
        }

        public void RegisterExistingBridge(BridgeRecord bridge)
        {
            if (bridge == null) return;
            if (bridge.BridgeId >= _nextBridgeId)
                _nextBridgeId = bridge.BridgeId + 1;

            _bridges[bridge.BridgeId] = bridge;
            _bridgesList.Add(bridge);
        }

        public TunnelRecord ConstructTunnel(
            uint routeId,
            string name,
            TunnelType type,
            float lengthMeters,
            float maxClearanceMeters)
        {
            var tunnel = new TunnelRecord
            {
                TunnelId = _nextTunnelId++,
                RouteId = routeId,
                Name = string.IsNullOrWhiteSpace(name) ? $"Tunnel on Route {routeId}" : name,
                Type = type,
                LengthMeters = Math.Max(10.0f, lengthMeters),
                MaxClearanceMeters = Math.Max(2.0f, maxClearanceMeters),
                PhysicalCondition = 1.0f,
                IsBlocked = false,
                ConstructionYear = _world.Clock.CurrentDate.Year
            };

            _tunnels[tunnel.TunnelId] = tunnel;
            _tunnelsList.Add(tunnel);

            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            if (route != null)
            {
                route.TunnelType = type;
                _world.Infrastructure?.Routes?.EvaluateChokepoint(route);
            }

            return tunnel;
        }

        public void RegisterExistingTunnel(TunnelRecord tunnel)
        {
            if (tunnel == null) return;
            if (tunnel.TunnelId >= _nextTunnelId)
                _nextTunnelId = tunnel.TunnelId + 1;

            _tunnels[tunnel.TunnelId] = tunnel;
            _tunnelsList.Add(tunnel);
        }

        public BridgeRecord? GetBridge(uint bridgeId)
        {
            _bridges.TryGetValue(bridgeId, out var b);
            return b;
        }

        public BridgeRecord? FindBridgeByRoute(uint routeId)
        {
            for (int i = 0; i < _bridgesList.Count; i++)
            {
                if (_bridgesList[i].RouteId == routeId)
                    return _bridgesList[i];
            }
            return null;
        }

        public void SimulateBridgeStress(BridgeRecord bridge, float loadTons, bool isFloodSeason)
        {
            if (bridge.IsCollapsed) return;

            float loadStress = Math.Max(0f, loadTons - bridge.WeightCapacityTons) / Math.Max(1.0f, bridge.WeightCapacityTons);
            float environmentalWear = isFloodSeason ? (0.005f * bridge.FloodRiskFactor) : 0.0005f;

            if (loadStress > 0.50f && isFloodSeason && bridge.Type == BridgeType.TimberTrestle)
            {
                // Timber bridge prone to catastrophic washout during high floods under overload
                environmentalWear += 1.0f;
            }

            bridge.PhysicalCondition = Math.Max(0.0f, bridge.PhysicalCondition - environmentalWear);

            if (bridge.PhysicalCondition <= 0.05f)
            {
                bridge.IsCollapsed = true;
                var route = _world.Infrastructure?.Routes?.GetRoute(bridge.RouteId);
                if (route != null)
                {
                    route.IsOperational = false;
                }
            }
        }

        public void RepairBridge(BridgeRecord bridge, float repairAmount)
        {
            bridge.PhysicalCondition = Math.Clamp(bridge.PhysicalCondition + repairAmount, 0f, 1.0f);
            if (bridge.PhysicalCondition > 0.40f && bridge.IsCollapsed)
            {
                bridge.IsCollapsed = false;
                var route = _world.Infrastructure?.Routes?.GetRoute(bridge.RouteId);
                if (route != null)
                {
                    route.IsOperational = true;
                }
            }
        }
    }
}
