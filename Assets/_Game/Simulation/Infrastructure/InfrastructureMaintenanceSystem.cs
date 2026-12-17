#nullable enable
using System;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class InfrastructureMaintenanceSystem
    {
        private readonly SimulationWorld _world;

        public InfrastructureMaintenanceSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll() { }

        public void ProcessMonthlyMaintenance(uint polityId, float allocatedBudgetDeben)
        {
            var routes = _world.Infrastructure?.Routes?.Routes;
            if (routes == null || routes.Count == 0) return;

            float remainingBudget = allocatedBudgetDeben;
            float totalRequiredBudget = 0f;

            for (int i = 0; i < routes.Count; i++)
            {
                var r = routes[i];
                float routeCost = r.LengthKm * (0.05f + (int)r.RoadClass * 0.05f);
                totalRequiredBudget += routeCost;
            }

            float fundingRatio = totalRequiredBudget > 0 ? Math.Clamp(remainingBudget / totalRequiredBudget, 0f, 1.0f) : 1.0f;

            for (int i = 0; i < routes.Count; i++)
            {
                var r = routes[i];
                if (fundingRatio >= 0.80f)
                {
                    // Well-maintained
                    r.PhysicalCondition = Math.Min(1.0f, r.PhysicalCondition + 0.05f);
                    r.DeferredMaintenanceScore = Math.Max(0f, r.DeferredMaintenanceScore - 0.05f);
                }
                else
                {
                    // Under-maintained or neglected
                    float decay = (1.0f - fundingRatio) * 0.04f;
                    r.PhysicalCondition = Math.Max(0.05f, r.PhysicalCondition - decay);
                    r.DeferredMaintenanceScore += decay;
                }

                // Effective speed is throttled by poor condition
                r.EffectiveSpeedKmh = r.BaseSpeedKmh * Math.Max(0.25f, r.PhysicalCondition);
            }
        }
    }
}
