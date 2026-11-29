using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed class LaboratoryCanopy : MonoBehaviour
    {
        [SerializeField] private Transform visitor;
        [SerializeField] private Renderer canopy;
        [SerializeField] private Bounds interior;
        private bool assemblyOpen;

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
            if (!canopy.enabled)
                threshold.Expand(.16f);
            bool inside = assemblyOpen || threshold.Contains(transform.InverseTransformPoint(visitor.position));
            if (canopy.enabled == inside)
                canopy.enabled = !inside;
        }

        private void OnDisable()
        {
            if (canopy != null)
                canopy.enabled = true;
        }
    }
}
