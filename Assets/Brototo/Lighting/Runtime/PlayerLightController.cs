using UnityEngine;

namespace Brototo.Lighting
{
    public sealed class PlayerLightController : MonoBehaviour
    {
        [SerializeField] private LightingSettings settings;
        [SerializeField] private FakeLightSource groundLight;
        [SerializeField] private Color color = new Color(1f, .78f, .47f);
        [SerializeField, Min(.1f)] private float radius = 2.50f;
        [SerializeField, Range(0f, 1f)] private float intensity = .38f;
        private Light objectFill;

        public void Configure(LightingSettings profile, FakeLightSource ground)
        {
            settings = profile;
            groundLight = ground;
            ApplyGround();
        }

        private void OnEnable()
        {
            if (settings == null)
                return;
            settings.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            if (settings != null)
                settings.Changed -= Apply;
            if (objectFill != null)
                objectFill.enabled = false;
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

        private void ApplyGround()
        {
            if (groundLight != null)
                groundLight.SetLight(color, radius, intensity);
        }

        private void Apply()
        {
            ApplyGround();
            if (!Application.isPlaying || settings == null)
                return;
            bool useFill = settings.quality == LightingSettings.QualityLevel.High && settings.allowHighPlayerLight;
            if (useFill && objectFill == null)
            {
                var fill = new GameObject("Experimental player fill");
                fill.transform.SetParent(transform, false);
                fill.transform.localPosition = Vector3.up;
                objectFill = fill.AddComponent<Light>();
                objectFill.type = LightType.Point;
                objectFill.shadows = LightShadows.None;
            }
            if (objectFill != null)
            {
                objectFill.enabled = useFill;
                objectFill.color = color;
                objectFill.range = radius;
                objectFill.intensity = intensity;
            }
        }
    }
}
