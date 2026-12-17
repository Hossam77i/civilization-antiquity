using System.Collections.Generic;
using Game.Presentation.World.Terrain;
using Game.Presentation.UnityRuntime.Materials;
using Game.Simulation.Engines;
using Game.Simulation.World;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Terrain
{
    /// <summary>
    /// Renders high-detail Nile Valley terrain chunks with carved riverbeds, flowing Nile water strips,
    /// sandstone cliff formations, and shoreline reed clusters using Poly Haven PBR materials and real meshes.
    /// </summary>
    public sealed class TerrainRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<(int, int), GameObject> _activeChunks = new();
        private readonly HashSet<(int, int)> _activeKeysScratch = new();
        private readonly List<(int, int)> _keysToRemove = new();
        private Transform _container;
        private Material _terrainMat;
        private Material _waterMat;
        private float _lastAppliedFloodY = -999f;
        private readonly List<Transform> _waterTransforms = new(32);

        private const int GridResolution = 16;
        private const float ChunkSizeMeters = 100f;

        public int ActiveChunkCount => _activeChunks.Count;

        public static Color32 GetBiomeColor(BiomeVisualType biome)
        {
            return biome switch
            {
                BiomeVisualType.AlluvialRiverBasin => MaterialLibrary.ColorNileSilt,
                BiomeVisualType.DeltaWetlandMarsh => MaterialLibrary.ColorFertileGreen,
                BiomeVisualType.FertileOasis => MaterialLibrary.ColorFertileGreen,
                BiomeVisualType.CoastalScrub => MaterialLibrary.ColorFertileGreen,
                _ => MaterialLibrary.ColorDesertSand
            };
        }

        public static Material GetBiomeMaterial(BiomeVisualType biome)
        {
            return biome switch
            {
                BiomeVisualType.AlluvialRiverBasin => MaterialLibrary.Instance.MudbrickMaterial,
                BiomeVisualType.DeltaWetlandMarsh => MaterialLibrary.Instance.CropGreenMaterial,
                BiomeVisualType.FertileOasis => MaterialLibrary.Instance.CropGreenMaterial,
                _ => MaterialLibrary.Instance.DesertTerrainMaterial
            };
        }

        public void Synchronize(TerrainVisualSystem terrainSystem, Transform parentRoot = null, SimulationWorld world = null)
        {
            if (terrainSystem == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;
            _terrainMat ??= MaterialLibrary.Instance.DesertTerrainMaterial;
            _waterMat ??= MaterialLibrary.Instance.NileWaterMaterial;

            var chunks = terrainSystem.Chunks;
            if (_activeChunks.Count == chunks.Count && chunks.Count > 0)
            {
                bool allPresent = true;
                foreach (var kvp in chunks)
                {
                    if (!_activeChunks.ContainsKey(kvp.Key))
                    {
                        allPresent = false;
                        break;
                    }
                }
                if (allPresent)
                {
                    ApplyFloodWaterLevel(world);
                    return;
                }
            }

            _activeKeysScratch.Clear();
            foreach (var kvp in chunks)
            {
                var c = kvp.Value;
                var key = (c.ChunkX, c.ChunkY);
                _activeKeysScratch.Add(key);

                if (!_activeChunks.ContainsKey(key))
                {
                    var chunkGo = BuildTerrainChunk(key, c.ChunkX, c.ChunkY, catalog);
                    _activeChunks[key] = chunkGo;
                }
            }

            _keysToRemove.Clear();
            foreach (var kvp in _activeChunks)
            {
                if (!_activeKeysScratch.Contains(kvp.Key))
                    _keysToRemove.Add(kvp.Key);
            }

            for (int i = 0; i < _keysToRemove.Count; i++)
            {
                var key = _keysToRemove[i];
                if (_activeChunks.TryGetValue(key, out var go) && go != null)
                {
                    Destroy(go);
                }
                _activeChunks.Remove(key);
            }
        }

        private GameObject BuildTerrainChunk((int, int) key, int chunkX, int chunkZ, VisualAssetCatalog catalog)
        {
            float originX = chunkX * ChunkSizeMeters - ChunkSizeMeters * 0.5f;
            float originZ = chunkZ * ChunkSizeMeters - ChunkSizeMeters * 0.5f;

            var root = new GameObject($"TerrainChunk_{key.Item1}_{key.Item2}");
            root.transform.SetParent(_container, false);
            root.transform.position = new Vector3(originX, 0f, originZ);

            // 1. Sculpted terrain mesh
            var landGo = new GameObject("TerrainSurface");
            landGo.transform.SetParent(root.transform, false);
            var mf = landGo.AddComponent<MeshFilter>();
            var mr = landGo.AddComponent<MeshRenderer>();
            mf.sharedMesh = BuildTerrainMesh(originX, originZ);
            mr.sharedMaterial = _terrainMat;
            var mc = landGo.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;

            // 2. Nile water ribbon if chunk covers river corridor
            float midRiverX = NileGeography.GetRiverCenterX(originZ + ChunkSizeMeters * 0.5f);
            if (midRiverX >= originX - 45f && midRiverX <= originX + ChunkSizeMeters + 45f)
            {
                var waterGo = new GameObject("NileWaterStrip");
                waterGo.transform.SetParent(root.transform, false);
                var wmf = waterGo.AddComponent<MeshFilter>();
                var wmr = waterGo.AddComponent<MeshRenderer>();
                wmf.sharedMesh = BuildWaterMesh(originX, originZ);
                wmr.sharedMaterial = _waterMat;
                _waterTransforms.Add(waterGo.transform);
            }

            // 2b. Fayum Oasis Lake Moeris & Byblos Mediterranean Sea water planes
            if ((chunkX == -2 || chunkX == -1) && chunkZ == 4 && originX < -90f)
            {
                var lakeGo = new GameObject("FayumLakeMoeris");
                lakeGo.transform.SetParent(root.transform, false);
                var lmf = lakeGo.AddComponent<MeshFilter>();
                var lmr = lakeGo.AddComponent<MeshRenderer>();
                lmf.sharedMesh = BuildDiscWaterMesh(NileGeography.FayumCenter.x - originX, NileGeography.FayumCenter.y - originZ, 24.5f, 16, 0.02f);
                lmr.sharedMaterial = _waterMat;
            }
            if (chunkX == 3 && chunkZ == 10)
            {
                var seaGo = new GameObject("ByblosMediterraneanSea");
                seaGo.transform.SetParent(root.transform, false);
                var smf = seaGo.AddComponent<MeshFilter>();
                var smr = seaGo.AddComponent<MeshRenderer>();
                smf.sharedMesh = BuildRectWaterMesh(260f - originX, 329f - originX, 940f - originZ, 1060f - originZ, 0.04f);
                smr.sharedMaterial = _waterMat;
            }

            // 3. Shoreline reeds, waterlilies & escarpment cliffs across ALL Bronze Age regions
            if (catalog != null && chunkX >= -2 && chunkX <= 4 && chunkZ >= -2 && chunkZ <= 11)
            {
                PopulateChunkDetails(root.transform, chunkX, chunkZ, originX, originZ, catalog);
            }

            return root;
        }

        private static Mesh BuildTerrainMesh(float originX, float originZ)
        {
            int n = GridResolution;
            int vertsPerSide = n + 1;
            var verts = new Vector3[vertsPerSide * vertsPerSide];
            var colors = new Color32[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[n * n * 6];

            float step = ChunkSizeMeters / n;

            for (int z = 0; z <= n; z++)
            {
                float wz = originZ + z * step;
                for (int x = 0; x <= n; x++)
                {
                    float wx = originX + x * step;
                    float h = NileGeography.SampleGroundHeight(wx, wz);

                    int idx = z * vertsPerSide + x;
                    verts[idx] = new Vector3(x * step, h, z * step);
                    uvs[idx] = new Vector2(wx * 0.05f, wz * 0.05f);

                    float riverDist = Mathf.Abs(wx - NileGeography.GetRiverCenterX(wz));
                    bool isDelta = wz > 520f;
                    bool isFloodplain = riverDist < 95f;

                    byte r = 215, g = 205, b = 185;
                    if (isDelta)
                    {
                        r = 160; g = 218; b = 155;
                    }
                    else if (isFloodplain)
                    {
                        r = 185; g = 202; b = 165;
                    }
                    colors[idx] = new Color32(r, g, b, 255);
                }
            }

            int ti = 0;
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    int bl = z * vertsPerSide + x;
                    int br = bl + 1;
                    int tl = bl + vertsPerSide;
                    int tr = tl + 1;

                    tris[ti++] = bl;
                    tris[ti++] = tl;
                    tris[ti++] = tr;
                    tris[ti++] = bl;
                    tris[ti++] = tr;
                    tris[ti++] = br;
                }
            }

            var mesh = new Mesh { name = "NileTerrainChunk" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildWaterMesh(float originX, float originZ)
        {
            const int slicesZ = 20;
            const int across = 5; // across river width for bank-depth UV
            var verts = new Vector3[(slicesZ + 1) * across];
            var uvs = new Vector2[verts.Length];
            var colors = new Color32[verts.Length];
            var tris = new int[slicesZ * (across - 1) * 6];

            for (int sz = 0; sz <= slicesZ; sz++)
            {
                float lz = (sz / (float)slicesZ) * ChunkSizeMeters;
                float wz = originZ + lz;
                float cx = NileGeography.GetRiverCenterX(wz);
                float hw = NileGeography.GetRiverHalfWidth(wz) + 0.6f;

                for (int sx = 0; sx < across; sx++)
                {
                    float uAcross = sx / (float)(across - 1);
                    float wx = cx + (uAcross * 2f - 1f) * hw;
                    int idx = sz * across + sx;
                    verts[idx] = new Vector3(wx - originX, 0.12f, lz);
                    uvs[idx] = new Vector2(wz * 0.04f, uAcross);
                    colors[idx] = new Color32(255, 255, 255, 255);
                }
            }

            int ti = 0;
            for (int sz = 0; sz < slicesZ; sz++)
            {
                for (int sx = 0; sx < across - 1; sx++)
                {
                    int bl = sz * across + sx;
                    int br = bl + 1;
                    int tl = bl + across;
                    int tr = tl + 1;

                    tris[ti++] = bl;
                    tris[ti++] = tl;
                    tris[ti++] = tr;
                    tris[ti++] = bl;
                    tris[ti++] = tr;
                    tris[ti++] = br;
                }
            }

            var mesh = new Mesh { name = "NileRiverRibbon" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildDiscWaterMesh(float cx, float cz, float radius, int segs, float yLevel)
        {
            var verts = new Vector3[segs + 1];
            var uvs = new Vector2[verts.Length];
            var colors = new Color32[verts.Length];
            var tris = new int[segs * 3];

            verts[0] = new Vector3(cx, yLevel, cz);
            uvs[0] = new Vector2(0.5f, 0.5f);
            colors[0] = new Color32(255, 255, 255, 255);

            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float vx = cx + Mathf.Cos(a) * radius;
                float vz = cz + Mathf.Sin(a) * radius;
                verts[i + 1] = new Vector3(vx, yLevel, vz);
                uvs[i + 1] = new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f);
                colors[i + 1] = new Color32(255, 255, 255, 255);

                int next = ((i + 1) % segs) + 1;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = next;
                tris[i * 3 + 2] = i + 1;
            }

            var mesh = new Mesh { name = "OasisLakeWater" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildRectWaterMesh(float minX, float maxX, float minZ, float maxZ, float yLevel)
        {
            var verts = new[]
            {
                new Vector3(minX, yLevel, minZ),
                new Vector3(maxX, yLevel, minZ),
                new Vector3(minX, yLevel, maxZ),
                new Vector3(maxX, yLevel, maxZ)
            };
            var uvs = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(4f, 0f), new Vector2(4f, 1f) };
            var colors = new[]
            {
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255)
            };
            var tris = new[] { 0, 2, 3, 0, 3, 1 };
            var mesh = new Mesh { name = "CoastalSeaWater" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void PopulateChunkDetails(Transform parent, int cx, int cz, float originX, float originZ, VisualAssetCatalog catalog)
        {
            int seedBase = cx * 73856093 ^ cz * 19349663;

            // 1. Reeds and waterplants hugging Nile banks, Delta marshes, and Fayum Oasis shore
            int reedCount = (cz >= 5) ? 14 : 10;
            for (int r = 0; r < reedCount; r++)
            {
                float wz = originZ + Hash01(seedBase + r * 17) * ChunkSizeMeters;
                float riverX = NileGeography.GetRiverCenterX(wz);
                float hw = NileGeography.GetRiverHalfWidth(wz);
                float side = (r % 2 == 0) ? -1f : 1f;
                float wx = riverX + side * (hw - 0.6f + Hash01(seedBase + r * 31) * 4.2f);

                if (wx < originX || wx > originX + ChunkSizeMeters) continue;
                if (side > 0f && Mathf.Abs(wz) < 32f) continue;

                GameObject reedPrefab = (r % 3 == 0 && catalog.waterplantA != null)
                    ? catalog.waterplantA
                    : (r % 5 == 0 && (catalog.waterlilyB ?? catalog.waterlilyA) != null
                        ? (r % 10 == 0 ? catalog.waterlilyA : (catalog.waterlilyB ?? catalog.waterlilyA))
                        : catalog.reedClump);
                if (reedPrefab == null) continue;

                float scale = 0.85f + Hash01(seedBase + r * 47) * 0.55f;
                float yaw = Hash01(seedBase + r * 61) * 360f;
                NileGeography.SpawnAt(reedPrefab, parent, $"Reed_{r}", new Vector3(wx, -0.06f, wz), yaw, scale);
            }

            // 2. Sandstone cliff outcrops along desert plateaus, Sinai (Timna), and Levant coast hills (Byblos)
            int rockCount = (cx >= 2 && cz == 5) ? 10 : 5;
            for (int k = 0; k < rockCount; k++)
            {
                float wx = originX + Hash01(seedBase + 200 + k * 23) * ChunkSizeMeters;
                float wz = originZ + Hash01(seedBase + 300 + k * 29) * ChunkSizeMeters;
                float riverDist = Mathf.Abs(wx - NileGeography.GetRiverCenterX(wz));
                bool isSinaiHills = (wx > 180f && wz >= 420f && wz <= 580f);
                bool isByblosCoast = (wz >= 920f && wx >= 332f);
                if (!isSinaiHills && !isByblosCoast && riverDist < 118f) continue;

                // Keep all town plazas & landmarks clear
                if (Mathf.Sqrt(wx * wx + wz * wz) < 58f) continue;
                if (Mathf.Sqrt((wx - 250f) * (wx - 250f) + (wz - 500f) * (wz - 500f)) < 48f) continue;
                if (Mathf.Sqrt((wx - 350f) * (wx - 350f) + (wz - 1000f) * (wz - 1000f)) < 48f) continue;
                if (Mathf.Sqrt((wx - 10f) * (wx - 10f) + (wz - 485f) * (wz - 485f)) < 48f) continue;
                if (Mathf.Sqrt((wx + 62f) * (wx + 62f) + (wz - 485f) * (wz - 485f)) < 48f) continue;
                if (Mathf.Sqrt((wx + 115f) * (wx + 115f) + (wz - 420f) * (wz - 420f)) < 54f) continue;

                GameObject rockPrefab = isSinaiHills
                    ? ((k % 4 == 0 && catalog.cliffLarge != null) ? catalog.cliffLarge : (k % 2 == 0 ? catalog.rockSandA : catalog.rockSandC))
                    : (isByblosCoast
                        ? ((k % 3 == 0 && (catalog.hillSingleA ?? catalog.rockSingleA) != null) ? (catalog.hillSingleA ?? catalog.rockSingleA) : (catalog.rockSingleB ?? catalog.rockSandB))
                        : ((k % 3 == 0) ? catalog.rockSandA : (k % 2 == 0 ? catalog.rockSandB : catalog.rockSandC)));
                if (rockPrefab == null) continue;

                float groundY = NileGeography.SampleGroundHeight(wx, wz);
                float scale = 0.85f + Hash01(seedBase + 400 + k * 37) * 0.85f;
                float yaw = Hash01(seedBase + 500 + k * 41) * 360f;
                NileGeography.SpawnAt(rockPrefab, parent, $"PlateauRock_{k}", new Vector3(wx, groundY - 0.35f, wz), yaw, scale);
            }
        }

        private static float Hash01(int seed)
        {
            uint x = (uint)seed;
            x = (x ^ 61) ^ (x >> 16);
            x *= 9;
            x ^= x >> 4;
            x *= 0x27d4eb2d;
            x ^= x >> 15;
            return (x & 0xFFFF) / 65535f;
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("TerrainChunksContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        private void ApplyFloodWaterLevel(SimulationWorld world)
        {
            if (world?.Hydrology == null || _waterTransforms.Count == 0) return;
            float offsetY = world.Hydrology.CurrentFloodSeverity switch
            {
                NileFloodSeverity.LowDrought => -0.14f,
                NileFloodSeverity.HighFloodSurge => 0.24f,
                _ => 0f
            };
            if (Mathf.Abs(offsetY - _lastAppliedFloodY) < 0.001f) return;
            _lastAppliedFloodY = offsetY;
            for (int i = 0; i < _waterTransforms.Count; i++)
            {
                var wt = _waterTransforms[i];
                if (wt == null) continue;
                var p = wt.localPosition;
                p.y = offsetY;
                wt.localPosition = p;
            }
        }

        public void Cleanup()
        {
            _waterTransforms.Clear();
            _lastAppliedFloodY = -999f;
            foreach (var kvp in _activeChunks)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _activeChunks.Clear();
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
