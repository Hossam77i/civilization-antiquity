using System;
using System.Collections.Generic;
using Game.Gameplay.MerchantSlice;
using UnityEngine;

namespace Game.MerchantSlice
{
    public sealed class MerchantBoatController : MonoBehaviour, IMerchantInteractable
    {
        private readonly List<GameObject> _visualCargoProps = new List<GameObject>();
        private MerchantDockArrivalZone _memphisArrivalZone;
        private Transform _captainSeat;
        private Transform _cargoDeckRoot;
        private GameObject _grainPrefab;
        private GameObject _timberPrefab;
        private GameObject _copperPrefab;

        private float _forwardSpeed;
        private float _angularVelDeg;
        private bool _isOccupied;
        private float _bobTime;

        public Action OnBoardRequested;
        public float MaxForwardSpeed = 14.5f;
        public float MaxReverseSpeed = 4.0f;
        public float SailAcceleration = 7.5f;
        public float RudderAcceleration = 85f;
        public float WaterDrag = 1.6f;

        public float CurrentSpeed => _forwardSpeed;
        public Transform CaptainSeat => _captainSeat;
        public bool IsDockedAtThebes => Vector3.Distance(transform.position, MerchantWorldBuilder.ThebesBoatDockPos) <= 16.0f;
        public bool IsDockedAtMemphis =>
            (_memphisArrivalZone != null && _memphisArrivalZone.IsBoatInsideZone) ||
            MerchantDockArrivalEvaluator.IsInsideArrivalZone(transform.position.x, transform.position.z) ||
            Vector3.Distance(transform.position, MerchantWorldBuilder.MemphisBoatDockPos) <= 19.0f;
        public bool IsApproachingMemphis =>
            _memphisArrivalZone != null
                ? _memphisArrivalZone.IsBoatApproaching
                : MerchantDockArrivalEvaluator.IsApproachingZone(transform.position.x, transform.position.z);

        public void AttachArrivalZone(MerchantDockArrivalZone zone)
        {
            _memphisArrivalZone = zone;
        }

        public Vector3 WorldPosition => transform.position;
        public float InteractRadius => 6.2f;

        public void Initialize(
            Transform captainSeat,
            Transform cargoDeckRoot,
            GameObject grainPrefab,
            GameObject timberPrefab,
            GameObject copperPrefab)
        {
            _captainSeat = captainSeat;
            _cargoDeckRoot = cargoDeckRoot;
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
                _angularVelDeg = 0f;
            }
        }

        public bool CanInteract(MerchantPlayerController player, TransportMode activeMode)
        {
            return activeMode == TransportMode.OnFoot;
        }

        public string GetPrompt(MerchantPlayerController player, TransportMode activeMode)
        {
            return "[E] Board Nile Cargo Boat";
        }

        public void Interact()
        {
            OnBoardRequested?.Invoke();
        }

        public Vector3 GetNearestDockDismountPos()
        {
            if (IsDockedAtMemphis || Vector3.Distance(transform.position, MerchantWorldBuilder.MemphisBoatDockPos) <
                Vector3.Distance(transform.position, MerchantWorldBuilder.ThebesBoatDockPos))
            {
                return MerchantWorldBuilder.MemphisPierStandPos;
            }
            return MerchantWorldBuilder.ThebesPierStandPos;
        }

        public Vector3[] GetDockDismountCandidates()
        {
            Vector3 primary = GetNearestDockDismountPos();
            bool isMemphis = Vector3.Distance(primary, MerchantWorldBuilder.MemphisPierStandPos) < 1f;
            float pierZ = isMemphis ? MerchantWorldBuilder.MemphisPierStandPos.z : MerchantWorldBuilder.ThebesPierStandPos.z;
            return new[]
            {
                primary,
                new Vector3(38.5f, 1.65f, pierZ + 1.8f),
                new Vector3(38.5f, 1.65f, pierZ - 1.8f),
                new Vector3(35.0f, 1.65f, pierZ)
            };
        }

