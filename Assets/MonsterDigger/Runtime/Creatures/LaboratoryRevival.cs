using System.Collections.Generic;
using Brototo.Lighting;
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
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip click, charged, success;
        [SerializeField] private AnimationClip walk;

        private Transform creature, spine, head, leftArm, rightArm;
        private Quaternion spineRest, headRest, leftRest, rightRest, bedRotation, standRotation;
        private Vector3 buttonRest, bedPosition, standPosition;
        private Animator animator;
        private float time, travel, lightLevel;
        private MaterialPropertyBlock benchGlow;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private bool walkedOff, completeBody, headPresent, anyLeg;
        private PlayableGraph walkGraph;
        private int electrodes = -1;

        internal float InventoryVisibility => 1f - Mathf.SmoothStep(0f, 1f, time / .37f);
        internal float CameraFocus => Mathf.SmoothStep(0f, 1f, time / .7f) * (1f - Mathf.SmoothStep(0f, 1f, (time - 2.25f) / .6f));
        internal bool Departing => walkedOff;

        private void Awake()
        {
            buttonRest = cap.localPosition;
            Present(0f);
            Energize(0f);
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
            workLight.intensity = 3.2f * blend;
        }

        internal void StartSequence(LaboratoryTable table)
        {
            DestroyWalk();
            if (creature != null)
                Destroy(creature.gameObject);
            table.PrepareRevival();
            creature = table.Rig.transform;
            animator = creature.GetComponent<Animator>();
            bedPosition = creature.position;
            bedRotation = creature.rotation;
            Vector3 forward = Vector3.ProjectOnPlane(landing.position - bedPosition, Vector3.up).normalized;
            standRotation = Quaternion.LookRotation(forward);
            standPosition = bedPosition + Vector3.up * .23f + forward * .19f;
            spine = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            spineRest = spine.localRotation;
            headRest = head.localRotation;
            leftRest = leftArm.localRotation;
            rightRest = rightArm.localRotation;
            headPresent = table.Rig.GetRenderer(AnatomicalSlot.Head).enabled;
            bool left = table.Rig.GetRenderer(AnatomicalSlot.LeftLeg).enabled;
            bool right = table.Rig.GetRenderer(AnatomicalSlot.RightLeg).enabled;
            anyLeg = left || right;
            completeBody = left && right;
            time = travel = 0f;
            electrodes = 0;
            walkedOff = false;
            audioSource.PlayOneShot(click, .78f);
        }

        internal void Tick(float dt)
        {
            time += dt;
            cap.localPosition = buttonRest - cap.localRotation * Vector3.up *
                (.041f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(time / .24f)));
            float load = Mathf.SmoothStep(0f, 1f, time / 1.04f);
            float shot = Mathf.Clamp01(1 - Mathf.Abs(time - 1.12f) / .17f);
            float power = Mathf.Max(load * (1f - Mathf.SmoothStep(0f, 1f, (time - 1.14f) / .38f)), shot);
            Energize(power);
            if (time >= 1.05f && electrodes == 0)
            {
                electrodes = 1;
                if (sparks != null)
                {
                    sparks.transform.position = (leftCoil.position + rightCoil.position) * .5f;
                    sparks.Play(true);
                }
                audioSource.PlayOneShot(charged, .92f);
            }
            float arcing = time < 1.34f && time > .33f ? power : 0f;
            DrawArc(arcing);
            float wake = Mathf.SmoothStep(0f, 1f, (time - 1.18f) / 1.42f);
            float twitch = Mathf.Sin(time * 49f) * (shot * 6f + load * (1f - wake) * .8f);
            spine.localRotation = spineRest * Quaternion.Euler(twitch + Mathf.Sin(time * 6f) * wake * 3f, 0f, 0f);
            head.localRotation = headRest * Quaternion.Euler(headPresent ? -18f * wake + twitch : 8f * Mathf.Sin(time * 5f), 0f, 0f);
            leftArm.localRotation = leftRest * Quaternion.Euler(twitch, 0f, 16f * wake);
            rightArm.localRotation = rightRest * Quaternion.Euler(-twitch, 0f, -16f * wake);
            float rise = Mathf.SmoothStep(0f, 1f, (time - 1.71f) / .94f);
            Quaternion end = anyLeg ? standRotation : standRotation * Quaternion.Euler(62f, 0f, 0f);
            creature.SetPositionAndRotation(Vector3.Lerp(bedPosition, standPosition, rise), Quaternion.Slerp(bedRotation, end, rise));
            if (rise < 1f)
                return;
            audioSource.PlayOneShot(success, .75f);
            creature.SetParent(transform, true);
            walkedOff = true;
            PrepareWalk();
        }

        internal void WalkOut(float dt)
        {
            if (!walkedOff || travel >= 1f)
                return;
            travel = Mathf.Min(1f, travel + dt * (completeBody ? .70f : .55f));
            bool descending = travel < .44f;
            float blend = descending ? Mathf.InverseLerp(0, .44f, travel) : Mathf.InverseLerp(.44f, 1f, travel);
            Vector3 start = descending ? standPosition : landing.position;
            Vector3 end = descending ? landing.position : gathering.position;
            Vector3 position = Vector3.Lerp(start, end, blend);
            float hop = descending ? .14f * Mathf.Sin(blend * Mathf.PI) :
                !completeBody && anyLeg ? .12f * Mathf.Abs(Mathf.Sin(blend * Mathf.PI * 3f)) : 0f;
            Vector3 heading = Vector3.ProjectOnPlane(end - start, Vector3.up);
            if (heading.sqrMagnitude > .001f)
                creature.rotation = Quaternion.RotateTowards(creature.rotation,
                    Quaternion.LookRotation(heading) * Quaternion.Euler(anyLeg ? 0f : 62f, 0f, 0f), dt * 330f);
            if (!anyLeg)
            {
                leftArm.localRotation = leftRest * Quaternion.Euler(26f * Mathf.Sin(travel * 32f), 0f, 0f);
                rightArm.localRotation = rightRest * Quaternion.Euler(-26f * Mathf.Sin(travel * 32f), 0f, 0f);
            }
            creature.position = position + Vector3.up * hop;
            if (travel >= 1f)
                DestroyWalk();
        }

        internal void RecoverInterruptedRevival()
        {
            if (creature != null)
            {
                creature.SetParent(transform, true);
                creature.SetPositionAndRotation(gathering.position, gathering.rotation);
            }
            travel = 1f;
            DestroyWalk();
            cap.localPosition = buttonRest;
            arc.enabled = false;
            if (sparks != null)
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Energize(0f);
        }

        internal void RestoreArrival(MonsterRigBinder template, RevivedMonster record, IReadOnlyList<BodyPartDefinition> definitions)
        {
            if (record == null || creature != null)
                return;
            var binder = Instantiate(template, gathering.position, gathering.rotation, transform);
            binder.transform.localScale = Vector3.one * 1.2f;
            for (int i = 0; i < record.parts.Length; i++)
                foreach (var definition in definitions)
                    if (definition.DefinitionId == record.parts[i])
                    {
                        binder.SetPart((AnatomicalSlot)i, definition);
                        break;
                    }
            binder.gameObject.SetActive(true);
            creature = binder.transform;
            travel = 1f;
        }

        private void PrepareWalk()
        {
            if (!completeBody || walk == null)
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
                walkGraph.Destroy();
            if (animator != null)
                animator.enabled = false;
        }

        private void Energize(float power)
        {
            foreach (var core in coilCores)
                core.SetLight(new Color(.80f, .37f, 1f), .22f + power * .15f, .23f + power * .63f);
            benchGlow ??= new MaterialPropertyBlock();
            foreach (var renderer in benchCoils)
            {
                renderer.GetPropertyBlock(benchGlow, 0);
                benchGlow.SetColor(Emission, new Color(.52f, .17f, .85f) * (.64f + power * 1.45f));
                renderer.SetPropertyBlock(benchGlow, 0);
            }
            if (workLight.enabled)
                workLight.intensity = 3.2f * lightLevel + 1.5f * power;
        }

        private void DrawArc(float energy)
        {
            arc.enabled = energy > .09f;
            if (!arc.enabled)
                return;
            Vector3 start = leftCoil.position, end = rightCoil.position;
            for (int i = 0; i < arc.positionCount; i++)
            {
                float t = (float)i / (arc.positionCount - 1);
                Vector3 jitter = Vector3.up * (Mathf.Sin(i * 5.4f + time * 68f) * .064f * Mathf.Sin(Mathf.PI * t));
                arc.SetPosition(i, Vector3.Lerp(start, end, t) + jitter);
            }
            arc.widthMultiplier = .012f + .018f * energy;
        }

        private void OnDisable()
        {
            DestroyWalk();
            if (cap != null) cap.localPosition = buttonRest;
            if (arc != null) arc.enabled = false;
        }
    }
}
