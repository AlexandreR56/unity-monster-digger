using Brototo.Movement;
using MonsterDigger.Exploration;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal sealed class SectorGate
    {
        private readonly Transform blocker, left, right, lockModel, chains;
        private readonly Quaternion leftRest, rightRest, lockRotation;
        private readonly Vector3 lockPosition, lockScale;
        private readonly float outward;
        private Vector3 cameraRest, cameraGate;
        private float time;
        private bool open;

        internal SectorGate(Transform gate, Vector3 safePoint)
        {
            blocker = gate.Find("Gate Collision");
            var visuals = gate.Find("Locked Gate");
            left = visuals.Find("Left Hinge");
            right = visuals.Find("Right Hinge");
            lockModel = visuals.Find("Padlock");
            chains = visuals.Find("Chains");
            leftRest = left.localRotation;
            rightRest = right.localRotation;
            lockPosition = lockModel.localPosition;
            lockScale = lockModel.localScale;
            lockRotation = lockModel.localRotation;
            outward = Vector3.Dot(blocker.forward, blocker.position - safePoint) > 0f ? 1f : -1f;
        }

        internal bool Playing { get; private set; }
        internal Vector3 Position => blocker.position;
        internal GameObject Blocker => blocker.gameObject;
        internal Vector3 Outward => blocker.forward * outward;

        internal void Restore(bool opened)
        {
            Playing = false;
            open = opened;
            blocker.gameObject.SetActive(!open);
            lockModel.gameObject.SetActive(!open);
            lockModel.SetLocalPositionAndRotation(lockPosition, lockRotation);
            lockModel.localScale = lockScale;
            if (chains != null)
            {
                chains.gameObject.SetActive(!open);
                chains.localPosition = Vector3.zero;
            }
            PoseLeaves(open ? 1f : 0f);
        }

        internal void Begin(PlayerCameraFollow follow, GravediggerExploration exploration)
        {
            Begin();
            cameraRest = follow.transform.position;
            cameraGate = cameraRest + CreatureArmy.Horizontal(Position - exploration.PlayerPosition);
            follow.enabled = false;
        }

        internal bool Tick(PlayerCameraFollow follow, float dt, System.Action<Vector3> breakEffect)
        {
            bool finished = Tick(dt, breakEffect);
            float blend = Ease(time / .93f) * Ease((3.55f - time) / .86f);
            follow.transform.position = Vector3.Lerp(cameraRest, cameraGate, blend);
            if (finished) Finish(follow);
            return finished;
        }

        internal void Begin()
        {
            Playing = true;
            time = 0f;
        }

        internal bool Tick(float dt, System.Action<Vector3> breakEffect)
        {
            float previous = time;
            time += dt;
            float tremble = Ease((time - .68f) / .22f) * (1f - Ease((time - 1.18f) / .18f));
            float drop = Mathf.Clamp01((time - 1.23f) / .56f);
            if (previous < 1.23f && time >= 1.23f)
                breakEffect(lockModel.position);
            lockModel.localPosition = lockPosition + Vector3.right * (Mathf.Sin(time * 73f) * tremble * .045f) -
                Vector3.up * (.73f * drop * drop);
            lockModel.localRotation = lockRotation * Quaternion.Euler(82f * drop, 0f, 9f * Mathf.Sin(time * 63f) * tremble);
            lockModel.localScale = lockScale * (1f - Ease((time - 1.94f) / .30f));
            lockModel.gameObject.SetActive(time < 2.24f);
            if (chains != null)
            {
                chains.localPosition = Vector3.down * (.95f * drop * drop);
                chains.gameObject.SetActive(drop < .90f);
            }
            float leaves = Ease((time - 1.44f) / 1.14f);
            PoseLeaves(leaves);
            if (!open && leaves >= .82f)
            {
                open = true;
                blocker.gameObject.SetActive(false);
            }
            if (time < 3.55f)
                return false;
            Restore(true);
            return true;
        }

        internal void Finish(PlayerCameraFollow follow)
        {
            Restore(true);
            follow.transform.position = cameraRest;
            follow.enabled = true;
        }

        private void PoseLeaves(float amount)
        {
            left.localRotation = leftRest * Quaternion.Euler(0f, -93f * outward * amount, 0f);
            right.localRotation = rightRest * Quaternion.Euler(0f, 93f * outward * amount, 0f);
        }

        private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, value);
    }
}
