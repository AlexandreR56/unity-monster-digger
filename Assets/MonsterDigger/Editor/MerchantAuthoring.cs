using System;
using System.IO;
using System.Linq;
using Brototo.Gameplay;
using Brototo.Lighting;
using Brototo.Movement;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.Foundation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using UI = MonsterDigger.Editor.ExplorationHudAuthoring;
using LightingSettings = Brototo.Lighting.LightingSettings;

namespace MonsterDigger.Editor
{
    internal static class MerchantAuthoring
    {
        private const string Main = "Assets/MonsterDigger/Scenes/Main.unity";
        private const string Zone = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string Art = "Assets/MonsterDigger/Art/Merchant/";
        private const string Tools = "Assets/MonsterDigger/Art/Gravedigger/Equipment/";
        private const string KitSprites = "Assets/Layer Lab/GUI-TheStone/ResourceData/Sprites/";
        private const string Item = "Components/Icon_ItemIcons_(original)/Icon_ItemIcon_";
        private const string Demo = "Demo/Demo_Icon/Icon_";
        private static readonly Vector2 Centre = Vector2.one * .5f;

        [MenuItem("Tools/Monster Digger/Install Merchant V1")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run merchant authoring in Edit Mode.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save editing changes before running merchant authoring.");

            Scene main = SceneManager.GetSceneByPath(Main);
            bool openedMain = !main.isLoaded;
            if (openedMain) main = EditorSceneManager.OpenScene(Main, OpenSceneMode.Additive);
            Scene previous = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(main);
            try
            {
                BuildMain(main);
                if (!EditorSceneManager.SaveScene(main))
                    throw new InvalidOperationException("Could not save Main.");
                SetChestReward();
                Debug.Log("[Merchant V1] Installed in Main and updated the guarded chest.");
            }
            finally
            {
                if (previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (openedMain && SceneManager.sceneCount > 1) EditorSceneManager.CloseScene(main, true);
            }
        }

        private static void BuildMain(Scene scene)
        {
            GameObject manager = scene.GetRootGameObjects().Single(root => root.name == "GameManager");
            var world = manager.GetComponentInChildren<ExplorationHud>(true);
            var exploration = manager.GetComponent<GravediggerExploration>();
            var upgrade = manager.GetComponent<MerchantUpgrades>() ?? manager.AddComponent<MerchantUpgrades>();
            var wallet = manager.GetComponent<EconomyState>();
            var lab = manager.GetComponent<LaboratoryController>();
            var joystick = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<FloatingJoystick>(true)).Single();
            var occlusion = manager.GetComponent<CemeteryOcclusion>();
            using var visibility = new SerializedObject(occlusion);
            var scenery = (Transform)visibility.FindProperty("scenery").objectReferenceValue;
            Object.DestroyImmediate(manager.transform.Find("Merchant stall")?.gameObject);
            Object.DestroyImmediate(scenery.Find("Merchant stall")?.gameObject);
            Object.DestroyImmediate(manager.transform.Find("Merchant UI")?.gameObject);

            Color workbenchLight = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Light>(true))
                .Single(light => light.name == "Warm workbench key").color;
            GameObject stall = (GameObject)PrefabUtility.InstantiatePrefab(BuildStall(workbenchLight), scenery);
            stall.name = "Merchant stall";
            stall.transform.SetPositionAndRotation(new Vector3(5.9f, .02f, 11.6f), Quaternion.Euler(0, 211f, 0));
            Transform previewAnchor = stall.transform.Find("Showcase");
            var detector = DisplayTool(previewAnchor, "gravedigger-detector", "Detector preview", .66f);
            var shovel = DisplayTool(previewAnchor, "gravedigger-shovel", "Shovel preview", .78f);
            previewAnchor.Find("Detector preview").localRotation = Quaternion.Euler(12, 180, -10);
            previewAnchor.Find("Shovel preview").localRotation = Quaternion.Euler(-8, 24, 24);
            previewAnchor.Find("Shovel preview").localPosition = Vector3.up * .09f;
            foreach (Transform holder in previewAnchor) holder.gameObject.SetActive(false);

