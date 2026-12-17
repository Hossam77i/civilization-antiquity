#if !UNITY_5_3_OR_NEWER && !UNITY_2021_1_OR_NEWER
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x;
        public float y;

        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new(0f, 0f);
        public static Vector2 one => new(1f, 1f);

        public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float d) => new(a.x * d, a.y * d);
        public static Vector2 operator /(Vector2 a, float d) => new(a.x / d, a.y / d);
        public static bool operator ==(Vector2 a, Vector2 b) => Math.Abs(a.x - b.x) < 1e-5f && Math.Abs(a.y - b.y) < 1e-5f;
        public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public override bool Equals(object obj) => obj is Vector2 other && this == other;
        public override int GetHashCode() => HashCode.Combine(x, y);

        public float magnitude => (float)Math.Sqrt(x * x + y * y);
        public float sqrMagnitude => x * x + y * y;
        public Vector2 normalized => magnitude > 1e-5f ? this / magnitude : zero;

        public static float SignedAngle(Vector2 from, Vector2 to)
        {
            float angle = (float)(Math.Atan2(to.y, to.x) - Math.Atan2(from.y, from.x)) * (180f / (float)Math.PI);
            if (angle > 180f) angle -= 360f;
            if (angle < -180f) angle += 360f;
            return angle;
        }
    }

    public struct Vector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new(0f, 0f, 0f);
        public static Vector3 one => new(1f, 1f, 1f);
        public static Vector3 up => new(0f, 1f, 0f);
        public static Vector3 down => new(0f, -1f, 0f);
        public static Vector3 forward => new(0f, 0f, 1f);
        public static Vector3 back => new(0f, 0f, -1f);
        public static Vector3 right => new(1f, 0f, 0f);
        public static Vector3 left => new(-1f, 0f, 0f);
        public static float Dot(Vector3 lhs, Vector3 rhs) => lhs.x * rhs.x + lhs.y * rhs.y + lhs.z * rhs.z;

        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator /(Vector3 a, float d) => new(a.x / d, a.y / d, a.z / d);
        public static bool operator ==(Vector3 a, Vector3 b) => Math.Abs(a.x - b.x) < 1e-5f && Math.Abs(a.y - b.y) < 1e-5f && Math.Abs(a.z - b.z) < 1e-5f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object obj) => obj is Vector3 other && this == other;
        public override int GetHashCode() => HashCode.Combine(x, y, z);

        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z);
        public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized => magnitude > 1e-5f ? this / magnitude : zero;

        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        }
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Vector4 zero => new(0, 0, 0, 0);
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new(0f, 0f, 0f, 1f);
        public Vector3 eulerAngles => new(x, y, z);

        public static Quaternion Euler(float x, float y, float z)
        {
            // Simple Tait-Bryan Euler representation for tests
            return new Quaternion(x, y, z, 1f);
        }

        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => b;
        public static Quaternion RotateTowards(Quaternion from, Quaternion to, float maxDegreesDelta) => to;
        public static Quaternion LookRotation(Vector3 forward, Vector3 up) => identity;
        public static Quaternion LookRotation(Vector3 forward) => identity;
        public static Quaternion FromToRotation(Vector3 fromDirection, Vector3 toDirection) => identity;

        public static Vector3 operator *(Quaternion rotation, Vector3 point) => point;
        public static Quaternion operator *(Quaternion a, Quaternion b) => new(a.x + b.x, a.y + b.y, a.z + b.z, 1f);
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new(1f, 1f, 1f, 1f);
        public static Color black => new(0f, 0f, 0f, 1f);
        public static Color red => new(1f, 0f, 0f, 1f);
        public static Color green => new(0f, 1f, 0f, 1f);
        public static Color blue => new(0f, 0f, 1f, 1f);
        public static Color clear => new(0f, 0f, 0f, 0f);

        public static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        }

        public static Color operator *(Color c, float f) => new(c.r * f, c.g * f, c.b * f, c.a * f);
        public static implicit operator Color32(Color c) => new((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(c.a * 255));
    }

    public struct Color32
    {
        public byte r, g, b, a;
        public Color32(byte r, byte g, byte b, byte a = 255) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color(Color32 c) => new(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
    }

    public struct Bounds
    {
        public Vector3 center;
        public Vector3 size;
        public Bounds(Vector3 center, Vector3 size) { this.center = center; this.size = size; }
        public Vector3 min => center - size * 0.5f;
        public Vector3 max => center + size * 0.5f;
        public void Encapsulate(Bounds bounds)
        {
            var newMin = new Vector3(Math.Min(min.x, bounds.min.x), Math.Min(min.y, bounds.min.y), Math.Min(min.z, bounds.min.z));
            var newMax = new Vector3(Math.Max(max.x, bounds.max.x), Math.Max(max.y, bounds.max.y), Math.Max(max.z, bounds.max.z));
            center = (newMin + newMax) * 0.5f;
            size = newMax - newMin;
        }
    }

    public static class Mathf
    {
        public const float PI = 3.1415926535f;
        public const float Rad2Deg = 57.2957795f;
        public const float Deg2Rad = 0.0174532925f;
        public static float Sin(float f) => (float)Math.Sin(f);
        public static float Cos(float f) => (float)Math.Cos(f);
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Pow(float f, float p) => (float)Math.Pow(f, p);
        public static float Exp(float power) => (float)Math.Exp(power);
        public static float Log(float f) => (float)Math.Log(f);
        public static float Log(float f, float p) => (float)Math.Log(f, p);
        public static float Log10(float f) => (float)Math.Log10(f);
        public static float Sqrt(float f) => (float)Math.Sqrt(f);
        public static float Abs(float f) => Math.Abs(f);
        public static float Sign(float f) => f >= 0f ? 1f : -1f;
        public static bool Approximately(float a, float b) => Math.Abs(b - a) < Math.Max(1e-6f * Math.Max(Math.Abs(a), Math.Abs(b)), 1e-6f);
        public static float SmoothStep(float from, float to, float t)
        {
            t = Clamp01(t);
            t = -2f * t * t * t + 3f * t * t;
            return to * t + from * (1f - t);
        }
        public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
        public static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);
        public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }
        public static float DeltaAngle(float current, float target)
        {
            float d = (target - current) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
        }
        public static float MoveTowardsAngle(float current, float target, float maxDelta)
        {
            float d = DeltaAngle(current, target);
            if (-maxDelta < d && d < maxDelta) return target;
            return current + Math.Clamp(d, -maxDelta, maxDelta);
        }
        public static float LerpAngle(float a, float b, float t)
        {
            float d = DeltaAngle(a, b);
            return a + d * Clamp01(t);
        }
        public static int FloorToInt(float f) => (int)Math.Floor(f);
        public static int CeilToInt(float f) => (int)Math.Ceiling(f);
        public static int RoundToInt(float f) => (int)Math.Round(f);
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class SerializeField : Attribute { }

    [AttributeUsage(AttributeTargets.Field)]
    public class HeaderAttribute : Attribute
    {
        public string HeaderText { get; }
        public HeaderAttribute(string header) => HeaderText = header;
    }

    [AttributeUsage(AttributeTargets.Field)]
    public class TooltipAttribute : Attribute
    {
        public string Tooltip { get; }
        public TooltipAttribute(string tooltip) => Tooltip = tooltip;
    }

    public class Object
    {
        public string name { get; set; } = "Object";

        public static void DontDestroyOnLoad(Object obj) { }

        public static void Destroy(Object obj)
        {
            if (obj is GameObject go)
            {
                go.DestroyHierarchy();
            }
            else if (obj is MonoBehaviour mb)
            {
                mb.InvokeOnDestroyOnce();
                mb.gameObject?.RemoveComponentInternal(mb);
            }
        }

        public static void DestroyImmediate(Object obj)
        {
            Destroy(obj);
        }

        public static T Instantiate<T>(T original) where T : Object
        {
            if (original is GameObject go)
            {
                var clone = new GameObject(go.name + "(Clone)");
                return clone as T;
            }
            return Activator.CreateInstance<T>();
        }

        public static T Instantiate<T>(T original, Transform parent, bool worldPositionStays) where T : Object
        {
            var inst = Instantiate(original);
            if (inst is GameObject go && parent != null)
            {
                go.transform.parent = parent;
            }
            return inst;
        }
    }

    public static class Application
    {
        public static bool isPlaying => true;
        public static string persistentDataPath => Path.Combine(Path.GetTempPath(), "CivAntiquityTestData");
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject?.transform;

        public T GetComponent<T>() where T : Component => gameObject?.GetComponent<T>();
        public T AddComponent<T>() where T : Component => gameObject?.AddComponent<T>();
        public T GetComponentInChildren<T>(bool includeInactive = false) where T : Component => gameObject?.GetComponentInChildren<T>(includeInactive);
        public T GetComponentInParent<T>(bool includeInactive = false) where T : Component => gameObject?.GetComponentInParent<T>(includeInactive);
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) where T : Component => gameObject?.GetComponentsInChildren<T>(includeInactive) ?? Array.Empty<T>();
    }

    public class Transform : Component
    {
        public Vector3 position { get; set; } = Vector3.zero;
        public Vector3 localPosition { get; set; } = Vector3.zero;
        public Quaternion rotation { get; set; } = Quaternion.identity;
        public Quaternion localRotation { get; set; } = Quaternion.identity;
        public Vector3 localScale { get; set; } = Vector3.one;
        public Vector3 lossyScale
        {
            get
            {
                if (_parent == null) return localScale;
                var ps = _parent.lossyScale;
                return new Vector3(localScale.x * ps.x, localScale.y * ps.y, localScale.z * ps.z);
            }
        }
        public Vector3 forward => rotation * new Vector3(0f, 0f, 1f);
        public Vector3 InverseTransformPoint(Vector3 worldPos) => worldPos - position;

        private Transform _parent;
        public Transform parent
        {
            get => _parent;
            set
            {
                if (_parent != value)
                {
                    _parent?.children.Remove(this);
                    _parent = value;
                    _parent?.children.Add(this);
                }
            }
        }

        internal readonly List<Transform> children = new();
        public int childCount => children.Count;
        public Transform GetChild(int index) => children[index];

        public void SetParent(Transform newParent, bool worldPositionStays = true)
        {
            parent = newParent;
        }

        public void SetAsLastSibling() { }
        public void SetAsFirstSibling() { }

        public Transform Find(string childName)
        {
            for (int i = 0; i < children.Count; i++)
            {
                if (children[i].name == childName || (children[i].gameObject != null && children[i].gameObject.name == childName))
                    return children[i];
            }
            return null;
        }
    }

    public class GameObject : Object
    {
        public Transform transform { get; }
        public bool activeSelf { get; set; } = true;
        public bool activeInHierarchy
        {
            get
            {
                if (!activeSelf) return false;
                var p = transform?.parent;
                while (p != null)
                {
                    if (p.gameObject != null && !p.gameObject.activeSelf) return false;
                    p = p.parent;
                }
                return true;
            }
        }
        public int layer { get; set; } = 0;
        public string tag { get; set; } = "Untagged";

        private readonly List<Component> _components = new();
        private bool _isDestroyed;

        public static GameObject Find(string name) => null;

        internal void RemoveComponentInternal(Component comp)
        {
            if (comp != null) _components.Remove(comp);
        }

        internal void DestroyHierarchy()
        {
            if (_isDestroyed) return;
            _isDestroyed = true;
            activeSelf = false;

            if (transform.parent != null)
            {
                transform.parent.children.Remove(transform);
                transform.parent = null;
            }

            if (transform.children.Count > 0)
            {
                var childCopy = transform.children.ToArray();
                for (int i = 0; i < childCopy.Length; i++)
                {
                    if (childCopy[i]?.gameObject != null)
                        childCopy[i].gameObject.DestroyHierarchy();
                }
            }

            var compCopy = _components.ToArray();
            for (int i = 0; i < compCopy.Length; i++)
            {
                if (compCopy[i] is MonoBehaviour mb)
                    mb.InvokeOnDestroyOnce();
            }
        }

        public GameObject(string name = "GameObject")
        {
            this.name = name;
            transform = new Transform { gameObject = this };
            _components.Add(transform);
        }

        public GameObject(string name, params Type[] components) : this(name)
        {
            if (components == null) return;
            foreach (var t in components)
            {
                if (t == typeof(RectTransform))
                {
                    if (GetComponent<RectTransform>() == null)
                    {
                        var rt = new RectTransform { gameObject = this };
                        _components.Add(rt);
                    }
                }
                else if (typeof(Component).IsAssignableFrom(t) && t != typeof(Transform))
                {
                    try
                    {
                        if (Activator.CreateInstance(t) is Component comp)
                        {
                            comp.gameObject = this;
                            _components.Add(comp);
                        }
                    }
                    catch { }
                }
            }
        }

        public void SetActive(bool active)
        {
            activeSelf = active;
        }

        public T AddComponent<T>() where T : Component
        {
            var comp = Activator.CreateInstance<T>();
            comp.gameObject = this;
            _components.Add(comp);
            return comp;
        }

        public T GetComponentInChildren<T>(bool includeInactive = false) where T : Component
        {
            var all = GetComponentsInChildren<T>(includeInactive);
            return all.Length > 0 ? all[0] : null;
        }

        public T GetComponentInParent<T>(bool includeInactive = false) where T : Component
        {
            var cur = transform;
            while (cur != null && cur.gameObject != null)
            {
                if (includeInactive || cur.gameObject.activeInHierarchy)
                {
                    var match = cur.gameObject.GetComponent<T>();
                    if (match != null) return match;
                }
                cur = cur.parent;
            }
            return null;
        }

        public T GetComponent<T>() where T : Component
        {
            for (int i = 0; i < _components.Count; i++)
            {
                if (_components[i] is T match) return match;
            }
            return null;
        }

        public T[] GetComponentsInChildren<T>(bool includeInactive = false) where T : Component
        {
            var results = new List<T>();
            CollectComponents(transform, results, includeInactive);
            return results.ToArray();
        }

        private static void CollectComponents<T>(Transform t, List<T> results, bool includeInactive) where T : Component
        {
            if (t.gameObject != null && (includeInactive || t.gameObject.activeSelf))
            {
                var c = t.gameObject.GetComponent<T>();
                if (c != null) results.Add(c);
            }
            for (int i = 0; i < t.childCount; i++)
            {
                CollectComponents(t.GetChild(i), results, includeInactive);
            }
        }
    }

    public class MonoBehaviour : Component
    {
        public bool enabled { get; set; } = true;
        private bool _onDestroyInvoked;

        public void Awake() { }
        public void OnEnable() { }
        public void OnDisable() { }
        public void Start() { }
        public void Update() { }
        public void OnDestroy() { }

        internal void InvokeOnDestroyOnce()
        {
            if (_onDestroyInvoked) return;
            _onDestroyInvoked = true;
            const System.Reflection.BindingFlags Flags =
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.DeclaredOnly;

            for (Type t = GetType(); t != null && t != typeof(MonoBehaviour) && t != typeof(Component); t = t.BaseType)
            {
                var method = t.GetMethod("OnDestroy", Flags, null, Type.EmptyTypes, null);
                if (method != null)
                {
                    method.Invoke(this, null);
                    break;
                }
            }
        }
    }

    public class Mesh : Object
    {
        public Vector3[] vertices { get; set; } = Array.Empty<Vector3>();
        public int vertexCount => vertices?.Length ?? 0;
        public int[] triangles { get; set; } = Array.Empty<int>();
        public Vector3[] normals { get; set; } = Array.Empty<Vector3>();
        public Vector2[] uv { get; set; } = Array.Empty<Vector2>();
        public Color32[] colors32 { get; set; } = Array.Empty<Color32>();
        public Bounds bounds { get; set; }

        public void Clear()
        {
            vertices = Array.Empty<Vector3>();
            triangles = Array.Empty<int>();
            normals = Array.Empty<Vector3>();
            uv = Array.Empty<Vector2>();
            colors32 = Array.Empty<Color32>();
        }

        public void RecalculateNormals() { }
        public void RecalculateBounds()
        {
            if (vertices.Length == 0)
            {
                bounds = new Bounds(Vector3.zero, Vector3.zero);
                return;
            }
            Vector3 min = vertices[0];
            Vector3 max = vertices[0];
            for (int i = 1; i < vertices.Length; i++)
            {
                min.x = Math.Min(min.x, vertices[i].x);
                min.y = Math.Min(min.y, vertices[i].y);
                min.z = Math.Min(min.z, vertices[i].z);
                max.x = Math.Max(max.x, vertices[i].x);
                max.y = Math.Max(max.y, vertices[i].y);
                max.z = Math.Max(max.z, vertices[i].z);
            }
            bounds = new Bounds((min + max) * 0.5f, max - min);
        }
    }

    public class MeshFilter : Component
    {
        public Mesh sharedMesh { get; set; }
        public Mesh mesh
        {
            get => sharedMesh;
            set => sharedMesh = value;
        }
    }

    public class Renderer : Component
    {
        public bool enabled { get; set; } = true;
        public Material sharedMaterial { get; set; }
        public Material material
        {
            get => sharedMaterial;
            set => sharedMaterial = value;
        }
        public Material[] sharedMaterials { get; set; } = Array.Empty<Material>();
        public Bounds bounds { get; set; } = new Bounds(Vector3.zero, Vector3.one);

        public void SetPropertyBlock(MaterialPropertyBlock properties) { }
    }

    public class MeshRenderer : Renderer
    {
    }

    public class SkinnedMeshRenderer : Renderer
    {
    }

    public class Shader : Object
    {
        public static Shader Find(string name) => new Shader { name = name };
        public static void SetGlobalColor(string name, Color value) { }
        public static void SetGlobalVector(string name, Vector4 value) { }
    }

    public class Material : Object
    {
        public Shader shader { get; set; }
        public Color color { get; set; } = Color.white;
        public Texture mainTexture { get; set; }
        public bool enableInstancing { get; set; }

        public Material(Shader shader) { this.shader = shader; }
        public Material(Material source) { shader = source?.shader; color = source != null ? source.color : Color.white; }
        public void SetColor(string name, Color value) { }
        public void SetFloat(string name, float value) { }
        public void SetVector(string name, Vector4 value) { }
        public void SetTexture(string name, Texture value) { }
        public bool HasProperty(string name) => true;
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class CreateAssetMenuAttribute : Attribute
    {
        public string fileName { get; set; }
        public string menuName { get; set; }
        public int order { get; set; }
    }

    public class MaterialPropertyBlock
    {
        private readonly Dictionary<string, object> _properties = new();
        public void SetColor(string name, Color value) => _properties[name] = value;
        public void SetFloat(string name, float value) => _properties[name] = value;
        public void SetVector(string name, Vector4 value) => _properties[name] = value;
        public void Clear() => _properties.Clear();
    }

    public enum LightType
    {
        Spot,
        Directional,
        Point,
        Area
    }

    public enum LightShadows
    {
        None = 0,
        Hard = 1,
        Soft = 2
    }

    public class Light : Component
    {
        public LightType type { get; set; } = LightType.Directional;
        public Color color { get; set; } = Color.white;
        public float intensity { get; set; } = 1.0f;
        public LightShadows shadows { get; set; } = LightShadows.None;
        public float shadowNormalBias { get; set; } = 0.4f;
        public float shadowBias { get; set; } = 0.05f;
    }

    public enum CameraClearFlags
    {
        Skybox = 1,
        Color = 2,
        SolidColor = 2,
        Depth = 3,
        Nothing = 4
    }

    public struct Ray
    {
        public Vector3 origin;
        public Vector3 direction;
        public Ray(Vector3 origin, Vector3 direction) { this.origin = origin; this.direction = direction; }
        public Vector3 GetPoint(float distance) => origin + direction * distance;
    }

    public struct Plane
    {
        public Vector3 normal;
        public float distance;
        public Plane(Vector3 inNormal, Vector3 inPoint)
        {
            normal = inNormal;
            distance = -Vector3.Dot(inNormal, inPoint);
        }
        public bool Raycast(Ray ray, out float enter)
        {
            float vdot = Vector3.Dot(ray.direction, normal);
            float ndot = -Vector3.Dot(ray.origin, normal) - distance;
            if (Math.Abs(vdot) < 0.0001f)
            {
                enter = 0f;
                return false;
            }
            enter = ndot / vdot;
            return enter > 0f;
        }
    }

    public class Camera : Component
    {
        public static Camera main { get; set; }
        public float fieldOfView { get; set; } = 60f;
        public float nearClipPlane { get; set; } = 0.3f;
        public float farClipPlane { get; set; } = 1000f;
        public bool orthographic { get; set; } = false;
        public CameraClearFlags clearFlags { get; set; } = CameraClearFlags.SolidColor;
        public Color backgroundColor { get; set; } = new(0.1f, 0.1f, 0.1f, 1f);
        public Ray ScreenPointToRay(Vector3 pos) => new Ray(Vector3.zero, Vector3.forward);
        public Vector3 WorldToScreenPoint(Vector3 pos) => Vector3.zero;
    }

    public enum AudioRolloffMode
    {
        Logarithmic = 0,
        Linear = 1,
        Custom = 2
    }

    public class AudioClip : Object
    {
        public float length { get; set; } = 1.0f;
        public int samples { get; set; } = 44100;
        public int channels { get; set; } = 2;
        public int frequency { get; set; } = 44100;
        public bool isReadyToPlay => true;
        private float[] _sampleBuffer;

        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream)
        {
            var clip = new AudioClip { name = name, samples = lengthSamples, channels = channels, frequency = frequency, length = (float)lengthSamples / frequency };
            clip._sampleBuffer = new float[lengthSamples * channels];
            return clip;
        }

        public bool GetData(float[] data, int offsetSamples)
        {
            if (_sampleBuffer != null && data != null)
            {
                int count = Math.Min(data.Length, _sampleBuffer.Length - offsetSamples);
                if (count > 0 && offsetSamples >= 0 && offsetSamples < _sampleBuffer.Length)
                {
                    Array.Copy(_sampleBuffer, offsetSamples, data, 0, count);
                }
            }
            return true;
        }

        public bool SetData(float[] data, int offsetSamples)
        {
            if (data != null)
            {
                if (_sampleBuffer == null || _sampleBuffer.Length < offsetSamples + data.Length)
                {
                    Array.Resize(ref _sampleBuffer, offsetSamples + data.Length);
                }
                Array.Copy(data, 0, _sampleBuffer, offsetSamples, data.Length);
            }
            return true;
        }
    }

    public class AudioMixerGroup : Object
    {
    }

    public class AudioMixer : Object
    {
        private readonly Dictionary<string, float> _floats = new();
        public bool SetFloat(string name, float value) { _floats[name] = value; return true; }
        public bool GetFloat(string name, out float value) => _floats.TryGetValue(name, out value);
        public AudioMixerGroup[] FindMatchingGroups(string subPath) => Array.Empty<AudioMixerGroup>();
    }

    public class AudioSource : Component
    {
        public AudioClip clip { get; set; }
        public AudioMixerGroup outputAudioMixerGroup { get; set; }
        public float volume { get; set; } = 1.0f;
        public float pitch { get; set; } = 1.0f;
        public float time { get; set; } = 0f;
        public bool loop { get; set; } = false;
        public bool isPlaying { get; set; } = false;
        public bool playOnAwake { get; set; } = false;
        public float spatialBlend { get; set; } = 0f;
        public float minDistance { get; set; } = 1f;
        public float maxDistance { get; set; } = 500f;
        public AudioRolloffMode rolloffMode { get; set; } = AudioRolloffMode.Logarithmic;
        public int priority { get; set; } = 128;
        public bool mute { get; set; } = false;

        public void Play() { isPlaying = true; }
        public void Stop() { isPlaying = false; }
        public void Pause() { isPlaying = false; }
        public void UnPause() { isPlaying = true; }
        public void PlayOneShot(AudioClip clip, float volumeScale = 1.0f)
        {
            this.clip = clip;
            volume = volumeScale;
            isPlaying = true;
        }
    }

    public class AudioListener : Component
    {
        public static float volume { get; set; } = 1.0f;
        public static bool pause { get; set; } = false;
    }

    public static class Time
    {
        public static float deltaTime { get; set; } = 0.016f;
        public static float unscaledDeltaTime { get; set; } = 0.016f;
        public static float time { get; set; } = 0f;
        public static float unscaledTime { get; set; } = 0f;
        public static float timeScale { get; set; } = 1f;
        public static int frameCount { get; set; } = 1;
    }

    public enum KeyCode
    {
        None = 0,
        W, S, A, D, Q, E,
        UpArrow, DownArrow, LeftArrow, RightArrow,
        Space, Return, Escape,
        Alpha1, Alpha2, Alpha3, Alpha4, Alpha5
    }

    public enum TouchPhase
    {
        Began = 0,
        Moved = 1,
        Stationary = 2,
        Ended = 3,
        Canceled = 4
    }

    public struct Touch
    {
        public int fingerId;
        public Vector2 position;
        public Vector2 deltaPosition;
        public TouchPhase phase;
        public int tapCount;
    }

    public static class Input
    {
        public static Vector2 mousePosition { get; set; } = Vector2.zero;
        public static Vector2 mouseScrollDelta { get; set; } = Vector2.zero;
        public static int touchCount { get; set; } = 0;
        public static Touch GetTouch(int index) => default;
        public static bool GetKey(KeyCode key) => false;
        public static bool GetKeyDown(KeyCode key) => false;
        public static bool GetKeyUp(KeyCode key) => false;
        public static bool GetMouseButton(int button) => false;
        public static bool GetMouseButtonDown(int button) => false;
        public static bool GetMouseButtonUp(int button) => false;
        public static float GetAxis(string axisName) => 0f;
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }

        public float xMin { get => x; set { float xmax = xMax; x = value; width = xmax - x; } }
        public float yMin { get => y; set { float ymax = yMax; y = value; height = ymax - y; } }
        public float xMax { get => x + width; set => width = value - x; }
        public float yMax { get => y + height; set => height = value - y; }
        public Vector2 position => new(x, y);
        public Vector2 size => new(width, height);
        public Vector2 min => new(xMin, yMin);
        public Vector2 max => new(xMax, yMax);

        public bool Contains(Vector2 point) =>
            point.x >= x && point.x <= x + width && point.y >= y && point.y <= y + height;

        public static bool operator ==(Rect lhs, Rect rhs) =>
            lhs.x == rhs.x && lhs.y == rhs.y && lhs.width == rhs.width && lhs.height == rhs.height;
        public static bool operator !=(Rect lhs, Rect rhs) => !(lhs == rhs);
        public override bool Equals(object obj) => obj is Rect other && this == other;
        public override int GetHashCode() => HashCode.Combine(x, y, width, height);
    }

    public static class Screen
    {
        private static int _width = 1920;
        private static int _height = 1080;
        private static Rect? _safeAreaOverride;

        public static int width
        {
            get => _width;
            set => _width = value;
        }

        public static int height
        {
            get => _height;
            set => _height = value;
        }

        public static Rect safeArea
        {
            get => _safeAreaOverride ?? new Rect(0f, 0f, _width, _height);
            set => _safeAreaOverride = value;
        }

        public static void ResetSafeArea() => _safeAreaOverride = null;
    }

    public class Texture { }

    public class Texture2D : Texture
    {
        public static Texture2D whiteTexture { get; } = new();
    }

    public enum TextAnchor
    {
        UpperLeft, UpperCenter, UpperRight,
        MiddleLeft, MiddleCenter, MiddleRight,
        LowerLeft, LowerCenter, LowerRight
    }

    public class GUIStyleState
    {
        public Color textColor { get; set; } = Color.white;
    }

    public class GUIStyle
    {
        public static GUIStyle none { get; } = new();
        public GUIStyle() { }
        public GUIStyle(GUIStyle other)
        {
            if (other != null)
            {
                fontSize = other.fontSize;
                alignment = other.alignment;
                wordWrap = other.wordWrap;
                richText = other.richText;
            }
        }

        public int fontSize { get; set; } = 12;
        public TextAnchor alignment { get; set; } = TextAnchor.UpperLeft;
        public bool wordWrap { get; set; }
        public bool richText { get; set; }
        public GUIStyleState normal { get; set; } = new();
    }

    public class GUIContent
    {
        public static GUIContent none { get; } = new();
        public string text { get; set; }
        public GUIContent() { }
        public GUIContent(string text) { this.text = text; }
    }

    public class Event
    {
        public static Event current { get; } = new();
        public Vector2 mousePosition { get; set; } = Vector2.zero;
    }

    public class GUISkin
    {
        public GUIStyle button { get; } = new();
        public GUIStyle label { get; } = new();
    }

    public static class GUI
    {
        public static GUISkin skin { get; } = new();
        public static Color color { get; set; } = Color.white;
        public static void Box(Rect position, string text) { }
        public static void Label(Rect position, string text) { }
        public static void Label(Rect position, string text, GUIStyle style) { }
        public static bool Button(Rect position, string text) => false;
        public static bool Button(Rect position, GUIContent content, GUIStyle style) => false;
        public static void DrawTexture(Rect position, Texture image) { }
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() => new T();
    }

    public enum RuntimeInitializeLoadType
    {
        AfterSceneLoad = 0,
        BeforeSceneLoad = 1,
        AfterAssembliesLoaded = 2,
        BeforeSplashScreen = 3,
        SubsystemRegistration = 4
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeLoadType loadType { get; }
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType = RuntimeInitializeLoadType.AfterSceneLoad)
            => this.loadType = loadType;
    }

    [AttributeUsage(AttributeTargets.Class)]
    public class DisallowMultipleComponentAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class RequireComponentAttribute : Attribute
    {
        public RequireComponentAttribute(Type requiredComponent) { }
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin { get; set; }
        public Vector2 anchorMax { get; set; }
        public Vector2 anchoredPosition { get; set; }
        public Vector2 sizeDelta { get; set; }
        public Vector2 pivot { get; set; } = new Vector2(0.5f, 0.5f);
        public Vector2 offsetMin { get; set; }
        public Vector2 offsetMax { get; set; }
        public Rect rect => new Rect(-sizeDelta.x * pivot.x, -sizeDelta.y * pivot.y, sizeDelta.x, sizeDelta.y);
    }

    public static class RectTransformUtility
    {
        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint)
            => RectangleContainsScreenPoint(rect, screenPoint, null);

        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint, Camera cam)
        {
            if (rect == null || rect.gameObject == null || !rect.gameObject.activeInHierarchy)
                return false;

            Rect canvasSpaceRect = ResolveCanvasSpaceRect(rect, out float scaleFactor);
            Vector2 canvasPt = scaleFactor > 1e-4f
                ? new Vector2(screenPoint.x / scaleFactor, screenPoint.y / scaleFactor)
                : screenPoint;
            return canvasSpaceRect.Contains(canvasPt);
        }

        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screenPoint, Camera cam, out Vector2 localPoint)
        {
            localPoint = Vector2.zero;
            if (rect == null) return false;
            Rect r = ResolveCanvasSpaceRect(rect, out float scaleFactor);
            Vector2 canvasPt = scaleFactor > 1e-4f
                ? new Vector2(screenPoint.x / scaleFactor, screenPoint.y / scaleFactor)
                : screenPoint;
            float pivotX = r.x + r.width * rect.pivot.x;
            float pivotY = r.y + r.height * rect.pivot.y;
            localPoint = new Vector2(canvasPt.x - pivotX, canvasPt.y - pivotY);
            return true;
        }

        private static Rect ResolveCanvasSpaceRect(RectTransform leaf, out float scaleFactor)
        {
            var chain = new List<RectTransform>(8);
            Transform cur = leaf;
            UI.CanvasScaler rootScaler = null;
            while (cur != null)
            {
                var rt = cur as RectTransform ?? cur.gameObject?.GetComponent<RectTransform>();
                if (rt != null) chain.Add(rt);
                if (cur.gameObject != null)
                {
                    var sc = cur.gameObject.GetComponent<UI.CanvasScaler>();
                    if (sc != null) rootScaler = sc;
                }
                cur = cur.parent;
            }

            float sw = Math.Max(1f, Screen.width);
            float sh = Math.Max(1f, Screen.height);
            scaleFactor = 1f;
            if (rootScaler != null &&
                rootScaler.uiScaleMode == UI.CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                rootScaler.referenceResolution.x > 1f &&
                rootScaler.referenceResolution.y > 1f)
            {
                float logW = (float)Math.Log(sw / rootScaler.referenceResolution.x, 2.0);
                float logH = (float)Math.Log(sh / rootScaler.referenceResolution.y, 2.0);
                float m = Math.Clamp(rootScaler.matchWidthOrHeight, 0f, 1f);
                scaleFactor = (float)Math.Pow(2.0, logW * (1f - m) + logH * m);
            }

            Rect current = new Rect(0f, 0f, sw / scaleFactor, sh / scaleFactor);
            // Skip top-level Canvas RectTransform itself (which spans full logical screen)
            for (int i = chain.Count - 1; i >= 0; i--)
            {
                var rt = chain[i];
                if (i == chain.Count - 1 && rt.gameObject != null && rt.gameObject.GetComponent<Canvas>() != null)
                    continue;

                bool usesOffsets = (rt.offsetMin.x != 0f || rt.offsetMin.y != 0f || rt.offsetMax.x != 0f || rt.offsetMax.y != 0f)
                                   && rt.sizeDelta.x == 0f && rt.sizeDelta.y == 0f
                                   && rt.anchoredPosition.x == 0f && rt.anchoredPosition.y == 0f;
                if (usesOffsets)
                {
                    float xMin = current.x + rt.anchorMin.x * current.width + rt.offsetMin.x;
                    float yMin = current.y + rt.anchorMin.y * current.height + rt.offsetMin.y;
                    float xMax = current.x + rt.anchorMax.x * current.width + rt.offsetMax.x;
                    float yMax = current.y + rt.anchorMax.y * current.height + rt.offsetMax.y;
                    current = new Rect(xMin, yMin, Math.Max(0f, xMax - xMin), Math.Max(0f, yMax - yMin));
                }
                else
                {
                    float anchorW = (rt.anchorMax.x - rt.anchorMin.x) * current.width;
                    float anchorH = (rt.anchorMax.y - rt.anchorMin.y) * current.height;
                    float w = Math.Max(0f, anchorW + rt.sizeDelta.x);
                    float h = Math.Max(0f, anchorH + rt.sizeDelta.y);
                    float anchorPivotX = current.x + (rt.anchorMin.x + (rt.anchorMax.x - rt.anchorMin.x) * rt.pivot.x) * current.width;
                    float anchorPivotY = current.y + (rt.anchorMin.y + (rt.anchorMax.y - rt.anchorMin.y) * rt.pivot.y) * current.height;
                    float x = anchorPivotX + rt.anchoredPosition.x - rt.pivot.x * w;
                    float y = anchorPivotY + rt.anchoredPosition.y - rt.pivot.y * h;
                    current = new Rect(x, y, w, h);
                }
            }

            return current;
        }
    }

    public enum RenderMode
    {
        ScreenSpaceOverlay = 0,
        ScreenSpaceCamera = 1,
        WorldSpace = 2
    }

    public enum AdditionalCanvasShaderChannels
    {
        None = 0,
        TexCoord1 = 1,
        TexCoord2 = 2,
        TexCoord3 = 4,
        Normal = 8,
        Tangent = 16
    }

    public class Canvas : Component
    {
        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
        public bool pixelPerfect { get; set; }
        public AdditionalCanvasShaderChannels additionalShaderChannels { get; set; }
    }

    public enum FontStyle
    {
        Normal = 0,
        Bold = 1,
        Italic = 2,
        BoldAndItalic = 3
    }

    public enum HorizontalWrapMode
    {
        Wrap = 0,
        Overflow = 1
    }

    public enum VerticalWrapMode
    {
        Truncate = 0,
        Overflow = 1
    }

    public class Font : Object
    {
        public static Font CreateDynamicFontFromOSFont(string fontname, int size) => new Font { name = fontname };
        public static Font CreateDynamicFontFromOSFont(string[] fontnames, int size) => new Font { name = fontnames != null && fontnames.Length > 0 ? fontnames[0] : "Font" };
    }

    public class TextAsset : Object
    {
        public string text { get; set; } = string.Empty;
        public byte[] bytes { get; set; } = Array.Empty<byte>();
    }

    public static class JsonUtility
    {
        private static readonly JsonSerializerOptions _opts = new JsonSerializerOptions
        {
            IncludeFields = true,
            WriteIndented = false
        };

        public static T FromJson<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Activator.CreateInstance<T>();
            return JsonSerializer.Deserialize<T>(json, _opts);
        }

        public static string ToJson(object obj) => obj == null ? "{}" : JsonSerializer.Serialize(obj, obj.GetType(), _opts);
        public static string ToJson(object obj, bool prettyPrint) => ToJson(obj);
    }

    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, string> _strings = new();
        private static readonly Dictionary<string, int> _ints = new();
        private static readonly Dictionary<string, float> _floats = new();
        public static bool HasKey(string key) => _strings.ContainsKey(key) || _ints.ContainsKey(key) || _floats.ContainsKey(key);
        public static string GetString(string key, string defaultValue = "") => _strings.TryGetValue(key, out var v) ? v : defaultValue;
        public static void SetString(string key, string value) => _strings[key] = value;
        public static int GetInt(string key, int defaultValue = 0) => _ints.TryGetValue(key, out var v) ? v : defaultValue;
        public static void SetInt(string key, int value) => _ints[key] = value;
        public static float GetFloat(string key, float defaultValue = 0f) => _floats.TryGetValue(key, out var v) ? v : defaultValue;
        public static void SetFloat(string key, float value) => _floats[key] = value;
        public static void Save() { }
        public static void DeleteKey(string key) { _strings.Remove(key); _ints.Remove(key); _floats.Remove(key); }
    }

    public class Sprite : Object
    {
        public Texture2D texture { get; set; }
        public Rect rect { get; set; }
        public Vector4 border { get; set; }
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit = 100f, uint extrude = 0, int meshType = 0, Vector4 border = default)
            => new Sprite { texture = texture, rect = rect, border = border };
    }

    public class RuntimeAnimatorController : Object { }

    public class Animator : Component
    {
        public RuntimeAnimatorController runtimeAnimatorController { get; set; }
        public bool applyRootMotion { get; set; }
        public float speed { get; set; } = 1f;
        public void Play(string stateName, int layer = -1, float normalizedTime = float.NegativeInfinity) { }
        public void CrossFade(string stateName, float normalizedTransitionDuration, int layer = -1, float normalizedTimeOffset = float.NegativeInfinity) { }
        public void SetFloat(string name, float value) { }
        public void SetBool(string name, bool value) { }
        public void SetTrigger(string name) { }
        public void SetInteger(string name, int value) { }
    }

    public enum ForceMode { Force = 0, Acceleration = 5, Impulse = 1, VelocityChange = 2 }
    public enum CollisionDetectionMode { Discrete = 0, Continuous = 1, ContinuousDynamic = 2, ContinuousSpeculative = 3 }

    public class PhysicMaterial : Object
    {
        public float dynamicFriction { get; set; } = 0.6f;
        public float staticFriction { get; set; } = 0.6f;
        public float bounciness { get; set; } = 0f;
        public PhysicMaterial() { }
        public PhysicMaterial(string name) { this.name = name; }
    }

    public class Collider : Component
    {
        public bool enabled { get; set; } = true;
        public bool isTrigger { get; set; }
        public PhysicMaterial sharedMaterial { get; set; }
        public Bounds bounds => new Bounds(transform != null ? transform.position : Vector3.zero, Vector3.one);
    }

    public class BoxCollider : Collider
    {
        public Vector3 center { get; set; }
        public Vector3 size { get; set; } = Vector3.one;
    }

    public class CapsuleCollider : Collider
    {
        public Vector3 center { get; set; }
        public float radius { get; set; } = 0.5f;
        public float height { get; set; } = 1.8f;
        public int direction { get; set; } = 1;
    }

    public class MeshCollider : Collider
    {
        public Mesh sharedMesh { get; set; }
        public bool convex { get; set; }
    }

    public class Rigidbody : Component
    {
        public float mass { get; set; } = 1f;
        public float drag { get; set; }
        public float angularDrag { get; set; } = 0.05f;
        public bool useGravity { get; set; } = true;
        public bool isKinematic { get; set; }
        public Vector3 velocity { get; set; }
        public CollisionDetectionMode collisionDetectionMode { get; set; }
        public void AddForce(Vector3 force, ForceMode mode = ForceMode.Force) { velocity += force; }
        public void AddTorque(Vector3 torque, ForceMode mode = ForceMode.Force) { }
        public void MovePosition(Vector3 position) { if (transform != null) transform.position = position; }
        public void MoveRotation(Quaternion rot) { if (transform != null) transform.rotation = rot; }
    }

    public struct RaycastHit
    {
        public Collider collider { get; set; }
        public Vector3 point { get; set; }
        public Vector3 normal { get; set; }
        public float distance { get; set; }
        public Transform transform => collider != null ? collider.transform : null;
    }

    public static class Physics
    {
        public static bool Raycast(Ray ray, out RaycastHit hitInfo, float maxDistance = float.PositiveInfinity)
        {
            hitInfo = default;
            return false;
        }
        public static int RaycastNonAlloc(Ray ray, RaycastHit[] results, float maxDistance = float.PositiveInfinity) => 0;
    }

    public struct LOD
    {
        public float screenRelativeTransitionHeight;
        public Renderer[] renderers;
        public LOD(float screenRelativeTransitionHeight, Renderer[] renderers)
        {
            this.screenRelativeTransitionHeight = screenRelativeTransitionHeight;
            this.renderers = renderers;
        }
    }

    public class LODGroup : Component
    {
        public void SetLODs(LOD[] lods) { }
        public void RecalculateBounds() { }
    }

    public static class QualitySettings
    {
        private static int _level = 1;
        public static int GetQualityLevel() => _level;
        public static void SetQualityLevel(int index, bool applyExpensiveChanges = true) => _level = index;
    }

    public static class Resources
    {
        public static T Load<T>(string path) where T : Object => null;
        public static T[] LoadAll<T>(string path) where T : Object => Array.Empty<T>();
        public static T GetBuiltinResource<T>(string path) where T : Object => null;
    }

    public static class Debug
    {
        public static bool isDebugBuild { get; set; } = false;
        public static void Log(object message) => Console.WriteLine($"[UnityDebug] {message}");
        public static void LogWarning(object message) => Console.WriteLine($"[UnityWarning] {message}");
        public static void LogError(object message) => Console.WriteLine($"[UnityError] {message}");
    }
}

