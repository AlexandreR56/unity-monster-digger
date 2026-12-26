using UnityEngine;

namespace MonsterDigger.Exploration
{
    [RequireComponent(typeof(Animator))]
    public sealed class GravediggerToolPose : MonoBehaviour
    {
        internal const int StrokeCount = 3;
        internal const float ImpactPhase = .32f;
        internal const float ThrowPhase = .72f;
        private const float ScoopPhase = .53f;
        private const float TakeGripPhase = .17f;

        [SerializeField] private Transform player;
        [SerializeField] private Transform detector;
        [SerializeField] private Transform shovel;
        [SerializeField] private Transform coil;
        [SerializeField] private Vector3 rightWristOnShovel = new Vector3(.079f, -.210f, -2.392f);
        [SerializeField] private Vector3 leftWristOnShovel = new Vector3(-.20f, -.21f, -1.10f);

        // The imported shovel runs along local Z, from the D handle to the blade.
        private static readonly Vector3 BladeTip = new Vector3(0f, -.29f, 2.23f);
        private static readonly Vector3 SoilOnBlade = new Vector3(0f, -.22f, 1.55f);

        private Animator animator;
        private Transform spine;
        private Pose authoredRightWristPose;
        private float digging;
        private bool holdingShovel;
        private const float SwingContact = .26f, SwingDuration = .58f;
        private float swingStart = float.NegativeInfinity;
        private Transform swingTarget;
        private float swingYaw;
        private Vector3 target;
        private Renderer detectorRenderer, shovelRenderer;
        private MaterialPropertyBlock emission;
        private float flash;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        internal Vector3 ScanOrigin => coil != null ? coil.position : player.position;
        internal bool Swinging => Time.time - swingStart < SwingDuration;
        internal bool WindingUp => Time.time - swingStart < SwingContact;

        internal void Swing(Transform enemy)
        {
            swingTarget = enemy;
            swingYaw = 0f;
            swingStart = Time.time;
        }

        public void Configure(Transform root, Transform radar, Transform spade, Transform coilPoint)
        {
            player = root;
            detector = radar;
            shovel = spade;
            coil = coilPoint;
        }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            authoredRightWristPose = new Pose(player.InverseTransformPoint(shovel.TransformPoint(rightWristOnShovel)),
                Quaternion.Inverse(player.rotation) * shovel.rotation);
            // The scene can show the shovel in Edit Mode for pose authoring.
            ShowTools(false);
            detectorRenderer = detector.GetComponentInChildren<Renderer>();
            emission = new MaterialPropertyBlock();
        }

        internal void RadarFlash(float proximity) => flash = Mathf.Lerp(.8f, 2.3f, proximity);

        internal void QuietRadar() => flash = 0f;

        internal void Search()
        {
            swingTarget = null;
            swingStart = float.NegativeInfinity;
            holdingShovel = false;
            digging = 0f;
        }

        internal void Dig(Vector3 spot, float progress)
        {
            target = spot;
            holdingShovel = true;
            digging = progress;
        }

        private void OnAnimatorIK(int layer)
        {
            if (player == null || animator == null || layer != 0)
                return;

            ShowTools(holdingShovel || Swinging);
            if (Swinging)
                PoseSwing(Time.time - swingStart);
            else if (holdingShovel)
                PoseShovel();
            else
                PoseDetector();
        }

        private void PoseDetector()
        {
            animator.SetLookAtWeight(0f);
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 5f);
            if (detectorRenderer != null)
            {
                emission ??= new MaterialPropertyBlock();
                detectorRenderer.GetPropertyBlock(emission);
                emission.SetColor(EmissionColor, new Color(.37f, .9f + flash, .26f));
                detectorRenderer.SetPropertyBlock(emission);
            }
            // Keep the authored detector pose. Bring the shoulders forward to reach its handles.
            animator.bodyPosition += player.forward * .065f;
            if (spine != null)
            {
                Quaternion leaning = Quaternion.AngleAxis(24f, player.right) * spine.rotation;
                animator.SetBoneLocalRotation(HumanBodyBones.Spine, Quaternion.Inverse(spine.parent.rotation) * leaning);
            }

