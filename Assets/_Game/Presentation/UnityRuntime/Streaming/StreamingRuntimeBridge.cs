using System.Collections.Generic;
using Game.Presentation.World.Streaming;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Streaming
{
    /// <summary>
    /// Unity runtime bridge for spatial chunk streaming.
    /// Controls GameObject activation, pooling, and culling according to WorldStreamingManager.
    /// </summary>
    public sealed class StreamingRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<StreamingChunkCoord, GameObject> _chunkRoots = new();
        private readonly HashSet<StreamingChunkCoord> _activeSet = new();

        public int LoadedChunkRootsCount => _chunkRoots.Count;

        public void Synchronize(WorldStreamingManager streamingManager, Transform parentRoot = null)
        {
            if (streamingManager == null) return;

            var activeCoords = streamingManager.ActiveChunks;
            _activeSet.Clear();
            for (int i = 0; i < activeCoords.Count; i++) _activeSet.Add(activeCoords[i]);

            // Activate or create active chunks
            for (int i = 0; i < activeCoords.Count; i++)
            {
                var coord = activeCoords[i];
                if (!_chunkRoots.TryGetValue(coord, out var cGo))
                {
                    cGo = new GameObject($"SpatialChunk_{coord.X}_{coord.Y}");
                    if (parentRoot != null) cGo.transform.SetParent(parentRoot);
                    cGo.transform.position = new Vector3(coord.X * WorldStreamingManager.ChunkSizeKm, 0f, coord.Y * WorldStreamingManager.ChunkSizeKm);
                    _chunkRoots[coord] = cGo;
                }
                cGo.SetActive(true);
            }

            // Deactivate out-of-range chunks
            foreach (var kvp in _chunkRoots)
            {
                if (!_activeSet.Contains(kvp.Key))
                {
                    kvp.Value.SetActive(false);
                }
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _chunkRoots)
            {
                if (kvp.Value != null) Object.Destroy(kvp.Value);
            }
            _chunkRoots.Clear();
        }

        public void OnDestroy()
        {
            Cleanup();
        }
    }
}
