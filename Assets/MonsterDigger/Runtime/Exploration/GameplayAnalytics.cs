using System;
using System.Collections.Generic;
using System.Globalization;
using Brototo.Gameplay;
using ByteBrewSDK;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    // One instance per Main scene. Analytics never owns gameplay receipts or rewards.
    internal sealed class GameplayAnalytics
    {
        private const string Key = "MonsterDigger.Analytics.v1";
        [Serializable]
        private sealed class Checkpoint
        {
            public int launch, created, zone, army, gold, seconds;
            public string action, screen, state, placement;
            public int duringAd;
        }

        private readonly GravediggerExploration game;
        private readonly EconomyState wallet;
        private readonly Checkpoint current = new();
        private int balance;
        private float nextSave;
        private double lastAdClose = -1;
        private bool paused, adActive, moved;
        private string lastPlacement = "none";
        private string lastFormat;
        private float foregroundAfterAd;
        private bool waitingAfterAd;

        internal GameplayAnalytics(GravediggerExploration game, EconomyState wallet)
        {
            this.game = game;
            this.wallet = wallet;
            balance = wallet != null ? wallet.Coins : 0;
            Checkpoint previous = null;
            try
            {
                if (PlayerPrefs.HasKey(Key)) previous = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(Key));
            }
            catch (Exception) { Debug.LogWarning("[MD Analytics] Could not read checkpoint."); }
            current.launch = (previous?.launch ?? 0) + 1;
            current.created = previous?.created ?? 0;
            current.screen = "world";
            current.state = "playing";
            current.placement = "none";
            Track("game_start");
            if (previous != null)
                Send("previous_checkpoint", previous, ("last_action", previous.action), ("state", previous.state),
                    ("placement", previous.placement), ("created", previous.created), ("during_ad", previous.duringAd));
            Save();
            if (wallet != null) wallet.Changed += BalanceChanged;
        }

        internal static void Reset() => PlayerPrefs.DeleteKey(Key);

        internal void Dispose()
        {
            if (wallet != null) wallet.Changed -= BalanceChanged;
        }

        internal void Tick(bool moving)
        {
            if (!moved && moving)
            {
                moved = true;
                Track("movement_started");
            }
            if (paused) return;
            if (waitingAfterAd && Application.isFocused)
            {
                foregroundAfterAd += Mathf.Min(Time.unscaledDeltaTime, .25f);
                if (foregroundAfterAd >= 10f)
                {
                    waitingAfterAd = false;
                    Refresh();
                    Send("ad_followup", current, ("placement", lastPlacement), ("format", lastFormat));
                }
            }
            if (Time.unscaledTime < nextSave) return;
#if UNITY_ANDROID && DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (!ByteBrew.IsByteBrewInitialized())
                Debug.LogWarning("[MD Analytics] No ByteBrew initialization callback yet. Check Android settings and connection.");
#endif
            Save();
        }

        private void BalanceChanged()
        {
            int change = wallet.Coins - balance;
            balance = wallet.Coins;
            if (change != 0) Track("gold_changed", ("direction", change > 0 ? "gain" : "spend"), ("amount", Math.Abs(change)));
        }

        internal void Screen(string screen)
        {
            if (current.screen == screen) return;
            current.screen = screen;
            Track("screen_open", ("page", screen));
        }

        internal void Created(int power, int parts, string highestRarity)
        {
            Track("monster_created", ("monster_index", ++current.created), ("power", power),
                ("parts", parts), ("highest_rarity", highestRarity));
            Save();
        }

        internal void Pause(bool value)
        {
            if (paused == value) return;
            paused = value;
            Refresh();
            Send(value ? "app_background" : "app_resume", current, ("last_action", current.action),
                ("created", current.created), ("during_ad", adActive ? 1 : 0), ("placement", lastPlacement),
                ("since_ad_s", lastAdClose < 0 ? "none" : ((int)(Time.realtimeSinceStartupAsDouble - lastAdClose)).ToString()));
            Save();
        }

        internal void Offer(string placement, bool ready) =>
            Track("ad_offer", ("placement", placement), ("ready", ready ? 1 : 0), ("format", "rewarded"));

        internal void Ad(string stage, string placement, bool rewarded, MaxSdk.AdInfo info)
        {
            string format = rewarded ? "rewarded" : "interstitial";
            if (stage == "request")
            {
                adActive = true;
                lastPlacement = placement;
                lastFormat = format;
                waitingAfterAd = false;
                lastAdClose = -1;
            }
            if (stage == "closed" || stage == "display_failed" || stage == "timeout" || stage == "exception")
            {
                adActive = false;
                if (stage == "closed")
                {
                    lastAdClose = Time.realtimeSinceStartupAsDouble;
                    foregroundAfterAd = 0;
                    waitingAfterAd = true;
                }
            }
            if (stage == "revenue")
            {
                if (info == null || !(info.Revenue >= 0) || double.IsInfinity(info.Revenue)) return;
                // MAX reports USD. Only this callback feeds ByteBrew monetization.
                try
                {
#if UNITY_ANDROID && !UNITY_EDITOR
                    // SDK 0.2.4 serializes the revenue decimal with the current culture.
                    var culture = CultureInfo.CurrentCulture;
                    try
                    {
                        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                        ByteBrew.TrackAdEvent(rewarded ? ByteBrewAdTypes.Reward : ByteBrewAdTypes.Interstitial,
                            info.NetworkName ?? "MAX", info.AdUnitIdentifier, Clean(placement), info.Revenue);
                    }
                    finally { CultureInfo.CurrentCulture = culture; }
#endif
                    Refresh();
                    Send("ad_revenue", current, ("placement", placement), ("format", format),
                        ("usd_micros", Math.Round(info.Revenue * 1000000d)), ("network", info.NetworkName));
                }
                catch (Exception) { Debug.LogWarning("[MD Analytics] Ad revenue unavailable."); }
                return;
            }
            Track("ad_" + stage, ("placement", placement), ("format", format));
        }

        internal void Track(string name, params (string key, object value)[] fields)
        {
            current.action = name;
            Refresh();
            Send(name, current, fields);
        }

        private void Refresh()
        {
            current.zone = game.ZoneNumber;
            current.army = game.Monsters.Count;
            current.gold = balance;
            current.seconds = (int)game.ActiveSeconds;
            current.state = paused ? "background" : "playing";
            current.placement = lastPlacement;
            current.duringAd = adActive ? 1 : 0;
        }

        private void Save()
        {
            nextSave = Time.unscaledTime + 30f;
            Refresh();
            try
            {
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(current));
                PlayerPrefs.Save();
            }
            catch (Exception) { Debug.LogWarning("[MD Analytics] Checkpoint unavailable."); }
        }

        private static string Clean(string value)
        {
            if (string.IsNullOrEmpty(value)) return "none";
            char[] chars = null;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '_' || c >= '0' && c <= '9' || c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z') continue;
                chars ??= value.ToCharArray();
                chars[i] = '_';
            }
            return chars == null ? value : new string(chars);
        }

        private static void Send(string name, Checkpoint point, params (string key, object value)[] fields)
        {
            try
            {
                var data = new Dictionary<string, string>
                {
                    ["launch"] = point.launch.ToString(), ["zone"] = point.zone.ToString(),
                    ["army_size"] = point.army.ToString(), ["gold"] = point.gold.ToString(),
                    ["active_s"] = point.seconds.ToString(), ["screen"] = point.screen
                };
                foreach (var field in fields)
                    data[field.key] = Clean(Convert.ToString(field.value, CultureInfo.InvariantCulture));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log($"[MD Analytics] {name} {string.Join(" ", data)}");
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
                ByteBrew.NewCustomEvent(name, data);
#endif
            }
            catch (Exception) { Debug.LogWarning($"[MD Analytics] Could not send {name}."); }
        }
    }
}
