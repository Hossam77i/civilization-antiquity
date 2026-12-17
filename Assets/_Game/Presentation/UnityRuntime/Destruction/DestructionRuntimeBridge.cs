using System.Collections.Generic;
using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Rendering;
using Game.Presentation.World.Destruction;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Destruction
{
    /// <summary>
    /// Unity runtime bridge for natural hazards, structural damage, and rubble piles.
    /// Synchronizes destruction visual descriptors into rubble debris and burnt overlay meshes.
    /// </summary>
    public sealed class DestructionRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _rubbleObjects = new();

        public int ActiveRubbleCount => _rubbleObjects.Count;

        public void Synchronize(DestructionVisualSystem destructionSystem, Transform parentRoot = null)
        {
            if (destructionSystem == null) return;

            foreach (var kvp in destructionSystem.Disasters)
            {
                uint id = kvp.Key;
                var dis = kvp.Value;

                if (!_rubbleObjects.TryGetValue(id, out var rGo))
                {
                    rGo = new GameObject($"DisasterRubble_{id}_{dis.DisasterType}");
                    if (parentRoot != null) rGo.transform.SetParent(parentRoot);

                    var mf = rGo.AddComponent<MeshFilter>();
                    var mr = rGo.AddComponent<MeshRenderer>();

                    mf.sharedMesh = ProceduralMeshKit.CreateBoxMesh(
                        new Vector3(dis.ImpactRadiusMeters * 0.15f, 0.8f, dis.ImpactRadiusMeters * 0.15f),
                        MaterialLibrary.ColorNileSilt
                    );
                    mr.sharedMaterial = MaterialLibrary.Instance.MudbrickMaterial;
                    // Only show physical rubble when actual buildings were structurally destroyed (never for outbreaks/famine markers)
                    mr.enabled = dis.SeverityTier >= 3 && dis.DisasterType.ToString().IndexOf("Collapse", System.StringComparison.OrdinalIgnoreCase) >= 0;

                    rGo.transform.position = new Vector3(dis.CenterPosition.X, 0.1f, dis.CenterPosition.Y);
                    _rubbleObjects[id] = rGo;
                }
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _rubbleObjects)
            {
                if (kvp.Value != null) Object.Destroy(kvp.Value);
            }
            _rubbleObjects.Clear();
        }

        public void OnDestroy()
        {
            Cleanup();
        }
    }
}
