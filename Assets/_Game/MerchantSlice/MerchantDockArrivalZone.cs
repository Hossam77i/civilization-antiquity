using System;
using Game.Gameplay.MerchantSlice;
using UnityEngine;

namespace Game.MerchantSlice
{
    /// <summary>
    /// Forgiving physics trigger volume and visual docking zone at Memphis Northern Pier.
    /// Triggers approach guidance before entry and completes arrival exact-once when the
    /// boat enters the dock harbor perimeter.
    /// </summary>
    public sealed class MerchantDockArrivalZone : MonoBehaviour
    {
        [SerializeField] private Vector3 _zoneSize = new Vector3(
            MerchantDockArrivalEvaluator.DefaultHalfExtentX * 2f,
            10f,
            MerchantDockArrivalEvaluator.DefaultHalfExtentZ * 2f);
        [SerializeField] private float _approachRadius = MerchantDockArrivalEvaluator.DefaultApproachRadius;

        private BoxCollider _triggerBox;
        private MerchantBoatController _trackedBoat;
        private Collider _boatCollider;
        private Renderer[] _ringRenderers;
        private Material _ringMat;
        private Material _buoyMat;
        private bool _approachNotified;

        public Vector3 ZoneSize => _zoneSize;
        public float ApproachRadius => _approachRadius;
        public bool IsBoatInsideZone { get; private set; }
        public bool IsBoatApproaching { get; private set; }
        public bool HasArrivedOnce { get; private set; }

        public event Action OnBoatApproaching;
        public event Action OnBoatArrivedOnce;

        public void Initialize(MerchantBoatController boat, Material sharedMatTemplate = null)
        {
            _trackedBoat = boat;
            _boatCollider = boat != null ? boat.GetComponent<Collider>() : null;

            _triggerBox = gameObject.GetComponent<BoxCollider>() ?? gameObject.AddComponent<BoxCollider>();
            _triggerBox.isTrigger = true;
            _triggerBox.center = new Vector3(0f, 1.8f, 0f);
            _triggerBox.size = _zoneSize;

            BuildVisualMarkers(sharedMatTemplate);
            ResetZone();
        }