namespace UnityEngine.Scripting
{
    [AttributeUsage(AttributeTargets.All)]
    public class PreserveAttribute : Attribute { }
}

namespace UnityEngine.Events
{
    public class UnityEventBase { }

    public class UnityEvent : UnityEventBase
    {
        private event Action _listeners;
        public void AddListener(Action call) => _listeners += call;
        public void RemoveListener(Action call) => _listeners -= call;
        public void RemoveAllListeners() => _listeners = null;
        public void Invoke() => _listeners?.Invoke();
    }

    public class UnityEvent<T> : UnityEventBase
    {
        private event Action<T> _listeners;
        public void AddListener(Action<T> call) => _listeners += call;
        public void RemoveListener(Action<T> call) => _listeners -= call;
        public void RemoveAllListeners() => _listeners = null;
        public void Invoke(T arg) => _listeners?.Invoke(arg);
    }
}

namespace UnityEngine.EventSystems
{
    public class UIBehaviour : MonoBehaviour { }

    public class BaseInputModule : UIBehaviour { }
    public class StandaloneInputModule : BaseInputModule { }

    public class PointerEventData
    {
        public Vector2 position { get; set; }
    }

    public class EventSystem : UIBehaviour
    {
        public static EventSystem current { get; set; }
        public bool IsPointerOverGameObject() => false;
        public bool IsPointerOverGameObject(int pointerId) => false;
    }
}

