using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Brototo.Gameplay
{
    /// <summary>Local wallet and optional daily rewards, committed together before notifying presentation.</summary>
    [DisallowMultipleComponent]
    public sealed class EconomyState : MonoBehaviour
    {
        public const int DailyRewardDays = 7;
        private const int SchemaVersion = 4;

        [SerializeField] private bool persist;
        [SerializeField] private string saveSlot = "economy";
        [SerializeField] private bool dailyRewardsEnabled;
        [SerializeField, Min(1)] private int coinsPerRewardDay = 20;
        [SerializeField, Min(0)] private int startingCoins;
        private Snapshot state;
        private string path;
        private bool canWrite = true;
        private bool preservePrimary;

        [Serializable]
        private sealed class Snapshot : VersionedSnapshot
        {
            public int coins;
            public int claims;
            public long lastClaimDay;
            public long nextRoamingRewardUtc;
            public string lastOrder, lastProduct;
            public string latestRecoveryPayment;
            public string[] claimedCoinRewards;
            public CoinUpgrade[] coinUpgrades;
        }

        [Serializable]
        private struct CoinUpgrade
        {
            public string id;
            public int level;
        }

        public int Coins => state.coins;
        public int Revision { get; private set; }
        public bool DailyRewardsEnabled => dailyRewardsEnabled;
        public static long TodayUtc => DateTime.UtcNow.Ticks / TimeSpan.TicksPerDay;
        public event Action Changed;

        private string SlotPath()
        {
            if (string.IsNullOrWhiteSpace(saveSlot) || saveSlot.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                || saveSlot.Contains('/') || saveSlot.Contains('\\') || saveSlot == "." || saveSlot == "..")
                throw new IOException("Save slot must be a filename without a path.");
            return Path.Combine(Application.persistentDataPath, "Brototo", saveSlot + ".json");
        }

        private Snapshot InitialState() => new() { schemaVersion = SchemaVersion, coins = Mathf.Max(0, startingCoins) };

        private void Awake()
        {
            state = InitialState();
            if (!persist) return;
            try { path = SlotPath(); }
            catch (IOException error)
            {
                canWrite = false;
                Debug.LogError("[Brototo] " + error.Message, this);
                return;
            }
            var loaded = SessionFileStore<Snapshot>.Load(path, SchemaVersion, IsValid);
            canWrite = loaded.CanWrite;
            preservePrimary = loaded.PreservePrimary;
            if (loaded.Data != null) state = loaded.Data;
            if (!string.IsNullOrEmpty(loaded.Message)) Debug.LogWarning(loaded.Message, this);
        }

        internal void EraseProgress()
        {
            if (persist) SessionFileStore<Snapshot>.Delete(path ?? SlotPath());
            if (!Application.isPlaying) return;
            state = InitialState();
            preservePrimary = false;
            canWrite = true;
#if UNITY_EDITOR
            // The caller stops Play Mode. Late callbacks must not recreate this slot.
            persist = false;
#endif
            NotifyChanged();
        }

        public void SetDailyRewardsEnabled(bool value)
        {
            if (dailyRewardsEnabled == value) return;
            dailyRewardsEnabled = value;
            NotifyChanged();
        }

        public bool CanCreditCoins(int amount) => canWrite && amount > 0 && Coins <= int.MaxValue - amount;

        public bool TryCreditCoins(int amount) => CanCreditCoins(amount)
            && Commit(Coins + amount, state.claims, state.lastClaimDay);

        // A recurring encounter needs one timestamp, not an ever-growing receipt list.
        public long NextRoamingRewardUtc => state.nextRoamingRewardUtc;

        public bool TryClaimRoamingReward(int amount, int cooldownSeconds)
        {
            long now = DateTime.UtcNow.Ticks;
            if (cooldownSeconds < 1 || now < NextRoamingRewardUtc || !CanCreditCoins(amount)) return false;
            return Commit(Coins + amount, state.claims, state.lastClaimDay,
                nextRoamingRewardUtc: now + cooldownSeconds * TimeSpan.TicksPerSecond);
        }

        public bool HasClaimedCoinReward(string id) => !string.IsNullOrWhiteSpace(id) &&
            state.claimedCoinRewards != null && Array.IndexOf(state.claimedCoinRewards, id) >= 0;

        public bool TryClaimCoinReward(string id, int amount)
        {
            if (string.IsNullOrWhiteSpace(id) || HasClaimedCoinReward(id) || !CanCreditCoins(amount))
                return false;
            return RecordReceipt(id, Coins + amount);
        }

        public bool TryRecordMilestone(string id) =>
            canWrite && !string.IsNullOrWhiteSpace(id) && !HasClaimedCoinReward(id) && RecordReceipt(id, Coins);

        private bool RecordReceipt(string id, int coins)
        {
            string[] claims = state.claimedCoinRewards ?? Array.Empty<string>();
            Array.Resize(ref claims, claims.Length + 1);
            claims[^1] = id;
            return Commit(coins, state.claims, state.lastClaimDay, coinRewards: claims);
        }

        public int CoinUpgradeLevel(string id)
        {
            if (state.coinUpgrades != null)
                foreach (CoinUpgrade upgrade in state.coinUpgrades)
                    if (upgrade.id == id) return upgrade.level;
            return 1;
        }

        public bool TryPurchaseCoinUpgrade(string id, int expectedLevel, int cost)
        {
            if (!canWrite || string.IsNullOrWhiteSpace(id) || expectedLevel < 1 || expectedLevel == int.MaxValue ||
                expectedLevel != CoinUpgradeLevel(id) || cost < 0 || Coins < cost)
                return false;

            var upgrades = state.coinUpgrades == null ? Array.Empty<CoinUpgrade>() : (CoinUpgrade[])state.coinUpgrades.Clone();
            int index = Array.FindIndex(upgrades, upgrade => upgrade.id == id);
            if (index < 0)
            {
                index = upgrades.Length;
                Array.Resize(ref upgrades, index + 1);
            }
            upgrades[index] = new CoinUpgrade { id = id, level = expectedLevel + 1 };
            return Commit(Coins - cost, state.claims, state.lastClaimDay, coinUpgrades: upgrades);
        }

        // Keep the latest paid item until the inventory confirms that order.
        // The next sale must quote that confirmation, including after a restart.
        public string LastOrder => state.lastOrder;
        public string LastProduct => state.lastProduct;

        public bool TryBuyItem(string product, int cost, string deliveredOrder)
        {
            if (string.IsNullOrWhiteSpace(product) || !CanSpendCoins(cost) ||
                !string.Equals(deliveredOrder ?? "", LastOrder ?? "", StringComparison.Ordinal)) return false;
            return Commit(Coins - cost, state.claims, state.lastClaimDay,
                order: Guid.NewGuid().ToString("N"), product: product);
        }

        public bool CanSpendCoins(int amount) => canWrite && amount > 0 && Coins >= amount;

        public bool TrySpendCoins(int amount) => CanSpendCoins(amount)
            && Commit(Coins - amount, state.claims, state.lastClaimDay);

        internal bool HasRecoveryPayment(string id) => !string.IsNullOrEmpty(id) && state.latestRecoveryPayment == id;

        internal bool TrySpendCoinsForRecovery(int amount, string payment) => HasRecoveryPayment(payment) ||
            (CanSpendCoins(amount) && Commit(Coins - amount, state.claims, state.lastClaimDay, payment));

        public int DailyRewardCoins(int day) => Mathf.Clamp(coinsPerRewardDay, 1, int.MaxValue / DailyRewardDays)
            * Mathf.Clamp(day, 1, DailyRewardDays);

        public int DailyRewardsClaimed(long today) =>
            state.claims == DailyRewardDays && today > state.lastClaimDay ? 0 : state.claims;

        public bool HasUnclaimedDailyReward(long today) => dailyRewardsEnabled && today > state.lastClaimDay;

        public bool CanClaimDailyReward(long today) => HasUnclaimedDailyReward(today)
            && CanCreditCoins(DailyRewardCoins(DailyRewardsClaimed(today) + 1));

        public bool TryClaimDailyReward(long today, out int amount)
        {
            amount = 0;
            if (!CanClaimDailyReward(today)) return false;
            int day = DailyRewardsClaimed(today) + 1;
            int reward = DailyRewardCoins(day);
            if (!Commit(Coins + reward, day, today)) return false;
            amount = reward;
            return true;
        }

        private bool Commit(int coins, int claims, long lastClaimDay, string recoveryPayment = null, string[] coinRewards = null,
            CoinUpgrade[] coinUpgrades = null, long? nextRoamingRewardUtc = null,
            string order = null, string product = null)
        {
            var next = new Snapshot
            {
                schemaVersion = SchemaVersion, sequence = state.sequence + 1,
                coins = coins, claims = claims, lastClaimDay = lastClaimDay,
                nextRoamingRewardUtc = nextRoamingRewardUtc ?? state.nextRoamingRewardUtc,
                lastOrder = order ?? state.lastOrder, lastProduct = product ?? state.lastProduct,
                latestRecoveryPayment = recoveryPayment ?? state.latestRecoveryPayment,
                claimedCoinRewards = coinRewards ?? state.claimedCoinRewards,
                coinUpgrades = coinUpgrades ?? state.coinUpgrades
            };
            if (persist)
            {
                try
                {
                    SessionFileStore<Snapshot>.Write(path, next, preservePrimary);
                    preservePrimary = false;
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    // A complete temporary snapshot may already be on disk. Reload before accepting another transaction.
                    canWrite = false;
                    Debug.LogError("[Brototo] Economy could not be saved. Restart to reopen the last complete snapshot. " + error.GetType().Name, this);
                    return false;
                }
            }
            state = next;
            NotifyChanged();
            return true;
        }

        private void NotifyChanged()
        {
            Revision++;
            Changed?.Invoke();
        }

        private static bool IsValid(Snapshot data) => data.schemaVersion is >= 1 and <= SchemaVersion
            && data.sequence >= 0 && data.sequence < long.MaxValue && data.coins >= 0
            && data.nextRoamingRewardUtc >= 0 && data.nextRoamingRewardUtc <= DateTime.MaxValue.Ticks
            && data.claims >= 0 && data.claims <= DailyRewardDays
            && (data.claims == 0 ? data.lastClaimDay == 0 : data.lastClaimDay > 0)
            && ValidCoinRewards(data.claimedCoinRewards) && ValidCoinUpgrades(data.coinUpgrades);

        private static bool ValidCoinUpgrades(CoinUpgrade[] upgrades)
        {
            if (upgrades == null) return true;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CoinUpgrade upgrade in upgrades)
                if (string.IsNullOrWhiteSpace(upgrade.id) || upgrade.level < 2 || !ids.Add(upgrade.id))
                    return false;
            return true;
        }

        private static bool ValidCoinRewards(string[] rewards)
        {
            if (rewards == null) return true;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in rewards)
                if (string.IsNullOrWhiteSpace(id) || !ids.Add(id))
                    return false;
            return true;
        }
    }
}