        public void StepBoat(float throttleInput, float steerInput, bool brakeHeld)
        {
            float dt = UnityEngine.Time.deltaTime;
            _bobTime += dt;

            if (_isOccupied)
            {
                if (brakeHeld)
                {
                    _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, 10f * dt);
                }
                else if (Mathf.Abs(throttleInput) > 0.05f)
                {
                    float target = throttleInput > 0f ? throttleInput * MaxForwardSpeed : throttleInput * MaxReverseSpeed;
                    _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, target, SailAcceleration * dt);
                }
                else
                {
                    _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, WaterDrag * dt);
                }

                // Authentic boat rudder inertia (turns smoothly even with light wake, damped by water)
                float rudderAuthority = 0.45f + 0.55f * Mathf.Clamp01(Mathf.Abs(_forwardSpeed) / 4f);
                float targetAngVel = steerInput * RudderAcceleration * 0.65f * rudderAuthority;
                _angularVelDeg = Mathf.Lerp(_angularVelDeg, targetAngVel, 1f - Mathf.Exp(-4.5f * dt));
                transform.Rotate(0f, _angularVelDeg * dt, 0f, Space.World);
            }
            else
            {
                _forwardSpeed = Mathf.MoveTowards(_forwardSpeed, 0f, WaterDrag * 2f * dt);
            }

            Vector3 pos = transform.position + transform.forward * (_forwardSpeed * dt);
            // Clamp to navigable deep Nile river channel + keep piers clear
            Vector3 clamped = MerchantWorldBuilder.ClampBoatToChannel(pos);
            if ((clamped - pos).sqrMagnitude > 0.001f)
            {
                _forwardSpeed *= 0.35f;
            }

            float bobY = MerchantWorldBuilder.WaterSurfaceY + Mathf.Sin(_bobTime * 1.9f) * 0.09f;
            float roll = -_angularVelDeg * 0.08f + Mathf.Cos(_bobTime * 1.4f) * 1.4f;
            float pitch = -_forwardSpeed * 0.25f + Mathf.Sin(_bobTime * 1.7f) * 0.9f;

            transform.position = new Vector3(clamped.x, bobY, clamped.z);
            transform.rotation = Quaternion.Euler(pitch, transform.eulerAngles.y, roll);
        }

        public void SyncCargoVisuals(CargoInventory boatCargo)
        {
            for (int i = 0; i < _visualCargoProps.Count; i++)
            {
                if (_visualCargoProps[i] != null) Destroy(_visualCargoProps[i]);
            }
            _visualCargoProps.Clear();

            if (_cargoDeckRoot == null || boatCargo == null) return;

            int slot = 0;
            SpawnCargoProps(boatCargo.GetQuantity(MerchantCommodity.Grain), _grainPrefab, new Color(0.84f, 0.72f, 0.36f), ref slot);
            SpawnCargoProps(boatCargo.GetQuantity(MerchantCommodity.Timber), _timberPrefab, new Color(0.55f, 0.34f, 0.16f), ref slot);
            SpawnCargoProps(boatCargo.GetQuantity(MerchantCommodity.Copper), _copperPrefab, new Color(0.72f, 0.42f, 0.20f), ref slot);
        }

        private void SpawnCargoProps(int count, GameObject prefab, Color fallbackColor, ref int slot)
        {
            int visualCount = Mathf.Min(count, 8);
            for (int i = 0; i < visualCount && slot < 15; i++)
            {
                int row = slot / 3;
                int col = slot % 3;
                Vector3 localPos = new Vector3((col - 1) * 0.65f, 0.25f + (row / 3) * 0.45f, -0.6f + (row % 3) * 0.85f);
                GameObject go;
                if (prefab != null)
                {
                    go = Instantiate(prefab, _cargoDeckRoot);
                    foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.transform.SetParent(_cargoDeckRoot, false);
                    Destroy(go.GetComponent<Collider>());
                    var r = go.GetComponent<Renderer>();
                    if (r != null) r.sharedMaterial.color = fallbackColor;
                }
                go.transform.localPosition = localPos;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one * 0.72f;
                _visualCargoProps.Add(go);
                slot++;
            }
        }
    }
}
