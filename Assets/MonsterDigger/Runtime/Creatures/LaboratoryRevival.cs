using Brototo.Lighting;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MonsterDigger.Creatures
{
    public sealed class LaboratoryRevival : MonoBehaviour
    {
        [SerializeField] private Transform cap, leftCoil, rightCoil, landing, gathering;
        [SerializeField] private Collider control;
        [SerializeField] private Light workLight;
        [SerializeField, Min(0f)] private float benchIntensity = 1.45f;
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
        [SerializeField, Min(.1f)] private float showcaseDuration = 1.35f;
        [SerializeField, Min(.1f)] private float descentDuration = .76f;
        [SerializeField, Min(.1f)] private float gatheringDuration = .88f;

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int Activity = Shader.PropertyToID("_Activity");
        private static readonly Color Violet = new(.72f, .34f, 1f);
        private static readonly Color WarmFill = new(.55f, .46f, .37f);

        private Vector3 capScale;
        private Vector3 buttonRest, bedPosition, seatedPosition, standPosition, torsoOffset;
        private Quaternion bedRotation, seatedRotation, standRotation;
        private LineRenderer[] benchArcs;
        private Vector3[] benchTerminals, benchRest;
        private AudioSource chargingAudio;
        private MaterialPropertyBlock glow;
        private float time, travel, lightLevel;
        private CreatureLocomotion pose;
        private Transform creature => pose?.creature;
        internal Transform Gathering => gathering;
        private bool walkedOff;
        private float DischargeAt => activationDuration + chargeDuration;
        private float WakeAt => DischargeAt + dischargeDuration;
        private float ShowcaseAt => WakeAt + wakeDuration;
        private float DepartureAt => ShowcaseAt + showcaseDuration;
        private Vector3 Torso => pose.spine.Bone.TransformPoint(torsoOffset);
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
            capScale = cap.localScale;
            buttonRest = cap.localPosition + cap.localRotation * Vector3.up * .082f;
            cap.localPosition = buttonRest;
            capRenderer = cap.GetComponentInChildren<Renderer>();
            returnArc = Instantiate(arc, arc.transform.parent);
            returnArc.enabled = false;
            if (benchArcMaterial != null) returnArc.sharedMaterial = benchArcMaterial;
            returnArc.useWorldSpace = true;
            returnArc.positionCount = 22;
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

        private Renderer capRenderer;
        private LineRenderer returnArc;
        internal void Ready(bool active)
        {
            float punch = active ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time * 6)), 3) : 0;
            cap.localScale = capScale * (1 + .16f * punch);
            float pulse = active ? .76f + .44f * punch : 0;
            Energize(pulse, 0f);
            if (capRenderer == null) return;
            capRenderer.GetPropertyBlock(glow);
            glow.SetColor(Emission, new Color(2.4f, .22f, .06f) * pulse);
            capRenderer.SetPropertyBlock(glow);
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
            workLight.intensity = benchIntensity * blend;
        }

        internal void StartSequence(LaboratoryTable table)
        {
            pose?.DestroyWalk();
            if (creature != null)
                Destroy(creature.gameObject);
            table.PrepareRevival();
            pose = CreateActor(table.Rig);
            bedPosition = creature.position;
            bedRotation = creature.rotation;
            Vector3 forward = Vector3.ProjectOnPlane(landing.position - bedPosition, Vector3.up).normalized;
            standRotation = pose.Facing(forward);
            standPosition = bedPosition + Vector3.up * (pose.HasLeg ? .17f : .07f) + forward * .12f;
            Vector3 bedHips = pose.hips.position;
            Vector3 hipOffset = Quaternion.Inverse(bedRotation) * (bedHips - bedPosition);
            Vector3 standingHips = standPosition + standRotation * hipOffset;
            seatedRotation = Quaternion.Slerp(bedRotation, standRotation, pose.HasLeg ? .76f : .66f);
            seatedPosition = Vector3.Lerp(bedHips, standingHips, .52f) + Vector3.up * .05f - seatedRotation * hipOffset;
            torsoOffset = pose.spine.Bone.InverseTransformPoint(table.Target((int)AnatomicalSlot.Torso).position);
            time = travel = 0f;
            walkedOff = false;
            Play(click, .84f, .82f);
        }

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
            pose.spine.Pose(tremor * 9f - arms * 6f + breath * 3f + seated * 11f - pride * 9f);
            pose.head.Pose(tremor * 4f - look * 12f - pride * 9f, Mathf.Sin(time * 3f) * display * 9f);
            pose.leftArm.Pose(tremor * 12f - arms * 36f + seated * 20f - pride * 12f, 0f, 13f * stand);
            pose.rightArm.Pose(-tremor * 12f - Pulse(wake, .10f, .59f) * 24f + seated * 12f - pride * 10f, 0f, -13f * stand);
            pose.leftLeg.Bend(creature, tremor * 4f - legs * 9f - seated * 56f);
            pose.rightLeg.Bend(creature, -tremor * 4f - Pulse(wake, .27f, .72f) * 7f - seated * 48f);
            pose.leftShin.Bend(creature, legs * 13f + seated * 67f);
            pose.rightShin.Bend(creature, Pulse(wake, .27f, .72f) * 12f + seated * 60f);

            Energize(power, display);
            pose.SetFill(WarmFill * (.74f + display * .24f) + Violet * (shot * .62f));
            float current = time < DischargeAt ? charging : shot;
            DrawArc(arc, leftCoil.position, rightCoil.position, current * 1.65f, 0);
            if (benchCoils.Length >= 2)
            {
                var a = benchCoils[0].transform.TransformPoint(benchTerminals[0]);
                var b = benchCoils[1].transform.TransformPoint(benchTerminals[1]);
                bool reverse = Mathf.FloorToInt(time * 9f) % 2 == 0;
                DrawArc(returnArc, reverse ? a : b, reverse ? b : a, current, 8);
            }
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
                    CreatureLocomotion.Joint arm = i == 0 ? pose.leftArm : pose.rightArm;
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
            bool crawling = !descending && !pose.CanWalk && pose.motionStyle.Crawl != null;
            float hop = descending ? .13f * Mathf.Sin(Mathf.PI * jump) :
                (!pose.CanWalk && pose.HasLeg && !crawling ? .10f * Mathf.Abs(stride) : 0f);
            Vector3 heading = Vector3.ProjectOnPlane(end - start, Vector3.up);
            if (heading.sqrMagnitude > .001f)
            {
                Quaternion rotation = crawling ? Quaternion.LookRotation(heading) : pose.Facing(heading);
                if (!descending)
                {
                    Quaternion exitFacing = crawling ? gathering.rotation : pose.Facing(gathering.forward);
                    rotation = Quaternion.Slerp(rotation, exitFacing, Ease((blend - .66f) / .34f));
                }
                creature.rotation = Quaternion.RotateTowards(creature.rotation, rotation, dt * 330f);
            }
            if (descending)
            {
                pose.leftArm.Pose(-21f * stride, 0f, 12f);
                pose.rightArm.Pose(-14f * stride, 0f, -12f);
                pose.leftLeg.Bend(creature, -25f * stride);
                pose.rightLeg.Bend(creature, 13f * stride);
                pose.leftShin.Bend(creature, 35f * stride);
                pose.rightShin.Bend(creature, 24f * stride);
            }
            if (previous < descentDuration && !descending)
                Play(landingContact != null ? landingContact : click, pose.HasLeg ? .40f : .26f, .77f);
            creature.position = position + Vector3.up * hop;
            if (!descending)
            {
                AnimationClip clip = pose.CanWalk ? walk : pose.motionStyle.Crawl;
                if (clip != null)
                {
                    pose.PlayMotion(clip, pose.motionStyle.Pace, dt);
                    if (clip == walk)
                        pose.LimitWalkYaw(Ease((travel - descentDuration) / .12f));
                    else
                        pose.GroundCrawl(includeFeet: false);
                }
                else
                    pose.PoseMissingLegStride(stride);
            }
            if (travel >= total)
                Arrive(celebrate: true);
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

        internal CreatureLocomotion TakeArrival()
        {
            if (pose == null || !walkedOff || travel < descentDuration + gatheringDuration)
                return null;
            CreatureLocomotion arrival = pose;
            pose = null;
            return arrival;
        }

        internal CreatureLocomotion CreateActor(MonsterRigBinder rig) => new(rig, walk, maximumWalkingFootYaw);

        private void Arrive(bool celebrate = false)
        {
            pose.BeginEscort(celebrate);
            creature.SetPositionAndRotation(gathering.position, pose.Facing(gathering.forward));
            travel = descentDuration + gatheringDuration;
            walkedOff = true;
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
                glow.SetColor(Emission, new Color(.52f, .24f, .87f) * (.39f + power * 2.45f));
                renderer.SetPropertyBlock(glow, 0);
            }
            if (workLight.enabled)
                workLight.intensity = (benchIntensity + 2.5f * power + .85f * display) * lightLevel;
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
            float amplitude = Mathf.Min(variant == 8 ? .19f : .19f, (end - start).magnitude * .32f);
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
            returnArc.enabled = false;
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
            pose?.DestroyWalk();
            if (glow != null && benchArcs != null)
                ResetElectricalEffects();
        }
    }
}
