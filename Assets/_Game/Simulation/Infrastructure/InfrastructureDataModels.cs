#nullable enable
using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.Simulation.Infrastructure
{
    public sealed class RouteSegmentRecord
    {
        public uint RouteId { get; set; }
        public uint OriginSettlementId { get; set; }
        public uint DestinationSettlementId { get; set; }
        public string Name { get; set; } = string.Empty;

        public RouteType RouteType { get; set; }
        public RoadClass RoadClass { get; set; }
        public TerrainType Terrain { get; set; }

        public float LengthKm { get; set; }
        public float SlopePercent { get; set; }
        public float ElevationChangeMeters { get; set; }

        public float BaseSpeedKmh { get; set; }
        public float EffectiveSpeedKmh { get; set; }

        public float DailyCapacityTons { get; set; }
        public float CurrentDailyLoadTons { get; set; }
        public float CongestionFactor { get; set; }

        public float PhysicalCondition { get; set; } = 1.0f; // 0.0 (ruined) to 1.0 (pristine)
        public float DeferredMaintenanceScore { get; set; }
        public float OperatingCostPerTonKm { get; set; }
        public float TollRatePerTon { get; set; }

        public BridgeType BridgeType { get; set; }
        public TunnelType TunnelType { get; set; }
        public bool IsChokepoint { get; set; }
        public ChokepointType ChokepointType { get; set; }

        public bool IsOperational { get; set; } = true;
        public int ConstructionYear { get; set; }
        public int LastMaintainedYear { get; set; }
        public uint AssignedCorridorId { get; set; }
    }

    public sealed class BridgeRecord
    {
        public uint BridgeId { get; set; }
        public uint RouteId { get; set; }
        public string Name { get; set; } = string.Empty;
        public BridgeType Type { get; set; }

        public float SpanLengthMeters { get; set; }
        public float WeightCapacityTons { get; set; }
        public float PhysicalCondition { get; set; } = 1.0f;
        public float FloodRiskFactor { get; set; }
        public bool IsNavigableUnderneath { get; set; }
        public bool IsCollapsed { get; set; }
        public int ConstructionYear { get; set; }
    }

    public sealed class TunnelRecord
    {
        public uint TunnelId { get; set; }
        public uint RouteId { get; set; }
        public string Name { get; set; } = string.Empty;
        public TunnelType Type { get; set; }

        public float LengthMeters { get; set; }
        public float MaxClearanceMeters { get; set; }
        public float PhysicalCondition { get; set; } = 1.0f;
        public bool IsBlocked { get; set; }
        public int ConstructionYear { get; set; }
    }

    public sealed class WaterwayCorridorRecord
    {
        public uint WaterwayId { get; set; }
        public uint RouteId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsArtificialCanal { get; set; }

        public WaterwayNavigability Navigability { get; set; }
        public CanalLockType LockType { get; set; }
        public int LockCount { get; set; }

        public float CurrentFlowSpeedKmh { get; set; }
        public float MinWaterDepthMeters { get; set; }
        public float SedimentationLevel { get; set; }
        public bool IsFrozenOrDry { get; set; }
        public float SeasonalNavigabilityFactor { get; set; } = 1.0f;
    }

    public sealed class PortFacilityRecord
    {
        public uint PortId { get; set; }
        public uint SettlementId { get; set; }
        public string Name { get; set; } = string.Empty;
        public PortScale Scale { get; set; }

        public float QuayLengthMeters { get; set; }
        public float AnchorageAreaSqKm { get; set; }
        public float DraftDepthMeters { get; set; }

        public float MonthlyThroughputCapacityTons { get; set; }
        public float CurrentMonthlyLoadTons { get; set; }
        public float WarehouseCapacityTons { get; set; }
        public float WarehouseCurrentTons { get; set; }

        public float CraneMechanizationLevel { get; set; }
        public float CustomsThroughputTonsPerDay { get; set; }
        public float CongestionFactor { get; set; }
        public float PhysicalCondition { get; set; } = 1.0f;
        public float HarborDuesPerTon { get; set; }
    }

    public sealed class RailwayLineRecord
    {
        public uint RailwayId { get; set; }
        public uint RouteId { get; set; }
        public string Name { get; set; } = string.Empty;
        public RailwayGauge Gauge { get; set; }

        public bool IsElectrified { get; set; }
        public float MaxGradientPercent { get; set; }
        public float TrackWeightCapacityTons { get; set; }
        public float SignalingLevel { get; set; }
        public int MaintenanceDepotCount { get; set; }
        public float PhysicalCondition { get; set; } = 1.0f;
    }

    public sealed class TransportVehicleFleetRecord
    {
        public uint FleetId { get; set; }
        public uint OwnerPolityId { get; set; }
        public uint HomeSettlementId { get; set; }
        public VehicleCategory Category { get; set; }

        public int VehicleCount { get; set; }
        public float PayloadCapacityPerUnitTons { get; set; }
        public float CruisingSpeedKmh { get; set; }

        public string FuelOrFeedType { get; set; } = "Fodder";
        public float DailyFuelPerUnit { get; set; }
        public float MaintenanceCostPerUnit { get; set; }
        public float AverageCondition { get; set; } = 1.0f;

        public float TotalPayloadCapacityTons => VehicleCount * PayloadCapacityPerUnitTons;
    }

    public sealed class FreightShipmentRecord
    {
        public uint ShipmentId { get; set; }
        public uint OriginSettlementId { get; set; }
        public uint DestinationSettlementId { get; set; }
        public uint CurrentRouteId { get; set; }

        public CargoCommodity Commodity { get; set; }
        public float QuantityTons { get; set; }
        public VehicleCategory TransportMode { get; set; }

        public HistoricalDate DepartureDate { get; set; }
        public HistoricalDate EstimatedArrivalDate { get; set; }
        public float DeliveredQuantityTons { get; set; }
        public float SpoiledLostTons { get; set; }

        public float FreightCostDeben { get; set; }
        public bool IsDelivered { get; set; }
        public bool IsLootedOrDestroyed { get; set; }
    }

    public sealed class PassengerMovementRecord
    {
        public uint MovementId { get; set; }
        public uint OriginSettlementId { get; set; }
        public uint DestinationSettlementId { get; set; }
        public int PassengerCount { get; set; }
        public string Purpose { get; set; } = "Trade";

        public float TravelDays { get; set; }
        public float TransportCostPerPerson { get; set; }
        public bool IsCompleted { get; set; }
    }

    public sealed class InfrastructureProjectRecord
    {
        public uint ProjectId { get; set; }
        public uint PolityId { get; set; }
        public string Name { get; set; } = string.Empty;
        public uint TargetRouteId { get; set; }
        public uint TargetSettlementId { get; set; }

        public ProjectPhase Phase { get; set; } = ProjectPhase.Proposal;
        public float ProgressPercent { get; set; } // 0.0 to 1.0

        public float TotalEstimatedCostDeben { get; set; }
        public float ExpenditureSpentDeben { get; set; }
        public float RemainingBudgetDeben { get; set; }

        public float RequiredLaborManDays { get; set; }
        public float SuppliedLaborManDays { get; set; }

        public float StoneRequiredTons { get; set; }
        public float StoneInstalledTons { get; set; }
        public float TimberRequiredTons { get; set; }
        public float TimberInstalledTons { get; set; }
        public float IronSteelRequiredTons { get; set; }
        public float IronSteelInstalledTons { get; set; }

        public RoadClass TargetRoadClass { get; set; }
        public BridgeType TargetBridgeType { get; set; }
        public bool TargetIsCanal { get; set; }
        public PortScale TargetPortScale { get; set; }
        public RailwayGauge TargetRailwayGauge { get; set; }
        public float TargetLengthKm { get; set; }
    }

    public sealed class UrbanInfrastructureRecord
    {
        public uint InfrastructureId { get; set; }
        public uint SettlementId { get; set; }
        public UrbanInfrastructureType Type { get; set; }

        public int CapacityServicePopulation { get; set; }
        public int CurrentPopulationServed { get; set; }
        public float ConditionRating { get; set; } = 1.0f;
        public float MonthlyOperatingCostDeben { get; set; }
        public bool IsOperational { get; set; } = true;
    }

    public sealed class SettlementSpatialRecord
    {
        public uint SettlementId { get; set; }
        public float BuiltUpAreaSqKm { get; set; }
        public int TotalHousingUnits { get; set; }
        public int PopulationHoused { get; set; }
        public float OvercrowdingRatio { get; set; }
        public int InformalSettlementPopulation { get; set; }

        public float SanitationCoverageRatio { get; set; }
        public float CleanWaterCoverageRatio { get; set; }
        public float UrbanDiseasePenalty { get; set; }
    }

    public sealed class RegionalConnectivityRecord
    {
        public uint RegionId { get; set; }
        public float MarketAccessibilityScore { get; set; }
        public float AverageTravelTimeToCapitalDays { get; set; }
        public float FreightCostIndex { get; set; }
        public float NetworkResilienceScore { get; set; }
        public float ChokepointExposureScore { get; set; }
        public float TotalRouteKm { get; set; }
    }

    public sealed class InfrastructureFinanceRecord
    {
        public uint PolityId { get; set; }
        public float AnnualMaintenanceBudgetDeben { get; set; }
        public float AnnualMaintenanceSpentDeben { get; set; }
        public float TotalTollRevenueAnnualDeben { get; set; }
        public float ActiveInfrastructureDebtDeben { get; set; }
        public float AnnualDebtServiceDeben { get; set; }
        public int PrivateConcessionCount { get; set; }
        public float ConcessionRoyaltiesDeben { get; set; }
    }
}
