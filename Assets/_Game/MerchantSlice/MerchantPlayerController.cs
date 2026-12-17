using System.Collections.Generic;
using Game.Gameplay.MerchantSlice;
using UnityEngine;

namespace Game.MerchantSlice
{
    public interface IMerchantInteractable
    {
        string GetPrompt(MerchantPlayerController player, TransportMode activeMode);
        bool CanInteract(MerchantPlayerController player, TransportMode activeMode);
        void Interact();
        Vector3 WorldPosition { get; }
        float InteractRadius { get; }
    }

    public sealed class MerchantPlayerController : MonoBehaviour
    {
        private CharacterController _cc;
        private Animator _animator;
        private GameObject _visualRoot;
        private MerchantThirdPersonCamera _cam;
        private Transform _worldParent;
        private Transform _activeSeat;
        private float _verticalVelocity;
        private bool _isMounted;
        private bool _hasIsSeatedParam;

        private readonly List<IMerchantInteractable> _interactables = new List<IMerchantInteractable>();

        public float WalkSpeed = 5.4f;
        public float RunSpeed = 8.8f;
        public bool IsMounted => _isMounted;
        public IMerchantInteractable NearestInteractable { get; private set; }

        public void Initialize(GameObject visualRoot, CharacterController cc, MerchantThirdPersonCamera cam, Transform worldParent = null)
        {
            _visualRoot = visualRoot;
            _cc = cc;
            _cam = cam;
            _worldParent = worldParent != null ? worldParent : transform.parent;
            _animator = visualRoot != null ? visualRoot.GetComponentInChildren<Animator>() : null;
            _hasIsSeatedParam = false;
            if (_animator != null)
            {
                foreach (var p in _animator.parameters)
                {
                    if (p.name == "IsSeated")
                    {
                        _hasIsSeatedParam = true;
                        break;
                    }
                }
            }
            if (_cc != null)
            {
                _cc.stepOffset = 0.45f;
                _cc.slopeLimit = 48f;
            }
        }

        public void RegisterInteractable(IMerchantInteractable item)
        {
            if (item != null && !_interactables.Contains(item))
            {
                _interactables.Add(item);
            }
        }

        public void MountToSeat(Transform mountSeat, Transform detachParent = null)
        {
            if (detachParent != null) _worldParent = detachParent;
            if (_worldParent == null && transform.parent != null) _worldParent = transform.parent;

            _isMounted = true;
            _activeSeat = mountSeat;
            _verticalVelocity = 0f;
            NearestInteractable = null;

            if (_cc != null) _cc.enabled = false;

            if (mountSeat != null)
            {
                transform.SetParent(mountSeat, false);
                transform.localPosition = Vector3.zero;
                transform.localRotation = Quaternion.identity;

                Vector3 parentLossy = mountSeat.lossyScale;
                transform.localScale = new Vector3(
                    Mathf.Abs(parentLossy.x) > 0.001f ? 1f / parentLossy.x : 1f,
                    Mathf.Abs(parentLossy.y) > 0.001f ? 1f / parentLossy.y : 1f,
                    Mathf.Abs(parentLossy.z) > 0.001f ? 1f / parentLossy.z : 1f);
            }

            ApplySeatedAnimationState(true);
        }

        public void SetMounted(bool mounted, Transform mountSeat = null)
        {
            if (mounted)
            {
                MountToSeat(mountSeat, _worldParent);
                return;
            }

            _isMounted = false;
            _activeSeat = null;
            if (_worldParent != null && transform.parent != _worldParent)
            {
                transform.SetParent(_worldParent, true);
            }
            transform.localScale = Vector3.one;
            ApplySeatedAnimationState(false);
            if (_cc != null) _cc.enabled = true;
        }

        public void DismountSafely(Vector3 targetWorldPos, float yawDegrees)
        {
            DismountSafely(new[] { targetWorldPos }, yawDegrees);
        }

        public void DismountSafely(Vector3[] candidateWorldPositions, float yawDegrees)
        {
            _isMounted = false;
            _activeSeat = null;

            if (_cc != null) _cc.enabled = false;
            if (_worldParent != null)
            {
                transform.SetParent(_worldParent, true);
            }
            transform.localScale = Vector3.one;

            Vector3 safe = PickSafeDismountPoint(candidateWorldPositions);
            transform.position = safe;
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            _verticalVelocity = -2f;

            ApplySeatedAnimationState(false);
            if (_cc != null) _cc.enabled = true;
        }

