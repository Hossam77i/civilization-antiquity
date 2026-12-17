using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Buildings;
using Game.Runtime;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Buildings
{
    /// <summary>
    /// Instantiates simulation-driven buildings (granaries, workshops, temples, barracks, residences)
    /// using VisualAssetCatalog prefabs neatly arrayed along outer settlement streets without overlapping river or center monuments.
    /// </summary>
    public sealed class BuildingRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _buildingObjects = new();
        private readonly Queue<(uint settlementId, float x, float z, float yaw)> _pendingAnchors = new();
        private Transform _container;

        public int TotalActiveBuildingObjects => _buildingObjects.Count;

        public void EnqueuePlacementAnchor(uint settlementId, float x, float z, float yaw)
        {
            _pendingAnchors.Enqueue((settlementId, x, z, yaw));
        }

        public void Synchronize(BuildingVisualSystem buildingSystem, Transform parentRoot = null)
        {
            if (buildingSystem == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;

            foreach (var kvp in buildingSystem.SettlementAssemblies)
            {
                uint settlementId = kvp.Key;
                var assemblies = kvp.Value;
                MapPoint2D center2D = MapCoordinateConverter.GetHistoricalSettlementPosition(settlementId);

                float cx = center2D.X;
                float cz = center2D.Y;
                float riverX = NileGeography.GetRiverCenterX(cz);
                float minSafeX = riverX + NileGeography.GetRiverHalfWidth(cz) + 22f;
                if (cx < minSafeX && cx > riverX - NileGeography.GetRiverHalfWidth(cz) - 22f)
                    cx = minSafeX;

                for (int i = 0; i < assemblies.Count; i++)
                {
                    var asm = assemblies[i];
                    if (_buildingObjects.ContainsKey(asm.AssemblyId)) continue;

                    float bx, bz, yaw;
                    if (_pendingAnchors.Count > 0 && _pendingAnchors.Peek().settlementId == settlementId)
                    {
                        var anchor = _pendingAnchors.Dequeue();
                        bx = anchor.x;
                        bz = anchor.z;
                        yaw = anchor.yaw;
                    }
                    else
                    {
                        // Outer suburban ring outside city walls so extra buildings never clip monuments/walls
                        float angleRad = -1.05f + (i % 5) * 0.55f;
                        float radius = 52f + (i / 5) * 16f;
                        bx = cx + Mathf.Cos(angleRad) * radius;
                        bz = cz + Mathf.Sin(angleRad) * radius;

                        // Keep strictly on dry East Bank
                        float rEdge = NileGeography.GetRiverCenterX(bz) + NileGeography.GetRiverHalfWidth(bz) + 12f;
                        if (bx < rEdge) bx = rEdge + (i % 3) * 8f;
                        yaw = (i * 90f) % 360f;
                    }

                    GameObject prefab = SelectPrefab(catalog, asm, i);
                    var go = NileGeography.SpawnGrounded(prefab, _container, $"Building_{asm.AssemblyId}_{asm.Name}", bx, bz, yaw, 0.88f);
                    WorldSpatialPhysics.FitBoxCollider(go, true, 0.78f, 2.0f);
                    var ident = go.AddComponent<WorldEntityIdentifier>();
                    ident.Bind(SelectionEntityType.Building, asm.AssemblyId, settlementId, asm.Category.ToString());
                    _buildingObjects[asm.AssemblyId] = go;
                }
            }
        }

        private static GameObject SelectPrefab(VisualAssetCatalog catalog, BuildingAssemblyDescriptor asm, int index)
        {
            if (catalog == null) return null;

            return asm.Category switch
            {
                BuildingFunctionCategory.MonumentalPylonTemple => catalog.egyptianTemple ?? catalog.pantheon ?? catalog.buildingStageC,
                BuildingFunctionCategory.AdministrativeArchivePalace => catalog.pantheon ?? catalog.buildingStageC,
                BuildingFunctionCategory.CylindricalGranarySilo => catalog.granaryHouse ?? catalog.granarySilo,
                BuildingFunctionCategory.CrucibleSmeltingWorkshop => (index % 2 == 0) ? catalog.buildingBlacksmith : catalog.buildingHomeB,
                BuildingFunctionCategory.MilitaryBarracks => (index % 2 == 0) ? catalog.buildingHomeA : catalog.granaryHouse,
                BuildingFunctionCategory.HarborWaterfrontQuay => catalog.buildingMarket ?? catalog.stallRed,
                _ => (index % 2 == 0) ? catalog.buildingHomeA : catalog.buildingHomeB
            };
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("BuildingsContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _buildingObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _buildingObjects.Clear();
            if (_container != null)
            {
                Destroy(_container.gameObject);
                _container = null;
            }
        }

        public void OnDestroy()
        {
            Cleanup();
        }
    }
}
