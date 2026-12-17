using Game.Presentation.UnityRuntime.Materials;
using Game.Presentation.UnityRuntime.Rendering;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World.Maritime;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Maritime
{
    /// <summary>
    /// Lightweight mobile hydrodynamic buoyancy, rudder turning, inertia, and wake controller
    /// for Nile vessels and coastal ships. Uses multi-point water surface sampling without heavy fluid simulation.
    /// </summary>
    public sealed class BoatBuoyancyBehaviour : MonoBehaviour
    {
        private VesselVisualType _vesselType;
        private uint _vesselId;
        private Vector3 _targetPos;
        private Vector3 _velocity;
        private float _currentYaw;
        private float _currentSpeed;
        private bool _initialized;

        // Per-hull physical tuning
        private float _maxSpeed = 3.8f;
        private float _turnRateDeg = 38f;
        private float _draftY = 0.04f;
        private float _pitchAmp = 1.8f;
        private float _rollAmp = 2.4f;
        private float _hullLength = 8.0f;

        private Transform _wakeObj;
        private Vector3 _wakeBaseScale;

        public float CurrentSpeed => _currentSpeed;

        public void Initialize(uint vesselId, VesselVisualType vesselType, Vector3 initialPos, float initialYaw)
        {
            _vesselId = vesselId;
            _vesselType = vesselType;
            _targetPos = initialPos;
            _currentYaw = initialYaw;
            _velocity = Vector3.zero;
            _initialized = true;

            switch (vesselType)
            {
                case VesselVisualType.NilePapyrusFishingSkiff:
                    _maxSpeed = 3.6f; _turnRateDeg = 60f; _draftY = -0.02f; _pitchAmp = 2.6f; _rollAmp = 3.5f; _hullLength = 5.0f;
                    break;
                case VesselVisualType.RiverineGrainBarge:
                    _maxSpeed = 2.5f; _turnRateDeg = 22f; _draftY = -0.14f; _pitchAmp = 0.9f; _rollAmp = 1.2f; _hullLength = 16.0f;
                    break;
                case VesselVisualType.PhoenicianBiremeGalley:
                    _maxSpeed = 4.9f; _turnRateDeg = 42f; _draftY = -0.10f; _pitchAmp = 1.6f; _rollAmp = 2.2f; _hullLength = 12.0f;
                    break;
                case VesselVisualType.RoyalPharaonicBarge:
                    _maxSpeed = 4.2f; _turnRateDeg = 28f; _draftY = -0.16f; _pitchAmp = 1.2f; _rollAmp = 1.6f; _hullLength = 15.0f;
                    break;
                default: // NileFeluccaSailboat
                    _maxSpeed = 4.0f; _turnRateDeg = 46f; _draftY = -0.06f; _pitchAmp = 2.0f; _rollAmp = 2.8f; _hullLength = 8.5f;
                    break;
            }

            CreateWakeMeshIfNeeded();
            transform.position = new Vector3(initialPos.x, SampleWaveHeight(initialPos.x, initialPos.z) + _draftY, initialPos.z);
            transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);
        }

        public void SetNavigationTarget(Vector3 riverTargetPos)
        {
            _targetPos = riverTargetPos;
        }

        private void CreateWakeMeshIfNeeded()
        {
            if (_wakeObj != null) return;
            var go = new GameObject("BoatWakeFoam");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.14f - _draftY, -_hullLength * 0.48f);

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mf.sharedMesh = ProceduralMeshKit.CreateStylizedWaterFrothMesh(2.2f, _hullLength * 0.65f, new Color32(238, 248, 255, 165));
            mr.sharedMaterial = MaterialLibrary.Instance.PlasterWhiteMaterial ?? MaterialLibrary.Instance.LimestoneMaterial;

            _wakeObj = go.transform;
            _wakeBaseScale = Vector3.one;
        }

        private void Update()
        {
            if (!_initialized) return;
            float dt = UnityEngine.Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 pos = transform.position;

            // Gentle Nile downstream patrol drift + target attraction along river channel
            Vector3 toTarget = new Vector3(_targetPos.x - pos.x, 0f, _targetPos.z - pos.z);
            float dist = toTarget.magnitude;

            Vector3 desiredVel = Vector3.zero;
            if (dist > 0.6f)
            {
                // Docking slowdown inside 6m of destination/quay
                float dockingFactor = Mathf.Clamp01(dist / 6.0f);
                float speedTarget = _maxSpeed * Mathf.Lerp(0.18f, 1.0f, dockingFactor);
                desiredVel = (toTarget / dist) * speedTarget;
            }

            // Smooth water inertia acceleration / drag
            float accel = desiredVel.sqrMagnitude > 0.01f ? 1.4f : 0.85f;
            _velocity = Vector3.Lerp(_velocity, desiredVel, Mathf.Clamp01(dt * accel));
            pos.x += _velocity.x * dt;
            pos.z += _velocity.z * dt;

            // Keep hull safely within Nile riverbed channel or Byblos harbor cove
            if (pos.z < 900f)
            {
                float rCenter = NileGeography.GetRiverCenterX(pos.z);
                float maxBeamOffset = Mathf.Max(4f, NileGeography.GetRiverHalfWidth(pos.z) - 3.0f);
                pos.x = Mathf.Clamp(pos.x, rCenter - maxBeamOffset, rCenter + maxBeamOffset);
            }

            _currentSpeed = new Vector2(_velocity.x, _velocity.z).magnitude;

            // Rudder smooth turning + banking heel into turns
            float heelBankDeg = 0f;
            if (_currentSpeed > 0.15f)
            {
                float desiredYaw = Mathf.Atan2(_velocity.x, _velocity.z) * Mathf.Rad2Deg;
                float yawDelta = Mathf.DeltaAngle(_currentYaw, desiredYaw);
                _currentYaw = Mathf.MoveTowardsAngle(_currentYaw, desiredYaw, _turnRateDeg * dt);
                heelBankDeg = Mathf.Clamp(-yawDelta * 0.18f, -5.5f, 5.5f);
            }

            // Multi-point wave surface buoyancy (heave + bow-stern pitch + port-starboard roll)
            float t = UnityEngine.Time.time + _vesselId * 1.13f;
            float bowH = SampleWaveHeight(pos.x, pos.z + _hullLength * 0.4f);
            float sternH = SampleWaveHeight(pos.x, pos.z - _hullLength * 0.4f);
            float centerH = (bowH + sternH) * 0.5f;

            pos.y = centerH + _draftY;
            float wavePitch = (sternH - bowH) * _pitchAmp * 6.0f + Mathf.Sin(t * 1.7f) * (_pitchAmp * 0.5f);
            float waveRoll = Mathf.Cos(t * 1.35f) * _rollAmp + heelBankDeg;

            transform.position = pos;
            transform.rotation = Quaternion.Euler(wavePitch, _currentYaw, waveRoll);

            // Dynamic bow/stern foam wake scaled smoothly to boat water velocity
            if (_wakeObj != null)
            {
                float spdRatio = Mathf.Clamp01(_currentSpeed / Mathf.Max(1f, _maxSpeed));
                float pulse = 0.88f + Mathf.Sin(t * 4.2f) * 0.12f;
                bool activeWake = spdRatio > 0.08f;
                if (_wakeObj.gameObject.activeSelf != activeWake) _wakeObj.gameObject.SetActive(activeWake);
                if (activeWake)
                {
                    _wakeObj.localScale = new Vector3(_wakeBaseScale.x * (0.55f + 0.55f * spdRatio), 1f,
                        _wakeBaseScale.z * (0.35f + 0.95f * spdRatio) * pulse);
                }
            }
        }

        private float SampleWaveHeight(float wx, float wz)
        {
            float t = UnityEngine.Time.time;
            float w1 = Mathf.Sin(wz * 0.22f + t * 1.8f) * 0.065f;
            float w2 = Mathf.Cos(wx * 0.31f + wz * 0.11f - t * 1.3f) * 0.040f;
            return 0.12f + w1 + w2;
        }
    }
}
