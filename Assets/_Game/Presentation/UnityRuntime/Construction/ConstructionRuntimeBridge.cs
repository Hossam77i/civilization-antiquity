using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Construction;
using Game.Runtime;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Construction
{
    /// <summary>
    /// Instantiates real multi-stage construction sites using KayKit scaffolding, tiered building stages,
    /// cut limestone blocks, wheelbarrows, and finished monumental prefabs.
    /// </summary>
    public sealed class ConstructionRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _siteObjects = new();
        private readonly Dictionary<uint, ProjectVisualStage> _siteStages = new();
        private Transform _container;

        public int ActiveConstructionSiteCount => _siteObjects.Count;

        public void Synchronize(ConstructionVisualSystem constrSystem, Transform parentRoot = null)
        {
            if (constrSystem == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;

            foreach (var kvp in constrSystem.Sites)
            {
                var site = kvp.Value;
                bool stageAdvanced = false;
                if (_siteObjects.TryGetValue(site.ProjectId, out var existing))
                {
                    if (_siteStages.TryGetValue(site.ProjectId, out var prev) && prev != site.VisualStage)
                    {
                        Destroy(existing);
                        _siteObjects.Remove(site.ProjectId);
                        stageAdvanced = site.VisualStage > prev;
                    }
                    else
                    {
                        continue;
                    }
                }

                var go = BuildSite(site, catalog);
                var ident = go.AddComponent<WorldEntityIdentifier>();
                ident.Bind(SelectionEntityType.MonumentProject, site.ProjectId);
                WorldSpatialPhysics.FitBoxCollider(go, true, 0.80f, 2.5f);
                if (stageAdvanced)
                {
                    var col = go.GetComponent<BoxCollider>();
                    Vector3 center = col != null ? go.transform.position + col.center : go.transform.position;
                    PhysicalFeedbackSystem.Active?.PlayConstructionDebris(center);
                }
                _siteObjects[site.ProjectId] = go;
                _siteStages[site.ProjectId] = site.VisualStage;
            }
        }

        private GameObject BuildSite(ConstructionSiteVisualData site, VisualAssetCatalog catalog)
        {
            Vector2 worldSite = NileGeography.GetMonumentWorldPosition(site.SitePosition, site.ProjectId);
            float sx = worldSite.x;
            float sz = worldSite.y;

            var root = new GameObject($"ConstructionSite_{site.ProjectId}_{site.Name}");
            root.transform.SetParent(_container, false);
            if (catalog == null) return root;

            GameObject mainStagePrefab = site.VisualStage switch
            {
                ProjectVisualStage.SiteSurveyAndClearing or ProjectVisualStage.FoundationExcavation => catalog.buildingScaffolding,
                ProjectVisualStage.RampedScaffoldingCore => catalog.buildingStageA,
                ProjectVisualStage.RisingSuperstructure => catalog.buildingStageB,
                ProjectVisualStage.CasingAndPolishing => catalog.buildingStageC,
                _ => (site.ProjectId % 2 == 0) ? catalog.buildingStageC : catalog.egyptianTemple
            };

            NileGeography.SpawnGrounded(mainStagePrefab, root.transform, "MonumentStructure", sx, sz, 0f, 1.15f);

            if (site.VisualStage < ProjectVisualStage.DedicatedCompletedMonument)
            {
                NileGeography.SpawnGrounded(catalog.buildingScaffolding, root.transform, "SideScaffolding", sx + 6.5f, sz + 2f, 90f, 0.8f);
                NileGeography.SpawnGrounded(catalog.resourceStone, root.transform, "StoneStockpileA", sx - 6.5f, sz - 3f, 20f, 1.0f);
                NileGeography.SpawnGrounded(catalog.resourceLumber, root.transform, "TimberBeams", sx - 5.5f, sz + 5f, -35f, 1.0f);
                NileGeography.SpawnGrounded(catalog.wheelbarrow, root.transform, "WorkBarrow", sx + 3f, sz - 6f, 45f, 1.0f);
            }
            else
            {
                NileGeography.SpawnGrounded(catalog.flagYellow, root.transform, "DedicationBanner", sx + 5f, sz - 5f, 0f, 1.0f);
            }

            return root;
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("ConstructionContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _siteObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _siteObjects.Clear();
            _siteStages.Clear();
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
