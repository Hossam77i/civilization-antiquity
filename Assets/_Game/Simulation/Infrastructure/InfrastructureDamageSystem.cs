#nullable enable
using System;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class InfrastructureDamageSystem
    {
        private readonly SimulationWorld _world;

        public InfrastructureDamageSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll() { }

        public void ApplyDisasterDamage(uint routeId, InfrastructureDamageType damageType, float severity)
        {
            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            if (route == null) return;

            float damageAmount = Math.Clamp(severity, 0.10f, 1.0f);
            route.PhysicalCondition = Math.Max(0.0f, route.PhysicalCondition - damageAmount);

            if (route.PhysicalCondition <= 0.15f)
            {
                route.IsOperational = false;
            }

            // Check if there is an associated bridge
            var bridge = _world.Infrastructure?.BridgesAndTunnels?.FindBridgeByRoute(routeId);
            if (bridge != null)
            {
                bridge.PhysicalCondition = Math.Max(0.0f, bridge.PhysicalCondition - damageAmount);
                if (bridge.PhysicalCondition <= 0.10f)
                {
                    bridge.IsCollapsed = true;
                    route.IsOperational = false;
                }
            }
        }

        public void ConductEmergencyRepairs(uint routeId, float repairBudgetDeben, float laborManDays)
        {
            var route = _world.Infrastructure?.Routes?.GetRoute(routeId);
            if (route == null) return;

            float repairPower = (repairBudgetDeben * 0.005f) + (laborManDays * 0.001f);
            route.PhysicalCondition = Math.Min(1.0f, route.PhysicalCondition + repairPower);

            if (route.PhysicalCondition > 0.35f)
            {
                route.IsOperational = true;
            }

            var bridge = _world.Infrastructure?.BridgesAndTunnels?.FindBridgeByRoute(routeId);
            if (bridge != null)
            {
                _world.Infrastructure?.BridgesAndTunnels?.RepairBridge(bridge, repairPower);
            }
        }
    }
}
