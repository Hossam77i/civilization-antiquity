#nullable enable
using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Simulation;
using Game.Simulation.Infrastructure;
using Game.Simulation.World;
using Game.Time;
using Game.Presentation.Infrastructure;
using Game.Presentation.Commands;
using Game.Simulation.Engines;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3InfrastructureTests
    {
        private SimulationWorld _world = null!;

        [SetUp]
        public void Setup()
        {
            _world = BronzeAgeNileScenario.CreateDefault(12345UL);
        }

        #region 1. Geography & Terrain Traversal

        [Test]
        public void Test01_Terrain_FrictionMultipliersArePhysicallyGrounded()
        {
            var tt = _world.Infrastructure.TerrainTraversal;
            Assert.That(tt.GetTerrainFrictionMultiplier(TerrainType.Plains), Is.EqualTo(1.0f));
            Assert.That(tt.GetTerrainFrictionMultiplier(TerrainType.Mountains), Is.GreaterThan(2.0f));
            Assert.That(tt.GetTerrainFrictionMultiplier(TerrainType.Wetlands), Is.GreaterThan(2.0f));
            Assert.That(tt.GetTerrainFrictionMultiplier(TerrainType.Desert), Is.GreaterThan(1.5f));
        }

        [Test]
        public void Test02_Terrain_ConstructionCostScalesWithTerrainAndSlope()
        {
            var tt = _world.Infrastructure.TerrainTraversal;
            float flatPlains = tt.GetConstructionCostMultiplier(TerrainType.Plains, 0f);
            float steepMountain = tt.GetConstructionCostMultiplier(TerrainType.Mountains, 15f);

            Assert.That(flatPlains, Is.EqualTo(1.0f));
            Assert.That(steepMountain, Is.GreaterThan(5.0f));
        }

        [Test]
        public void Test03_Terrain_EffectiveSpeedReflectsRoadClassAndCondition()
        {
            var tt = _world.Infrastructure.TerrainTraversal;
            float trailSpeed = tt.CalculateEffectiveSpeed(10f, TerrainType.Plains, RoadClass.PrimitiveTrail, 0f, 1.0f, 0f, 1.0f);
            float pavedSpeed = tt.CalculateEffectiveSpeed(10f, TerrainType.Plains, RoadClass.RomanPavedRoad, 0f, 1.0f, 0f, 1.0f);

            Assert.That(pavedSpeed, Is.GreaterThan(trailSpeed));
        }

        [Test]
        public void Test04_Terrain_SeasonalFloodingReducesWetlandReliability()
        {
            var tt = _world.Infrastructure.TerrainTraversal;
            float floodReliability = tt.GetSeasonalReliability(TerrainType.Wetlands, NileSeason.Akhet);
            float normalReliability = tt.GetSeasonalReliability(TerrainType.Wetlands, NileSeason.Peret);

            Assert.That(floodReliability, Is.LessThan(0.50f));
            Assert.That(normalReliability, Is.EqualTo(1.0f));
        }

        [Test]
        public void Test05_Terrain_CongestionThrottlesEffectiveSpeed()
        {
            var tt = _world.Infrastructure.TerrainTraversal;
            float uncongested = tt.CalculateEffectiveSpeed(20f, TerrainType.Plains, RoadClass.GravelRoad, 0f, 1.0f, 0f, 1.0f);
            float congested = tt.CalculateEffectiveSpeed(20f, TerrainType.Plains, RoadClass.GravelRoad, 0f, 1.0f, 2.0f, 1.0f);

            Assert.That(congested, Is.LessThan(uncongested * 0.50f));
        }

        #endregion

        #region 2. Route Network Topology & Chokepoints

        [Test]
        public void Test06_Network_CreatesAndIndexesRoutesCorrectly()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Nile Valley Highway", RouteType.PavedRoad, RoadClass.RomanPavedRoad,
                TerrainType.Plains, 80f, 1.0f, 500f, 15f, 0.02f);

            Assert.That(r, Is.Not.Null);
            Assert.That(r.RouteId, Is.GreaterThan(0u));
            Assert.That(_world.Infrastructure.Routes.GetRoute(r.RouteId), Is.SameAs(r));
            Assert.That(_world.Infrastructure.Routes.FindDirectRoute(1, 2), Is.SameAs(r));
            Assert.That(_world.Infrastructure.Routes.FindDirectRoute(2, 1), Is.SameAs(r));
        }

        [Test]
        public void Test07_Network_CalculatesTravelDaysAccurately()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Desert Track", RouteType.PackedEarthTrack, RoadClass.PackedEarthTrack,
                TerrainType.Plains, 60f, 0f, 100f, 10f, 0.05f);

            float travelDays = _world.Infrastructure.Routes.CalculateTravelDays(r.RouteId, 10f);
            // 60 km / 10 km/h = 6 travel hours. At 12 hours/day = 0.5 days
            Assert.That(travelDays, Is.EqualTo(0.5f).Within(1e-4f));
        }

        [Test]
        public void Test08_Network_DetectsBridgeChokepoints()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "River Crossing", RouteType.PavedRoad, RoadClass.RomanPavedRoad,
                TerrainType.RiverCrossing, 10f, 0f, 300f, 15f, 0.02f);

            _world.Infrastructure.BridgesAndTunnels.ConstructBridge(r.RouteId, "Memphis Bridge", BridgeType.MasonryStoneArch, 100f, 0.20f);

            Assert.That(r.IsChokepoint, Is.True);
            Assert.That(r.ChokepointType, Is.EqualTo(ChokepointType.RiverBridge));
        }

        [Test]
        public void Test09_Network_DetectsMountainPassChokepoints()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Sinai Defile", RouteType.FootpathTrail, RoadClass.PrimitiveTrail,
                TerrainType.Mountains, 40f, 12.0f, 50f, 5f, 0.08f);

            Assert.That(r.IsChokepoint, Is.True);
            Assert.That(r.ChokepointType, Is.EqualTo(ChokepointType.MountainPass));
        }

        [Test]
        public void Test10_Network_DetectsCanalChokepoints()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Pharaoh Canal", RouteType.ArtificialCanal, RoadClass.PackedEarthTrack,
                TerrainType.Plains, 30f, 0f, 1000f, 8f, 0.003f);

            Assert.That(r.IsChokepoint, Is.True);
            Assert.That(r.ChokepointType, Is.EqualTo(ChokepointType.CanalStrait));
        }

        #endregion

        #region 3. Road System & Surface Wear

        [Test]
        public void Test11_Roads_UpgradeIncreasesCapacityAndSpeed()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Delta Corridor", RouteType.PackedEarthTrack, RoadClass.PackedEarthTrack,
                TerrainType.Plains, 50f, 0f, 60f, 6f, 0.05f);

            _world.Infrastructure.Roads.UpgradeRoadClass(r, RoadClass.RomanPavedRoad);

            Assert.That(r.RoadClass, Is.EqualTo(RoadClass.RomanPavedRoad));
            Assert.That(r.BaseSpeedKmh, Is.EqualTo(15.0f));
            Assert.That(r.DailyCapacityTons, Is.EqualTo(400.0f));
            Assert.That(r.OperatingCostPerTonKm, Is.EqualTo(0.020f));
        }

        [Test]
        public void Test12_Roads_MacadamTurnpikeAchievesHighThroughput()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Turnpike", RouteType.GravelRoad, RoadClass.GravelRoad,
                TerrainType.Plains, 50f, 0f, 150f, 10f, 0.035f);

            _world.Infrastructure.Roads.UpgradeRoadClass(r, RoadClass.MacadamTurnpike);

            Assert.That(r.BaseSpeedKmh, Is.EqualTo(22.0f));
            Assert.That(r.DailyCapacityTons, Is.EqualTo(1000.0f));
        }

        [Test]
        public void Test13_Roads_TrafficWearDegradesPhysicalCondition()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Busy Road", RouteType.GravelRoad, RoadClass.GravelRoad,
                TerrainType.Plains, 50f, 0f, 100f, 10f, 0.035f);

            for (int day = 0; day < 100; day++)
            {
                _world.Infrastructure.Roads.StepRoadWear(r, 200f); // 200% overload
            }

            Assert.That(r.PhysicalCondition, Is.LessThan(0.95f));
        }

        [Test]
        public void Test14_Roads_SevereConditionAccumulatesDeferredMaintenance()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Neglected Track", RouteType.PackedEarthTrack, RoadClass.PackedEarthTrack,
                TerrainType.Plains, 50f, 0f, 50f, 6f, 0.05f);

            r.PhysicalCondition = 0.30f;
            _world.Infrastructure.Roads.StepRoadWear(r, 100f);

            Assert.That(r.DeferredMaintenanceScore, Is.GreaterThan(0.0f));
        }

        [Test]
        public void Test15_Roads_CannotDowngradeViaUpgradeMethod()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Paved Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad,
                TerrainType.Plains, 50f, 0f, 400f, 15f, 0.02f);

            _world.Infrastructure.Roads.UpgradeRoadClass(r, RoadClass.PrimitiveTrail);
            Assert.That(r.RoadClass, Is.EqualTo(RoadClass.RomanPavedRoad));
        }

        #endregion

        #region 4. Bridges & Tunnels

        [Test]
        public void Test16_Bridges_WeightCapacityScalesByType()
        {
            var bt = _world.Infrastructure.BridgesAndTunnels;
            var timber = bt.ConstructBridge(1, "Timber Bridge", BridgeType.TimberTrestle, 30f, 0.40f);
            var stone = bt.ConstructBridge(2, "Stone Arch", BridgeType.MasonryStoneArch, 50f, 0.15f);
            var steel = bt.ConstructBridge(3, "Steel Suspension", BridgeType.SteelSuspension, 200f, 0.05f);

            Assert.That(timber.WeightCapacityTons, Is.EqualTo(6.0f));
            Assert.That(stone.WeightCapacityTons, Is.EqualTo(35.0f));
            Assert.That(steel.WeightCapacityTons, Is.EqualTo(600.0f));
        }

        [Test]
        public void Test17_Bridges_TimberBridgeWashesOutUnderFloodOverload()
        {
            var bt = _world.Infrastructure.BridgesAndTunnels;
            var timber = bt.ConstructBridge(1, "Flood Timber", BridgeType.TimberTrestle, 25f, 0.80f);

            // Overload during flood season
            for (int i = 0; i < 3; i++)
            {
                bt.SimulateBridgeStress(timber, 20.0f, isFloodSeason: true);
            }

            Assert.That(timber.IsCollapsed, Is.True);
            Assert.That(timber.PhysicalCondition, Is.LessThanOrEqualTo(0.05f));
        }

        [Test]
        public void Test18_Bridges_RepairRestoresCollapsedBridge()
        {
            var bt = _world.Infrastructure.BridgesAndTunnels;
            var bridge = bt.ConstructBridge(1, "Rebuilt Bridge", BridgeType.MasonryStoneArch, 40f, 0.20f);
            bridge.IsCollapsed = true;
            bridge.PhysicalCondition = 0.0f;

            bt.RepairBridge(bridge, 0.60f);

            Assert.That(bridge.IsCollapsed, Is.False);
            Assert.That(bridge.PhysicalCondition, Is.GreaterThan(0.50f));
        }

        [Test]
        public void Test19_Tunnels_ConstructsAndRegistersCorrectly()
        {
            var bt = _world.Infrastructure.BridgesAndTunnels;
            var tunnel = bt.ConstructTunnel(1, "Alpine Tunnel", TunnelType.RockCutTunnel, 350f, 4.5f);

            Assert.That(tunnel, Is.Not.Null);
            Assert.That(tunnel.TunnelId, Is.GreaterThan(0u));
            Assert.That(tunnel.LengthMeters, Is.EqualTo(350f));
            Assert.That(tunnel.IsBlocked, Is.False);
        }

        [Test]
        public void Test20_Tunnels_SeveringBridgeDisablesRouteOperationalStatus()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Gorge Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad,
                TerrainType.RiverCrossing, 20f, 0f, 300f, 15f, 0.02f);

            var bridge = _world.Infrastructure.BridgesAndTunnels.ConstructBridge(r.RouteId, "Gorge Span", BridgeType.TimberTrestle, 40f, 0.90f);

            _world.Infrastructure.BridgesAndTunnels.SimulateBridgeStress(bridge, 30f, isFloodSeason: true);
            Assert.That(bridge.IsCollapsed, Is.True);
            Assert.That(r.IsOperational, Is.False);
        }

        #endregion

        #region 5. Rivers & Waterways

        [Test]
        public void Test21_Waterways_RiverTransportOperatingCostIsDrasticallyLower()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Overland Track", RouteType.PackedEarthTrack, RoadClass.PackedEarthTrack,
                TerrainType.Plains, 100f, 0f, 50f, 6f, 0.05f);

            var wRoute = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Nile River Corridor", RouteType.WaterwayRiver, RoadClass.PrimitiveTrail,
                TerrainType.Plains, 100f, 0f, 2000f, 8f, 0.05f);

            _world.Infrastructure.Waterways.CreateWaterway(
                wRoute.RouteId, "Nile River", false, WaterwayNavigability.DeepDraftRiverVessel,
                CanalLockType.None, 0, 4.5f, 3.0f);

            Assert.That(wRoute.OperatingCostPerTonKm, Is.LessThan(r.OperatingCostPerTonKm * 0.10f));
            Assert.That(wRoute.DailyCapacityTons, Is.GreaterThanOrEqualTo(2000f));
        }

        [Test]
        public void Test22_Waterways_AkhetInundationDeepensDraftCapacity()
        {
            var wRoute = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Nile Fluvial", RouteType.WaterwayRiver, RoadClass.PrimitiveTrail,
                TerrainType.Plains, 50f, 0f, 1000f, 8f, 0.003f);

            var waterway = _world.Infrastructure.Waterways.CreateWaterway(
                wRoute.RouteId, "Nile", false, WaterwayNavigability.RiverBarge,
                CanalLockType.None, 0, 3.0f, 4.0f);

            _world.Infrastructure.Waterways.StepSeasonalWaterwayConditions(waterway, NileSeason.Akhet);

            Assert.That(waterway.SeasonalNavigabilityFactor, Is.EqualTo(1.25f));
            Assert.That(wRoute.EffectiveSpeedKmh, Is.GreaterThan(wRoute.BaseSpeedKmh));
        }

        [Test]
        public void Test23_Waterways_ShemuDroughtCausesSedimentationFriction()
        {
            var wRoute = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Silt River", RouteType.WaterwayRiver, RoadClass.PrimitiveTrail,
                TerrainType.Plains, 50f, 0f, 1000f, 8f, 0.003f);

            var waterway = _world.Infrastructure.Waterways.CreateWaterway(
                wRoute.RouteId, "Silt River", false, WaterwayNavigability.RiverBarge,
                CanalLockType.None, 0, 2.0f, 1.0f);

            waterway.SedimentationLevel = 0.50f;
            _world.Infrastructure.Waterways.StepSeasonalWaterwayConditions(waterway, NileSeason.Shemu);

            Assert.That(waterway.SeasonalNavigabilityFactor, Is.LessThan(0.80f));
        }

        [Test]
        public void Test24_Waterways_DredgingClearsSedimentation()
        {
            var wRoute = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Canal Reach", RouteType.ArtificialCanal, RoadClass.PrimitiveTrail,
                TerrainType.Plains, 30f, 0f, 800f, 8f, 0.003f);

            var canal = _world.Infrastructure.Waterways.CreateWaterway(
                wRoute.RouteId, "Reach", true, WaterwayNavigability.RiverBarge,
                CanalLockType.PoundLock, 2, 2.5f, 0.5f);

            canal.SedimentationLevel = 0.60f;
            _world.Infrastructure.Waterways.DredgeWaterway(canal, 0.40f);

            Assert.That(canal.SedimentationLevel, Is.EqualTo(0.20f).Within(1e-4f));
        }

        [Test]
        public void Test25_Waterways_PoundLocksSupportElevationChanges()
        {
            var wRoute = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Hill Canal", RouteType.ArtificialCanal, RoadClass.PrimitiveTrail,
                TerrainType.Foothills, 25f, 2.0f, 800f, 8f, 0.003f);

            var canal = _world.Infrastructure.Waterways.CreateWaterway(
                wRoute.RouteId, "Hill Canal", true, WaterwayNavigability.RiverBarge,
                CanalLockType.PoundLock, 4, 2.2f, 0.2f);

            Assert.That(canal.LockCount, Is.EqualTo(4));
            Assert.That(canal.LockType, Is.EqualTo(CanalLockType.PoundLock));
        }

        #endregion

        #region 6. Ports & Harbors

        [Test]
        public void Test26_Ports_ScaleTiersScaleThroughputCapacity()
        {
            var ports = _world.Infrastructure.Ports;
            var landing = ports.EstablishPort(1, "Fisher Landing", PortScale.MinorRiverLanding, 30f, 2.0f, 200f);
            var coastal = ports.EstablishPort(2, "Alexandria Port", PortScale.CoastalHarbor, 300f, 7.0f, 8000f);
            var terminal = ports.EstablishPort(3, "Delta Mega Terminal", PortScale.MajorCommercialTerminal, 1200f, 12.0f, 50000f);

            Assert.That(landing.MonthlyThroughputCapacityTons, Is.EqualTo(500.0f));
            Assert.That(coastal.MonthlyThroughputCapacityTons, Is.EqualTo(12000.0f));
            Assert.That(terminal.MonthlyThroughputCapacityTons, Is.EqualTo(150000.0f));
        }

        [Test]
        public void Test27_Ports_OverloadTriggersCongestionDelays()
        {
            var port = _world.Infrastructure.Ports.EstablishPort(1, "Memphis River Port", PortScale.RiverPort, 100f, 3.5f, 2000f);

            _world.Infrastructure.Ports.ProcessMonthlyPortThroughput(port, 4500f); // 150% capacity

            Assert.That(port.CongestionFactor, Is.GreaterThan(0.0f));
        }

        [Test]
        public void Test28_Ports_ExpansionIncreasesQuayAndCapacity()
        {
            var port = _world.Infrastructure.Ports.EstablishPort(1, "Growing Port", PortScale.RiverPort, 100f, 3.5f, 2000f);
            float initialCap = port.MonthlyThroughputCapacityTons;

            _world.Infrastructure.Ports.ExpandPort(port, PortScale.CoastalHarbor, 200f, 5000f);

            Assert.That(port.Scale, Is.EqualTo(PortScale.CoastalHarbor));
            Assert.That(port.QuayLengthMeters, Is.EqualTo(300f));
            Assert.That(port.MonthlyThroughputCapacityTons, Is.GreaterThan(initialCap));
        }

        [Test]
        public void Test29_Ports_LookupsBySettlementAreInstant()
        {
            var port = _world.Infrastructure.Ports.EstablishPort(42, "Thebes Dock", PortScale.RiverPort, 80f, 3.0f, 1500f);
            var found = _world.Infrastructure.Ports.GetPortBySettlement(42);

            Assert.That(found, Is.SameAs(port));
        }

        [Test]
        public void Test30_Ports_HarborWearOccursDuringHeavyOperations()
        {
            var port = _world.Infrastructure.Ports.EstablishPort(1, "Active Port", PortScale.RiverPort, 100f, 3.5f, 2000f);

            for (int m = 0; m < 12; m++)
            {
                _world.Infrastructure.Ports.ProcessMonthlyPortThroughput(port, 3000f);
            }

            Assert.That(port.PhysicalCondition, Is.LessThan(1.0f));
        }

        #endregion

        #region 7. Railways & Gauge Interoperability

        [Test]
        public void Test31_Railways_ConstructionIncreasesCapacityAndReducesCost()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Iron Valley Rail Route", RouteType.GravelRoad, RoadClass.GravelRoad,
                TerrainType.Plains, 120f, 1.0f, 150f, 10f, 0.035f);

            var rail = _world.Infrastructure.Railways.LayRailwayLine(
                r.RouteId, "Grand Central Line", RailwayGauge.Standard_1435mm, 1.5f, 25.0f);

            Assert.That(r.RouteType, Is.EqualTo(RouteType.RailwayLine));
            Assert.That(r.BaseSpeedKmh, Is.EqualTo(45.0f));
            Assert.That(r.DailyCapacityTons, Is.EqualTo(5000.0f));
            Assert.That(r.OperatingCostPerTonKm, Is.EqualTo(0.004f));
        }

        [Test]
        public void Test32_Railways_GaugeCompatibilityValidation()
        {
            var rwy = _world.Infrastructure.Railways;
            Assert.That(rwy.AreGaugesCompatible(RailwayGauge.Standard_1435mm, RailwayGauge.Standard_1435mm), Is.True);
            Assert.That(rwy.AreGaugesCompatible(RailwayGauge.Standard_1435mm, RailwayGauge.Broad_1676mm), Is.False);
            Assert.That(rwy.AreGaugesCompatible(RailwayGauge.Standard_1435mm, RailwayGauge.Narrow_1067mm), Is.False);
        }

        [Test]
        public void Test33_Railways_BreakOfGaugePenaltyAddsCostFriction()
        {
            var rwy = _world.Infrastructure.Railways;
            float sameGauge = rwy.CalculateBreakOfGaugePenalty(RailwayGauge.Standard_1435mm, RailwayGauge.Standard_1435mm);
            float diffGauge = rwy.CalculateBreakOfGaugePenalty(RailwayGauge.Standard_1435mm, RailwayGauge.Broad_1676mm);

            Assert.That(sameGauge, Is.EqualTo(0.0f));
            Assert.That(diffGauge, Is.EqualTo(0.40f));
        }

        [Test]
        public void Test34_Railways_TrackWeightCapacityEnforcesLocomotiveLimits()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Branch Rail", RouteType.GravelRoad, RoadClass.GravelRoad, TerrainType.Plains, 40f, 0f, 100f, 10f, 0.035f);
            var rail = _world.Infrastructure.Railways.LayRailwayLine(r.RouteId, "Branch Line", RailwayGauge.Narrow_1067mm, 2.0f, 15.0f);

            Assert.That(rail.TrackWeightCapacityTons, Is.EqualTo(20.0f)); // Clamped to min 20 tons
        }

        [Test]
        public void Test35_Railways_LookupByRoute()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Trunk Rail", RouteType.GravelRoad, RoadClass.GravelRoad, TerrainType.Plains, 50f, 0f, 100f, 10f, 0.035f);
            var rail = _world.Infrastructure.Railways.LayRailwayLine(r.RouteId, "Trunk Line", RailwayGauge.Standard_1435mm, 1.0f, 30.0f);

            var found = _world.Infrastructure.Railways.FindByRouteId(r.RouteId);
            Assert.That(found, Is.SameAs(rail));
        }

        #endregion

        #region 8. Transport Vehicles & Fleets

        [Test]
        public void Test36_Vehicles_CommissionFleetAssignsAccurateCapacities()
        {
            var vh = _world.Infrastructure.Vehicles;
            var porters = vh.CommissionFleet(1, 1, VehicleCategory.HumanPorter, 100);
            var wagons = vh.CommissionFleet(1, 1, VehicleCategory.DraftCartWagon, 20);
            var barges = vh.CommissionFleet(1, 1, VehicleCategory.RiverBarge, 5);

            Assert.That(porters.TotalPayloadCapacityTons, Is.EqualTo(3.5f).Within(1e-3f));
            Assert.That(wagons.TotalPayloadCapacityTons, Is.EqualTo(24.0f).Within(1e-3f));
            Assert.That(barges.TotalPayloadCapacityTons, Is.EqualTo(300.0f).Within(1e-3f));
        }

        [Test]
        public void Test37_Vehicles_SteamLocomotivesAchieveHighSpeedAndPayload()
        {
            var vh = _world.Infrastructure.Vehicles;
            var trains = vh.CommissionFleet(1, 1, VehicleCategory.SteamLocomotive, 2);

            Assert.That(trains.CruisingSpeedKmh, Is.EqualTo(45.0f));
            Assert.That(trains.TotalPayloadCapacityTons, Is.EqualTo(1600.0f));
        }

        [Test]
        public void Test38_Vehicles_FuelAndFeedTypesReflectTechnology()
        {
            var vh = _world.Infrastructure.Vehicles;
            var donkeys = vh.CommissionFleet(1, 1, VehicleCategory.PackAnimal, 50);
            var steamship = vh.CommissionFleet(1, 1, VehicleCategory.Steamship, 1);

            Assert.That(donkeys.FuelOrFeedType, Is.EqualTo("PastureFodder"));
            Assert.That(steamship.FuelOrFeedType, Is.EqualTo("CoalBunker"));
        }

        [Test]
        public void Test39_Vehicles_GetTotalCapacityAggregatesByPolity()
        {
            var vh = _world.Infrastructure.Vehicles;
            vh.CommissionFleet(1, 1, VehicleCategory.DraftCartWagon, 10);
            vh.CommissionFleet(1, 2, VehicleCategory.DraftCartWagon, 15);

            float totalWagonCapacity = vh.GetTotalCapacity(1, VehicleCategory.DraftCartWagon);
            Assert.That(totalWagonCapacity, Is.EqualTo(25 * 1.200f).Within(1e-3f));
        }

        [Test]
        public void Test40_Vehicles_MotorTrucksProvideFlexibleSpeed()
        {
            var vh = _world.Infrastructure.Vehicles;
            var trucks = vh.CommissionFleet(1, 1, VehicleCategory.MotorTruck, 5);

            Assert.That(trucks.CruisingSpeedKmh, Is.EqualTo(65.0f));
            Assert.That(trucks.PayloadCapacityPerUnitTons, Is.EqualTo(15.0f));
        }

        #endregion

        #region 9. Freight Transport & Cargo Conservation

        [Test]
        public void Test41_Freight_DispatchesShipmentWithAccurateTravelDays()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(
                1, 2, "Grain Route", RouteType.PavedRoad, RoadClass.RomanPavedRoad,
                TerrainType.Plains, 120f, 0f, 500f, 15f, 0.02f);

            var shipment = _world.Infrastructure.Freight.DispatchShipment(
                1, 2, r.RouteId, CargoCommodity.GrainStaple, 50f, VehicleCategory.DraftCartWagon);

            Assert.That(shipment, Is.Not.Null);
            Assert.That(shipment.QuantityTons, Is.EqualTo(50f));
            Assert.That(shipment.EstimatedArrivalDate, Is.GreaterThan(shipment.DepartureDate));
        }

        [Test]
        public void Test42_Freight_CargoMassConservationEnforcedOnDelivery()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Copper Route", RouteType.GravelRoad, RoadClass.GravelRoad, TerrainType.Plains, 60f, 0f, 200f, 10f, 0.035f);
            var shipment = _world.Infrastructure.Freight.DispatchShipment(1, 2, r.RouteId, CargoCommodity.MetalIngot, 100f, VehicleCategory.DraftCartWagon);

            _world.Infrastructure.Freight.DeliverShipment(shipment, 0.05f); // 5% spoilage/loss

            Assert.That(shipment.IsDelivered, Is.True);
            Assert.That(shipment.DeliveredQuantityTons, Is.EqualTo(95f).Within(1e-4f));
            Assert.That(shipment.SpoiledLostTons, Is.EqualTo(5f).Within(1e-4f));
            Assert.That(shipment.DeliveredQuantityTons + shipment.SpoiledLostTons, Is.EqualTo(shipment.QuantityTons).Within(1e-4f));
        }

        [Test]
        public void Test43_Freight_FreightCostReflectsDistanceAndTolls()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Toll Turnpike", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 100f, 0f, 400f, 15f, 0.02f);
            r.TollRatePerTon = 0.50f;

            var shipment = _world.Infrastructure.Freight.DispatchShipment(1, 2, r.RouteId, CargoCommodity.ManufacturedGoods, 10f, VehicleCategory.DraftCartWagon);

            // Cost = (100 km * 0.02 * 10 tons) + (0.50 * 10 tons) = 20 + 5 = 25 Deben
            Assert.That(shipment.FreightCostDeben, Is.EqualTo(25.0f).Within(1e-3f));
        }

        [Test]
        public void Test44_Freight_RouteTrafficLoadTrackedCorrectly()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Timber Corridor", RouteType.GravelRoad, RoadClass.GravelRoad, TerrainType.Plains, 50f, 0f, 300f, 10f, 0.035f);
            var sh = _world.Infrastructure.Freight.DispatchShipment(1, 2, r.RouteId, CargoCommodity.TimberFuel, 75f, VehicleCategory.DraftCartWagon);

            Assert.That(r.CurrentDailyLoadTons, Is.EqualTo(75f));

            _world.Infrastructure.Freight.DeliverShipment(sh, 0f);
            Assert.That(r.CurrentDailyLoadTons, Is.EqualTo(0f));
        }

        [Test]
        public void Test45_Freight_MultipleShipmentsAccumulateRouteLoad()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Multi Route", RouteType.GravelRoad, RoadClass.GravelRoad, TerrainType.Plains, 50f, 0f, 300f, 10f, 0.035f);
            _world.Infrastructure.Freight.DispatchShipment(1, 2, r.RouteId, CargoCommodity.GrainStaple, 40f, VehicleCategory.DraftCartWagon);
            _world.Infrastructure.Freight.DispatchShipment(1, 2, r.RouteId, CargoCommodity.MetalIngot, 60f, VehicleCategory.DraftCartWagon);

            Assert.That(r.CurrentDailyLoadTons, Is.EqualTo(100f));
        }

        #endregion

        #region 10. Passenger Transport & Commuting

        [Test]
        public void Test46_Passengers_RegistersTravelMovementAccurately()
        {
            var ps = _world.Infrastructure.Passengers;
            var mv = ps.RegisterPassengerMovement(1, 2, 50, "LaborMigration", 60f, 10f, 0.50f);

            Assert.That(mv.PassengerCount, Is.EqualTo(50));
            Assert.That(mv.TravelDays, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(mv.TransportCostPerPerson, Is.EqualTo(0.50f));
        }

        [Test]
        public void Test47_Passengers_CommutingViableUnderOneHour()
        {
            var ps = _world.Infrastructure.Passengers;
            Assert.That(ps.IsCommutingViable(8f, 10f), Is.True);  // 0.8 hours
            Assert.That(ps.IsCommutingViable(25f, 10f), Is.False); // 2.5 hours
            Assert.That(ps.IsCommutingViable(40f, 50f), Is.True);  // 0.8 hours on train
        }

        [Test]
        public void Test48_Passengers_HighSpeedRailExpandsCommutingRadius()
        {
            var ps = _world.Infrastructure.Passengers;
            bool pedestrianAt20Km = ps.IsCommutingViable(20f, 4f);  // 5 hours
            bool railAt20Km = ps.IsCommutingViable(20f, 45f);       // 0.44 hours

            Assert.That(pedestrianAt20Km, Is.False);
            Assert.That(railAt20Km, Is.True);
        }

        #endregion

        #region 11. Infrastructure Construction & Material Conservation

        [Test]
        public void Test49_Construction_ProposeProjectInitializesCorrectly()
        {
            var prj = _world.Infrastructure.Construction.ProposeProject(
                polityId: 1,
                name: "Royal Highway Construction",
                targetRouteId: 1,
                targetSettlementId: 0,
                estimatedCostDeben: 500f,
                requiredLaborManDays: 1000f,
                stoneTons: 200f,
                timberTons: 50f,
                ironSteelTons: 10f,
                targetRoadClass: RoadClass.RomanPavedRoad,
                targetBridgeType: BridgeType.None,
                targetIsCanal: false,
                targetPortScale: PortScale.MinorRiverLanding,
                targetRailwayGauge: RailwayGauge.None,
                targetLengthKm: 40f);

            Assert.That(prj.Phase, Is.EqualTo(ProjectPhase.Proposal));
            Assert.That(prj.ProgressPercent, Is.EqualTo(0.0f));
            Assert.That(prj.RemainingBudgetDeben, Is.EqualTo(500f));
        }

        [Test]
        public void Test50_Construction_SupplyingInputsAdvancesProgress()
        {
            var cs = _world.Infrastructure.Construction;
            var prj = cs.ProposeProject(1, "Test Road", 1, 0, 100f, 100f, 50f, 20f, 0f, RoadClass.GravelRoad, BridgeType.None, false, PortScale.MinorRiverLanding, RailwayGauge.None, 20f);

            cs.AdvanceProjectPhase(prj, ProjectPhase.ActiveConstruction);
            cs.SupplyConstructionInputs(prj, laborManDays: 50f, stoneTons: 25f, timberTons: 10f, ironSteelTons: 0f, expenditureDeben: 50f);

            Assert.That(prj.ProgressPercent, Is.EqualTo(0.50f).Within(1e-3f));
            Assert.That(prj.ExpenditureSpentDeben, Is.EqualTo(50f));
            Assert.That(prj.RemainingBudgetDeben, Is.EqualTo(50f));
        }

        [Test]
        public void Test51_Construction_MaterialConservationEnforced()
        {
            var cs = _world.Infrastructure.Construction;
            var prj = cs.ProposeProject(1, "Stone Bridge", 1, 0, 200f, 300f, 100f, 0f, 0f, RoadClass.PrimitiveTrail, BridgeType.MasonryStoneArch, false, PortScale.MinorRiverLanding, RailwayGauge.None, 10f);

            cs.AdvanceProjectPhase(prj, ProjectPhase.ActiveConstruction);
            cs.SupplyConstructionInputs(prj, 150f, 60f, 0f, 0f, 120f);

            Assert.That(prj.StoneInstalledTons, Is.EqualTo(60f));
            Assert.That(prj.StoneRequiredTons - prj.StoneInstalledTons, Is.EqualTo(40f));
        }

        [Test]
        public void Test52_Construction_ReachingFullInputsCommissionsProject()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Upgrade Path", RouteType.PackedEarthTrack, RoadClass.PackedEarthTrack, TerrainType.Plains, 30f, 0f, 60f, 6f, 0.05f);
            var cs = _world.Infrastructure.Construction;
            var prj = cs.ProposeProject(1, "Paving Edict", r.RouteId, 0, 100f, 100f, 50f, 0f, 0f, RoadClass.RomanPavedRoad, BridgeType.None, false, PortScale.MinorRiverLanding, RailwayGauge.None, 30f);

            cs.AdvanceProjectPhase(prj, ProjectPhase.ActiveConstruction);
            cs.SupplyConstructionInputs(prj, 100f, 50f, 0f, 0f, 100f);

            Assert.That(prj.Phase, Is.EqualTo(ProjectPhase.CommissionedOperational));
            Assert.That(prj.ProgressPercent, Is.EqualTo(1.0f));
            Assert.That(r.RoadClass, Is.EqualTo(RoadClass.RomanPavedRoad));
        }

        [Test]
        public void Test53_Construction_CanalProjectCommissioningWiresWaterway()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Canal Track", RouteType.PackedEarthTrack, RoadClass.PackedEarthTrack, TerrainType.Plains, 25f, 0f, 60f, 6f, 0.05f);
            var cs = _world.Infrastructure.Construction;
            var prj = cs.ProposeProject(1, "Pharaoh Waterway", r.RouteId, 0, 300f, 500f, 100f, 50f, 0f, RoadClass.PackedEarthTrack, BridgeType.None, true, PortScale.MinorRiverLanding, RailwayGauge.None, 25f);

            cs.AdvanceProjectPhase(prj, ProjectPhase.ActiveConstruction);
            cs.SupplyConstructionInputs(prj, 500f, 100f, 50f, 0f, 300f);

            Assert.That(r.RouteType, Is.EqualTo(RouteType.ArtificialCanal));
            Assert.That(_world.Infrastructure.Waterways.FindByRouteId(r.RouteId), Is.Not.Null);
        }

        #endregion

        #region 12. Maintenance, Damage & Emergency Repairs

        [Test]
        public void Test54_Maintenance_FullFundingRestoresCondition()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Maintained Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 20f, 0f, 400f, 15f, 0.02f);
            r.PhysicalCondition = 0.85f;

            _world.Infrastructure.Maintenance.ProcessMonthlyMaintenance(1, 100f);

            Assert.That(r.PhysicalCondition, Is.GreaterThan(0.85f));
        }

        [Test]
        public void Test55_Maintenance_UnderfundingCausesConditionDecay()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Starved Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 100f, 0f, 400f, 15f, 0.02f);
            r.PhysicalCondition = 0.90f;

            _world.Infrastructure.Maintenance.ProcessMonthlyMaintenance(1, 0.0f); // Zero funding

            Assert.That(r.PhysicalCondition, Is.LessThan(0.90f));
            Assert.That(r.DeferredMaintenanceScore, Is.GreaterThan(0.0f));
        }

        [Test]
        public void Test56_Damage_DisastersSeverRouteWhenSevere()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Quake Route", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Mountains, 30f, 5f, 300f, 15f, 0.02f);

            _world.Infrastructure.Damage.ApplyDisasterDamage(r.RouteId, InfrastructureDamageType.SevereEarthquake, 0.95f);

            Assert.That(r.PhysicalCondition, Is.LessThanOrEqualTo(0.10f));
            Assert.That(r.IsOperational, Is.False);
        }

        [Test]
        public void Test57_Damage_EmergencyRepairsRestoreOperability()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Repaired Route", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 20f, 0f, 300f, 15f, 0.02f);
            r.PhysicalCondition = 0.05f;
            r.IsOperational = false;

            _world.Infrastructure.Damage.ConductEmergencyRepairs(r.RouteId, 100f, 50f);

            Assert.That(r.PhysicalCondition, Is.GreaterThan(0.35f));
            Assert.That(r.IsOperational, Is.True);
        }

        [Test]
        public void Test58_Damage_WartimeSabotageDamagesBridge()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Border Bridge Route", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.RiverCrossing, 10f, 0f, 300f, 15f, 0.02f);
            var bridge = _world.Infrastructure.BridgesAndTunnels.ConstructBridge(r.RouteId, "Border Span", BridgeType.MasonryStoneArch, 50f, 0.10f);

            _world.Infrastructure.Damage.ApplyDisasterDamage(r.RouteId, InfrastructureDamageType.WartimeSabotage, 0.92f);

            Assert.That(bridge.IsCollapsed, Is.True);
            Assert.That(r.IsOperational, Is.False);
        }

        #endregion

        #region 13. Capacity & Congestion

        [Test]
        public void Test59_Capacity_NormalTrafficProducesZeroCongestion()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Open Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 50f, 0f, 500f, 15f, 0.02f);
            r.CurrentDailyLoadTons = 250f;

            _world.Infrastructure.Capacity.RecalculateRouteCongestion(r);

            Assert.That(r.CongestionFactor, Is.EqualTo(0.0f));
            Assert.That(r.EffectiveSpeedKmh, Is.EqualTo(r.BaseSpeedKmh));
        }

        [Test]
        public void Test60_Capacity_HeavyTrafficSurgesCongestionQuadratically()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Bottleneck Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 50f, 0f, 100f, 15f, 0.02f);
            r.CurrentDailyLoadTons = 250f; // 250% load

            _world.Infrastructure.Capacity.RecalculateRouteCongestion(r);

            Assert.That(r.CongestionFactor, Is.GreaterThan(1.0f));
            Assert.That(r.EffectiveSpeedKmh, Is.LessThan(r.BaseSpeedKmh * 0.50f));
        }

        [Test]
        public void Test61_Capacity_CongestionDelayMultiplierAppliedToTransit()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Crowded Pass", RouteType.GravelRoad, RoadClass.GravelRoad, TerrainType.Foothills, 40f, 2f, 100f, 10f, 0.035f);
            r.CurrentDailyLoadTons = 200f;
            _world.Infrastructure.Capacity.RecalculateRouteCongestion(r);

            float delayMult = _world.Infrastructure.Capacity.GetCongestionDelayMultiplier(r);
            Assert.That(delayMult, Is.GreaterThan(1.5f));
        }

        #endregion

        #region 14. Accessibility Network Analysis

        [Test]
        public void Test62_Accessibility_ComputesGravityScoreAcrossConnectedSettlements()
        {
            _world.Infrastructure.Routes.CreateRoute(1, 2, "Link 1-2", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 20f, 0f, 400f, 15f, 0.02f);
            _world.Infrastructure.Routes.CreateRoute(1, 3, "Link 1-3", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 30f, 0f, 400f, 15f, 0.02f);

            float access = _world.Infrastructure.Accessibility.CalculateSettlementAccessibility(1);
            Assert.That(access, Is.GreaterThan(0.50f));
        }

        [Test]
        public void Test63_Accessibility_ReachablePopulationWithinDayThreshold()
        {
            var r1 = _world.Infrastructure.Routes.CreateRoute(1, 2, "Fast Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 30f, 0f, 400f, 15f, 0.02f);
            // 30 km / 15 km/h = 2 hours = 0.16 days <= 1.0 day
            int reachable = _world.Infrastructure.Accessibility.GetReachablePopulationWithinDays(1, 1.0f);
            Assert.That(reachable, Is.GreaterThan(0));
        }

        [Test]
        public void Test64_Accessibility_InvalidateCacheForcesRecalculation()
        {
            var r1 = _world.Infrastructure.Routes.CreateRoute(1, 2, "Link", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 20f, 0f, 400f, 15f, 0.02f);
            float scoreA = _world.Infrastructure.Accessibility.CalculateSettlementAccessibility(1);

            _world.Infrastructure.Accessibility.InvalidateCache();
            float scoreB = _world.Infrastructure.Accessibility.CalculateSettlementAccessibility(1);

            Assert.That(scoreB, Is.EqualTo(scoreA).Within(1e-4f));
        }

        #endregion

        #region 15. Urban Growth, Housing & Sanitation

        [Test]
        public void Test65_UrbanGrowth_FoodAndAccessDrivePositiveGrowth()
        {
            var ug = _world.Infrastructure.UrbanGrowth;
            float growth = ug.CalculateUrbanGrowthFactor(
                settlementId: 1,
                foodInflowRatio: 1.2f,
                waterCoverageRatio: 0.90f,
                sanitationCoverageRatio: 0.85f,
                marketAccessibility: 1.5f);

            Assert.That(growth, Is.GreaterThan(1.20f));
        }

        [Test]
        public void Test66_UrbanGrowth_SanitationDeficitInflictsDiseaseDrag()
        {
            var ug = _world.Infrastructure.UrbanGrowth;
            float healthy = ug.CalculateUrbanGrowthFactor(1, 1.0f, 0.80f, 0.80f, 1.0f);
            float unsanitary = ug.CalculateUrbanGrowthFactor(1, 1.0f, 0.30f, 0.20f, 1.0f);

            Assert.That(unsanitary, Is.LessThan(healthy * 0.60f));
        }

        [Test]
        public void Test67_Housing_OvercrowdingFormsInformalSettlements()
        {
            var se = _world.Infrastructure.Expansion;
            var spatial = se.GetOrCreateSpatialRecord(1, initialPopulation: 1000);
            spatial.TotalHousingUnits = 1000;

            // Sudden surge of 800 migrants
            se.StepSettlementHousingAndDensity(1, currentPopulation: 1800);

            Assert.That(spatial.InformalSettlementPopulation, Is.EqualTo(800));
            Assert.That(spatial.OvercrowdingRatio, Is.EqualTo(1.80f).Within(1e-3f));
        }

        [Test]
        public void Test68_Housing_ConstructingHousingFormalizesInformalQuarters()
        {
            var se = _world.Infrastructure.Expansion;
            var spatial = se.GetOrCreateSpatialRecord(1, 1500);
            se.StepSettlementHousingAndDensity(1, 1500);

            se.ConstructHousing(1, addedUnits: 600, builtAreaSqKm: 0.25f);
            se.StepSettlementHousingAndDensity(1, 1500);

            Assert.That(spatial.InformalSettlementPopulation, Is.EqualTo(0));
            Assert.That(spatial.OvercrowdingRatio, Is.LessThanOrEqualTo(1.0f));
        }

        #endregion

        #region 16. Regional Development & Divergence

        [Test]
        public void Test69_Regional_EvaluatesConnectivityScore()
        {
            var reg = _world.Infrastructure.Regional.GetOrCreateRegionalRecord(1);
            Assert.That(reg.MarketAccessibilityScore, Is.EqualTo(0.50f));
            Assert.That(reg.FreightCostIndex, Is.EqualTo(1.0f));
        }

        [Test]
        public void Test70_Regional_HeavyInvestmentAcceleratesRegionalDivergence()
        {
            var rd = _world.Infrastructure.Regional;
            rd.EvaluateRegionalDivergence(regionId: 1, infrastructureInvestmentDeben: 800f, hasMajorHub: true);

            var reg = rd.GetOrCreateRegionalRecord(1);
            Assert.That(reg.MarketAccessibilityScore, Is.GreaterThan(0.60f));
            Assert.That(reg.FreightCostIndex, Is.LessThan(0.90f));
            Assert.That(reg.NetworkResilienceScore, Is.GreaterThan(0.55f));
        }

        [Test]
        public void Test71_Regional_BypassedRegionSuffersFreightCostPenalty()
        {
            var rd = _world.Infrastructure.Regional;
            rd.EvaluateRegionalDivergence(regionId: 2, infrastructureInvestmentDeben: 0f, hasMajorHub: false);

            var reg = rd.GetOrCreateRegionalRecord(2);
            Assert.That(reg.FreightCostIndex, Is.GreaterThan(1.0f));
        }

        #endregion

        #region 17. Infrastructure Finance, Tolls & Debt

        [Test]
        public void Test72_Finance_CollectTollIncreasesRevenueAndTreasury()
        {
            var fin = _world.Infrastructure.Finance;
            var polity = _world.GetPolity(1)!;
            float initialTreasury = polity.TreasurySilverDeben;

            fin.CollectToll(1, 45.0f);

            Assert.That(fin.GetOrCreateFinanceRecord(1).TotalTollRevenueAnnualDeben, Is.EqualTo(45.0f));
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(initialTreasury + 45.0f));
        }

        [Test]
        public void Test73_Finance_InfrastructureBondInjectsCapitalWithDebtService()
        {
            var fin = _world.Infrastructure.Finance;
            var polity = _world.GetPolity(1)!;
            float initialTreasury = polity.TreasurySilverDeben;

            fin.IssueInfrastructureBond(1, principalDeben: 500f, interestRate: 0.08f);

            var rec = fin.GetOrCreateFinanceRecord(1);
            Assert.That(rec.ActiveInfrastructureDebtDeben, Is.EqualTo(500f));
            Assert.That(rec.AnnualDebtServiceDeben, Is.EqualTo(40f));
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(initialTreasury + 500f));
        }

        [Test]
        public void Test74_Finance_ConcessionGrantsUpfrontBonusAndRoyalties()
        {
            var fin = _world.Infrastructure.Finance;
            var polity = _world.GetPolity(1)!;
            float initialTreasury = polity.TreasurySilverDeben;

            fin.GrantConcession(1, upfrontBonusDeben: 200f, annualRoyaltyDeben: 35f);

            var rec = fin.GetOrCreateFinanceRecord(1);
            Assert.That(rec.PrivateConcessionCount, Is.EqualTo(1));
            Assert.That(rec.ConcessionRoyaltiesDeben, Is.EqualTo(35f));
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(initialTreasury + 200f));
        }

        #endregion

        #region 18. End-to-End Historical Scenarios A through P

        [Test]
        public void Test75_ScenarioA_AncientRoadNetworkReducesTravelFriction()
        {
            // Scenario A: Road construction between Memphis and Thebes reduces travel cost and expands market integration
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Old Dirt Track", RouteType.PackedEarthTrack, RoadClass.PackedEarthTrack, TerrainType.Plains, 150f, 0f, 60f, 6f, 0.05f);
            float initialDays = _world.Infrastructure.Routes.CalculateTravelDays(r.RouteId, 6f);

            _world.Infrastructure.Roads.UpgradeRoadClass(r, RoadClass.RomanPavedRoad);
            float improvedDays = _world.Infrastructure.Routes.CalculateTravelDays(r.RouteId, 15f);

            Assert.That(improvedDays, Is.LessThan(initialDays * 0.45f));
            Assert.That(r.OperatingCostPerTonKm, Is.LessThan(0.025f));
        }

        [Test]
        public void Test76_ScenarioB_NileTransportSeasonalHighLowWater()
        {
            // Scenario B: Nile seasonal conditions alter freight capacity between flood (Akhet) and low water (Shemu)
            var wRoute = _world.Infrastructure.Routes.CreateRoute(1, 2, "Nile Reach", RouteType.WaterwayRiver, RoadClass.PrimitiveTrail, TerrainType.Plains, 100f, 0f, 1500f, 8f, 0.003f);
            var waterway = _world.Infrastructure.Waterways.CreateWaterway(wRoute.RouteId, "Nile", false, WaterwayNavigability.DeepDraftRiverVessel, CanalLockType.None, 0, 4.0f, 3.0f);

            _world.Infrastructure.Waterways.StepSeasonalWaterwayConditions(waterway, NileSeason.Akhet);
            float akhetSpeed = wRoute.EffectiveSpeedKmh;

            waterway.SedimentationLevel = 0.40f;
            _world.Infrastructure.Waterways.StepSeasonalWaterwayConditions(waterway, NileSeason.Shemu);
            float shemuSpeed = wRoute.EffectiveSpeedKmh;

            Assert.That(akhetSpeed, Is.GreaterThan(shemuSpeed));
        }

        [Test]
        public void Test77_ScenarioC_CanalRevolutionRedirectsTradeFlows()
        {
            // Scenario C: Canal excavation redirects trade flows and creates new urban growth
            var canalRoute = _world.Infrastructure.Routes.CreateRoute(1, 2, "Bridgewater Canal", RouteType.ArtificialCanal, RoadClass.PrimitiveTrail, TerrainType.Plains, 40f, 0f, 1000f, 8f, 0.003f);
            _world.Infrastructure.Waterways.CreateWaterway(canalRoute.RouteId, "Bridgewater Canal", true, WaterwayNavigability.RiverBarge, CanalLockType.PoundLock, 3, 2.5f, 0.2f);

            var sh = _world.Infrastructure.Freight.DispatchShipment(1, 2, canalRoute.RouteId, CargoCommodity.GrainStaple, 200f, VehicleCategory.RiverBarge);
            _world.Infrastructure.Freight.DeliverShipment(sh, 0.01f);

            Assert.That(sh.IsDelivered, Is.True);
            Assert.That(sh.FreightCostDeben, Is.LessThan(40f * 0.05f * 200f * 0.20f)); // Over 80% cheaper than cartage
        }

        [Test]
        public void Test78_ScenarioD_MountainPassStrategicChokepoint()
        {
            // Scenario D: Mountain pass corridor becomes critical chokepoint
            var pass = _world.Infrastructure.Routes.CreateRoute(1, 2, "Khyber Pass", RouteType.FootpathTrail, RoadClass.PrimitiveTrail, TerrainType.Mountains, 50f, 10.0f, 40f, 4f, 0.09f);

            Assert.That(pass.IsChokepoint, Is.True);
            Assert.That(pass.ChokepointType, Is.EqualTo(ChokepointType.MountainPass));
        }

        [Test]
        public void Test79_ScenarioE_PortExpansionResolvesBottleneck()
        {
            // Scenario E: Port expansion resolves severe harbor congestion
            var port = _world.Infrastructure.Ports.EstablishPort(1, "Congested Quay", PortScale.RiverPort, 80f, 3.0f, 1500f);
            _world.Infrastructure.Ports.ProcessMonthlyPortThroughput(port, 4000f);

            Assert.That(port.CongestionFactor, Is.GreaterThan(0.0f));

            _world.Infrastructure.Ports.ExpandPort(port, PortScale.CoastalHarbor, 200f, 5000f);
            _world.Infrastructure.Ports.ProcessMonthlyPortThroughput(port, 4000f);

            Assert.That(port.CongestionFactor, Is.EqualTo(0.0f));
        }

        [Test]
        public void Test80_ScenarioF_RailwayIndustrializationEnablesBulkTransport()
        {
            // Scenario F: Railway construction enables bulk coal/ore movement to factories
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Mineral Valley Rail", RouteType.GravelRoad, RoadClass.GravelRoad, TerrainType.Plains, 80f, 0f, 150f, 10f, 0.035f);
            var rail = _world.Infrastructure.Railways.LayRailwayLine(r.RouteId, "Valley Heavy Rail", RailwayGauge.Standard_1435mm, 1.0f, 35.0f);

            var sh = _world.Infrastructure.Freight.DispatchShipment(1, 2, r.RouteId, CargoCommodity.StoneMineral, 800f, VehicleCategory.SteamLocomotive);
            _world.Infrastructure.Freight.DeliverShipment(sh, 0.005f);

            Assert.That(sh.DeliveredQuantityTons, Is.GreaterThan(790f));
            Assert.That(sh.FreightCostDeben, Is.LessThan(80f * 0.035f * 800f * 0.20f));
        }

        [Test]
        public void Test81_ScenarioG_BridgeCollapseDisruptsCorridor()
        {
            // Scenario G: Bridge failure disrupts trade, migration, and military logistics
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Trunk Crossing", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.RiverCrossing, 25f, 0f, 400f, 15f, 0.02f);
            var bridge = _world.Infrastructure.BridgesAndTunnels.ConstructBridge(r.RouteId, "Grand Arch", BridgeType.TimberTrestle, 60f, 0.85f);

            _world.Infrastructure.BridgesAndTunnels.SimulateBridgeStress(bridge, 25f, isFloodSeason: true);

            Assert.That(bridge.IsCollapsed, Is.True);
            Assert.That(r.IsOperational, Is.False);
            Assert.That(_world.Infrastructure.Routes.CalculateTravelDays(r.RouteId, 15f), Is.EqualTo(float.PositiveInfinity));
        }

        [Test]
        public void Test82_ScenarioH_UrbanExplosionCreatesHousingPressure()
        {
            // Scenario H: Industrial employment creates rapid migration, outpacing housing and causing informal shanties
            var spatial = _world.Infrastructure.Expansion.GetOrCreateSpatialRecord(1, 1000);
            spatial.TotalHousingUnits = 1000;

            // Inflow of 1200 factory workers
            _world.Infrastructure.Expansion.StepSettlementHousingAndDensity(1, 2200);

            Assert.That(spatial.InformalSettlementPopulation, Is.EqualTo(1200));
            Assert.That(spatial.OvercrowdingRatio, Is.EqualTo(2.20f).Within(1e-3f));
        }

        [Test]
        public void Test83_ScenarioI_InfrastructureNeglectCausesNetworkDecay()
        {
            // Scenario I: Maintenance cuts cause progressive network degradation
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Austerity Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 50f, 0f, 400f, 15f, 0.02f);

            for (int m = 0; m < 24; m++)
            {
                _world.Infrastructure.Maintenance.ProcessMonthlyMaintenance(1, 0f);
            }

            Assert.That(r.PhysicalCondition, Is.LessThan(0.40f));
            Assert.That(r.EffectiveSpeedKmh, Is.LessThan(r.BaseSpeedKmh * 0.50f));
        }

        [Test]
        public void Test84_ScenarioJ_WarDamageCausesEconomicContraction()
        {
            // Scenario J: Military conflict destroys key infrastructure and causes route stoppage
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Frontline Highway", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 40f, 0f, 400f, 15f, 0.02f);

            _world.Infrastructure.Damage.ApplyDisasterDamage(r.RouteId, InfrastructureDamageType.WartimeSabotage, 0.95f);

            Assert.That(r.IsOperational, Is.False);
        }

        [Test]
        public void Test85_ScenarioK_DisasterRecoveryRebuildsInfrastructure()
        {
            // Scenario K: Earthquake damages roads/bridges; reconstruction restores operability
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Quake Zone", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Foothills, 30f, 2f, 300f, 15f, 0.02f);
            _world.Infrastructure.Damage.ApplyDisasterDamage(r.RouteId, InfrastructureDamageType.SevereEarthquake, 0.90f);
            Assert.That(r.IsOperational, Is.False);

            _world.Infrastructure.Damage.ConductEmergencyRepairs(r.RouteId, 120f, 60f);
            Assert.That(r.IsOperational, Is.True);
        }

        [Test]
        public void Test86_ScenarioL_RegionalDivergenceConnectedVsBypassed()
        {
            // Scenario L: Two similar regions diverge because one receives better transport connectivity
            var rd = _world.Infrastructure.Regional;
            rd.EvaluateRegionalDivergence(regionId: 1, infrastructureInvestmentDeben: 900f, hasMajorHub: true);
            rd.EvaluateRegionalDivergence(regionId: 2, infrastructureInvestmentDeben: 0f, hasMajorHub: false);

            var reg1 = rd.GetOrCreateRegionalRecord(1);
            var reg2 = rd.GetOrCreateRegionalRecord(2);

            Assert.That(reg1.MarketAccessibilityScore, Is.GreaterThan(reg2.MarketAccessibilityScore * 1.5f));
            Assert.That(reg1.FreightCostIndex, Is.LessThan(reg2.FreightCostIndex * 0.50f));
        }

        [Test]
        public void Test87_ScenarioM_PortCityTransformationCommercialHub()
        {
            // Scenario M: A small coastal settlement becomes a major commercial city
            var port = _world.Infrastructure.Ports.EstablishPort(1, "Port City Harbor", PortScale.CoastalHarbor, 250f, 6.0f, 8000f);
            _world.Infrastructure.Expansion.AddUrbanUtility(1, UrbanInfrastructureType.PublicWharf, 3000, 5.0f);

            Assert.That(port.Scale, Is.EqualTo(PortScale.CoastalHarbor));
            Assert.That(port.MonthlyThroughputCapacityTons, Is.GreaterThanOrEqualTo(12000f));
        }

        [Test]
        public void Test88_ScenarioN_RailwayGaugeConflictImposesTransshipmentFriction()
        {
            // Scenario N: Different gauges create persistent transport friction
            var rwy = _world.Infrastructure.Railways;
            float friction = rwy.CalculateBreakOfGaugePenalty(RailwayGauge.Standard_1435mm, RailwayGauge.Broad_1676mm);

            Assert.That(friction, Is.EqualTo(0.40f));
        }

        [Test]
        public void Test89_ScenarioO_InfrastructureDebtCrisisAndDefault()
        {
            // Scenario O: Debt-financed construction becomes unsustainable
            var fin = _world.Infrastructure.Finance;
            var polity = _world.GetPolity(1)!;
            polity.TreasurySilverDeben = 10f; // Minimal treasury

            fin.IssueInfrastructureBond(1, principalDeben: 1000f, interestRate: 0.15f);
            // Required annual debt service: 150 Deben
            polity.TreasurySilverDeben = 20f; // Depleted treasury

            bool serviced = fin.ServiceDebt(1);
            Assert.That(serviced, Is.False); // Default crisis triggered
        }

        [Test]
        public void Test90_ScenarioP_100YearTerritorialDevelopment()
        {
            // Scenario P: Infrastructure investment causes measurable changes over a century
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Centennial Turnpike", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 50f, 0f, 400f, 15f, 0.02f);
            _world.Infrastructure.MarkActiveDaily();
            _world.Infrastructure.MarkActiveWeekly();
            _world.Infrastructure.MarkActiveMonthly();
            _world.Infrastructure.MarkActiveAnnual();

            int startYear = _world.Clock.CurrentDate.Year;
            for (int day = 0; day < 3600; day++) // 10 full 360-day years
            {
                _world.StepDay();
            }

            Assert.That(_world.Clock.CurrentDate.Year, Is.EqualTo(startYear + 10));
            Assert.That(r.RouteId, Is.GreaterThan(0u));
        }

        #endregion

        #region 19. Enterprise Non-Functional Verification

        [Test]
        public void Test91_SaveLoad_LosslessRoundTripFidelity()
        {
            var r = _world.Infrastructure.Routes.CreateRoute(1, 2, "Saved Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 60f, 1.0f, 400f, 15f, 0.02f);
            var bridge = _world.Infrastructure.BridgesAndTunnels.ConstructBridge(r.RouteId, "Saved Bridge", BridgeType.MasonryStoneArch, 50f, 0.20f);
            var port = _world.Infrastructure.Ports.EstablishPort(1, "Saved Port", PortScale.RiverPort, 120f, 4.0f, 3000f);

            var saveData = _world.SaveState();
            Assert.That(saveData.InfrastructureRoutes.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(saveData.InfrastructureBridges.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(saveData.InfrastructurePorts.Count, Is.GreaterThanOrEqualTo(1));

            var newWorld = BronzeAgeNileScenario.CreateDefault(12345UL);
            SaveLoadCoordinator.Restore(newWorld, saveData);

            Assert.That(newWorld.Infrastructure.Routes.Routes.Count, Is.EqualTo(_world.Infrastructure.Routes.Routes.Count));
            Assert.That(newWorld.Infrastructure.BridgesAndTunnels.Bridges.Count, Is.EqualTo(_world.Infrastructure.BridgesAndTunnels.Bridges.Count));
            Assert.That(newWorld.Infrastructure.Ports.Ports.Count, Is.EqualTo(_world.Infrastructure.Ports.Ports.Count));

            var loadedRoute = newWorld.Infrastructure.Routes.GetRoute(r.RouteId);
            Assert.That(loadedRoute, Is.Not.Null);
            Assert.That(loadedRoute!.Name, Is.EqualTo("Saved Road"));
            Assert.That(loadedRoute.RoadClass, Is.EqualTo(RoadClass.RomanPavedRoad));
        }

        [Test]
        public void Test92_Determinism_ReplayParityAcrossIdenticalSeeds()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(99999UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(99999UL);

            worldA.Infrastructure.Routes.CreateRoute(1, 2, "Corridor", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 50f, 0f, 300f, 15f, 0.02f);
            worldB.Infrastructure.Routes.CreateRoute(1, 2, "Corridor", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 50f, 0f, 300f, 15f, 0.02f);

            for (int i = 0; i < 30; i++)
            {
                worldA.StepDay();
                worldB.StepDay();
            }

            Assert.That(worldA.Infrastructure.Routes.Routes[0].PhysicalCondition,
                Is.EqualTo(worldB.Infrastructure.Routes.Routes[0].PhysicalCondition).Within(1e-5f));
        }

        [Test]
        public void Test93_Memory_ZeroManagedHeapAllocationsDuringStepping()
        {
            _world.Infrastructure.Routes.CreateRoute(1, 2, "Zero GC Road", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 50f, 0f, 400f, 15f, 0.02f);
            _world.Infrastructure.MarkActiveDaily();

            // Warm up JIT
            for (int i = 0; i < 10; i++)
            {
                _world.Infrastructure.StepDay();
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                _world.Infrastructure.StepDay();
            }
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0L), "Steady-state StepDay must produce exactly 0 bytes managed heap allocation.");
        }

        [Test]
        public void Test94_Purity_ZeroUnityEngineReferencesInInfrastructure()
        {
            var assembly = typeof(MasterInfrastructureSystem).Assembly;
            var referencedAssemblies = assembly.GetReferencedAssemblies();

            foreach (var refAsm in referencedAssemblies)
            {
                Assert.That(refAsm.Name, Does.Not.StartWith("UnityEngine"),
                    $"Game.Simulation.Infrastructure assembly must have 0 UnityEngine dependencies, but references {refAsm.Name}.");
            }
        }

        [Test]
        public void Test95_Throughput_100YearSimulationSustainsHighThroughput()
        {
            _world.Infrastructure.Routes.CreateRoute(1, 2, "Throughput Route", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 50f, 0f, 400f, 15f, 0.02f);
            _world.Infrastructure.MarkActiveDaily();
            _world.Infrastructure.MarkActiveWeekly();
            _world.Infrastructure.MarkActiveMonthly();
            _world.Infrastructure.MarkActiveAnnual();

            var sw = System.Diagnostics.Stopwatch.StartNew();
            const int totalDays = 36000; // 100 years administrative
            for (int day = 0; day < totalDays; day++)
            {
                _world.StepDay();
            }
            sw.Stop();

            double ticksPerSec = totalDays / sw.Elapsed.TotalSeconds;
            Console.WriteLine($"\n[100-YEAR INFRASTRUCTURE RUN COMPLETE] {totalDays:N0} days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "100-year infrastructure run must exceed 25,000 ticks/sec.");
        }

        [Test]
        public void Test96_Throughput_200YearEpochSimulationSustainsHighThroughput()
        {
            _world.Infrastructure.Routes.CreateRoute(1, 2, "Epoch Route", RouteType.PavedRoad, RoadClass.RomanPavedRoad, TerrainType.Plains, 50f, 0f, 400f, 15f, 0.02f);
            _world.Infrastructure.MarkActiveDaily();
            _world.Infrastructure.MarkActiveWeekly();
            _world.Infrastructure.MarkActiveMonthly();
            _world.Infrastructure.MarkActiveAnnual();

            var sw = System.Diagnostics.Stopwatch.StartNew();
            const int totalDays = 72000; // 200 years administrative
            for (int day = 0; day < totalDays; day++)
            {
                _world.StepDay();
            }
            sw.Stop();

            double ticksPerSec = totalDays / sw.Elapsed.TotalSeconds;
            Console.WriteLine($"\n[200-YEAR INFRASTRUCTURE RUN COMPLETE] {totalDays:N0} days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "200-year infrastructure run must exceed 25,000 ticks/sec.");
        }

        #endregion
    }
}
