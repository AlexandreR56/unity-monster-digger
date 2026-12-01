using System.Collections.Generic;
using Brototo.Lighting;
using Brototo.Movement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace MonsterDigger.Creatures
{
    public sealed class LaboratoryRevival : MonoBehaviour
    {
        [SerializeField] private Transform cap, leftCoil, rightCoil, landing, gathering;
        [SerializeField] private Collider control;
        [SerializeField] private Light workLight;
        [SerializeField] private FakeLightSource[] coilCores;
        [SerializeField] private Renderer[] benchCoils = System.Array.Empty<Renderer>();
        [SerializeField] private LineRenderer arc;
        [SerializeField] private Material benchArcMaterial;
        [SerializeField] private Renderer capsule;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip click, charged, success, landingContact;
        [SerializeField] private AnimationClip walk;
        [SerializeField, Range(0f, 30f)] private float maximumWalkingFootYaw = 12f;
        [SerializeField, Min(.1f)] private float activationDuration = .24f;
        [SerializeField, Min(.1f)] private float chargeDuration = .60f;
        [SerializeField, Min(.1f)] private float dischargeDuration = .46f;
        [SerializeField, Min(.1f)] private float wakeDuration = 1.10f;
        [SerializeField, Min(.1f)] private float showcaseDuration = .70f;
        [SerializeField, Min(.1f)] private float descentDuration = .76f;
        [SerializeField, Min(.1f)] private float gatheringDuration = .88f;

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int Activity = Shader.PropertyToID("_Activity");
        private static readonly Color Violet = new(.72f, .34f, 1f);
        private static readonly Color WarmFill = new(.55f, .46f, .37f);

        private struct Joint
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
        }

        private MonsterRigBinder binder;
        private Transform creature;
        private Animator animator;
        private Transform leftFoot, rightFoot;
        private Quaternion leftSoleFrame, rightSoleFrame;
        private Joint spine, head, leftArm, rightArm, leftLeg, rightLeg;
        private Joint leftShin, rightShin;
        private Vector3 buttonRest, bedPosition, seatedPosition, standPosition, torsoOffset;
        private Quaternion bedRotation, seatedRotation, standRotation;
        private LineRenderer[] benchArcs;
        private Vector3[] benchTerminals, benchRest;
        private AudioSource chargingAudio;
        private MaterialPropertyBlock glow;
        private float time, travel, idle, lightLevel;
        private bool walkedOff;
        private bool escorting;
        private PlayableGraph walkGraph;

        private float DischargeAt => activationDuration + chargeDuration;
        private float WakeAt => DischargeAt + dischargeDuration;
        private float ShowcaseAt => WakeAt + wakeDuration;
        private float DepartureAt => ShowcaseAt + showcaseDuration;
        private bool CanWalk => leftLeg.Bone != null && rightLeg.Bone != null;
        private bool HasLeg => leftLeg.Bone != null || rightLeg.Bone != null;
        private Vector3 Torso => spine.Bone.TransformPoint(torsoOffset);
        internal float InventoryVisibility => 1f - Ease(time / (activationDuration + .12f));
        internal float CameraFocus => Ease((time - WakeAt) / wakeDuration);
        internal float CameraImpulse => time >= DischargeAt && time < WakeAt
            ? Mathf.Sin((time - DischargeAt) * 37f) * (1f - (time - DischargeAt) / dischargeDuration)
            : 0f;
        internal float ShowcaseVisibility => Ease((time - ShowcaseAt) / .16f) * Ease((DepartureAt - time) / .20f);
        internal bool Departing => walkedOff && travel >= descentDuration * .76f;
        internal Vector3? EscortPosition => walkedOff && creature != null ? creature.position : null;

        private void Awake()
        {
            buttonRest = cap.localPosition;
            glow = new MaterialPropertyBlock();
            chargingAudio = audioSource.gameObject.AddComponent<AudioSource>();
            chargingAudio.playOnAwake = false;
            chargingAudio.outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
            chargingAudio.clip = charged;
            benchArcs = new LineRenderer[benchCoils.Length];
            benchTerminals = new Vector3[benchCoils.Length];
            benchRest = new Vector3[benchCoils.Length];
            for (int i = 0; i < benchCoils.Length; i++)
            {
                var coil = benchCoils[i];
                Bounds bounds = coil.bounds;
                benchTerminals[i] = coil.transform.InverseTransformPoint(
                    new Vector3(bounds.center.x, bounds.max.y - bounds.size.y * .10f, bounds.center.z));
                benchRest[i] = coil.transform.localPosition;
                var bolt = new GameObject("Workbench discharge").AddComponent<LineRenderer>();
                bolt.transform.SetParent(transform, false);
                bolt.sharedMaterial = benchArcMaterial != null ? benchArcMaterial : arc.sharedMaterial;
                bolt.useWorldSpace = true;
                bolt.positionCount = 12;
                bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bolt.receiveShadows = false;
                bolt.startColor = new Color(.73f, .43f, 1f);
                bolt.endColor = new Color(1f, .91f, 1f);
                bolt.enabled = false;
                benchArcs[i] = bolt;
            }
            Present(0f);
            Energize(0f, 0f);
        }

        internal bool Pressed(Camera view)
        {
            var pointer = Pointer.current;
            return pointer != null && pointer.press.wasPressedThisFrame &&
                control.Raycast(view.ScreenPointToRay(pointer.position.ReadValue()), out _, 50f);
        }

        internal void Present(float blend)
        {
            lightLevel = blend;
            workLight.enabled = blend > .002f;
            workLight.intensity = 2.65f * blend;
        }

        internal void StartSequence(LaboratoryTable table)
        {
            DestroyWalk();
            if (creature != null)
                Destroy(creature.gameObject);
            table.PrepareRevival();
            BindCreature(table.Rig);
            bedPosition = creature.position;
            bedRotation = creature.rotation;
            Vector3 forward = Vector3.ProjectOnPlane(landing.position - bedPosition, Vector3.up).normalized;
            standRotation = Facing(forward);
            standPosition = bedPosition + Vector3.up * (HasLeg ? .17f : .07f) + forward * .12f;
            Vector3 hips = animator.GetBoneTransform(HumanBodyBones.Hips).position;
            Vector3 hipOffset = Quaternion.Inverse(bedRotation) * (hips - bedPosition);
            Vector3 standingHips = standPosition + standRotation * hipOffset;
            seatedRotation = Quaternion.Slerp(bedRotation, standRotation, HasLeg ? .76f : .66f);
            seatedPosition = Vector3.Lerp(hips, standingHips, .52f) + Vector3.up * .05f - seatedRotation * hipOffset;
            torsoOffset = spine.Bone.InverseTransformPoint(table.Target((int)AnatomicalSlot.Torso).position);
            time = travel = idle = 0f;
            walkedOff = false;
            escorting = false;
            Play(click, .84f, .82f);
        }

        private void BindCreature(MonsterRigBinder rig)
        {
            binder = rig;
            creature = rig.transform;
            animator = rig.GetComponent<Animator>();
            spine = new Joint(animator, HumanBodyBones.Chest);
            if (spine.Bone == null)
                spine = new Joint(animator, HumanBodyBones.Spine);
            head = new Joint(animator, HumanBodyBones.Head, Present(AnatomicalSlot.Head));
            leftArm = new Joint(animator, HumanBodyBones.LeftUpperArm, Present(AnatomicalSlot.LeftArm));
            rightArm = new Joint(animator, HumanBodyBones.RightUpperArm, Present(AnatomicalSlot.RightArm));
            leftLeg = new Joint(animator, HumanBodyBones.LeftUpperLeg, Present(AnatomicalSlot.LeftLeg));
            rightLeg = new Joint(animator, HumanBodyBones.RightUpperLeg, Present(AnatomicalSlot.RightLeg));
            leftShin = new Joint(animator, HumanBodyBones.LeftLowerLeg, leftLeg.Bone != null);
            rightShin = new Joint(animator, HumanBodyBones.RightLowerLeg, rightLeg.Bone != null);
            if (CanWalk)
            {
                leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                leftSoleFrame = FootYaw.SoleFrame(creature, leftFoot, animator.GetBoneTransform(HumanBodyBones.LeftToes));
                rightSoleFrame = FootYaw.SoleFrame(creature, rightFoot, animator.GetBoneTransform(HumanBodyBones.RightToes));
            }
        }

        private bool Present(AnatomicalSlot slot) => binder.GetRenderer(slot).enabled;

        internal void Tick(float dt)
        {
            if (walkedOff)
                return;
            float previous = time;
            time += dt;
            float charging = Ease((time - activationDuration) / chargeDuration);
            float shot = time >= DischargeAt ? Ease((WakeAt - time) / dischargeDuration) : 0f;
            float buildupPulse = .86f + .14f * Mathf.Sin(time * 33f);
            float power = time < DischargeAt ? charging * (.61f + .26f * buildupPulse) : shot;
            float display = ShowcaseVisibility;
            float press = Ease(time / .065f) * Ease((activationDuration + .12f - time) / .15f);
            cap.localPosition = buttonRest - cap.localRotation * Vector3.up * (.064f * press);

            if (previous < activationDuration && time >= activationDuration)
                chargingAudio.Play();
            if (time >= activationDuration && time < DischargeAt)
            {
                chargingAudio.pitch = Mathf.Lerp(.65f, 1.15f, charging);
                chargingAudio.volume = Mathf.Lerp(.16f, .56f, charging);
            }
            if (previous < DischargeAt && time >= DischargeAt)
            {
                chargingAudio.Stop();
                if (sparks != null)
                {
                    sparks.transform.position = Torso;
                    sparks.Play(true);
                }
                Play(charged, .96f, 1.18f);
            }
            if (previous < ShowcaseAt && time >= ShowcaseAt)
            {
                if (sparks != null)
                {
                    sparks.transform.position = Torso + creature.up * .18f;
                    sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    sparks.Play(true);
                }
                Play(success, .82f);
            }

            float tremor = Mathf.Sin(time * 57f) * shot;
            float wake = Mathf.Clamp01((time - WakeAt) / wakeDuration);
            float arms = Pulse(wake, .02f, .46f);
            float legs = Pulse(wake, .18f, .63f);
            float sit = Ease((wake - .24f) / .39f);
            float stand = Ease((wake - .67f) / .33f);
            float seated = sit * (1f - stand);
            float breath = Mathf.Sin(time * 5.4f) * Ease((wake - .25f) / .45f);
            float look = Ease((wake - .12f) / .44f);
            float pride = Pulse((time - ShowcaseAt) / showcaseDuration, .03f, .72f);
            creature.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(bedPosition, seatedPosition, sit), standPosition, stand),
                Quaternion.Slerp(Quaternion.Slerp(bedRotation, seatedRotation, sit), standRotation, stand));
            spine.Pose(tremor * 9f - arms * 6f + breath * 3f + seated * 11f - pride * 9f);
            head.Pose(tremor * 4f - look * 12f - pride * 9f, Mathf.Sin(time * 3f) * display * 9f);
            leftArm.Pose(tremor * 12f - arms * 36f + seated * 20f - pride * 12f, 0f, 13f * stand);
            rightArm.Pose(-tremor * 12f - Pulse(wake, .10f, .59f) * 24f + seated * 12f - pride * 10f, 0f, -13f * stand);
            leftLeg.Bend(creature, tremor * 4f - legs * 9f - seated * 56f);
            rightLeg.Bend(creature, -tremor * 4f - Pulse(wake, .27f, .72f) * 7f - seated * 48f);
            leftShin.Bend(creature, legs * 13f + seated * 67f);
            rightShin.Bend(creature, Pulse(wake, .27f, .72f) * 12f + seated * 60f);

            Energize(power, display);
            SetCreatureFill(WarmFill * (.74f + display * .24f) + Violet * (shot * .62f));
            DrawArc(arc, leftCoil.position, rightCoil.position, time < DischargeAt ? charging : shot * .42f, 0);
            for (int i = 0; i < benchArcs.Length; i++)
            {
                Vector3 terminal = benchCoils[i].transform.TransformPoint(benchTerminals[i]);
                bool chargingBolt = time < DischargeAt && charging > .24f;
                float filament = chargingBolt ? (.32f + .46f * Mathf.Abs(Mathf.Sin(time * 27f + i))) * charging : shot;
                Vector3 end = Torso;
                if (chargingBolt)
                    end = terminal + (Torso - terminal).normalized * (.15f + charging * .18f);
                else if (shot > .1f && Mathf.Sin(time * 18f + i) > .65f)
                {
                    // The first strike hits the chest. Later forks can reach an installed arm.
                    Joint arm = i == 0 ? leftArm : rightArm;
                    if (time - DischargeAt > .12f && arm.Bone != null)
                        end = Vector3.Lerp(arm.Bone.position, Torso, .2f);
                }
                DrawArc(benchArcs[i], terminal, end, filament, i + 1);
            }
            if (time < DepartureAt)
                return;
            creature.SetParent(transform, true);
            walkedOff = true;
        }

        internal void WalkOut(float dt)
        {
            if (!walkedOff || creature == null)
                return;
            float total = descentDuration + gatheringDuration;
            if (travel >= total)
                return;

            float previous = travel;
            travel = Mathf.Min(total, travel + dt);
            bool descending = travel < descentDuration;
            float blend = descending ? travel / descentDuration : (travel - descentDuration) / gatheringDuration;
            Vector3 start = descending ? standPosition : landing.position;
            Vector3 end = descending ? landing.position : gathering.position;
            float stride = Mathf.Sin(blend * Mathf.PI * (descending ? 1f : 5f));
            Vector3 position = Vector3.Lerp(start, end, descending ? Ease(blend) : blend);
            float jump = Mathf.InverseLerp(.16f, .88f, blend);
            if (descending)
                position.y = Mathf.Lerp(start.y, end.y, Ease(jump));
            float hop = descending ? .13f * Mathf.Sin(Mathf.PI * jump) :
                (!CanWalk && HasLeg ? .10f * Mathf.Abs(stride) : 0f);
            Vector3 heading = Vector3.ProjectOnPlane(end - start, Vector3.up);
            if (heading.sqrMagnitude > .001f)
            {
                Quaternion rotation = Facing(heading);
                if (!descending)
                    rotation = Quaternion.Slerp(rotation, Facing(gathering.forward), Ease((blend - .66f) / .34f));
                creature.rotation = Quaternion.RotateTowards(creature.rotation, rotation, dt * 330f);
            }
            if (descending)
            {
                leftArm.Pose(-21f * stride, 0f, 12f);
                rightArm.Pose(-14f * stride, 0f, -12f);
                leftLeg.Bend(creature, -25f * stride);
                rightLeg.Bend(creature, 13f * stride);
                leftShin.Bend(creature, 35f * stride);
                rightShin.Bend(creature, 24f * stride);
            }
            else if (!CanWalk)
            {
                leftArm.Pose(26f * stride);
                rightArm.Pose(-26f * stride);
                leftLeg.Pose(-13f * stride);
                rightLeg.Pose(13f * stride);
            }
            if (previous < descentDuration && !descending)
            {
                Play(landingContact != null ? landingContact : click, HasLeg ? .40f : .26f, .77f);
                PrepareWalk();
            }
            else if (!descending && walkGraph.IsValid())
            {
                // Playables evaluated the feet before this LateUpdate. Leave heel lift intact.
                float weight = Ease((travel - descentDuration) / .12f);
                FootYaw.Limit(creature, leftFoot, leftSoleFrame, maximumWalkingFootYaw, weight);
                FootYaw.Limit(creature, rightFoot, rightSoleFrame, maximumWalkingFootYaw, weight);
            }
            creature.position = position + Vector3.up * hop;
            if (travel >= total)
                Arrive();
        }

        internal void RecoverInterruptedRevival()
        {
            if (creature != null)
            {
                creature.SetParent(transform, true);
                Arrive();
            }
            ResetElectricalEffects();
        }

        internal void RestoreArrival(MonsterRigBinder template, RevivedMonster record, IReadOnlyList<BodyPartDefinition> definitions)
        {
            if (record == null || creature != null)
                return;
            var rig = Instantiate(template, gathering.position, gathering.rotation, transform);
            rig.transform.localScale = Vector3.one * 1.2f;
            for (int i = 0; i < record.parts.Length; i++)
                foreach (var definition in definitions)
                    if (definition.DefinitionId == record.parts[i])
                    {
                        rig.SetPart((AnatomicalSlot)i, definition);
                        break;
                    }
            rig.gameObject.SetActive(true);
            BindCreature(rig);
            Arrive();
        }

        private void Arrive()
        {
            DestroyWalk();
            creature.SetPositionAndRotation(gathering.position, Facing(gathering.forward));
            travel = descentDuration + gatheringDuration;
            idle = 0f;
            walkedOff = true;
            SetCreatureFill(WarmFill * .34f);
        }

        internal void UpdateEscort(PlayerMovement leader, bool travelling, float dt)
        {
            if (!walkedOff || creature == null || travel < descentDuration + gatheringDuration)
                return;
            Transform guide = leader.transform;
            Vector3 offset = guide.position - creature.position;
            offset.y = 0f;
            Vector3 goal = guide.position - guide.forward * 1.65f + guide.right * .58f;
            Vector3 path = Vector3.ProjectOnPlane(goal - creature.position, Vector3.up);
            if (travelling && offset.sqrMagnitude > (escorting ? 2.45f : 5.29f) && path.sqrMagnitude > .16f)
            {
                Vector3 motion = ClearEscortStep(path, Mathf.Min(path.magnitude, leader.RunSpeed * dt));
                if (motion.sqrMagnitude > .000001f)
                {
                    if (!escorting)
                        PrepareWalk();
                    escorting = true;
                    creature.rotation = Quaternion.RotateTowards(creature.rotation, Facing(motion), dt * 290f);
                    creature.position += motion;
                    if (walkGraph.IsValid())
                    {
                        FootYaw.Limit(creature, leftFoot, leftSoleFrame, maximumWalkingFootYaw, 1f);
                        FootYaw.Limit(creature, rightFoot, rightSoleFrame, maximumWalkingFootYaw, 1f);
                    }
                    else
                    {
                        idle += dt;
                        float effort = Mathf.Sin(idle * 11f);
                        spine.Pose(effort * 5f);
                        leftArm.Pose(effort * 24f);
                        rightArm.Pose(-effort * 24f);
                        leftLeg.Pose(-effort * 16f);
                        rightLeg.Pose(effort * 16f);
                    }
                    return;
                }
            }
            if (escorting)
            {
                DestroyWalk();
                escorting = false;
            }
            PoseIdle(dt);
        }

        private Vector3 ClearEscortStep(Vector3 delta, float distance)
        {
            Vector3 origin = creature.position + Vector3.up * .32f;
            Vector3 direction = delta.normalized;
            if (!Physics.SphereCast(origin, .24f, direction, out var obstruction, distance + .06f, ~0,
                    QueryTriggerInteraction.Ignore))
                return direction * distance;
            Vector3 wallNormal = Vector3.ProjectOnPlane(obstruction.normal, Vector3.up);
            Vector3 tangent = Vector3.ProjectOnPlane(direction, wallNormal).normalized;
            if (tangent.sqrMagnitude < .01f || Physics.SphereCast(origin, .24f, tangent, out _, distance + .025f, ~0,
                    QueryTriggerInteraction.Ignore))
                return Vector3.zero;
            return tangent * distance;
        }

        private void PoseIdle(float dt)
        {
            idle += dt;
            float breath = Mathf.Sin(idle * 4f);
            float search = Mathf.Sin(idle * 1.4f);
            spine.Pose(breath * 2.6f, search * 2.4f);
            head.Pose(-5f + breath * 3f, search * 11f);
            leftArm.Pose(breath * 3.5f, 0f, 11f);
            rightArm.Pose(-breath * 3.5f, 0f, -11f);
            leftLeg.Pose(0f);
            rightLeg.Pose(0f);
            leftShin.Pose(0f);
            rightShin.Pose(0f);
            if (idle < .65f)
                SetCreatureFill(WarmFill * (.34f + .5f * Ease(1f - idle / .65f)));
            else if (idle - dt < .65f)
                SetCreatureFill(WarmFill * .34f);
        }

        private Quaternion Facing(Vector3 direction) =>
            Quaternion.LookRotation(direction) * Quaternion.Euler(HasLeg ? 0f : 62f, 0f, 0f);

        private void PrepareWalk()
        {
            if (!CanWalk || walk == null)
                return;
            animator.enabled = true;
            walkGraph = PlayableGraph.Create("Revival walk");
            var output = AnimationPlayableOutput.Create(walkGraph, "Shared creature rig", animator);
            output.SetSourcePlayable(AnimationClipPlayable.Create(walkGraph, walk));
            walkGraph.Play();
        }

        private void DestroyWalk()
        {
            if (walkGraph.IsValid())
            {
                // Return un-driven joints (hands and feet) to the shared rig pose.
                walkGraph.Destroy();
                animator.Rebind();
            }
            if (animator != null)
                animator.enabled = false;
        }

        private void SetCreatureFill(Color fill)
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

        private void Energize(float power, float display)
        {
            foreach (var core in coilCores)
                core.SetLight(Violet, .22f + power * .15f, .23f + power * .63f);
            for (int i = 0; i < benchCoils.Length; i++)
            {
                var renderer = benchCoils[i];
                renderer.transform.localPosition = benchRest[i] + Vector3.up * (.012f * power * Mathf.Sin(time * 66f + i));
                renderer.GetPropertyBlock(glow, 0);
                glow.SetColor(Emission, new Color(.52f, .24f, .87f) * (.39f + power * 1.20f));
                renderer.SetPropertyBlock(glow, 0);
            }
            if (workLight.enabled)
                workLight.intensity = (2.65f + 2.5f * power + .85f * display) * lightLevel;
            if (capsule != null)
            {
                capsule.GetPropertyBlock(glow);
                glow.SetFloat(Activity, power);
                capsule.SetPropertyBlock(glow);
            }
        }

        private void DrawArc(LineRenderer line, Vector3 start, Vector3 end, float energy, int variant)
        {
            line.enabled = energy > .09f;
            if (!line.enabled)
                return;
            Vector3 side = Vector3.Cross((end - start).normalized, Vector3.up);
            float amplitude = Mathf.Min(.16f, (end - start).magnitude * .32f);
            float flicker = Mathf.Floor(time * 26f);
            for (int i = 0; i < line.positionCount; i++)
            {
                float t = (float)i / (line.positionCount - 1);
                float seed = i * 7.37f + flicker * 3.81f + variant * 19.7f;
                Vector3 jitter = (Vector3.up * Mathf.Sin(seed) + side * Mathf.Cos(seed * 1.37f)) *
                    (amplitude * Mathf.Sin(Mathf.PI * t));
                line.SetPosition(i, Vector3.Lerp(start, end, t) + jitter);
            }
            line.widthMultiplier = variant == 0 ? .013f + .018f * energy :
                benchArcMaterial != null ? .10f + .16f * energy : .022f + .039f * energy;
        }

        private void ResetElectricalEffects()
        {
            cap.localPosition = buttonRest;
            arc.enabled = false;
            foreach (var bolt in benchArcs)
                bolt.enabled = false;
            if (sparks != null)
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            audioSource.Stop();
            chargingAudio.Stop();
            Energize(0f, 0f);
        }

        private void Play(AudioClip clip, float volume, float pitch = 1f)
        {
            if (clip == null)
                return;
            audioSource.pitch = pitch;
            audioSource.PlayOneShot(clip, volume);
        }

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
        private static float Pulse(float t, float from, float to) =>
            Mathf.Sin(Mathf.PI * Mathf.InverseLerp(from, to, t));

        private void OnDisable()
        {
            DestroyWalk();
            if (glow != null && benchArcs != null)
                ResetElectricalEffects();
        }
    }
}
