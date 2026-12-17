using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Terrain;
using UnityEngine;

namespace Game.Presentation.UnityRuntime.Population
{
    /// <summary>
    /// Kinematic agent locomotion along world waypoints with acceleration/deceleration,
    /// smooth yaw steering, static obstacle & neighbor avoidance via WorldSpatialPhysics,
    /// continuous terrain height + optional quadruped slope alignment, stride-locked
    /// animator speed, and subtle footstep/hoofbeat micro-dust bursts.
    /// </summary>
    public sealed class CitizenWalkerBehaviour : MonoBehaviour, WorldSpatialPhysics.IMovingAgent
    {
        private Vector3 _pointA;
        private Vector3 _pointB;
        private float _maxSpeed = 1.6f;
        private float _currentSpeed;
        private float _phase;
        private bool _goingToB = true;
        private float _pauseTimer;
        private bool _isPaused;
        private bool _workAtStops;
        private float _yawDeg;

        private bool _alignTerrainNormal;
        private bool _preferRun;
        private float _personalRadius = 0.48f;
        private float _referenceClipSpeed = 1.55f;
        private float _strideDustInterval = 1.85f;
        private float _distanceSinceDust;
        private float _dustScale = 0.36f;

        private Animator _animator;
        private Rigidbody _rigidbody;
        private CapsuleCollider _collider;
        private bool _registered;

        public float pauseDuration = 1.4f;

        public Vector3 WorldPosition => transform != null ? transform.position : Vector3.zero;
        public float PersonalRadius => _personalRadius;
        public bool IsAgentActive => enabled && gameObject != null && gameObject.activeInHierarchy;

        public void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            EnsurePhysicalBody();
        }

        public void OnEnable()
        {
            if (!_registered)
            {
                WorldSpatialPhysics.RegisterAgent(this);
                _registered = true;
            }
        }

        public void OnDisable()
        {
            if (_registered)
            {
                WorldSpatialPhysics.UnregisterAgent(this);
                _registered = false;
            }
        }

        public void Configure(Vector3 a, Vector3 b, float moveSpeed = 1.6f, float initialPhase = 0f, bool workAtStops = false)
        {
            _pointA = a;
            _pointB = b;
            _maxSpeed = Mathf.Max(0.45f, moveSpeed);
            _phase = Mathf.Clamp01(initialPhase);
            _goingToB = _phase < 0.5f;
            _workAtStops = workAtStops;
            _animator = GetComponentInChildren<Animator>();
            EnsurePhysicalBody();

            Vector3 startPos = Vector3.Lerp(_pointA, _pointB, _phase);
            startPos.y = NileGeography.SampleGroundHeight(startPos.x, startPos.z);
            transform.position = startPos;

            Vector3 initialDir = (_goingToB ? (_pointB - _pointA) : (_pointA - _pointB));
            initialDir.y = 0f;
            if (initialDir.sqrMagnitude > 0.0001f)
            {
                _yawDeg = Mathf.Atan2(initialDir.x, initialDir.z) * Mathf.Rad2Deg;
                ApplyOrientation(startPos);
            }

            if (!_registered)
            {
                WorldSpatialPhysics.RegisterAgent(this);
                _registered = true;
            }
        }

        public void ConfigureRole(
            bool alignTerrainNormal,
            bool preferRun,
            float personalRadius = 0.48f,
            float referenceClipSpeed = 1.55f,
            float strideDustInterval = 1.85f,
            float dustScale = 0.36f)
        {
            _alignTerrainNormal = alignTerrainNormal;
            _preferRun = preferRun;
            _personalRadius = Mathf.Max(0.3f, personalRadius);
            _referenceClipSpeed = Mathf.Max(0.5f, referenceClipSpeed);
            _strideDustInterval = Mathf.Max(0.75f, strideDustInterval);
            _dustScale = Mathf.Clamp(dustScale, 0.2f, 0.9f);

            if (_collider != null)
            {
                _collider.radius = _personalRadius * 0.72f;
                _collider.height = _alignTerrainNormal ? 1.35f : 1.78f;
                _collider.center = new Vector3(0f, _collider.height * 0.5f, 0f);
            }
        }

        private void EnsurePhysicalBody()
        {
            if (_collider == null)
            {
                _collider = GetComponent<CapsuleCollider>() ?? gameObject.AddComponent<CapsuleCollider>();
                _collider.radius = _personalRadius * 0.72f;
                _collider.height = _alignTerrainNormal ? 1.35f : 1.78f;
                _collider.center = new Vector3(0f, _collider.height * 0.5f, 0f);
            }

            if (_rigidbody == null)
            {
                _rigidbody = GetComponent<Rigidbody>() ?? gameObject.AddComponent<Rigidbody>();
                _rigidbody.isKinematic = true;
                _rigidbody.useGravity = false;
                _rigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;
            }
        }

