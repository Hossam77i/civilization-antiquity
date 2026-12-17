using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Population;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Military;
using Game.Runtime;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Military
{
    /// <summary>
    /// Instantiates Egyptian Medjay & Infantry formations using real Quaternius rigged characters,
    /// shields, swords, banners, and camp tents/weapon racks.
    /// </summary>
    public sealed class MilitaryRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _formationObjects = new();
        private Transform _container;

        public int ActiveFormationCount => _formationObjects.Count;

        public void Synchronize(MilitaryVisualSystem militarySystem, Transform parentRoot = null)
        {
            if (militarySystem == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;

            foreach (var kvp in militarySystem.Formations)
            {
                var f = kvp.Value;
                if (_formationObjects.ContainsKey(f.FormationId)) continue;

                var formGo = BuildFormation(f, catalog);
                var ident = formGo.AddComponent<WorldEntityIdentifier>();
                ident.Bind(SelectionEntityType.MilitaryFormation, f.FormationId);
                WorldSpatialPhysics.FitBoxCollider(formGo, false, 0.90f, 2.0f);
                _formationObjects[f.FormationId] = formGo;
            }
        }

        private GameObject BuildFormation(FormationVisualDescriptor f, VisualAssetCatalog catalog)
        {
            float fx = f.Position.X + 28f;
            float fz = f.Position.Y + 38f;

            if (NileGeography.IsInRiverChannel(fx, fz, 12f))
            {
                fx = NileGeography.GetRiverCenterX(fz) + NileGeography.GetRiverHalfWidth(fz) + 26f;
            }

            var root = new GameObject($"Formation_{f.FormationId}_{f.Name}");
            root.transform.SetParent(_container, false);
            if (catalog == null) return root;

            int soldiers = (int)Mathf.Clamp((f.TotalHeadcount / 45) + 3, 3, 6);
            for (int s = 0; s < soldiers; s++)
            {
                int col = s % 3;
                int row = s / 3;
                float sx = fx + (col - 1) * 2.4f;
                float sz = fz + row * 2.6f;

                GameObject soldierPrefab = (s % 2 == 0) ? catalog.citizenMaleWorker : catalog.citizenMaleLinen;
                if (soldierPrefab == null) continue;

                float gy = NileGeography.SampleGroundHeight(sx, sz);
                var go = NileGeography.SpawnAt(soldierPrefab, root.transform, $"Soldier_{s}", new Vector3(sx, gy, sz), 180f, 1.18f);

                // Gentle guard patrol / readiness shift
                var walker = go.AddComponent<CitizenWalkerBehaviour>();
                walker.Configure(new Vector3(sx, gy, sz), new Vector3(sx, gy, sz + 2.5f), 0.9f, s * 0.2f, false);
                walker.pauseDuration = 3.5f;
                walker.ConfigureRole(alignTerrainNormal: false, preferRun: s % 2 == 0, personalRadius: 0.50f, referenceClipSpeed: 1.45f, strideDustInterval: 1.7f, dustScale: 0.38f);
            }

            // Standard banner, camp tent & weapon rack
            NileGeography.SpawnGrounded(catalog.flagRed ?? catalog.bannerBlue, root.transform, "RegimentBanner", fx - 3.5f, fz - 1.5f, 0f, 1.0f);
            if (f.IsFortifiedCamp)
            {
                NileGeography.SpawnGrounded(catalog.tent, root.transform, "CampTent", fx + 5.5f, fz - 2.0f, -45f, 1.0f);
                NileGeography.SpawnGrounded(catalog.weaponRack, root.transform, "CampWeapons", fx + 2.5f, fz - 3.0f, 0f, 1.0f);
            }

            return root;
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("MilitaryContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _formationObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _formationObjects.Clear();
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
