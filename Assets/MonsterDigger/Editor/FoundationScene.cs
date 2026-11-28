using System;
using Brototo.Gameplay;
using Brototo.Movement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MonsterDigger.Foundation
{
    public static class FoundationScene
    {
        public const string ScenePath = "Assets/MonsterDigger/Scenes/Foundation.unity";
        internal const string PlayerPath = "Assets/MonsterDigger/Prefabs/ReferenceHumanoid.prefab";
        private const string JoystickPath = "Assets/Brototo/Movement/Prefabs/FloatingJoystick.prefab";
        private const string CoinPath = "Assets/Brototo/Gameplay/Prefabs/RewardCoin.prefab";

        [MenuItem("Tools/Monster Digger/Create foundation scene")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                throw new InvalidOperationException("Foundation scene already exists.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Test floor";
            floor.transform.SetPositionAndRotation(new Vector3(0, -.15f, 0), Quaternion.identity);
            floor.transform.localScale = new Vector3(14, .3f, 16);
            var floorMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/MonsterDigger/Art/PrototypeFloor.mat");
            if (floorMaterial != null) floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;
            Boundary("North", new Vector3(0, 1, 8), new Vector3(14, 2, .2f));
            Boundary("South", new Vector3(0, 1, -8), new Vector3(14, 2, .2f));
            Boundary("East", new Vector3(7, 1, 0), new Vector3(.2f, 2, 16));
            Boundary("West", new Vector3(-7, 1, 0), new Vector3(.2f, 2, 16));

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);

            var player = Instantiate(PlayerPath);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = 34;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 50;
            camera.transform.rotation = Quaternion.Euler(45, 0, 0);
            camera.transform.position = Vector3.up * .4f - camera.transform.forward * (4.6f / Mathf.Tan(17 * Mathf.Deg2Rad));
            camera.gameObject.AddComponent<PlayerCameraFollow>().Configure(player.transform);

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<EventSystem>().sendNavigationEvents = false;
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            var canvas = MakeCanvas("Pointer Input", 0);
            var joystick = Instantiate(JoystickPath, canvas.transform).GetComponent<FloatingJoystick>();
            var movement = player.GetComponent<PlayerMovement>();
            movement.Configure(joystick, camera);
            Set(movement, "useEditorKeyboard", true);
            PrefabUtility.RecordPrefabInstancePropertyModifications(movement);

            var services = new GameObject("Foundation Services");
            var pause = services.AddComponent<BackgroundPause>();
            var economy = services.AddComponent<EconomyState>();
            Set(economy, "dailyRewardsEnabled", true);
            Set(economy, "persist", true);
            Set(economy, "saveSlot", "foundation-economy");

            var hud = MakeCanvas("Wallet Test Controls", 50);
            var layout = Rect("Safe Area", hud.transform);
            layout.anchorMin = Vector2.zero;
            layout.anchorMax = Vector2.one;
            layout.offsetMin = layout.offsetMax = Vector2.zero;
            layout.gameObject.AddComponent<FoundationSafeArea>();

            var font = LoadGuid<Font>("c16eb7d7c3953489db00312b8b09df4b");
            var buttonSprite = LoadGuid<Sprite>("ae9f8677ca3c24a7c80d7217a941f886");
            var balance = Label("Wallet Balance", layout, font, "0", new Vector2(120, -95), new Vector2(150, 78));
            var collect = Button("Collect +5", layout, font, buttonSprite, new Vector2(128, -202));
            var spend = Button("Spend 3", layout, font, buttonSprite, new Vector2(128, -302));
            var coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoinPath);
            var audio = services.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Brototo/Gameplay/Audio/CoinCollect.wav");
            var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>("Assets/Brototo/Gameplay/Resources/GameAudio.mixer");
            audio.outputAudioMixerGroup = mixer.FindMatchingGroups("Sound FX")[0];
            var feedback = services.AddComponent<CoinRewardFeedback>();
            feedback.Configure(coinPrefab, camera, balance.rectTransform, audio);

            var paymentTarget = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paymentTarget.name = "Payment feedback target";
            paymentTarget.transform.position = new Vector3(1.8f, .25f, 2);
            paymentTarget.transform.localScale = Vector3.one * .5f;
            var wallet = services.AddComponent<FoundationWalletPanel>();
            Set(wallet, "economy", economy);
            Set(wallet, "pause", pause);
            Set(wallet, "reward", feedback);
            Set(wallet, "player", player.transform);
            Set(wallet, "coinPrefab", coinPrefab);
            Set(wallet, "paymentTarget", paymentTarget.transform);
            Set(wallet, "counter", balance);
            Set(wallet, "collect", collect);
            Set(wallet, "spend", spend);

            var settings = services.AddComponent<AudioSettingsPanel>();
            Set(settings, "pause", pause);
            Set(settings, "settingsTemplate", LoadGuid<GameObject>("89dd73f3d353343cfada74341075969e"));
            Set(settings, "gearIcon", LoadGuid<Sprite>("4c845caba84fa44749a6755368a59a03"));
            Set(settings, "previewClip", LoadGuid<AudioClip>("9348e0332cb67f34cb819a82d071ba59"));

            var daily = services.AddComponent<DailyRewardPanel>();
            Set(daily, "economy", economy);
            Set(daily, "pause", pause);
            Set(daily, "rewardOrigin", player.transform);
            Set(daily, "rewardCoins", feedback);
            Set(daily, "rewardWeekPrefab", LoadGuid<GameObject>("a6a2d390e5bcf4056a28e85a67b7bcff"));
            Set(daily, "giftButtonFrame", buttonSprite);
            Set(daily, "giftIcon", LoadGuid<Sprite>("4af1ed9ec84ea464091130888169040b"));
            Set(daily, "hintHandSprite", LoadGuid<Sprite>("47671dc58d2ca4f79b6ab876bbe9f7b5"));
            Set(daily, "giftGlowSprite", LoadGuid<Sprite>("e3ba9dc114f154439a3f8b0365070df3"));
            Set(daily, "giftSparkSprite", LoadGuid<Sprite>("506843b1805b344b5a64de6c7d1bc768"));
            Set(daily, "claimFont", font);

            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Scene save failed.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Monster Digger] Foundation scene saved.");
        }

        private static void Boundary(string side, Vector3 position, Vector3 size)
        {
            var wall = new GameObject($"Boundary {side}").AddComponent<BoxCollider>();
            wall.transform.position = position;
            wall.size = size;
        }

        private static GameObject Instantiate(string path, Transform parent = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException("Missing prefab: " + path);
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        }

        private static Canvas MakeCanvas(string name, int order)
        {
            var canvas = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scale = canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1080, 1920);
            scale.matchWidthOrHeight = .5f;
            return canvas;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void LayoutTopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = Vector2.up;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static Text Label(string name, Transform parent, Font font, string text, Vector2 position, Vector2 size)
        {
            var label = Rect(name, parent).gameObject.AddComponent<Text>();
            LayoutTopLeft(label.rectTransform, position, size);
            label.font = font;
            label.text = text;
            label.fontSize = 46;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        private static Button Button(string caption, Transform parent, Font font, Sprite frame, Vector2 position)
        {
            var hit = Rect(caption, parent);
            LayoutTopLeft(hit, position, new Vector2(218, 90));
            hit.gameObject.AddComponent<Image>().color = Color.clear;
            var face = Rect("Face", hit).gameObject.AddComponent<Image>();
            face.rectTransform.anchorMin = Vector2.zero;
            face.rectTransform.anchorMax = Vector2.one;
            face.rectTransform.offsetMin = face.rectTransform.offsetMax = Vector2.zero;
            face.sprite = frame;
            face.type = Image.Type.Sliced;
            face.raycastTarget = false;
            var label = Label("Caption", face.transform, font, caption, Vector2.zero, Vector2.zero);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.fontSize = 32;
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            hit.gameObject.AddComponent<ButtonPressBounce>();
            return button;
        }

        private static T LoadGuid<T>(string guid) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            return asset != null ? asset : throw new InvalidOperationException("Missing asset GUID " + guid);
        }

        internal static void Set(UnityEngine.Object target, string name, object value)
        {
            using var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(name) ?? throw new InvalidOperationException("Unknown field: " + name);
            switch (value)
            {
                case UnityEngine.Object reference: property.objectReferenceValue = reference; break;
                case bool flag: property.boolValue = flag; break;
                case string text: property.stringValue = text; break;
                default: throw new ArgumentException("Unsupported field value", nameof(value));
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
