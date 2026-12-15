using System;
using System.Linq;
using Brototo.Gameplay;
using Brototo.Movement;
using MonsterDigger.Exploration;
using MonsterDigger.Foundation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    public static class ExplorationHudAuthoring
    {
        private const string Kit = "Assets/Layer Lab/GUI-TheStone/";
        private const string Art = "Assets/MonsterDigger/Art/UI/";
        private const string Demo = "Prefabs_Demo_UI/";
        private const string Frames = "Prefabs_Component_Frames/";
        private const string Items = "Components/Icon_ItemIcons_(original)/Icon_ItemIcon_";
        private const string DemoIcons = "Demo/Demo_Icon/Icon_";
        private static readonly Vector2 Middle = Vector2.one * .5f;
        private static readonly Vector2 TopLeft = Vector2.up;

        internal static Sprite CompanionIcon => AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/MonsterDigger/Art/Creatures/PolishUI/CategoryHead.png");

        // A scene already open when scripts reload can still contain the old prefab overrides.
        [InitializeOnLoadMethod]
        private static void RefreshOpenHud()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
                var scene = SceneManager.GetSceneByPath(CemeteryGroundAuthoring.ScenePath);
                if (!scene.IsValid() || !scene.isLoaded) return;
                var manager = scene.GetRootGameObjects().FirstOrDefault(root => root.name == "GameManager");
                var hud = manager != null ? manager.GetComponentInChildren<ExplorationHud>(true) : null;
                if (hud == null) return;
                using var data = new SerializedObject(hud);
                var buttons = data.FindProperty("shortcuts");
                if (buttons.arraySize < 3) return;
                var sprites = new[] { AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Backpack.png"),
                    CompanionIcon, AssetDatabase.LoadAssetAtPath<Sprite>(Art + "WorldMap/ui/map.png") };
                for (int i = 0; i < sprites.Length; i++)
                {
                    var button = buttons.GetArrayElementAtIndex(i).objectReferenceValue as Button;
                    if (button == null || sprites[i] == null) continue;
                    var icon = button.transform.Find("ItemIcon")?.GetComponent<Image>();
                    if (icon == null) continue;
                    string path = AssetDatabase.GetAssetPath(icon.sprite) ?? string.Empty;
                    bool legacy = i switch
                    {
                        0 => path.EndsWith("MenuIcon_Chest.Png"),
                        1 => path.EndsWith("Icon_ItemIcon_Skull.Png") || path.EndsWith("Frankenstein_Head.png"),
                        _ => path.EndsWith("Icon_ItemIcon_Sword_A.Png")
                    };
                    if (!legacy && icon.sprite != sprites[i]) continue;
                    bool oldSize = i == 1 && icon.rectTransform.sizeDelta == new Vector2(88, 82);
                    bool oldSword = i == 2 && button.transform.Find("Mirrored Sword")?.gameObject.activeSelf == true;
                    if (legacy || oldSize || oldSword)
                        ConfigureNavigationIcon(button.transform, sprites[i], i == 1 ? 115f : i == 2 ? 108f : 0f);
                }
            };
        }

        internal static void ConfigureNavigationIcon(Transform button, Sprite sprite, float size)
        {
            var image = button.Find("ItemIcon").GetComponent<Image>();
            var rect = image.rectTransform;
            Undo.RecordObjects(new Object[] { image, rect }, "Update navigation icon");
            SwapIcon(image, sprite);
            rect.anchoredPosition = Vector2.zero;
            if (size > 0) rect.sizeDelta = Vector2.one * size;
            PrefabUtility.RecordPrefabInstancePropertyModifications(image);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rect);
            var sword = button.Find("Mirrored Sword");
            if (sword != null && sword.gameObject.activeSelf)
            {
                Undo.RecordObject(sword.gameObject, "Hide mirrored sword");
                sword.gameObject.SetActive(false);
            }
        }

        [MenuItem("Tools/Monster Digger/Install Stone exploration HUD")]
        public static void Install()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            var exploration = scene.GetRootGameObjects().Select(root => root.GetComponent<GravediggerExploration>())
                .Single(item => item != null);
            Build(scene, exploration);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the exploration HUD.");
            Selection.activeGameObject = exploration.transform.Find("Exploration HUD").gameObject;
        }

        [MenuItem("Tools/Monster Digger/Install first delivery guidance")]
        private static void InstallDeliveryGuidance()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            var manager = scene.GetRootGameObjects().Single(root => root.name == "GameManager");
            var hud = manager.GetComponentInChildren<ExplorationHud>(true);
            ConfigureDeliveryGuidance(hud, hud.transform.Find("Safe Area"), manager.GetComponent<ExplorationEffects>());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save laboratory guidance.");
        }

        private static void ConfigureDeliveryGuidance(ExplorationHud hud, Transform safe, ExplorationEffects effects)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art + "LaboratoryDirection.png");
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            Transform existing = safe.Find("Laboratory direction");
            var arrow = existing != null ? existing.GetComponent<Image>() :
                AddIcon(safe, "Laboratory direction", Custom("LaboratoryDirection"), Vector2.zero, new Vector2(165f, 101f));
            arrow.raycastTarget = false;
            arrow.enabled = false;
            using var ui = new SerializedObject(hud);
            ui.FindProperty("laboratoryDirection").objectReferenceValue = arrow;
            ui.ApplyModifiedProperties();
            using var settings = new SerializedObject(effects);
            settings.FindProperty("bagFullSound").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Brototo/Gameplay/Audio/StarChime.wav");
            settings.ApplyModifiedProperties();
        }

        internal static void Build(Scene scene, GravediggerExploration exploration)
        {
            Sprite bone = Custom("Bone");
            Sprite inventory = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MonsterDigger/Art/UI/Backpack.png");
            Sprite companion = CompanionIcon;
            Sprite skull = Stone(Items + "Skull.Png");
            Sprite sword = Stone(Items + "Sword_A.Png");
            Sprite energy = Stone(Items + "Energy.Png");
            Sprite questIcon = Stone(Items + "Scroll.Png");
            Sprite gear = Stone(DemoIcons + "MenuIcon_Setting.Png");

            var joystick = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<FloatingJoystick>(true)).Single();
            SetJoystickSkin(joystick);

            var state = exploration.gameObject;
            var economy = state.GetComponent<EconomyState>() ?? state.AddComponent<EconomyState>();
            using (var data = new SerializedObject(economy))
            {
                data.FindProperty("persist").boolValue = true;
                data.FindProperty("saveSlot").stringValue = "monster-digger-economy";
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            var pause = state.GetComponent<BackgroundPause>() ?? state.AddComponent<BackgroundPause>();
            Transform previous = state.transform.Find("Exploration HUD");

            var root = new GameObject("Exploration HUD", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(state.transform, false);
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 20;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 0f;
                var safe = Stretch(NewRect(root.transform, "Safe Area"));
                safe.gameObject.AddComponent<FoundationSafeArea>();

                TMP_Text gold = BuildWallet(safe);
                var (settings, quest) = BuildQuickActions(safe, gear, questIcon);
                var (navigation, bag, footer) = BuildNavigation(safe, inventory, companion, energy);
                Button[] shortcuts = navigation.Concat(new[] { quest, settings }).ToArray();
                var pages = new GameObject[shortcuts.Length];
                var closers = new Button[shortcuts.Length];

                var modal = Instantiate(DemoScene("Popup_Settings"), safe, "Menu Overlay");
                // ExplorationHud owns this overlay's pages. The demo controller expects sibling demo windows.
                if (modal.TryGetComponent<LayerLabT.heStone.PanelTheStone>(out var demoPanel))
                    Object.DestroyImmediate(demoPanel);
                Stretch(modal);
                var settingsPanel = modal.Find("Popup");
                ConfigureSettings(settingsPanel, gear, out Slider sound, out Slider music, out closers[5]);
                pages[5] = settingsPanel.gameObject;

                Sprite[] topics = { inventory, companion, sword, energy, questIcon };
                for (int i = 0; i < topics.Length; i++)
                {
                    RectTransform window = Instantiate("Prefabs_Component_Popups/Popup02", modal, shortcuts[i].name + " Page");
                    Anchor(window, Middle, Middle, Vector2.zero, 1f);
                    HideDemoText(window);
                    Topic(window, topics[i], i == 2);
                    pages[i] = window.gameObject;
                    closers[i] = window.Find("Button_Close").GetComponent<Button>();
                }

                Sprite violetGem = Stone(Items + "Purplegem.Png");
                TMP_Text bones = Slot(pages[0].transform, "Bones", bone, -234);
                TMP_Text skulls = Slot(pages[0].transform, "Skulls", skull, 0);
                TMP_Text rareSkulls = Slot(pages[0].transform, "Rare Skulls", skull, 234, violetGem);
                Sprite locked = Picto("Lock");
                for (int i = 1; i <= 3; i++)
                    AddIcon(pages[i].transform, "Locked", locked, new Vector2(0, -12), Vector2.one * 122f);
                TMP_Text questCarried = Slot(pages[4].transform, "Carried", inventory, -135, null, "0/6");
                TMP_Text questStored = Slot(pages[4].transform, "Stored", Stone(Items + "Scroll.Png"), 135);
                modal.gameObject.SetActive(false);

                var hud = root.AddComponent<ExplorationHud>();
                using var binding = new SerializedObject(hud);
                foreach (var (key, value) in new (string, Object)[]
                {
                    ("exploration", exploration), ("economy", economy), ("pause", pause), ("joystick", joystick),
                    ("trash", Picto("Bin")),
                    ("inventoryCell", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MonsterDigger/Art/Creatures/PolishUI/InventoryCell.png")),
                    ("bagCell", Stone("Components/Frame/frame_basicframe_square03_White.png")),
                    ("modal", modal.gameObject), ("gold", gold), ("bag", bag), ("bones", bones), ("skulls", skulls),
                    ("rareSkulls", rareSkulls), ("questCarried", questCarried), ("questStored", questStored),
                    ("sound", sound), ("music", music), ("footer", footer)
                })
                    binding.FindProperty(key).objectReferenceValue = value;
                BindArray(binding.FindProperty("pages"), pages);
                BindArray(binding.FindProperty("shortcuts"), shortcuts);
                BindArray(binding.FindProperty("closers"), closers);
                binding.ApplyModifiedPropertiesWithoutUndo();
                ConfigureDeliveryGuidance(hud, safe, state.GetComponent<ExplorationEffects>());

                Undo.RegisterCreatedObjectUndo(root, "Install native Stone HUD");
                if (previous != null)
                    Undo.DestroyObjectImmediate(previous.gameObject);
                Debug.Log("Native Stone HUD installed using the kit's status, item frame, joystick and popup prefabs.");
            }
            catch
            {
                Object.DestroyImmediate(root);
                throw;
            }
        }

        internal static TMP_Text BuildWallet(Transform safe)
        {
            var status = Instantiate(Demo + "Status01_Group", safe, "Wallet");
            Anchor(status, Vector2.one, Vector2.one, new Vector2(-24, -29), .90f);
            status.GetComponent<HorizontalLayoutGroup>().enabled = false;
            status.GetComponent<ContentSizeFitter>().enabled = false;
            const float coinWidth = 402f;
            const float gemWidth = 333f;
            status.sizeDelta = new Vector2(coinWidth, 206f);
            status.Find("Status_Soulgem").gameObject.SetActive(false);
            TMP_Text coin = WalletCounter(status, "Coin", Vector2.zero, coinWidth, .53f);
            WalletCounter(status, "Gem", new Vector2(coinWidth - gemWidth, -108), gemWidth, .60f);
            DisableRaycasts(status);
            return coin;
        }

        private static TMP_Text WalletCounter(Transform group, string name, Vector2 position, float width, float numberAnchor)
        {
            var counter = (RectTransform)group.Find("Status_" + name);
            // Once the shop button is hidden, reserve stable space for the native icon and number.
            counter.GetComponent<HorizontalLayoutGroup>().enabled = false;
            counter.GetComponent<ContentSizeFitter>().enabled = false;
            Anchor(counter, TopLeft, TopLeft, position, 1f);
            counter.sizeDelta = new Vector2(width, 98);
            SetBackgroundOpacity(counter.GetComponent<Image>(), .5f);
            counter.Find("Button_Add").gameObject.SetActive(false);
            var leftCenter = new Vector2(0, .5f);
            Anchor((RectTransform)counter.Find("Icon_" + name), leftCenter, Middle, new Vector2(52, 2), 1f);
            var value = counter.Find("Text_Value").GetComponent<TMP_Text>();
            Anchor(value.rectTransform, leftCenter, Middle, new Vector2(width * numberAnchor, 0), 1f);
            value.rectTransform.sizeDelta = new Vector2(width - 125, 66);
            SetNumber(value, "0");
            return value;
        }

        private static (Button[] Buttons, TMP_Text Bag, RectTransform Footer) BuildNavigation(Transform safe, Sprite inventory,
            Sprite monster, Sprite energy)
        {
            var frame = Instantiate(Frames + "Frame_TopBar_Demo", safe.parent, "Navigation Stone Frame");
            frame.SetAsFirstSibling();
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.right;
            frame.pivot = new Vector2(.5f, 0);
            // The native texture fades at the lower edge, so put that edge below the screen.
            frame.anchoredPosition = new Vector2(0f, -20f);
            frame.sizeDelta = new Vector2(0f, 244f);
            SetBackgroundOpacity(frame.GetComponent<Image>(), .5f);
            HideDemoText(frame);
            DisableRaycasts(frame);

            var menu = NewRect(safe, "Navigation");
            menu.anchorMin = Vector2.zero;
            menu.anchorMax = Vector2.right;
            menu.pivot = new Vector2(.5f, 0f);
            menu.anchoredPosition = new Vector2(0f, 4f);
            menu.sizeDelta = new Vector2(-24f, 216f);

            string[] variants = { "Green", "Brown", "Sliver", "Brown" };
            string[] names = { "Inventory", "Monsters", "Map", "Skills" };
            Sprite[] icons = { inventory, monster, AssetDatabase.LoadAssetAtPath<Sprite>(Art + "WorldMap/ui/map.png"), energy };
            var result = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var card = Instantiate(Frames + "Frame_ItemFrame01_Demo_" + variants[i], menu, names[i]);
                Anchor(card, new Vector2((i + .5f) / names.Length, .5f), Middle, Vector2.zero, 1.33f);
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                button.targetGraphic.raycastTarget = true;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                ConfigureNavigationIcon(card, icons[i], i == 1 ? 115f : i == 2 ? 108f : 0f);
                result[i] = button;
            }
            TMP_Text count = Badge(result[0].transform, Vector2.zero, "0/6", 1f);
            var badge = (RectTransform)count.transform.parent;
            badge.anchorMin = badge.anchorMax = new Vector2(.75f, .14f);
            badge.anchoredPosition = Vector2.zero;
            var background = badge.GetComponent<Image>();
            background.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(background);
            PrefabUtility.RecordPrefabInstancePropertyModifications(badge);
            return (result, count, frame);
        }

        private static (Button Settings, Button Quest) BuildQuickActions(Transform safe, Sprite gear, Sprite scroll)
        {
            var panel = Stretch(Instantiate(Demo + "Buttons_MainMenu_Group", safe, "Quick Actions"));
            panel.GetComponent<HorizontalLayoutGroup>().enabled = false;
            foreach (Transform area in panel)
                area.gameObject.SetActive(area.name is "Setting_Area" or "Mission_Area");
            Button settings = PlaceQuickAction(panel.Find("Setting_Area"), "Settings", gear, -81f);
            Button quest = PlaceQuickAction(panel.Find("Mission_Area"), "Quests", scroll, -205f);
            var style = (Image)settings.targetGraphic;
            var questFrame = (Image)quest.targetGraphic;
            questFrame.sprite = style.sprite;
            questFrame.color = style.color;
            quest.colors = settings.colors;
            return (settings, quest);
        }

        private static Button PlaceQuickAction(Transform area, string name, Sprite icon, float y)
        {
            Anchor((RectTransform)area, TopLeft, Middle, new Vector2(84, y), 1f);
            var button = area.GetComponentInChildren<Button>();
            button.name = name;
            Anchor((RectTransform)button.transform, Middle, Middle, Vector2.zero, .72f);
            Image pictogram = button.transform.Find("MenuIcon").GetComponent<Image>();
            Anchor(pictogram.rectTransform, Middle, Middle, Vector2.zero, 1f);
            pictogram.rectTransform.sizeDelta = Vector2.one * 132f;
            SwapIcon(pictogram, icon);
            Transform notification = button.transform.Find("Notify_Warning");
            if (notification != null)
                notification.gameObject.SetActive(false);
            HideDemoText(button.transform);
            return button;
        }

        private static void ConfigureSettings(Transform panel, Sprite gear, out Slider sound, out Slider music,
            out Button close)
        {
            Anchor((RectTransform)panel, Middle, Middle, Vector2.zero, .70f);
            foreach (Transform child in panel)
                child.gameObject.SetActive(child.name is "Title" or "Group_Setting" or "Button_Close");
            Transform rows = panel.Find("Group_Setting");
            Anchor((RectTransform)rows, Middle, Middle, Vector2.zero, 1f);
            rows.Find("Notice").gameObject.SetActive(false);
            rows.Find("SavePower").gameObject.SetActive(false);
            // The vendor's Bgm object holds the speaker and its Sfx object the music note.
            sound = NativeVolume(rows.Find("Bgm"), 75f);
            music = NativeVolume(rows.Find("Sfx"), -90f);
            HideDemoText(panel);
            Topic(panel, gear, false);
            close = panel.Find("Button_Close").GetComponent<Button>();
        }

        private static Slider NativeVolume(Transform row, float y)
        {
            Anchor((RectTransform)row, Middle, Middle, new Vector2(0f, y), 1.24f);
            var slider = row.GetComponentInChildren<Slider>();
            slider.minValue = 0;
            slider.maxValue = 10;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(5);
            return slider;
        }

        private static void Topic(Transform panel, Sprite icon, bool crossed)
        {
            var title = panel.Find("Title/Title");
            var figure = AddIcon(title, "Page Pictogram", icon, Vector2.zero, Vector2.one * 86f);
            if (crossed)
                MirrorSword(figure);
        }

        private static TMP_Text Slot(Transform panel, string name, Sprite icon, float x, Sprite emblem = null,
            string initial = "0")
        {
            var slot = Instantiate(Frames + (emblem == null
                ? "Frame_ItemFrame01_Demo_Brown" : "Frame_ItemFrame01_Demo_Sliver"), panel, name);
            Anchor(slot, Middle, Middle, new Vector2(x, -13), 1.08f);
            SwapIcon(slot.Find("ItemIcon").GetComponent<Image>(), icon);
            if (emblem != null)
                AddIcon(slot, "Rare", emblem, new Vector2(56, 54), Vector2.one * 42f);
            return Badge(slot, new Vector2(0, -69), initial, .90f);
        }

        internal static TMP_Text Badge(Transform parent, Vector2 offset, string initial, float scale)
        {
            var badge = Instantiate(Demo + "Notify_Count", parent, "Quantity Badge");
            Anchor(badge, Middle, Middle, offset, scale);
            var text = badge.Find("Text_Value").GetComponent<TMP_Text>();
            SetNumber(text, initial);
            DisableRaycasts(badge);
            return text;
        }

        private static void MirrorSword(Image first)
        {
            var copy = Object.Instantiate(first.gameObject, first.transform.parent, false).GetComponent<Image>();
            copy.name = "Mirrored Sword";
            copy.rectTransform.localScale = new Vector3(-1, 1, 1);
            first.rectTransform.anchoredPosition += Vector2.right * 4f;
            copy.rectTransform.anchoredPosition -= Vector2.right * 4f;
            copy.raycastTarget = false;
        }

        private static void SwapIcon(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.preserveAspect = true;
        }

        private static void SetBackgroundOpacity(Image background, float opacity)
        {
            Color tone = background.color;
            tone.a = opacity;
            background.color = tone;
        }

        private static Image AddIcon(Transform parent, string name, Sprite icon, Vector2 offset, Vector2 size)
        {
            var rect = NewRect(parent, name);
            Anchor(rect, Middle, Middle, offset, 1f);
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            SwapIcon(image, icon);
            image.raycastTarget = false;
            return image;
        }

        private static void SetNumber(TMP_Text label, string initial)
        {
            label.text = initial;
            label.raycastTarget = false;
        }

        internal static void HideDemoText(Transform root)
        {
            foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
                label.gameObject.SetActive(false);
        }

        internal static void DisableRaycasts(Transform root)
        {
            foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
        }

        internal static RectTransform Instantiate(string path, Transform parent, string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "Prefabs/" + path + ".prefab");
            if (prefab == null)
                throw new InvalidOperationException($"Missing GUI-TheStone prefab: {path}");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            return (RectTransform)instance.transform;
        }

        internal static RectTransform NewRect(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        internal static void Anchor(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 offset, float scale)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = offset;
            rect.localScale = Vector3.one * scale;
        }

        internal static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static string DemoScene(string name) => "Prefabs_DemoScene/" + name;

        internal static Sprite Picto(string name) =>
            Stone("Components/Icon_PictoIcons_(x2)/PictoIcon_128/Icon_PictoIcon_" + name + ".Png");

        private static Sprite Stone(string path) => AssetDatabase
            .LoadAllAssetsAtPath(Kit + "ResourceData/Sprites/" + path).OfType<Sprite>().FirstOrDefault()
            ?? throw new InvalidOperationException($"GUI-TheStone sprite missing: {path}");

        private static Sprite Custom(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png")
            ?? throw new InvalidOperationException($"HUD icon missing: {name}");

        private static void BindArray(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void SetJoystickSkin(FloatingJoystick joystick)
        {
            using var controls = new SerializedObject(joystick);
            var visual = joystick.transform.Find("Stone Joystick") as RectTransform;
            if (visual == null)
            {
                foreach (string field in new[] { "background", "handle" })
                {
                    var oldImage = (Image)controls.FindProperty(field).objectReferenceValue;
                    Undo.RecordObject(oldImage, "Replace joystick graphics");
                    oldImage.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(oldImage);
                }
                visual = Instantiate(Demo + "Joystick", joystick.transform, "Stone Joystick");
                Anchor(visual, Middle, Middle, Vector2.zero, 1f);
                Undo.RegisterCreatedObjectUndo(visual.gameObject, "Install native Stone joystick");
            }
            DisableRaycasts(visual);
            var background = visual.GetComponent<Image>();
            var handle = visual.Find("PlayPostion").GetComponent<Image>();
            SetBackgroundOpacity(background, .4f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(background);
            background.enabled = handle.enabled = false;
            controls.FindProperty("background").objectReferenceValue = background;
            controls.FindProperty("handle").objectReferenceValue = handle;
            controls.ApplyModifiedProperties();
        }
    }
}
