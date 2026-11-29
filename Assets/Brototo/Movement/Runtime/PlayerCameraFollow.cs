using UnityEngine;

namespace Brototo.Movement
{
    /// <summary>Follows the target's horizontal ground motion with the authored camera framing.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class PlayerCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset;
        [SerializeField, Min(0f)] private float smoothTime = .18f;
        private Vector3 velocity;

        public void Configure(Transform player)
        {
            target = player;
            if (target != null) offset = transform.position - GroundPosition(target);
            velocity = Vector3.zero;
        }

        private void Start() => SnapToTarget();

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.position = GroundPosition(target) + offset;
            velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (target == null || Time.deltaTime <= 0f) return;
            Vector3 destination = GroundPosition(target) + offset;
            transform.position = smoothTime > 0f
                ? Vector3.SmoothDamp(transform.position, destination, ref velocity, smoothTime)
                : destination;
        }

        private static Vector3 GroundPosition(Transform player) =>
            new Vector3(player.position.x, 0f, player.position.z);
    }
}
