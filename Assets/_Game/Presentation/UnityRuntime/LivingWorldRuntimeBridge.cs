using Game.Presentation.Camera;
using Game.Presentation.UnityRuntime.Agriculture;
using Game.Presentation.UnityRuntime.Buildings;
using Game.Presentation.UnityRuntime.Construction;
using Game.Presentation.UnityRuntime.Debug;
using Game.Presentation.UnityRuntime.Destruction;
using Game.Presentation.UnityRuntime.Environment;
using Game.Presentation.UnityRuntime.Infrastructure;
using Game.Presentation.UnityRuntime.LOD;
using Game.Presentation.UnityRuntime.Map;
using Game.Presentation.UnityRuntime.Maritime;
using Game.Presentation.UnityRuntime.Military;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Population;
using Game.Presentation.UnityRuntime.Settlements;
using Game.Presentation.UnityRuntime.Streaming;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World;
using UnityEngine;

namespace Game.Presentation.UnityRuntime
{
    /// <summary>
    /// Master Unity bridge coordinating all visual presentation subsystems in the Unity scene.
    /// Connects LivingWorldCoordinator descriptors to the respective Unity runtime bridges.
    /// Strictly guarantees unidirectional data flow with zero steady-state heap allocations.
    /// </summary>
    public sealed class LivingWorldRuntimeBridge : MonoBehaviour
    {
        public TerrainRuntimeBridge Terrain { get; private set; }
        public SettlementRuntimeBridge Settlements { get; private set; }
        public BuildingRuntimeBridge Buildings { get; private set; }
        public AgricultureRuntimeBridge Agriculture { get; private set; }
        public InfrastructureRuntimeBridge Infrastructure { get; private set; }
        public PopulationRuntimeBridge Population { get; private set; }
        public MilitaryRuntimeBridge Military { get; private set; }
        public MaritimeRuntimeBridge Maritime { get; private set; }
        public ConstructionRuntimeBridge Construction { get; private set; }
        public DestructionRuntimeBridge Destruction { get; private set; }
        public EnvironmentRuntimeBridge Environment { get; private set; }
        public VegetationRuntimeBridge Vegetation { get; private set; }
        public VfxRuntimeBridge VFX { get; private set; }
        public PhysicalFeedbackSystem PhysicalFeedback { get; private set; }
        public BuildingPlacementPreview PlacementPreview { get; private set; }
        public MapOverlayRuntimeBridge MapOverlays { get; private set; }
        public StreamingRuntimeBridge Streaming { get; private set; }
        public LODRuntimeBridge LOD { get; private set; }
        public VisualDebugController Debug { get; private set; }
        public Game.Presentation.Audio.AudioRuntimeBridge Audio { get; private set; }

        public bool IsInitialized { get; private set; }

        public void Initialize(Transform sceneRoot = null)
        {
            var root = sceneRoot != null ? sceneRoot : transform;

            // Initialize child bridges
            Terrain = GetOrCreateBridge<TerrainRuntimeBridge>("TerrainRoot", root);
            Settlements = GetOrCreateBridge<SettlementRuntimeBridge>("SettlementsRoot", root);
            Buildings = GetOrCreateBridge<BuildingRuntimeBridge>("BuildingsRoot", root);
            Agriculture = GetOrCreateBridge<AgricultureRuntimeBridge>("AgricultureRoot", root);
            Infrastructure = GetOrCreateBridge<InfrastructureRuntimeBridge>("InfrastructureRoot", root);
            Population = GetOrCreateBridge<PopulationRuntimeBridge>("PopulationRoot", root);
            Military = GetOrCreateBridge<MilitaryRuntimeBridge>("MilitaryRoot", root);
            Maritime = GetOrCreateBridge<MaritimeRuntimeBridge>("MaritimeRoot", root);
            Construction = GetOrCreateBridge<ConstructionRuntimeBridge>("ConstructionRoot", root);
            Destruction = GetOrCreateBridge<DestructionRuntimeBridge>("DestructionRoot", root);
            Environment = GetOrCreateBridge<EnvironmentRuntimeBridge>("EnvironmentRoot", root);
            Vegetation = GetOrCreateBridge<VegetationRuntimeBridge>("VegetationRoot", root);
            VFX = GetOrCreateBridge<VfxRuntimeBridge>("VfxRoot", root);
            Streaming = GetOrCreateBridge<StreamingRuntimeBridge>("StreamingRoot", root);
            LOD = GetOrCreateBridge<LODRuntimeBridge>("LODRoot", root);
            Debug = GetOrCreateBridge<VisualDebugController>("DebugRoot", root);
            Audio = GetOrCreateBridge<Game.Presentation.Audio.AudioRuntimeBridge>("AudioRoot", root);

            Environment.Initialize(Environment.transform);
            VFX.Initialize(VFX.transform);
            Audio.Initialize(Audio.transform);

            PhysicalFeedback = GetOrCreateBridge<PhysicalFeedbackSystem>("PhysicalFeedbackRoot", root);
            PhysicalFeedback.Initialize(PhysicalFeedback.transform);
            PlacementPreview = GetOrCreateBridge<BuildingPlacementPreview>("PlacementPreviewRoot", root);
            MapOverlays = GetOrCreateBridge<MapOverlayRuntimeBridge>("MapOverlaysRoot", root);
            MapOverlays.Initialize(MapOverlays.transform);

            IsInitialized = true;
        }