namespace UnityEngine.UI
{
    public class Graphic : UnityEngine.EventSystems.UIBehaviour
    {
        public RectTransform rectTransform => gameObject != null ? (gameObject.GetComponent<RectTransform>() ?? gameObject.AddComponent<RectTransform>()) : new RectTransform();
        public Color color { get; set; } = Color.white;
        public bool raycastTarget { get; set; } = true;
    }

    public class MaskableGraphic : Graphic { }

    public class Image : MaskableGraphic
    {
        public enum Type { Simple = 0, Sliced = 1, Tiled = 2, Filled = 3 }
        public Sprite sprite { get; set; }
        public Type type { get; set; } = Type.Simple;
        public bool preserveAspect { get; set; }
        public float fillAmount { get; set; } = 1f;
    }

    public class Text : MaskableGraphic
    {
        public string text { get; set; } = string.Empty;
        public Font font { get; set; }
        public int fontSize { get; set; } = 14;
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public HorizontalWrapMode horizontalOverflow { get; set; }
        public VerticalWrapMode verticalOverflow { get; set; }
        public bool supportRichText { get; set; } = true;
        public bool resizeTextForBestFit { get; set; }
        public int resizeTextMinSize { get; set; } = 10;
        public int resizeTextMaxSize { get; set; } = 40;
        public float lineSpacing { get; set; } = 1f;
    }

