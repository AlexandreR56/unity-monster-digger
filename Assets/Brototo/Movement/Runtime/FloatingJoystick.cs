using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace Brototo.Movement
{
    /// <summary>Routes a single pointer to Unity's stick, with its origin fixed at first contact.</summary>
    public sealed class FloatingJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler,
        IPointerUpHandler, IInitializePotentialDragHandler
    {
        private const float TapDuration = .35f;
        [SerializeField] private OnScreenStick stick;
        [SerializeField] private Image background;
        [SerializeField] private Image handle;
        private PointerEventData activePointer;
        private int activePointerId;
        private bool movedBeyondTapThreshold;
        private float pressedAt;

        public event Action<Vector2, Vector2> Tapped;
        public event Action<Vector2> LookDragged;
        private PointerEventData lookPointer;
        private int lookId;
        private bool turning;
        private float lookStarted;

        // PlayerMovement owns the dead zone; avoid applying the Gamepad's dead zone as well.
        public bool HasPointer => activePointer != null;
        public bool IsDragging => HasPointer && movedBeyondTapThreshold;
        public Vector2 Value => HasPointer && stick.control is Vector2Control control
            ? control.ReadUnprocessedValue() : Vector2.zero;

        public void Configure(OnScreenStick inputStick, Image baseImage, Image handleImage)
        {
            stick = inputStick;
            background = baseImage;
            handle = handleImage;
        }

        private void OnEnable() => Show(false);

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!isActiveAndEnabled || stick == null || eventData.button != PointerEventData.InputButton.Left ||
                !Screen.safeArea.Contains(eventData.position)) return;
            if (LookDragged != null && eventData.position.x >= Screen.safeArea.center.x)
            {
                if (lookPointer != null) return;
                lookPointer = eventData;
                lookId = eventData.pointerId;
                lookStarted = Time.unscaledTime;
                turning = false;
                return;
            }
            if (activePointer != null) return;
            activePointer = eventData;
            activePointerId = eventData.pointerId;
            movedBeyondTapThreshold = false;
            pressedAt = Time.unscaledTime;
            stick.OnPointerDown(eventData);
            background.rectTransform.position = stick.transform.position;
            SyncHandle();
            Show(true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (lookPointer != null && eventData.pointerId == lookId)
            {
                turning |= MovedBeyondTapThreshold(eventData);
                if (turning) LookDragged?.Invoke(eventData.delta);
                return;
            }
            if (activePointer == null || activePointerId != eventData.pointerId) return;
            movedBeyondTapThreshold |= MovedBeyondTapThreshold(eventData);
            stick.OnDrag(eventData);
            SyncHandle();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (lookPointer != null && eventData.pointerId == lookId)
            {
                lookPointer = null;
                if (!turning && !MovedBeyondTapThreshold(eventData) && activePointer == null &&
                    Time.unscaledTime - lookStarted <= TapDuration && eventData.pointerCurrentRaycast.gameObject == gameObject &&
                    Screen.safeArea.Contains(eventData.position))
                    Tapped?.Invoke(eventData.pressPosition, eventData.position);
                return;
            }
            if (activePointer == null || activePointerId != eventData.pointerId) return;
            // The full-screen joystick receives taps on the ground through the UI event system.
            bool tapped = !movedBeyondTapThreshold && !MovedBeyondTapThreshold(eventData)
                && Time.unscaledTime - pressedAt <= TapDuration
                && eventData.pointerCurrentRaycast.gameObject == gameObject
                && Screen.safeArea.Contains(eventData.position);
            Vector2 pressed = eventData.pressPosition;
            Vector2 released = eventData.position;
            ReleaseStick();
            if (tapped) Tapped?.Invoke(pressed, released);
        }

        private static bool MovedBeyondTapThreshold(PointerEventData eventData)
        {
            int threshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 5;
            return (eventData.position - eventData.pressPosition).sqrMagnitude > threshold * threshold;
        }

        public void CancelInput()
        {
            lookPointer = null;
            ReleaseStick();
        }

        private void ReleaseStick()
        {
            if (activePointer != null && stick != null) stick.OnPointerUp(activePointer);
            activePointer = null;
            Show(false);
        }

        private void Show(bool visible)
        {
            if (background != null) background.enabled = visible;
            if (handle != null) handle.enabled = visible;
        }

        private void SyncHandle()
        {
            // Some visual prefabs share the input origin without hosting the input component.
            if (handle != null && handle.transform != stick.transform)
                handle.rectTransform.position = stick.transform.position;
        }

        private void OnDisable() => CancelInput();
        private void OnApplicationPause(bool paused) { if (paused) CancelInput(); }
        private void OnApplicationFocus(bool focused) { if (!focused) CancelInput(); }
    }
}
