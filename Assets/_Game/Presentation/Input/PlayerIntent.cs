using System;
using Game.Presentation.Camera;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using UnityEngine;

namespace Game.Presentation.Input
{
    public enum PlayerIntentType : byte
    {
        None = 0,
        PanCamera = 1,
        ZoomCamera = 2,
        RotateCamera = 3,
        SelectEntity = 4,
        FocusTarget = 5,
        OpenRadialMenu = 6,
        ToggleLayer = 7,
        ChangeTimeSpeed = 8,
        TogglePause = 9
    }

    /// <summary>
    /// Platform-agnostic high-level player intent.
    /// Both desktop (mouse/keyboard) and mobile (multi-touch gestures)
    /// produce identical PlayerIntent structs with zero managed allocations.
    /// </summary>
    public readonly struct PlayerIntent
    {
        public readonly PlayerIntentType Type;
        public readonly Vector2 VectorValue;
        public readonly float FloatValue;
        public readonly SelectionEntityType EntityType;
        public readonly uint EntityId;

        public PlayerIntent(
            PlayerIntentType type,
            Vector2 vectorValue = default,
            float floatValue = 0f,
            SelectionEntityType entityType = SelectionEntityType.None,
            uint entityId = 0)
        {
            Type = type;
            VectorValue = vectorValue;
            FloatValue = floatValue;
            EntityType = entityType;
            EntityId = entityId;
        }

        public static PlayerIntent Pan(Vector2 delta) => new(PlayerIntentType.PanCamera, delta);
        public static PlayerIntent Zoom(float delta) => new(PlayerIntentType.ZoomCamera, floatValue: delta);
        public static PlayerIntent Rotate(float deltaDegrees) => new(PlayerIntentType.RotateCamera, floatValue: deltaDegrees);
        public static PlayerIntent Select(SelectionEntityType type, uint id) => new(PlayerIntentType.SelectEntity, entityType: type, entityId: id);
        public static PlayerIntent Focus(uint targetId) => new(PlayerIntentType.FocusTarget, entityId: targetId);
        public static PlayerIntent RadialMenu(Vector2 screenPos, SelectionEntityType type, uint id) => new(PlayerIntentType.OpenRadialMenu, vectorValue: screenPos, entityType: type, entityId: id);
        public static PlayerIntent ChangeSpeed(float speedMultiplier) => new(PlayerIntentType.ChangeTimeSpeed, floatValue: speedMultiplier);
        public static PlayerIntent TogglePauseState() => new(PlayerIntentType.TogglePause);
    }

    /// <summary>
    /// Common abstraction for platform-specific input processors.
    /// </summary>
    public interface IUnifiedInputAdapter
    {
        bool ProcessInput(float deltaRealSeconds, out PlayerIntent intent);
        void ResetState();
    }

    /// <summary>
    /// Production implementation of Unified Input Adapter supporting both
    /// desktop mouse/keyboard and mobile multi-touch gestures (tap, drag, pinch, rotate, long-press).
    /// </summary>
    public sealed class UnifiedInputAdapter : IUnifiedInputAdapter
    {
        public float DragPanSensitivity { get; set; } = 0.5f;
        public float ScrollZoomSensitivity { get; set; } = 25f;
        public float TouchPinchSensitivity { get; set; } = 0.2f;
        public float LongPressThresholdSeconds { get; set; } = 0.5f;

        private Vector2 _lastPointerPos;
        private bool _isDragging;
        private float _touchHoldTimer;
        private bool _longPressTriggered;

        public bool ProcessInput(float deltaRealSeconds, out PlayerIntent intent)
        {
            intent = default;

            // 1. Mobile Multi-Touch Processing (if 2 touches active)
            if (UnityEngine.Input.touchCount >= 2)
            {
                var t0 = UnityEngine.Input.GetTouch(0);
                var t1 = UnityEngine.Input.GetTouch(1);

                // Pinch to Zoom
                Vector2 prevPos0 = t0.position - t0.deltaPosition;
                Vector2 prevPos1 = t1.position - t1.deltaPosition;
                float prevDistance = (prevPos0 - prevPos1).magnitude;
                float currentDistance = (t0.position - t1.position).magnitude;
                float deltaDist = currentDistance - prevDistance;

                if (Math.Abs(deltaDist) > 1.0f)
                {
                    intent = PlayerIntent.Zoom(-deltaDist * TouchPinchSensitivity);
                    return true;
                }

                // Two-finger Rotation
                Vector2 prevVector = prevPos1 - prevPos0;
                Vector2 currentVector = t1.position - t0.position;
                float angle = Vector2.SignedAngle(prevVector, currentVector);
                if (Math.Abs(angle) > 0.5f)
                {
                    intent = PlayerIntent.Rotate(angle);
                    return true;
                }
            }

            // 2. Mobile Single-Touch / Desktop Pointer Drag & Long-Press
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                _isDragging = true;
                _lastPointerPos = UnityEngine.Input.mousePosition;
                _touchHoldTimer = 0f;
                _longPressTriggered = false;
            }
            else if (UnityEngine.Input.GetMouseButton(0) && _isDragging)
            {
                _touchHoldTimer += deltaRealSeconds;
                Vector2 currentPos = UnityEngine.Input.mousePosition;
                Vector2 delta = currentPos - _lastPointerPos;

                // Long press check
                if (!_longPressTriggered && _touchHoldTimer >= LongPressThresholdSeconds && delta.sqrMagnitude < 25f)
                {
                    _longPressTriggered = true;
                    intent = PlayerIntent.RadialMenu(currentPos, SelectionEntityType.None, 0);
                    return true;
                }

                if (delta.sqrMagnitude > 4f)
                {
                    _lastPointerPos = currentPos;
                    intent = PlayerIntent.Pan(new Vector2(-delta.x * DragPanSensitivity, -delta.y * DragPanSensitivity));
                    return true;
                }
            }
            else if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                _isDragging = false;
            }

            // 3. Desktop Scroll Wheel Zoom
            float scroll = UnityEngine.Input.mouseScrollDelta.y;
            if (Math.Abs(scroll) > 0.01f)
            {
                intent = PlayerIntent.Zoom(-scroll * ScrollZoomSensitivity);
                return true;
            }

            // 4. Desktop Keyboard Shortcuts
            if (UnityEngine.Input.GetKeyDown(KeyCode.Space))
            {
                intent = PlayerIntent.TogglePauseState();
                return true;
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha1))
            {
                intent = PlayerIntent.ChangeSpeed(1f);
                return true;
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha2))
            {
                intent = PlayerIntent.ChangeSpeed(2f);
                return true;
            }
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha3))
            {
                intent = PlayerIntent.ChangeSpeed(5f);
                return true;
            }

            return false;
        }

        public void ResetState()
        {
            _isDragging = false;
            _touchHoldTimer = 0f;
            _longPressTriggered = false;
        }
    }
}
