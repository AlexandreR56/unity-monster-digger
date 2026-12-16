using UnityEngine;

namespace MonsterDigger.Creatures
{
    // Scene-owned references. Opening, workers and receipts use the same logic as the main tomb.
    public sealed class SideTomb : MonoBehaviour
    {
        [SerializeField] internal ArmySector.CollectiveTomb contents = new();
        private LaboratoryController owner;
        private MonumentalTomb tomb;

        internal void Bind(LaboratoryController laboratory)
        {
            if (owner != null) return;
            owner = laboratory;
            tomb = owner.AddTomb(contents);
        }

        private void OnDestroy()
        {
            if (owner != null) owner.RemoveTomb(tomb);
        }
    }
}
