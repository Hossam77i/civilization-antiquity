using UnityEngine;

namespace Game.MerchantSlice
{
    public sealed class MerchantSliceInput : MonoBehaviour
    {
        public Vector2 MoveAxis { get; private set; }
        public Vector2 LookDelta { get; private set; }
        public bool RunHeld { get; private set; }
        public bool BrakeHeld { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool VehicleTogglePressed { get; private set; }
        public bool PausePressed { get; private set; }

        public bool TouchControlsEnabled { get; set; }
        public bool LockCursorForMouseLook { get; set; }
        public bool BlockGameplayInput { get; set; }

        private Vector2 _touchMove;
        private Vector2 _touchLookQueued;
        private float _touchAccel;
        private float _touchSteer;
        private bool _touchBrake;
        private bool _touchInteractQueued;
        private bool _touchVehicleQueued;
        private bool _touchPauseQueued;

        private void Awake()
        {
            TouchControlsEnabled = Application.isMobilePlatform || Input.touchSupported;
        }

        private void Update()
        {
            bool esc = Input.GetKeyDown(KeyCode.Escape);
            PausePressed = esc || _touchPauseQueued;
            _touchPauseQueued = false;

            if (BlockGameplayInput)
            {
                MoveAxis = Vector2.zero;
                LookDelta = Vector2.zero;
                RunHeld = false;
                BrakeHeld = false;
                InteractPressed = false;
                VehicleTogglePressed = false;
                _touchLookQueued = Vector2.zero;
                _touchInteractQueued = false;
                _touchVehicleQueued = false;
                return;
            }

            // PC Keyboard Axes (Legacy Input Manager — matches activeInputHandler = 0)
            float h = 0f;
            float v = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;

            Vector2 kbMove = new Vector2(h, v);
            if (kbMove.sqrMagnitude > 1f) kbMove.Normalize();

            Vector2 touchVeh = new Vector2(_touchSteer, _touchAccel);
            Vector2 combinedTouch = touchVeh.sqrMagnitude > 0.001f ? touchVeh : _touchMove;
            Vector2 combined = kbMove.sqrMagnitude > 0.001f ? kbMove : combinedTouch;
            if (combined.sqrMagnitude > 1f) combined.Normalize();
            MoveAxis = combined;

            RunHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || _touchMove.magnitude > 0.85f;
            BrakeHeld = Input.GetKey(KeyCode.Space) || _touchBrake;

            // Mouse look: right mouse button drag or locked cursor mode
            Vector2 mouseLook = Vector2.zero;
            if (Input.GetMouseButton(1) || LockCursorForMouseLook)
            {
                mouseLook = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2.4f;
            }
            LookDelta = mouseLook + _touchLookQueued;
            _touchLookQueued = Vector2.zero;

            InteractPressed = Input.GetKeyDown(KeyCode.E) || _touchInteractQueued;
            _touchInteractQueued = false;

            VehicleTogglePressed = Input.GetKeyDown(KeyCode.F) || _touchVehicleQueued;
            _touchVehicleQueued = false;
        }

        public void SetTouchMove(Vector2 stick) => _touchMove = Vector2.ClampMagnitude(stick, 1f);
        public void AddTouchLook(Vector2 deltaPixels) => _touchLookQueued += deltaPixels * 0.22f;
        public void SetTouchSteer(float steer) => _touchSteer = Mathf.Clamp(steer, -1f, 1f);
        public void SetTouchAccel(float accel) => _touchAccel = Mathf.Clamp(accel, -1f, 1f);
        public void SetTouchBrake(bool held) => _touchBrake = held;
        public void TriggerTouchInteract() => _touchInteractQueued = true;
        public void TriggerTouchVehicle() => _touchVehicleQueued = true;
        public void TriggerTouchPause() => _touchPauseQueued = true;
    }
}
