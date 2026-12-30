using Brototo.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace MonsterDigger.Exploration
{
    public sealed class InfernalBridge : MonoBehaviour
    {
        public const int Price = 50;
        public const int StackSize = 10;
        public const float PavingLift = .035f;
        public const string BossBridge = "ignis/bridge-07";
        private const string ConstructionId = BossBridge + "/50";
        public string paymentId;
        public MeshCollider deck;
        public BoxCollider barrier;
        public NavMeshObstacle gap;
        public Transform[] blocks;
        public Transform pad, pile;
        public TMP_Text remaining;
        public ParticleSystem dust;

        private EconomyState wallet;
        private int paid, purchaseLevel;
        private float delay, construction;

        // Brototo upgrades start at level one. Each atomic purchase records one more paid coin.
        internal static int Paid(EconomyState economy, string id)
        {
            if (id != BossBridge) return Price;
            // Keep the old 10-coin crossing open and credit any partial payment.
            int legacy = economy.CoinUpgradeLevel(id) - 1;
            return legacy >= 10 ? Price : Mathf.Min(Price, legacy + economy.CoinUpgradeLevel(ConstructionId) - 1);
        }

        private int VisibleCoins => Mathf.CeilToInt((float)paid * pile.childCount / Price);

        internal void Restore(EconomyState economy)
        {
            wallet = economy;
            paid = Paid(wallet, paymentId);
            purchaseLevel = wallet.CoinUpgradeLevel(ConstructionId);
            delay = construction = 0;
            SetOpen(paid == Price);
            UpdatePrice();
        }

        private void SetOpen(bool open)
        {
            foreach (var block in blocks)
            {
                block.localPosition = Vector3.up * PavingLift;
                block.gameObject.SetActive(open);
            }
            deck.enabled = open;
            barrier.enabled = !open;
            gap.enabled = !open;
            pad.gameObject.SetActive(!open);
        }

        private void UpdatePrice()
        {
            remaining.text = (Price - paid).ToString();
            for (int i = 0; i < pile.childCount; i++) pile.GetChild(i).gameObject.SetActive(i < VisibleCoins);
        }

        internal void Tick(Vector3 foot, bool available, CoinPaymentFeedback flights, AudioSource sound, float dt)
        {
            if (deck.enabled) return;
            if (paid == Price)
            {
                construction += dt;
                if (construction < .24f) return;
                if (pad.gameObject.activeSelf) pad.gameObject.SetActive(false);
                for (int i = 0; i < blocks.Length; i++)
                {
                    float t = Mathf.Clamp01((construction - .24f - i * .14f) / .4f);
                    if (t <= 0) break;
                    if (!blocks[i].gameObject.activeSelf) blocks[i].gameObject.SetActive(true);
                    blocks[i].localPosition = Vector3.up * PavingLift + Vector3.down * (2.8f * (1 - t) * (1 - t));
                }
                if (construction >= 1.2f)
                {
                    SetOpen(true);
                    dust.Play();
                }
                return;
            }
            delay = Mathf.Max(0, delay - dt);
            if (!available || delay > 0 || !flights.HasCapacity || (foot - pad.position).sqrMagnitude > .81f) return;
            delay = .1f;
            if (!wallet.TryPurchaseCoinUpgrade(ConstructionId, purchaseLevel, 1)) return;
            purchaseLevel++;
            paid++;
            UpdatePrice();
            flights.Launch(foot + Vector3.up, pile, Vector3.up * (.05f * VisibleCoins), .23f, .52f, paid == Price);
            if (sound.clip != null) sound.PlayOneShot(sound.clip);
        }
    }
}
