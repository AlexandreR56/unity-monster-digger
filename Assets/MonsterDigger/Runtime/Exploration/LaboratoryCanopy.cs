using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed class LaboratoryCanopy : MonoBehaviour
    {
        [SerializeField] private Transform visitor;
        [SerializeField] private Renderer canopy;
        [SerializeField] private Bounds interior;
        [SerializeField] private Material fadeSurface;
        [SerializeField, Min(.05f)] private float fadeDuration = .23f;
        private bool assemblyOpen;
        private bool inside;
        private float opacity = 1f;
        private Material[] original, fading;
        private MaterialPropertyBlock tint;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        internal Renderer Roof => canopy;

        public void SetAssemblyOpen(bool value) => assemblyOpen = value;

        public void Configure(Transform player, Renderer roof, Bounds walkableInterior)
        {
            visitor = player;
            canopy = roof;
            interior = walkableInterior;
        }

        private void LateUpdate()
        {
            Bounds threshold = interior;
            if (inside)
                threshold.Expand(.16f);
            inside = assemblyOpen || threshold.Contains(transform.InverseTransformPoint(visitor.position));
            if (fadeSurface == null)
            {
                canopy.enabled = !inside;
                return;
            }
            float desired = inside ? 0f : 1f;
            if (opacity == desired)
                return;
            if (original == null)
            {
                original = canopy.sharedMaterials;
                fading = new[] { fadeSurface };
            }
            opacity = Mathf.MoveTowards(opacity, desired, Time.deltaTime / fadeDuration);
            canopy.enabled = opacity > 0;
            if (opacity <= 0f || opacity >= 1f)
            {
                canopy.sharedMaterials = original;
                canopy.SetPropertyBlock(null);
            }
            else
            {
                if (canopy.sharedMaterial != fadeSurface)
                    canopy.sharedMaterials = fading;
                var color = fadeSurface.color;
                color.a = opacity;
                tint ??= new MaterialPropertyBlock();
                tint.SetColor(BaseColor, color);
                canopy.SetPropertyBlock(tint);
            }
        }

        private void OnDisable()
        {
            if (canopy != null)
            {
                if (original != null)
                    canopy.sharedMaterials = original;
                canopy.SetPropertyBlock(null);
                canopy.enabled = true;
            }
            opacity = 1f;
        }
    }
}
