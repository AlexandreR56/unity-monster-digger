using System;
using Brototo.Gameplay;
using MonsterDigger.Creatures;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    [DisallowMultipleComponent]
    public sealed class GuardedCemeteryChest : MonoBehaviour
    {
        [SerializeField] private string rewardId = MerchantUpgrades.UnlockReceipt;
        [SerializeField, Min(1)] private int coins = MerchantUpgrades.FirstChestCoins;
        [SerializeField] private string[] guardDrops;
        [SerializeField] private bool unguarded;
        [SerializeField] private Transform lid;
        [SerializeField] private GameObject lockVisual;
        [SerializeField] private Vector3 openRotation = new(0f, 0f, -106f);
        [SerializeField, Min(.1f)] private float radius = 2f;
        [SerializeField] private BodyPartDefinition anatomyReward;
        private GravediggerExploration exploration;
        private EconomyState economy;
        private CoinRewardFeedback feedback;
        private Quaternion closed;
        private float reveal;

        private void Awake()
        {
            // Use the closed footprint, independent of the animated lid and lock.
            if (TryGetComponent<BoxCollider>(out var existing) && !existing.isTrigger) return;
            var box = gameObject.AddComponent<BoxCollider>();
            var scale = transform.lossyScale;
            box.size = new Vector3(.86f / Mathf.Abs(scale.x), .92f / Mathf.Abs(scale.y), 1.28f / Mathf.Abs(scale.z));
        }

        internal void PostGuards(ArmyCombat combat)
        {
            if (unguarded || reveal > 0 || guardDrops == null) return;
            foreach (var guard in guardDrops) combat.GuardTreasure(guard, transform.position);
        }

        internal event Action<string, int> Claimed;

        internal void Bind(GravediggerExploration finds, EconomyState wallet, CoinRewardFeedback coinsFeedback)
        {
            exploration = finds;
            economy = wallet;
            feedback = coinsFeedback;
            closed = lid.localRotation;
            reveal = economy.HasClaimedCoinReward(rewardId) ? 1f : 0f;
            Pose();
        }

        private void Update() => Tick(Time.deltaTime);

        private void Tick(float dt)
        {
            if (economy == null || dt <= 0f) return;
            if (economy.HasClaimedCoinReward(rewardId))
            {
                if (reveal < 1f)
                {
                    reveal = Mathf.MoveTowards(reveal, 1f, dt / .58f);
                    Pose();
                }
                return;
            }
            if (exploration.Suspended || exploration.IsDigging)
                return;
            Vector3 offset = exploration.PlayerPosition - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > radius * radius) return;
            // Guards protect the approach through combat. A lone explorer can sneak past.
            if (anatomyReward != null)
            {
                string drop = rewardId + "/anatomy";
                if (!exploration.HasCombatDrop(drop) &&
                    !exploration.CreateCombatDrop(drop, anatomyReward, transform.position - transform.forward * 1.25f))
                    return;
            }
            if (!economy.TryClaimCoinReward(rewardId, coins)) return;
            lockVisual.SetActive(false);
            feedback?.PlayChest(transform.position, coins);
            Claimed?.Invoke(rewardId, coins);
        }

        private void Pose()
        {
            lid.localRotation = closed * Quaternion.Euler(openRotation * Mathf.SmoothStep(0f, 1f, reveal));
            lockVisual.SetActive(reveal <= 0f);
        }
    }
}