        public void Update()
        {
            if (Vector3.Distance(_pointA, _pointB) < 0.05f)
            {
                SetAnimState(false, _workAtStops, false, 1f);
                return;
            }

            float dt = UnityEngine.Time.deltaTime;
            if (dt <= 0f) return;
            if (dt > 0.1f) dt = 0.1f;

            if (_isPaused)
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, _maxSpeed * 3.5f * dt);
                _pauseTimer -= dt;
                if (_pauseTimer <= 0f)
                {
                    _isPaused = false;
                    _goingToB = !_goingToB;
                }
                SetAnimState(false, _workAtStops, false, 1f);
                return;
            }

            Vector3 pos = transform.position;
            Vector3 target = _goingToB ? _pointB : _pointA;
            float dx = target.x - pos.x;
            float dz = target.z - pos.z;
            float distSq = dx * dx + dz * dz;

            if (distSq < 0.28f)
            {
                _isPaused = true;
                _pauseTimer = pauseDuration;
                _currentSpeed = 0f;
                SetAnimState(false, _workAtStops, false, 1f);
                return;
            }

            float dist = Mathf.Sqrt(distSq);
            Vector2 desiredDir = new Vector2(dx / dist, dz / dist);
            Vector2 avoid = WorldSpatialPhysics.ComputeAvoidanceXZ(this, pos.x, pos.z, _personalRadius);

            Vector2 steer = desiredDir + avoid * 1.15f;
            float steerMag = Mathf.Sqrt(steer.x * steer.x + steer.y * steer.y);
            if (steerMag > 0.001f)
            {
                steer.x /= steerMag;
                steer.y /= steerMag;
            }
            else
            {
                steer = desiredDir;
            }

            // Decelerate smoothly as approaching waypoint
            float approachCap = dist < 1.8f ? Mathf.Lerp(0.45f, _maxSpeed, dist / 1.8f) : _maxSpeed;
            float accel = _currentSpeed < approachCap ? _maxSpeed * 2.4f : _maxSpeed * 3.2f;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, approachCap, accel * dt);

            float nextX = pos.x + steer.x * _currentSpeed * dt;
            float nextZ = pos.z + steer.y * _currentSpeed * dt;
            float nextY = NileGeography.SampleGroundHeight(nextX, nextZ);

            // Prevent stepping into deep Nile channel unless waypoint itself sits in water
            if (NileGeography.IsInRiverChannel(nextX, nextZ, 2.0f) && !NileGeography.IsInRiverChannel(target.x, target.z, 2.0f))
            {
                nextX = pos.x;
                nextZ = pos.z;
                nextY = NileGeography.SampleGroundHeight(nextX, nextZ);
                _goingToB = !_goingToB;
            }

            Vector3 nextPos = new Vector3(nextX, nextY, nextZ);
            transform.position = nextPos;

            float targetYaw = Mathf.Atan2(steer.x, steer.y) * Mathf.Rad2Deg;
            _yawDeg = Mathf.MoveTowardsAngle(_yawDeg, targetYaw, 260f * dt);
            ApplyOrientation(nextPos);

            float speedRatio = Mathf.Clamp(_currentSpeed / _referenceClipSpeed, 0.5f, 1.85f);
            bool running = _preferRun && _currentSpeed > (_maxSpeed * 0.65f);
            SetAnimState(_currentSpeed > 0.08f, false, running, speedRatio);

            _distanceSinceDust += _currentSpeed * dt;
            if (_distanceSinceDust >= _strideDustInterval)
            {
                _distanceSinceDust = 0f;
                PhysicalFeedbackSystem.Active?.PlayFootstepDust(nextPos, _dustScale);
            }
        }

        private void ApplyOrientation(Vector3 pos)
        {
            Quaternion yawRot = Quaternion.Euler(0f, _yawDeg, 0f);
            if (_alignTerrainNormal)
            {
                Vector3 groundNormal = NileGeography.SampleGroundNormal(pos.x, pos.z);
                Quaternion slopeRot = Quaternion.FromToRotation(Vector3.up, groundNormal);
                transform.rotation = slopeRot * yawRot;
            }
            else
            {
                transform.rotation = yawRot;
            }
        }

        private void SetAnimState(bool moving, bool working, bool running, float speedMult)
        {
            if (_animator == null) return;
            _animator.SetBool("IsMoving", moving);
            _animator.SetBool("IsWorking", working);
            _animator.SetBool("IsRunning", running);
            _animator.SetFloat("SpeedMult", speedMult);
        }

        public void OnDestroy()
        {
            if (_registered)
            {
                WorldSpatialPhysics.UnregisterAgent(this);
                _registered = false;
            }
        }
    }
}
