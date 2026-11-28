using UnityEngine;

namespace Brototo.Movement
{
    public abstract class HumanoidAnimation : MonoBehaviour
    {
        private static readonly int RunBlendParameter = Animator.StringToHash("RunBlend");
        private static readonly int MotionSpeedParameter = Animator.StringToHash("MotionSpeed");
        private static readonly int StandingState = Animator.StringToHash("Base Layer.Standing");
        private static readonly int LocomotionState = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int[] IdleStates =
        {
            Animator.StringToHash("Base Layer.Idle1"), Animator.StringToHash("Base Layer.Idle2"),
            Animator.StringToHash("Base Layer.Idle3")
        };
        [SerializeField] private Animator animator;
        [SerializeField, Min(0f)] private float transitionDuration = 0.15f;
        [SerializeField, Min(0f)] private float blendDamping = 0.12f;
        [SerializeField, Min(0f)] private float idleDelay = 4f;
        private readonly int[] idleBag = { 0, 1, 2 };
        private int bagIndex = 3;
        private int lastIdle = -1;
        private int currentState;
        private float stationaryTime;

        protected void SetAnimator(Animator visualAnimator)
        {
            animator = visualAnimator;
            ResetWait();
        }

        protected abstract bool ReadMotion(out float speed, out float walkSpeed,
            out float runSpeed, out bool moveRequested);

        protected virtual void OnEnable() => ResetWait();

        protected virtual void LateUpdate()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            if (!ReadMotion(out float speed, out float walkSpeed, out float runSpeed, out bool moveRequested)) return;
            float runBlend = Mathf.InverseLerp(walkSpeed, runSpeed, speed);
            animator.SetFloat(RunBlendParameter, runBlend, blendDamping, Time.deltaTime);
            animator.SetFloat(MotionSpeedParameter, Mathf.Clamp(speed / Mathf.Max(walkSpeed, 0.01f), 0.05f, 1f));
            if (speed > 0.05f)
            {
                stationaryTime = 0f;
                if (currentState != LocomotionState) Enter(LocomotionState);
                return;
            }

            // A requested move in place is still an action, not an idle request.
            stationaryTime = moveRequested ? 0f : stationaryTime + Time.deltaTime;
            if (stationaryTime < idleDelay || moveRequested)
            {
                if (currentState != StandingState) Enter(StandingState);
                return;
            }

            if (currentState == 0 || currentState == LocomotionState || currentState == StandingState)
                Enter(NextIdle());
            else if (!animator.IsInTransition(0))
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.fullPathHash == currentState && state.normalizedTime >= 1f) Enter(NextIdle());
            }
        }

        private void ResetWait()
        {
            stationaryTime = 0f;
            currentState = 0;
        }

        protected virtual void OnDisable() => ResetWait();
        protected virtual void OnApplicationPause(bool paused) => ResetWait();
        protected virtual void OnApplicationFocus(bool focused) => ResetWait();

        private void Enter(int state)
        {
            currentState = state;
            animator.CrossFadeInFixedTime(state, transitionDuration, 0, 0f);
        }

        private int NextIdle()
        {
            if (bagIndex == idleBag.Length)
            {
                for (int index = idleBag.Length - 1; index > 0; index--)
                {
                    int other = Random.Range(0, index + 1);
                    (idleBag[index], idleBag[other]) = (idleBag[other], idleBag[index]);
                }
                // Every idle plays once per bag, without a repeat at the bag boundary.
                if (idleBag[0] == lastIdle) (idleBag[0], idleBag[1]) = (idleBag[1], idleBag[0]);
                bagIndex = 0;
            }
            lastIdle = idleBag[bagIndex++];
            return IdleStates[lastIdle];
        }
    }
}
