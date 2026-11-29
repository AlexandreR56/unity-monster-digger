using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Brototo.Gameplay;
using Brototo.Monetization;
using Brototo.Movement;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MonsterDigger.Foundation
{
    [InitializeOnLoad]
    public static class FoundationValidation
    {
        private const string ActiveKey = "MonsterDigger.FoundationValidation";
        private const string ResultKey = ActiveKey + ".result";
        private const string ExitKey = ActiveKey + ".batch";
        private const string TestScene = "Assets/MonsterDigger/Scenes/FoundationValidation.local.unity";
        private const string SoundKey = "Brototo.Audio.SoundEffectsVolume";
        private static IEnumerator check;
        private static double deadline;
        private static string error;
        private static Touchscreen touch;
        private static Keyboard keyboard;
        private static string snapshotPath;
        private static bool hadSoundKey;
        private static int savedSound;
        private static InputSettings.BackgroundBehavior previousInputFocusBehavior;
        private static InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;

        static FoundationValidation()
        {
            EditorApplication.playModeStateChanged += OnModeChanged;
        }

        public static void RunBatch()
        {
            // ExecuteMethod runs during editor initialization. Enter Play once the editor is idle.
            double readyAt = EditorApplication.timeSinceStartup + 1.5;
            EditorApplication.update += StartAfterStartup;
            void StartAfterStartup()
            {
                if (EditorApplication.timeSinceStartup < readyAt || EditorApplication.isUpdating || EditorApplication.isCompiling)
                    return;
                EditorApplication.update -= StartAfterStartup;
                try { Run(); }
                catch (Exception failure)
                {
                    Debug.LogException(failure);
                    EditorApplication.Exit(1);
                }
            }
        }

        [MenuItem("Tools/Monster Digger/Validate foundation")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before starting the validation.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            error = null;
            var scene = EditorSceneManager.OpenScene(FoundationScene.ScenePath, OpenSceneMode.Single);
            ValidateAssets(scene.GetRootGameObjects());
            Require(EditorBuildSettings.scenes.Length > 0 && EditorBuildSettings.scenes[0].enabled
                && EditorBuildSettings.scenes[0].path == MonsterDigger.Editor.CemeteryGroundAuthoring.ScenePath, "Exploration entry scene");
            foreach (var setting in Resources.LoadAll<EverMakerSDK.EverMakerSettings>(""))
            {
                Require(string.IsNullOrEmpty(setting.androidBannerAdunit) &&
                        string.IsNullOrEmpty(setting.androidInterstitialAdunit) &&
                        string.IsNullOrEmpty(setting.androidRewardedAdunit) &&
                        string.IsNullOrEmpty(setting.iosBannerAdunit) &&
                        string.IsNullOrEmpty(setting.iosInterstitialAdunit) &&
                        string.IsNullOrEmpty(setting.iosRewardedAdunit) &&
                        string.IsNullOrEmpty(setting.androidMmpKey) &&
                        string.IsNullOrEmpty(setting.iosMmpKey), "Publisher configuration is empty");
            }
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(ExitKey, Application.isBatchMode);
            SessionState.SetString(ResultKey, "Play Mode did not report a result.");
            // Use the authored scene with an isolated wallet and leave the normal scene untouched.
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScene) != null) AssetDatabase.DeleteAsset(TestScene);
            Require(AssetDatabase.CopyAsset(FoundationScene.ScenePath, TestScene), "Copy scene for isolated validation");
            var testScene = EditorSceneManager.OpenScene(TestScene, OpenSceneMode.Single);
            FoundationScene.Set(Object.FindFirstObjectByType<EconomyState>(), "persist", false);
            Require(EditorSceneManager.SaveScene(testScene), "Save isolated validation scene");
            EditorApplication.EnterPlaymode();
        }

        public static void CheckEditor()
        {
            var scene = EditorSceneManager.OpenScene(FoundationScene.ScenePath, OpenSceneMode.Single);
            ValidateAssets(scene.GetRootGameObjects());
            Debug.Log($"[Foundation validation] Scripts compiled for {EditorUserBuildSettings.activeBuildTarget}.");
        }

        public static void CheckAndroidPlayerScripts()
        {
            Require(EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android, "Select the Android target");
            var settings = new ScriptCompilationSettings
            {
                group = BuildTargetGroup.Android,
                target = BuildTarget.Android,
                options = ScriptCompilationOptions.None
            };
            CompileAndroid(settings, "Library/FoundationAndroidScripts");
            settings.extraScriptingDefines = new[] { "BROTOTO_ENABLE_EVERMAKER" };
            CompileAndroid(settings, "Library/FoundationAndroidScriptsEverMaker");
        }

        private static void CompileAndroid(ScriptCompilationSettings settings, string folder)
        {
            Directory.CreateDirectory(folder);
            var result = PlayerBuildInterface.CompilePlayerScripts(settings, folder);
            using var typeDatabase = result.typeDB;
            Require(result.assemblies?.Any(assembly => assembly.EndsWith("Assembly-CSharp.dll", StringComparison.Ordinal)) == true,
                "Android player script compiler produced the game assembly");
            Debug.Log($"[Foundation validation] Android player scripts compiled to {folder}.");
        }

        // Run with a copied ARP output below Assets while validating the 3D toolchain.
        public static void ValidateRigFixture()
        {
            const string path = "Assets/TemporaryRigCheck/DinosaurHumanoid.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Require(importer != null, "FBX importer");
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().Single();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            Require(avatar.isValid && avatar.isHuman, "Valid Humanoid avatar");
            Require(skin != null && skin.sharedMesh != null && skin.bones.Length > 20, "Skinned FBX with bones");
            int triangles = skin.sharedMesh.triangles.Length / 3;
            Require(triangles >= 4900 && triangles <= 5100, "Mobile triangle count");
            Debug.Log($"[Foundation validation] ARP FBX imported as a valid Humanoid avatar. {triangles} triangles, {skin.bones.Length} bones.");
        }

        private static void ValidateAssets(IEnumerable<GameObject> roots)
        {
            foreach (var root in roots) ValidateTree(root);
            var paths = new[] { "Assets/Brototo", "Assets/MonsterDigger", "Assets/EverMakerSDK", "Assets/MaxSdk/Prefabs" };
            var prefabs = AssetDatabase.FindAssets("t:Prefab", paths).Select(AssetDatabase.GUIDToAssetPath);
            foreach (string path in prefabs)
                ValidateTree(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var repaired = new[] { "66b0f6b5784b6af4b99387492f09317e", "c5e98e401437c5d4a9ead2340175fc52" };
            foreach (string guid in repaired)
                ValidateTree(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
            Debug.Log("[Foundation validation] Scene and framework prefabs: no missing components or serialized object references.");
        }

        private static void ValidateTree(GameObject root)
        {
            Require(root != null, "Prefab loads");
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
            {
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0,
                    "Missing script on " + node.name);
                foreach (var component in node.GetComponents<Component>())
                {
                    using var serialized = new SerializedObject(component);
                    var property = serialized.GetIterator();
                    while (property.Next(true))
                        Require(property.propertyType != SerializedPropertyType.ObjectReference ||
                                property.objectReferenceValue != null || property.objectReferenceEntityIdValue == default,
                            $"Broken reference on {node.name}.{property.propertyPath}");
                }
            }
        }

        private static void OnModeChanged(PlayModeStateChange change)
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                hadSoundKey = PlayerPrefs.HasKey(SoundKey);
                savedSound = PlayerPrefs.GetInt(SoundKey, 5);
                previousInputFocusBehavior = InputSystem.settings.backgroundBehavior;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                Application.logMessageReceived += TrackRuntimeError;
                check = Play();
                deadline = EditorApplication.timeSinceStartup + 45;
                EditorApplication.update += Tick;
            }
            else if (change == PlayModeStateChange.EnteredEditMode)
            {
                bool exit = SessionState.GetBool(ExitKey, false);
                string result = SessionState.GetString(ResultKey, "No result");
                SessionState.EraseBool(ActiveKey);
                SessionState.EraseBool(ExitKey);
                SessionState.EraseString(ResultKey);
                EditorSceneManager.OpenScene(FoundationScene.ScenePath, OpenSceneMode.Single);
                AssetDatabase.DeleteAsset(TestScene);
                if (result.Length == 0) Debug.Log("[Foundation validation] PASS");
                else Debug.LogError("[Foundation validation] FAIL: " + result);
                if (exit) EditorApplication.Exit(result.Length == 0 ? 0 : 1);
            }
        }

        private static void TrackRuntimeError(string condition, string stackTrace, LogType type)
        {
            if (type is LogType.Error or LogType.Assert or LogType.Exception)
                error ??= condition + "\n" + stackTrace;
        }

        private static void Tick()
        {
            try
            {
                if (error != null) throw new InvalidOperationException(error);
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Play Mode validation exceeded 45 seconds.");
                if (check.MoveNext()) return;
            }
            catch (Exception failure)
            {
                error = failure.ToString();
            }

            EditorApplication.update -= Tick;
            Application.logMessageReceived -= TrackRuntimeError;
            if (touch != null) InputSystem.RemoveDevice(touch);
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = previousInputFocusBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            if (hadSoundKey) PlayerPrefs.SetInt(SoundKey, savedSound);
            else PlayerPrefs.DeleteKey(SoundKey);
            PlayerPrefs.Save();
            if (snapshotPath != null)
                foreach (string suffix in new[] { "", ".bak", ".tmp" })
                    File.Delete(snapshotPath + suffix);
            SessionState.SetString(ResultKey, error ?? "");
            error = null;
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerator Play()
        {
            var economy = Object.FindFirstObjectByType<EconomyState>();
            var pause = Object.FindFirstObjectByType<BackgroundPause>();
            var motor = Object.FindFirstObjectByType<PlayerMovement>();
            var joystick = Object.FindFirstObjectByType<FloatingJoystick>();
            var animation = motor.GetComponentInChildren<Animator>();
            var coins = Object.FindFirstObjectByType<CoinRewardFeedback>();
            pause.SendMessage("OnApplicationFocus", true);
            EventSystem.current.SendMessage("OnApplicationFocus", true);
            yield return null;
            Require(economy.Coins == 0 && !economy.TrySpendCoins(1), "Wallet denies insufficient funds");
            Require(!economy.TryCreditCoins(0) && !economy.TrySpendCoins(-1), "Wallet rejects invalid amounts");

            var point = Screen.safeArea.center;
            float reach = Mathf.Min(Screen.height, Screen.width) * .28f;
            touch = InputSystem.AddDevice<Touchscreen>();
            SendTouch(1, UnityEngine.InputSystem.TouchPhase.Began, point);
            double until = Now + .12;
            while (Now < until) yield return null;
            var images = joystick.GetComponentsInChildren<Image>(true);
            if (!images.Single(image => image.name == "Handle").enabled)
            {
                var eventSystem = EventSystem.current;
                var pointer = new PointerEventData(eventSystem) { position = point };
                var results = new List<RaycastResult>();
                eventSystem.RaycastAll(pointer, results);
                var module = eventSystem.currentInputModule as UnityEngine.InputSystem.UI.InputSystemUIInputModule;
                throw new InvalidOperationException($"Touch at {point}, safe area {Screen.safeArea}, focus {Application.isFocused}, "
                    + $"device press {touch.primaryTouch.press.isPressed}, pointer {joystick.HasPointer}; "
                    + $"module: {module}, click controls: {module?.leftClick.action.controls.Count}; "
                    + $"raycasts: {string.Join(", ", results.Select(result => result.gameObject.name))}");
            }
            SendTouch(2, UnityEngine.InputSystem.TouchPhase.Began, point + Vector2.left * 12);
            SendTouch(2, UnityEngine.InputSystem.TouchPhase.Moved, point + Vector2.left * reach);
            until = Now + .12;
            while (Now < until) yield return null;
            Require(joystick.Value.sqrMagnitude < .03f, "Second finger cannot steer");
            var origin = motor.transform.position;
            var cameraStart = Camera.main.transform.position;
            SendTouch(1, UnityEngine.InputSystem.TouchPhase.Moved, point + Vector2.up * reach);
            until = Now + .55;
            while (Now < until) yield return null;
            Require(motor.transform.position.z > origin.z + .45f && motor.Speed > 2.5f, "Touch-driven forward run");
            Require(Camera.main.transform.position.z > cameraStart.z + .2f, "Camera follows");
            Require(animation.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Locomotion"), "Locomotion animation");
            Vector2 steeringBeforeRelease = joystick.Value;
            SendTouch(2, UnityEngine.InputSystem.TouchPhase.Ended, point + Vector2.left * reach);
            until = Now + .10;
            while (Now < until) yield return null;
            Require(joystick.HasPointer && Mathf.Abs(joystick.Value.y - steeringBeforeRelease.y) <= .02f,
                $"Second finger release does not interrupt steering (value {steeringBeforeRelease} -> {joystick.Value}, captured {joystick.HasPointer})");
            SendTouch(1, UnityEngine.InputSystem.TouchPhase.Ended, point + Vector2.up * reach);
            until = Now + .25;
            while (Now < until) yield return null;
            Require(!motor.IsMoveRequested && motor.Speed < .05f && !images.Single(image => image.name == "Handle").enabled,
                "Release hides stick and movement stops");
            Debug.Log("[Foundation validation] Single-finger input, second pointer isolation, camera follow, locomotion and release.");

            keyboard = InputSystem.AddDevice<Keyboard>();
            origin = motor.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            until = Now + .28;
            while (Now < until) yield return null;
            Require(motor.transform.position.x > origin.x + .25f, "Keyboard fallback");
            motor.enabled = false;
            origin = motor.transform.position;
            until = Now + .16;
            while (Now < until) yield return null;
            Require(Vector3.Distance(origin, motor.transform.position) < .001f && motor.Speed == 0 && !joystick.enabled,
                "Movement can be disabled");
            motor.enabled = true;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());

            ButtonNamed("Collect +5").onClick.Invoke();
            Require(economy.Coins == 5 && coins.IsPlaying && coins.DisplayBalance(economy.Coins) == 0, "Coin collection and delayed count");
            ButtonNamed("Spend 3").onClick.Invoke();
            Require(economy.Coins == 2, "Spending commits once");
            ButtonNamed("Spend 3").onClick.Invoke();
            Require(economy.Coins == 2, "Spending cannot overdraw");
            until = Now + 2.1;
            while (Now < until) yield return null;
            Require(!coins.IsPlaying && coins.DisplayBalance(economy.Coins) == 2, "Collection feedback completes");
            Debug.Log("[Foundation validation] Collection, spending, insufficient funds and coin feedback.");

            ButtonNamed("Settings Shortcut").onClick.Invoke();
            Require(Time.timeScale == 0f, "Settings pause");
            origin = motor.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            until = Now + .2;
            while (Now < until) yield return null;
            Require(Vector3.Distance(origin, motor.transform.position) < .001f, "Modal blocks movement");
            var audioRow = GameObject.Find("Sound FX");
            var volume = audioRow.GetComponentInChildren<Slider>();
            int nextLevel = savedSound == 7 ? 6 : 7;
            volume.value = nextLevel;
            Require(PlayerPrefs.GetInt(SoundKey) == nextLevel, "Audio adjustment persists");
            ButtonNamed("Close Settings").onClick.Invoke();
            Require(Time.timeScale == 1f, "Closing settings resumes");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;

            ButtonNamed("Daily Gift").onClick.Invoke();
            Require(Time.timeScale == 0f, "Daily modal opens");
            ButtonNamed("Button_Claim").onClick.Invoke();
            Require(economy.Coins == 22 && Time.timeScale == 1f, "Daily claim pays and closes modal");
            long today = EconomyState.TodayUtc;
            Require(!economy.TryClaimDailyReward(today, out _), "Daily claim cannot duplicate");
            for (int day = 2; day <= 7; day++)
                Require(economy.TryClaimDailyReward(today + day - 1, out int amount) && amount == 20 * day,
                    "Daily reward value");
            Require(economy.TryClaimDailyReward(today + 7, out int first) && first == 20, "Daily cycle wraps");
            Debug.Log("[Foundation validation] Settings, pause, Daily Reward calendar and UTC cycle.");

            string slot = "foundation-validation-" + Guid.NewGuid().ToString("N");
            snapshotPath = Path.Combine(Application.persistentDataPath, "Brototo", slot + ".json");
            EconomyState saved = PersistentTestEconomy(slot);
            Require(saved.TryClaimDailyReward(today, out _) && saved.TrySpendCoins(3), "Snapshot writes");
            Object.Destroy(saved.gameObject);
            yield return null;
            var restored = PersistentTestEconomy(slot);
            Require(restored.Coins == 17 && !restored.TryClaimDailyReward(today, out _),
                "Snapshot restores wallet and reward together");
            Object.Destroy(restored.gameObject);
            File.WriteAllText(snapshotPath, "broken test snapshot");
            yield return null;
            var backup = PersistentTestEconomy(slot);
            Require(backup.Coins == 20 && !backup.TryClaimDailyReward(today, out _), "Snapshot backup recovery");
            Object.Destroy(backup.gameObject);
            Debug.Log("[Foundation validation] Wallet round trip and recovery of the previous complete snapshot.");

            using (var inactive = new FullscreenAds(null, pause, null))
                Require(!inactive.Busy && !inactive.RewardedReady &&
                    !inactive.TryShowInterstitial("foundation", null) && !inactive.TryShowRewarded("foundation", null, null),
                    "Unconfigured ad adapter stays inactive");

            var adCheck = PlayAdPreview(pause);
            while (adCheck.MoveNext()) yield return null;
            Debug.Log("[Foundation validation] Unconfigured monetization stays inactive and both local MAX previews close correctly.");
        }

        private static IEnumerator PlayAdPreview(BackgroundPause pause)
        {
            var settings = Resources.Load<EverMakerSDK.EverMakerSettings>("EverMakerSettings");
            string interstitial = settings.androidInterstitialAdunit;
            string rewarded = settings.androidRewardedAdunit;
            FullscreenAds preview;
            try
            {
                // These identifiers are only used by MAX's local Unity Editor stub.
                settings.androidInterstitialAdunit = "editor-stub-interstitial";
                settings.androidRewardedAdunit = "editor-stub-rewarded";
                preview = new FullscreenAds(null, pause, null);
            }
            finally
            {
                settings.androidInterstitialAdunit = interstitial;
                settings.androidRewardedAdunit = rewarded;
            }

            using (preview)
            {
                double until = Now + 4;
                while (!preview.RewardedReady && Now < until) yield return null;
                Require(preview.RewardedReady, "Local rewarded preview is ready");

                int rewardCount = 0;
                bool? rewardedClosed = null;
                Require(preview.TryShowRewarded("foundation", () => rewardCount++, reward => rewardedClosed = reward),
                    "Open local rewarded preview");
                Require(Time.timeScale == 0, "Fullscreen ad pauses movement");
                ButtonNamed("MaxRewardButton").onClick.Invoke();
                ButtonNamed("MaxRewardedCloseButton").onClick.Invoke();
                until = Now + 3;
                while (preview.Busy && Now < until)
                {
                    preview.Tick();
                    yield return null;
                }
                Require(rewardCount == 1 && rewardedClosed == true && Time.timeScale == 1,
                    "Rewarded preview pays once and resumes");

                yield return null;
                bool? interstitialClosed = null;
                until = Now + 4;
                while (!preview.TryShowInterstitial("foundation", result => interstitialClosed = result) && Now < until)
                    yield return null;
                Require(preview.Busy, "Open local interstitial preview");
                ButtonNamed("MaxInterstitialCloseButton").onClick.Invoke();
                until = Now + 2;
                while (preview.Busy && Now < until)
                {
                    preview.Tick();
                    yield return null;
                }
                Require(interstitialClosed == true && Time.timeScale == 1, "Close local interstitial and resume");
            }
        }

        private static EconomyState PersistentTestEconomy(string slot)
        {
            var owner = new GameObject("Temporary persistence check");
            owner.SetActive(false);
            var economy = owner.AddComponent<EconomyState>();
            FoundationScene.Set(economy, "persist", true);
            FoundationScene.Set(economy, "dailyRewardsEnabled", true);
            FoundationScene.Set(economy, "saveSlot", slot);
            owner.SetActive(true);
            return economy;
        }

        private static Button ButtonNamed(string name) => GameObject.Find(name).GetComponent<Button>();
        private static double Now => Time.realtimeSinceStartupAsDouble;

        private static void SendTouch(int id, UnityEngine.InputSystem.TouchPhase phase, Vector2 position)
        {
            InputSystem.QueueStateEvent(touch, new TouchState { touchId = id, phase = phase, position = position });
        }

        private static void Require(bool condition, string checkName)
        {
            if (!condition) throw new InvalidOperationException("Check failed: " + checkName);
        }
    }
}
