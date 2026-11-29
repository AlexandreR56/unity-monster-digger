using UnityEngine;
using UnityEngine.Rendering;

namespace Brototo.Lighting
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class FakeLightSource : MonoBehaviour
    {
        [SerializeField] private LightingSettings settings;
        [SerializeField] private Color tint = Color.white;
        [SerializeField, Min(.01f)] private float radius = 1.5f;
        [SerializeField, Range(0f, 1f)] private float intensity = .3f;
        [SerializeField] private bool billboard;
        [SerializeField, Range(0f, .2f)] private float flicker;

        private MeshRenderer visual;
        private MaterialPropertyBlock properties;
        private static readonly int Tint = Shader.PropertyToID("_HaloTint");
        private static readonly int Flicker = Shader.PropertyToID("_HaloFlicker");

        public void Configure(LightingSettings profile, Color color, float size, float strength, bool faceCamera = false,
            float variation = 0f)
        {
            settings = profile;
            tint = color;
            radius = size;
            intensity = strength;
            billboard = faceCamera;
            flicker = variation;
            Apply();
        }

        public void SetLight(Color color, float size, float strength)
        {
            tint = color;
            radius = size;
            intensity = strength;
            if (visual != null)
                ApplyAppearance();
        }

        private void OnEnable() => Apply();
        private void OnDisable()
        {
            if (visual != null)
                visual.enabled = false;
        }

        private void OnValidate()
        {
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= ApplyIfActive;
            UnityEditor.EditorApplication.delayCall += ApplyIfActive;
            #endif
        }

        private void ApplyIfActive()
        {
            if (this != null && isActiveAndEnabled)
                Apply();
        }

        private void Apply()
        {
            if (settings == null)
                return;
            visual = GetComponent<MeshRenderer>();
            GetComponent<MeshFilter>().sharedMesh = billboard ? settings.billboardHalo : settings.groundHalo;
            visual.sharedMaterial = settings.haloMaterial;
            PrepareRenderer(visual);
            ApplyAppearance();
        }

        private void ApplyAppearance()
        {
            transform.localScale = Vector3.one * Mathf.Max(.01f, radius);
            visual.enabled = isActiveAndEnabled && intensity > 0f;
            properties ??= new MaterialPropertyBlock();
            Color rgb = tint.linear;
            properties.SetVector(Tint, new Vector4(rgb.r, rgb.g, rgb.b, intensity));
            properties.SetFloat(Flicker, flicker);
            visual.SetPropertyBlock(properties);
        }

        public static void PrepareRenderer(MeshRenderer target)
        {
            target.shadowCastingMode = ShadowCastingMode.Off;
            target.receiveShadows = false;
            target.lightProbeUsage = LightProbeUsage.Off;
            target.reflectionProbeUsage = ReflectionProbeUsage.Off;
            target.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }
    }
}
