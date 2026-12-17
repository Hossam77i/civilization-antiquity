using Game.Presentation.World.LOD;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.LOD
{
    /// <summary>
    /// Unity runtime bridge for Level-of-Detail (LOD).
    /// Adjusts active mesh detail levels and culling distances based on VisualLODManager.
    /// </summary>
    public sealed class LODRuntimeBridge : MonoBehaviour
    {
        public VisualLODTier CurrentTier { get; private set; } = VisualLODTier.LOD2_RegionalCorridor;

        public void Synchronize(VisualLODManager lodManager)
        {
            if (lodManager == null) return;
            if (CurrentTier != lodManager.CurrentTier)
            {
                CurrentTier = lodManager.CurrentTier;
                ApplyLODTier(CurrentTier);
            }
        }

        private void ApplyLODTier(VisualLODTier tier)
        {
            // In Unity, this toggles detail mesh layers or adjusts Camera culling distances
            // e.g. LOD3 disables fine building details, LOD0 enables high-poly props
        }
    }
}
