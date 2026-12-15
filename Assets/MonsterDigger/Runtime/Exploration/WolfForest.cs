using MonsterDigger.Creatures;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed class WolfForest : MonoBehaviour
    {
        [SerializeField] internal ArmySector.CollectiveTomb tomb;
        public const string ScenePath = "Assets/MonsterDigger/Scenes/Zone05_WolfForest.unity";
        public const string Victory = "encounter/sylva-varko";
        public Transform tallScenery;
        public ArmySector.Encounter[] encounters;
        public Rect[] excavationAreas;

        internal bool CanFade(Transform item) => tallScenery != null && item.IsChildOf(tallScenery);
        internal bool CanDig(Vector3 point)
        {
            foreach (var area in excavationAreas)
                if (area.Contains(new Vector2(point.x, point.z))) return true;
            return false;
        }
    }
}
