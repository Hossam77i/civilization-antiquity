using System;
using System.Collections.Generic;
using Game.Gameplay.MerchantSlice;
using UnityEngine;

namespace Game.MerchantSlice
{
    public sealed class MerchantCartController : MonoBehaviour, IMerchantInteractable
    {
        private readonly List<GameObject> _visualCargoProps = new List<GameObject>();
        private Animator _oxAnimator;
        private CharacterController _cc;
        private Transform _driverSeat;
        private Transform _dismountPoint;
        private Transform _cargoBedRoot;
        private float _forwardSpeed;
        private float _verticalVelocity;
        private bool _isOccupied;

        private GameObject _grainPrefab;
        private GameObject _timberPrefab;
        private GameObject _copperPrefab;

        public Action OnInteractRequested;
        public float MaxForwardSpeed = 12.5f;
        public float MaxReverseSpeed = 4.5f;
        public float Acceleration = 11f;
        public float BrakeDeceleration = 18f;
        public float CoastDrag = 4.5f;
        public float SteerRateDeg = 82f;

        public float CurrentSpeed => _forwardSpeed;
        public Transform DriverSeat => _driverSeat;
        public Vector3 DismountWorldPos => _dismountPoint != null ? _dismountPoint.position : transform.position - transform.right * 2.4f;
        public bool IsNearHarbor => Vector3.Distance(transform.position, MerchantWorldBuilder.ThebesHarborCenter) <= 18f;

        public Vector3[] GetDismountCandidates()
        {
            return new[]
            {
                DismountWorldPos,
                transform.position + transform.right * 2.45f,
                transform.position - transform.forward * 2.90f,
                transform.position - transform.right * 2.90f + Vector3.up * 0.4f
            };
        }

        public Vector3 WorldPosition => transform.position;
        public float InteractRadius => 4.2f;

        public void Initialize(
            CharacterController cc,
            Animator oxAnimator,
            Transform driverSeat,
            Transform dismountPoint,
            Transform cargoBedRoot,
            GameObject grainPrefab,
            GameObject timberPrefab,
            GameObject copperPrefab)
        {
            _cc = cc;
            _oxAnimator = oxAnimator;
            _driverSeat = driverSeat;
            _dismountPoint = dismountPoint;
            _cargoBedRoot = cargoBedRoot;
            _grainPrefab = grainPrefab;
            _timberPrefab = timberPrefab;
            _copperPrefab = copperPrefab;
        }

        public void SetOccupied(bool occupied)
        {
            _isOccupied = occupied;
            if (!occupied)
            {
                _forwardSpeed = 0f;
                UpdateOxAnimation(0f);
            }
        }

        public bool CanInteract(MerchantPlayerController player, TransportMode activeMode)
        {
            return activeMode == TransportMode.OnFoot;
        }

        public string GetPrompt(MerchantPlayerController player, TransportMode activeMode)
        {
            return "[E] Ox-Cart (Load Cargo / Drive)";
        }

        public void Interact()
        {
            OnInteractRequested?.Invoke();
        }