            Vector3 forward = player.forward;
            float side = Vector3.Dot(detector.right, player.right) >= 0f ? 1f : -1f;
            Vector3 wristFromGrip = -forward * .09f + player.up * .012f;
            Vector3 rightGrip = detector.TransformPoint(Vector3.right * (.145f * side));
            Vector3 leftGrip = detector.TransformPoint(Vector3.left * (.145f * side));
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, .65f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, .65f);
            animator.SetIKHintPosition(AvatarIKHint.RightElbow, player.TransformPoint(new Vector3(.23f, .46f, .17f)));
            animator.SetIKHintPosition(AvatarIKHint.LeftElbow, player.TransformPoint(new Vector3(-.22f, .46f, .17f)));
            SetGrip(AvatarIKGoal.RightHand, rightGrip + wristFromGrip, detector.rotation, 1f);
            SetGrip(AvatarIKGoal.LeftHand, leftGrip + wristFromGrip, detector.rotation, 1f);
        }

        private void PoseShovel()
        {
            float strokes = digging * StrokeCount;
            float phase = strokes - Mathf.Min(Mathf.FloorToInt(strokes), StrokeCount - 1);
            float gripWeight = Ease(0f, TakeGripPhase, strokes);
            float press = Ease(TakeGripPhase, ImpactPhase, phase) * (1f - Ease(ImpactPhase, ScoopPhase, phase));
            Pose pose = GetRightWristPose(phase, strokes < 1f);
            animator.bodyPosition += (player.forward * (.045f + .018f * press) -
                player.up * (.042f * press)) * gripWeight;
            GripShovel(pose, gripWeight, 18f + 12f * press, 30f, target + Vector3.up * .11f);
        }

        private void PoseSwing(float elapsed)
        {
            // Sweep across the target at waist height while locomotion drives the legs.
            if (swingTarget != null)
            {
                Vector3 aim = Vector3.ProjectOnPlane(swingTarget.position - player.position, player.up);
                swingYaw = Mathf.Clamp(Vector3.SignedAngle(player.forward, aim, player.up), -60f, 60f);
                if (elapsed >= SwingContact) swingTarget = null;
            }
            float grip = Ease(0f, .1f, elapsed) * (1f - Ease(.42f, SwingDuration, elapsed));
            float sweep = Ease(.1f, .42f, elapsed);
            float extension = Mathf.Sin(Mathf.PI * sweep);
            float yaw = swingYaw + Mathf.Lerp(74f, -74f, sweep);
            Quaternion heading = player.rotation * Quaternion.Euler(0f, yaw, 0f);
            Vector3 wrist = player.position + heading * new Vector3(.075f, .69f, .18f + .19f * extension);
            var pose = new Pose(wrist, heading * Quaternion.Euler(-16f + 20f * extension, 0f, 85f));
            GripShovel(pose, grip, 9f + 8f * extension, Mathf.Clamp(yaw, -45f, 45f), ShovelPoint(pose, BladeTip));
        }

        private void GripShovel(Pose pose, float gripWeight, float leanAngle, float turnAngle, Vector3 focus)
        {
            shovel.SetPositionAndRotation(ShovelPoint(pose, Vector3.zero), pose.rotation);

            if (spine != null)
            {
                Quaternion lean = Quaternion.AngleAxis(leanAngle * gripWeight, player.right);
                Quaternion turn = Quaternion.AngleAxis(turnAngle * gripWeight, player.up);
                animator.SetBoneLocalRotation(HumanBodyBones.Spine,
                    Quaternion.Inverse(spine.parent.rotation) * lean * turn * spine.rotation);
            }

            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, .75f * gripWeight);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, .75f * gripWeight);
            animator.SetIKHintPosition(AvatarIKHint.RightElbow, player.TransformPoint(new Vector3(.25f, .47f, -.03f)));
            animator.SetIKHintPosition(AvatarIKHint.LeftElbow, player.TransformPoint(new Vector3(-.22f, .47f, .17f)));
            SetGrip(AvatarIKGoal.RightHand, pose.position, pose.rotation, holdingShovel ? 1f : gripWeight);
            SetGrip(AvatarIKGoal.LeftHand, shovel.TransformPoint(leftWristOnShovel), pose.rotation, gripWeight);
            animator.SetLookAtWeight(.55f * gripWeight, .1f, .72f, .3f, .58f);
            animator.SetLookAtPosition(focus);
        }

        internal Vector3 ShovelImpactPoint() => ShovelPoint(GetRightWristPose(ImpactPhase, false), BladeTip);

        internal Vector3 ShovelThrowPoint() => ShovelPoint(GetRightWristPose(ThrowPhase, false), SoilOnBlade);

        private Pose GetRightWristPose(float phase, bool firstStroke)
        {
            Vector3 forward = player.forward;
            float distance = Vector3.Dot(target - player.position, forward);
            Vector3 soil = target;
            if (distance < .34f)
                soil += forward * (.34f - distance);
            soil.y -= .025f;
            Vector3 wrist = player.TransformPoint(new Vector3(.095f, .62f, .095f));
            Quaternion plantedRotation = Quaternion.LookRotation(soil - wrist, player.up);
            Vector3 plantedWrist = soil - plantedRotation * ScaleShovelPoint(BladeTip - rightWristOnShovel);

            Pose planted = new Pose(plantedWrist, plantedRotation);
            Pose ready = new Pose(plantedWrist + player.up * .045f - forward * .065f,
                plantedRotation * Quaternion.Euler(-16f, 0f, 0f));
            Pose scooped = new Pose(plantedWrist + player.up * .06f - forward * .065f,
                plantedRotation * Quaternion.Euler(-26f, 0f, 0f));
            Pose thrown = new Pose(plantedWrist - player.up * .025f - forward * .13f - player.right * .065f,
                plantedRotation * Quaternion.Euler(-59f, 0f, 0f));

            if (phase < TakeGripPhase)
            {
                if (!firstStroke)
                    return ready;
                Pose authored = new Pose(player.TransformPoint(authoredRightWristPose.position),
                    player.rotation * authoredRightWristPose.rotation);
                return Blend(authored, ready, Ease(0f, TakeGripPhase, phase));
            }
            if (phase < ImpactPhase)
                return Blend(ready, planted, Ease(TakeGripPhase, ImpactPhase, phase));
            if (phase < ScoopPhase)
                return Blend(planted, scooped, Ease(ImpactPhase, ScoopPhase, phase));
            if (phase < ThrowPhase)
                return Blend(scooped, thrown, Ease(ScoopPhase, ThrowPhase, phase));
            return Blend(thrown, ready, Ease(ThrowPhase, 1f, phase));
        }

        private Vector3 ShovelPoint(Pose wrist, Vector3 point) =>
            wrist.position + wrist.rotation * ScaleShovelPoint(point - rightWristOnShovel);

        private Vector3 ScaleShovelPoint(Vector3 point) => Vector3.Scale(point, shovel.lossyScale);

        private static Pose Blend(Pose from, Pose to, float amount) => new Pose(
            Vector3.Lerp(from.position, to.position, amount), Quaternion.Slerp(from.rotation, to.rotation, amount));

        private static float Ease(float start, float end, float time) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

        private void SetGrip(AvatarIKGoal hand, Vector3 point, Quaternion rotation, float weight)
        {
            float sign = hand == AvatarIKGoal.RightHand ? 1f : -1f;
            animator.SetIKPositionWeight(hand, weight);
            animator.SetIKRotationWeight(hand, .38f * weight);
            animator.SetIKPosition(hand, point);
            animator.SetIKRotation(hand, rotation * Quaternion.Euler(0f, 0f, sign * 82f));
        }

        internal void ApplyMaterials(Material detectorMaterial, Material shovelMaterial)
        {
            if (detectorMaterial != null)
                detectorRenderer.sharedMaterial = detectorMaterial;
            if (shovelMaterial != null)
            {
                shovelRenderer ??= shovel.GetComponentInChildren<Renderer>(true);
                shovelRenderer.sharedMaterial = shovelMaterial;
            }
        }

        private void OnDisable()
        {
            Search();
            ShowTools(false);
        }

        private void ShowTools(bool showShovel)
        {
            if (detector != null)
                detector.gameObject.SetActive(!showShovel);
            if (shovel != null)
                shovel.gameObject.SetActive(showShovel);
        }
    }
}
