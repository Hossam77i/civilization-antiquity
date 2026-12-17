using System.Collections.Generic;
using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Rendering;
using Game.Presentation.World.Environment;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Environment
{
    /// <summary>
    /// Unity runtime bridge for mobile-conscious environmental visual effects (VFX).
    /// Renders procedural low-poly atmospheric dust wisps, workshop kiln smoke plumes,
    /// ceremonial brazier flames, temple incense, road cart dust, and water froth.
    /// Strictly maintains zero steady-state managed allocations.
    /// </summary>
    public sealed class VfxRuntimeBridge : MonoBehaviour
    {
        private readonly List<GameObject> _dustWispObjects = new();
        private readonly List<GameObject> _workshopSmokeObjects = new();
        private readonly List<GameObject> _brazierFlameObjects = new();
        private readonly List<GameObject> _templeIncenseObjects = new();
        private readonly List<GameObject> _roadDustObjects = new();
        private readonly List<GameObject> _waterFrothObjects = new();
        private GameObject _selectionRingGo;
        private GameObject _actionPulseGo;
        private float _pulseRemaining;
        private Transform _vfxRoot;
        private bool _isInitialized;
        private float _timeAccumulator;

        public int ActiveVfxCount => _dustWispObjects.Count + _workshopSmokeObjects.Count;
        public int TotalCinematicVfxCount => _dustWispObjects.Count + _workshopSmokeObjects.Count + 
                                             _brazierFlameObjects.Count + _templeIncenseObjects.Count + 
                                             _roadDustObjects.Count + _waterFrothObjects.Count;

        public void Initialize(Transform vfxRoot = null)
        {
            if (_isInitialized) return;

            var root = vfxRoot != null ? vfxRoot : transform;
            _vfxRoot = root;

            // 1. Pre-allocate 4 desert dust wisps for atmospheric ambient motion
            for (int i = 0; i < 4; i++)
            {
                var dustGo = new GameObject($"VFX_DustWisp_{i + 1}");
                dustGo.transform.SetParent(root, false);

                var mf = dustGo.AddComponent<MeshFilter>();
                var mr = dustGo.AddComponent<MeshRenderer>();

                mf.sharedMesh = ProceduralMeshKit.CreateBoxMesh(new Vector3(45f, 0.4f, 8f), new Color32(230, 205, 155, 65));
                mr.sharedMaterial = MaterialLibrary.Instance.DesertTerrainMaterial;
                mr.enabled = false;

                dustGo.transform.position = new Vector3(i * 120f - 180f, 1.5f, i * 80f - 120f);
                _dustWispObjects.Add(dustGo);
            }

            // 2. Pre-allocate 3 workshop kiln smoke plumes
            for (int i = 0; i < 3; i++)
            {
                var smokeGo = new GameObject($"VFX_KilnSmoke_{i + 1}");
                smokeGo.transform.SetParent(root, false);

                var mf = smokeGo.AddComponent<MeshFilter>();
                var mr = smokeGo.AddComponent<MeshRenderer>();

                mf.sharedMesh = ProceduralMeshKit.CreateCylinderMesh(1.5f, 9.0f, 6, new Color32(110, 100, 95, 120));
                mr.sharedMaterial = MaterialLibrary.Instance.MudbrickMaterial;
                mr.enabled = false;

                smokeGo.transform.position = new Vector3(i * 85f - 40f, 4.5f, i * 60f - 30f);
                _workshopSmokeObjects.Add(smokeGo);
            }

            // 3. Pre-allocate 6 ceremonial brazier flame tongues (Karnak dromos & palace gates)
            Vector3[] brazierPositions = new Vector3[]
            {
                new Vector3(-6f, 1.8f, -42f),
                new Vector3(6f, 1.8f, -42f),
                new Vector3(-4f, 1.8f, -25f),
                new Vector3(4f, 1.8f, -25f),
                new Vector3(32f, 1.8f, -22f),
                new Vector3(38f, 1.8f, -22f)
            };

            for (int i = 0; i < brazierPositions.Length; i++)
            {
                var flameGo = new GameObject($"VFX_BrazierFlame_{i + 1}");
                flameGo.transform.SetParent(root, false);

                var mf = flameGo.AddComponent<MeshFilter>();
                var mr = flameGo.AddComponent<MeshRenderer>();

                mf.sharedMesh = ProceduralMeshKit.CreateStylizedFlamePlumeMesh(1.6f, 0.55f, new Color32(255, 245, 140, 255), new Color32(255, 65, 10, 255));
                mr.sharedMaterial = MaterialLibrary.Instance.BronzeMaterial;
                mr.enabled = false;

                flameGo.transform.position = brazierPositions[i];
                _brazierFlameObjects.Add(flameGo);
            }

            // 4. Pre-allocate 2 temple incense smoke plumes
            Vector3[] incensePositions = new Vector3[]
            {
                new Vector3(0f, 3.5f, -48f),
                new Vector3(10f, 3.5f, -40f)
            };

            for (int i = 0; i < incensePositions.Length; i++)
            {
                var incGo = new GameObject($"VFX_TempleIncense_{i + 1}");
                incGo.transform.SetParent(root, false);

                var mf = incGo.AddComponent<MeshFilter>();
                var mr = incGo.AddComponent<MeshRenderer>();

                mf.sharedMesh = ProceduralMeshKit.CreateStylizedSmokePuffMesh(0.85f, new Color32(235, 230, 220, 110));
                mr.sharedMaterial = MaterialLibrary.Instance.PlasterWhiteMaterial;
                mr.enabled = false;

                incGo.transform.position = incensePositions[i];
                _templeIncenseObjects.Add(incGo);
            }

            // 5. Pre-allocate 4 urban road & cart dust puffs
            Vector3[] roadDustPositions = new Vector3[]
            {
                new Vector3(15f, 0.4f, 12f),
                new Vector3(-12f, 0.4f, 8f),
                new Vector3(-25f, 0.4f, 2f),
                new Vector3(18f, 0.4f, 28f)
            };

            for (int i = 0; i < roadDustPositions.Length; i++)
            {
                var rDustGo = new GameObject($"VFX_RoadDust_{i + 1}");
                rDustGo.transform.SetParent(root, false);

                var mf = rDustGo.AddComponent<MeshFilter>();
                var mr = rDustGo.AddComponent<MeshRenderer>();

                mf.sharedMesh = ProceduralMeshKit.CreateStylizedSmokePuffMesh(1.2f, new Color32(215, 195, 155, 75));
                mr.sharedMaterial = MaterialLibrary.Instance.DesertTerrainMaterial;
                mr.enabled = false;

                rDustGo.transform.position = roadDustPositions[i];
                _roadDustObjects.Add(rDustGo);
            }

            // 6. Pre-allocate 3 harbor wake & water froth meshes
            Vector3[] frothPositions = new Vector3[]
            {
                new Vector3(-32f, 0.12f, -5f),
                new Vector3(-34f, 0.12f, 2f),
                new Vector3(-30f, 0.12f, 8f)
            };

            for (int i = 0; i < frothPositions.Length; i++)
            {
                var frothGo = new GameObject($"VFX_WaterFroth_{i + 1}");
                frothGo.transform.SetParent(root, false);

                var mf = frothGo.AddComponent<MeshFilter>();
                var mr = frothGo.AddComponent<MeshRenderer>();

                mf.sharedMesh = ProceduralMeshKit.CreateStylizedWaterFrothMesh(3.5f, 8.0f, new Color32(245, 250, 255, 160));
                mr.sharedMaterial = MaterialLibrary.Instance.PlasterWhiteMaterial;
                mr.enabled = false;

                frothGo.transform.position = frothPositions[i];
                _waterFrothObjects.Add(frothGo);
            }

            // 7. Pre-allocated Golden Selection Ring & Action Feedback Ring (zero steady-state allocations)
            _selectionRingGo = BuildRingMeshObject("VFX_SelectionRing", root, 1.0f, 0.86f, new Color32(250, 205, 72, 240));
            _selectionRingGo.SetActive(false);

            _actionPulseGo = BuildRingMeshObject("VFX_ActionPulseRing", root, 1.0f, 0.80f, new Color32(110, 235, 165, 240));
            _actionPulseGo.SetActive(false);

            _isInitialized = true;
        }

        private float _selectionBaseRadius = 10f;
        private Transform _trackedSelectionTarget;

        public void ShowSelectionRing(Vector3 worldPos, float radiusMeters = 10f, Transform trackedTarget = null)
        {
            if (!_isInitialized) Initialize(_vfxRoot);
            if (_selectionRingGo == null) return;
            _selectionBaseRadius = Mathf.Max(2.2f, radiusMeters);
            _trackedSelectionTarget = trackedTarget;
            Vector3 p = trackedTarget != null ? trackedTarget.position : worldPos;
            _selectionRingGo.transform.position = new Vector3(p.x, p.y + 0.35f, p.z);
            _selectionRingGo.transform.localScale = new Vector3(_selectionBaseRadius, 1f, _selectionBaseRadius);
            _selectionRingGo.SetActive(true);
        }

        public void HideSelectionRing()
        {
            _trackedSelectionTarget = null;
            if (_selectionRingGo != null) _selectionRingGo.SetActive(false);
        }

        public void PlayActionPulse(Vector3 worldPos, float baseRadius = 8f)
        {
            if (!_isInitialized) Initialize(_vfxRoot);
            if (_actionPulseGo == null) return;
            _actionPulseGo.transform.position = new Vector3(worldPos.x, worldPos.y + 0.45f, worldPos.z);
            _actionPulseGo.transform.localScale = new Vector3(baseRadius, 1f, baseRadius);
            _pulseRemaining = 0.85f;
            _actionPulseGo.SetActive(true);
        }

        private static GameObject BuildRingMeshObject(string name, Transform parent, float outerR, float innerR, Color32 col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();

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
                verts[i * 2] = new Vector3(c * innerR, 0f, s * innerR);
                verts[i * 2 + 1] = new Vector3(c * outerR, 0f, s * outerR);
                colors[i * 2] = col;
                colors[i * 2 + 1] = col;
                uvs[i * 2] = new Vector2(0f, i / (float)segs);
                uvs[i * 2 + 1] = new Vector2(1f, i / (float)segs);

                int next = ((i + 1) % segs) * 2;
                int bi = i * 2;
                tris[i * 6] = bi;
                tris[i * 6 + 1] = bi + 1;
                tris[i * 6 + 2] = next + 1;
                tris[i * 6 + 3] = bi;
                tris[i * 6 + 4] = next + 1;
                tris[i * 6 + 5] = next;
            }
            var mesh = new Mesh { name = name + "_Mesh" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.colors32 = colors;
            mesh.uv = uvs;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            mr.sharedMaterial = name.Contains("Selection")
                ? MaterialLibrary.Instance.GetOrCreateMaterial("SelectionRingBrightGold", new Color(1.0f, 0.85f, 0.22f, 1.0f))
                : (MaterialLibrary.Instance.GoldMaterial ?? MaterialLibrary.Instance.DesertTerrainMaterial);
            return go;
        }

        public void Synchronize(EnvironmentVisualSystem envSystem, float deltaSeconds)
        {
            if (!_isInitialized) Initialize(transform);
            if (envSystem == null) return;

            _timeAccumulator += deltaSeconds;
            float t = _timeAccumulator;

            // Global wind parameters
            float windSpeed = envSystem.Atmosphere.WindSpeedKmh;
            float windAngle = envSystem.Atmosphere.WindHeadingDegrees * Mathf.Deg2Rad;
            Vector3 windDir = new Vector3(Mathf.Cos(windAngle), 0f, Mathf.Sin(windAngle));
            float windDrift = deltaSeconds * (windSpeed * 0.4f);

            // 1. Desert Dust Wisps: Drift continuously along wind direction with bounds wrap
            for (int i = 0; i < _dustWispObjects.Count; i++)
            {
                var go = _dustWispObjects[i];
                if (go != null)
                {
                    var pos = go.transform.position;
                    pos += windDir * windDrift;
                    if (pos.x > 350f) pos.x = -350f;
                    else if (pos.x < -350f) pos.x = 350f;
                    if (pos.z > 350f) pos.z = -350f;
                    else if (pos.z < -350f) pos.z = 350f;
                    go.transform.position = pos;

                    bool isDustActive = envSystem.Atmosphere.Season == Game.Presentation.Views.PresentationSeason.ShemuHarvestDry;
                    go.SetActive(isDustActive);
                }
            }

            // 2. Workshop Kiln Smoke: Billow upwards and lean in the wind
            float smokeScale = 1.0f + Mathf.Sin(t * 3.2f) * 0.15f;
            for (int i = 0; i < _workshopSmokeObjects.Count; i++)
            {
                var go = _workshopSmokeObjects[i];
                if (go != null)
                {
                    go.transform.localScale = new Vector3(smokeScale, smokeScale * 1.15f, smokeScale);
                    go.transform.rotation = Quaternion.Euler(windDir.z * 12f, 0f, -windDir.x * 12f);
                }
            }

            // 3. Ceremonial Brazier Flames: High-frequency organic flame tongue flutter (14 Hz)
            float hour = envSystem.TimeOfDayHours;
            bool isNight = hour < 5f || hour >= 19.5f;
            float nightScaleBoost = isNight ? 1.25f : 1.0f;

            for (int i = 0; i < _brazierFlameObjects.Count; i++)
            {
                var go = _brazierFlameObjects[i];
                if (go != null)
                {
                    float phase = i * 1.85f;
                    float flameFlickerY = 1.0f + Mathf.Sin(t * 14.2f + phase) * 0.18f + Mathf.Cos(t * 9.1f + phase) * 0.12f;
                    float flameFlickerXZ = 1.0f + Mathf.Cos(t * 11.5f + phase) * 0.14f;

                    go.transform.localScale = new Vector3(
                        flameFlickerXZ * nightScaleBoost, 
                        flameFlickerY * nightScaleBoost, 
                        flameFlickerXZ * nightScaleBoost
                    );
                    go.transform.rotation = Quaternion.Euler(
                        Mathf.Sin(t * 8f + phase) * 6f + windDir.z * 8f, 
                        0f, 
                        Mathf.Cos(t * 7f + phase) * 6f - windDir.x * 8f
                    );
                }
            }

            // 4. Temple Incense Smoke: Gentle rising spiraling plumes
            for (int i = 0; i < _templeIncenseObjects.Count; i++)
            {
                var go = _templeIncenseObjects[i];
                if (go != null)
                {
                    float phase = i * 2.3f;
                    float spiralX = Mathf.Sin(t * 1.8f + phase) * 0.35f;
                    float spiralZ = Mathf.Cos(t * 1.8f + phase) * 0.35f;
                    float pulse = 0.9f + Mathf.Sin(t * 2.5f + phase) * 0.2f;

                    go.transform.localScale = new Vector3(pulse, pulse * 1.4f, pulse);
                    go.transform.rotation = Quaternion.Euler(spiralZ * 15f + windDir.z * 14f, 0f, -spiralX * 15f - windDir.x * 14f);
                }
            }

            // 5. Urban Road & Cart Dust: Subtle pulsing near transit routes
            for (int i = 0; i < _roadDustObjects.Count; i++)
            {
                var go = _roadDustObjects[i];
                if (go != null)
                {
                    float phase = i * 1.6f;
                    float scale = 0.85f + Mathf.Sin(t * 2.1f + phase) * 0.25f;
                    go.transform.localScale = new Vector3(scale * 1.4f, scale * 0.6f, scale * 1.4f);
                }
            }

            // 6. Harbor Water Froth & Wakes: Lapping water rhythm (1.8 Hz)
            for (int i = 0; i < _waterFrothObjects.Count; i++)
            {
                var go = _waterFrothObjects[i];
                if (go != null)
                {
                    float phase = i * 1.4f;
                    float frothSurge = 1.0f + Mathf.Sin(t * 3.6f + phase) * 0.35f;
                    go.transform.localScale = new Vector3(frothSurge, 1.0f, frothSurge);
                }
            }

            // 7. Gentle breathing animation on active Selection Ring & Action Pulse expansion
            if (_selectionRingGo != null && _selectionRingGo.activeSelf)
            {
                if (_trackedSelectionTarget != null)
                {
                    Vector3 tp = _trackedSelectionTarget.position;
                    _selectionRingGo.transform.position = new Vector3(tp.x, tp.y + 0.35f, tp.z);
                }
                float s = 1f + Mathf.Sin(t * 3.8f) * 0.08f;
                float r = _selectionBaseRadius * s;
                _selectionRingGo.transform.localScale = new Vector3(r, 1f, r);
            }
            if (_pulseRemaining > 0f && _actionPulseGo != null)
            {
                _pulseRemaining -= deltaSeconds;
                float expand = 1f + deltaSeconds * 1.25f;
                Vector3 cur = _actionPulseGo.transform.localScale;
                _actionPulseGo.transform.localScale = new Vector3(cur.x * expand, 1f, cur.z * expand);
                if (_pulseRemaining <= 0f) _actionPulseGo.SetActive(false);
            }
        }

        public void Cleanup()
        {
            for (int i = 0; i < _dustWispObjects.Count; i++)
            {
                if (_dustWispObjects[i] != null) Object.Destroy(_dustWispObjects[i]);
            }
            _dustWispObjects.Clear();

            for (int i = 0; i < _workshopSmokeObjects.Count; i++)
            {
                if (_workshopSmokeObjects[i] != null) Object.Destroy(_workshopSmokeObjects[i]);
            }
            _workshopSmokeObjects.Clear();

            for (int i = 0; i < _brazierFlameObjects.Count; i++)
            {
                if (_brazierFlameObjects[i] != null) Object.Destroy(_brazierFlameObjects[i]);
            }
            _brazierFlameObjects.Clear();

            for (int i = 0; i < _templeIncenseObjects.Count; i++)
            {
                if (_templeIncenseObjects[i] != null) Object.Destroy(_templeIncenseObjects[i]);
            }
            _templeIncenseObjects.Clear();

            for (int i = 0; i < _roadDustObjects.Count; i++)
            {
                if (_roadDustObjects[i] != null) Object.Destroy(_roadDustObjects[i]);
            }
            _roadDustObjects.Clear();

            for (int i = 0; i < _waterFrothObjects.Count; i++)
            {
                if (_waterFrothObjects[i] != null) Object.Destroy(_waterFrothObjects[i]);
            }
            _waterFrothObjects.Clear();

            _isInitialized = false;
        }

        public void OnDestroy()
        {
            Cleanup();
        }
    }
}
