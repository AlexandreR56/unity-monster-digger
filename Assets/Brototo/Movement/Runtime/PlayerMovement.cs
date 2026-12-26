using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

namespace Brototo.Movement
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        private const float WaypointTolerance = .035f;
        private const float BlockedTimeout = .4f;
        [SerializeField] private FloatingJoystick joystick;
        [SerializeField] private Camera movementCamera;
        [SerializeField, Range(0f, 0.4f)] private float deadZone = 0.12f;
        [SerializeField, Range(0.45f, 0.85f)] private float walkThreshold = 0.6f;
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.5f;
        [SerializeField, Min(0.1f)] private float runSpeed = 3f;
        [SerializeField, Min(0.1f)] private float acceleration = 12f;
        [SerializeField, Min(0.1f)] private float deceleration = 18f;
        [SerializeField, Min(0.1f)] private float turnSpeed = 720f;
        [SerializeField] private bool useGravity = true;
        [SerializeField] private float gravity = -20f;
#if UNITY_EDITOR
        [SerializeField] private bool useEditorKeyboard;
#endif
        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private bool inputSuppressed;
        private Vector3[] route;
        private int waypoint;
        private float blockedTime;

        public float Speed { get; private set; }
        public bool IsMoveRequested { get; private set; }
        public bool HasRoute => route != null;
        public float SpeedMultiplier { get; set; } = 1f;
        public float WalkSpeed => walkSpeed * SpeedMultiplier;
        public float RunSpeed => runSpeed * SpeedMultiplier;
        public bool AcceptsDestination => isActiveAndEnabled && controller != null && controller.enabled
            && !inputSuppressed && Time.timeScale > 0f;

        public void Configure(FloatingJoystick input, Camera view)
        {
            if (Application.isPlaying && joystick != null && joystick != input) joystick.enabled = false;
            joystick = input;
            movementCamera = view;
            if (Application.isPlaying && joystick != null) joystick.enabled = isActiveAndEnabled && !inputSuppressed;
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (joystick != null) joystick.enabled = isActiveAndEnabled && !inputSuppressed;
        }

        private void OnEnable()
        {
            if (joystick != null) joystick.enabled = !inputSuppressed;
        }

        public void SetInputSuppressed(bool suppressed)
        {
            inputSuppressed = suppressed;
            if (suppressed) CancelRoute();
            if (joystick != null)
                joystick.enabled = isActiveAndEnabled && !suppressed;
        }

        public void FollowRoute(Vector3[] corners)
        {
            CancelRoute();
            if (AcceptsDestination && corners != null && corners.Length != 0)
                route = corners;
        }

        public void CancelRoute()
        {
            if (route == null) return;
            route = null;
            waypoint = 0;
            blockedTime = 0f;
            horizontalVelocity = Vector3.zero;
            IsMoveRequested = false;
        }

        public void RestorePose(Vector3 position, Quaternion rotation)
        {
            var capsule = controller != null ? controller : GetComponent<CharacterController>();
            bool wasEnabled = capsule.enabled;
            capsule.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            capsule.enabled = wasEnabled;
            ResetMotion();
        }

        private void Update()
        {
            if (!controller.enabled || Time.timeScale <= 0f)
            {
                StopMotion();
                return;
            }
            Vector2 input = inputSuppressed ? Vector2.zero : ReadInput();
            float magnitude = input.magnitude;
            bool manualMove = magnitude > deadZone;
            if (manualMove || (joystick != null && joystick.IsDragging))
                CancelRoute();
            IsMoveRequested = manualMove;
            float targetSpeed = magnitude <= deadZone ? 0f : magnitude <= walkThreshold
                ? Mathf.Lerp(0f, WalkSpeed, Mathf.InverseLerp(deadZone, walkThreshold, magnitude))
                : Mathf.Lerp(WalkSpeed, RunSpeed, Mathf.InverseLerp(walkThreshold, 1f, magnitude));

            Vector3 forward = movementCamera != null
                ? Vector3.ProjectOnPlane(movementCamera.transform.forward, Vector3.up).normalized
                : Vector3.forward;
            if (forward == Vector3.zero) forward = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = (right * input.x + forward * input.y).normalized;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float waypointDistance = 0f;
            if (route != null)
            {
                Vector3 offset = OffsetToWaypoint();
                if (route != null)
                {
                    waypointDistance = offset.magnitude;
                    direction = offset / waypointDistance;
                    targetSpeed = waypoint == route.Length - 1
                        ? Mathf.Min(RunSpeed, Mathf.Sqrt(2f * deceleration * waypointDistance))
                        : RunSpeed;
                    // Follow each segment without carrying sideways velocity into the next corner.
                    horizontalVelocity = direction * horizontalVelocity.magnitude;
                    IsMoveRequested = true;
                }
            }
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, direction * targetSpeed,
                (targetSpeed > horizontalVelocity.magnitude ? acceleration : deceleration) * dt);
            if (targetSpeed > 0f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), turnSpeed * dt);

            Vector3 velocity = horizontalVelocity;
            if (route != null)
                velocity = Vector3.ClampMagnitude(velocity, waypointDistance / dt);
            if (useGravity)
            {
                if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
                verticalVelocity += gravity * dt;
                velocity.y = verticalVelocity;
            }
            controller.Move(velocity * dt);
            Vector3 actualVelocity = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
            Speed = actualVelocity.magnitude;
            if (route != null)
            {
                blockedTime = Vector3.Dot(actualVelocity, direction) > .05f ? 0f : blockedTime + dt;
                if (blockedTime >= BlockedTimeout) CancelRoute();
            }
        }

        private Vector3 OffsetToWaypoint()
        {
            while (waypoint < route.Length)
            {
                Vector3 offset = Vector3.ProjectOnPlane(route[waypoint] - transform.position, Vector3.up);
                if (offset.sqrMagnitude > WaypointTolerance * WaypointTolerance)
                    return offset;
                waypoint++;
            }
            CancelRoute();
            return Vector3.zero;
        }

        private Vector2 ReadInput()
        {
            Vector2 input = joystick != null ? joystick.Value : Vector2.zero;
#if UNITY_EDITOR
            if (useEditorKeyboard && (joystick == null || !joystick.HasPointer) && Keyboard.current is { } keyboard)
            {
                bool left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
                bool right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
                bool down = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
                bool up = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
                input = new Vector2((right ? 1 : 0) - (left ? 1 : 0), (up ? 1 : 0) - (down ? 1 : 0));
            }
#endif
            return Vector2.ClampMagnitude(input, 1f);
        }

        public void StopMotion()
        {
            if (joystick != null) joystick.CancelInput();
            ResetMotion();
        }

        private void ResetMotion()
        {
            CancelRoute();
            horizontalVelocity = Vector3.zero;
            verticalVelocity = 0f;
            Speed = 0f;
            IsMoveRequested = false;
        }

        private void OnDisable()
        {
            if (joystick != null) joystick.enabled = false;
            ResetMotion();
        }
        private void OnApplicationPause(bool paused) { if (paused) StopMotion(); }
        private void OnApplicationFocus(bool focused) { if (!focused) StopMotion(); }
    }
}
