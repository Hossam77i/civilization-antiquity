using System.Collections.Generic;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Population;
using Game.Runtime;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Population
{
    /// <summary>
    /// Spawns real animated Quaternius citizens, workers, merchants, and livestock animals
    /// patrolling settlements, bazaars, harbor quays, temple colonnades, and agricultural plots.
    /// </summary>
    public sealed class PopulationRuntimeBridge : MonoBehaviour
    {
        private readonly Dictionary<uint, GameObject> _crowdMarkerObjects = new();
        private Transform _container;

        public int ActiveCrowdMarkerCount => _crowdMarkerObjects.Count;

        public void Synchronize(PopulationVisualSystem popSystem, Transform parentRoot = null)
        {
            if (popSystem == null) return;

            EnsureContainer(parentRoot);
            var catalog = VisualAssetCatalog.Instance;

            foreach (var kvp in popSystem.CrowdData)
            {
                var data = kvp.Value;
                if (_crowdMarkerObjects.ContainsKey(data.SettlementId)) continue;

                var root = SpawnSettlementCitizens(data, catalog);
                _crowdMarkerObjects[data.SettlementId] = root;
            }

            if (catalog != null && !_crowdMarkerObjects.ContainsKey(9001))
            {
                _crowdMarkerObjects[9001] = SpawnFayumAndMemphisInhabitants(catalog);
            }

            ApplyActivityAndDistanceLOD(popSystem);
        }

        private void ApplyActivityAndDistanceLOD(PopulationVisualSystem popSystem)
        {
            var cam = UnityEngine.Camera.main;
            Vector3 camPos = cam != null ? cam.transform.position : Vector3.zero;
            bool hasCam = cam != null;

            foreach (var kvp in _crowdMarkerObjects)
            {
                var groupGo = kvp.Value;
                if (groupGo == null) continue;

                // Cull faraway settlement walkers on high overview zoom (> 260m distance) to keep mobile frametime low
                if (hasCam)
                {
                    Vector2 sp = kvp.Key == 9001
                        ? NileGeography.FayumCenter
                        : NileGeography.GetSettlementWorldPosition(kvp.Key);
                    float dx = camPos.x - sp.x;
                    float dz = camPos.z - sp.y;
                    float dSq = dx * dx + dz * dz;
                    bool visible = dSq <= 420f * 420f;
                    if (groupGo.activeSelf != visible)
                        groupGo.SetActive(visible);
                }

                // Scale active walker subset cleanly by simulation activity density (epidemic/famine throttling)
                if (groupGo.activeSelf && popSystem.TryGetCrowdData(kvp.Key, out var crowd))
                {
                    float activeRatio = Mathf.Clamp(crowd.EpidemicSuppressionFactor, 0.25f, 1.0f);
                    int childCount = groupGo.transform.childCount;
                    int visibleCap = Mathf.Max(2, Mathf.RoundToInt(childCount * activeRatio));
                    for (int c = 0; c < childCount; c++)
                    {
                        var child = groupGo.transform.GetChild(c).gameObject;
                        bool shouldBeActive = c < visibleCap;
                        if (child.activeSelf != shouldBeActive)
                            child.SetActive(shouldBeActive);
                    }
                }
            }
        }

        private GameObject SpawnSettlementCitizens(SettlementCrowdDensityData data, VisualAssetCatalog catalog)
        {
            Vector2 settledPos = NileGeography.GetSettlementWorldPosition(data.SettlementId);
            float cx = settledPos.x;
            float cz = settledPos.y;
            float riverX = NileGeography.GetRiverCenterX(cz);

            var root = new GameObject($"Citizens_Settlement_{data.SettlementId}");
            root.transform.SetParent(_container, false);
            if (catalog == null) return root;

            if (data.SettlementId == 2) return SpawnPerRamsesCitizens(root, cx, cz, catalog);
            if (data.SettlementId == 3) return SpawnByblosCitizens(root, cx, cz, catalog);
            if (data.SettlementId == 4) return SpawnTimnaCitizens(root, cx, cz, catalog);

            // Settlement 1: Thebes Royal Capital & West Bank Farmland
            var urbanRoutes = new (float ax, float az, float bx, float bz, bool workStops, byte role)[]
            {
                // 0=scribe/priest, 1=merchant/porter, 2=soldier, 3=worker
                (cx - 14f, cz + 8f, cx - 2f, cz + 8f, true, 0),
                (cx - 4f, cz + 6f, cx + 2f, cz + 10f, true, 0),
                (cx - 12f, cz - 16f, cx - 2f, cz - 20f, true, 1),
                (cx - 6f, cz - 22f, cx - 14f, cz - 14f, false, 1),
                (cx - 20f, cz - 4f, cx - 12f, cz + 4f, true, 1),
                (cx - 19f, cz + 7f, cx - 8f, cz + 14f, false, 3),
                (cx - 10f, cz + 20f, cx + 8f, cz + 21f, false, 3),
                (cx + 15f, cz + 4f, cx + 23f, cz + 11f, true, 0),
                (cx + 12f, cz - 12f, cx + 22f, cz - 18f, false, 3),
                (cx + 24f, cz - 8f, cx + 20f, cz - 24f, true, 1),
                (cx + 4f, cz - 6f, cx + 12f, cz - 24f, false, 0),
                (cx + 10f, cz + 14f, cx + 25f, cz + 18f, false, 3),
                (cx - 8f, cz + 16f, cx - 15f, cz + 27f, true, 2),
                (cx + 26f, cz - 16f, cx + 32f, cz - 22f, true, 2),
                (cx - 3f, cz + 27f, cx + 6f, cz + 31f, true, 2),
                (cx + 16f, cz - 22f, cx + 6f, cz - 26f, false, 1)
            };

            for (int i = 0; i < urbanRoutes.Length; i++)
            {
                var r = urbanRoutes[i];
                GameObject prefab = (i % 4) switch
                {
                    0 => catalog.citizenMaleLinen,
                    1 => catalog.citizenFemaleDress,
                    2 => catalog.citizenMaleWorker,
                    _ => catalog.citizenFemaleWorker
                };
                SpawnWalkerWithProp(prefab, root.transform, $"Citizen_{i}", r.ax, r.az, r.bx, r.bz, 1.35f + (i % 3) * 0.25f, (i * 0.17f) % 1f, r.workStops, r.role, catalog);
            }

            // West Bank Field Farmers & Livestock
            float westX = riverX - NileGeography.GetRiverHalfWidth(cz) - 24f;
            for (int f = 0; f < 4; f++)
            {
                float fz = cz - 22f + f * 24f;
                GameObject farmCitizen = f % 2 == 0 ? catalog.citizenMaleWorker : catalog.citizenFemaleWorker;
                SpawnWalkerWithProp(farmCitizen, root.transform, $"Farmer_{f}", westX - 7f, fz, westX + 6f, fz + 3f, 1.05f, f * 0.25f, true, 1, catalog);
            }

            SpawnAnimal(catalog.animalOx, root.transform, "FieldOx_0", westX - 18f, cz - 10f, 1.0f, westX - 24f, cz - 6f);
            SpawnAnimal(catalog.animalOx, root.transform, "FieldOx_1", westX - 20f, cz + 18f, 1.0f, westX - 12f, cz + 22f);
            SpawnAnimal(catalog.animalHorse, root.transform, "ChariotSteed", cx + 29f, cz - 29f, 1.0f, cx + 33f, cz - 25f);
            SpawnAnimal(catalog.animalSheep, root.transform, "FlockSheep_0", cx + 35f, cz + 25f, 1.0f, cx + 41f, cz + 28f);
            SpawnAnimal(catalog.animalSheep, root.transform, "FlockSheep_1", cx + 39f, cz + 22f, 1.0f, cx + 34f, cz + 27f);
            return root;
        }

        private static GameObject SpawnPerRamsesCitizens(GameObject root, float cx, float cz, VisualAssetCatalog catalog)
        {
            var routes = new (float ax, float az, float bx, float bz, byte role)[]
            {
                (cx - 10f, cz + 4f, cx + 6f, cz + 4f, 0),
                (cx + 10f, cz - 14f, cx + 22f, cz - 14f, 2),
                (cx + 8f, cz - 18f, cx + 18f, cz - 8f, 2),
                (cx + 16f, cz - 12f, cx + 26f, cz - 20f, 2),
                (cx - 12f, cz - 6f, cx - 4f, cz + 8f, 1),
                (cx - 2f, cz + 16f, cx + 10f, cz + 22f, 3),
                (cx + 12f, cz + 8f, cx + 22f, cz + 16f, 0),
                (cx - 6f, cz - 18f, cx + 4f, cz - 18f, 1)
            };
            for (int i = 0; i < routes.Length; i++)
            {
                var r = routes[i];
                GameObject p = (r.role == 2) ? catalog.citizenMaleWorker : (i % 2 == 0 ? catalog.citizenMaleLinen : catalog.citizenFemaleDress);
                SpawnWalkerWithProp(p, root.transform, $"DeltaCitizen_{i}", r.ax, r.az, r.bx, r.bz, 1.45f, i * 0.19f, true, r.role, catalog);
            }
            SpawnAnimal(catalog.animalHorse, root.transform, "DeltaCavalryA", cx + 22f, cz + 12f, 1.0f, cx + 26f, cz + 14f);
            SpawnAnimal(catalog.animalHorse, root.transform, "DeltaCavalryB", cx + 25f, cz + 10f, 1.0f, cx + 29f, cz + 12f);
            SpawnAnimal(catalog.animalOx, root.transform, "DeltaOx", cx + 14f, cz + 26f, 1.0f, cx + 20f, cz + 28f);
            return root;
        }

        private static GameObject SpawnByblosCitizens(GameObject root, float cx, float cz, VisualAssetCatalog catalog)
        {
            var routes = new (float ax, float az, float bx, float bz, byte role)[]
            {
                (331f, cz + 6f, 344f, cz + 2f, 1),
                (331f, cz - 6f, 342f, cz - 10f, 1),
                (cx - 10f, cz + 6f, cx - 2f, cz - 6f, 0),
                (cx - 6f, cz + 10f, cx + 6f, cz + 12f, 3),
                (cx + 4f, cz - 12f, cx + 14f, cz - 6f, 3),
                (cx + 12f, cz + 4f, cx + 20f, cz + 14f, 0),
                (334f, cz + 12f, 344f, cz + 14f, 2)
            };
            for (int i = 0; i < routes.Length; i++)
            {
                var r = routes[i];
                GameObject p = i % 3 == 0 ? catalog.citizenMaleLinen : (i % 3 == 1 ? catalog.citizenFemaleDress : catalog.citizenMaleWorker);
                SpawnWalkerWithProp(p, root.transform, $"ByblosCitizen_{i}", r.ax, r.az, r.bx, r.bz, 1.35f, i * 0.21f, true, r.role, catalog);
            }
            return root;
        }

        private static GameObject SpawnTimnaCitizens(GameObject root, float cx, float cz, VisualAssetCatalog catalog)
        {
            var routes = new (float ax, float az, float bx, float bz, byte role)[]
            {
                (cx + 6f, cz + 8f, cx - 2f, cz + 4f, 3),
                (cx + 12f, cz - 6f, cx + 2f, cz - 8f, 3),
                (cx - 6f, cz + 2f, cx - 14f, cz - 4f, 1),
                (cx - 16f, cz - 10f, cx - 8f, cz - 16f, 2),
                (cx - 10f, cz - 14f, cx - 18f, cz - 6f, 2),
                (cx, cz - 6f, cx + 6f, cz + 2f, 0)
            };
            for (int i = 0; i < routes.Length; i++)
            {
                var r = routes[i];
                GameObject p = (i % 2 == 0) ? catalog.citizenMaleWorker : catalog.citizenMaleLinen;
                SpawnWalkerWithProp(p, root.transform, $"TimnaMiner_{i}", r.ax, r.az, r.bx, r.bz, 1.20f, i * 0.22f, true, r.role, catalog);
            }
            SpawnAnimal(catalog.animalOx, root.transform, "SinaiPackOx", cx - 12f, cz + 6f, 0.95f, cx - 6f, cz + 8f);
            return root;
        }

        private GameObject SpawnFayumAndMemphisInhabitants(VisualAssetCatalog catalog)
        {
            var root = new GameObject("Citizens_RegionalLandmarks");
            root.transform.SetParent(_container, false);

            Vector2 f = NileGeography.FayumCenter;
            SpawnWalkerWithProp(catalog.citizenMaleWorker, root.transform, "FayumFarmer_0", f.x + 28f, f.y + 4f, f.x + 38f, f.y + 10f, 1.1f, 0.1f, true, 1, catalog);
            SpawnWalkerWithProp(catalog.citizenFemaleWorker, root.transform, "FayumFarmer_1", f.x - 28f, f.y - 6f, f.x - 36f, f.y + 4f, 1.1f, 0.5f, true, 1, catalog);
            SpawnAnimal(catalog.animalSheep, root.transform, "FayumSheep_0", f.x + 29f, f.y - 12f, 1.0f, f.x + 34f, f.y - 16f);
            SpawnAnimal(catalog.animalOx, root.transform, "FayumOx_0", f.x - 26f, f.y + 10f, 1.0f, f.x - 32f, f.y + 14f);

            Vector2 m = NileGeography.MemphisCenter;
            SpawnWalkerWithProp(catalog.citizenMaleLinen, root.transform, "MemphisVizierScribe", m.x - 4f, m.y + 4f, m.x + 10f, m.y + 4f, 1.3f, 0.2f, true, 0, catalog);
            SpawnWalkerWithProp(catalog.citizenFemaleDress, root.transform, "MemphisCitizen", m.x + 12f, m.y - 4f, m.x - 6f, m.y - 10f, 1.35f, 0.6f, false, 1, catalog);

            Vector2 s = NileGeography.SaqqaraCenter;
            SpawnWalkerWithProp(catalog.citizenMaleLinen, root.transform, "SaqqaraPriest", s.x + 12f, s.y - 4f, s.x + 12f, s.y + 6f, 1.0f, 0.3f, true, 0, catalog);
            return root;
        }

        private static void SpawnWalkerWithProp(GameObject prefab, Transform parent, string name,
            float ax, float az, float bx, float bz, float speed, float phase, bool workStops, byte role, VisualAssetCatalog catalog)
        {
            if (prefab == null) return;
            float ga = NileGeography.SampleGroundHeight(ax, az);
            float gb = NileGeography.SampleGroundHeight(bx, bz);
            var go = NileGeography.SpawnAt(prefab, parent, name, new Vector3(ax, ga, az), 0f, 1.0f);
            var walker = go.AddComponent<CitizenWalkerBehaviour>();
            walker.Configure(new Vector3(ax, ga, az), new Vector3(bx, gb, bz), speed, phase, workStops);
            walker.ConfigureRole(alignTerrainNormal: false, preferRun: false, personalRadius: 0.48f, referenceClipSpeed: 1.50f, strideDustInterval: 1.95f, dustScale: 0.34f);

            WorldSpatialPhysics.FitBoxCollider(go, false, 0.45f, 1.65f);
            var cid = go.AddComponent<WorldEntityIdentifier>();
            cid.Bind(SelectionEntityType.CitizenWorker, (uint)Mathf.Abs(name.GetHashCode() & 0x7FFF) + 100u, role, name);

            // Attach authentic Bronze Age handheld prop by social role
            if (catalog != null)
            {
                if (role == 0 && (catalog.scroll ?? catalog.staff) != null)
                {
                    var prop = UnityEngine.Object.Instantiate(catalog.scroll ?? catalog.staff, go.transform, false);
                    prop.transform.localPosition = new Vector3(0.28f, 1.05f, 0.22f);
                    prop.transform.localScale = Vector3.one * 0.85f;
                }
                else if (role == 1 && catalog.wickerBasket != null)
                {
                    var prop = UnityEngine.Object.Instantiate(catalog.wickerBasket, go.transform, false);
                    prop.transform.localPosition = new Vector3(-0.30f, 0.88f, 0.20f);
                    prop.transform.localScale = Vector3.one * 0.72f;
                }
                else if (role == 2)
                {
                    if (catalog.shield != null)
                    {
                        var sh = UnityEngine.Object.Instantiate(catalog.shield, go.transform, false);
                        sh.transform.localPosition = new Vector3(-0.36f, 0.98f, 0.18f);
                        sh.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    }
                    if (catalog.sword != null)
                    {
                        var sw = UnityEngine.Object.Instantiate(catalog.sword, go.transform, false);
                        sw.transform.localPosition = new Vector3(0.32f, 0.95f, 0.22f);
                        sw.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
                    }
                }
            }
        }

        private static void SpawnAnimal(GameObject prefab, Transform parent, string name, float ax, float az, float scale, float bx, float bz)
        {
            if (prefab == null) return;
            float ga = NileGeography.SampleGroundHeight(ax, az);
            float gb = NileGeography.SampleGroundHeight(bx, bz);
            var go = NileGeography.SpawnAt(prefab, parent, name, new Vector3(ax, ga, az), 0f, scale);
            var walker = go.AddComponent<CitizenWalkerBehaviour>();
            walker.Configure(new Vector3(ax, ga, az), new Vector3(bx, gb, bz), 0.75f, 0.2f, false);
            walker.pauseDuration = 2.6f;
            bool isHorse = name.Contains("Horse") || name.Contains("Steed");
            bool isSheep = name.Contains("Sheep");
            walker.ConfigureRole(
                alignTerrainNormal: true,
                preferRun: isHorse,
                personalRadius: isSheep ? 0.42f : 0.72f,
                referenceClipSpeed: isHorse ? 1.75f : 0.90f,
                strideDustInterval: isHorse ? 1.4f : 1.7f,
                dustScale: isSheep ? 0.28f : 0.45f);

            WorldSpatialPhysics.FitBoxCollider(go, false, 0.55f, 1.35f);
            var aid = go.AddComponent<WorldEntityIdentifier>();
            byte species = (byte)(isHorse ? 2 : (isSheep ? 1 : 0));
            aid.Bind(SelectionEntityType.LivestockAnimal, (uint)Mathf.Abs(name.GetHashCode() & 0x7FFF) + 500u, species, name);
        }

        private void EnsureContainer(Transform parentRoot)
        {
            if (_container == null)
            {
                var go = new GameObject("PopulationContainer");
                if (parentRoot != null) go.transform.SetParent(parentRoot, false);
                else go.transform.SetParent(transform, false);
                _container = go.transform;
            }
        }

        public void Cleanup()
        {
            foreach (var kvp in _crowdMarkerObjects)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _crowdMarkerObjects.Clear();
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
