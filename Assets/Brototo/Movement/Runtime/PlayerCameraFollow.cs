using System.Collections.Generic;
using UnityEngine;

namespace Brototo.Movement
{
    /// <summary>Ground follow with optional close third-person and first-person framing.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class PlayerCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset;
        [SerializeField, Min(0f)] private float smoothTime = .18f;
        [SerializeField, Min(.1f)] private float eyeHeight = 1.08f;
        [SerializeField, Min(1f)] private float shoulderDistance = 2.85f;
        private Vector3 velocity, pivot;
        private Camera view;
        private Quaternion overview;
        private float overviewFov, yaw, pitch = 16f, distance = 1f;
        private bool firstPerson;
        private FloatingJoystick input;
        private Renderer[] body;
        private readonly List<Renderer> hidden = new();
        public Vector3? FocusPoint { get; set; }
        private bool FreeLook => firstPerson || distance < 1f;

        public void Configure(Transform player)
        {
            target = player;
            if (Application.isPlaying && target != null) body = target.GetComponentsInChildren<Renderer>(true);
            if (target != null) offset = transform.position - GroundPosition(target);
            velocity = Vector3.zero;
        }

        private void Awake()
        {
            view = GetComponent<Camera>();
            // Cache before pickups can be parented to the backpack during save restoration.
            if (target != null) body = target.GetComponentsInChildren<Renderer>(true);
            overview = transform.rotation;
            overviewFov = view.fieldOfView;
            yaw = overview.eulerAngles.y;
        }

        private void Start() => SnapToTarget();

        public void SetPerspective(FloatingJoystick joystick, bool fps, float normalizedDistance)
        {
            if (input != null) input.LookDragged -= Look;
            input = joystick;
            if (fps && !firstPerson && !FreeLook && target != null) yaw = target.eulerAngles.y;
            firstPerson = fps;
            distance = Mathf.Clamp01(normalizedDistance);
            if (!FreeLook) yaw = overview.eulerAngles.y;
            if (isActiveAndEnabled) ApplyPerspective();
        }

        private void OnEnable()
        {
            if (input != null) ApplyPerspective();
        }

        private void OnDisable()
        {
            if (input != null) input.LookDragged -= Look;
            ShowTarget();
        }

        private void ApplyPerspective()
        {
            if (input != null)
            {
                input.LookDragged -= Look;
                if (FreeLook) input.LookDragged += Look;
            }
            view.fieldOfView = firstPerson ? 76f : Mathf.Lerp(66f, overviewFov, distance);
            if (firstPerson && target != null && hidden.Count == 0)
            {
                foreach (var renderer in body)
                {
                    if (renderer == null || renderer.forceRenderingOff || !(renderer is SkinnedMeshRenderer || renderer is MeshRenderer)) continue;
                    renderer.forceRenderingOff = true;
                    hidden.Add(renderer);
                }
            }
            else if (!firstPerson) ShowTarget();
            SnapToTarget();
        }

        private void ShowTarget()
        {
            foreach (var renderer in hidden)
                if (renderer != null) renderer.forceRenderingOff = false;
            hidden.Clear();
        }

        // Staged sequences were authored relative to the original overhead camera.
        public void FrameOverview()
        {
            if (!FreeLook || target == null) return;
            ShowTarget();
            transform.SetPositionAndRotation(GroundPosition(target) + offset, overview);
            view.fieldOfView = overviewFov;
        }

        private void Look(Vector2 delta)
        {
            if (Time.timeScale <= 0f || FocusPoint.HasValue) return;
            float degrees = 155f / Mathf.Max(1f, Screen.safeArea.width);
            yaw = Mathf.Repeat(yaw + delta.x * degrees, 360f);
            if (firstPerson) pitch = Mathf.Clamp(pitch - delta.y * degrees, -38f, 76f);
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            velocity = Vector3.zero;
            if (FreeLook) FrameClose(0f);
            else
            {
                transform.position = GroundPosition(target) + offset;
                if (input != null) transform.rotation = overview;
            }
        }

        private void LateUpdate()
        {
            if (target == null || Time.deltaTime <= 0f) return;
            if (FreeLook)
            {
                FrameClose(Time.deltaTime);
                return;
            }
            Vector3 destination = GroundPosition(target) + offset;
            transform.position = smoothTime > 0f
                ? Vector3.SmoothDamp(transform.position, destination, ref velocity, smoothTime)
                : destination;
        }

        private void FrameClose(float dt)
        {
            Vector3 origin = target.position;
            float tilt = firstPerson ? pitch : Mathf.Lerp(13f, overview.eulerAngles.x, distance);
            float blend = dt <= 0f ? 1f : 1f - Mathf.Exp(-14f * dt);
            if (FocusPoint is Vector3 point)
            {
                Vector3 bearing = Vector3.ProjectOnPlane(point - origin, Vector3.up);
                if (bearing.sqrMagnitude > .001f)
                    yaw = Mathf.LerpAngle(yaw, Quaternion.LookRotation(bearing).eulerAngles.y, blend);
                tilt = firstPerson ? Mathf.Atan2(eyeHeight, Mathf.Max(.35f, bearing.magnitude)) * Mathf.Rad2Deg - 9f
                    : Mathf.Lerp(30f, overview.eulerAngles.x, distance);
            }
            float heading = Mathf.LerpAngle(transform.eulerAngles.y, yaw, blend);
            float elevation = Mathf.LerpAngle(transform.eulerAngles.x, tilt, blend);
            Quaternion facing = Quaternion.Euler(0, heading, 0);
            Quaternion rotation = Quaternion.Euler(elevation, heading, 0);
            if (firstPerson)
            {
                transform.SetPositionAndRotation(origin + Vector3.up * eyeHeight, rotation);
                return;
            }

            // The optical axis rises faster than the boom, leaving more room above the player.
            Vector3 close = Vector3.up * .74f - Quaternion.Euler(26f, 0, 0) * Vector3.forward * shoulderDistance;
            Vector3 far = Quaternion.Euler(0, -overview.eulerAngles.y, 0) * offset;
            // Smooth only translation. Damping the orbit itself cuts through the player on quick turns.
            Vector3 destination = Vector3.Lerp(origin, GroundPosition(target), distance);
            float lag = smoothTime * Mathf.Lerp(.24f, 1f, distance);
            pivot = dt > 0f && lag > 0f
                ? Vector3.SmoothDamp(pivot, destination, ref velocity, lag)
                : destination;
            transform.SetPositionAndRotation(pivot + facing * Vector3.Lerp(close, far, distance), rotation);
        }

        private static Vector3 GroundPosition(Transform player) =>
            new Vector3(player.position.x, 0f, player.position.z);
    }
}