            var upgradeData = new SerializedObject(upgrade);
            upgradeData.FindProperty("wallet").objectReferenceValue = wallet;
            upgradeData.FindProperty("exploration").objectReferenceValue = exploration;
            var offers = upgradeData.FindProperty("offers");
            Sprite[] icons =
            {
                UI.Picto("Search"), Sprite(Item + "Pickax.Png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MonsterDigger/Art/UI/Backpack.png"),
                UI.Picto("Arrow_Up"), Sprite(Item + "Purplegem.Png"), UI.Picto("Helmet")
            };
            for (int i = 0; i < icons.Length; i++)
                offers.GetArrayElementAtIndex(i).FindPropertyRelative("icon").objectReferenceValue = icons[i];
            BindMaterials(offers.GetArrayElementAtIndex(0), "gravedigger-detector", "Detector");
            BindMaterials(offers.GetArrayElementAtIndex(1), "gravedigger-shovel", "Shovel");
            var (bag, boots) = MerchantPlayerEquipmentAuthoring.Apply(exploration,
                offers.GetArrayElementAtIndex(2), offers.GetArrayElementAtIndex(3), previewAnchor, Art);
            upgradeData.ApplyModifiedPropertiesWithoutUndo();
            ApplyVictoryGold(manager.GetComponent<ArmySector>());

            var canvas = new GameObject("Merchant UI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MerchantShop), typeof(AudioSource));
            canvas.transform.SetParent(manager.transform, false);
            var overlay = canvas.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 24;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0;
            var safe = UI.Stretch(UI.NewRect(canvas.transform, "Safe area"));
            safe.gameObject.AddComponent<FoundationSafeArea>();

            const string iconButton = "Prefabs_Component_Buttons/Button_IconType_Square01";
            var accessRect = UI.Instantiate(iconButton, safe, "Merchant access");
            UI.Anchor(accessRect, new Vector2(.5f, 0), Centre, new Vector2(0, 343), 1f);
            accessRect.sizeDelta = new Vector2(142, 142);
            var access = accessRect.GetComponent<Button>();
            var accessIcon = accessRect.Find("Icon").GetComponent<Image>();
            var accessLock = Icon(accessRect, "Guarded chest lock", Centre, new Vector2(40, -36),
                Vector2.one * 52, UI.Picto("Lock"));

            var panel = UI.Stretch(UI.NewRect(safe, "Shop"));
            var panelCanvas = panel.gameObject.AddComponent<Canvas>();
            panel.gameObject.AddComponent<GraphicRaycaster>();
            panelCanvas.enabled = false;
            var card = UI.Instantiate("Prefabs_Component_Popups/Popup02", panel, "Catalogue");
            UI.Anchor(card, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 34f), 1f);
            card.sizeDelta = new Vector2(962, 552);
            foreach (Transform child in card)
                child.gameObject.SetActive(false);

            var close = UI.Instantiate("Prefabs_Demo_UI/Button_Close", panel, "Close merchant").GetComponent<Button>();
            var topRight = new Vector2(1f, 1f);
            UI.Anchor((RectTransform)close.transform, topRight, topRight, new Vector2(-40, -36), 1f);

