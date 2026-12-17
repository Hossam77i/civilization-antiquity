using System;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Debug
{
    /// <summary>
    /// Debug controller providing runtime diagnostics, mesh count tracking,
    /// and visual inspection helpers for the Unity presentation layer.
    /// </summary>
    public sealed class VisualDebugController : MonoBehaviour
    {
        public bool ShowDebugOverlay { get; set; } = false;
        public int EstimatedDrawCalls { get; private set; }
        public int TotalActiveMeshes { get; private set; }

        public void UpdateMetrics(int activeChunks, int settlements, int parcels, int roads, int vessels)
        {
            TotalActiveMeshes = activeChunks + settlements + parcels + roads + vessels;
            // Estimated draw calls with dynamic batching & URP instancing
            EstimatedDrawCalls = Math.Max(10, TotalActiveMeshes / 4);
        }
    }
}