        public void ResetZone()
        {
            IsBoatInsideZone = false;
            IsBoatApproaching = false;
            HasArrivedOnce = false;
            _approachNotified = false;
            UpdateVisualColors(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (IsTrackedBoatCollider(other))
            {
                MarkInsideAndTrigger();
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (IsTrackedBoatCollider(other))
            {
                MarkInsideAndTrigger();
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (IsTrackedBoatCollider(other))
            {
                IsBoatInsideZone = false;
                UpdateVisualColors(false);
            }
        }

        private void Update()
        {
            if (_trackedBoat == null) return;

            Vector3 boatPos = _trackedBoat.transform.position;
            Vector3 c = transform.position;
            float hx = _zoneSize.x * 0.5f;
            float hz = _zoneSize.z * 0.5f;

            // Evaluate horizontal boat hull footprint + trigger collider containment for zero-miss reliability
            bool boundsInside = _triggerBox != null && _boatCollider != null &&
                                HorizontalBoundsOverlap(_triggerBox.bounds, _boatCollider.bounds);
            bool inside = boundsInside || MerchantDockArrivalEvaluator.IsInsideArrivalZone(
                boatPos.x, boatPos.z, c.x, c.z, hx, hz);

            if (inside)
            {
                IsBoatApproaching = false;
                MarkInsideAndTrigger();
                return;
            }

            if (IsBoatInsideZone)
            {
                IsBoatInsideZone = false;
                UpdateVisualColors(false);
            }

            bool approaching = MerchantDockArrivalEvaluator.IsApproachingZone(
                boatPos.x, boatPos.z, c.x, c.z, _approachRadius, hx, hz);
            IsBoatApproaching = approaching;

            if (approaching && !_approachNotified && !HasArrivedOnce)
            {
                _approachNotified = true;
                OnBoatApproaching?.Invoke();
            }
        }

        private bool IsTrackedBoatCollider(Collider other)
        {
            if (other == null) return false;
            if (_boatCollider != null && other == _boatCollider) return true;
            return other.GetComponentInParent<MerchantBoatController>() != null;
        }

        private static bool HorizontalBoundsOverlap(Bounds a, Bounds b)
        {
            return a.min.x <= b.max.x && a.max.x >= b.min.x &&
                   a.min.z <= b.max.z && a.max.z >= b.min.z;
        }

        private void MarkInsideAndTrigger()
        {
            if (!IsBoatInsideZone)
            {
                IsBoatInsideZone = true;
                UpdateVisualColors(true);
            }

            if (!HasArrivedOnce)
            {
                HasArrivedOnce = true;
                OnBoatArrivedOnce?.Invoke();
            }
        }

        private void BuildVisualMarkers(Material matTemplate)
        {
            Shader shader = Shader.Find("Custom/MobileCivilizationLit")
                            ?? Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Sprites/Default");

            _ringMat = shader != null ? new Material(shader) : new Material(matTemplate);
            _buoyMat = shader != null ? new Material(shader) : new Material(matTemplate);
            SetMatColor(_buoyMat, new Color(0.96f, 0.78f, 0.22f));

            float hx = _zoneSize.x * 0.5f;
            float hz = _zoneSize.z * 0.5f;
            float yBar = 0.22f;

            var bars = new Renderer[4];
            bars[0] = CreatePerimeterBar("ZoneNorth", new Vector3(0f, yBar, hz), new Vector3(_zoneSize.x, 0.16f, 0.55f), _ringMat);
            bars[1] = CreatePerimeterBar("ZoneSouth", new Vector3(0f, yBar, -hz), new Vector3(_zoneSize.x, 0.16f, 0.55f), _ringMat);
            bars[2] = CreatePerimeterBar("ZoneWest", new Vector3(-hx, yBar, 0f), new Vector3(0.55f, 0.16f, _zoneSize.z), _ringMat);
            bars[3] = CreatePerimeterBar("ZoneEast", new Vector3(hx, yBar, 0f), new Vector3(0.55f, 0.16f, _zoneSize.z), _ringMat);
            _ringRenderers = bars;

            Vector3[] corners =
            {
                new Vector3(-hx + 0.8f, 0.4f, -hz + 0.8f),
                new Vector3(hx - 0.8f, 0.4f, -hz + 0.8f),
                new Vector3(-hx + 0.8f, 0.4f, hz - 0.8f),
                new Vector3(hx - 0.8f, 0.4f, hz - 0.8f)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                var buoy = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                buoy.name = $"HarborBuoy_{i}";
                buoy.transform.SetParent(transform, false);
                buoy.transform.localPosition = corners[i];
                buoy.transform.localScale = new Vector3(0.75f, 1.4f, 0.75f);
                Destroy(buoy.GetComponent<Collider>());
                buoy.GetComponent<Renderer>().sharedMaterial = _buoyMat;

                var orb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                orb.name = $"BuoyLight_{i}";
                orb.transform.SetParent(buoy.transform, false);
                orb.transform.localPosition = new Vector3(0f, 1.15f, 0f);
                orb.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
                orb.transform.localScale = new Vector3(0.95f, 0.55f, 0.95f);
                var orbCol = orb.GetComponent<Collider>();
                if (orbCol != null) Destroy(orbCol);
                orb.GetComponent<Renderer>().sharedMaterial = _ringMat;
            }
        }

        private Renderer CreatePerimeterBar(string barName, Vector3 localPos, Vector3 scale, Material mat)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = barName;
            bar.transform.SetParent(transform, false);
            bar.transform.localPosition = localPos;
            bar.transform.localScale = scale;
            Destroy(bar.GetComponent<Collider>());
            var r = bar.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            return r;
        }

        private void UpdateVisualColors(bool inside)
        {
            if (_ringMat == null) return;
            Color c = inside ? new Color(0.22f, 0.92f, 0.45f) : new Color(0.98f, 0.76f, 0.16f);
            SetMatColor(_ringMat, c);
        }

        private static void SetMatColor(Material mat, Color color)
        {
            if (mat == null) return;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }
    }
}
