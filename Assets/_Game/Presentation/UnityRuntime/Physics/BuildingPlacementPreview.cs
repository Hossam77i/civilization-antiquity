using System;
using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Terrain;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Physics
{
    /// <summary>
    /// Grounded placement validation preview ring + orientable 3D structure ghost that turns
    /// emerald-gold on clear buildable soil and coral-red when blocked by Nile water or colliders.
    /// </summary>
    public sealed class BuildingPlacementPreview : MonoBehaviour
    {
        private GameObject _previewRing;
        private GameObject _ghostStructure;
        private string _ghostCardId = string.Empty;
        private MeshRenderer _mr;
        private Material _validMat;
        private Material _blockedMat;

        public Vector3 CurrentWorldPos { get; private set; }
        public float CurrentYaw { get; private set; }
        public float CurrentRadius { get; private set; } = 7f;
        public bool SnapToGrid { get; set; }
        public bool IsActive => _previewRing != null && _previewRing.activeSelf;
        public WorldSpatialPhysics.PlacementValidationResult LastValidation { get; private set; }

        public WorldSpatialPhysics.PlacementValidationResult ShowPlacement(string cardId, Vector3 worldPos, float yawDegrees, float footprintRadius = 7f)
        {
            EnsureBuilt();
            CurrentRadius = Mathf.Max(4f, footprintRadius);
            CurrentYaw = yawDegrees % 360f;
            float px = SnapToGrid ? (float)Math.Round(worldPos.x / 6f) * 6f : worldPos.x;
            float pz = SnapToGrid ? (float)Math.Round(worldPos.z / 6f) * 6f : worldPos.z;
            float gy = NileGeography.SampleGroundHeight(px, pz);
            CurrentWorldPos = new Vector3(px, gy, pz);

            LastValidation = WorldSpatialPhysics.ValidatePlacement(px, pz, CurrentRadius);
            bool canPlace = LastValidation == WorldSpatialPhysics.PlacementValidationResult.Valid;

            _previewRing.transform.position = new Vector3(px, gy + 0.30f, pz);
            _previewRing.transform.localScale = new Vector3(CurrentRadius, 1f, CurrentRadius);
            if (_mr != null) _mr.sharedMaterial = canPlace ? _validMat : _blockedMat;
            _previewRing.SetActive(true);

            RebuildGhostIfNeeded(cardId);
            if (_ghostStructure != null)
            {
                _ghostStructure.transform.position = new Vector3(px, gy + 0.05f, pz);
                _ghostStructure.transform.rotation = Quaternion.Euler(0f, CurrentYaw, 0f);
                _ghostStructure.SetActive(true);
            }
            return LastValidation;
        }

        public void ShowPreview(Vector3 worldPos, float footprintRadius = 6f)
        {
            ShowPlacement(string.Empty, worldPos, CurrentYaw, footprintRadius);
        }

        public void RotateStep(float deltaDeg = 45f)
        {
            if (!IsActive) return;
            ShowPlacement(_ghostCardId, CurrentWorldPos, CurrentYaw + deltaDeg, CurrentRadius);
        }

        public void HidePreview()
        {
            if (_previewRing != null) _previewRing.SetActive(false);
            if (_ghostStructure != null) _ghostStructure.SetActive(false);
        }

        private void RebuildGhostIfNeeded(string cardId)
        {
            if (string.IsNullOrEmpty(cardId))
            {
                if (_ghostStructure != null) _ghostStructure.SetActive(false);
                _ghostCardId = string.Empty;
                return;
            }
            if (_ghostCardId == cardId && _ghostStructure != null) return;
            if (_ghostStructure != null) { Destroy(_ghostStructure); _ghostStructure = null; }
            _ghostCardId = cardId;

            var catalog = VisualAssetCatalog.Instance;
            if (catalog == null) return;
            GameObject prefab = cardId switch
            {
                "con_granary" => catalog.granaryHouse ?? catalog.granarySilo,
                "con_foundry" => catalog.buildingBlacksmith ?? catalog.buildingHomeB,
                "con_market" => catalog.buildingMarket ?? catalog.stallRed,
                "con_temple" => catalog.egyptianTemple ?? catalog.buildingStageC,
                _ => catalog.buildingHomeA
            };
            if (prefab == null) return;
            _ghostStructure = Instantiate(prefab, transform, false);
            _ghostStructure.name = $"PlacementGhost_{cardId}";
            _ghostStructure.transform.localScale = Vector3.one * 0.90f;
            foreach (var col in _ghostStructure.GetComponentsInChildren<Collider>(true))
                col.enabled = false;
        }

        private void EnsureBuilt()
        {
            if (_previewRing != null) return;
            _previewRing = new GameObject("BuildingPlacementPreviewRing");
            _previewRing.transform.SetParent(transform, false);
            var mf = _previewRing.AddComponent<MeshFilter>();
            _mr = _previewRing.AddComponent<MeshRenderer>();

            const int segs = 28;
            var verts = new Vector3[segs * 2];
            var colors = new Color32[verts.Length];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * 0.84f, 0f, s * 0.84f);
                verts[i * 2 + 1] = new Vector3(c * 1.0f, 0f, s * 1.0f);
                colors[i * 2] = new Color32(255, 255, 255, 255);
                colors[i * 2 + 1] = new Color32(255, 255, 255, 255);
                uvs[i * 2] = new Vector2(0f, i / (float)segs);
                uvs[i * 2 + 1] = new Vector2(1f, i / (float)segs);
                int next = ((i + 1) % segs) * 2;
                int bi = i * 2;
                tris[i * 6] = bi; tris[i * 6 + 1] = bi + 1; tris[i * 6 + 2] = next + 1;
                tris[i * 6 + 3] = bi; tris[i * 6 + 4] = next + 1; tris[i * 6 + 5] = next;
            }
            var mesh = new Mesh { name = "PlacementPreviewMesh" };
            mesh.vertices = verts; mesh.triangles = tris; mesh.colors32 = colors; mesh.uv = uvs;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mf.sharedMesh = mesh;

            _validMat = MaterialLibrary.Instance.CropGreenMaterial ?? MaterialLibrary.Instance.GoldMaterial;
            _blockedMat = MaterialLibrary.Instance.GetOrCreateMaterial("PlacementPreviewBlocked", new Color(0.86f, 0.25f, 0.22f, 1f));
            _mr.sharedMaterial = _validMat;
            _previewRing.SetActive(false);
        }
    }
}