            var gold = Sprite("Demo/Demo_UI/Status_Icon_Coin.Png");
            var buy = TextButton(card, "Buy next level", Centre, new Vector2(0, -184), new Vector2(582, 108),
                out TMP_Text buyLabel);
            buyLabel.rectTransform.anchoredPosition = new Vector2(44, 0);
            buyLabel.fontSize = 55;
            var buyIcon = Icon(buy.transform, "Purchase currency or state", Centre, new Vector2(-62, 0),
                Vector2.one * 54, gold);
            var balance = Label(panel, buyLabel, "Merchant gold", Vector2.up, new Vector2(193, -91),
                new Vector2(155, 81), 55);
            balance.alignment = TextAlignmentOptions.MidlineLeft;
            balance.color = new Color(1, .84f, .45f);
            Icon(panel, "Gold symbol", Vector2.up, new Vector2(78, -91), Vector2.one * 60, gold);
            var currentIcon = Icon(card, "Equipped category", Centre, new Vector2(-178, 52),
                Vector2.one * 74, icons[0]);
            var currentLevel = Label(card, buyLabel, "Equipped level", Centre, new Vector2(-64, 52),
                new Vector2(148, 72), 49);
            var rarity = Label(card, buyLabel, "Equipment rarity", Centre, new Vector2(147, 52),
                new Vector2(262, 68), 42);
            rarity.alignment = TextAlignmentOptions.MidlineLeft;
            var comparison = Label(card, buyLabel, "Equipment comparison", Centre, new Vector2(0, -33),
                new Vector2(830, 75), 49);
            var status = Label(card, buyLabel, "Missing gold", Centre, new Vector2(35, -101),
                new Vector2(210, 54), 38);
            var statusIcon = Icon(card, "Purchase feedback", Centre, new Vector2(-50, -101),
                Vector2.one * 44, gold);
            statusIcon.enabled = false;
            var categories = new Button[icons.Length];
            var categoryIcons = new Image[icons.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                var tab = UI.Instantiate(iconButton, card, ((MerchantUpgrades.Equipment)i).ToString());
                UI.Anchor(tab, Centre, Centre, new Vector2((i - 2.5f) * 144f, 157f), 1f);
                tab.sizeDelta = new Vector2(123, 123);
                categories[i] = tab.GetComponent<Button>();
                categoryIcons[i] = tab.Find("Icon").GetComponent<Image>();
                categoryIcons[i].sprite = icons[i];
                categoryIcons[i].preserveAspect = true;
            }

            TMP_Text previewLabel = Label(panel, buyLabel, "Preview level", Centre, new Vector2(-226, 40),
                new Vector2(470, 72), 36);
            previewLabel.color = balance.color;
            var detailIcon = Icon(panel, "Selected equipment icon", Centre, new Vector2(0, 190),
                Vector2.one * 245, null);
            var toast = Icon(safe, "Merchant unlocked", new Vector2(.5f, 1f), new Vector2(0, -291),
                Vector2.one * 105, UI.Picto("Unlock"));
            toast.color = balance.color;
            var coins = new Image[4];
            for (int i = 0; i < coins.Length; i++)
            {
                coins[i] = Icon(balance.transform, "Purchase coin " + i, Centre, Vector2.zero, Vector2.one * 55,
                    gold);
                coins[i].enabled = false;
            }

