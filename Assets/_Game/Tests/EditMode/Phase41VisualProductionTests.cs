using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Game.Civics;
using Game.Presentation.Camera;
using Game.Presentation.Map;
using Game.Presentation.UnityRuntime;
using Game.Presentation.UnityRuntime.Agriculture;
using Game.Presentation.UnityRuntime.Buildings;
using Game.Presentation.UnityRuntime.Construction;
using Game.Presentation.UnityRuntime.Environment;
using Game.Presentation.UnityRuntime.Infrastructure;
using Game.Presentation.UnityRuntime.LOD;
using Game.Presentation.UnityRuntime.Maritime;
using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Military;
using Game.Presentation.UnityRuntime.Population;
using Game.Presentation.UnityRuntime.Rendering;
using Game.Presentation.UnityRuntime.Settlements;
using Game.Presentation.UnityRuntime.Streaming;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.Views;
using Game.Presentation.World;
using Game.Presentation.World.Agriculture;
using Game.Presentation.World.Buildings;
using Game.Presentation.World.Construction;
using Game.Presentation.World.Environment;
using Game.Presentation.World.Infrastructure;
using Game.Presentation.World.LOD;
using Game.Presentation.World.Maritime;
using Game.Presentation.World.Military;
using Game.Presentation.World.Population;
using Game.Presentation.World.Settlements;
using Game.Presentation.World.Streaming;
using Game.Presentation.World.Terrain;
using Game.Simulation.World;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase41VisualProductionTests
    {
        private SimulationWorld _world;
        private CivilizationPresentationRoot _presentation;
        private GameObject _sceneRoot;
        private LivingWorldRuntimeBridge _bridge;

        [SetUp]
        public void SetUp()
        {
            _world = BronzeAgeNileScenario.CreateDefault(4242UL);
            Game.Content.BronzeAgeNileContent.LoadIntoWorld(_world);

            _presentation = new CivilizationPresentationRoot();
            _presentation.Initialize(_world, 1);

            _sceneRoot = new GameObject("TestSceneRoot");
            _bridge = _sceneRoot.AddComponent<LivingWorldRuntimeBridge>();
            _bridge.Initialize(_sceneRoot.transform);
        }

        [TearDown]
        public void TearDown()
        {
            _bridge?.Cleanup();
            if (_sceneRoot != null) Object.Destroy(_sceneRoot);
        }

        #region Gate 1: Art Direction & Palette Integrity

        [Test]
        public void Gate01_MaterialLibrary_ProvidesHistoricalBronzeAgePalette()
        {
            var lib = MaterialLibrary.Instance;
            Assert.That(lib.DesertTerrainMaterial, Is.Not.Null);
            Assert.That(lib.NileWaterMaterial, Is.Not.Null);
            Assert.That(lib.MudbrickMaterial, Is.Not.Null);
            Assert.That(lib.LimestoneMaterial, Is.Not.Null);
            Assert.That(lib.SandstoneMaterial, Is.Not.Null);
            Assert.That(lib.GraniteMaterial, Is.Not.Null);
            Assert.That(lib.CropGreenMaterial, Is.Not.Null);
            Assert.That(lib.CropHarvestMaterial, Is.Not.Null);
            Assert.That(lib.CropStressedMaterial, Is.Not.Null);
            Assert.That(lib.BronzeMaterial, Is.Not.Null);
            Assert.That(lib.WoodMaterial, Is.Not.Null);
            Assert.That(lib.PlasterWhiteMaterial, Is.Not.Null);
        }

        #endregion

        #region Gate 2: Terrain Presentation Upgraded

        [Test]
        public void Gate02_TerrainRuntimeBridge_SynchronizesElevationAndChunks()
        {
            _bridge.Terrain.Synchronize(_presentation.LivingWorld.Terrain, _bridge.Terrain.transform);
            Assert.That(_bridge.Terrain.ActiveChunkCount, Is.GreaterThan(0));

            // Verify chunks exist and are non-null
            var firstChunk = _bridge.Terrain.transform.Find("Chunk_0_0");
            Assert.That(firstChunk, Is.Not.Null);
        }

        #endregion

        #region Gate 3: Nile Production Rendering

        [Test]
        public void Gate03_NileRiverRibbon_RespondsToSeasonalInundation()
        {
            var terrainSystem = _presentation.LivingWorld.Terrain;
            _bridge.Terrain.Synchronize(terrainSystem, _bridge.Terrain.transform);

            var riverGo = _bridge.Terrain.transform.Find("NileRiverRibbon");
            Assert.That(riverGo, Is.Not.Null);

            // Simulate peak flood in terrain system
            terrainSystem.Hydrology.InundationPhase = PresentationInundationPhase.PeakInundation;
            terrainSystem.Hydrology.FloodSurgeLevel = 1.0f;
            terrainSystem.Hydrology.RiverWidthMultiplier = 2.4f;

            _bridge.Terrain.Synchronize(terrainSystem, _bridge.Terrain.transform);
            Assert.That(riverGo.transform.localScale.x, Is.EqualTo(2.4f).Within(0.01f));
            Assert.That(riverGo.transform.position.y, Is.GreaterThan(0.4f));
        }

        #endregion

        #region Gate 4: Agriculture Visually Evolves

        [Test]
        public void Gate04_AgricultureRuntimeBridge_RendersCropPalettesAndCanals()
        {
            var agSystem = _presentation.LivingWorld.Agriculture;
            _bridge.Agriculture.Synchronize(agSystem, _bridge.Agriculture.transform);
            Assert.That(_bridge.Agriculture.ActiveParcelCount, Is.GreaterThan(0));

            var parcelGo = _bridge.Agriculture.transform.Find("Parcel_1");
            Assert.That(parcelGo, Is.Not.Null);
            var mr = parcelGo.GetComponent<MeshRenderer>();
            Assert.That(mr.sharedMaterial, Is.Not.Null);
        }

        #endregion

        #region Gate 5: Settlements Have Coherent Visual Identity

        [Test]
        public void Gate05_SettlementRuntimeBridge_GeneratesDistrictsAndWalls()
        {
            var setSystem = _presentation.LivingWorld.Settlements;
            _bridge.Settlements.Synchronize(setSystem, _bridge.Settlements.transform);
            Assert.That(_bridge.Settlements.ActiveSettlementCount, Is.GreaterThan(0));

            // Check Thebes (Capital Settlement #1)
            var thebesGo = _bridge.Settlements.transform.Find("Settlement_1_Thebes (Waset)");
            Assert.That(thebesGo, Is.Not.Null);
            var districts = thebesGo.Find("Districts");
            Assert.That(districts, Is.Not.Null);
            Assert.That(districts.childCount, Is.GreaterThan(0));
        }

        #endregion

        #region Gate 6: Buildings Use Modular Production Assets

        [Test]
        public void Gate06_BuildingRuntimeBridge_InstantiatesSpecializedMeshes()
        {
            var bldgSystem = _presentation.LivingWorld.Buildings;
            _bridge.Buildings.Synchronize(bldgSystem, _bridge.Buildings.transform);
            Assert.That(_bridge.Buildings.TotalActiveBuildingObjects, Is.GreaterThan(0));

            // Check that building GameObjects have valid mesh filters
            var childBuilding = _bridge.Buildings.transform.GetChild(0);
            Assert.That(childBuilding, Is.Not.Null);
            var mf = childBuilding.GetComponent<MeshFilter>();
            Assert.That(mf, Is.Not.Null);
            Assert.That(mf.sharedMesh, Is.Not.Null);
            Assert.That(mf.sharedMesh.vertexCount, Is.GreaterThan(0));
        }

        #endregion

        #region Gate 7: Vegetation System Operational

        [Test]
        public void Gate07_VegetationRuntimeBridge_SpawnsPalmsReedsAndAcacias()
        {
            var envSystem = _presentation.LivingWorld.Environment;
            envSystem.UpdateFromSimulation(_world, 0.1f);

            _bridge.Vegetation.Synchronize(envSystem.Vegetation, _bridge.Vegetation.transform);
            Assert.That(_bridge.Vegetation.ActiveClusterCount, Is.GreaterThan(0));

            // Test distance LOD culling on desert scrub
            _bridge.Vegetation.ApplyLOD(450f);
            var scrub = _bridge.Vegetation.transform.Find("VegetationCluster_14_AcaciaDesertScrub");
            if (scrub != null)
            {
                Assert.That(scrub.gameObject.activeSelf, Is.False);
            }
        }

        #endregion

        #region Gate 8: Population Activity Visible

        [Test]
        public void Gate08_PopulationRuntimeBridge_RendersCrowdAndActivityTokens()
        {
            var popSystem = _presentation.LivingWorld.Population;
            _bridge.Population.Synchronize(popSystem, _bridge.Population.transform);
            Assert.That(_bridge.Population.ActiveCrowdMarkerCount, Is.GreaterThan(0));

            var crowdGo = _bridge.Population.transform.Find("CrowdDensity_Settlement_1");
            Assert.That(crowdGo, Is.Not.Null);
            var mf = crowdGo.GetComponent<MeshFilter>();
            Assert.That(mf, Is.Not.Null);
            Assert.That(mf.sharedMesh.name, Is.EqualTo("StylizedCrowdActivity"));
            Assert.That(mf.sharedMesh.vertexCount, Is.GreaterThan(0));
        }

        #endregion

        #region Gate 9: Military Representation Operational

        [Test]
        public void Gate09_MilitaryRuntimeBridge_RendersTokensAndCohesion()
        {
            var milSystem = _presentation.LivingWorld.Military;
            _bridge.Military.Synchronize(milSystem, _bridge.Military.transform);

            if (milSystem.Formations.Count > 0)
            {
                Assert.That(_bridge.Military.ActiveFormationCount, Is.GreaterThan(0));
                var formGo = _bridge.Military.transform.GetChild(0);
                Assert.That(formGo, Is.Not.Null);
                var mf = formGo.GetComponent<MeshFilter>();
                Assert.That(mf.sharedMesh, Is.Not.Null);
                Assert.That(mf.sharedMesh.name, Does.StartWith("Stylized"));
            }
        }

        #endregion

        #region Gate 10: Trade & Maritime Activity Visible

        [Test]
        public void Gate10_MaritimeRuntimeBridge_RendersQuaysAndRiverBarques()
        {
            var maritimeSystem = _presentation.LivingWorld.Maritime;
            _bridge.Maritime.Synchronize(maritimeSystem, _bridge.Maritime.transform);
            Assert.That(_bridge.Maritime.ActivePortCount, Is.GreaterThan(0));

            var portGo = _bridge.Maritime.transform.Find("Port_1");
            Assert.That(portGo, Is.Not.Null);
            var mf = portGo.GetComponent<MeshFilter>();
            Assert.That(mf.sharedMesh.name, Is.EqualTo("StylizedDockQuay"));
        }

        #endregion

        #region Gate 11: Construction Progress Visible

        [Test]
        public void Gate11_ConstructionRuntimeBridge_RendersScaffoldingAndPiles()
        {
            var constrSystem = _presentation.LivingWorld.Construction;
            foreach (var s in constrSystem.Sites.Values)
            {
                s.VisualStage = ProjectVisualStage.RisingSuperstructure;
                break;
            }

            _bridge.Construction.Synchronize(constrSystem, _bridge.Construction.transform);

            if (constrSystem.Sites.Count > 0)
            {
                Assert.That(_bridge.Construction.ActiveConstructionSiteCount, Is.GreaterThan(0));
                var siteGo = _bridge.Construction.transform.GetChild(0);
                Assert.That(siteGo, Is.Not.Null);
                var scaffold = siteGo.Find("ScaffoldingAndPiles");
                Assert.That(scaffold, Is.Not.Null);
            }
        }

        #endregion

        #region Gate 12: Environmental VFX Operational

        [Test]
        public void Gate12_VfxRuntimeBridge_MaintainsDustWispsAndKilnSmoke()
        {
            _bridge.VFX.Initialize(_bridge.VFX.transform);
            Assert.That(_bridge.VFX.ActiveVfxCount, Is.GreaterThan(0));

            // Verify update does not crash
            _bridge.VFX.Synchronize(_presentation.LivingWorld.Environment, 0.033f);
        }

        #endregion

        #region Gate 13: Lighting & Time-of-Day Operational

        [Test]
        public void Gate13_EnvironmentRuntimeBridge_TransitionsDiurnalPhases()
        {
            var envSystem = _presentation.LivingWorld.Environment;

            // Dawn
            envSystem.SetTimeOfDay(6.5f);
            _bridge.Environment.Synchronize(envSystem);
            Assert.That(_bridge.Environment.DirectionalSun.intensity, Is.EqualTo(0.65f).Within(0.05f));

            // High Noon
            envSystem.SetTimeOfDay(12.5f);
            _bridge.Environment.Synchronize(envSystem);
            Assert.That(_bridge.Environment.DirectionalSun.intensity, Is.EqualTo(1.35f).Within(0.05f));

            // Night
            envSystem.SetTimeOfDay(23.0f);
            _bridge.Environment.Synchronize(envSystem);
            Assert.That(_bridge.Environment.DirectionalSun.intensity, Is.EqualTo(0.08f).Within(0.05f));
        }

        #endregion

        #region Gate 14: LOD and Spatial Streaming

        [Test]
        public void Gate14_StreamingAndLOD_CoordinatesChunkActivation()
        {
            var streamSystem = _presentation.LivingWorld.Streaming;
            _bridge.Streaming.Synchronize(streamSystem, _bridge.Streaming.transform);
            Assert.That(_bridge.Streaming.LoadedChunkRootsCount, Is.GreaterThan(0));

            var lodSystem = _presentation.LivingWorld.LOD;
            _bridge.LOD.Synchronize(lodSystem);
            Assert.That(_bridge.LOD.CurrentTier, Is.EqualTo(lodSystem.CurrentTier));
        }

        #endregion

        #region Gate 15: Map Overlays Presentation

        [Test]
        public void Gate15_MapLayerManager_CompilesCompositeVisualData()
        {
            var mapMgr = _presentation.MapLayers;
            mapMgr.EnableLayer(MapLayerType.Population);
            mapMgr.EnableLayer(MapLayerType.Trade);

            var composite = mapMgr.GenerateCompositeVisualData(_world);
            Assert.That(composite, Is.Not.Null);
            Assert.That(composite.Settlements.Count, Is.GreaterThan(0));
            Assert.That(composite.TradeRoutes.Count, Is.GreaterThan(0));
        }

        #endregion

        #region Gate 16: Procedural Mesh Kit Vertex Validity

        [Test]
        public void Gate16_ProceduralMeshKit_AllMeshesPassIntegrityChecks()
        {
            var dwelling = ProceduralMeshKit.CreateMudbrickDwellingMesh(12f, 5f, 12f);
            Assert.That(dwelling.vertexCount, Is.GreaterThan(0));

            var granary = ProceduralMeshKit.CreateGranaryComplexMesh(10f, 8f, 3);
            Assert.That(granary.vertexCount, Is.GreaterThan(0));

            var obelisk = ProceduralMeshKit.CreateObeliskMesh(3f, 22f);
            Assert.That(obelisk.vertexCount, Is.EqualTo(9));

            var workshop = ProceduralMeshKit.CreateWorkshopMesh("BronzeFoundry");
            Assert.That(workshop.vertexCount, Is.GreaterThan(0));

            var fort = ProceduralMeshKit.CreateBarracksFortMesh(15f, 6f);
            Assert.That(fort.vertexCount, Is.GreaterThan(0));

            var watchtower = ProceduralMeshKit.CreateWatchtowerMesh(4f, 14f);
            Assert.That(watchtower.vertexCount, Is.GreaterThan(0));

            var quay = ProceduralMeshKit.CreateDockQuayMesh(25f, 10f);
            Assert.That(quay.vertexCount, Is.GreaterThan(0));

            var barque = ProceduralMeshKit.CreateRiverCargoBarqueMesh(16f, 5f);
            Assert.That(barque.vertexCount, Is.GreaterThan(0));

            var chariot = ProceduralMeshKit.CreateChariotMesh();
            Assert.That(chariot.vertexCount, Is.GreaterThan(0));

            var infantry = ProceduralMeshKit.CreateInfantryTokenMesh(new Color32(255, 255, 255, 255));
            Assert.That(infantry.vertexCount, Is.GreaterThan(0));

            var archer = ProceduralMeshKit.CreateArcherTokenMesh(new Color32(255, 255, 255, 255));
            Assert.That(archer.vertexCount, Is.GreaterThan(0));

            var canalLock = ProceduralMeshKit.CreateCanalLockMesh(10f, 4f);
            Assert.That(canalLock.vertexCount, Is.GreaterThan(0));

            var scaffold = ProceduralMeshKit.CreateScaffoldingMesh(15f, 12f);
            Assert.That(scaffold.vertexCount, Is.GreaterThan(0));

            var stonePile = ProceduralMeshKit.CreateStoneBlockPileMesh();
            Assert.That(stonePile.vertexCount, Is.GreaterThan(0));

            var acacia = ProceduralMeshKit.CreateAcaciaScrubMesh();
            Assert.That(acacia.vertexCount, Is.GreaterThan(0));

            var reeds = ProceduralMeshKit.CreateRiverReedClumpMesh();
            Assert.That(reeds.vertexCount, Is.GreaterThan(0));
        }

        #endregion

        #region Gate 17: End-to-End Visual Synchronization Cycle

        [Test]
        public void Gate17_LivingWorldRuntimeBridge_SynchronizesEntireLivingWorld()
        {
            _bridge.Synchronize(_presentation.LivingWorld, _presentation.Camera);

            Assert.That(_bridge.IsInitialized, Is.True);
            Assert.That(_bridge.Terrain.ActiveChunkCount, Is.GreaterThan(0));
            Assert.That(_bridge.Settlements.ActiveSettlementCount, Is.GreaterThan(0));
            Assert.That(_bridge.Buildings.TotalActiveBuildingObjects, Is.GreaterThan(0));
            Assert.That(_bridge.Agriculture.ActiveParcelCount, Is.GreaterThan(0));
            Assert.That(_bridge.Infrastructure.ActiveRoadCount, Is.GreaterThan(0));
            Assert.That(_bridge.Population.ActiveCrowdMarkerCount, Is.GreaterThan(0));
            Assert.That(_bridge.Maritime.ActivePortCount, Is.GreaterThan(0));
            Assert.That(_bridge.Vegetation.ActiveClusterCount, Is.GreaterThan(0));
            Assert.That(_bridge.VFX.ActiveVfxCount, Is.GreaterThan(0));
        }

        #endregion

        #region Gate 18: Performance & Zero Allocation Invariant

        [Test]
        public void Gate18_VisualSynchronization_ZeroManagedAllocationsInSteadyState()
        {
            // Warm up
            for (int w = 0; w < 3; w++)
            {
                _bridge.Synchronize(_presentation.LivingWorld, _presentation.Camera);
            }
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();

            long allocBefore = System.GC.GetAllocatedBytesForCurrentThread();

            // Run 50 synchronization passes
            for (int i = 0; i < 50; i++)
            {
                _bridge.Synchronize(_presentation.LivingWorld, _presentation.Camera);
            }

            long allocAfter = System.GC.GetAllocatedBytesForCurrentThread();
            long totalAlloc = allocAfter - allocBefore;

            // Zero or negligible steady-state allocation during presentation sync
            Assert.That(totalAlloc, Is.LessThan(4096), $"Steady-state visual sync allocated {totalAlloc} bytes");
        }

        #endregion
    }
}
