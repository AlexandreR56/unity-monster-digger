using Brototo.Gameplay;
using Brototo.Lighting;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.Exploration
{
    public sealed class ExplorationEffects : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer impactPuff;
        private SpriteRenderer emergencePuff;
        [SerializeField] private FakeLightSource rewardHalo;
        private float impactAge;
        private float emergencePuffAge;
        private float rewardAge, rewardDuration;
        private Color rewardColor;
        private ExcavationSite backdropReward;
        private float burstAt;
        private int burstCount;
        private RectTransform rewardBackdrop;
        private float backdropExitAge, backdropDepth, backdropCenterY;
        private const float BackdropSlideOut = .18f;
        private const float BackdropViewportHeight = .34f;
        internal enum Reaction { Surprise, Focus, Effort, Delight, Frustration }

        [SerializeField] private LineRenderer wave;
        [SerializeField] private LineRenderer halo;
        [SerializeField] private DetectorLightController detectorLight;
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private ParticleSystem sparks;
        [SerializeField] private SpriteRenderer expression;
        [SerializeField] private Sprite[] faces;
        [SerializeField] private Transform head;
        [SerializeField] private Camera view;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pulseSound, strikeSound, discoverySound, pickupSound, depositSound, bagFullSound;

        private Reaction face;
        private float faceElapsed;
        private float faceDuration;
        private float baseFov;
        private float fovOffset;
        private float appliedFov;
        private float kick;
        private bool focus;
        private Color puffTint;
        private static readonly Color EmergenceTint = new(.83f, .64f, .49f, .78f);
        [SerializeField] private bool shovelHaptics = true;
        internal Camera View => view;

        public void Configure(LineRenderer ring, LineRenderer glow, ParticleSystem earth, ParticleSystem shards,
            SpriteRenderer billboard, Sprite[] portraits, Transform headBone, Camera camera, AudioSource audio,
            AudioClip[] sounds)
        {
            wave = ring;
            halo = glow;
            dust = earth;
            sparks = shards;
            expression = billboard;
            faces = portraits;
            head = headBone;
            view = camera;
            audioSource = audio;
            pulseSound = sounds[0];
            strikeSound = sounds[1];
            discoverySound = sounds[2];
            pickupSound = sounds[3];
            depositSound = sounds[4];
        }

        private void Start() => GameAudioMix.ApplySavedLevels();

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            UpdateCamera(dt);
            UpdateRewardBackdrop(dt);
            if (rewardHalo != null && rewardAge < rewardDuration)
            {
                rewardAge = Mathf.Min(rewardDuration, rewardAge + dt);
                float glow = Mathf.SmoothStep(0f, 1f, rewardAge / .17f) *
                    Mathf.SmoothStep(0f, 1f, (rewardDuration - rewardAge) / .22f);
                rewardHalo.SetLight(rewardColor, .37f + glow * .20f, glow * .67f);
            }
            UpdatePuff(impactPuff, ref impactAge, dt, .26f, .33f, .95f, puffTint);
            UpdatePuff(emergencePuff, ref emergencePuffAge, dt, .64f, .72f, 1.66f, EmergenceTint);
            if (dt <= 0f)
                DismissReaction();
            if (faceElapsed >= faceDuration)
                return;
            faceElapsed += dt;
            float t = Mathf.Clamp01(faceElapsed / faceDuration);
            float appear = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .19f, t));
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.70f, 1f, t));
            float jitter = face == Reaction.Frustration ? Mathf.Sin(faceElapsed * 52f) * .028f * fade : 0f;
            Transform bubble = expression.transform;
            bubble.position = head.position + Vector3.up * .38f +
                view.transform.up * (.76f + .14f * t) + view.transform.right * jitter;
            bubble.rotation = view.transform.rotation;
            bubble.localScale = Vector3.one * (2.5f * (.66f + .34f * appear + .13f * Mathf.Sin(Mathf.PI * appear)));
            expression.color = new Color(1f, 1f, 1f, .8f * appear * fade);
            expression.enabled = t < 1f;
        }

        public bool TryGetBaseFieldOfView(Camera camera, out float fieldOfView)
        {
            fieldOfView = 0f;
            if (view == null || camera != view)
                return false;

            fieldOfView = CameraFovIsAdjusted ? baseFov : view.fieldOfView;
            return true;
        }

        private bool CameraFovIsAdjusted => fovOffset != 0f && Mathf.Approximately(view.fieldOfView, appliedFov);

        private void UpdateCamera(float dt)
        {
            bool wasAdjusted = CameraFovIsAdjusted;
            if (!wasAdjusted)
                baseFov = view.fieldOfView;

            kick = Mathf.MoveTowards(kick, 0f, dt * 8.5f);
            float targetOffset = view.orthographic ? 0f : (focus ? -1.8f : 0f) + kick;
            fovOffset = Mathf.Lerp(fovOffset, targetOffset, 1f - Mathf.Exp(-dt * 12f));
            if (targetOffset == 0f && Mathf.Abs(fovOffset) < .001f)
                fovOffset = 0f;

            if (fovOffset == 0f && !wasAdjusted)
                return;
            // Remember the effect's output so a field-of-view edit can become the new baseline.
            view.fieldOfView = Mathf.Clamp(baseFov + fovOffset, 1f, 179f);
            appliedFov = view.fieldOfView;
        }

        internal void Radar(Vector3 center, float radius, float normalized, float proximity)
        {
            if (detectorLight != null)
                detectorLight.Show(center, radius, normalized, proximity);
            bool active = normalized < 1f;
            wave.enabled = halo.enabled = active;
            if (!active)
                return;
            GroundTrace.Arc(wave, center, radius, 1f, 64);
            GroundTrace.Arc(halo, center + Vector3.up * .002f, Mathf.Max(.04f, radius - .022f), 1f, 64);
            wave.widthMultiplier = Mathf.Lerp(.020f, .033f, proximity);
            halo.widthMultiplier = wave.widthMultiplier * 2.8f;
            float vanish = 1f - Mathf.SmoothStep(.1f, 1f, normalized);
            float fade = vanish * Mathf.Lerp(.61f, .98f, proximity);
            SetLineColor(wave, new Color(.61f, 1f, .26f, fade));
            SetLineColor(halo, new Color(.23f, 1f, .43f, fade * .43f));
        }

        internal void Ping(float proximity)
        {
            Play(pulseSound, Mathf.Lerp(1.05f, 1.35f, proximity), Mathf.Lerp(.14f, .34f, proximity));
        }

        internal void Reveal(ExcavationSite site, bool first)
        {
            Emit(sparks, site.Surface + Vector3.up * .06f, site.Golden ? 26 : first ? 12 : 7, site.FindColor);
            if (first)
            {
                Play(discoverySound, 1.18f, .71f);
                if (shovelHaptics) DigHaptic();
                React(Reaction.Surprise, .77f);
            }
        }

        internal void Hit(Vector3 point, bool last, Color soil)
        {
            kick = last ? .92f : .6f;
            if (impactPuff != null)
            {
                puffTint = Color.Lerp(Color.white, soil, .65f);
                puffTint.a = .75f;
                ShowPuff(impactPuff, point + Vector3.up * .17f, ref impactAge, .33f, puffTint);
            }
            Emit(dust, point + Vector3.up * .05f, last ? 15 : 10, soil * new Color(1f, .70f, .53f),
                fragmentScale: last ? 1.58f : 1.38f);
            Emit(dust, point + Vector3.up * .06f, last ? 6 : 4, soil * new Color(.89f, .68f, .48f),
                Vector3.up * .44f, last ? 2.75f : 2.20f);
            Play(strikeSound, (last ? .92f : 1.07f) + Mathf.Sin(Time.time * 5.7f) * .04f, last ? 1f : .78f);
            if (shovelHaptics) DigHaptic();
        }

        internal void SandStep(Vector3 position, bool leader) =>
            Emit(dust, position + Vector3.up * .05f, leader ? 3 : 1,
                new Color(.92f, .71f, .45f, .72f), Vector3.zero, .82f);

        internal void SandEruption(Vector3 point)
        {
            for (int i = 0; i < 10; i++)
            {
                var outwards = Quaternion.Euler(0,i*36,0)*Vector3.forward;
                Emit(dust,point+outwards*.28f+Vector3.up*.08f,6,new Color(1,.75f,.39f,.9f),
                    outwards*1.35f + Vector3.up*1.6f,1.32f);
            }
        }

        internal void DisturbGrave(Vector3 point, bool erupting)
        {
            if (erupting && impactPuff != null)
            {
                if (emergencePuff == null)
                {
                    emergencePuff = Instantiate(impactPuff, impactPuff.transform.parent);
                    emergencePuff.name = "Emergence dust";
                }
                ShowPuff(emergencePuff, point + Vector3.up * .21f, ref emergencePuffAge, .72f, EmergenceTint);
            }
            Emit(dust, point + Vector3.up * .07f, erupting ? 26 : 6,
                new Color(.73f, .52f, .36f), erupting ? Vector3.up * .45f : Vector3.zero,
                erupting ? 1.8f : .65f);
            Play(strikeSound, erupting ? .76f : .9f, erupting ? .66f : .24f);
        }

        private void ShowPuff(SpriteRenderer sprite, Vector3 position, ref float age, float scale, Color tint)
        {
            sprite.transform.SetPositionAndRotation(position, view.transform.rotation);
            sprite.transform.localScale = Vector3.one * scale;
            sprite.color = tint;
            sprite.enabled = true;
            age = 0f;
        }

        private static void UpdatePuff(SpriteRenderer sprite, ref float age, float dt, float duration,
            float initialSize, float finalSize, Color tint)
        {
            if (sprite == null || !sprite.enabled)
                return;
            age += dt;
            float progress = Mathf.Clamp01(age / duration);
            sprite.enabled = progress < 1f;
            sprite.transform.localScale = Vector3.one * Mathf.Lerp(initialSize, finalSize, progress);
            tint.a *= (1f - progress) * (1f - progress);
            sprite.color = tint;
        }

        internal void EquipShovel() => Play(pickupSound, .80f, .25f);

        internal void ShovelHit(Vector3 point)
        {
            Emit(dust, point + Vector3.up * .14f, 9, new Color(.73f, .48f, .28f), Vector3.up * .48f);
            // Layer a short, higher ring over the shovel's low thud.
            Play(strikeSound, 1.52f, .82f);
            audioSource.PlayOneShot(pulseSound, .23f);
        }

        internal void ThrowDirt(Vector3 point, Vector3 forward, bool last, Color soil)
        {
            var side = Vector3.Cross(Vector3.up, forward) * 1.12f;
            Emit(dust, point, last ? 8 : 6, soil, forward + side);
            Emit(dust, point, last ? 8 : 6, soil, forward - side);
        }

        internal void Unearth(ExcavationSite site, bool dug = false)
        {
            Vector3 reward = site.RewardCenter;
            bool rare = site.ShowcaseRare;
            if (site.ShowingAnatomy)
            {
                backdropReward = site;
                burstCount = site.Golden ? 5 : site.Anatomy?.Rarity == MonsterDigger.Creatures.PartRarity.Epic ? 3 : 0;
                burstAt = .21f;
                backdropExitAge = 0f;
            }
            if (rewardHalo != null)
            {
                rewardAge = 0f;
                rewardDuration = site.Golden ? 1.94f : rare ? 1.5f : .76f;
                rewardColor = site.FindColor;
                rewardHalo.transform.position = reward + view.transform.forward * .15f;
            }
            Emit(dust, site.Surface + Vector3.up * .08f, 17, new Color(.83f, .54f, .3f));
            Emit(sparks, reward - Vector3.up * .28f, site.Golden ? 36 : rare ? 22 : 14, site.FindColor);
            Play(discoverySound, rare ? 1.25f : .97f, 1f);
            if (dug || rare)
                React(Reaction.Delight, .57f);
        }

        private void UpdateRewardBackdrop(float dt)
        {
            float slide;
            if (backdropReward != null && backdropReward.ShowingAnatomy)
            {
                if (burstCount > 0 && (burstAt -= dt) <= 0f)
                {
                    burstAt = .29f;
                    burstCount--;
                    int rays = backdropReward.Golden ? 16 : 9;
                    for (int i = 0; i < rays; i++)
                    {
                        float a = i * Mathf.PI * 2f / rays + burstCount * .55f;
                        Vector3 ray = view.transform.up * Mathf.Sin(a) + view.transform.right * Mathf.Cos(a);
                        Emit(sparks, backdropReward.RewardCenter + ray * .29f, 1,
                            i % 4 == 0 ? Color.white : backdropReward.FindColor,
                            ray * (backdropReward.Golden ? 2.45f : 1.62f), 1.7f);
                    }
                    Play(discoverySound, 1.56f - burstCount * .13f, .36f);
                }
                if (rewardBackdrop == null)
                    CreateRewardBackdrop();

                // Place the transparent strip behind the real mesh so it retains normal depth testing.
                Bounds bounds = backdropReward.AnatomyBounds;
                Vector3 forward = view.transform.forward;
                Vector3 absoluteForward = new(Mathf.Abs(forward.x), Mathf.Abs(forward.y), Mathf.Abs(forward.z));
                Vector3 frame = view.WorldToViewportPoint(backdropReward.RewardCenter);
                float rear = view.WorldToViewportPoint(bounds.center).z + Vector3.Dot(bounds.extents, absoluteForward);
                backdropDepth = Mathf.Max(Mathf.Max(frame.z, rear), view.nearClipPlane) + .05f;
                backdropCenterY = Mathf.Clamp(frame.y, BackdropViewportHeight * .5f, 1f - BackdropViewportHeight * .5f);
                slide = Mathf.SmoothStep(-1f, 0f, backdropReward.ExtractionProgress);
            }
            else
            {
                backdropReward = null;
                if (rewardBackdrop == null || !rewardBackdrop.gameObject.activeSelf)
                    return;
                backdropExitAge += dt;
                if (backdropExitAge >= BackdropSlideOut)
                {
                    rewardBackdrop.gameObject.SetActive(false);
                    return;
                }
                slide = Mathf.SmoothStep(0f, 1f, backdropExitAge / BackdropSlideOut);
            }

            Vector3 corner = view.ViewportToWorldPoint(new Vector3(0f, 0f, backdropDepth));
            Vector3 dimensions = view.ViewportToWorldPoint(new Vector3(1f, BackdropViewportHeight, backdropDepth)) - corner;
            rewardBackdrop.sizeDelta = new Vector2(Vector3.Dot(dimensions, view.transform.right),
                Vector3.Dot(dimensions, view.transform.up));
            rewardBackdrop.SetPositionAndRotation(
                view.ViewportToWorldPoint(new Vector3(.5f + slide, backdropCenterY, backdropDepth)), view.transform.rotation);
            rewardBackdrop.gameObject.SetActive(true);
        }

        private void CreateRewardBackdrop()
        {
            var root = new GameObject("Anatomy reveal backdrop", typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            rewardBackdrop = (RectTransform)root.transform;
            rewardBackdrop.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;

            var shade = new GameObject("Shade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            shade.rectTransform.SetParent(rewardBackdrop, false);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            shade.color = new Color(0f, 0f, 0f, .5f);
            shade.raycastTarget = false;
        }

        internal void TreasureGlint(Bounds lid)
        {
            Vector3 point = lid.center + Vector3.up * lid.extents.y;
            point.x += Random.Range(-.8f, .8f) * lid.extents.x;
            point.z += Random.Range(-.8f, .8f) * lid.extents.z;
            Emit(sparks, point, 3, new Color(1f, .72f, .06f), Vector3.up * .86f, 1.9f);
            sparks.Emit(new ParticleSystem.EmitParams
            {
                position = point,
                velocity = Vector3.up * 1.96f,
                startColor = new Color(1f, .92f, .44f),
                rotation = 45f,
                startSize = .16f,
                startLifetime = .52f
            }, 1);
        }

        internal void MapReveal() => Play(discoverySound, 1.15f, .52f);

        internal void ConfirmDestination() => Play(pickupSound, 1.22f, .24f);

        internal void Discard() => Play(pickupSound, .76f, .65f);

        internal void Pickup(bool full)
        {
            Play(full && bagFullSound != null ? bagFullSound : pickupSound, 1.1f, .9f);
            if (full)
                React(Reaction.Delight, .65f);
        }

        internal void Deposit(Vector3 point)
        {
            Emit(sparks, point + Vector3.up * .35f, 26, new Color(.94f, .76f, .39f));
            Play(depositSound, 1f, .86f);
            React(Reaction.Delight, 1f);
        }

        internal void React(Reaction emotion, float duration)
        {
            face = emotion;
            faceElapsed = 0f;
            faceDuration = duration;
            expression.sprite = faces[(int)emotion];
        }

        internal void DismissReaction()
        {
            faceElapsed = faceDuration;
            if (expression != null) expression.enabled = false;
        }

        internal void Focus(bool enabled) => focus = enabled;

        private void Play(AudioClip clip, float pitch, float volume)
        {
            audioSource.pitch = pitch;
            audioSource.PlayOneShot(clip, volume);
        }

        private static void Emit(ParticleSystem system, Vector3 where, int count, Color color,
            Vector3 launchVelocity = default, float fragmentScale = 1f)
        {
            if (!system.isPlaying)
                system.Play(false);
            for (int i = 0; i < count; i++)
            {
                Vector2 spread = Random.insideUnitCircle;
                system.Emit(new ParticleSystem.EmitParams
                {
                    position = where,
                    velocity = launchVelocity +
                        new Vector3(spread.x, Random.Range(.54f, 1.48f), spread.y) * Random.Range(.72f, 1.35f),
                    startSize = Random.Range(.025f, .084f) * fragmentScale,
                    startLifetime = Random.Range(.24f, .6f),
                    startColor = color * Random.Range(.77f, 1.15f)
                }, 1);
            }
        }

        private void DigHaptic()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (activity == null)
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            }
            activity?.Call("runOnUiThread", hapticPulse);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject activity;
        private AndroidJavaRunnable hapticPulse;
        private void Awake() => hapticPulse = () =>
        {
            using var window = activity?.Call<AndroidJavaObject>("getWindow");
            using var surface = window?.Call<AndroidJavaObject>("getDecorView");
            surface?.Call<bool>("performHapticFeedback", 4); // HapticFeedbackConstants.CLOCK_TICK
        };
        private void OnDestroy()
        {
            activity?.Dispose();
            activity = null;
        }
#endif

        private static void SetLineColor(LineRenderer line, Color color)
        {
            line.startColor = color;
            line.endColor = color;
        }

        private void OnDisable()
        {
            DismissRewardPresentation();
            if (impactPuff != null)
                impactPuff.enabled = false;
            if (emergencePuff != null)
                emergencePuff.enabled = false;
            if (wave != null) wave.enabled = false;
            if (halo != null) halo.enabled = false;
            if (detectorLight != null) detectorLight.Hide();
            DismissReaction();
            if (view != null && CameraFovIsAdjusted)
                view.fieldOfView = baseFov;
            fovOffset = 0f;
        }

        internal void DismissRewardPresentation()
        {
            backdropReward = null;
            if (rewardBackdrop != null)
                rewardBackdrop.gameObject.SetActive(false);
            if (rewardHalo != null)
            {
                rewardAge = rewardDuration;
                rewardHalo.SetLight(rewardColor, .37f, 0f);
            }
        }
    }
}
