using UnityEngine;

namespace Brototo.Lighting
{
    [CreateAssetMenu(menuName = "Brototo/Lighting Settings")]
    public sealed class LightingSettings : ScriptableObject
    {
        public enum QualityLevel { Low, Medium, High }

        public QualityLevel quality = QualityLevel.Medium;
        public Color ambient = new Color(.32f, .37f, .56f);
        public Color directionColor = new Color(.70f, .77f, 1f);
        [Min(0f)] public float directionIntensity = .40f;
        [Range(0f, 1f)] public float shadowStrength = .24f;
        [Range(0f, 1f)] public float reflectionIntensity = .50f;
        public Material haloMaterial;
        public Mesh groundHalo;
        public Mesh billboardHalo;
        [Tooltip("High only. Enable after profiling the extra shadowless player light on a device.")]
        public bool allowHighPlayerLight;

        public event System.Action Changed;

        private void OnValidate()
        {
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= NotifyChanged;
            UnityEditor.EditorApplication.delayCall += NotifyChanged;
            #endif
        }

        public void NotifyChanged() => Changed?.Invoke();
    }
}
