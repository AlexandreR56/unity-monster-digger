using Brototo.Gameplay;
using MonsterDigger.Creatures;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed class InfernalLands : MonoBehaviour
    {
        public const string ScenePath = "Assets/MonsterDigger/Scenes/Zone06_InfernalLands.unity";
        public const string Victory = "encounter/ignis-azrak";
        public CemeteryRoyalCrossing exit;
        public InfernalBridge[] bridges;
        public ArmySector.Encounter[] encounters;
        public GameObject coin;
        public AudioSource deposit;
        public Transform[] details;
        public Transform[] lavaPools;
        public ParticleSystem flame;

        public static float PoolRadius(float angle) =>
            1f + .09f * Mathf.Sin(3 * angle) + .065f * Mathf.Cos(5 * angle) + .04f * Mathf.Sin(8 * angle);

        internal bool OnLava(Vector3 position)
        {
            foreach (var pool in lavaPools)
            {
                Vector3 p = pool.InverseTransformPoint(position);
                float distance = p.x * p.x + p.z * p.z;
                if (distance > 1.44f || Mathf.Abs(p.y) > 1f) continue;
                float radius = PoolRadius(Mathf.Atan2(p.z, p.x));
                if (distance <= radius * radius) return true;
            }
            return false;
        }
        public Vector3[] pockets;
        private CoinPaymentFeedback flights;
        private GravediggerExploration exploration;
        private LaboratoryController lab;
        private float refresh;

        internal bool CanDig(Vector3 point)
        {
            foreach (var pocket in pockets)
                if ((pocket - point).sqrMagnitude < 12f) return true;
            foreach (var enemy in encounters)
                if ((enemy.position - point).sqrMagnitude < 110f) return true;
            return false;
        }

        internal void Bind(CemeteryTerritoryStreaming owner, GravediggerExploration progress, LaboratoryController laboratory)
        {
            exploration = progress;
            lab = laboratory;
            exit.Bind(owner, progress, lab);
            flights = new CoinPaymentFeedback(coin, transform, 4);
            foreach (var bridge in bridges) bridge.Restore(lab.Sector.economy);
        }

        private void Update()
        {
            if (lab == null || Time.deltaTime <= 0f || exploration.Suspended) return;
            Vector3 foot = exploration.PlayerPosition;
            if (Time.time >= refresh)
            {
                refresh = Time.time + .4f;
                foreach (var group in details)
                    group.gameObject.SetActive((group.position - foot).sqrMagnitude < 52f * 52f);
            }
            flights.Tick(Time.deltaTime);
            foreach (var bridge in bridges)
                bridge.Tick(foot, lab.CanOpenWorldMap && !lab.InCombat && !exploration.IsDigging, flights, deposit, Time.deltaTime);
        }

        private void OnDestroy() => flights?.Dispose();
    }
}
