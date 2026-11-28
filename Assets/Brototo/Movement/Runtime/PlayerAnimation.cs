using UnityEngine;

namespace Brototo.Movement
{
    public sealed class PlayerAnimation : HumanoidAnimation
    {
        [SerializeField] private PlayerMovement movement;

        public void Configure(PlayerMovement motor, Animator visualAnimator)
        {
            movement = motor;
            SetAnimator(visualAnimator);
        }

        protected override bool ReadMotion(out float speed, out float walkSpeed,
            out float runSpeed, out bool moveRequested)
        {
            speed = movement != null ? movement.Speed : 0f;
            walkSpeed = movement != null ? movement.WalkSpeed : 1.5f;
            runSpeed = movement != null ? movement.RunSpeed : 3f;
            moveRequested = movement != null && movement.IsMoveRequested;
            return movement != null;
        }
    }
}
