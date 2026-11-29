using UnityEngine;

namespace MonsterDigger.Exploration
{
    [RequireComponent(typeof(Animator))]
    public sealed class GravediggerToolPose : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Transform detector;
        [SerializeField] private Transform shovel;
        [SerializeField] private Transform coil;

        private Animator animator;
        private Transform spine;
        private float digging;
        private bool holdingShovel;
        private Vector3 target;
        private Renderer detectorRenderer;
        private MaterialPropertyBlock emission;
        private float flash;
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        internal Vector3 ScanOrigin => coil != null ? coil.position : player.position;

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
            detectorRenderer = detector.GetComponentInChildren<Renderer>();
            emission = new MaterialPropertyBlock();
        }

        internal void RadarFlash(float proximity) => flash = Mathf.Lerp(.8f, 2.3f, proximity);

        internal void Search()
        {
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

            detector.gameObject.SetActive(!holdingShovel);
            shovel.gameObject.SetActive(holdingShovel);
            if (holdingShovel)
                PoseShovel();
            else
                PoseDetector();
        }

        private void PoseDetector()
        {
            animator.SetLookAtWeight(0f);
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 5f);
            detectorRenderer.GetPropertyBlock(emission);
            emission.SetColor(EmissionColor, new Color(.37f, .9f + flash, .26f));
            detectorRenderer.SetPropertyBlock(emission);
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
            Vector3 direction = target - player.position;
            direction.y = 0f;
            float reach = Mathf.Min(direction.magnitude, .76f);
            direction = direction.sqrMagnitude < .002f ? player.forward : direction.normalized;
            Quaternion facing = Quaternion.LookRotation(direction);
            float phase = Mathf.Repeat(digging * 2f, 1f);
            float lift = phase < .55f ? Mathf.SmoothStep(0f, 1f, phase / .55f)
                : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, .78f, phase));
            float thrust = 1f - lift;
            animator.bodyPosition += Vector3.up * (-.045f * thrust) + direction * (.025f * thrust);
            Vector3 grip = player.position + direction * Mathf.Lerp(.24f, Mathf.Max(.27f, reach - .29f), thrust)
                + Vector3.up * Mathf.Lerp(.43f, .78f, lift) + player.right * (.055f + .06f * lift);
            Quaternion toolRotation = facing * Quaternion.Euler(Mathf.Lerp(-34f, 37f, lift), 0f, -12f * lift);
            shovel.SetPositionAndRotation(grip, toolRotation);
            animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
            animator.SetIKHintPositionWeight(AvatarIKHint.LeftElbow, 0f);
            SetGrip(AvatarIKGoal.RightHand, grip, toolRotation, 1f);
            SetGrip(AvatarIKGoal.LeftHand, shovel.TransformPoint(new Vector3(0f, -.17f, 0f)), toolRotation, .94f);
            animator.SetLookAtWeight(.55f, .1f, .72f, .3f, .58f);
            animator.SetLookAtPosition(target + Vector3.up * .11f);
        }

        private void SetGrip(AvatarIKGoal hand, Vector3 point, Quaternion rotation, float weight)
        {
            float sign = hand == AvatarIKGoal.RightHand ? 1f : -1f;
            animator.SetIKPositionWeight(hand, weight);
            animator.SetIKRotationWeight(hand, .38f);
            animator.SetIKPosition(hand, point);
            animator.SetIKRotation(hand, rotation * Quaternion.Euler(0f, 0f, sign * 82f));
        }

        private void OnDisable()
        {
            if (detector != null)
                detector.gameObject.SetActive(true);
            if (shovel != null)
                shovel.gameObject.SetActive(false);
        }
    }
}
