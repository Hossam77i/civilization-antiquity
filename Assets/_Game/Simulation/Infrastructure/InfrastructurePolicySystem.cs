#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class InfrastructurePolicySystem
    {
        private readonly SimulationWorld _world;
        private RailwayGauge _nationalStandardGauge = RailwayGauge.Standard_1435mm;
        private readonly HashSet<uint> _postalRoutes = new(16);
        private readonly HashSet<uint> _militaryRoads = new(16);

        public RailwayGauge NationalStandardGauge => _nationalStandardGauge;
        public IReadOnlyCollection<uint> PostalRoutes => _postalRoutes;
        public IReadOnlyCollection<uint> MilitaryRoads => _militaryRoads;

        public InfrastructurePolicySystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _nationalStandardGauge = RailwayGauge.Standard_1435mm;
            _postalRoutes.Clear();
            _militaryRoads.Clear();
        }

        public void SetNationalStandardGauge(RailwayGauge gauge)
        {
            _nationalStandardGauge = gauge;
        }

        public void DesignatePostalRoute(uint routeId)
        {
            _postalRoutes.Add(routeId);
            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            if (route != null)
            {
                // Courier relay stations speed up dispatch
                route.EffectiveSpeedKmh = Math.Max(route.EffectiveSpeedKmh, 20.0f);
            }
        }

        public void DesignateMilitaryRoad(uint routeId)
        {
            _militaryRoads.Add(routeId);
            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            if (route != null)
            {
                // Paved stone foundation and drainage ditches for heavy baggage trains
                route.DailyCapacityTons *= 1.5f;
            }
        }

        public bool IsPostalRoute(uint routeId) => _postalRoutes.Contains(routeId);
        public bool IsMilitaryRoad(uint routeId) => _militaryRoads.Contains(routeId);

        // Counterfactual Analysis Queries
        public float ProjectTravelTimeIncreaseIfBridgeCollapsed(uint bridgeId)
        {
            var bridge = _world.Infrastructure?.BridgesAndTunnels?.GetBridge(bridgeId);
            if (bridge == null) return 0f;

            var route = _world.Infrastructure?.Routes?.GetRoute(bridge.RouteId);
            if (route == null) return 0f;

            // If severed, detours through mountain/river terrain typically take 2.5x to 4.0x longer
            return (route.LengthKm * 2.5f) / Math.Max(1.0f, route.EffectiveSpeedKmh);
        }

        public float ProjectTenYearConditionUnderMaintenanceCut(uint routeId, float budgetCutFraction)
        {
            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            if (route == null) return 0f;

            float annualDecay = (0.02f + (int)route.RoadClass * 0.01f) * (1.0f + budgetCutFraction * 2.0f);
            float projectedCondition = Math.Max(0.05f, route.PhysicalCondition - (annualDecay * 10.0f));
            return projectedCondition;
        }
    }
}
