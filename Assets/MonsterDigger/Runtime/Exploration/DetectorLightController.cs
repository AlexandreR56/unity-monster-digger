using Brototo.Lighting;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed class DetectorLightController : MonoBehaviour
    {
        [SerializeField] private FakeLightSource pulse;
        [SerializeField] private Color color = new Color(.43f, 1f, .25f);
        [SerializeField, Range(0f, 1f)] private float nearIntensity = .29f;
        [SerializeField, Range(0f, 1f)] private float farIntensity = .10f;

        public void Configure(FakeLightSource groundPulse) => pulse = groundPulse;

        internal void Show(Vector3 center, float radius, float progress, float proximity)
        {
            if (pulse == null || progress >= 1f)
            {
                Hide();
                return;
            }
            center.y = .048f;
            pulse.transform.position = center;
            float envelope = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress * 10f)) * (1f - progress);
            pulse.SetLight(color, Mathf.Max(.08f, radius), envelope * Mathf.Lerp(farIntensity, nearIntensity, proximity));
            if (!pulse.gameObject.activeSelf)
                pulse.gameObject.SetActive(true);
        }

        internal void Hide()
        {
            if (pulse != null && pulse.gameObject.activeSelf)
                pulse.gameObject.SetActive(false);
        }

        private void OnDisable() => Hide();
    }
}
