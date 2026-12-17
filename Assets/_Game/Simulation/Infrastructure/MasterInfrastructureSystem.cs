#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Infrastructure
{
    public sealed class MasterInfrastructureSystem
    {
        private readonly SimulationWorld _world;

        public TerrainTraversalSystem TerrainTraversal { get; }
        public RouteNetworkSystem Routes { get; }
        public RoadSystem Roads { get; }
        public BridgeAndTunnelSystem BridgesAndTunnels { get; }
        public CanalAndWaterwaySystem Waterways { get; }
        public PortAndHarborSystem Ports { get; }
        public RailwaySystem Railways { get; }
        public TransportVehicleSystem Vehicles { get; }
        public FreightTransportSystem Freight { get; }
        public PassengerTransportSystem Passengers { get; }
        public InfrastructureConstructionSystem Construction { get; }
        public InfrastructureMaintenanceSystem Maintenance { get; }
        public InfrastructureDamageSystem Damage { get; }
        public InfrastructureCapacitySystem Capacity { get; }
        public AccessibilitySystem Accessibility { get; }
        public UrbanGrowthSystem UrbanGrowth { get; }
        public SettlementExpansionSystem Expansion { get; }
        public RegionalDevelopmentSystem Regional { get; }
        public InfrastructureFinanceSystem Finance { get; }
        public InfrastructurePolicySystem Policy { get; }

        private bool _hasActiveDailyOperations;
        private bool _hasActiveWeeklyTraffic;
        private bool _hasActiveMonthlyMaintenance;
        private bool _hasActiveAnnualDevelopment;

        public MasterInfrastructureSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));

            TerrainTraversal = new TerrainTraversalSystem(world);
            Routes = new RouteNetworkSystem(world);
            Roads = new RoadSystem(world);
            BridgesAndTunnels = new BridgeAndTunnelSystem(world);
            Waterways = new CanalAndWaterwaySystem(world);
            Ports = new PortAndHarborSystem(world);
            Railways = new RailwaySystem(world);
            Vehicles = new TransportVehicleSystem(world);
            Freight = new FreightTransportSystem(world);
            Passengers = new PassengerTransportSystem(world);
            Construction = new InfrastructureConstructionSystem(world);
            Maintenance = new InfrastructureMaintenanceSystem(world);
            Damage = new InfrastructureDamageSystem(world);
            Capacity = new InfrastructureCapacitySystem(world);
            Accessibility = new AccessibilitySystem(world);
            UrbanGrowth = new UrbanGrowthSystem(world);
            Expansion = new SettlementExpansionSystem(world);
            Regional = new RegionalDevelopmentSystem(world);
            Finance = new InfrastructureFinanceSystem(world);
            Policy = new InfrastructurePolicySystem(world);
        }

        public void ClearAll()
        {
            TerrainTraversal.ClearAll();
            Routes.ClearAll();
            Roads.ClearAll();
            BridgesAndTunnels.ClearAll();
            Waterways.ClearAll();
            Ports.ClearAll();
            Railways.ClearAll();
            Vehicles.ClearAll();
            Freight.ClearAll();
            Passengers.ClearAll();
            Construction.ClearAll();
            Maintenance.ClearAll();
            Damage.ClearAll();
            Capacity.ClearAll();
            Accessibility.ClearAll();
            UrbanGrowth.ClearAll();
            Expansion.ClearAll();
            Regional.ClearAll();
            Finance.ClearAll();
            Policy.ClearAll();

            _hasActiveDailyOperations = false;
            _hasActiveWeeklyTraffic = false;
            _hasActiveMonthlyMaintenance = false;
            _hasActiveAnnualDevelopment = false;
        }

        public void MarkActiveDaily() => _hasActiveDailyOperations = true;
        public void MarkActiveWeekly() => _hasActiveWeeklyTraffic = true;
        public void MarkActiveMonthly() => _hasActiveMonthlyMaintenance = true;
        public void MarkActiveAnnual() => _hasActiveAnnualDevelopment = true;

        public void StepDay()
        {
            if (!_hasActiveDailyOperations)
                return;

            var routes = Routes.Routes;
            for (int i = 0; i < routes.Count; i++)
            {
                var r = routes[i];
                if (r.CurrentDailyLoadTons > 0f)
                {
                    Roads.StepRoadWear(r, r.CurrentDailyLoadTons);
                }
            }
        }

        public void StepWeekly()
        {
            if (!_hasActiveWeeklyTraffic)
                return;

            var routes = Routes.Routes;
            for (int i = 0; i < routes.Count; i++)
            {
                var r = routes[i];
                Capacity.RecalculateRouteCongestion(r);
            }

            var bridges = BridgesAndTunnels.Bridges;
            bool isFloodSeason = _world.Clock.CurrentDate.CurrentNileSeason == NileSeason.Akhet;
            for (int i = 0; i < bridges.Count; i++)
            {
                var b = bridges[i];
                var r = Routes.GetRoute(b.RouteId);
                float load = r?.CurrentDailyLoadTons ?? 0f;
                BridgesAndTunnels.SimulateBridgeStress(b, load, isFloodSeason);
            }

            var waterways = Waterways.Waterways;
            for (int i = 0; i < waterways.Count; i++)
            {
                Waterways.StepSeasonalWaterwayConditions(waterways[i], _world.Clock.CurrentDate.CurrentNileSeason);
            }
        }

        public void StepMonthly()
        {
            if (!_hasActiveMonthlyMaintenance)
                return;

            foreach (var polity in _world.Polities)
            {
                var fin = Finance.GetOrCreateFinanceRecord(polity.KingdomId);
                Maintenance.ProcessMonthlyMaintenance(polity.KingdomId, fin.AnnualMaintenanceBudgetDeben / 12.0f);
            }

            var ports = Ports.Ports;
            for (int i = 0; i < ports.Count; i++)
            {
                var p = ports[i];
                Ports.ProcessMonthlyPortThroughput(p, p.CurrentMonthlyLoadTons);
            }

            Accessibility.InvalidateCache();
        }

        public void StepAnnual()
        {
            if (!_hasActiveAnnualDevelopment)
                return;

            foreach (var polity in _world.Polities)
            {
                Finance.ServiceDebt(polity.KingdomId);
            }
        }
    }
}
