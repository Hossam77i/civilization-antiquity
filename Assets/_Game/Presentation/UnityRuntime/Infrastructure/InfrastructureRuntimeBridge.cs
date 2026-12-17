using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Infrastructure;
using Game.Runtime;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Infrastructure
{
    /// <summary>
    /// Renders paved sandstone caravan causeways cleanly grounded over the terrain
    /// and state storage depots using real authored Granary/Barn/Crate prefabs.
    /// </summary>
    public sealed class InfrastructureRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _roadObjects = new();
        private readonly Dictionary<uint, GameObject> _depotObjects = new();
        private Transform _container;

        public int ActiveRoadCount => _roadObjects.Count;
        public int ActiveDepotCount => _depotObjects.Count;

        public void Synchronize(InfrastructureVisualSystem infraSystem, Transform parentRoot = null)
        {
            if (infraSystem == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;
            var roadMat = catalog != null && catalog.roadStoneMaterial != null
                ? catalog.roadStoneMaterial
                : MaterialLibrary.Instance.RoadMaterial;

            var roads = infraSystem.Roads;
            for (int i = 0; i < roads.Count; i++)
            {
                var r = roads[i];
                if (_roadObjects.ContainsKey(r.SegmentId)) continue;

                var roadGo = BuildRoadStrip(r, roadMat, catalog);
                _roadObjects[r.SegmentId] = roadGo;
            }

            var depots = infraSystem.Depots;
            for (int i = 0; i < depots.Count; i++)
            {
                var d = depots[i];
                if (_depotObjects.ContainsKey(d.DepotId)) continue;

                MapPoint2D center = MapCoordinateConverter.GetHistoricalSettlementPosition(d.SettlementId);
                float dx = center.X + 28f + (i % 3) * 10f;
                float dz = center.Y - 28f - (i / 3) * 10f;

                GameObject prefab = catalog != null ? (catalog.granaryHouse ?? catalog.buildingBlacksmith) : null;
                var depotGo = NileGeography.SpawnGrounded(prefab, _container, $"Depot_{d.DepotId}_{d.DepotName}", dx, dz, 0f, 1.0f);
                if (catalog != null)
                {
                    NileGeography.SpawnGrounded(catalog.cratesStacked, depotGo.transform, "DepotCrates", dx + 4.5f, dz, 30f, 1.0f)
                        .transform.SetParent(depotGo.transform, true);
                    NileGeography.SpawnGrounded(catalog.resourceLumber, depotGo.transform, "DepotLumber", dx - 4.5f, dz, 0f, 1.0f)
                        .transform.SetParent(depotGo.transform, true);
                }
                WorldSpatialPhysics.FitBoxCollider(depotGo, true, 0.78f, 2.0f);
                var depId = depotGo.AddComponent<WorldEntityIdentifier>();
                depId.Bind(SelectionEntityType.Infrastructure, d.DepotId, d.SettlementId, d.DepotName);
                _depotObjects[d.DepotId] = depotGo;
            }
        }

        private GameObject BuildRoadStrip(RoadSegmentVisualData r, Material roadMat, VisualAssetCatalog catalog)
        {
            Vector2 a = new Vector2(r.StartPoint.X, r.StartPoint.Y);
            Vector2 b = new Vector2(r.EndPoint.X, r.EndPoint.Y);

            // Offset start/end onto dry East Bank if road endpoint falls in channel
            float minAx = NileGeography.GetRiverCenterX(a.y) + NileGeography.GetRiverHalfWidth(a.y) + 18f;
            if (a.x < minAx && a.x > NileGeography.GetRiverCenterX(a.y) - NileGeography.GetRiverHalfWidth(a.y) - 18f) a.x = minAx;
            float minBx = NileGeography.GetRiverCenterX(b.y) + NileGeography.GetRiverHalfWidth(b.y) + 18f;
            if (b.x < minBx && b.x > NileGeography.GetRiverCenterX(b.y) - NileGeography.GetRiverHalfWidth(b.y) - 18f) b.x = minBx;

            const int segs = 12;
            float width = r.RoadTier >= RoadVisualTier.RoyalPavedHighway ? 3.8f : 2.6f;

            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segs * 6];

            Vector2 dir = (b - a);
            float totalLen = Mathf.Max(1f, dir.magnitude);
            Vector2 dirNorm = dir / totalLen;
            Vector2 perp = new Vector2(-dirNorm.y, dirNorm.x) * (width * 0.5f);

            for (int s = 0; s <= segs; s++)
            {
                float t = s / (float)segs;
                Vector2 pt = a + dir * t;
                float hL = NileGeography.SampleGroundHeight(pt.x - perp.x, pt.y - perp.y) + 0.10f;
                float hR = NileGeography.SampleGroundHeight(pt.x + perp.x, pt.y + perp.y) + 0.10f;

                int idx = s * 2;
                verts[idx] = new Vector3(pt.x - perp.x, hL, pt.y - perp.y);
                verts[idx + 1] = new Vector3(pt.x + perp.x, hR, pt.y + perp.y);
                uvs[idx] = new Vector2(0f, t * totalLen * 0.2f);
                uvs[idx + 1] = new Vector2(1f, t * totalLen * 0.2f);
            }

            int ti = 0;
            for (int s = 0; s < segs; s++)
            {
                int i0 = s * 2;
                tris[ti++] = i0;
                tris[ti++] = i0 + 2;
                tris[ti++] = i0 + 3;
                tris[ti++] = i0;
                tris[ti++] = i0 + 3;
                tris[ti++] = i0 + 1;
            }

            var mesh = new Mesh { name = $"Road_{r.SegmentId}" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var go = new GameObject($"Road_{r.SegmentId}");
            go.transform.SetParent(_container, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mf.sharedMesh = mesh;
            mr.sharedMaterial = roadMat;

            if (catalog != null && catalog.pillar != null)
            {
                NileGeography.SpawnGrounded(catalog.pillar, go.transform, "Milestone", a.x + dirNorm.x * 16f, a.y + dirNorm.y * 16f, 0f, 0.65f)
                    .transform.SetParent(go.transform, true);
            }

            return go;
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("InfrastructureContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _roadObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _roadObjects.Clear();
            foreach (var kvp in _depotObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _depotObjects.Clear();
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
