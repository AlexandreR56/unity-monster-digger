using System;
using Brototo.Gameplay;
using MonsterDigger.WorldMap;
using UnityEngine;
using UnityEngine.AI;

namespace MonsterDigger.Exploration
{
    public sealed class DecorativeGhost : MonoBehaviour
    {
        [SerializeField] private Transform viewer;
        [SerializeField] private Vector3 drift = new(1.4f, .19f, .56f);
        [SerializeField] private float phase;
        [SerializeField] private float speed = .54f;
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField, Min(.5f)] private float pickupRadius = 1.65f;
        [SerializeField, Min(1)] private int coins = 2;
        [SerializeField, Min(1)] private int cooldownSeconds = 60;

        private EconomyState wallet;
        private CoinRewardFeedback feedback;
        private WorldMapProgress map;
        private CemeteryTapMovement navigation;
        private Vector3 origin, scale, floor, initialFloor;
        private WorldMapCatalog.Territory home;
        private long scheduled;
        private float vanish, nextCheck;
        private bool placed;
        private NavMeshPath route;

        public void Configure(Transform camera, float offset, GravediggerExploration owner = null)
        {
            viewer = camera;
            phase = offset;
            exploration = owner;
        }

        private void Awake()
        {
            origin = transform.position;
            scale = transform.localScale;
            if (exploration == null) return;
            initialFloor = origin - Vector3.up * .53f;
            scale *= 1.18f;
            wallet = exploration.GetComponent<EconomyState>();
            feedback = exploration.GetComponent<CoinRewardFeedback>();
            navigation = exploration.GetComponent<CemeteryTapMovement>();
            map = exploration.GetComponent<WorldMapProgress>();
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0) return;
            bool roaming = exploration != null;
            if (roaming)
            {
                if (vanish > 0)
                {
                    vanish = Mathf.Max(0, vanish - Time.deltaTime);
                    transform.position += Vector3.up * (1.7f * Time.deltaTime);
                    transform.localScale = scale * Mathf.SmoothStep(0,1,vanish / .4f);
                    return;
                }
                if (!placed || scheduled != wallet.NextRoamingRewardUtc || home != map.Current)
                {
                    transform.localScale = Vector3.zero;
                    placed = false;
                    if (Time.time < nextCheck) return;
                    nextCheck = Time.time + .25f;
                    if (!TryPlace()) return;
                    placed = true;
                    transform.localScale = scale;
                }
            }

            if ((viewer.position - origin).sqrMagnitude > 36f * 36f) return;
            float time = Time.time * speed + phase;
            Vector3 offset = Vector3.Scale(drift, new Vector3(Mathf.Sin(time), Mathf.Sin(time*2.4f), Mathf.Cos(time*.94f)));
            if (roaming) { offset.x *= .27f; offset.z *= .4f; }
            transform.position = origin + offset;
            Vector3 facing = viewer.position - transform.position;
            facing.y = Mathf.Min(facing.y, new Vector2(facing.x, facing.z).magnitude * .85f);
            if (facing.sqrMagnitude > .001f)
                transform.rotation = Quaternion.LookRotation(facing) * Quaternion.Euler(3.5f*Mathf.Sin(time*1.4f), -4, 5f*Mathf.Sin(time*1.7f));

            if (!roaming || exploration.Suspended || exploration.IsDigging) return;
            Vector3 delta = exploration.PlayerPosition - transform.position;
            delta.y = 0;
            if (delta.sqrMagnitude > pickupRadius * pickupRadius ||
                !navigation.HasWalkableSegment(exploration.PlayerPosition, floor)) return;
            if (!wallet.TryClaimRoamingReward(coins, cooldownSeconds)) return;
            vanish = .4f;
            placed = false;
            feedback.Play(transform.position + Vector3.up * .32f, floor, coins);
        }

        private bool TryPlace()
        {
            long deadline = wallet.NextRoamingRewardUtc;
            if (DateTime.UtcNow.Ticks < deadline) return false;
            if (home == null || scheduled != deadline || !map.IsAccessible(home))
            {
                // Pick once, even when the destination scene is not resident yet.
                var random = new System.Random(deadline.GetHashCode());
                int seen = 0;
                foreach (var zone in map.Catalog.territories)
                    if (map.IsAccessible(zone) && (deadline != 0 || zone.access == WorldMapCatalog.Access.StartingTerritory)
                        && random.Next(++seen) == 0) home = zone;
                scheduled = deadline;
            }
            if (home == null || home != map.Current || !navigation.EnsureNavigationReady()) return false;
            var arrival = Array.Find(home.landmarks, p => p.id == home.destinationId);
            if (arrival == null || !navigation.TrySampleWalkable(arrival.world, 2, out var start)) return false;
            route ??= new NavMeshPath();
            var rng = new System.Random(scheduled.GetHashCode());
            float angle = (float)rng.NextDouble() * 2 * Mathf.PI;
            for (int i = 0; i < 16; i++, angle += 2.4f)
            {
                Vector3 point = scheduled == 0 && i == 0 ? initialFloor :
                    start + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (4 + i%5);
                if (!navigation.TrySampleWalkable(point, 1, out var spot) ||
                    !home.worldBounds.Contains(new Vector2(spot.x,spot.z)) ||
                    // Island bounds include the incoming bridge. Stay on the destination side.
                    (home.access != WorldMapCatalog.Access.StartingTerritory && spot.z < arrival.world.z) ||
                    (scheduled != 0 && (spot - exploration.PlayerPosition).sqrMagnitude < 9) ||
                    !NavMesh.CalculatePath(start, spot, 1, route) || route.status != NavMeshPathStatus.PathComplete) continue;
                floor = spot;
                origin = spot + Vector3.up * .53f;
                transform.position = origin;
                return true;
            }
            return false;
        }
    }
}