        private T GetOrCreateBridge<T>(string childName, Transform parent) where T : Component, new()
        {
            var child = parent.Find(childName);
            GameObject go;
            if (child == null)
            {
                go = new GameObject(childName);
                go.transform.SetParent(parent, false);
            }
            else
            {
                go = child.gameObject;
            }

            var comp = go.GetComponent<T>() ?? go.AddComponent<T>();
            return comp;
        }

        public void Synchronize(LivingWorldCoordinator livingWorld, CivilizationCameraController camera, Game.Presentation.Map.MapLayerManager mapLayers = null, Game.Simulation.World.SimulationWorld world = null)
        {
            if (!IsInitialized || livingWorld == null) return;

            // Keep all 3D world settlements, farms, buildings, units, and environment visible;
            // strategic map layers render additive world overlays via MapOverlays instead of hiding geometry.
            if (MapOverlays != null && world != null && mapLayers != null)
            {
                MapOverlays.Synchronize(world, mapLayers);
            }

            // 1. Synchronize static/structural layers
            if (Terrain != null && Terrain.gameObject.activeInHierarchy) Terrain.Synchronize(livingWorld.Terrain, Terrain.transform, world);
            if (Settlements != null && Settlements.gameObject.activeInHierarchy) Settlements.Synchronize(livingWorld.Settlements, Settlements.transform);
            if (Buildings != null && Buildings.gameObject.activeInHierarchy) Buildings.Synchronize(livingWorld.Buildings, Buildings.transform);
            if (Agriculture != null && Agriculture.gameObject.activeInHierarchy) Agriculture.Synchronize(livingWorld.Agriculture, Agriculture.transform);
            if (Infrastructure != null && Infrastructure.gameObject.activeInHierarchy) Infrastructure.Synchronize(livingWorld.Infrastructure, Infrastructure.transform);
            if (Population != null && Population.gameObject.activeInHierarchy) Population.Synchronize(livingWorld.Population, Population.transform);
            if (Military != null && Military.gameObject.activeInHierarchy) Military.Synchronize(livingWorld.Military, Military.transform);
            if (Maritime != null && Maritime.gameObject.activeInHierarchy) Maritime.Synchronize(livingWorld.Maritime, Maritime.transform);
            if (Construction != null && Construction.gameObject.activeInHierarchy) Construction.Synchronize(livingWorld.Construction, Construction.transform);
            if (Destruction != null && Destruction.gameObject.activeInHierarchy) Destruction.Synchronize(livingWorld.Destruction, Destruction.transform);

            // 2. Synchronize environment, vegetation, VFX & streaming
            if (Environment != null && Environment.gameObject.activeInHierarchy) Environment.Synchronize(livingWorld.Environment);
            if (Vegetation != null && Vegetation.gameObject.activeInHierarchy)
            {
                Vegetation.Synchronize(livingWorld.Environment.Vegetation, Vegetation.transform);
                Vegetation.ApplyLOD(camera?.ZoomDistance ?? 100f);
            }
            if (VFX != null && VFX.gameObject.activeInHierarchy) VFX.Synchronize(livingWorld.Environment, 0.033f);
            if (Streaming != null && Streaming.gameObject.activeInHierarchy) Streaming.Synchronize(livingWorld.Streaming, Streaming.transform);
            if (LOD != null && LOD.gameObject.activeInHierarchy) LOD.Synchronize(livingWorld.LOD);

            // 3. Update debug diagnostics
            if (Debug != null && Debug.gameObject.activeInHierarchy)
            {
                Debug.UpdateMetrics(
                    Terrain?.ActiveChunkCount ?? 0,
                    Settlements?.ActiveSettlementCount ?? 0,
                    Agriculture?.ActiveParcelCount ?? 0,
                    Infrastructure?.ActiveRoadCount ?? 0,
                    Maritime?.ActiveVesselCount ?? 0
                );
            }
        }

        public void Cleanup()
        {
            Terrain?.Cleanup();
            Settlements?.Cleanup();
            Buildings?.Cleanup();
            Agriculture?.Cleanup();
            Infrastructure?.Cleanup();
            Population?.Cleanup();
            Military?.Cleanup();
            Maritime?.Cleanup();
            Construction?.Cleanup();
            Destruction?.Cleanup();
            Environment?.Cleanup();
            Vegetation?.Cleanup();
            VFX?.Cleanup();
            PhysicalFeedback?.Cleanup();
            PlacementPreview?.HidePreview();
            MapOverlays?.Cleanup();
            WorldSpatialPhysics.Reset();
            Streaming?.Cleanup();
            Audio?.Cleanup();
        }

        public void OnDestroy()
        {
            Cleanup();
        }
    }
}
