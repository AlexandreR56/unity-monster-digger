using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MonsterDigger.Creatures
{
    internal sealed partial class CreatureLocomotion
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
            hitUntil = 0f;
            alternate = false;
            EndStrike();
            arrivalPending = celebrate && motionStyle.Arrival != null;
            arrivalTime = idle = 0f;
            rushing = false;
            PoseIdle(0f);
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
        private Vector3 hipsRest;
        private Quaternion hipsRestRotation;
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
        private bool OneLeg => HasLeg && !CanWalk;
        internal bool HasLeg => leftLeg.Bone != null || rightLeg.Bone != null;
        internal string Family { get; private set; }
        internal float Dominance { get; private set; }
        internal bool Special { get; private set; }
        internal float Reach => ShotRange > 0 ? ShotRange : Family == "Skeleton" && Special ? 3.25f : 0f;
        internal float ControlDuration => !Special ? 0f : Family switch
        {
            "Frankenstein" => .8f + Dominance,
            "Mummy" => 1.1f + Dominance,
            _ => 0f
        };
        internal float ShotRange { get; private set; }
        internal float StrikeDelay { get; private set; }
        internal float ShieldReduction { get; private set; }
        private bool shootsLeft;
        private Vector3 hitAxis;
        private float hitUntil, hitAngle;

        internal void ReactToHit(Vector3 source, float degrees)
        {
            Vector3 away = CreatureArmy.Horizontal(creature.position - source);
            hitAxis = Vector3.Cross(Vector3.up, away).normalized;
            hitAngle = degrees;
            hitUntil = Time.time + .21f;
        }

        // Applied after a fresh pose, so simultaneous hits never accumulate rotation.
        private void Flinch()
        {
            float remaining = hitUntil - Time.time;
            if (remaining <= 0f || hitAxis.sqrMagnitude < .01f || spine.Bone == null) return;
            float weight = Ease(remaining / .16f);
            spine.Bone.rotation = Quaternion.AngleAxis(hitAngle * weight, hitAxis) * spine.Bone.rotation;
        }

        private void BindCreature(MonsterRigBinder rig)
        {
            binder = rig;
            creature = rig.transform;
            animator = rig.GetComponent<Animator>();
            motionStyle = rig.Motion;
            // Resolve once per actor. The torso breaks ties between equally represented families.
            Family = BodyPartInventory.Dominant(rig.PartAt, out int best);
            Dominance = best / 6f;
            RollSpecial();
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            hipsRest = hips.localPosition;
            hipsRestRotation = hips.localRotation;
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
            leftStyle = ArmStyle(leftHand != null ? left : null);
            rightStyle = ArmStyle(rightHand != null ? right : null);
            ShotRange = Mathf.Max(leftRange, rightRange);
            StrikeDelay = Mathf.Min(left?.StrikeDelay ?? 1f, right?.StrikeDelay ?? 1f);
            ShieldReduction = Mathf.Max(left?.ShieldReduction ?? 0f, right?.ShieldReduction ?? 0f);
            if (leftLeg.Bone != null)
            {
                leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                leftFootRest = leftFoot.localRotation;
                leftSoleFrame = FootYaw.SoleFrame(creature, leftFoot, animator.GetBoneTransform(HumanBodyBones.LeftToes));
            }
            if (rightLeg.Bone != null)
            {
                rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                rightFootRest = rightFoot.localRotation;
                rightSoleFrame = FootYaw.SoleFrame(creature, rightFoot, animator.GetBoneTransform(HumanBodyBones.RightToes));
            }
        }

        private bool Present(AnatomicalSlot slot) => binder.GetRenderer(slot).enabled;

        internal void UpdateEscort(Vector3 motion, float walkSpeed, float runSpeed, float dt)
        {
            if (motion.sqrMagnitude > .000001f)
            {
                float motionSpeed = motion.magnitude / Mathf.Max(.0001f, dt);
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
                    PoseStride(motionSpeed, dt);
                }
                return;
            }

            rushing = false;
            idle += dt;
            if (hopWeight > 0f)
            {
                PoseStride(0f, dt);
                if (hopWeight > 0f) return;
            }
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

        internal void Push(Vector3 contact, float phase, float dt)
        {
            DestroyWalk();
            arrivalPending = false;
            Vector3 direction = CreatureArmy.Horizontal(contact - creature.position);
            if (direction.sqrMagnitude > .001f)
                creature.rotation = Quaternion.RotateTowards(creature.rotation, Facing(direction), 720f * dt);
            float effort = Mathf.Sin(phase * Mathf.PI);
            float release = Ease((phase - .68f) / .24f);
            float press = (1f - release) * (.42f + .58f * effort);
            spine.Pose(motionStyle.Lean + 24f * press);
            head.Pose(-5f - 10f * press);
            leftLeg.Bend(creature, -14f * press);
            rightLeg.Bend(creature, -6f * press);
            leftShin.Bend(creature, 21f * press);
            rightShin.Bend(creature, 11f * press);
            PushArm(true, contact, release);
            PushArm(false, contact, release);
        }

        private void PushArm(bool left, Vector3 contact, float release)
        {
            Joint arm = left ? leftArm : rightArm;
            if (arm.Bone == null) return;
            float side = left ? -1f : 1f;
            Vector3 delta = creature.InverseTransformDirection(contact - arm.Bone.position);
            delta.x = Mathf.Clamp(delta.x, -.14f, .14f);
            delta.z = Mathf.Max(.28f, delta.z);
            delta.y = Mathf.Clamp(delta.y, -.7f, .35f);
            Vector3 reach = delta.normalized;
            Vector3 upper = reach + new Vector3(side * .32f, -.46f, 0f);
            Vector3 lower = reach + new Vector3(-side * .23f, .46f, 0f);
            AimArm(left, Vector3.Lerp(upper, new Vector3(side * .25f, -.94f, .09f), release),
                Vector3.Lerp(lower, new Vector3(side * .04f, -.94f, .22f), release));
        }

        internal void PoseArrivalArms(float blend, float spread)
        {
            if (blend <= 0f) return;
            ArrivalArm(true, blend, spread);
            ArrivalArm(false, blend, spread);
        }

        private void ArrivalArm(bool left, float blend, float spread)
        {
            Transform arm = left ? leftArm.Bone : rightArm.Bone;
            Transform elbow = left ? leftForearm.Bone : rightForearm.Bone;
            if (arm == null || elbow == null) return;
            Quaternion start = arm.localRotation;
            float side = left ? -1f : 1f;
            AimArm(left, new Vector3(side * (.28f + spread), -.87f, .23f), new Vector3(side * .12f, -.67f, .54f));
            arm.localRotation = Quaternion.Slerp(start, arm.localRotation, blend);
            elbow.localRotation = Quaternion.Slerp(left ? leftForearm.Rest : rightForearm.Rest, elbow.localRotation, blend);
        }

        internal void StandGuard(Vector3 target, float dt, bool royalPose = false)
        {
            DestroyWalk();
            idle += dt;
            Vector3 direction = CreatureArmy.Horizontal(target - creature.position);
            if (direction.sqrMagnitude > .001f)
                creature.rotation = Quaternion.RotateTowards(creature.rotation, Facing(direction), 720f * dt);
            PoseIdle(dt, poseArms: false);
            PoseGuard(royalPose ? .08f * Mathf.Sin(idle * 2.8f) : 0f);
            Flinch();
        }

        private void AimArm(bool left, Vector3 upper, Vector3 lower)
        {
            // The ARP arm chains have mirrored bind axes. Aim the segments in the creature's frame.
            Joint arm = left ? leftArm : rightArm;
            Joint forearm = left ? leftForearm : rightForearm;
            arm.Aim(forearm.Bone, creature.TransformDirection(upper));
            forearm.Aim(left ? leftHand : rightHand, creature.TransformDirection(lower));
        }

        internal void Collapse(float progress)
        {
            DestroyWalk();
            EndStrike();
            float fall = Ease(progress);
            Vector3 heading = CreatureArmy.Horizontal(creature.forward);
            if (heading.sqrMagnitude < .001f)
                heading = Vector3.forward;
            creature.rotation = Quaternion.LookRotation(heading) * Quaternion.Euler(0f, 0f, 87f * fall);
            spine.Pose(28f * fall);
            head.Pose(19f * fall);
            AimArm(true, new Vector3(-.35f, -.8f, .31f), new Vector3(.38f, -.56f, .61f));
            AimArm(false, new Vector3(.23f, -.87f, .24f), new Vector3(-.41f, -.5f, .51f));
        }

        internal void Rise(ArmySector.Arrival arrival, float progress, bool alternate)
        {
            float crouch = 1f - Ease(progress);
            bool buried = arrival == ArmySector.Arrival.Buried;
            bool lying = arrival == ArmySector.Arrival.Dormant;
            float sink = buried ? 1.12f : lying ? .60f : .15f;
            Vector3 offset = (Vector3.down * sink + (lying ? Vector3.back * .32f : Vector3.zero)) * crouch;
            hips.localPosition = hipsRest + hips.parent.InverseTransformVector(creature.TransformVector(offset));
            float tilt = (lying ? -79f : buried ? 24f : -17f) * crouch;
            hips.localRotation = hipsRestRotation;
            hips.rotation = Quaternion.AngleAxis(tilt, creature.right) * hips.rotation;
            spine.Pose((lying ? 11f : 23f) * crouch);
            head.Pose(26f * crouch);
            PoseGuard(0f);
            leftLeg.Pose(-55f * crouch);
            rightLeg.Pose(-43f * crouch);
            leftShin.Pose(79f * crouch);
            rightShin.Pose(66f * crouch);
            if (buried && crouch > .01f)
            {
                float side = alternate ? -1f : 1f;
                AimArm(alternate, new Vector3(side * .32f, Mathf.Lerp(-.90f, .74f, crouch), .32f + .21f * crouch),
                    new Vector3(-side * .10f, Mathf.Lerp(-.33f, .83f, crouch), .86f - .55f * crouch));
            }
        }

        private float hopPhase, hopWeight, hopSpeed;

        internal void PoseStride(float speed, float dt)
        {
            if (CanWalk)
            {
                idle += dt;
                PoseIdle(dt);
                return;
            }
            if (!OneLeg)
            {
                // Incomplete crawlers can only pull with the arms they actually have.
                idle += dt;
                float pull = Mathf.Sin(idle * 9f * motionStyle.Pace);
                spine.Pose(motionStyle.Lean + pull * 9f, 0f, pull * 6f);
                head.Pose(-6f + pull * 4f);
                AimArm(true, new Vector3(-.32f, -.7f, .34f + .5f * pull), new Vector3(.1f, -.5f, .85f));
                AimArm(false, new Vector3(.32f, -.7f, .34f - .5f * pull), new Vector3(-.1f, -.5f, .85f));
                return;
            }

            bool moving = speed > .01f;
            hopWeight = Mathf.MoveTowards(hopWeight, moving ? 1f : 0f, dt / (moving ? .08f : .14f));
            if (hopWeight <= 0f)
            {
                ClearHop();
                return;
            }
            if (moving) hopSpeed = Mathf.Lerp(hopSpeed, speed, 1f - Mathf.Exp(-18f * dt));
            float pace = Mathf.InverseLerp(.6f, 5.2f, hopSpeed);
            float frequency = Mathf.Lerp(1.95f, 3.35f, pace) * Mathf.Sqrt(motionStyle.Pace);
            float support = Mathf.Lerp(.39f, .23f, pace);
            hopPhase = Mathf.Repeat(hopPhase + dt * frequency, 1f);
            float planted = Mathf.Clamp01(hopPhase / support);
            float air = Mathf.Clamp01((hopPhase - support) / (1f - support));
            float lift = 4f * air * (1f - air) * hopWeight;
            float compression = Mathf.Sin(Mathf.PI * planted) * hopWeight;
            float reach = Mathf.Min(.16f, .5f * support * hopSpeed / frequency) * hopWeight;
            float sweep = reach * (1f - 2f * planted + 2f * Ease(air));
            float height = Mathf.Lerp(.085f, .19f, pace) * lift;
            float dip = .09f * compression + .85f * sweep * sweep;
            bool left = leftFoot != null;
            float side = left ? -1f : 1f;
            Vector3 shift = creature.right * (side * .055f * hopWeight);
            hips.localPosition = hipsRest + hips.parent.InverseTransformVector(shift + Vector3.up * (height - dip));

            // Keep the sole back through take-off, tuck the knee, then reach for the next landing.
            ResetStance();
            Vector3 correction = creature.forward * sweep + Vector3.up * (dip + .105f * lift) - shift;
            Brace(left ? leftLeg : rightLeg, left ? leftShin : rightShin, left ? leftFoot : rightFoot, correction);
            LimitWalkYaw(hopWeight);
            float swing = (lift - compression) * side;
            spine.Pose(motionStyle.Lean + 12f * compression + 5f * lift, 8f * swing, -side * 6f * hopWeight);
            head.Pose(-5f - 7f * compression, -5f * swing);
            BalanceArm(true, swing);
            BalanceArm(false, -swing);
        }

        private void BalanceArm(bool left, float swing)
        {
            float side = left ? -1f : 1f;
            AimArm(left, new Vector3(side * (.25f + .26f * hopWeight), -.94f + .32f * hopWeight, .09f + .62f * swing),
                new Vector3(side * .04f, -.94f + .71f * hopWeight, .22f + .59f * hopWeight));
        }

        private void ClearHop()
        {
            hopWeight = hopPhase = hopSpeed = 0f;
            hips.localPosition = hipsRest;
            ResetStance();
        }

        private void PoseIdle(float dt, bool poseArms = true)
        {
            if (!HasLeg)
            {
                Vector3 heading = Vector3.ProjectOnPlane(creature.forward, Vector3.up);
                creature.rotation = Quaternion.RotateTowards(creature.rotation, Facing(heading), dt * 290f);
            }
            float breath = Mathf.Sin(idle * 4f * motionStyle.Pace);
            float search = Mathf.Sin(idle * 1.4f * motionStyle.Pace);
            spine.Pose(motionStyle.Lean + breath * 2.6f, search * 2.4f);
            head.Pose(-5f + breath * 3f, search * 11f);
            if (poseArms)
            {
                AimArm(true, new Vector3(-.25f, -.94f, .09f + breath * .04f), new Vector3(-.04f, -.94f, .22f));
                AimArm(false, new Vector3(.26f, -.94f, .09f - breath * .04f), new Vector3(.04f, -.94f, .22f));
            }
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
            if (hopWeight > 0f) ClearHop();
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