    public struct ColorBlock
    {
        public Color normalColor { get; set; }
        public Color highlightedColor { get; set; }
        public Color pressedColor { get; set; }
        public Color selectedColor { get; set; }
        public Color disabledColor { get; set; }
        public float colorMultiplier { get; set; }
        public float fadeDuration { get; set; }
        public static ColorBlock defaultColorBlock => new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = new Color(0.96f, 0.96f, 0.96f, 1f),
            pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f),
            selectedColor = new Color(0.96f, 0.96f, 0.96f, 1f),
            disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.5f),
            colorMultiplier = 1f,
            fadeDuration = 0.1f
        };
    }

    public class Selectable : UnityEngine.EventSystems.UIBehaviour
    {
        public bool interactable { get; set; } = true;
        public Graphic targetGraphic { get; set; }
        public ColorBlock colors { get; set; } = ColorBlock.defaultColorBlock;
    }

    public class Button : Selectable
    {
        public class ButtonClickedEvent : UnityEngine.Events.UnityEvent { }
        public ButtonClickedEvent onClick { get; set; } = new();
    }

    public class CanvasScaler : UnityEngine.EventSystems.UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize = 0, ScaleWithScreenSize = 1, ConstantPhysicalSize = 2 }
        public enum ScreenMatchMode { MatchWidthOrHeight = 0, Expand = 1, Shrink = 2 }
        public ScaleMode uiScaleMode { get; set; }
        public Vector2 referenceResolution { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; }
        public float matchWidthOrHeight { get; set; }
    }

    public class GraphicRaycaster : UnityEngine.EventSystems.UIBehaviour { }

    public class Outline : UnityEngine.EventSystems.UIBehaviour
    {
        public Color effectColor { get; set; }
        public Vector2 effectDistance { get; set; }
    }

    public class Shadow : UnityEngine.EventSystems.UIBehaviour
    {
        public Color effectColor { get; set; }
        public Vector2 effectDistance { get; set; }
    }

    public class ScrollRect : UnityEngine.EventSystems.UIBehaviour
    {
        public RectTransform content { get; set; }
        public RectTransform viewport { get; set; }
        public bool horizontal { get; set; }
        public bool vertical { get; set; } = true;
        public float horizontalNormalizedPosition { get; set; }
        public float verticalNormalizedPosition { get; set; } = 1f;
        public Vector2 normalizedPosition { get; set; }
    }

    public class Mask : UnityEngine.EventSystems.UIBehaviour
    {
        public bool showMaskGraphic { get; set; } = true;
    }

    public class RectMask2D : UnityEngine.EventSystems.UIBehaviour { }

    public class ContentSizeFitter : UnityEngine.EventSystems.UIBehaviour
    {
        public enum FitMode { Unconstrained = 0, MinSize = 1, PreferredSize = 2 }
        public FitMode horizontalFit { get; set; }
        public FitMode verticalFit { get; set; }
    }

    public class LayoutElement : UnityEngine.EventSystems.UIBehaviour
    {
        public float minWidth { get; set; }
        public float minHeight { get; set; }
        public float preferredWidth { get; set; }
        public float preferredHeight { get; set; }
        public float flexibleWidth { get; set; }
        public float flexibleHeight { get; set; }
    }

    public sealed class RectOffset
    {
        public int left, right, top, bottom;
        public RectOffset() { }
        public RectOffset(int l, int r, int t, int b) { left = l; right = r; top = t; bottom = b; }
    }

    public class HorizontalOrVerticalLayoutGroup : UnityEngine.EventSystems.UIBehaviour
    {
        public RectOffset padding { get; set; } = new RectOffset();
        public float spacing { get; set; }
        public bool childControlWidth { get; set; }
        public bool childControlHeight { get; set; }
        public bool childForceExpandWidth { get; set; }
        public bool childForceExpandHeight { get; set; }
    }

    public class VerticalLayoutGroup : HorizontalOrVerticalLayoutGroup { }
    public class HorizontalLayoutGroup : HorizontalOrVerticalLayoutGroup { }

    public class GridLayoutGroup : UnityEngine.EventSystems.UIBehaviour
    {
        public enum Constraint { Flexible = 0, FixedColumnCount = 1, FixedRowCount = 2 }
        public enum Axis { Horizontal = 0, Vertical = 1 }
        public enum Corner { UpperLeft = 0, UpperRight = 1, LowerLeft = 2, LowerRight = 3 }
        public RectOffset padding { get; set; } = new RectOffset();
        public Vector2 cellSize { get; set; } = new Vector2(100f, 100f);
        public Vector2 spacing { get; set; }
        public Constraint constraint { get; set; }
        public int constraintCount { get; set; } = 2;
        public Axis startAxis { get; set; }
        public Corner startCorner { get; set; }
        public TextAnchor childAlignment { get; set; }
    }
}
#endif
