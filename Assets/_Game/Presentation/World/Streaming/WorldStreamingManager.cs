using System;
using System.Collections.Generic;
using Game.Presentation.Camera;
using Game.Presentation.Map;

namespace Game.Presentation.World.Streaming
{
    /// <summary>
    /// Pure C# presentation system managing spatial chunk streaming and memory eviction
    /// strictly according to camera viewport relevance.
    /// Unloading visual chunks never alters or interrupts underlying simulation state.
    /// </summary>
    public sealed class WorldStreamingManager
    {
        public const float ChunkSizeKm = 100.0f;

        private readonly Dictionary<StreamingChunkCoord, ChunkStreamingState> _chunkStates = new(64);
        private readonly List<StreamingChunkCoord> _activeChunks = new(32);
        private readonly List<StreamingChunkCoord> _evictionBuffer = new(16);
        private StreamingChunkCoord _lastCameraChunk = new(0, 0);

        public int StreamingRadiusChunks { get; set; } = 2; // Default 200km radius for Tier 1
        public IReadOnlyList<StreamingChunkCoord> ActiveChunks => _activeChunks;
        public int TotalChunksTracked => _chunkStates.Count;

        public static StreamingChunkCoord WorldPositionToChunk(MapPoint2D pos)
        {
            int cx = (int)MathF.Floor(pos.X / ChunkSizeKm);
            int cy = (int)MathF.Floor(pos.Y / ChunkSizeKm);
            return new StreamingChunkCoord(cx, cy);
        }

        public void UpdateFromCamera(CivilizationCameraController camera)
        {
            if (camera == null) return;

            var camChunk = WorldPositionToChunk(camera.Position);
            if (camChunk.Equals(_lastCameraChunk) && _activeChunks.Count > 0)
            {
                // Already up to date
                return;
            }

            _lastCameraChunk = camChunk;
            _activeChunks.Clear();

            // 1. Mark in-range chunks as ActiveInViewport
            for (int dx = -StreamingRadiusChunks; dx <= StreamingRadiusChunks; dx++)
            {
                for (int dy = -StreamingRadiusChunks; dy <= StreamingRadiusChunks; dy++)
                {
                    var coord = new StreamingChunkCoord(camChunk.X + dx, camChunk.Y + dy);
                    _chunkStates[coord] = ChunkStreamingState.ActiveInViewport;
                    _activeChunks.Add(coord);
                }
            }

            // 2. Evict out-of-range chunks beyond 2x radius
            _evictionBuffer.Clear();
            foreach (var kvp in _chunkStates)
            {
                if (kvp.Key.ChebyshevDistanceTo(camChunk) > StreamingRadiusChunks + 1)
                {
                    _evictionBuffer.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _evictionBuffer.Count; i++)
            {
                _chunkStates[_evictionBuffer[i]] = ChunkStreamingState.Unloaded;
            }
        }

        public ChunkStreamingState GetChunkState(StreamingChunkCoord coord)
        {
            return _chunkStates.TryGetValue(coord, out var state) ? state : ChunkStreamingState.Unloaded;
        }
    }
}
