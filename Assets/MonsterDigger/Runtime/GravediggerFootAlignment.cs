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
            leftSoleFrame = FootYaw.SoleFrame(transform, leftFoot, -15.5f);
            rightSoleFrame = FootYaw.SoleFrame(transform, rightFoot, 14.4f);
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

        private void AlignFeet(float weight)
        {
            FootYaw.Limit(transform, leftFoot, leftSoleFrame, maximumFootYaw, weight);
            FootYaw.Limit(transform, rightFoot, rightSoleFrame, maximumFootYaw, weight);
        }
    }
}
