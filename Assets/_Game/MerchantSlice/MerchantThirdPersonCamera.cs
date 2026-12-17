using Game.Gameplay.MerchantSlice;
using UnityEngine;

namespace Game.MerchantSlice
{
    public sealed class MerchantThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private LayerMask _collisionMask = ~0;

        private Camera _cam;
        private Transform _target;
        private TransportMode _mode = TransportMode.OnFoot;
        private float _yaw = 90f;
        private float _pitch = 22f;
        private float _currentDist = 6.5f;
        private Vector3 _smoothedPivot;
        private bool _initializedPivot;

        public float YawDegrees => _yaw;

        public void Configure(Camera cam, Transform initialTarget, float initialYaw = 90f)
        {
            _cam = cam;
            _target = initialTarget;
            _yaw = initialYaw;
            _pitch = 22f;
            if (_target != null)
            {
                _smoothedPivot = _target.position + Vector3.up * 1.6f;
                _initializedPivot = true;
            }
        }

        public void SetTarget(Transform target, TransportMode mode)
        {
            _target = target;
            _mode = mode;
        }

        public void AddLookInput(Vector2 delta)
        {
            if (delta.sqrMagnitude < 0.0001f) return;
            _yaw = Mathf.Repeat(_yaw + delta.x, 360f);
            float minPitch = _mode == TransportMode.OnFoot ? 8f : 12f;
            float maxPitch = _mode == TransportMode.SailingBoat ? 58f : 52f;
            _pitch = Mathf.Clamp(_pitch - delta.y, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            if (_cam == null || _target == null) return;

            float desiredDist;
            float pivotHeight;
            float desiredFov;
            float followSpeed;

            switch (_mode)
            {
                case TransportMode.DrivingCart:
                    desiredDist = 9.5f;
                    pivotHeight = 2.3f;
                    desiredFov = 62f;
                    followSpeed = 8f;
                    break;
                case TransportMode.SailingBoat:
                    desiredDist = 15.5f;
                    pivotHeight = 3.2f;
                    desiredFov = 65f;
                    followSpeed = 6f;
                    break;
                default:
                    desiredDist = 6.2f;
                    pivotHeight = 1.65f;
                    desiredFov = 58f;
                    followSpeed = 12f;
                    break;
            }

            Vector3 targetPivot = _target.position + Vector3.up * pivotHeight;
            if (!_initializedPivot)
            {
                _smoothedPivot = targetPivot;
                _initializedPivot = true;
            }
            else
            {
                _smoothedPivot = Vector3.Lerp(_smoothedPivot, targetPivot, 1f - Mathf.Exp(-followSpeed * UnityEngine.Time.deltaTime));
            }

            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, desiredFov, 1f - Mathf.Exp(-6f * UnityEngine.Time.deltaTime));

            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredDir = rot * Vector3.back;

            float resolvedDist = desiredDist;
            if (Physics.SphereCast(_smoothedPivot, 0.32f, desiredDir, out RaycastHit hit, desiredDist, _collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(_target))
                {
                    resolvedDist = Mathf.Clamp(hit.distance - 0.25f, 1.8f, desiredDist);
                }
            }

            _currentDist = Mathf.Lerp(_currentDist, resolvedDist, 1f - Mathf.Exp(-14f * UnityEngine.Time.deltaTime));
            Vector3 camPos = _smoothedPivot + desiredDir * _currentDist;

            // Never dip below ground or water surface
            float floorY = MerchantWorldBuilder.SampleGroundHeight(camPos.x, camPos.z);
            float minCamY = Mathf.Max(floorY, MerchantWorldBuilder.WaterSurfaceY) + 0.65f;
            if (camPos.y < minCamY) camPos.y = minCamY;

            _cam.transform.position = camPos;
            _cam.transform.LookAt(_smoothedPivot);
        }
    }
}
