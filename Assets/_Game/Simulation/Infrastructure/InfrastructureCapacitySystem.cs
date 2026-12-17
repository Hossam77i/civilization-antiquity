#nullable enable
using System;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class InfrastructureCapacitySystem
    {
        private readonly SimulationWorld _world;

        public InfrastructureCapacitySystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll() { }

        public void RecalculateRouteCongestion(RouteSegmentRecord route)
        {
            if (route == null) return;

            float loadRatio = route.CurrentDailyLoadTons / Math.Max(1.0f, route.DailyCapacityTons);

            if (loadRatio > 1.0f)
            {
                // Quadratic congestion penalty
                float excess = loadRatio - 1.0f;
                route.CongestionFactor = Math.Min(4.0f, excess * excess);
            }
            else
            {
                route.CongestionFactor = 0.0f;
            }

            // Effective speed drops with congestion and physical condition
            float conditionFactor = Math.Max(0.20f, route.PhysicalCondition);
            float speed = (route.BaseSpeedKmh * conditionFactor) / (1.0f + route.CongestionFactor);
            route.EffectiveSpeedKmh = Math.Max(0.5f, speed);
        }

        public float GetCongestionDelayMultiplier(RouteSegmentRecord route)
        {
            if (route == null) return 1.0f;
            return 1.0f + route.CongestionFactor;
        }
    }
}
