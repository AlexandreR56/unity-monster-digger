using System;
using Brototo.Gameplay;
using UnityEngine;
using MonsterDigger.Creatures;

namespace MonsterDigger.Exploration
{
    [DefaultExecutionOrder(-50)]
    [DisallowMultipleComponent]
    public sealed class MerchantUpgrades : MonoBehaviour
    {
        public const string UnlockReceipt = "zone02/guarded-chest";
        public const int FirstChestCoins = 75;
        public const int AccessPrice = 10;
        private const string AccessId = "merchant/access";
        private const string ReturnReceipt = "merchant/king-return";
        private const string IntroductionReceipt = "merchant/introduced";

        public enum Equipment { Detector, Shovel, Bag, Boots, RareFinds, Command }
        public enum EquipmentRarity { ByLevel, Common, Rare, Epic, Legendary }
        internal enum Purchase { Success, Locked, Maximum, Insufficient, Stale, SaveFailed }

        [Serializable]
        public sealed class Level
        {
            [Min(0)] public int price;
            [Min(0)] public float value;
            public Material material;
            public EquipmentRarity rarity;

            internal EquipmentRarity RarityAt(int level) => rarity == EquipmentRarity.ByLevel
                ? (EquipmentRarity)Mathf.Clamp(level, 1, (int)EquipmentRarity.Legendary) : rarity;

            public Level(int price, float value)
            {
                this.price = price;
                this.value = value;
            }
        }

        [Serializable]
        public sealed class Offer
        {
            public Equipment equipment;
            public string id;
            public string french;
            public string english;
            public Sprite icon;
            public Level[] levels;

            public Offer(Equipment equipment, string id, string french, string english, params Level[] levels)
            {
                this.equipment = equipment;
                this.id = id;
                this.french = french;
                this.english = english;
                this.levels = levels;
            }
        }

        [SerializeField] private EconomyState wallet;
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private Offer[] offers =
        {
            new(Equipment.Detector, "detector_range", "Détecteur", "Detector",
                new(0, 1f), new(35, 1.20f), new(85, 1.50f)),
            new(Equipment.Shovel, "shovel_speed", "Pelle", "Shovel",
                new(0, 1f), new(35, .85f), new(85, .70f)),
            new(Equipment.Bag, "bag_capacity", "Sac", "Bag",
                new(0, 0), new(45, 4), new(105, 8), new(145, 12)),
            new(Equipment.Boots, "move_speed", "Bottes", "Boots",
                new(0, 1f), new(55, 1.08f), new(125, 1.16f)),
            new(Equipment.RareFinds, "detector_quality", "Fouilles rares", "Rare finds",
                new(0, 1f), new(50, 1.20f), new(115, 1.45f)),
            CommandOffer()
        };

        internal event Action Changed;
        internal event Action Unlocked;
        public static Offer CommandOffer() => new(Equipment.Command, "army_slots", "Commandement", "Command",
            new(0, 0), new(45, 1), new(70, 2), new(105, 3), new(145, 4), new(200, 5));

        // Keep paid 7/8-slot upgrades from the previous three-level catalogue.
        private int LegacyCredit(Offer offer)
        {
            if (offer.equipment != Equipment.Command) return 0;
            int old = wallet.CoinUpgradeLevel("army_capacity");
            return old > 1 ? Mathf.Min(5, old + 2) : 0;
        }

        internal Offer[] Offers => offers;
        internal int Coins => wallet.Coins;
        // Each level above one is a committed deposit, as on the Ignis bridge.
        internal int AccessRemaining => Mathf.Max(0, AccessPrice - (wallet.CoinUpgradeLevel(AccessId) - 1));
        internal bool IsUnlocked => AccessRemaining == 0 || wallet.HasClaimedCoinReward(ReturnReceipt) ||
            Introduced || HasFirstPurchase;

        internal bool Deposit(int remaining)
        {
            if (!valid || IsUnlocked || remaining != AccessRemaining ||
                !wallet.TryPurchaseCoinUpgrade(AccessId, AccessPrice - remaining + 1, 1)) return false;
            if (remaining == 1)
                exploration.Analytics?.Track("merchant_purchase", ("item", AccessId), ("kind", "access"), ("price", AccessPrice));
            return true;
        }

        internal bool Introduced => wallet.HasClaimedCoinReward(IntroductionReceipt);
        internal bool MarkIntroduced() => wallet.TryRecordMilestone(IntroductionReceipt);
        private bool wasUnlocked;
        private bool valid;

        private void Start()
        {
            valid = ValidateCatalogue();
            if (!valid)
                Debug.LogError("[Monster Digger] Invalid merchant catalogue.", this);
            wasUnlocked = IsUnlocked;
            ApplyEquipment();
            wallet.Changed += OnWalletChanged;
        }

        private void OnDestroy()
        {
            if (wallet != null)
                wallet.Changed -= OnWalletChanged;
        }

        private bool ValidateCatalogue()
        {
            if (offers == null || offers.Length != Enum.GetValues(typeof(Equipment)).Length) return false;
            for (int i = 0; i < offers.Length; i++)
            {
                var offer = offers[i];
                if (offer == null || string.IsNullOrWhiteSpace(offer.id) || offer.equipment != (Equipment)i ||
                    offer.levels == null || offer.levels.Length < 2) return false;
                for (int j = 0; j < i; j++)
                    if (offers[j].id == offer.id) return false;
                foreach (Level level in offer.levels)
                    if (level == null || level.price < 0 || !float.IsFinite(level.value) ||
                        level.value < 0f || (offer.equipment != Equipment.Bag && offer.equipment != Equipment.Command &&
                        level.value <= 0f)) return false;
            }
            return true;
        }

