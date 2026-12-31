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
            public int duringAd, sessionSeconds;
            public long baselineDay, playedDay;
            public string variant, version, cohort;
        }

        private readonly GravediggerExploration game;
        private readonly EconomyState wallet;
        private readonly Checkpoint current = new();
        private int balance;
        private float nextSave, sessionTime;
        internal bool InAd => adActive;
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
            current.baselineDay = previous?.baselineDay > 0 ? previous.baselineDay : EconomyState.TodayUtc;
            current.cohort = previous?.cohort ?? (previous == null && !game.GateOpened ? "new" : "existing");
            current.playedDay = previous?.playedDay ?? 0;
            current.variant = game.JourneyName;
            current.version = Application.version;
            current.launch = (previous?.launch ?? 0) + 1;
            current.created = previous?.created ?? 0;
            current.screen = "world";
            current.state = "playing";
            current.placement = "none";
            Track("game_start", ("day_index", EconomyState.TodayUtc - current.baselineDay));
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
            if (paused) return;
            if (Application.isFocused && !adActive && Time.timeScale > 0)
            {
                sessionTime += Mathf.Min(Time.unscaledDeltaTime, .25f);
                if (moving) RecordPlayDay();
            }
            if (!moved && moving)
            {
                moved = true;
                Track("movement_started");
            }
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

        private void RecordPlayDay()
        {
            long today = EconomyState.TodayUtc;
            if (today <= current.playedDay || today < current.baselineDay) return;
            current.playedDay = today;
            Refresh();
            Send("play_day", current, ("day_index", today - current.baselineDay));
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
                ("day_index", EconomyState.TodayUtc - current.baselineDay),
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
            if (name is "dig_complete" or "assembly_changed" or "monster_created") RecordPlayDay();
            current.action = name;
            Refresh();
            Send(name, current, fields);
        }

        private void Refresh()
        {
            current.sessionSeconds = (int)sessionTime;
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
                    ["variant"] = point.variant ?? "previous", ["version"] = point.version ?? "previous",
                    ["cohort"] = point.cohort ?? "existing", ["launch_s"] = point.sessionSeconds.ToString(),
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
