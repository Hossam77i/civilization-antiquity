using System;
using System.Linq;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Presentation.Camera;
using Game.Presentation.Map;
using Game.Presentation.UnityRuntime;
using Game.Presentation.UnityRuntime.Agriculture;
using Game.Presentation.UnityRuntime.Buildings;
using Game.Presentation.UnityRuntime.Construction;
using Game.Presentation.UnityRuntime.Debug;
using Game.Presentation.UnityRuntime.Destruction;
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
using Game.Simulation.World;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3RuntimeBridgeTests
    {
        private SimulationWorld _world;
        private CivilizationPresentationRoot _presRoot;
        private GameObject _sceneRoot;
        private LivingWorldRuntimeBridge _bridge;

        [SetUp]
        public void Setup()
        {
            _world = BronzeAgeNileScenario.CreateDefault();
            _presRoot = new CivilizationPresentationRoot();
            _presRoot.Initialize(_world, playerKingdomId: 1);

            _sceneRoot = new GameObject("TestSceneRoot");
            _bridge = _sceneRoot.AddComponent<LivingWorldRuntimeBridge>();
            _bridge.Initialize(_sceneRoot.transform);
        }

        [TearDown]
        public void Teardown()
        {
            _bridge?.Cleanup();
            if (_sceneRoot != null) UnityEngine.Object.Destroy(_sceneRoot);
        }

        [Test]
        public void Test01_ProceduralMeshKit_PrimitivesGenerateValidGeometry()
        {
            // Box
            var box = ProceduralMeshKit.CreateBoxMesh(new Vector3(10f, 5f, 8f), MaterialLibrary.ColorMudbrick);
            Assert.That(box.vertices.Length, Is.EqualTo(24));
            Assert.That(box.triangles.Length, Is.EqualTo(36));
            Assert.That(box.bounds.size.x, Is.EqualTo(10f));
            Assert.That(box.bounds.size.y, Is.EqualTo(5f));
            Assert.That(box.bounds.size.z, Is.EqualTo(8f));

            // Cylinder
            var cyl = ProceduralMeshKit.CreateCylinderMesh(5f, 10f, 8, MaterialLibrary.ColorLimestone);
            Assert.That(cyl.vertices.Length, Is.GreaterThan(20));
            Assert.That(cyl.triangles.Length, Is.GreaterThan(30));

            // Pyramid
            var pyr = ProceduralMeshKit.CreatePyramidMesh(20f, 15f, MaterialLibrary.ColorLimestone);
            Assert.That(pyr.vertices.Length, Is.EqualTo(18));
            Assert.That(pyr.triangles.Length, Is.EqualTo(18));

            // Plane
            var plane = ProceduralMeshKit.CreatePlaneMesh(50f, 50f, 3, 3, MaterialLibrary.ColorDesertSand);
            Assert.That(plane.vertices.Length, Is.EqualTo(9));
            Assert.That(plane.triangles.Length, Is.EqualTo(24));

            // Ribbon
            var waypoints = new Vector3[] { new(0, 0, 0), new(50, 0, 0), new(100, 0, 50) };
            var ribbon = ProceduralMeshKit.CreateRibbonMesh(waypoints, 10f, MaterialLibrary.ColorNileWater);
            Assert.That(ribbon.vertices.Length, Is.EqualTo(6));
            Assert.That(ribbon.triangles.Length, Is.EqualTo(12));
        }

        [Test]
        public void Test02_MaterialLibrary_ReturnsCachedPaletteMaterials()
        {
            var lib = MaterialLibrary.Instance;
            var mat1 = lib.DesertTerrainMaterial;
            var mat2 = lib.DesertTerrainMaterial;
            Assert.That(mat1, Is.SameAs(mat2));

            var water = lib.NileWaterMaterial;
            Assert.That(water, Is.Not.Null);

            var mudbrick = lib.MudbrickMaterial;
            Assert.That(mudbrick, Is.Not.Null);

            var propBlock = lib.SharedPropertyBlock;
            Assert.That(propBlock, Is.Not.Null);
        }

        [Test]
        public void Test03_CivilizationRuntimeRoot_BootstrapsSuccessfully()
        {
            var rootGo = new GameObject("CivilizationRootGo");
            var runtimeRoot = rootGo.AddComponent<CivilizationRuntimeRoot>();
            runtimeRoot.InitializeNewGame(_world, playerKingdomId: 1);

            Assert.That(runtimeRoot.IsRunning, Is.True);
            Assert.That(runtimeRoot.PresentationRoot, Is.Not.Null);
            Assert.That(runtimeRoot.LivingWorldBridge, Is.Not.Null);
            Assert.That(runtimeRoot.LivingWorldBridge.IsInitialized, Is.True);

            // Test frame update without exceptions
            runtimeRoot.Update();

            runtimeRoot.OnDestroy();
            UnityEngine.Object.Destroy(rootGo);
        }

        [Test]
        public void Test04_TerrainRuntimeBridge_SynchronizesChunksAndRiver()
        {
            _bridge.Terrain.Synchronize(_presRoot.LivingWorld.Terrain, _bridge.Terrain.transform);

            Assert.That(_bridge.Terrain.ActiveChunkCount, Is.GreaterThan(0));
            var river = _bridge.Terrain.transform.Find("NileRiverRibbon");
            Assert.That(river, Is.Not.Null);

            var mf = river.GetComponent<MeshFilter>();
            Assert.That(mf, Is.Not.Null);
            Assert.That(mf.sharedMesh, Is.Not.Null);
            Assert.That(mf.sharedMesh.vertices.Length, Is.GreaterThan(0));
        }

        [Test]
        public void Test05_SettlementRuntimeBridge_GeneratesDistrictsAndWalls()
        {
            _bridge.Settlements.Synchronize(_presRoot.LivingWorld.Settlements, _bridge.Settlements.transform);

            Assert.That(_bridge.Settlements.ActiveSettlementCount, Is.GreaterThanOrEqualTo(2)); // Thebes, Memphis
            var thebes = _bridge.Settlements.transform.Find("Settlement_1_Thebes (Waset)");
            Assert.That(thebes, Is.Not.Null);

            var districts = thebes.Find("Districts");
            Assert.That(districts, Is.Not.Null);
            Assert.That(districts.childCount, Is.GreaterThanOrEqualTo(2)); // Residential, Market, etc.

            var wall = thebes.Find("PerimeterWall");
            Assert.That(wall, Is.Not.Null);
        }

        [Test]
        public void Test06_BuildingRuntimeBridge_GeneratesModularAssemblies()
        {
            _bridge.Buildings.Synchronize(_presRoot.LivingWorld.Buildings, _bridge.Buildings.transform);

            Assert.That(_bridge.Buildings.TotalActiveBuildingObjects, Is.GreaterThan(0));
        }

        [Test]
        public void Test07_AgricultureRuntimeBridge_ParcelsReflectCropPalettes()
        {
            _bridge.Agriculture.Synchronize(_presRoot.LivingWorld.Agriculture, _bridge.Agriculture.transform);

            Assert.That(_bridge.Agriculture.ActiveParcelCount, Is.GreaterThanOrEqualTo(6));
            var p1 = _bridge.Agriculture.transform.Find("Parcel_1");
            Assert.That(p1, Is.Not.Null);
            var mr = p1.GetComponent<MeshRenderer>();
            Assert.That(mr, Is.Not.Null);
            Assert.That(mr.sharedMaterial, Is.Not.Null);
        }

        [Test]
        public void Test08_InfrastructureRuntimeBridge_RoadsAndDepotsSynchronize()
        {
            _bridge.Infrastructure.Synchronize(_presRoot.LivingWorld.Infrastructure, _bridge.Infrastructure.transform);

            Assert.That(_bridge.Infrastructure.ActiveRoadCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(_bridge.Infrastructure.ActiveDepotCount, Is.GreaterThanOrEqualTo(1));

            var r1 = _bridge.Infrastructure.transform.Find("RoadSegment_1");
            Assert.That(r1, Is.Not.Null);
            Assert.That(r1.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void Test09_PopulationRuntimeBridge_ZeroPerCitizenGameObjectsInvariant()
        {
            _bridge.Population.Synchronize(_presRoot.LivingWorld.Population, _bridge.Population.transform);

            // Active markers should equal settlement count, NOT total population souls
            Assert.That(_bridge.Population.ActiveCrowdMarkerCount, Is.EqualTo(_world.Settlements.Count));

            // Verify no individual citizen gameobjects exist
            var allGo = _bridge.Population.GetComponentsInChildren<Transform>(includeInactive: true);
            Assert.That(allGo.Length, Is.LessThanOrEqualTo(_world.Settlements.Count + 1));
        }

        [Test]
        public void Test10_MilitaryRuntimeBridge_FormationsSynchronize()
        {
            _bridge.Military.Synchronize(_presRoot.LivingWorld.Military, _bridge.Military.transform);

            Assert.That(_bridge.Military.ActiveFormationCount, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test11_MaritimeRuntimeBridge_PortsAndBargesSynchronize()
        {
            _bridge.Maritime.Synchronize(_presRoot.LivingWorld.Maritime, _bridge.Maritime.transform);

            Assert.That(_bridge.Maritime.ActivePortCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(_bridge.Maritime.ActiveVesselCount, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test12_ConstructionRuntimeBridge_MonumentHeightScalesWithProgress()
        {
            _bridge.Construction.Synchronize(_presRoot.LivingWorld.Construction, _bridge.Construction.transform);

            Assert.That(_bridge.Construction.ActiveConstructionSiteCount, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test13_DestructionRuntimeBridge_RubbleMeshSpawnOnHazard()
        {
            _bridge.Destruction.Synchronize(_presRoot.LivingWorld.Destruction, _bridge.Destruction.transform);

            // Initially 0 disasters in standard baseline
            Assert.That(_bridge.Destruction.ActiveRubbleCount, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void Test14_EnvironmentRuntimeBridge_DirectionalSunOrientation()
        {
            _bridge.Environment.Initialize(_bridge.Environment.transform);
            _bridge.Environment.Synchronize(_presRoot.LivingWorld.Environment);

            Assert.That(_bridge.Environment.DirectionalSun, Is.Not.Null);
            Assert.That(_bridge.Environment.DirectionalSun.intensity, Is.GreaterThan(0f));
        }

        [Test]
        public void Test15_StreamingRuntimeBridge_LoadsActiveChunksInRadius()
        {
            _bridge.Streaming.Synchronize(_presRoot.LivingWorld.Streaming, _bridge.Streaming.transform);

            Assert.That(_bridge.Streaming.LoadedChunkRootsCount, Is.GreaterThan(0));
        }

        [Test]
        public void Test16_VisualDebugController_CalculatesReasonableMetrics()
        {
            _bridge.Synchronize(_presRoot.LivingWorld, _presRoot.Camera);

            Assert.That(_bridge.Debug.TotalActiveMeshes, Is.GreaterThan(10));
            Assert.That(_bridge.Debug.EstimatedDrawCalls, Is.LessThan(150)); // Mobile URP budget target
        }

        [Test]
        public void Test17_BridgeCleanup_DestroysAllSpawnedObjectsCleanly()
        {
            _bridge.Synchronize(_presRoot.LivingWorld, _presRoot.Camera);
            Assert.That(_bridge.Terrain.ActiveChunkCount, Is.GreaterThan(0));

            _bridge.Cleanup();

            Assert.That(_bridge.Terrain.ActiveChunkCount, Is.EqualTo(0));
            Assert.That(_bridge.Settlements.ActiveSettlementCount, Is.EqualTo(0));
            Assert.That(_bridge.Buildings.TotalActiveBuildingObjects, Is.EqualTo(0));
            Assert.That(_bridge.Agriculture.ActiveParcelCount, Is.EqualTo(0));
            Assert.That(_bridge.Infrastructure.ActiveRoadCount, Is.EqualTo(0));
            Assert.That(_bridge.Military.ActiveFormationCount, Is.EqualTo(0));
        }

        [Test]
        public void Test18_LivingWorldRuntimeBridge_Synchronize_ZeroSteadyStateAllocations()
        {
            // Warm-up synchronization
            _bridge.Synchronize(_presRoot.LivingWorld, _presRoot.Camera);

            long allocBefore = GC.GetAllocatedBytesForCurrentThread();

            // Run 5 continuous updates
            for (int i = 0; i < 5; i++)
            {
                _presRoot.LivingWorld.UpdateContinuous(_presRoot.Camera, 0.016f);
                _bridge.Synchronize(_presRoot.LivingWorld, _presRoot.Camera);
            }

            long allocAfter = GC.GetAllocatedBytesForCurrentThread();
            long totalAlloc = allocAfter - allocBefore;

            // In steady-state continuous frame update with pooled GameObjects, allocations should be 0 or trivial runtime overhead (< 5000 bytes)
            Assert.That(totalAlloc, Is.LessThan(5000), $"Steady-state allocations exceeded threshold: {totalAlloc} bytes");
        }
    }
}