        internal int Current(Offer offer) => Mathf.Min(wallet.CoinUpgradeLevel(offer.id) + LegacyCredit(offer), offer.levels.Length);
        internal Level Tier(Offer offer, int level) => offer.levels[level - 1];
        internal Level Next(Offer offer) => Current(offer) < offer.levels.Length ? Tier(offer, Current(offer) + 1) : null;

        internal bool IsAvailable(Offer offer) => IsUnlocked && (offer.equipment switch
        {
            Equipment.Command => WaitMinutes(offer) == 0,
            Equipment.Boots or Equipment.RareFinds => HasFirstPurchase,
            _ => true
        });

        internal int WaitMinutes(Offer offer)
        {
            if (offer.equipment != Equipment.Command || Next(offer) == null) return 0;
            return Mathf.Max(0, Mathf.CeilToInt((Current(offer) switch { 1 => 15f, 2 => 35f, 3 => 65f, 4 => 110f, _ => 180f }) - exploration.ActiveSeconds / 60f));
        }

        internal bool HasFirstPurchase => valid &&
            (Current(offers[(int)Equipment.Detector]) > 1 || Current(offers[(int)Equipment.Shovel]) > 1 ||
             Current(offers[(int)Equipment.Bag]) > 1);

        internal Purchase TryPurchase(Offer offer, int expectedLevel)
        {
            if (!valid || Array.IndexOf(offers, offer) < 0 || !IsAvailable(offer)) return Purchase.Locked;
            int current = Current(offer);
            if (current != expectedLevel) return Purchase.Stale;
            Level next = Next(offer);
            if (next == null) return Purchase.Maximum;
            if (Coins < next.price) return Purchase.Insufficient;
            if (!wallet.TryPurchaseCoinUpgrade(offer.id, current - LegacyCredit(offer), next.price)) return Purchase.SaveFailed;
            exploration.Analytics?.Track("merchant_purchase", ("item", offer.id), ("kind", "upgrade"), ("price", next.price));
            return Purchase.Success;
        }

        internal const int EpicPrice = 50, LegendaryPrice = 100;
        internal string LastOrder => wallet.LastOrder;
        internal bool DeliverPaidPart() => exploration.DeliverOrder(wallet.LastOrder, wallet.LastProduct);

        internal const int VideoGold = 50;
        internal bool CanEarnGold => wallet.CanCreditCoins(VideoGold);
        internal bool EarnGold() => wallet.TryCreditCoins(VideoGold);

        internal static PartRarity PartQuality(Offer offer) =>
            offer.equipment is Equipment.RareFinds or Equipment.Command ? PartRarity.Legendary : PartRarity.Epic;
        internal static int PartPrice(Offer offer) => PartQuality(offer) == PartRarity.Epic ? EpicPrice : LegendaryPrice;

        internal Purchase BuyPart(Offer offer, BodyPartDefinition source, string quotedOrder)
        {
            if (!valid || Array.IndexOf(offers, offer) < 0 || !IsAvailable(offer) || Next(offer) != null ||
                source == null || source.Rarity != PartQuality(offer) || !exploration.CanReceiveParts)
                return Purchase.Locked;
            if (quotedOrder != wallet.LastOrder || !DeliverPaidPart()) return Purchase.Stale;
            int price = PartPrice(offer);
            if (Coins < price) return Purchase.Insufficient;
            string product = source.DefinitionId;
            if (exploration.Definition(product) == null ||
                !wallet.TryBuyItem(product, price, exploration.DeliveredOrder)) return Purchase.SaveFailed;
            exploration.Analytics?.Track("merchant_purchase", ("item", source.Slot), ("kind", "part"),
                ("rarity", source.Rarity), ("price", price));
            return DeliverPaidPart() ? Purchase.Success : Purchase.SaveFailed;
        }

        internal string Stat(Offer offer, Level level)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            return offer.equipment switch
            {
                Equipment.Detector => (exploration.BaseRadarRange * level.value).ToString("0.00", culture) + " m",
                Equipment.Shovel => (exploration.BaseDigDuration * level.value).ToString("0.00", culture) + " s",
                Equipment.Bag => exploration.BagCapacityAtTier(Mathf.RoundToInt(level.value)).ToString(culture),
                Equipment.Boots => (level.value * 100f).ToString("0", culture) + " %",
                Equipment.RareFinds => "×" + level.value.ToString("0.00", culture),
                Equipment.Command => (3 + Mathf.RoundToInt(level.value)).ToString(culture),
                _ => "—"
            };
        }

        private void OnWalletChanged()
        {
            ApplyEquipment();
            bool unlocked = IsUnlocked;
            if (unlocked && !wasUnlocked)
            {
                wasUnlocked = true;
                Unlocked?.Invoke();
            }
            Changed?.Invoke();
        }

        private void ApplyEquipment()
        {
            if (!valid) return;
            Level CurrentTier(Equipment item)
            {
                Offer offer = offers[(int)item];
                return Tier(offer, Current(offer));
            }
            Level detector = CurrentTier(Equipment.Detector);
            Level shovel = CurrentTier(Equipment.Shovel);
            Level bag = CurrentTier(Equipment.Bag);
            Level boots = CurrentTier(Equipment.Boots);
            exploration.ArmyLimit = 3 + Mathf.RoundToInt(CurrentTier(Equipment.Command).value);
            exploration.ApplyEquipment(detector.value, shovel.value, Mathf.RoundToInt(bag.value), boots.value,
                CurrentTier(Equipment.RareFinds).value, detector.material, shovel.material, bag.material, boots.material);
        }
    }
}
