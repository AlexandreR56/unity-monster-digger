using UnityEngine;
using UnityEngine.Rendering;

namespace Brototo.Lighting
{
    public sealed class AmbientLightingController : MonoBehaviour
    {
        [SerializeField] private LightingSettings settings;
        [SerializeField] private Light directional;
        private static readonly int Motion = Shader.PropertyToID("_BrototoHaloMotion");

        public void Configure(LightingSettings profile, Light primary)
        {
            settings = profile;
            directional = primary;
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
        }

        [ContextMenu("Apply lighting settings")]
        public void Apply()
        {
            if (settings == null)
                return;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = settings.ambient;
            RenderSettings.reflectionIntensity = settings.reflectionIntensity;
            if (directional != null)
            {
                directional.color = settings.directionColor;
                directional.intensity = settings.directionIntensity;
                directional.shadowStrength = settings.shadowStrength;
            }
            Shader.SetGlobalFloat(Motion, settings.quality == LightingSettings.QualityLevel.Low ? 0f : 1f);
        }
    }
}
