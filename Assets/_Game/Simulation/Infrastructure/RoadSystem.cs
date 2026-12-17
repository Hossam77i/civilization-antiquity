#nullable enable
using System;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class RoadSystem
    {
        private readonly SimulationWorld _world;

        public RoadSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll() { }

        public bool CanUpgradeRoad(RoadClass current, RoadClass target)
        {
            return target > current;
        }

        public void UpgradeRoadClass(RouteSegmentRecord route, RoadClass newClass)
        {
            if (route == null) return;
            if (newClass <= route.RoadClass) return;

            route.RoadClass = newClass;
            switch (newClass)
            {
                case RoadClass.PrimitiveTrail:
                    route.BaseSpeedKmh = 4.0f;
                    route.DailyCapacityTons = 20.0f;
                    route.OperatingCostPerTonKm = 0.08f;
                    break;
                case RoadClass.PackedEarthTrack:
                    route.BaseSpeedKmh = 6.0f;
                    route.DailyCapacityTons = 60.0f;
                    route.OperatingCostPerTonKm = 0.05f;
                    break;
                case RoadClass.GravelRoad:
                    route.BaseSpeedKmh = 10.0f;
                    route.DailyCapacityTons = 150.0f;
                    route.OperatingCostPerTonKm = 0.035f;
                    break;
                case RoadClass.RomanPavedRoad:
                    route.BaseSpeedKmh = 15.0f;
                    route.DailyCapacityTons = 400.0f;
                    route.OperatingCostPerTonKm = 0.020f;
                    break;
                case RoadClass.MacadamTurnpike:
                    route.BaseSpeedKmh = 22.0f;
                    route.DailyCapacityTons = 1000.0f;
                    route.OperatingCostPerTonKm = 0.012f;
                    break;
                case RoadClass.ModernAsphaltRoad:
                    route.BaseSpeedKmh = 60.0f;
                    route.DailyCapacityTons = 4000.0f;
                    route.OperatingCostPerTonKm = 0.005f;
                    break;
                case RoadClass.MultiLaneHighway:
                    route.BaseSpeedKmh = 100.0f;
                    route.DailyCapacityTons = 15000.0f;
                    route.OperatingCostPerTonKm = 0.002f;
                    break;
            }

            route.EffectiveSpeedKmh = route.BaseSpeedKmh;
            route.PhysicalCondition = 1.0f;
            route.LastMaintainedYear = _world.Clock.CurrentDate.Year;
        }

        public void StepRoadWear(RouteSegmentRecord route, float dailyTrafficTons)
        {
            if (route == null) return;

            // Wear rate is proportional to traffic load relative to capacity
            float loadRatio = dailyTrafficTons / Math.Max(1.0f, route.DailyCapacityTons);
            float baseWear = route.RoadClass switch
            {
                RoadClass.PrimitiveTrail => 0.0008f,
                RoadClass.PackedEarthTrack => 0.0006f,
                RoadClass.GravelRoad => 0.0004f,
                RoadClass.RomanPavedRoad => 0.0001f, // Extremely durable stone slabs
                RoadClass.MacadamTurnpike => 0.0002f,
                RoadClass.ModernAsphaltRoad => 0.00015f,
                RoadClass.MultiLaneHighway => 0.0001f,
                _ => 0.0005f
            };

            float dailyDegradation = baseWear * (1.0f + loadRatio * 2.0f);
            route.PhysicalCondition = Math.Max(0.05f, route.PhysicalCondition - dailyDegradation);

            if (route.PhysicalCondition < 0.40f)
            {
                route.DeferredMaintenanceScore += (0.40f - route.PhysicalCondition) * 0.10f;
            }
        }
    }
}
