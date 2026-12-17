#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class AccessibilitySystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, float> _accessibilityScores = new(16);

        public AccessibilitySystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _accessibilityScores.Clear();
        }

        public float CalculateSettlementAccessibility(uint settlementId)
        {
            if (_accessibilityScores.TryGetValue(settlementId, out float cached))
                return cached;

            float score = ComputeAccessibility(settlementId);
            _accessibilityScores[settlementId] = score;
            return score;
        }

        public void InvalidateCache()
        {
            _accessibilityScores.Clear();
        }

        private float ComputeAccessibility(uint settlementId)
        {
            float totalGravity = 0f;
            var routes = _world.Infrastructure?.Routes?.GetConnectedRoutes(settlementId);
            if (routes == null || routes.Count == 0) return 0.10f;

            for (int i = 0; i < routes.Count; i++)
            {
                var r = _world.Infrastructure?.Routes?.GetRoute(routes[i]);
                if (r == null || !r.IsOperational) continue;

                uint neighborId = (r.OriginSettlementId == settlementId) ? r.DestinationSettlementId : r.OriginSettlementId;
                int neighborPop = _world.Society?.Demographics?.GetSettlementPopulation(neighborId) ?? 1000;

                float travelDays = _world.Infrastructure?.Routes?.CalculateTravelDays(r.RouteId, 15.0f) ?? 1.0f;
                float friction = Math.Max(0.5f, travelDays);

                totalGravity += (neighborPop / 1000.0f) / friction;
            }

            return Math.Clamp(totalGravity, 0.10f, 10.0f);
        }

        public int GetReachablePopulationWithinDays(uint originSettlementId, float maxTravelDays)
        {
            int reachablePop = 0;
            var connectedRoutes = _world.Infrastructure?.Routes?.GetConnectedRoutes(originSettlementId);
            if (connectedRoutes == null) return 0;

            for (int i = 0; i < connectedRoutes.Count; i++)
            {
                var r = _world.Infrastructure?.Routes?.GetRoute(connectedRoutes[i]);
                if (r == null || !r.IsOperational) continue;

                float days = _world.Infrastructure?.Routes?.CalculateTravelDays(r.RouteId, 15.0f) ?? 1.0f;
                if (days <= maxTravelDays)
                {
                    uint neighborId = (r.OriginSettlementId == originSettlementId) ? r.DestinationSettlementId : r.OriginSettlementId;
                    int pop = _world.Society?.Demographics?.GetSettlementPopulation(neighborId) ?? 1000;
                    reachablePop += pop;
                }
            }

            return reachablePop;
        }
    }
}
