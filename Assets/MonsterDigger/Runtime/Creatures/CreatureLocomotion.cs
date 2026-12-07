using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MonsterDigger.Creatures
{
    internal sealed class CreatureLocomotion
    {
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly Color WarmFill = new(.55f, .46f, .37f);
        private readonly MaterialPropertyBlock glow = new();
        private readonly AnimationClip walk;
        private readonly float maximumWalkingFootYaw;
        private float idle;

        internal CreatureLocomotion(MonsterRigBinder rig, AnimationClip walk, float maximumWalkingFootYaw)
        {
            this.walk = walk;
            this.maximumWalkingFootYaw = maximumWalkingFootYaw;
            BindCreature(rig);
        }

        internal void BeginEscort(bool celebrate)
        {
            DestroyWalk();
            arrivalPending = celebrate && motionStyle.Arrival != null;
            arrivalTime = idle = 0f;
            rushing = false;
            SetFill(WarmFill * .34f);
        }

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

        internal struct Joint
        {
            internal Transform Bone;
            internal Quaternion Rest;

            internal Joint(Animator animator, HumanBodyBones bone, bool present = true)
            {
                Bone = present ? animator.GetBoneTransform(bone) : null;
                Rest = Bone != null ? Bone.localRotation : Quaternion.identity;
            }

            internal void Pose(float pitch, float yaw = 0f, float roll = 0f)
            {
                if (Bone != null)
                    Bone.localRotation = Rest * Quaternion.Euler(pitch, yaw, roll);
            }

            internal void Bend(Transform root, float degrees)
            {
                if (Bone != null)
                    Bone.rotation = Quaternion.AngleAxis(degrees, root.right) * Bone.parent.rotation * Rest;
            }

            internal void Aim(Transform tip, Vector3 direction)
            {
                if (Bone == null || tip == null) return;
                Bone.localRotation = Rest;
                Bone.rotation = Quaternion.FromToRotation(tip.position - Bone.position, direction) * Bone.rotation;
            }
        }

        private MonsterRigBinder binder;
        internal Transform creature;
        private Animator animator;
        internal Transform hips, leftHand, rightHand, leftFoot, rightFoot;
        private Quaternion leftSoleFrame, rightSoleFrame;
        internal Joint spine, head, leftArm, rightArm, leftLeg, rightLeg;
        private Joint leftForearm, rightForearm;
        internal Joint leftShin, rightShin;
        private bool rushing;
        private bool arrivalPending;
        private float arrivalTime, clipBlend;
        internal CreatureMotion motionStyle;
        private AnimationClip activeClip;
        private PlayableGraph walkGraph;
        private AnimationMixerPlayable motionMixer;
        private AnimationClipPlayable motionClip;
        private int motionInput;
        private const float ClipBlendDuration = .14f;

        internal bool CanWalk => leftLeg.Bone != null && rightLeg.Bone != null;
        internal bool HasLeg => leftLeg.Bone != null || rightLeg.Bone != null;
        internal float ShotRange { get; private set; }
        internal float StrikeDelay { get; private set; }
        internal float ShieldReduction { get; private set; }
        private bool shootsLeft;
        private void BindCreature(MonsterRigBinder rig)
        {
            binder = rig;
            creature = rig.transform;
            animator = rig.GetComponent<Animator>();
            motionStyle = rig.Motion;
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            leftHand = Present(AnatomicalSlot.LeftArm) ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            rightHand = Present(AnatomicalSlot.RightArm) ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            spine = new Joint(animator, HumanBodyBones.Chest);
            if (spine.Bone == null)
                spine = new Joint(animator, HumanBodyBones.Spine);
            head = new Joint(animator, HumanBodyBones.Head, Present(AnatomicalSlot.Head));
            leftArm = new Joint(animator, HumanBodyBones.LeftUpperArm, Present(AnatomicalSlot.LeftArm));
            rightArm = new Joint(animator, HumanBodyBones.RightUpperArm, Present(AnatomicalSlot.RightArm));
            leftForearm = new Joint(animator, HumanBodyBones.LeftLowerArm, leftArm.Bone != null);
            rightForearm = new Joint(animator, HumanBodyBones.RightLowerArm, rightArm.Bone != null);
            leftLeg = new Joint(animator, HumanBodyBones.LeftUpperLeg, Present(AnatomicalSlot.LeftLeg));
            rightLeg = new Joint(animator, HumanBodyBones.RightUpperLeg, Present(AnatomicalSlot.RightLeg));
            leftShin = new Joint(animator, HumanBodyBones.LeftLowerLeg, leftLeg.Bone != null);
            rightShin = new Joint(animator, HumanBodyBones.RightLowerLeg, rightLeg.Bone != null);
            BodyPartDefinition left = binder.PartAt(AnatomicalSlot.LeftArm);
            BodyPartDefinition right = binder.PartAt(AnatomicalSlot.RightArm);
            float leftRange = leftHand != null ? left?.ShotRange ?? 0f : 0f;
            float rightRange = rightHand != null ? right?.ShotRange ?? 0f : 0f;
            shootsLeft = leftRange > rightRange;
            ShotRange = Mathf.Max(leftRange, rightRange);
            StrikeDelay = Mathf.Min(left?.StrikeDelay ?? 1f, right?.StrikeDelay ?? 1f);
            ShieldReduction = Mathf.Max(left?.ShieldReduction ?? 0f, right?.ShieldReduction ?? 0f);
            if (CanWalk)
            {
                leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                leftSoleFrame = FootYaw.SoleFrame(creature, leftFoot, animator.GetBoneTransform(HumanBodyBones.LeftToes));
                rightSoleFrame = FootYaw.SoleFrame(creature, rightFoot, animator.GetBoneTransform(HumanBodyBones.RightToes));
            }
        }

        private bool Present(AnatomicalSlot slot) => binder.GetRenderer(slot).enabled;

        internal void UpdateEscort(Vector3 motion, float walkSpeed, float runSpeed, float dt)
        {
            if (motion.sqrMagnitude > .000001f)
            {
                float motionSpeed = motion.magnitude / dt;
                float runThreshold = Mathf.Lerp(walkSpeed, runSpeed, rushing ? .28f : .52f);
                rushing = motionSpeed >= runThreshold;
                AnimationClip clip = CanWalk ? (rushing ? motionStyle.Run ?? walk : walk) : motionStyle.Crawl;
                bool crawling = !CanWalk && clip != null;
                bool onAllFours = rushing && motionStyle.Gait == CreatureGait.Predator &&
                    clip != null && clip == motionStyle.Run && leftHand != null && rightHand != null && CanWalk;
                arrivalPending = false;
                Quaternion heading = crawling ? Quaternion.LookRotation(motion) : Facing(motion);
                creature.rotation = Quaternion.RotateTowards(creature.rotation, heading, dt * 290f);
                creature.position += motion;
                if (clip != null)
                {
                    float referenceSpeed = rushing || crawling ? runSpeed : walkSpeed;
                    float pace = Mathf.Clamp(motionSpeed / Mathf.Max(.1f, referenceSpeed), .65f, 1.28f);
                    PlayMotion(clip, motionStyle.Pace * pace, dt);
                    if (crawling || onAllFours)
                        GroundCrawl(includeFeet: onAllFours);
                    else if (clip == walk)
                    {
                        LimitWalkYaw(1f);
                        // CullUpdateTransforms can leave the last sampled bone pose in place off-screen.
                        if (binder.GetRenderer(AnatomicalSlot.Torso).isVisible)
                            spine.Bone.localRotation *= Quaternion.Euler(motionStyle.Lean * clipBlend, 0f, 0f);
                    }
                }
                else
                {
                    if (walkGraph.IsValid())
                        DestroyWalk();
                    idle += dt;
                    PoseMissingLegStride(Mathf.Sin(idle * 11f * motionStyle.Pace));
                }
                return;
            }

            rushing = false;
            idle += dt;
            if (arrivalPending)
            {
                arrivalTime += dt;
                arrivalPending = arrivalTime < motionStyle.Arrival.length;
                if (arrivalPending)
                    PlayMotion(motionStyle.Arrival, 1f, dt);
            }
            if (!arrivalPending)
            {
                if (motionStyle.Idle != null)
                    PlayMotion(motionStyle.Idle, motionStyle.Pace, dt);
                else
                {
                    if (walkGraph.IsValid())
                        DestroyWalk();
                    PoseIdle(dt);
                }
            }

            if (idle < .65f)
                SetFill(WarmFill * (.34f + .5f * Ease(1f - idle / .65f)));
            else if (idle - dt < .65f)
                SetFill(WarmFill * .34f);
        }

        internal void Attack(Vector3 target, float phase, float dt, bool shot = false, bool royalPose = false)
        {
            DestroyWalk();
            Vector3 direction = CreatureArmy.Horizontal(target - creature.position);
            if (direction.sqrMagnitude > .001f)
                creature.rotation = Quaternion.RotateTowards(creature.rotation, Facing(direction), 720f * dt);
            float windup = Mathf.Sin(Mathf.PI * Mathf.Clamp01(phase / .52f));
            float followThrough = Mathf.Sin(Mathf.PI * Mathf.Clamp01((phase - .29f) / .71f));
            spine.Pose(-19f * windup + 25f * followThrough);
            head.Pose(-9f * followThrough);
            if (royalPose)
            {
                PoseRoyalArms(windup, followThrough);
            }
            else if (shot)
            {
                Joint hand = shootsLeft ? leftArm : rightArm;
                hand.Pose(-80f + 20f * followThrough, 0f, shootsLeft ? 7f : -7f);
            }
            else if (rightHand != null)
            {
                rightArm.Pose(-62f * windup - 108f * followThrough, -20f * followThrough, -18f);
                leftArm.Pose(-22f * windup, 0f, 13f);
            }
            else if (leftHand != null)
                leftArm.Pose(-62f * windup - 108f * followThrough, 20f * followThrough, 18f);
        }

        internal void Push(Vector3 objectPosition, float phase, float dt)
        {
            DestroyWalk();
            Vector3 direction = CreatureArmy.Horizontal(objectPosition - creature.position);
            if (direction.sqrMagnitude > .001f)
                creature.rotation = Quaternion.RotateTowards(creature.rotation, Facing(direction), 720f * dt);
            float pressure = Mathf.Sin(phase * Mathf.PI);
            spine.Pose(16f + pressure * 13f);
            leftArm.Pose(-68f - pressure * 13f, 0f, 8f);
            rightArm.Pose(-68f - pressure * 13f, 0f, -8f);
            leftLeg.Pose(-6f * pressure);
            rightLeg.Pose(11f * pressure);
        }

        internal void StandGuard(float dt)
        {
            DestroyWalk();
            idle += dt;
            PoseIdle(dt);
            PoseRoyalArms(Mathf.Sin(idle * 2.8f) * .09f, 0f);
        }

        private void PoseRoyalArms(float windup, float strike)
        {
            // Aim along the arm segments from their bind pose. The two ARP arm chains have mirrored local axes.
            leftArm.Aim(leftForearm.Bone, creature.TransformDirection(new Vector3(-.40f, -.88f, .26f)));
            leftForearm.Aim(leftHand, creature.TransformDirection(new Vector3(.16f, -.40f, .89f)));
            rightArm.Aim(rightForearm.Bone, creature.TransformDirection(new Vector3(.42f + .22f * windup,
                -.86f + .69f * windup + .63f * strike, .32f + .76f * strike)));
            rightForearm.Aim(rightHand, creature.TransformDirection(new Vector3(-.16f - .22f * strike,
                -.35f + .76f * windup, .93f)));
        }

        internal void Collapse(float progress)
        {
            DestroyWalk();
            float fall = Ease(progress);
            Vector3 heading = CreatureArmy.Horizontal(creature.forward);
            if (heading.sqrMagnitude < .001f)
                heading = Vector3.forward;
            creature.rotation = Quaternion.LookRotation(heading) * Quaternion.Euler(0f, 0f, 87f * fall);
            spine.Pose(28f * fall);
            head.Pose(19f * fall);
        }

        internal void Rise(ArmySector.Arrival arrival, Vector3 home, Quaternion heading, float progress)
        {
            DestroyWalk();
            float crouch = 1f - Ease(progress);
            bool buried = arrival == ArmySector.Arrival.Buried;
            bool scattered = arrival == ArmySector.Arrival.Scattered;
            creature.SetPositionAndRotation(home - Vector3.up * (crouch * (buried ? 1.15f : .28f)),
                heading * Quaternion.Euler(0f, 0f, (scattered ? 78f : buried ? 0f : -13f) * crouch));
            spine.Pose((buried ? 23f : 38f) * crouch);
            head.Pose(33f * crouch);
            leftArm.Pose(-25f * crouch, 0f, (scattered ? 35f : 10f) * crouch);
            rightArm.Pose(-32f * crouch, 0f, -(scattered ? 45f : 10f) * crouch);
            leftLeg.Pose(-55f * crouch);
            rightLeg.Pose(-43f * crouch);
            leftShin.Pose(79f * crouch);
            rightShin.Pose(66f * crouch);
        }

        internal void PoseMissingLegStride(float stride)
        {
            float balance = leftLeg.Bone != null ? 8f : -8f;
            spine.Pose(motionStyle.Lean + stride * (HasLeg ? 6f : 11f), 0f, HasLeg ? balance : stride * 9f);
            head.Pose(-4f + stride * 5f);
            leftArm.Pose(-stride * 28f, 0f, 13f);
            rightArm.Pose(stride * 28f, 0f, -13f);
            leftLeg.Pose(-18f * stride);
            rightLeg.Pose(-18f * stride);
            leftShin.Pose(20f * Mathf.Max(0f, stride));
            rightShin.Pose(20f * Mathf.Max(0f, stride));
        }

        private void PoseIdle(float dt)
        {
            if (!HasLeg)
            {
                Vector3 heading = Vector3.ProjectOnPlane(creature.forward, Vector3.up);
                creature.rotation = Quaternion.RotateTowards(creature.rotation, Facing(heading), dt * 290f);
            }
            float breath = Mathf.Sin(idle * 4f * motionStyle.Pace);
            float search = Mathf.Sin(idle * 1.4f * motionStyle.Pace);
            float sway = motionStyle.Gait == CreatureGait.Heavy ? 1.5f : 3.5f;
            spine.Pose(motionStyle.Lean + breath * 2.6f, search * 2.4f);
            head.Pose(-5f + breath * 3f, search * 11f);
            leftArm.Pose(breath * sway, 0f, 11f);
            rightArm.Pose(-breath * sway, 0f, -11f);
            leftLeg.Pose(0f);
            rightLeg.Pose(0f);
            leftShin.Pose(0f);
            rightShin.Pose(0f);
        }

        internal Quaternion Facing(Vector3 direction) =>
            Quaternion.LookRotation(direction) * Quaternion.Euler(HasLeg ? 0f : 62f, 0f, 0f);

        internal void LimitWalkYaw(float weight)
        {
            FootYaw.Limit(creature, leftFoot, leftSoleFrame, maximumWalkingFootYaw, weight);
            FootYaw.Limit(creature, rightFoot, rightSoleFrame, maximumWalkingFootYaw, weight);
        }

        internal void GroundCrawl(bool includeFeet)
        {
            // Forelimb contact gives the imported arm-driven crawl a stable ground reference on the modular rig.
            if (leftHand == null || rightHand == null)
                return;
            float support = Mathf.Min(leftHand.position.y, rightHand.position.y);
            if (includeFeet)
                support = Mathf.Min(support, Mathf.Min(leftFoot.position.y, rightFoot.position.y));
            float adjustment = Mathf.Clamp(creature.position.y + .025f - support, -.10f, .32f);
            hips.position += Vector3.up * (adjustment * clipBlend);
        }

        internal void PlayMotion(AnimationClip clip, float speed, float dt)
        {
            if (!walkGraph.IsValid())
            {
                animator.enabled = true;
                walkGraph = PlayableGraph.Create("Creature motion");
                walkGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                motionMixer = AnimationMixerPlayable.Create(walkGraph, 2);
                AnimationPlayableOutput.Create(walkGraph, "Shared creature rig", animator).SetSourcePlayable(motionMixer);
                walkGraph.Play();
            }

            if (activeClip != clip)
            {
                motionInput = 1 - motionInput;
                RemoveMotionInput(motionInput);
                motionClip = AnimationClipPlayable.Create(walkGraph, clip);
                walkGraph.Connect(motionClip, 0, motionMixer, motionInput);
                clipBlend = activeClip == null ? 1f : 0f;
                activeClip = clip;
            }
            motionClip.SetSpeed(speed);

            int previous = 1 - motionInput;
            clipBlend = Mathf.MoveTowards(clipBlend, 1f, dt / ClipBlendDuration);
            motionMixer.SetInputWeight(motionInput, clipBlend);
            motionMixer.SetInputWeight(previous, 1f - clipBlend);
            if (clipBlend >= 1f)
                RemoveMotionInput(previous);
            walkGraph.Evaluate(dt);
        }

        private void RemoveMotionInput(int input)
        {
            Playable previous = motionMixer.GetInput(input);
            if (!previous.IsValid())
                return;
            walkGraph.Disconnect(motionMixer, input);
            previous.Destroy();
        }

        internal void DestroyWalk()
        {
            if (walkGraph.IsValid())
            {
                // Return un-driven joints (hands and feet) to the shared rig pose.
                walkGraph.Destroy();
                if (animator != null)
                    animator.Rebind();
            }
            activeClip = null;
            if (animator != null)
                animator.enabled = false;
        }

        internal void SetFill(Color fill)
        {
            for (int i = 0; i < BodyPartInventory.SlotCount; i++)
            {
                var renderer = binder.GetRenderer((AnatomicalSlot)i);
                if (!renderer.enabled)
                    continue;
                renderer.GetPropertyBlock(glow, 0);
                glow.SetColor(Emission, fill);
                renderer.SetPropertyBlock(glow, 0);
            }
        }

    }
}