            var source = canvas.GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = Resources.Load<UnityEngine.Audio.AudioMixer>("GameAudio")
                .FindMatchingGroups("Sound FX").First();
            using var shopData = new SerializedObject(canvas.GetComponent<MerchantShop>());
            foreach (var (name, value) in new (string, Object)[]
            {
                ("upgrades", upgrade), ("exploration", exploration), ("laboratory", lab),
                ("pause", manager.GetComponent<BackgroundPause>()), ("joystick", joystick),
                ("worldHud", world.GetComponent<Canvas>()), ("worldHudInput", world.GetComponent<GraphicRaycaster>()),
                ("occlusion", occlusion), ("sideFill", stall.transform.Find("Side fill").GetComponent<Light>()),
                ("stall", stall.transform), ("interaction", stall.transform.Find("Interaction")),
                ("showcase", previewAnchor), ("unlockedLanterns", stall.transform.Find("Open lanterns").gameObject),
                ("vendor", stall.transform.Find("Vendor").GetComponentInChildren<Animator>(true)),
                ("access", access), ("close", close), ("buy", buy), ("panel", panel.gameObject),
                ("panelCanvas", panelCanvas),
                ("accessIcon", accessIcon), ("accessLock", accessLock), ("balance", balance),
                ("currentIcon", currentIcon), ("currentLevel", currentLevel), ("rarity", rarity),
                ("comparison", comparison), ("status", status), ("statusIcon", statusIcon),
                ("buyLabel", buyLabel), ("buyIcon", buyIcon), ("toast", toast),
                ("inventoryCell", AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MonsterDigger/Art/Creatures/PolishUI/InventoryCell.png")),
                ("merchantIcon", UI.Picto("Shop")), ("chestIcon", Sprite(Demo + "MenuIcon_Chest.Png")), ("goldIcon", gold),
                ("lockIcon", UI.Picto("Lock")), ("checkIcon", UI.Picto("Check")), ("warningIcon", UI.Picto("Warning")),
                ("previewLabel", previewLabel),
                ("detailIcon", detailIcon), ("detectorPreview", detector), ("shovelPreview", shovel),
                ("bagPreview", bag), ("bootsPreview", boots), ("sound", source),
                ("purchaseSound", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Brototo/Gameplay/Audio/StarChimeFinish.wav")),
                ("unlockSound", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Brototo/Gameplay/Audio/Discovery.wav"))
            })
                shopData.FindProperty(name).objectReferenceValue = value != null ? value :
                    throw new InvalidOperationException("Merchant reference missing: " + name);
            BindArray(shopData.FindProperty("categories"), categories);
            BindArray(shopData.FindProperty("categoryIcons"), categoryIcons);
            BindArray(shopData.FindProperty("purchaseCoins"), coins);
            shopData.ApplyModifiedPropertiesWithoutUndo();
            toast.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
            access.gameObject.SetActive(false);
        }

        private static void SetChestReward()
        {
            Scene zone = SceneManager.GetSceneByPath(Zone);
            bool opened = !zone.isLoaded;
            if (opened) zone = EditorSceneManager.OpenScene(Zone, OpenSceneMode.Additive);
            try
            {
                var chest = zone.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GuardedCemeteryChest>(true))
                    .Single(item => new SerializedObject(item).FindProperty("rewardId").stringValue == MerchantUpgrades.UnlockReceipt);
                using var data = new SerializedObject(chest);
                data.FindProperty("coins").intValue = MerchantUpgrades.FirstChestCoins;
                data.ApplyModifiedPropertiesWithoutUndo();
                if (!EditorSceneManager.SaveScene(zone)) throw new IOException("Could not save the guarded chest.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(zone, true);
            }
        }

        internal static int VictoryGold(string id) => id switch
        {
            "first-skeleton" => 8,
            "wild-skeleton" => 10,
            "corrupted-frankenstein" => 24,
            "grave-hybrid" => 34,
            "skeleton-king" => 48,
            "zone02-chest-guard" => 12,
            _ => 0
        };

        private static void ApplyVictoryGold(ArmySector sector)
        {
            using var data = new SerializedObject(sector);
            var encounters = data.FindProperty("encounters");
            for (int i = 0; i < encounters.arraySize; i++)
            {
                var encounter = encounters.GetArrayElementAtIndex(i);
                encounter.FindPropertyRelative("victoryGold").intValue = VictoryGold(encounter.FindPropertyRelative("id").stringValue);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject BuildStall(Color workbenchLight)
        {
            var root = new GameObject("Merchant Stall");
            try
            {
                const float width = 3.9f;
                var importer = (ModelImporter)AssetImporter.GetAtPath(Art + "Stall.fbx");
                if (!importer.isReadable || importer.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    importer.isReadable = true;
                    importer.importAnimation = false;
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.SaveAndReimport();
                }
                var building = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Stall.fbx"), root.transform);
                var facade = building.GetComponentInChildren<MeshRenderer>();
                building.transform.localScale *= width / facade.bounds.size.x;
                var bounds = facade.bounds;
                building.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

                Texture2D baseColor = ImportColor("StallBaseColor");
                var wood = MaterialAt("Stall finish", Color.white);
                wood.SetTexture("_BaseMap", baseColor);
                wood.SetFloat("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                wood.SetFloat("_Smoothness", .15f);
                facade.sharedMaterial = wood;
                var outline = building.AddComponent<Outline>();
                outline.OutlineWidth = 1.5f;
                outline.OutlineMode = Outline.Mode.OutlineVisible;
                outline.OutlineColor = new Color32(26, 16, 29, 255);

                var trim = MaterialAt("Stall trim", new Color(.22f, .12f, .13f));
                var flame = MaterialAt("Stall amber", new Color(.99f, .68f, .27f), true);
                Block(root.transform, "Sign", new Vector3(1.48f, 1.56f, 1.28f), new Vector3(.43f, .39f, .11f), trim);
                var sign = Point(root.transform, "Upgrade sign", new Vector3(1.48f, 1.56f, 1.35f)).gameObject.AddComponent<SpriteRenderer>();
                sign.sprite = UI.Picto("Arrow_Up");
                sign.color = new Color(1f, .80f, .42f);
                sign.transform.localScale = Vector3.one * (.26f / sign.sprite.bounds.size.y);
                var lanterns = Point(root.transform, "Open lanterns", Vector3.zero);
                foreach (float x in new[] { -.84f, .84f })
                    Block(lanterns, "Counter lamp", new Vector3(x, .92f, .92f), new Vector3(.075f, .10f, .04f), flame);
                lanterns.gameObject.SetActive(false);

                AddSideLighting(root.transform, workbenchLight);

                var footprint = new GameObject("Shop footprint", typeof(BoxCollider), typeof(NavMeshObstacle));
                footprint.transform.SetParent(root.transform, false);
                var collider = footprint.GetComponent<BoxCollider>();
                collider.center = new Vector3(0, .68f, -.06f);
                collider.size = new Vector3(width - .1f, 1.36f, 2.45f);
                var obstacle = footprint.GetComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = collider.center;
                obstacle.size = collider.size;
                obstacle.carving = true;
                Point(root.transform, "Interaction", new Vector3(0, 0, 2.38f));
                Point(root.transform, "Showcase", new Vector3(.36f, 1.04f, .91f));
                Transform vendor = Point(root.transform, "Vendor", new Vector3(-1.36f, 0, 1.74f));
                var leather = MaterialAt("Goblin finish", Color.white);
                leather.SetTexture("_BaseMap", ImportColor("GoblinBaseColor"));
                var merchant = (GameObject)PrefabUtility.InstantiatePrefab(MerchantVendorAuthoring.Build(Art, leather), vendor);
                merchant.transform.localRotation = Quaternion.Euler(0, 10, 0);
                merchant.transform.localScale = Vector3.one * .67f;

                DisplayTool(root.transform, "gravedigger-shovel", "Decorative shovel", .54f);
                Transform propHolder = root.transform.Find("Decorative shovel");
                propHolder.localPosition = new Vector3(-.72f, 1.02f, .22f);
                propHolder.localRotation = Quaternion.Euler(0, 0, -18f);
                DisplayTool(root.transform, "gravedigger-detector", "Decorative detector", .43f);
                Transform propDetector = root.transform.Find("Decorative detector");
                propDetector.localPosition = new Vector3(.92f, .88f, .44f);
                propDetector.localRotation = Quaternion.Euler(-24, 170, -10);
                return PrefabUtility.SaveAsPrefabAsset(root, Art + "Merchant Stall.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AddSideLighting(Transform stall, Color workbenchLight)
        {
            var profile = AssetDatabase.LoadAssetAtPath<LightingSettings>(
                "Assets/MonsterDigger/Art/Lighting/CemeteryNight.asset");
            var halo = Point(stall, "Warm ground halo", new Vector3(-1.3f, .072f, 1.77f))
                .gameObject.AddComponent<FakeLightSource>();
            halo.Configure(profile, CemeteryNightLightingAuthoring.Warm, 1.90f, .27f);

            var fill = Point(stall, "Side fill", new Vector3(-1.68f, 1.52f, 2.15f)).gameObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.color = workbenchLight;
            fill.range = 3.1f;
            fill.intensity = .9f;
            fill.shadows = LightShadows.None;
            fill.enabled = false;
        }

        private static Transform Point(Transform parent, string name, Vector3 position)
        {
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.localPosition = position;
            return point;
        }

        private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material,
            float slope = 0f)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.transform.localRotation = Quaternion.Euler(slope, 0, 0);
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Material MaterialAt(string name, Color color, bool emissive = false)
        {
            string path = Art + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .17f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * .85f);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Renderer DisplayTool(Transform anchor, string id, string name, float height)
        {
            var holder = Point(anchor, name, Vector3.zero);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Tools + id + "/" + id + ".prefab");
            var tool = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
            Normalize(tool, height);
            return tool.GetComponentInChildren<MeshRenderer>();
        }

        private static void Normalize(GameObject model, float height)
        {
            var renderer = model.GetComponentInChildren<MeshRenderer>();
            Vector3 size = renderer.bounds.size;
            model.transform.localScale *= height / Mathf.Max(.01f, size.x, size.y, size.z);
            model.transform.position += model.transform.parent.position - renderer.bounds.center;
        }

        private static void BindMaterials(SerializedProperty offer, string id, string tool) =>
            BindMaterials(offer, AssetDatabase.LoadAssetAtPath<Material>(Tools + id + "/" + id + ".mat"), tool);

        internal static void BindMaterials(SerializedProperty offer, Material baseMaterial, string tool)
        {
            var levels = offer.FindPropertyRelative("levels");
            levels.GetArrayElementAtIndex(0).FindPropertyRelative("material").objectReferenceValue = baseMaterial;
            for (int i = 1; i <= 2; i++)
            {
                string name = tool + (i == 1 ? "Silver" : "Gold");
                string materialPath = Art + name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null)
                {
                    material = new Material(baseMaterial);
                    AssetDatabase.CreateAsset(material, materialPath);
                }
                material.SetTexture("_BaseMap", ImportColor(name));
                material.SetFloat("_Smoothness", i == 1 ? .27f : .31f);
                EditorUtility.SetDirty(material);
                levels.GetArrayElementAtIndex(i).FindPropertyRelative("material").objectReferenceValue = material;
            }
        }

        private static Texture2D ImportColor(string name)
        {
            string path = Art + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.maxTextureSize != 1024 || !importer.mipmapEnabled)
            {
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Button TextButton(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            out TMP_Text label)
        {
            var rect = UI.Instantiate("Prefabs_Component_Buttons/Button_TextType-MainButton_Purple", parent, name);
            UI.Anchor(rect, anchor, Centre, position, 1f);
            rect.sizeDelta = size;
            label = rect.GetComponentInChildren<TMP_Text>();
            label.rectTransform.sizeDelta = new Vector2(size.x - 56, size.y - 20);
            label.fontSize = 43;
            label.enableAutoSizing = false;
            label.raycastTarget = false;
            return rect.GetComponent<Button>();
        }

        private static TMP_Text Label(Transform parent, TMP_Text style, string name, Vector2 anchor, Vector2 position,
            Vector2 size, float fontSize)
        {
            var rect = UI.NewRect(parent, name);
            UI.Anchor(rect, anchor, Centre, position, 1f);
            rect.sizeDelta = size;
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = style.font;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(.97f, .92f, .99f);
            text.raycastTarget = false;
            return text;
        }

        private static Image Icon(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Sprite sprite)
        {
            var rect = UI.NewRect(parent, name);
            UI.Anchor(rect, anchor, Centre, position, 1f);
            rect.sizeDelta = size;
            var image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.sprite = sprite;
            return image;
        }

        private static Sprite Sprite(string path) => AssetDatabase.LoadAllAssetsAtPath(KitSprites + path)
            .OfType<Sprite>().Single();

        private static void BindArray(SerializedProperty array, Object[] entries)
        {
            array.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = entries[i];
        }
    }
}