        private void LateUpdate()
        {
            if (!_isMounted || _activeSeat == null) return;
            if (transform.parent != _activeSeat)
            {
                transform.SetParent(_activeSeat, false);
            }
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        private void ApplySeatedAnimationState(bool seated)
        {
            if (_animator == null) return;
            _animator.SetBool("IsMoving", false);
            _animator.SetBool("IsRunning", false);
            _animator.SetFloat("SpeedMult", 0f);
            if (_hasIsSeatedParam)
            {
                _animator.SetBool("IsSeated", seated);
            }
        }

        public void StepOnFoot(Vector2 moveAxis, bool runHeld)
        {
            if (_isMounted || _cc == null || !_cc.enabled) return;

            Transform camTf = _cam != null ? Camera.main?.transform : null;
            Vector3 fwd = camTf != null ? camTf.forward : Vector3.forward;
            Vector3 right = camTf != null ? camTf.right : Vector3.right;
            fwd.y = 0f;
            right.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            fwd.Normalize();
            right.Normalize();

            Vector3 desiredDir = fwd * moveAxis.y + right * moveAxis.x;
            float inputMag = Mathf.Clamp01(moveAxis.magnitude);
            bool moving = inputMag > 0.06f;

            float speed = moving ? (runHeld ? RunSpeed : WalkSpeed) * inputMag : 0f;
            Vector3 horizontal = moving ? desiredDir.normalized * speed : Vector3.zero;

            // Block walking into deep Nile channel unless standing on a dock/pier collider above water
            Vector3 probe = transform.position + horizontal * UnityEngine.Time.deltaTime;
            float groundH = MerchantWorldBuilder.SampleGroundHeight(probe.x, probe.z);
            bool overBridgeOrPier = Physics.Raycast(probe + Vector3.up * 2.5f, Vector3.down, out RaycastHit floorHit, 4.5f, ~0, QueryTriggerInteraction.Ignore)
                                    && floorHit.point.y >= MerchantWorldBuilder.WaterSurfaceY + 0.25f;
            if (groundH < MerchantWorldBuilder.WaterSurfaceY - 0.15f && !overBridgeOrPier)
            {
                horizontal = Vector3.zero;
                speed = 0f;
                moving = false;
            }

            if (moving && desiredDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-14f * UnityEngine.Time.deltaTime));
            }

            if (_cc.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += -22f * UnityEngine.Time.deltaTime;

            Vector3 motion = (horizontal + Vector3.up * _verticalVelocity) * UnityEngine.Time.deltaTime;
            _cc.Move(motion);

            // World bounds safety clamp
            Vector3 clamped = MerchantWorldBuilder.ClampFootPosition(transform.position);
            if ((clamped - transform.position).sqrMagnitude > 0.0001f)
            {
                _cc.enabled = false;
                transform.position = clamped;
                _cc.enabled = true;
            }

            if (_animator != null)
            {
                _animator.SetBool("IsMoving", moving);
                _animator.SetBool("IsRunning", moving && runHeld);
                _animator.SetFloat("SpeedMult", moving ? (runHeld ? 1.5f : 1.0f) : 0f);
            }
        }

        public void RefreshNearestInteractable(TransportMode activeMode)
        {
            NearestInteractable = null;
            float bestDistSq = float.MaxValue;
            Vector3 pos = transform.position;

            for (int i = 0; i < _interactables.Count; i++)
            {
                var item = _interactables[i];
                if (item == null || !item.CanInteract(this, activeMode)) continue;
                float r = item.InteractRadius;
                Vector3 delta = item.WorldPosition - pos;
                delta.y *= 0.4f;
                float d2 = delta.sqrMagnitude;
                if (d2 <= r * r && d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    NearestInteractable = item;
                }
            }
        }

        private Vector3 PickSafeDismountPoint(Vector3[] candidates)
        {
            if (candidates != null && candidates.Length > 0)
            {
                for (int i = 0; i < candidates.Length; i++)
                {
                    Vector3 evaluated = FindSafeDismountPoint(candidates[i], out bool overWaterBlocked);
                    if (overWaterBlocked) continue;

                    Vector3 capBottom = evaluated + Vector3.up * 0.50f;
                    Vector3 capTop = evaluated + Vector3.up * 1.40f;
                    if (!Physics.CheckCapsule(capBottom, capTop, 0.34f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        return evaluated;
                    }
                }
                return FindSafeDismountPoint(candidates[0], out _);
            }
            return FindSafeDismountPoint(transform.position, out _);
        }

        private Vector3 FindSafeDismountPoint(Vector3 desired, out bool blockedByDeepWater)
        {
            desired = MerchantWorldBuilder.ClampFootPosition(desired);
            float terrainY = MerchantWorldBuilder.SampleGroundHeight(desired.x, desired.z);
            bool hasSurface = Physics.Raycast(desired + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 14f, ~0, QueryTriggerInteraction.Ignore);
            float resolvedY = hasSurface ? Mathf.Max(hit.point.y, terrainY) : terrainY;

            blockedByDeepWater = MerchantWorldBuilder.IsDeepWater(desired.x, desired.z) &&
                                 (!hasSurface || hit.point.y < MerchantWorldBuilder.WaterSurfaceY + 0.25f);
            return new Vector3(desired.x, resolvedY + 0.08f, desired.z);
        }
    }
}
