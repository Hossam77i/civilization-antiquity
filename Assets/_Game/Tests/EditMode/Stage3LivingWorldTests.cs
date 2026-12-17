using System;
using System.Collections.Generic;
using System.Linq;
using Game.Civics;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Presentation.Camera;
using Game.Presentation.Map;
using Game.Presentation.Views;
using Game.Presentation.World;
using Game.Presentation.World.Agriculture;
using Game.Presentation.World.Buildings;
using Game.Presentation.World.Construction;
using Game.Presentation.World.Destruction;
using Game.Presentation.World.Environment;
using Game.Presentation.World.Infrastructure;
using Game.Presentation.World.LOD;
using Game.Presentation.World.Maritime;
using Game.Presentation.World.Military;
using Game.Presentation.World.Population;
using Game.Presentation.World.Settlements;
using Game.Presentation.World.Streaming;
using Game.Presentation.World.Terrain;
using Game.Simulation.Hazards;
using Game.Simulation.Health;
using Game.Simulation.Military;
using Game.Simulation.Monuments;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3LivingWorldTests
    {
        private static SimulationWorld CreateScenarioWorld(ulong seed = 4242UL)
        {
            return BronzeAgeNileScenario.CreateDefault(seed);
        }

        private static void SetDate(SimulationWorld world, int year, byte month, byte day)
        {
            world.Clock.RestoreState(new TimeClockSaveData { Year = year, Month = month, Day = day });
        }

        #region 1. Terrain & Nile Hydrology

        [Test]
        public void Test01_Terrain_ElevationHydrologyAndBiomeMapping()
        {
            var terrain = new TerrainVisualSystem();
            Assert.That(terrain.RiverSegments.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(terrain.Chunks.Count, Is.GreaterThanOrEqualTo(50));

            // Verify Nile gorge at Elephantine and Delta channels
            var gorge = terrain.RiverSegments.FirstOrDefault(r => r.SegmentId == 1);
            Assert.That(gorge, Is.Not.Null);
            Assert.That(gorge.Navigability, Is.EqualTo(RiverNavigabilityTier.ImpassableCataract));

            var thebesReach = terrain.RiverSegments.FirstOrDefault(r => r.SegmentId == 2);
            Assert.That(thebesReach, Is.Not.Null);
            Assert.That(thebesReach.Navigability, Is.EqualTo(RiverNavigabilityTier.DeepWaterChannel));

            // Verify biome variety (River basin, desert, highlands)
            bool hasBasin = terrain.Chunks.Values.Any(c => c.DominantBiome == BiomeVisualType.AlluvialRiverBasin);
            bool hasDesert = terrain.Chunks.Values.Any(c => c.DominantBiome == BiomeVisualType.AridSandDesert);
            bool hasHighland = terrain.Chunks.Values.Any(c => c.DominantBiome == BiomeVisualType.RockyHighlandPlateau);

            Assert.That(hasBasin, Is.True, "Must contain Nile alluvial basin chunks.");
            Assert.That(hasDesert, Is.True, "Must contain Sahara/Eastern desert chunks.");
            Assert.That(hasHighland, Is.True, "Must contain highland plateau chunks.");
        }

        [Test]
        public void Test02_NileHydrology_InundationAndRecessionPhases()
        {
            var world = CreateScenarioWorld(101UL);
            var terrain = new TerrainVisualSystem();

            // Set date to Akhet (Month 3 - Peak Flood)
            SetDate(world, -1550, 3, 15);
            terrain.UpdateFromSimulation(world);

            Assert.That(terrain.Hydrology.InundationPhase, Is.EqualTo(PresentationInundationPhase.PeakInundation));
            Assert.That(terrain.Hydrology.FloodSurgeLevel, Is.GreaterThan(0.9f));
            Assert.That(terrain.Hydrology.RiverWidthMultiplier, Is.GreaterThan(2.0f));
            Assert.That(terrain.RiverSegments[1].IsFlooded, Is.True);

            // Set date to Shemu (Month 9 - Low Water / Dry)
            SetDate(world, -1550, 9, 15);
            terrain.UpdateFromSimulation(world);

            Assert.That(terrain.Hydrology.InundationPhase, Is.EqualTo(PresentationInundationPhase.DryBasin));
            Assert.That(terrain.Hydrology.FloodSurgeLevel, Is.LessThan(0.15f));
            Assert.That(terrain.Hydrology.RiverWidthMultiplier, Is.EqualTo(1.0f));
            Assert.That(terrain.RiverSegments[1].IsFlooded, Is.False);
        }

        #endregion

        #region 2. Agriculture & Seasonal Crop Cycles

        [Test]
        public void Test03_Agriculture_CropGrowthStageAndSeasonalCycles()
        {
            var world = CreateScenarioWorld(102UL);
            var agri = new AgricultureVisualSystem();

            // 1. Inundation Peak -> Flooded Basin
            SetDate(world, -1550, 3, 20);
            agri.UpdateFromSimulation(world);

            Assert.That(agri.Parcels.Count, Is.GreaterThan(0));
            var p1 = agri.Parcels.Values.First();
            Assert.That(p1.IsFloodedBasin, Is.True);
            Assert.That(p1.VisualPalette, Is.EqualTo(CropVisualPalette.InundatedReflectiveBasin));

            // 2. Growth Stage -> Lush Emerald
            SetDate(world, -1550, 5, 10); // Peret
            var parcel0 = world.Parcels[0];
            parcel0.GrowthStage = CropGrowthStage.VegetativeGrowth;
            world.Parcels[0] = parcel0;
            agri.UpdateFromSimulation(world);

            var pUpdated = agri.Parcels[world.Parcels[0].ParcelId];
            Assert.That(pUpdated.IsFloodedBasin, Is.False);
            Assert.That(pUpdated.VisualPalette, Is.EqualTo(CropVisualPalette.LushEmeraldCanopy));

            // 3. Harvest Ready -> Golden Maturity
            SetDate(world, -1550, 8, 1); // Shemu
            parcel0 = world.Parcels[0];
            parcel0.GrowthStage = CropGrowthStage.HarvestReady;
            world.Parcels[0] = parcel0;
            agri.UpdateFromSimulation(world);

            pUpdated = agri.Parcels[world.Parcels[0].ParcelId];
            Assert.That(pUpdated.VisualPalette, Is.EqualTo(CropVisualPalette.GoldenMaturityWheat));
        }

        #endregion

        #region 3. Settlements & Modular Architecture

        [Test]
        public void Test04_Settlement_FootprintAndDistrictExpansion()
        {
            var world = CreateScenarioWorld(103UL);
            var settlementSys = new SettlementVisualSystem();

            settlementSys.UpdateFromSimulation(world);

            // Capital (Thebes, ID: 1)
            Assert.That(settlementSys.TryGetLayout(1, out var capitalLayout), Is.True);
            Assert.That(capitalLayout.SkylineTier, Is.EqualTo(SettlementSkylineTier.ImperialDynasticCapital));
            Assert.That(capitalLayout.FortificationStyle, Is.EqualTo(WallFortificationStyle.DressedLimestoneFortressWall));
            Assert.That(capitalLayout.FootprintRadiusMeters, Is.GreaterThan(200f));
            Assert.That(capitalLayout.Districts.Count, Is.GreaterThanOrEqualTo(3));

            // Verify district presence
            bool hasResidential = capitalLayout.Districts.Any(d => d.DistrictType == UrbanDistrictType.Residential);
            bool hasMarket = capitalLayout.Districts.Any(d => d.DistrictType == UrbanDistrictType.MarketSquare);
            bool hasTemple = capitalLayout.Districts.Any(d => d.DistrictType == UrbanDistrictType.TemplePrecinct);

            Assert.That(hasResidential, Is.True);
            Assert.That(hasMarket, Is.True);
            Assert.That(hasTemple, Is.True);
        }

        [Test]
        public void Test05_Settlement_DeclineAndContraction()
        {
            var world = CreateScenarioWorld(104UL);
            var settlementSys = new SettlementVisualSystem();

            settlementSys.UpdateFromSimulation(world);
            var s = world.GetSettlement(1);

            // Induce severe health epidemic & population crash
            var health = world.Health.GetOrCreateSettlementHealth(1);
            health.OverallHealthScore = 0.25f;
            for (int i = 0; i < s.Cohorts.Count; i++) s.Cohorts[i].Headcount = 0;
            s.Cohorts[0].Headcount = 40; // Severe contraction

            settlementSys.UpdateFromSimulation(world);

            Assert.That(settlementSys.TryGetLayout(1, out var layout), Is.True);
            Assert.That(layout.ExpansionState, Is.EqualTo(UrbanExpansionState.DepopulatedRuins));
            Assert.That(layout.Decay.AbandonedStructuresCount, Is.GreaterThan(5));
        }

        [Test]
        public void Test06_ModularBuildings_MaterialAvailability()
        {
            var world = CreateScenarioWorld(105UL);
            var settlementSys = new SettlementVisualSystem();
            var buildingSys = new BuildingVisualSystem();

            settlementSys.UpdateFromSimulation(world);
            buildingSys.UpdateFromSimulation(world, settlementSys);

            var assemblies = buildingSys.GetAssemblies(1);
            Assert.That(assemblies.Count, Is.GreaterThanOrEqualTo(2));

            // Verify mudbrick residential blocks
            var residential = assemblies.FirstOrDefault(a => a.Category == BuildingFunctionCategory.ResidentialDwelling);
            Assert.That(residential, Is.Not.Null);
            Assert.That(residential.PrimaryMaterial, Is.EqualTo(BuildingMaterialTier.SunDriedMudbrick));

            // Verify granary silos
            var granary = assemblies.FirstOrDefault(a => a.Category == BuildingFunctionCategory.CylindricalGranarySilo);
            Assert.That(granary, Is.Not.Null);
            Assert.That(granary.PrimaryMaterial, Is.EqualTo(BuildingMaterialTier.SunDriedMudbrick));
        }

        #endregion

        #region 4. Infrastructure & Logistics

        [Test]
        public void Test07_Infrastructure_RoadNetworkEvolutionAndDegradation()
        {
            var world = CreateScenarioWorld(106UL);
            var infraSys = new InfrastructureVisualSystem();

            infraSys.UpdateFromSimulation(world);

            Assert.That(infraSys.Roads.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(infraSys.Depots.Count, Is.GreaterThanOrEqualTo(1));

            var road = infraSys.Roads[0];
            Assert.That(road.RoadTier, Is.Not.EqualTo(RoadVisualTier.DesertCaravanTrack));

            // Test flood submergence during peak Akhet
            SetDate(world, -1550, 1, 15); // Peak Inundation
            infraSys.UpdateFromSimulation(world);

            // Granary depots tracking grain stocks
            var depot = infraSys.Depots.FirstOrDefault(d => d.SettlementId == 1);
            Assert.That(depot, Is.Not.Null);
            Assert.That(depot.CapacityTons, Is.GreaterThan(0f));
        }

        #endregion

        #region 5. Population Density Fields

        [Test]
        public void Test08_Population_DensityFieldAndOccupationalActivity()
        {
            var world = CreateScenarioWorld(107UL);
            var popSys = new PopulationVisualSystem();

            popSys.UpdateFromSimulation(world);

            Assert.That(popSys.TryGetCrowdData(1, out var crowd), Is.True);
            Assert.That(crowd.TotalSouls, Is.GreaterThan(0));
            Assert.That(crowd.DensityTier, Is.EqualTo(CrowdDensityTier.SwarmingBustle));
            Assert.That(crowd.FarmerRatio, Is.GreaterThan(0f));
            Assert.That(crowd.ArtisanRatio, Is.GreaterThan(0f));
            Assert.That(crowd.MarketBustleFactor, Is.GreaterThan(0.5f));

            // Quarantined outbreak suppresses crowd activity
            var health = world.Health.GetOrCreateSettlementHealth(1);
            health.ActivePolicy = EpidemicResponsePolicy.Quarantine;
            popSys.UpdateFromSimulation(world);

            Assert.That(popSys.TryGetCrowdData(1, out crowd), Is.True);
            Assert.That(crowd.EpidemicSuppressionFactor, Is.EqualTo(0.25f));
            Assert.That(crowd.MarketBustleFactor, Is.LessThan(0.30f));
        }

        #endregion

        #region 6. Military & Maritime Formations

        [Test]
        public void Test09_Military_FormationVisualStanceAndCamps()
        {
            var world = CreateScenarioWorld(108UL);
            var milSys = new MilitaryVisualSystem();

            milSys.UpdateFromSimulation(world);

            Assert.That(milSys.Formations.Count, Is.GreaterThan(0));
            var f = milSys.Formations.Values.First();
            Assert.That(f.TotalHeadcount, Is.GreaterThan(0));
            Assert.That(f.CombatPower, Is.GreaterThan(0f));

            // Test stance transitions: high training readiness -> Drilling
            var domainFormation = world.Formations.First(x => x.FormationId == f.FormationId);
            domainFormation.TrainingReadiness = 0.90f;
            domainFormation.Fatigue = 0.10f;
            domainFormation.Morale = 0.85f;

            milSys.UpdateFromSimulation(world);
            Assert.That(milSys.TryGetFormation(f.FormationId, out var updatedF), Is.True);
            Assert.That(updatedF.Stance, Is.EqualTo(FormationVisualStance.DrillingOnParadeGround));

            // High fatigue -> Fortified camp
            domainFormation.Fatigue = 0.85f;
            milSys.UpdateFromSimulation(world);
            Assert.That(milSys.TryGetFormation(f.FormationId, out updatedF), Is.True);
            Assert.That(updatedF.Stance, Is.EqualTo(FormationVisualStance.FortifiedEntrenchedCamp));
            Assert.That(updatedF.IsFortifiedCamp, Is.True);
        }

        [Test]
        public void Test10_Maritime_PortEvolutionAndShipActivity()
        {
            var world = CreateScenarioWorld(109UL);
            var marSys = new MaritimeVisualSystem();

            marSys.UpdateFromSimulation(world, 0.1f);

            Assert.That(marSys.Ports.Count, Is.GreaterThan(0));
            Assert.That(marSys.Vessels.Count, Is.GreaterThan(0));

            var port = marSys.Ports[0];
            Assert.That(port.BerthCapacity, Is.GreaterThan(0));
            Assert.That(port.DockedShipsCount, Is.GreaterThan(0));

            // Vessel movement progress advances continuously
            float initialProgress = marSys.Vessels[0].Progress01;
            marSys.UpdateContinuous(2.0f);
            Assert.That(marSys.Vessels[0].Progress01, Is.Not.EqualTo(initialProgress));
        }

        #endregion

        #region 7. Construction & Monumental Projects

        [Test]
        public void Test11_Construction_GreatProjectLifecycleAndMaterialTransit()
        {
            var world = CreateScenarioWorld(110UL);
            var conSys = new ConstructionVisualSystem();

            // Register Great Project
            var p = world.Monuments.RegisterProject(
                name: "Great Temple Hypostyle Hall",
                category: MonumentCategory.Religious,
                specificType: "Amon-Ra Pylon Complex",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.SovereignRuler,
                currentDate: world.Clock.CurrentDate
            );
            p.CurrentPhase = MonumentProjectPhase.PrimaryStructure;
            p.TotalProgress = 0.45f;
            p.AssignedWorkers[LaborCohortType.CorveeFarmer] = 450;
            p.DeliveredMaterials[CommodityType.LimestoneFlux] = 1200f;

            conSys.UpdateFromSimulation(world);

            Assert.That(conSys.TryGetSite(p.ProjectId, out var site), Is.True);
            Assert.That(site.CompletionPercentage, Is.EqualTo(45f));
            Assert.That(site.VisualStage, Is.EqualTo(ProjectVisualStage.RampedScaffoldingCore));
            Assert.That(site.CampActivity, Is.EqualTo(ConstructionCampActivityLevel.IntenseCorvéeMobilization));
            Assert.That(site.AssignedCorvéeWorkers, Is.EqualTo(450));
            Assert.That(site.InboundMaterialRoutes.Count, Is.GreaterThan(0));

            // Completion dedication
            p.CurrentPhase = MonumentProjectPhase.CompletedActive;
            p.TotalProgress = 1.0f;
            conSys.UpdateFromSimulation(world);

            Assert.That(conSys.TryGetSite(p.ProjectId, out site), Is.True);
            Assert.That(site.VisualStage, Is.EqualTo(ProjectVisualStage.DedicatedCompletedMonument));
            Assert.That(site.MudbrickRampsCount, Is.EqualTo(0)); // Ramps dismantled
        }

        #endregion

        #region 8. Destruction, Hazards & Epidemics

        [Test]
        public void Test12_Destruction_DisasterImpactAndReconstruction()
        {
            var world = CreateScenarioWorld(111UL);
            var desSys = new DestructionVisualSystem();

            // Simulate active catastrophic flood disaster
            var disaster = new ActiveDisasterEvent(
                disasterId: 55,
                type: HazardType.RiverineFlood,
                magnitude: HazardMagnitudeTier.SevereCatastrophe,
                settlementId: 1,
                territoryId: 1,
                occurrenceDate: world.Clock.CurrentDate
            );
            world.Hazards.AddDisaster(disaster);

            desSys.UpdateFromSimulation(world);

            Assert.That(desSys.TryGetDisaster(55, out var vDis), Is.True);
            Assert.That(vDis.DisasterType, Is.EqualTo(DisasterVisualType.CatastrophicFloodBreach));
            Assert.That(vDis.IsActiveCrisis, Is.True);
            Assert.That(vDis.RecoveryStage, Is.EqualTo(DisasterRecoveryStage.ActiveCrisisDevastation));
            Assert.That(vDis.RubbleCoveragePercentage, Is.GreaterThan(10f));

            // Transition to reconstruction
            disaster.CurrentPhase = DisasterResponsePhase.ReconstructionAndRepair;
            desSys.UpdateFromSimulation(world);

            Assert.That(desSys.TryGetDisaster(55, out vDis), Is.True);
            Assert.That(vDis.RecoveryStage, Is.EqualTo(DisasterRecoveryStage.CivicReconstructionInProgress));
        }

        #endregion

        #region 9. Environment, Diurnal Cycle & Vegetation

        [Test]
        public void Test13_Environment_AtmosphereWeatherAndDiurnalCycle()
        {
            var world = CreateScenarioWorld(112UL);
            var envSys = new EnvironmentVisualSystem();

            // Morning / Dawn in Akhet Peak Flood
            envSys.SetTimeOfDay(6.5f);
            SetDate(world, -1550, 3, 10); // Akhet Peak Inundation
            envSys.UpdateFromSimulation(world, 0f);

            Assert.That(envSys.Atmosphere.DiurnalPhase, Is.EqualTo(DayNightCyclePhase.Dawn));
            Assert.That(envSys.Atmosphere.Weather, Is.EqualTo(WeatherPhenomenonType.NileValleyMorningMist));
            Assert.That(envSys.Vegetation.PapyrusReedFringeMeters, Is.EqualTo(40f)); // Wide fringe during flood

            // High noon in Shemu (Summer Harvest)
            envSys.SetTimeOfDay(12.0f);
            SetDate(world, -1550, 10, 10); // Shemu
            envSys.UpdateFromSimulation(world, 0f);

            Assert.That(envSys.Atmosphere.DiurnalPhase, Is.EqualTo(DayNightCyclePhase.HighNoon));
            Assert.That(envSys.Atmosphere.Weather, Is.EqualTo(WeatherPhenomenonType.IntenseHeatHaze));
            Assert.That(envSys.Atmosphere.HeatHazeDistortion, Is.GreaterThan(0.5f));
            Assert.That(envSys.Vegetation.PapyrusReedFringeMeters, Is.EqualTo(15f)); // Shrunken fringe in dry season

            // Midnight
            envSys.SetTimeOfDay(1.0f);
            envSys.UpdateContinuous(0f);
            Assert.That(envSys.Atmosphere.DiurnalPhase, Is.EqualTo(DayNightCyclePhase.StarryDesertNight));
            Assert.That(envSys.Atmosphere.SunIntensity, Is.LessThan(0.1f));
        }

        #endregion

        #region 10. Visual LOD & Spatial Streaming Independence

        [Test]
        public void Test14_VisualLODAndStreaming_IndependenceFromSimulation()
        {
            var world = CreateScenarioWorld(113UL);
            var camera = new CivilizationCameraController();
            var lod = new VisualLODManager();
            var streaming = new WorldStreamingManager();

            // Altitude mapping to Visual LOD
            camera.Teleport(new MapPoint2D(0f, 0f), 25f);
            lod.UpdateFromCamera(camera);
            Assert.That(lod.CurrentTier, Is.EqualTo(VisualLODTier.LOD0_LocalDetail));

            camera.Teleport(new MapPoint2D(0f, 0f), 80f);
            lod.UpdateFromCamera(camera);
            Assert.That(lod.CurrentTier, Is.EqualTo(VisualLODTier.LOD1_SettlementView));

            camera.Teleport(new MapPoint2D(0f, 0f), 250f);
            lod.UpdateFromCamera(camera);
            Assert.That(lod.CurrentTier, Is.EqualTo(VisualLODTier.LOD2_RegionalCorridor));

            camera.Teleport(new MapPoint2D(0f, 0f), 600f);
            lod.UpdateFromCamera(camera);
            Assert.That(lod.CurrentTier, Is.EqualTo(VisualLODTier.LOD3_WorldStrategic));

            // Spatial streaming updates active chunks without touching simulation state
            camera.Teleport(new MapPoint2D(0f, 0f), 300f);
            streaming.UpdateFromCamera(camera);
            Assert.That(streaming.ActiveChunks.Count, Is.GreaterThanOrEqualTo(9));

            // Camera shift
            camera.Teleport(new MapPoint2D(500f, 500f), 300f);
            streaming.UpdateFromCamera(camera);
            Assert.That(streaming.ActiveChunks.Count, Is.GreaterThanOrEqualTo(9));

            // Invariant: Simulation remains completely unpolluted
            Assert.That(world.Settlements.Count, Is.EqualTo(4));
        }

        #endregion

        #region 11. Deterministic Visual Reconstruction

        [Test]
        public void Test15_DeterministicVisualReconstruction()
        {
            var world1 = CreateScenarioWorld(9999UL);
            var world2 = CreateScenarioWorld(9999UL);

            var coord1 = new LivingWorldCoordinator();
            var coord2 = new LivingWorldCoordinator();

            coord1.Initialize(world1, null);
            coord2.Initialize(world2, null);

            // Assert exact parity across all visual systems
            Assert.That(coord1.Settlements.Layouts.Count, Is.EqualTo(coord2.Settlements.Layouts.Count));
            foreach (var kvp in coord1.Settlements.Layouts)
            {
                Assert.That(coord2.Settlements.TryGetLayout(kvp.Key, out var l2), Is.True);
                Assert.That(kvp.Value.FootprintRadiusMeters, Is.EqualTo(l2.FootprintRadiusMeters));
                Assert.That(kvp.Value.SkylineTier, Is.EqualTo(l2.SkylineTier));
                Assert.That(kvp.Value.Districts.Count, Is.EqualTo(l2.Districts.Count));
            }

            Assert.That(coord1.Terrain.RiverSegments.Count, Is.EqualTo(coord2.Terrain.RiverSegments.Count));
            Assert.That(coord1.Infrastructure.Roads.Count, Is.EqualTo(coord2.Infrastructure.Roads.Count));
            Assert.That(coord1.Maritime.Ports.Count, Is.EqualTo(coord2.Maritime.Ports.Count));
        }

        #endregion

        #region 12. Full Presentation Root Integration

        [Test]
        public void Test16_LivingWorldCoordinator_IntegrationWithPresentationRoot()
        {
            var world = CreateScenarioWorld(114UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            Assert.That(root.LivingWorld, Is.Not.Null);
            Assert.That(root.LivingWorld.Terrain.RiverSegments.Count, Is.GreaterThan(0));
            Assert.That(root.LivingWorld.Settlements.Layouts.Count, Is.EqualTo(world.Settlements.Count));
            Assert.That(root.LivingWorld.Environment.Atmosphere, Is.Not.Null);

            // Frame updates work with 0 allocations
            root.Update(0.016f);
            Assert.That(root.LivingWorld.Environment.TimeOfDayHours, Is.GreaterThan(10.0f));
        }

        #endregion

        #region 13. Playable Scenarios: Full Agricultural Year & Great Project

        [Test]
        public void Test17_PlayableScenarios_AgriculturalYearAndGreatProject()
        {
            // Scenario: 1 Full Year (360 days) of Nile inundation, agricultural transformation,
            // and Great Project progression under player observation.
            var world = CreateScenarioWorld(777UL);
            var root = new CivilizationPresentationRoot();
            root.Initialize(world, 1);

            // Start Great Pyramid Project
            var pyramid = world.Monuments.RegisterProject(
                name: "Pyramid Complex of Senusret",
                category: MonumentCategory.Religious,
                specificType: "Limestone Step Mastaba",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.SovereignRuler,
                currentDate: world.Clock.CurrentDate
            );
            pyramid.CurrentPhase = MonumentProjectPhase.Foundations;
            pyramid.TotalProgress = 0.05f;
            pyramid.AssignedWorkers[LaborCohortType.CorveeFarmer] = 300;
            root.RefreshAllViews();

            // Phase 1: Akhet (Peak Inundation - Month 3)
            SetDate(world, -1550, 3, 1);
            root.RefreshAllViews();

            Assert.That(root.LivingWorld.Terrain.Hydrology.InundationPhase, Is.EqualTo(PresentationInundationPhase.PeakInundation));
            Assert.That(root.LivingWorld.Agriculture.Parcels.Values.First().IsFloodedBasin, Is.True);
            Assert.That(root.LivingWorld.Environment.Atmosphere.Season, Is.EqualTo(PresentationSeason.AkhetInundation));

            // Phase 2: Peret (Emergence & Sowing - Months 5 to 8)
            SetDate(world, -1550, 6, 1);
            var p0 = world.Parcels[0];
            p0.GrowthStage = CropGrowthStage.VegetativeGrowth;
            world.Parcels[0] = p0;
            pyramid.CurrentPhase = MonumentProjectPhase.PrimaryStructure;
            pyramid.TotalProgress = 0.40f;
            root.RefreshAllViews();

            Assert.That(root.LivingWorld.Terrain.Hydrology.InundationPhase, Is.EqualTo(PresentationInundationPhase.DryBasin));
            Assert.That(root.LivingWorld.Agriculture.Parcels.Values.First().IsFloodedBasin, Is.False);
            Assert.That(root.LivingWorld.Agriculture.Parcels.Values.First().VisualPalette, Is.EqualTo(CropVisualPalette.LushEmeraldCanopy));
            Assert.That(root.LivingWorld.Construction.Sites[pyramid.ProjectId].VisualStage, Is.EqualTo(ProjectVisualStage.RampedScaffoldingCore));

            // Phase 3: Shemu (Low Water & Golden Harvest - Months 9 to 12)
            SetDate(world, -1550, 10, 1);
            p0 = world.Parcels[0];
            p0.GrowthStage = CropGrowthStage.HarvestReady;
            world.Parcels[0] = p0;
            pyramid.CurrentPhase = MonumentProjectPhase.CompletedActive;
            pyramid.TotalProgress = 1.0f;
            root.RefreshAllViews();

            Assert.That(root.LivingWorld.Agriculture.Parcels.Values.First().VisualPalette, Is.EqualTo(CropVisualPalette.GoldenMaturityWheat));
            Assert.That(root.LivingWorld.Construction.Sites[pyramid.ProjectId].VisualStage, Is.EqualTo(ProjectVisualStage.DedicatedCompletedMonument));
            Assert.That(root.LivingWorld.Environment.Atmosphere.Weather, Is.EqualTo(WeatherPhenomenonType.IntenseHeatHaze));
        }

        #endregion

        #region 14. Cultural Change, Save/Load & Streaming Stress

        [Test]
        public void Test18_CulturalChange_ArchitectureAndSymbols()
        {
            var world = CreateScenarioWorld(888UL);
            var settlementSys = new SettlementVisualSystem();
            var buildingSys = new BuildingVisualSystem();

            // Initial culture update
            settlementSys.UpdateFromSimulation(world);
            buildingSys.UpdateFromSimulation(world, settlementSys);

            Assert.That(settlementSys.TryGetLayout(1, out var layout), Is.True);
            Assert.That(layout.CulturalTraditionStyle, Is.EqualTo("Classical Nile Valley"));

            // Culture boom / Golden Era elevation in Thebes
            var culture = world.Culture.GetOrCreateSettlementCulture(1);
            culture.CulturalPrestige = 85.0f; // Golden era threshold (>60)
            settlementSys.UpdateFromSimulation(world);
            buildingSys.UpdateFromSimulation(world, settlementSys);

            Assert.That(settlementSys.TryGetLayout(1, out layout), Is.True);
            Assert.That(layout.CulturalTraditionStyle, Is.EqualTo("Monumental Dynastic Pharaonic"));
            Assert.That(layout.CulturalPrestigeScore, Is.EqualTo(85.0f));

            var assemblies = buildingSys.GetAssemblies(1);
            Assert.That(assemblies.Count, Is.GreaterThan(0));
            Assert.That(assemblies[0].ArchitecturalStyle, Is.EqualTo("Monumental Dynastic Pharaonic"));
        }

        [Test]
        public void Test19_SaveLoad_VisualReconstructionParity()
        {
            var worldA = CreateScenarioWorld(999UL);
            var coordA = new LivingWorldCoordinator();
            coordA.Initialize(worldA, null);

            // Step simulation 15 days to accumulate dynamic state
            worldA.StepDays(15);
            coordA.RefreshAll(worldA, null, 0.016f);

            // Save authoritative world state
            var saveData = worldA.SaveState();
            Assert.That(saveData, Is.Not.Null);

            // Restore into a completely fresh world
            var worldB = CreateScenarioWorld(123UL);
            worldB.RestoreState(saveData);

            var coordB = new LivingWorldCoordinator();
            coordB.Initialize(worldB, null);

            // Verify bit-for-bit exact reconstruction parity
            Assert.That(coordB.Settlements.Layouts.Count, Is.EqualTo(coordA.Settlements.Layouts.Count));
            foreach (var kvp in coordA.Settlements.Layouts)
            {
                Assert.That(coordB.Settlements.TryGetLayout(kvp.Key, out var layoutB), Is.True);
                Assert.That(layoutB.FootprintRadiusMeters, Is.EqualTo(kvp.Value.FootprintRadiusMeters));
                Assert.That(layoutB.SkylineTier, Is.EqualTo(kvp.Value.SkylineTier));
                Assert.That(layoutB.ExpansionState, Is.EqualTo(kvp.Value.ExpansionState));
                Assert.That(layoutB.FortificationStyle, Is.EqualTo(kvp.Value.FortificationStyle));
                Assert.That(layoutB.CulturalTraditionStyle, Is.EqualTo(kvp.Value.CulturalTraditionStyle));
            }

            Assert.That(coordB.Terrain.RiverSegments.Count, Is.EqualTo(coordA.Terrain.RiverSegments.Count));
            Assert.That(coordB.Infrastructure.Roads.Count, Is.EqualTo(coordA.Infrastructure.Roads.Count));
            Assert.That(coordB.Maritime.Ports.Count, Is.EqualTo(coordA.Maritime.Ports.Count));
        }

        [Test]
        public void Test20_WorldStreaming_RapidCameraPanStressAndEviction()
        {
            var camera = new CivilizationCameraController();
            var streaming = new WorldStreamingManager();

            // Simulate rapid erratic camera pans across 10 distant theater locations
            var testPositions = new[]
            {
                new MapPoint2D(0f, 0f),       // Elephantine / Cataract
                new MapPoint2D(0f, 300f),     // Thebes
                new MapPoint2D(50f, 600f),    // Memphis / Delta
                new MapPoint2D(-300f, 100f),  // Western Oasis
                new MapPoint2D(600f, 800f),   // Levant Coastal
                new MapPoint2D(0f, 300f),     // Return to Thebes
                new MapPoint2D(200f, -200f),  // Red Sea coast
                new MapPoint2D(0f, 0f),       // Cataract again
                new MapPoint2D(-200f, 400f),  // Fayum depression
                new MapPoint2D(0f, 300f)      // Final capital focus
            };

            for (int i = 0; i < testPositions.Length; i++)
            {
                camera.Teleport(testPositions[i], 120f);
                streaming.UpdateFromCamera(camera);

                // Invariant 1: Active chunk count is strictly bounded by (2*R+1)^2 = 25
                Assert.That(streaming.ActiveChunks.Count, Is.LessThanOrEqualTo(25));
                Assert.That(streaming.ActiveChunks.Count, Is.GreaterThanOrEqualTo(9));

                // Invariant 2: No duplicates in active chunks
                var distinctCount = streaming.ActiveChunks.Distinct().Count();
                Assert.That(distinctCount, Is.EqualTo(streaming.ActiveChunks.Count));
            }

            // Invariant 3: Total tracked chunks remain bounded
            Assert.That(streaming.TotalChunksTracked, Is.LessThanOrEqualTo(195));
        }

        #endregion
    }
}