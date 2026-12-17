using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Agriculture;
using Game.Runtime;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Agriculture
{
    /// <summary>
    /// Renders irrigated Bronze Age Nile farm parcels cleanly along fertile West Bank floodplains
    /// using Kenney cultivated soil furrows, crop growth stages, wooden fencing, and water buckets.
    /// </summary>
    public sealed class AgricultureRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _parcelObjects = new();
        private readonly Dictionary<uint, int> _parcelSignatures = new();
        private Transform _container;

        public int ActiveParcelCount => _parcelObjects.Count;

        public void Synchronize(AgricultureVisualSystem agSystem, Transform parentRoot = null)
        {
            if (agSystem == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;

            int slotIndex = 0;
            foreach (var kvp in agSystem.Parcels)
            {
                var p = kvp.Value;
                bool stageChanged = false;
                int signature = ((int)p.GrowthStage * 1000) + ((int)p.VisualPalette * 30) + (int)p.CanalTier;
                if (_parcelObjects.TryGetValue(p.ParcelId, out var existing))
                {
                    if (_parcelSignatures.TryGetValue(p.ParcelId, out var prevSig) && prevSig != signature)
                    {
                        Destroy(existing);
                        _parcelObjects.Remove(p.ParcelId);
                        stageChanged = p.GrowthStage > (CropGrowthStage)(prevSig / 1000);
                    }
                    else
                    {
                        slotIndex++;
                        continue;
                    }
                }

                var plotGo = BuildFarmPlot(p, slotIndex, catalog);
                var ident = plotGo.AddComponent<WorldEntityIdentifier>();
                ident.Bind(SelectionEntityType.AgriculturalRegion, p.ParcelId);
                WorldSpatialPhysics.FitBoxCollider(plotGo, false, 0.9f, 1.2f);
                if (stageChanged && p.GrowthStage >= CropGrowthStage.Ripening)
                {
                    var col = plotGo.GetComponent<BoxCollider>();
                    Vector3 center = col != null ? plotGo.transform.position + col.center : plotGo.transform.position;
                    PhysicalFeedbackSystem.Active?.PlayHarvestShower(center);
                }
                _parcelObjects[p.ParcelId] = plotGo;
                _parcelSignatures[p.ParcelId] = signature;
                slotIndex++;
            }
        }

        private GameObject BuildFarmPlot(FieldParcelVisualData parcel, int slotIndex, VisualAssetCatalog catalog)
        {
            // Place agricultural plots using canonical NileGeography coordinates shared with WorldInteractionController
            Vector2 plotPos = NileGeography.GetFarmPlotPosition(slotIndex);
            float plotX = plotPos.x;
            float plotZ = plotPos.y;
            int col = slotIndex % 2;

            var root = new GameObject($"FarmParcel_{parcel.ParcelId}");
            root.transform.SetParent(_container, false);
            float baseGroundY = NileGeography.SampleGroundHeight(plotX, plotZ);
            root.transform.position = new Vector3(plotX, baseGroundY, plotZ);

            // Irrigation feeder canal border strip facing the Nile (always shown on col==0 or any parcel with improved canal tier)
            if (col == 0 || (int)parcel.CanalTier >= 2)
            {
                var canalMat = catalog != null && catalog.irrigationCanalMaterial != null
                    ? catalog.irrigationCanalMaterial
                    : MaterialLibrary.Instance.NileWaterMaterial;
                var canalGo = new GameObject("IrrigationFeederCanal");
                canalGo.transform.SetParent(root.transform, false);
                canalGo.transform.localPosition = new Vector3(11.5f, 0.06f, 0f);
                var cmf = canalGo.AddComponent<MeshFilter>();
                var cmr = canalGo.AddComponent<MeshRenderer>();
                var cmesh = new Mesh { name = "CanalStrip" };
                cmesh.vertices = new[]
                {
                    new Vector3(-0.9f, 0f, -12f), new Vector3(0.9f, 0f, -12f),
                    new Vector3(-0.9f, 0f, 12f), new Vector3(0.9f, 0f, 12f)
                };
                cmesh.triangles = new[] { 0, 2, 3, 0, 3, 1 };
                cmesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(1, 4) };
                cmesh.RecalculateNormals();
                cmf.sharedMesh = cmesh;
                if (canalMat != null) cmr.sharedMaterial = canalMat;
            }

            if (catalog == null) return root;

            GameObject cropPrefab = SelectCropPrefab(catalog, parcel, slotIndex);

            // 3x3 array of raised dirt double-rows + authored crops
            for (int rx = -1; rx <= 1; rx++)
            {
                for (int rz = -1; rz <= 1; rz++)
                {
                    float lx = rx * 5.6f;
                    float lz = rz * 5.6f;

                    NileGeography.SpawnAt(catalog.cropSoilBed, root.transform, $"Bed_{rx}_{rz}",
                        new Vector3(plotX + lx, baseGroundY + 0.02f, plotZ + lz), 0f, 1.0f)
                        .transform.SetParent(root.transform, true);

                    if (cropPrefab != null)
                    {
                        float yaw = ((rx * 31 + rz * 17 + slotIndex * 13) % 4) * 90f;
                        NileGeography.SpawnAt(cropPrefab, root.transform, $"Crop_{rx}_{rz}",
                            new Vector3(plotX + lx, baseGroundY + 0.08f, plotZ + lz), yaw, 1.0f)
                            .transform.SetParent(root.transform, true);
                    }
                }
            }

            // Wooden perimeter boundary posts + farm tools
            NileGeography.SpawnGrounded(catalog.fenceWood, root.transform, "FenceN", plotX, plotZ + 10.5f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.fenceWood, root.transform, "FenceS", plotX, plotZ - 10.5f, 0f, 1.0f);
            NileGeography.SpawnGrounded(catalog.bucketWater, root.transform, "WaterBucket", plotX + 9.2f, plotZ - 6f, 25f, 1.0f);
            NileGeography.SpawnGrounded(catalog.wheelbarrow, root.transform, "Wheelbarrow", plotX - 9.0f, plotZ + 5f, 110f, 1.0f);
            NileGeography.SpawnGrounded(catalog.sack, root.transform, "GrainSack", plotX + 8.5f, plotZ + 6f, 0f, 1.0f);

            if (slotIndex % 2 == 0)
            {
                NileGeography.SpawnGrounded(catalog.granaryHouse, root.transform, "FieldGranaryShed", plotX - 12.5f, plotZ, 90f, 0.85f);
            }

            return root;
        }

        private static GameObject SelectCropPrefab(VisualAssetCatalog catalog, FieldParcelVisualData parcel, int slotIndex)
        {
            bool barleyStyle = (byte)parcel.VisualPalette == 2 || ((byte)parcel.VisualPalette == 0 && slotIndex % 3 == 0);
            return parcel.GrowthStage switch
            {
                CropGrowthStage.Fallow or CropGrowthStage.Harvested => null,
                CropGrowthStage.SeedSown or CropGrowthStage.Germination or CropGrowthStage.Seedling => catalog.cropSeedling,
                CropGrowthStage.VegetativeGrowth or CropGrowthStage.Flowering => barleyStyle ? catalog.cropCornMid : catalog.cropWheatEarly,
                _ => barleyStyle ? catalog.cropCornRipe : catalog.cropWheatRipe
            };
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("AgricultureContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _parcelObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _parcelObjects.Clear();
            _parcelSignatures.Clear();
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
