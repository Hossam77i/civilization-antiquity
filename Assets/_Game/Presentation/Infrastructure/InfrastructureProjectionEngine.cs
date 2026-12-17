#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.Infrastructure;
using Game.Simulation.World;

namespace Game.Presentation.Infrastructure
{
    public struct InfrastructureCapacityReadModel
    {
        public int TotalRoutesCount;
        public float TotalRouteLengthKm;
        public int TotalBridgesCount;
        public int TotalCanalsCount;
        public int TotalPortsCount;
        public int TotalRailwaysCount;
        public int TotalVehicleFleetsCount;
        public float TotalCargoInTransitTons;
        public float AverageNetworkCondition;
        public float AverageCongestionFactor;
        public int TotalActiveProjectsCount;
        public RailwayGauge NationalStandardGauge;
        public float TotalAnnualTollRevenueDeben;
    }

    public struct RouteProjectionModel
    {
        public uint RouteId;
        public uint OriginSettlementId;
        public uint DestinationSettlementId;
        public string Name;
        public RouteType RouteType;
        public RoadClass RoadClass;
        public TerrainType Terrain;
        public float LengthKm;
        public float EffectiveSpeedKmh;
        public float DailyCapacityTons;
        public float CurrentDailyLoadTons;
        public float CongestionFactor;
        public float PhysicalCondition;
        public bool IsChokepoint;
        public bool IsOperational;
    }

    public struct PortProjectionModel
    {
        public uint PortId;
        public uint SettlementId;
        public string Name;
        public PortScale Scale;
        public float MonthlyThroughputCapacityTons;
        public float CurrentMonthlyLoadTons;
        public float WarehouseCapacityTons;
        public float CongestionFactor;
        public float PhysicalCondition;
    }

    public struct UrbanInfrastructureProjectionModel
    {
        public uint SettlementId;
        public float BuiltUpAreaSqKm;
        public int TotalHousingUnits;
        public float OvercrowdingRatio;
        public float CleanWaterCoverageRatio;
        public float SanitationCoverageRatio;
        public float UrbanDiseasePenalty;
    }

    public struct InfrastructureProjectProjectionModel
    {
        public uint ProjectId;
        public uint PolityId;
        public string Name;
        public ProjectPhase Phase;
        public float ProgressPercent;
        public float RemainingBudgetDeben;
        public float TargetLengthKm;
    }

    public sealed class InfrastructureProjectionEngine
    {
        private readonly SimulationWorld _world;

        public InfrastructureProjectionEngine(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public InfrastructureCapacityReadModel ProjectCapacityModel(uint polityId)
        {
            var infra = _world.Infrastructure;
            if (infra == null) return default;

            var routes = infra.Routes.Routes;
            float totalKm = 0f;
            float condSum = 0f;
            float congSum = 0f;

            for (int i = 0; i < routes.Count; i++)
            {
                var r = routes[i];
                totalKm += r.LengthKm;
                condSum += r.PhysicalCondition;
                congSum += r.CongestionFactor;
            }

            int routeCount = routes.Count;
            var fin = infra.Finance.GetOrCreateFinanceRecord(polityId);

            return new InfrastructureCapacityReadModel
            {
                TotalRoutesCount = routeCount,
                TotalRouteLengthKm = totalKm,
                TotalBridgesCount = infra.BridgesAndTunnels.Bridges.Count,
                TotalCanalsCount = infra.Waterways.Waterways.Count,
                TotalPortsCount = infra.Ports.Ports.Count,
                TotalRailwaysCount = infra.Railways.Railways.Count,
                TotalVehicleFleetsCount = infra.Vehicles.Fleets.Count,
                TotalCargoInTransitTons = 0f,
                AverageNetworkCondition = routeCount > 0 ? (condSum / routeCount) : 1.0f,
                AverageCongestionFactor = routeCount > 0 ? (congSum / routeCount) : 0.0f,
                TotalActiveProjectsCount = infra.Construction.Projects.Count,
                NationalStandardGauge = infra.Policy.NationalStandardGauge,
                TotalAnnualTollRevenueDeben = fin.TotalTollRevenueAnnualDeben
            };
        }

        public void ProjectRoutes(List<RouteProjectionModel> buffer)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            buffer.Clear();

            var routes = _world.Infrastructure?.Routes?.Routes;
            if (routes == null) return;

            for (int i = 0; i < routes.Count; i++)
            {
                var r = routes[i];
                buffer.Add(new RouteProjectionModel
                {
                    RouteId = r.RouteId,
                    OriginSettlementId = r.OriginSettlementId,
                    DestinationSettlementId = r.DestinationSettlementId,
                    Name = r.Name,
                    RouteType = r.RouteType,
                    RoadClass = r.RoadClass,
                    Terrain = r.Terrain,
                    LengthKm = r.LengthKm,
                    EffectiveSpeedKmh = r.EffectiveSpeedKmh,
                    DailyCapacityTons = r.DailyCapacityTons,
                    CurrentDailyLoadTons = r.CurrentDailyLoadTons,
                    CongestionFactor = r.CongestionFactor,
                    PhysicalCondition = r.PhysicalCondition,
                    IsChokepoint = r.IsChokepoint,
                    IsOperational = r.IsOperational
                });
            }
        }
    }
}
