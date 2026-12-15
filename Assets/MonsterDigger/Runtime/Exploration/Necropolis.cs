using MonsterDigger.Creatures;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed class Necropolis : MonoBehaviour
    {
        public const string Ruins = "swamp-ruined-gate";
        public const string Victory = "encounter/khepra-setek";
        public static readonly Vector3 Arrival = new(0f, .02f, 132f);
        [SerializeField] internal ArmySector.CollectiveTomb tomb;
        public ArmySector.Encounter[] encounters;
        public Rect[] excavationAreas;

        internal bool CanDig(Vector3 point)
        {
            foreach (var area in excavationAreas)
                if (area.Contains(new Vector2(point.x, point.z))) return true;
            return false;
        }
    }
}
