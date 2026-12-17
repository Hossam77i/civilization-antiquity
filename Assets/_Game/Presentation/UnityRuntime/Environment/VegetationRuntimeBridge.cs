using System.Collections.Generic;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Environment;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Environment
{
    /// <summary>
    /// Spawns real Kenney Date Palms, papyrus reeds, lush patches, and desert boulders
    /// strictly outside riverbeds and city building cores.
    /// </summary>
    public sealed class VegetationRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _activeClusters = new();
        private Transform _container;

        public int ActiveClusterCount => _activeClusters.Count;

        public void Synchronize(VegetationZoneDescriptor vegetation, Transform parentRoot = null)
        {
            if (vegetation == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;

            var clusters = vegetation.Clusters;
            for (int i = 0; i < clusters.Count; i++)
            {
                var c = clusters[i];
                if (_activeClusters.ContainsKey(c.ClusterId)) continue;

                var go = BuildCluster(c, catalog);
                _activeClusters[c.ClusterId] = go;
            }
        }

        private GameObject BuildCluster(VegetationClusterDescriptor cluster, VisualAssetCatalog catalog)
        {
            var root = new GameObject($"VegCluster_{cluster.ClusterId}_{cluster.Type}");
            root.transform.SetParent(_container, false);
            if (catalog == null) return root;

            int count = (int)Mathf.Clamp(cluster.DensityCount, 2, 7);
            float baseRadius = Mathf.Clamp(cluster.Radius, 4f, 18f);

            for (int i = 0; i < count; i++)
            {
                float angle = (cluster.ClusterId * 1.7f + i * 2.39996f);
                float r = baseRadius * (0.35f + ((i * 37) % 100) / 140f);
                float wx = cluster.Position.X + Mathf.Cos(angle) * r;
                float wz = cluster.Position.Y + Mathf.Sin(angle) * r;

                // Keep river channel unobstructed
                if (NileGeography.IsInRiverChannel(wx, wz, 2.5f))
                {
                    float riverX = NileGeography.GetRiverCenterX(wz);
                    float hw = NileGeography.GetRiverHalfWidth(wz);
                    wx = wx >= riverX ? riverX + hw + 3.5f : riverX - hw - 3.5f;
                }

                // Keep central plaza of Thebes unobstructed
                if (Mathf.Sqrt(wx * wx + wz * wz) < 34f) continue;

                GameObject prefab = SelectVegetationPrefab(catalog, cluster.Type, i);
                if (prefab == null) continue;

                float scale = cluster.Type == VegetationType.DatePalmGrove
                    ? 0.85f + ((i * 19) % 10) * 0.035f
                    : 0.9f + ((i * 23) % 10) * 0.04f;
                float yaw = ((cluster.ClusterId * 53 + i * 97) % 360);

                NileGeography.SpawnGrounded(prefab, root.transform, $"Flora_{i}", wx, wz, yaw, scale);
            }

            return root;
        }

        private static GameObject SelectVegetationPrefab(VisualAssetCatalog catalog, VegetationType type, int index)
        {
            return type switch
            {
                VegetationType.DatePalmGrove => (index % 3 == 0)
                    ? catalog.palmBend
                    : (index % 2 == 0 ? catalog.palmStraight : catalog.palmSimpleStraight),
                VegetationType.PapyrusReedFringe => (index % 2 == 0)
                    ? catalog.reedClump
                    : (catalog.waterplantB ?? catalog.grassLarge),
                _ => (index % 3 == 0) ? catalog.rockSingleA : (catalog.grassPatch ?? catalog.palmSimpleBend)
            };
        }

        public void ApplyLOD(float cameraDistance)
        {
            bool visible = cameraDistance < 550f;
            foreach (var kvp in _activeClusters)
            {
                if (kvp.Value != null && kvp.Value.activeSelf != visible)
                    kvp.Value.SetActive(visible);
            }
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("VegetationContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _activeClusters)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _activeClusters.Clear();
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