        public void StepVehicle(float throttleInput, float steerInput, bool brakeHeld)
        {
            if (!_isOccupied || _cc == null) return;

            float dt = UnityEngine.Time.deltaTime;
            if (brakeHeld)
            {
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, BrakeDeceleration * dt);
            }
            else if (Mathf.Abs(throttleInput) > 0.05f)
            {
                float targetMax = throttleInput > 0f ? MaxForwardSpeed : -MaxReverseSpeed;
                float accel = (throttleInput > 0f && _forwardSpeed < 0f) || (throttleInput < 0f && _forwardSpeed > 0f)
                    ? BrakeDeceleration
                    : Acceleration;
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, throttleInput * Mathf.Abs(targetMax), accel * dt);
            }
            else
            {
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, CoastDrag * dt);
            }

            // Realistic vehicle steering (turn rate scales cleanly with movement)
            float steerEffectiveness = Mathf.Clamp01(Mathf.Abs(_forwardSpeed) / 1.4f);
            if (Mathf.Abs(_forwardSpeed) < 0.15f && Mathf.Abs(steerInput) > 0.1f)
            {
                steerEffectiveness = 0.35f; // gentle ox pivot
            }
            float steerSign = _forwardSpeed < -0.1f ? -1f : 1f;
            float yawDelta = steerInput * steerSign * SteerRateDeg * steerEffectiveness * dt;
            transform.Rotate(0f, yawDelta, 0f, Space.World);

            Vector3 horizMove = transform.forward * _forwardSpeed;
            Vector3 probe = transform.position + horizMove * dt + transform.forward * (_forwardSpeed >= 0f ? 2.2f : -1.5f);
            if (MerchantWorldBuilder.IsDeepWater(probe.x, probe.z))
            {
                // Prevent cart from plunging into the deep Nile channel
                _forwardSpeed = 0f;
                horizMove = Vector3.zero;
            }

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += -24f * dt;

            _cc.Move((horizMove + Vector3.up * _verticalVelocity) * dt);

            // Clamp cart inside dry land west bank corridor
            Vector3 clamped = MerchantWorldBuilder.ClampCartPosition(transform.position);
            if ((clamped - transform.position).sqrMagnitude > 0.0004f)
            {
                _cc.enabled = false;
                transform.position = clamped;
                _cc.enabled = true;
                _forwardSpeed *= 0.25f;
            }

            AlignPitchToTerrain(dt);
            UpdateOxAnimation(Mathf.Abs(_forwardSpeed));
        }

        public void SyncCargoVisuals(CargoInventory cartCargo)
        {
            for (int i = 0; i < _visualCargoProps.Count; i++)
            {
                if (_visualCargoProps[i] != null) Destroy(_visualCargoProps[i]);
            }
            _visualCargoProps.Clear();

            if (_cargoBedRoot == null || cartCargo == null) return;

            int slot = 0;
            SpawnCargoProps(cartCargo.GetQuantity(MerchantCommodity.Grain), _grainPrefab, new Color(0.84f, 0.72f, 0.36f), ref slot);
            SpawnCargoProps(cartCargo.GetQuantity(MerchantCommodity.Timber), _timberPrefab, new Color(0.55f, 0.34f, 0.16f), ref slot);
            SpawnCargoProps(cartCargo.GetQuantity(MerchantCommodity.Copper), _copperPrefab, new Color(0.72f, 0.42f, 0.20f), ref slot);
        }

        private void SpawnCargoProps(int count, GameObject prefab, Color fallbackColor, ref int slot)
        {
            int visualCount = Mathf.Min(count, 6);
            for (int i = 0; i < visualCount && slot < 12; i++)
            {
                int row = slot / 3;
                int col = slot % 3;
                Vector3 localPos = new Vector3((col - 1) * 0.42f, 0.18f + (row / 2) * 0.34f, (row % 2 == 0 ? 0.25f : -0.25f));
                GameObject prop = InstantiateCargoVisual(prefab, fallbackColor, _cargoBedRoot, localPos, 0.55f);
                _visualCargoProps.Add(prop);
                slot++;
            }
        }

        private static GameObject InstantiateCargoVisual(GameObject prefab, Color fallbackColor, Transform parent, Vector3 localPos, float scale)
        {
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab, parent);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(parent, false);
                Destroy(go.GetComponent<Collider>());
                var r = go.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial.color = fallbackColor;
            }
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        private void AlignPitchToTerrain(float dt)
        {
            float hFront = MerchantWorldBuilder.SampleGroundHeight(transform.position.x + transform.forward.x * 1.6f, transform.position.z + transform.forward.z * 1.6f);
            float hBack = MerchantWorldBuilder.SampleGroundHeight(transform.position.x - transform.forward.x * 1.6f, transform.position.z - transform.forward.z * 1.6f);
            float slopeAngle = Mathf.Clamp(-Mathf.Atan2(hFront - hBack, 3.2f) * Mathf.Rad2Deg, -14f, 14f);
            float yaw = transform.eulerAngles.y;
            Quaternion target = Quaternion.Euler(slopeAngle, yaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-10f * dt));
        }

        private void UpdateOxAnimation(float speed)
        {
            if (_oxAnimator == null) return;
            bool moving = speed > 0.25f;
            _oxAnimator.SetBool("IsMoving", moving);
        }
    }
}
