using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Brototo.Gameplay;
using Brototo.Movement;
using Brototo.Recording;
using MonsterDigger.Creatures;
using TMPro;
using System.Linq;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    [InitializeOnLoad]
    internal static class MerchantValidation
    {
        private const string Key = "MonsterDigger.MerchantValidation";
        private const string Main = "Assets/MonsterDigger/Scenes/Main.unity";
        private const string Zone = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string Fixture = "Assets/MonsterDigger/Scenes/MerchantValidation.local.unity";
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        private static IEnumerator test;
        private static double deadline, next;
        private static string runtimeError;
        private static bool expectingDiskError;
        private static bool previousRunInBackground;

        static MerchantValidation() => EditorApplication.playModeStateChanged += OnPlayMode;

        [MenuItem("Tools/Monster Digger/Validate Merchant V1")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the validation in Edit Mode.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Fixture) != null)
                throw new InvalidOperationException("The isolated validation scene already exists.");
            Require(AssetDatabase.CopyAsset(Main, Fixture), "Copy Main for validation");
            try
            {
                var scene = EditorSceneManager.OpenScene(Fixture);
                string slot = "merchant-validation-" + Guid.NewGuid().ToString("N");
                SessionState.SetString(Key + ".slot", slot);
                var wallet = Object.FindFirstObjectByType<EconomyState>();
                var exploration = Object.FindFirstObjectByType<GravediggerExploration>();
                SetString(wallet, "saveSlot", slot);
                using (var data = new SerializedObject(exploration))
                {
                    data.FindProperty("persist").boolValue = false;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                using (var recorder = new SerializedObject(Object.FindFirstObjectByType<GameplayRecorder>()))
                {
                    recorder.FindProperty("recordOnPlay").boolValue = false;
                    recorder.ApplyModifiedPropertiesWithoutUndo();
                }
                Require(EditorSceneManager.SaveScene(scene), "Save isolated validation scene");
                SessionState.SetBool(Key, true);
                SessionState.SetString(Key + ".result", "Validation did not complete.");
                EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
                EditorApplication.EnterPlaymode();
            }
            catch
            {
                EditorSceneManager.OpenScene(Main);
                AssetDatabase.DeleteAsset(Fixture);
                throw;
            }
        }

        [MenuItem("Tools/Monster Digger/Compile Android Player scripts")]
        private static void CompileAndroid() => Foundation.FoundationValidation.CheckAndroidPlayerScripts();

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(Key, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                runtimeError = null;
                previousRunInBackground = Application.runInBackground;
                Application.runInBackground = true;
                Application.logMessageReceived += TrackErrors;
                test = Verify();
                next = EditorApplication.timeSinceStartup + 1.25;
                deadline = next + 25;
                EditorApplication.update += Tick;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                string slot = SessionState.GetString(Key + ".slot", string.Empty);
                string result = SessionState.GetString(Key + ".result", "Validation did not complete.");
                SessionState.EraseBool(Key);
                SessionState.EraseString(Key + ".slot");
                SessionState.EraseString(Key + ".result");
                EditorSceneManager.OpenScene(Main);
                AssetDatabase.DeleteAsset(Fixture);
                foreach (string suffix in new[] { "", ".bak", ".tmp" })
                {
                    File.Delete(WalletPath(slot) + suffix);
                    File.Delete(WalletPath(slot + "-legacy") + suffix);
                }
                if (result.Length == 0) Debug.Log("[Merchant V1 validation] PASS");
                else Debug.LogError("[Merchant V1 validation] FAIL: " + result);
            }
        }

        private static void Tick()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.timeSinceStartup < next) return;
            string failure = null;
            try
            {
                UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
                Require(EditorApplication.timeSinceStartup <= deadline, "Validation timed out");
                Require(runtimeError == null, runtimeError);
                if (test.MoveNext())
                {
                    next = EditorApplication.timeSinceStartup + (float)test.Current;
                    return;
                }
            }
            catch (Exception exception)
            {
                failure = exception.InnerException?.Message ?? exception.Message;
            }
            EditorApplication.update -= Tick;
            Application.runInBackground = previousRunInBackground;
            Application.logMessageReceived -= TrackErrors;
            SessionState.SetString(Key + ".result", failure ?? string.Empty);
            EditorApplication.ExitPlaymode();
        }

        private static void TrackErrors(string condition, string stack, LogType type)
        {
            if (expectingDiskError && condition.StartsWith("[Brototo] Economy could not be saved.", StringComparison.Ordinal))
                return;
            if (type is LogType.Exception or LogType.Error or LogType.Assert)
                runtimeError ??= condition;
        }

        private static IEnumerator Verify()
        {
            var wallet = Object.FindFirstObjectByType<EconomyState>();
            var upgrade = Object.FindFirstObjectByType<MerchantUpgrades>();
            var player = Object.FindFirstObjectByType<PlayerMovement>();
            var shop = Object.FindFirstObjectByType<MerchantShop>();
            var exploration = Object.FindFirstObjectByType<GravediggerExploration>();
            var offers = (MerchantUpgrades.Offer[])typeof(MerchantUpgrades).GetField("offers", Instance).GetValue(upgrade);
            Require(offers.Length == 6 && offers.SelectOffer(MerchantUpgrades.Equipment.Shovel).levels[1].price > 0,
                "Six authored catalogue entries");
            var detector = offers.SelectOffer(MerchantUpgrades.Equipment.Detector);
            var shovel = offers.SelectOffer(MerchantUpgrades.Equipment.Shovel);
            var bag = offers.SelectOffer(MerchantUpgrades.Equipment.Bag);
            var boots = offers.SelectOffer(MerchantUpgrades.Equipment.Boots);
            var rare = offers.SelectOffer(MerchantUpgrades.Equipment.RareFinds);
            var command = offers.SelectOffer(MerchantUpgrades.Equipment.Command);
            Require(wallet.Coins == 0 && !Property<bool>(upgrade, "IsUnlocked") &&
                Purchase(upgrade, detector, 1) == "Locked", "New save keeps the shop closed");
            bool Deposit(int quote) => (bool)typeof(MerchantUpgrades).GetMethod("Deposit", Instance)
                .Invoke(upgrade, new object[] { quote });
            var pad = Field<RectTransform>(shop, "accessPad");
            Require(pad.gameObject.activeInHierarchy && MerchantUpgrades.AccessPrice == 10 &&
                !Deposit(10) && Property<int>(upgrade, "AccessRemaining") == 10, "Visible shop pad, empty wallet");
            Require(wallet.TryClaimCoinReward("validation/first-fight", 8) &&
                !Property<bool>(upgrade, "IsUnlocked"), "Fight reward alone does not unlock the shop");
            Require(Deposit(10) && !Deposit(10) && wallet.Coins == 7, "Reject duplicate deposit");
            for (int quote = 9; quote > 2; quote--) Require(Deposit(quote), "Early deposit before Ossia");
            Require(!Deposit(2) && wallet.Coins == 0 && Property<int>(upgrade, "AccessRemaining") == 2,
                "Empty wallet preserves eight deposits");
            var partialWallet = OpenWallet(SessionState.GetString(Key + ".slot", string.Empty));
            Require(partialWallet.Coins == 0 && partialWallet.CoinUpgradeLevel("merchant/access") == 9,
                "Interrupted payment survives reload");
            Object.Destroy(partialWallet.gameObject);
            var pause = Object.FindFirstObjectByType<BackgroundPause>();
            void KeepFocused()
            {
                typeof(BackgroundPause).GetMethod("OnApplicationPause", Instance).Invoke(pause, new object[] { false });
                typeof(BackgroundPause).GetMethod("OnApplicationFocus", Instance).Invoke(pause, new object[] { true });
                // Do not undo the merchant's modal pause if it opened between test ticks.
                if (Time.timeScale <= 0f && !Field<GameObject>(shop, "panel").activeSelf) Time.timeScale = 1f;
            }
            pause.enabled = false;
            KeepFocused();

            var loading = SceneManager.LoadSceneAsync(Zone, LoadSceneMode.Additive);
            while (!loading.isDone) yield return .1f;
            KeepFocused();
            var chest = Object.FindObjectsByType<GuardedCemeteryChest>(FindObjectsSortMode.None)
                .Single(item => Field<string>(item, "rewardId") == MerchantUpgrades.UnlockReceipt);
            typeof(GuardedCemeteryChest).GetMethod("Bind", Instance)
                .Invoke(chest, new object[] { exploration, wallet, wallet.GetComponent<CoinRewardFeedback>() });
            PlacePlayer(player, chest.transform.position + chest.transform.forward * .9f);
            yield return .25f;
            Require(chest.GetComponent<BoxCollider>() is { isTrigger: false }, "The chest blocks movement");
            // Run one chest tick explicitly so the assertion is independent of Game View focus.
            typeof(GuardedCemeteryChest).GetMethod("Tick", Instance).Invoke(chest, new object[] { .016f });
            var stall = Field<Transform>(shop, "stall");
            Require(!Property<bool>(upgrade, "IsUnlocked") && !stall.gameObject.activeSelf &&
                !stall.Find("Shop footprint").gameObject.activeInHierarchy &&
                !Field<Transform>(shop, "labSign").IsChildOf(stall), "The chest alone cannot reveal the shop");
            Require(wallet.Coins == MerchantUpgrades.FirstChestCoins &&
                !wallet.TryClaimCoinReward(MerchantUpgrades.UnlockReceipt, MerchantUpgrades.FirstChestCoins),
                $"The real chest opens once without combat. Balance {wallet.Coins}.");
            Require(Purchase(upgrade, boots, 1) == "Locked", "Advanced equipment waits for the first purchase");
            Require(!Property<bool>(upgrade, "Introduced"), "Merchant presentation waits for a visible visit");

            Transform interaction = Field<Transform>(shop, "interaction");
            Require(Physics.Raycast(interaction.position + Vector3.up, Vector3.down, out var ground, 2f)
                && Mathf.Abs(ground.point.y - interaction.position.y) < .35f, "Ground beneath the merchant");
            typeof(GravediggerExploration).GetMethod("LearnMapPoint", Instance)
                .Invoke(exploration, new object[] { "encounter/skeleton-king/engaged" });
            Require(!Property<bool>(upgrade, "IsUnlocked"), "King encounter grants no access");
            PlacePlayer(player, interaction.position);
            Object.FindFirstObjectByType<PlayerCameraFollow>().SnapToTarget();
            var unloading = SceneManager.UnloadSceneAsync(Zone);
            while (!unloading.isDone) yield return .1f;
            pause.enabled = true;
            KeepFocused();
            var panel = Field<GameObject>(shop, "panel");
            double accessDeadline = EditorApplication.timeSinceStartup + 2.8;
            while (!panel.activeSelf && EditorApplication.timeSinceStartup < accessDeadline)
            {
                yield return .15f;
                KeepFocused();
                typeof(MerchantShop).GetField("sampleAt", Instance).SetValue(shop, 0f);
                typeof(MerchantShop).GetMethod("Update", Instance).Invoke(shop, null);
            }
            Require(!pad.gameObject.activeSelf && !Deposit(1) && wallet.Coins == MerchantUpgrades.FirstChestCoins - 2,
                "Last two gold unlock the shop once");
            Require(stall.gameObject.activeInHierarchy && panel.activeSelf && Mathf.Approximately(Time.timeScale, 0f),
                $"One modal opens. Visible {panel.activeSelf}, time scale {Time.timeScale}, player {player.transform.position}, counter {interaction.position}.");
            var shopView = Field<Camera>(shop, "view");
            var target = Field<Vector3>(shop, "targetPosition");
            double cameraDeadline = EditorApplication.timeSinceStartup + 3.2;
            while (Vector3.Distance(shopView.transform.position, target) > .05f &&
                EditorApplication.timeSinceStartup < cameraDeadline)
            {
                yield return .1f;
                typeof(MerchantShop).GetMethod("LateUpdate", Instance).Invoke(shop, null);
            }
            Require(Vector3.Distance(shopView.transform.position, target) <= .05f, "Shop camera reaches the counter");
            yield return .5f;
            var vendor = Field<Animator>(shop, "vendor");
            Require(vendor.isHuman && vendor.avatar.isValid && vendor.HasState(0, Animator.StringToHash("Base Layer.Dwarf")),
                "Loaded Humanoid avatar and third animation state");
            string captures = Path.Combine("Temp", "merchant-validation");
            Directory.CreateDirectory(captures);
            double greetingDeadline = EditorApplication.timeSinceStartup + 2.4;
            int greeting = Animator.StringToHash("Greeting");
            while (vendor.GetCurrentAnimatorStateInfo(0).shortNameHash != greeting &&
                EditorApplication.timeSinceStartup < greetingDeadline)
            {
                yield return .10f;
                typeof(MerchantShop).GetMethod("TickVendor", Instance).Invoke(shop, new object[] { true, Time.unscaledTime });
                if (vendor.enabled) vendor.Update(.1f);
            }
            bool introduced = Property<bool>(upgrade, "Introduced");
            bool visible = (bool)typeof(MerchantShop).GetMethod("VendorVisible", Instance).Invoke(shop, null);
            Require(introduced && vendor.GetCurrentAnimatorStateInfo(0).shortNameHash == greeting,
                $"First visible welcome plays the supplied salute. Introduced {introduced}, visible {visible}, enabled {vendor.enabled}.");
            ScreenCapture.CaptureScreenshot(Path.Combine(captures, "merchant-first-visit.png"));
            yield return .22f;
            Require(Field<bool>(shop, "highlighted") && Field<global::Outline[]>(shop, "vendorEdges").Length > 0,
                "An affordable upgrade highlights the vendor");
            Require(Field<TMP_Text[]>(shop, "titles").All(t => string.IsNullOrEmpty(t.text)) &&
                Field<TMP_Text>(shop, "extraAlly").text == "+1", "Equipment uses icons and an extra ally badge");
            var buy = Field<Button>(shop, "buy");
            Require(Field<TMP_Text>(shop, "buyLabel").text == detector.levels[1].price.ToString() &&
                Field<Image>(shop, "buyIcon").sprite == Field<Sprite>(shop, "goldIcon") &&
                Field<TMP_Text>(shop, "rarity").text == "Common" &&
                Field<TMP_Text>(shop, "previewLabel").text.EndsWith("Rare", StringComparison.Ordinal),
                "Numeric price with gold icon and visible equipped and next rarities");
            buy.onClick.Invoke();
            buy.onClick.Invoke();
            Require(wallet.CoinUpgradeLevel(detector.id) == 2 &&
                wallet.Coins == MerchantUpgrades.FirstChestCoins - 2 - detector.levels[1].price, "One exact purchase");
            Require(Purchase(upgrade, detector, 1) == "Stale", "Reject the same quoted level after purchase");
            Require(Purchase(upgrade, detector, 2) == "Insufficient", "Reject insufficient balance");
            Require(Mathf.Approximately(Field<float>(exploration, "radarMultiplier"), detector.levels[1].value),
                "Detector updates the effective search radius");
            yield return .83f;
            var categories = Field<Button[]>(shop, "categories");
            foreach (var item in new[] { detector, shovel, bag })
            {
                categories[(int)item.equipment].onClick.Invoke();
                yield return .12f;
                ScreenCapture.CaptureScreenshot(Path.Combine(captures, $"{item.id}-catalogue.png"));
            }

            var close = buy.transform.parent.Find("Close menu").GetComponent<Button>();
            close.onClick.Invoke();
            Require(!Field<GameObject>(shop, "panel").activeSelf && !Field<Canvas>(shop, "panelCanvas").enabled &&
                Field<Canvas>(shop, "worldHud").enabled && Time.timeScale > 0f, "Closing restores the world");

            yield return .3f;
            Require(!panel.activeSelf, "Staying at the counter does not reopen the shop");
            var tap = typeof(CemeteryTapMovement).GetMethod("OnTap", Instance);
            foreach (var point in new[] { vendor.transform.position + Vector3.up * .6f,
                Field<Transform>(shop, "stall").position + Vector3.up })
            {
                Vector2 screen = shopView.WorldToScreenPoint(point);
                tap.Invoke(exploration.GetComponent<CemeteryTapMovement>(), new object[] { screen, screen });
                Require(panel.activeSelf, "Tapping the vendor or stall reopens the shop");
                close.onClick.Invoke();
            }

            // Seed enough isolated gold to exercise every tier in one test; encounter pacing is a separate playtest.
            Require(wallet.TryCreditCoins(1500), "Fund isolated coverage of higher tiers");
            foreach (var offer in new[] { detector, shovel, bag, boots, rare })
            {
                for (int level = wallet.CoinUpgradeLevel(offer.id); level < offer.levels.Length; level++)
                    Require(Purchase(upgrade, offer, level) == "Success", "Purchase tier of " + offer.id);
                Require(Purchase(upgrade, offer, offer.levels.Length) == "Maximum", "Maximum for " + offer.id);
            }
            typeof(MerchantShop).GetMethod("Open", Instance).Invoke(shop, null);
            foreach (var (item, quality, cost) in new[] { (detector, PartRarity.Epic, 50), (rare, PartRarity.Legendary, 100) })
            {
                int index = (int)item.equipment;
                categories[index].onClick.Invoke();
                var part = Field<BodyPartDefinition[]>(shop, "stock")[index];
                Require(part.Rarity == quality && Field<TMP_Text[]>(shop, "titles")[index].text == quality.ToString().ToUpperInvariant() &&
                    Field<TMP_Text>(shop, "buyLabel").text == cost.ToString(), "Fixed rarity and exact price");
                int before = wallet.Coins;
                buy.onClick.Invoke();
                buy.onClick.Invoke();
                Require(wallet.Coins == before - cost && wallet.LastProduct == part.DefinitionId,
                    "Double tap delivers only the quoted item");
                yield return .7f;
            }
            close.onClick.Invoke();
            Require(Purchase(upgrade, command, 1) == "Locked", "Command locked before the play time milestone");
            Require(Property<int>(exploration, "BagCapacity") ==
                Property<int>(exploration, "BaseBagCapacity") + 12, "Bag upgrades the effective carrying cap");
            Require(Mathf.Approximately(player.SpeedMultiplier, boots.levels[^1].value) &&
                Mathf.Approximately(Field<float>(exploration, "digMultiplier"), shovel.levels[^1].value) &&
                Mathf.Approximately(Field<float>(exploration, "rareWeight"), rare.levels[^1].value), "Apply boots, dig and rarity values");
            var equipment = Field<Renderer>(exploration, "equipmentRenderer").sharedMaterials;
            Require(equipment[1] == bag.levels[^1].material && equipment[2] == boots.levels[^1].material,
                "The player equips separate bag and boot materials");

            string slot = SessionState.GetString(Key + ".slot", string.Empty);
            EconomyState reloaded = OpenWallet(slot);
            Require(reloaded.Coins == wallet.Coins && reloaded.CoinUpgradeLevel(detector.id) == 3 &&
                reloaded.CoinUpgradeLevel("merchant/access") == 11 && reloaded.HasClaimedCoinReward(MerchantUpgrades.UnlockReceipt), "Reload the wallet, receipt and tiers together");

            int committed = wallet.Coins;
            string blockingDirectory = WalletPath(slot) + ".tmp";
            Directory.CreateDirectory(blockingDirectory);
            expectingDiskError = true;
            try
            {
                Require(!wallet.TryPurchaseCoinUpgrade("validation/unwritable", 1, 1) &&
                    wallet.Coins == committed && wallet.CoinUpgradeLevel("validation/unwritable") == 1,
                    "Write failure leaves balance and level intact");
            }
            finally
            {
                expectingDiskError = false;
                Directory.Delete(blockingDirectory);
            }
            Require(OpenWallet(slot).Coins == committed, "Last committed balance survives the failed write");

            string legacy = slot + "-legacy";
            WriteLegacyFixture(legacy);
            EconomyState old = OpenWallet(legacy);
            Require(old.Coins == 24 && old.HasClaimedCoinReward(MerchantUpgrades.UnlockReceipt) &&
                old.CoinUpgradeLevel(detector.id) == 1, "Schema 3 keeps its balance and chest receipt");
            Require(old.TryPurchaseCoinUpgrade(detector.id, 1, 24) && old.CoinUpgradeLevel(detector.id) == 2 &&
                old.Coins == 0 && OpenWallet(legacy).CoinUpgradeLevel(detector.id) == 2, "First purchase migrates the legacy wallet");

            KeepFocused();
            Object.FindFirstObjectByType<PlayerCameraFollow>().SnapToTarget();
            yield return .65f;
            var view = Field<Camera>(shop, "view");
            var pose = Field<GravediggerToolPose>(exploration, "tools");
            var skin = Field<Renderer>(exploration, "equipmentRenderer");
            var garments = skin.sharedMaterials;
            var apply = typeof(GravediggerToolPose).GetMethod("ApplyMaterials", Instance);
            var search = typeof(GravediggerToolPose).GetMethod("Search", Instance);
            var dig = typeof(GravediggerToolPose).GetMethod("Dig", Instance);
            Vector3 direction = Vector3.ProjectOnPlane(view.transform.position - player.transform.position, Vector3.up);
            var previewFacing = Quaternion.LookRotation(direction);
            for (int i = 0; i < Mathf.Min(3, detector.levels.Length, shovel.levels.Length, bag.levels.Length); i++)
            {
                apply.Invoke(pose, new object[] { detector.levels[i].material, shovel.levels[i].material });
                garments[1] = bag.levels[i].material;
                skin.sharedMaterials = garments;
                player.transform.rotation = previewFacing * Quaternion.Euler(0, -76f, 0);
                search.Invoke(pose, null);
                yield return .32f;
                ScreenCapture.CaptureScreenshot(Path.Combine(captures, $"game-detector-bag-{i + 1}.png"));
                yield return .16f;
                player.transform.rotation = previewFacing * Quaternion.Euler(0, 40f, 0);
                dig.Invoke(pose, new object[] { player.transform.position + player.transform.forward * .72f, .22f });
                yield return .32f;
                ScreenCapture.CaptureScreenshot(Path.Combine(captures, $"game-shovel-{i + 1}.png"));
                yield return .16f;
            }
        }

        private static MerchantUpgrades.Offer SelectOffer(this MerchantUpgrades.Offer[] offers, MerchantUpgrades.Equipment item)
            => offers[(int)item];

        private static string Purchase(MerchantUpgrades service, MerchantUpgrades.Offer offer, int level)
            => typeof(MerchantUpgrades).GetMethod("TryPurchase", Instance).Invoke(service, new object[] { offer, level }).ToString();

        private static T Field<T>(object instance, string name) =>
            (T)instance.GetType().GetField(name, Instance).GetValue(instance);

        private static T Property<T>(object instance, string name) =>
            (T)instance.GetType().GetProperty(name, Instance).GetValue(instance);

        private static void PlacePlayer(PlayerMovement player, Vector3 point)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = point;
            controller.enabled = true;
            player.StopMotion();
        }

        private static EconomyState OpenWallet(string slot)
        {
            var gameObject = new GameObject("Validation reload");
            gameObject.SetActive(false);
            var wallet = gameObject.AddComponent<EconomyState>();
            using var data = new SerializedObject(wallet);
            data.FindProperty("persist").boolValue = true;
            data.FindProperty("saveSlot").stringValue = slot;
            data.ApplyModifiedPropertiesWithoutUndo();
            gameObject.SetActive(true);
            return wallet;
        }

        [Serializable]
        private sealed class Envelope
        {
            public int formatVersion = 1;
            public string payload;
            public string checksum;
        }

        private static void WriteLegacyFixture(string slot)
        {
            string path = WalletPath(slot);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string payload = "{\"schemaVersion\":3,\"sequence\":1,\"coins\":24,\"claims\":0,\"lastClaimDay\":0," +
                "\"claimedCoinRewards\":[\"" + MerchantUpgrades.UnlockReceipt + "\"]}";
            using var sha = SHA256.Create();
            string checksum = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)));
            File.WriteAllText(path, JsonUtility.ToJson(new Envelope { payload = payload, checksum = checksum }));
        }

        private static void SetString(Object target, string field, string value)
        {
            using var data = new SerializedObject(target);
            data.FindProperty(field).stringValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string WalletPath(string slot) =>
            Path.Combine(Application.persistentDataPath, "Brototo", slot + ".json");

        private static void Require(bool condition, string context)
        {
            if (!condition) throw new InvalidOperationException(context);
        }
    }
}
