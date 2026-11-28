using Brototo.Movement;
using UnityEngine;

namespace MonsterDigger
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class GravediggerFootAlignment : MonoBehaviour
    {
        [SerializeField] private PlayerMovement movement;
        [SerializeField] private Animator animator;
        [SerializeField, HideInInspector] private Quaternion leftSoleFrame;
        [SerializeField, HideInInspector] private Quaternion rightSoleFrame;
        [SerializeField, Range(0f, 30f)] private float maximumFootYaw = 14f;

        private Transform leftFoot;
        private Transform rightFoot;

        public void Configure(PlayerMovement motor, Animator visual)
        {
            movement = motor;
            animator = visual;
            BindFeet();
            // The skinned boots already turn out by about 15 degrees in the bind pose.
            leftSoleFrame = SoleFrameInBindPose(leftFoot, -15.5f);
            rightSoleFrame = SoleFrameInBindPose(rightFoot, 14.4f);
        }

        private void Awake() => BindFeet();

        private void LateUpdate()
        {
            if (movement == null || animator == null || !animator.isActiveAndEnabled)
                return;

            AlignFeet(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.04f, .35f, movement.Speed)));
        }

        private void BindFeet()
        {
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.isHuman)
                return;

            leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }

        private Quaternion SoleFrameInBindPose(Transform foot, float yaw) =>
            foot == null ? Quaternion.identity : Quaternion.Inverse(foot.rotation) *
                transform.rotation * Quaternion.AngleAxis(yaw, Vector3.up);

        private void AlignFeet(float weight)
        {
            if (weight <= 0f)
                return;

            AlignFoot(leftFoot, leftSoleFrame, weight);
            AlignFoot(rightFoot, rightSoleFrame, weight);
        }

        private void AlignFoot(Transform foot, Quaternion soleFrame, float weight)
        {
            if (foot == null)
                return;

            // Isolate the twist around the character's vertical axis, even with a lifted heel.
            Quaternion boot = Quaternion.Inverse(transform.rotation) * foot.rotation * soleFrame;
            if (boot.y * boot.y + boot.w * boot.w < .0001f)
                return;

            float yaw = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(boot.y, boot.w) * Mathf.Rad2Deg);
            float correction = Mathf.Clamp(yaw, -maximumFootYaw, maximumFootYaw) - yaw;
            foot.rotation = Quaternion.AngleAxis(correction * weight, transform.up) * foot.rotation;
        }
    }
}
