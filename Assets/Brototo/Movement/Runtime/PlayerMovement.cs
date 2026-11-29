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

        public float Speed { get; private set; }
        public bool IsMoveRequested { get; private set; }
        public float WalkSpeed => walkSpeed;
        public float RunSpeed => runSpeed;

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
            if (joystick != null)
                joystick.enabled = isActiveAndEnabled && !suppressed;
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
            IsMoveRequested = magnitude > deadZone;
            float targetSpeed = magnitude <= deadZone ? 0f : magnitude <= walkThreshold
                ? Mathf.Lerp(0f, walkSpeed, Mathf.InverseLerp(deadZone, walkThreshold, magnitude))
                : Mathf.Lerp(walkSpeed, runSpeed, Mathf.InverseLerp(walkThreshold, 1f, magnitude));

            Vector3 forward = movementCamera != null
                ? Vector3.ProjectOnPlane(movementCamera.transform.forward, Vector3.up).normalized
                : Vector3.forward;
            if (forward == Vector3.zero) forward = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = (right * input.x + forward * input.y).normalized;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, direction * targetSpeed,
                (targetSpeed > horizontalVelocity.magnitude ? acceleration : deceleration) * Time.deltaTime);
            if (targetSpeed > 0f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);

            Vector3 velocity = horizontalVelocity;
            if (useGravity)
            {
                if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
                verticalVelocity += gravity * Time.deltaTime;
                velocity.y = verticalVelocity;
            }
            controller.Move(velocity * Time.deltaTime);
            Speed = Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude;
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
