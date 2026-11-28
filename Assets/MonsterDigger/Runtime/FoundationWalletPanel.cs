using Brototo.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.Foundation
{
    /// <summary>Exercises the shared wallet and its effects in the foundation scene.</summary>
    public sealed class FoundationWalletPanel : MonoBehaviour
    {
        [SerializeField] private EconomyState economy;
        [SerializeField] private BackgroundPause pause;
        [SerializeField] private CoinRewardFeedback reward;
        [SerializeField] private Transform player;
        [SerializeField] private GameObject coinPrefab;
        [SerializeField] private Transform paymentTarget;
        [SerializeField] private Text counter;
        [SerializeField] private Button collect;
        [SerializeField] private Button spend;
        private CoinPaymentFeedback payment;

        private void Awake()
        {
            payment = new CoinPaymentFeedback(coinPrefab, transform, 5);
            collect.onClick.AddListener(Collect);
            spend.onClick.AddListener(Spend);
        }

        private void Collect()
        {
            if (pause.CanOpenMenu && economy.TryCreditCoins(5))
                reward.PlayDailyReward(player.position, 5);
        }

        private void Spend()
        {
            if (!pause.CanOpenMenu || !payment.HasCapacity || !economy.TrySpendCoins(3)) return;
            payment.Launch(player.position + Vector3.up * .8f, paymentTarget, Vector3.up * .45f, .48f, .42f, true);
        }

        private void LateUpdate()
        {
            payment.Tick(Time.deltaTime);
            int shown = reward.DisplayBalance(economy.Coins);
            string next = shown.ToString();
            if (counter.text != next) counter.text = next;
            collect.interactable = pause.CanOpenMenu;
            spend.interactable = pause.CanOpenMenu && payment.HasCapacity && economy.Coins >= 3;
        }

        private void OnDisable() => payment?.Clear();
        private void OnDestroy() => payment?.Dispose();
    }
}
