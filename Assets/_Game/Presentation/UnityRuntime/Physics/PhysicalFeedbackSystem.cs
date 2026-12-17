using System.Collections.Generic;
using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Rendering;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Physics
{
    /// <summary>
    /// Pooled mobile-friendly physical VFX + RigidBody debris feedback controller.
    /// Emits gameplay-triggered dust, construction masonry debris (real gravity + bounce),
    /// golden harvest chaff, footstep dust, and Nile water splashes with zero runtime allocations.
    /// </summary>
    public sealed class PhysicalFeedbackSystem : MonoBehaviour
    {
        private struct DebrisPiece
        {
            public GameObject go;
            public Rigidbody rb;
            public float life;
        }

        private struct BurstPuff
        {
            public GameObject go;
            public MeshRenderer mr;
            public Vector3 vel;
            public float age;
            public float maxLife;
            public float startScale;
        }

        public static PhysicalFeedbackSystem Active { get; private set; }

        private readonly List<DebrisPiece> _debrisPool = new(18);
        private readonly List<BurstPuff> _puffPool = new(24);
        private Transform _root;
        private int _debrisCursor;
        private int _puffCursor;
        private bool _initialized;

        public void Initialize(Transform parent)
        {
            Active = this;
            if (_initialized) return;
            var host = new GameObject("PhysicalFeedbackRoot");
            host.transform.SetParent(parent != null ? parent : transform, false);
            _root = host.transform;

            var bounceMat = new PhysicMaterial("DebrisBounce")
            {
                bounciness = 0.28f,
                dynamicFriction = 0.65f,
                staticFriction = 0.70f
            };
            var stoneMesh = ProceduralMeshKit.CreateBoxMesh(new Vector3(0.32f, 0.24f, 0.36f), new Color32(205, 178, 134, 255));
            Material stoneMat = MaterialLibrary.Instance.MudbrickMaterial ?? MaterialLibrary.Instance.DesertTerrainMaterial;

            for (int i = 0; i < 16; i++)
            {
                var d = new GameObject($"PhysDebris_{i}");
                d.transform.SetParent(_root, false);
                var mf = d.AddComponent<MeshFilter>();
                var mr = d.AddComponent<MeshRenderer>();
                mf.sharedMesh = stoneMesh;
                mr.sharedMaterial = stoneMat;

                var bc = d.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.32f, 0.24f, 0.36f);
                bc.sharedMaterial = bounceMat;

                var rb = d.AddComponent<Rigidbody>();
                rb.mass = 1.4f;
                rb.drag = 0.6f;
                rb.angularDrag = 0.8f;
                rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

                d.SetActive(false);
                _debrisPool.Add(new DebrisPiece { go = d, rb = rb, life = 0f });
            }

            var puffMesh = ProceduralMeshKit.CreateStylizedSmokePuffMesh(0.75f, new Color32(238, 222, 185, 140));
            for (int i = 0; i < 24; i++)
            {
                var p = new GameObject($"PhysPuff_{i}");
                p.transform.SetParent(_root, false);
                var mf = p.AddComponent<MeshFilter>();
                var mr = p.AddComponent<MeshRenderer>();
                mf.sharedMesh = puffMesh;
                mr.sharedMaterial = stoneMat;
                p.SetActive(false);
                _puffPool.Add(new BurstPuff { go = p, mr = mr });
            }

            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized) return;
            float dt = UnityEngine.Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < _debrisPool.Count; i++)
            {
                var d = _debrisPool[i];
                if (d.life <= 0f) continue;
                d.life -= dt;
                if (d.life <= 0f && d.go != null)
                {
                    d.go.SetActive(false);
                }
                _debrisPool[i] = d;
            }

            for (int i = 0; i < _puffPool.Count; i++)
            {
                var p = _puffPool[i];
                if (p.age >= p.maxLife || p.go == null || !p.go.activeSelf) continue;
                p.age += dt;
                float u = Mathf.Clamp01(p.age / Mathf.Max(0.05f, p.maxLife));
                p.go.transform.position += p.vel * dt;
                p.vel *= (1f - dt * 1.8f);
                float s = p.startScale * (0.7f + u * 1.4f);
                p.go.transform.localScale = new Vector3(s, s * 0.7f, s);
                if (p.age >= p.maxLife) p.go.SetActive(false);
                _puffPool[i] = p;
            }
        }

        public void PlayConstructionDebris(Vector3 worldPos)
        {
            if (!_initialized) Initialize(transform);
            for (int c = 0; c < 6; c++)
            {
                var d = _debrisPool[_debrisCursor % _debrisPool.Count];
                _debrisCursor++;
                if (d.go == null) continue;
                float a = c * 1.047f;
                d.go.transform.position = worldPos + new Vector3(Mathf.Cos(a) * 1.2f, 1.4f + (c % 2) * 0.6f, Mathf.Sin(a) * 1.2f);
                d.go.transform.rotation = Quaternion.Euler(c * 35f, c * 60f, 15f);
                d.go.SetActive(true);
                if (d.rb != null)
                {
                    d.rb.velocity = new Vector3(Mathf.Cos(a) * (2.2f + c * 0.35f), 4.0f + (c % 3) * 0.9f, Mathf.Sin(a) * (2.2f + c * 0.35f));
                }
                d.life = 1.65f;
                _debrisPool[(_debrisCursor - 1) % _debrisPool.Count] = d;
            }
            PlayDustBurst(worldPos, 5, 1.35f, MaterialLibrary.Instance.MudbrickMaterial);
        }

        public void PlayHarvestShower(Vector3 worldPos)
        {
            PlayDustBurst(worldPos, 5, 1.15f, MaterialLibrary.Instance.CropGreenMaterial ?? MaterialLibrary.Instance.MudbrickMaterial);
        }

        public void PlayWaterSplash(Vector3 worldPos)
        {
            PlayDustBurst(worldPos, 4, 1.10f, MaterialLibrary.Instance.PlasterWhiteMaterial ?? MaterialLibrary.Instance.LimestoneMaterial);
        }

        public void PlayFootstepDust(Vector3 worldPos, float scale = 0.42f)
        {
            if (!_initialized) return;
            SpawnSinglePuff(worldPos + new Vector3(0f, 0.12f, 0f), new Vector3(0f, 0.55f, 0f), scale, 0.55f, MaterialLibrary.Instance.DesertTerrainMaterial);
        }

        public void PlayDustBurst(Vector3 worldPos, int count = 4, float baseScale = 1.0f, Material overrideMat = null)
        {
            if (!_initialized) Initialize(transform);
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f;
                Vector3 vel = new Vector3(Mathf.Cos(a) * 1.4f, 1.6f + (i % 2) * 0.6f, Mathf.Sin(a) * 1.4f);
                SpawnSinglePuff(worldPos + new Vector3(Mathf.Cos(a) * 0.8f, 0.35f, Mathf.Sin(a) * 0.8f),
                    vel, baseScale, 0.95f, overrideMat ?? MaterialLibrary.Instance.MudbrickMaterial);
            }
        }

        private void SpawnSinglePuff(Vector3 pos, Vector3 vel, float scale, float duration, Material mat)
        {
            int idx = _puffCursor % _puffPool.Count;
            _puffCursor++;
            var p = _puffPool[idx];
            if (p.go == null) return;
            p.go.transform.position = pos;
            p.go.transform.localScale = Vector3.one * scale;
            if (p.mr != null && mat != null) p.mr.sharedMaterial = mat;
            p.vel = vel;
            p.age = 0f;
            p.maxLife = duration;
            p.startScale = scale;
            p.go.SetActive(true);
            _puffPool[idx] = p;
        }

        public void Cleanup()
        {
            if (Active == this) Active = null;
            if (_root != null) Destroy(_root.gameObject);
            _debrisPool.Clear();
            _puffPool.Clear();
            _initialized = false;
        }
    }
}
