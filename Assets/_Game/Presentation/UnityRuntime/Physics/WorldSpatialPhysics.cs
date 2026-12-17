using System.Collections.Generic;
using Game.Presentation.UnityRuntime.Terrain;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Physics
{
    /// <summary>
    /// Lightweight zero-GC mobile spatial physics registry for Bronze Age settlements.
    /// Provides:
    /// 1. O(1) hashed static building/rock/tree obstacle avoidance & placement validation.
    /// 2. Fitted BoxCollider bounds generation for accurate Physics.Raycast selection.
    /// 3. Personal-space separation between active pedestrians, soldiers, and animals.
    /// Never affects deterministic simulation state.
    /// </summary>
    public static class WorldSpatialPhysics
    {
        public struct StaticObstacle
        {
            public float x;
            public float z;
            public float radius;
        }

        public interface IMovingAgent
        {
            Vector3 WorldPosition { get; }
            float PersonalRadius { get; }
        }

        private const float CellSize = 18f;
        private static readonly Dictionary<long, List<StaticObstacle>> _staticGrid = new(128);
        private static readonly List<StaticObstacle> _allObstacles = new(512);
        private static readonly List<IMovingAgent> _movingAgents = new(256);

        public static int StaticObstacleCount => _allObstacles.Count;
        public static int RegisteredAgentCount => _movingAgents.Count;

        public static void Reset()
        {
            _staticGrid.Clear();
            _allObstacles.Clear();
            _movingAgents.Clear();
        }

        private static long CellKey(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;

        public static void RegisterStaticObstacle(float x, float z, float radiusMeters)
        {
            if (radiusMeters <= 0.1f) return;
            var obs = new StaticObstacle { x = x, z = z, radius = radiusMeters };
            _allObstacles.Add(obs);

            int minX = Mathf.FloorToInt((x - radiusMeters) / CellSize);
            int maxX = Mathf.FloorToInt((x + radiusMeters) / CellSize);
            int minZ = Mathf.FloorToInt((z - radiusMeters) / CellSize);
            int maxZ = Mathf.FloorToInt((z + radiusMeters) / CellSize);

            for (int cx = minX; cx <= maxX; cx++)
            {
                for (int cz = minZ; cz <= maxZ; cz++)
                {
                    long k = CellKey(cx, cz);
                    if (!_staticGrid.TryGetValue(k, out var list))
                    {
                        list = new List<StaticObstacle>(8);
                        _staticGrid[k] = list;
                    }
                    list.Add(obs);
                }
            }
        }

        public static void RegisterAgent(IMovingAgent agent)
        {
            if (agent != null && !_movingAgents.Contains(agent))
                _movingAgents.Add(agent);
        }

        public static void UnregisterAgent(IMovingAgent agent)
        {
            if (agent != null) _movingAgents.Remove(agent);
        }

        /// <summary>
        /// Fits a BoxCollider directly to the visible MeshRenderer bounds of an instantiated prefab
        /// and optionally registers its XZ footprint for citizen/animal obstacle avoidance.
        /// </summary>
        public static BoxCollider FitBoxCollider(GameObject go, bool registerObstacle = true, float obstacleScale = 0.78f, float minHeight = 1.0f)
        {
            if (go == null) return null;

            var existing = go.GetComponent<BoxCollider>();
            if (existing != null) return existing;

            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers == null || renderers.Length == 0)
            {
                var bcFallback = go.AddComponent<BoxCollider>();
                bcFallback.center = new Vector3(0f, minHeight * 0.5f, 0f);
                bcFallback.size = new Vector3(2f, minHeight, 2f);
                return bcFallback;
            }

            Bounds worldBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                worldBounds.Encapsulate(renderers[i].bounds);
            }

            // Convert world bounds center & size safely into local collider space
            Vector3 localCenter = go.transform.InverseTransformPoint(worldBounds.center);
            Vector3 lossy = go.transform.lossyScale;
            float sx = Mathf.Max(0.4f, worldBounds.size.x / Mathf.Max(0.05f, Mathf.Abs(lossy.x)));
            float sy = Mathf.Max(minHeight, worldBounds.size.y / Mathf.Max(0.05f, Mathf.Abs(lossy.y)));
            float sz = Mathf.Max(0.4f, worldBounds.size.z / Mathf.Max(0.05f, Mathf.Abs(lossy.z)));

            var bc = go.AddComponent<BoxCollider>();
            bc.center = localCenter;
            bc.size = new Vector3(sx, sy, sz);

            if (registerObstacle)
            {
                float footprintR = Mathf.Max(worldBounds.size.x, worldBounds.size.z) * 0.5f * obstacleScale;
                RegisterStaticObstacle(worldBounds.center.x, worldBounds.center.z, Mathf.Clamp(footprintR, 0.45f, 11f));
            }
            return bc;
        }

        public enum PlacementValidationResult : byte
        {
            Valid = 0,
            BlockedByWater = 1,
            BlockedByStructure = 2,
            OutOfBounds = 3
        }

        /// <summary>
        /// Validates whether a building/project footprint can be physically placed at (x, z),
        /// returning the exact physical blocker reason for player placement feedback.
        /// </summary>
        public static PlacementValidationResult ValidatePlacement(float x, float z, float radiusMeters)
        {
            if (x < -340f || x > 740f || z < -240f || z > 1140f)
                return PlacementValidationResult.OutOfBounds;

            bool blocked = !CanPlaceFootprint(x, z, radiusMeters, out bool blockedByWater);
            if (blockedByWater) return PlacementValidationResult.BlockedByWater;
            if (blocked) return PlacementValidationResult.BlockedByStructure;
            return PlacementValidationResult.Valid;
        }

        /// <summary>
        /// Validates whether a building/project footprint can be physically placed at (x, z).
        /// </summary>
        public static bool CanPlaceFootprint(float x, float z, float radiusMeters, out bool blockedByWater)
        {
            blockedByWater = NileGeography.IsInRiverChannel(x, z, radiusMeters * 0.5f + 1.5f);
            if (!blockedByWater)
            {
                // Check Lake Moeris (Fayum) and Mediterranean Sea (Byblos)
                Vector2 f = NileGeography.FayumCenter;
                if ((x - f.x) * (x - f.x) + (z - f.y) * (z - f.y) < (24.5f + radiusMeters) * (24.5f + radiusMeters))
                    blockedByWater = true;
                else if (z >= 940f && z <= 1060f && x <= 329f + radiusMeters)
                    blockedByWater = true;
            }
            if (blockedByWater) return false;

            int minX = Mathf.FloorToInt((x - radiusMeters) / CellSize);
            int maxX = Mathf.FloorToInt((x + radiusMeters) / CellSize);
            int minZ = Mathf.FloorToInt((z - radiusMeters) / CellSize);
            int maxZ = Mathf.FloorToInt((z + radiusMeters) / CellSize);

            for (int cx = minX; cx <= maxX; cx++)
            {
                for (int cz = minZ; cz <= maxZ; cz++)
                {
                    if (!_staticGrid.TryGetValue(CellKey(cx, cz), out var list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var obs = list[i];
                        float minDist = obs.radius + radiusMeters;
                        float dx = x - obs.x;
                        float dz = z - obs.z;
                        if (dx * dx + dz * dz < minDist * minDist)
                            return false;
                    }
                }
            }
            return true;
        }

        /// <summary>
        /// Computes zero-GC local avoidance steering vector in XZ plane against static buildings/trees
        /// and nearby citizens/animals.
        /// </summary>
        public static Vector2 ComputeAvoidanceXZ(IMovingAgent self, float x, float z, float agentRadius)
        {
            float steerX = 0f;
            float steerZ = 0f;

            // 1. Static building / wall / palm / rock avoidance (3x3 cell check)
            int cX = Mathf.FloorToInt(x / CellSize);
            int cZ = Mathf.FloorToInt(z / CellSize);
            for (int gx = cX - 1; gx <= cX + 1; gx++)
            {
                for (int gz = cZ - 1; gz <= cZ + 1; gz++)
                {
                    if (!_staticGrid.TryGetValue(CellKey(gx, gz), out var list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var obs = list[i];
                        float avoidR = obs.radius + agentRadius + 0.55f;
                        float dx = x - obs.x;
                        float dz = z - obs.z;
                        float dSq = dx * dx + dz * dz;
                        if (dSq > 0.0001f && dSq < avoidR * avoidR)
                        {
                            float d = Mathf.Sqrt(dSq);
                            float push = (avoidR - d) / avoidR;
                            steerX += (dx / d) * push * 2.4f;
                            steerZ += (dz / d) * push * 2.4f;
                        }
                    }
                }
            }

            // 2. Neighbor personal-space separation (max 36 checks capped nearby)
            int checks = 0;
            for (int i = 0; i < _movingAgents.Count && checks < 48; i++)
            {
                var other = _movingAgents[i];
                if (other == null || ReferenceEquals(other, self)) continue;
                Vector3 op = other.WorldPosition;
                float dx = x - op.x;
                float dz = z - op.z;
                float dSq = dx * dx + dz * dz;
                if (dSq > 49f) continue; // Quick broad-phase reject > 7m
                checks++;

                float minSep = agentRadius + other.PersonalRadius + 0.45f;
                if (dSq > 0.0001f && dSq < minSep * minSep)
                {
                    float d = Mathf.Sqrt(dSq);
                    float push = (minSep - d) / minSep;
                    steerX += (dx / d) * push * 1.6f;
                    steerZ += (dz / d) * push * 1.6f;
                }
            }

            // 3. Keep terrestrial agents out of river channel unless walking dock plank
            float riverX = NileGeography.GetRiverCenterX(z);
            float riverHalf = NileGeography.GetRiverHalfWidth(z);
            float distRiver = Mathf.Abs(x - riverX);
            if (distRiver < riverHalf + 0.6f)
            {
                float dirOut = x >= riverX ? 1f : -1f;
                steerX += dirOut * 3.0f;
            }

            return new Vector2(steerX, steerZ);
        }
    }
}
