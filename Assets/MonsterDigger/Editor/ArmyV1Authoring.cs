using System;
using System.Linq;
using Brototo.Gameplay;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class ArmyV1Authoring
    {
        private const string Art = "Assets/MonsterDigger/Art/";
        private const string Vfx = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/";

        [MenuItem("Tools/Monster Digger/Install Army V1")]
        public static void Install()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open saved Main in Edit Mode.");

            Transform map = scene.GetRootGameObjects().Single(root => root.name == "Cemetery Layout").transform;
            Transform groups = map.Find(CemeteryMapAuthoring.Sector2Gates);
            Transform gate = groups.Cast<Transform>().OrderByDescending(child =>
                child.Find("Gate Collision").position.z).First();
            Transform blocker = gate.Find("Gate Collision");
            Vector3 gatePosition = blocker.position;
            Vector3 outward = Vector3.Dot(blocker.forward, gatePosition) >= 0f ? blocker.forward : -blocker.forward;
            var laboratory = Object.FindAnyObjectByType<LaboratoryController>();
            var exploration = Object.FindAnyObjectByType<GravediggerExploration>();
            var economy = Object.FindAnyObjectByType<EconomyState>();
            var sector = laboratory.GetComponent<ArmySector>();
            if (scene.isDirty && (sector == null || new SerializedObject(sector).FindProperty("firstGate").objectReferenceValue != null))
                throw new InvalidOperationException("Save Main before rerunning Army V1 authoring.");

            var requiredProps = new[] { "skeleton-king-crown", "giant-grave-worm" };
            var props = new CemeteryPropLibrary(requiredProps);
            GameObject crown = ScaledProp(props, requiredProps[0], .24f);
            GameObject worm = ScaledProp(props, requiredProps[1], 1.12f);
            var effects = new[]
            {
                Effect("Electric/Variants/CFXR Electric Explosion (Purple).prefab"),
                Effect("Magic Misc/CFXR3 Hit Magical Stars (Rainbow).prefab"),
                Effect("Eerie/Variants/CFXR2 Souls Escape (Single).prefab")
            };
            var icons = new[] { Icon("army"), Icon("danger"), Icon("soul"), Icon("power"), Icon("boss"),
                Icon("recover"), Icon("health"), Icon("shield") };

            if (sector == null)
                sector = Undo.AddComponent<ArmySector>(laboratory.gameObject);
            var data = new SerializedObject(sector);
            Reference(data, "firstGate", gate);
            Reference(data, "exploration", exploration);
            Reference(data, "economy", economy);
            Reference(data, "rigTemplate", AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Creatures/MonsterDiggerRig.prefab")
                .GetComponent<MonsterRigBinder>());
            Reference(data, "crown", crown);
            Reference(data, "worm", worm);
            Reference(data, "ghost", AssetDatabase.LoadAssetAtPath<GameObject>(Art +
                "Cemetery/Props/cemetery-ghost/cemetery-ghost.prefab"));
            Reference(data, "gateBurst", effects[0]);
            Reference(data, "hitBurst", effects[1]);
            Reference(data, "soulBurst", effects[2]);
            Reference(data, "dangerIcon", icons[1]);
            Reference(data, "bossIcon", icons[4]);
            Reference(data, "tombLid", PlaceTomb(map));
            Reference(data, "tombReward", Part("Demon", AnatomicalSlot.Head));
            Reference(data, "sound", new SerializedObject(laboratory).FindProperty("explorationEffects")
                .objectReferenceValue is ExplorationEffects explorationFx ? explorationFx.GetComponent<AudioSource>() : null);
            if (data.FindProperty("sound").objectReferenceValue == null)
            {
                var sound = laboratory.GetComponents<AudioSource>().FirstOrDefault(source =>
                    source.outputAudioMixerGroup != null && source.outputAudioMixerGroup.name == "Sound FX");
                if (sound == null)
                {
                    sound = Undo.AddComponent<AudioSource>(laboratory.gameObject);
                    sound.playOnAwake = false;
                    var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(
                        "Assets/Brototo/Gameplay/Resources/GameAudio.mixer");
                    sound.outputAudioMixerGroup = mixer.FindMatchingGroups("Sound FX").FirstOrDefault();
                }
                Reference(data, "sound", sound);
            }
            Reference(data, "gateClip", Audio("MagicCombine"));
            Reference(data, "hitClip", Audio("CollectPop"));
            Reference(data, "defeatClip", Audio("Discovery"));

            var safe = data.FindProperty("safeBoundary");
            var boundary = new CemeteryMapLayout().Boundaries.Where(segment => segment.WallSector == 1).ToArray();
            safe.arraySize = boundary.Length;
            for (int i = 0; i < boundary.Length; i++)
                safe.GetArrayElementAtIndex(i).vector2Value = boundary[i].From;

            var encounters = data.FindProperty("encounters");
            encounters.arraySize = 5;
            WriteEncounter(encounters.GetArrayElementAtIndex(0), "first-skeleton",
                ClearPoint(gatePosition + outward * 5.5f, 1.3f), Parts("Skeleton"), 16, 3, 1.62f, 4.5f, 9f, 1.55f,
                1f, AnatomicalSlot.Head);
            WriteEncounter(encounters.GetArrayElementAtIndex(1), "wild-skeleton",
                ClearPoint(new Vector3(6f, 0f, 32f), 1.3f), Parts("Skeleton"), 27, 5, 1.85f, 4.6f, 9f, 1.3f,
                1f, AnatomicalSlot.LeftArm);
            WriteEncounter(encounters.GetArrayElementAtIndex(2), "corrupted-frankenstein",
                ClearPoint(new Vector3(-8f, 0f, 28f), 1.3f), Parts("Frankenstein"), 58, 12, 1.38f, 4.5f, 10f, 1.7f,
                1.13f, AnatomicalSlot.Torso);
            var hybrid = Parts("Mummy");
            hybrid[(int)AnatomicalSlot.Head] = Part("Skeleton", AnatomicalSlot.Head);
            hybrid[(int)AnatomicalSlot.Torso] = Part("Frankenstein", AnatomicalSlot.Torso);
            hybrid[(int)AnatomicalSlot.LeftArm] = Part("Demon", AnatomicalSlot.LeftArm);
            hybrid[(int)AnatomicalSlot.RightArm] = Part("Golem", AnatomicalSlot.RightArm);
            WriteEncounter(encounters.GetArrayElementAtIndex(3), "grave-hybrid",
                ClearPoint(new Vector3(11f, 0f, 36f), 1.3f), hybrid, 69, 13, 1.83f, 4.6f, 9f, 1.25f,
                1.06f, AnatomicalSlot.LeftArm);
            var king = Parts("Skeleton");
            king[(int)AnatomicalSlot.Torso] = Part("Golem", AnatomicalSlot.Torso);
            WriteEncounter(encounters.GetArrayElementAtIndex(4), "skeleton-king",
                ClearPoint(new Vector3(0f, 0f, 46f), 1.8f), king, 178, 21, 1.43f, 5.1f, 11f, 1.72f,
                1.58f, AnatomicalSlot.Torso, true);

            var digs = data.FindProperty("digs");
            var sites = new (Vector3 Position, string Family, AnatomicalSlot Slot)[]
            {
                (new Vector3(3.6f, 0f, 23f), "Frankenstein", AnatomicalSlot.Head),
                (new Vector3(-2.2f, 0f, 25f), "Golem", AnatomicalSlot.LeftArm),
                (new Vector3(2f, 0f, 28f), "Demon", AnatomicalSlot.RightArm),
                (new Vector3(7f, 0f, 27f), "Mummy", AnatomicalSlot.Torso),
                (new Vector3(-5f, 0f, 34f), "Werewolf", AnatomicalSlot.LeftLeg),
                (new Vector3(4f, 0f, 36f), "Werewolf", AnatomicalSlot.RightLeg)
            };
            digs.arraySize = sites.Length;
            for (int i = 0; i < sites.Length; i++)
            {
                var site = digs.GetArrayElementAtIndex(i);
                site.FindPropertyRelative("position").vector3Value = ClearPoint(sites[i].Position, .62f);
                site.FindPropertyRelative("part").objectReferenceValue = Part(sites[i].Family, sites[i].Slot);
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            var lab = new SerializedObject(laboratory);
            Reference(lab, "sector", sector);
            lab.ApplyModifiedPropertiesWithoutUndo();

            var hud = Object.FindAnyObjectByType<ExplorationHud>(FindObjectsInactive.Include);
            var hudData = new SerializedObject(hud);
            var shortcuts = hudData.FindProperty("shortcuts");
            var army = (UnityEngine.UI.Button)shortcuts.GetArrayElementAtIndex(1).objectReferenceValue;
            ExplorationHudAuthoring.ConfigureNavigationIcon(army.transform, ExplorationHudAuthoring.CompanionIcon, 115f);
            var bagCounter = (TMPro.TMP_Text)hudData.FindProperty("bag").objectReferenceValue;
            Reference(hudData, "armyNumber", NavigationCounter(army.transform, bagCounter, "Army Count"));
            if (hudData.FindProperty("mapButton").objectReferenceValue == null)
            {
                var power = (UnityEngine.UI.Button)shortcuts.GetArrayElementAtIndex(2).objectReferenceValue;
                power.transform.Find("ItemIcon").GetComponent<UnityEngine.UI.Image>().sprite = icons[3];
                power.transform.Find("ItemIcon").localRotation = Quaternion.identity;
                power.interactable = false;
                power.transition = UnityEngine.UI.Selectable.Transition.None;
                Reference(hudData, "armyPower", NavigationCounter(power.transform, bagCounter, "Army Power"));
            }
            var pages = hudData.FindProperty("pages");
            var armyPage = (GameObject)pages.GetArrayElementAtIndex(1).objectReferenceValue;
            var lockIcon = armyPage.transform.Find("Locked");
            if (lockIcon != null)
                lockIcon.gameObject.SetActive(false);
            Reference(hudData, "armyReady", ArmyRow(armyPage.transform, bagCounter, icons[0], "Ready", 62f));
            Reference(hudData, "armyHurt", ArmyRow(armyPage.transform, bagCounter, icons[6], "Injured", -52f));
            Reference(hudData, "armyRecovering", ArmyRow(armyPage.transform, bagCounter, icons[5], "Recovering", -166f));
            Reference(hudData, "payRecovery", RecoveryButton(armyPage.transform, "Gold recovery", "REVIVE · " +
                data.FindProperty("recoveryPrice").intValue + " GOLD", -138f, "Brown"));
            Reference(hudData, "rewardedRecovery", RecoveryButton(armyPage.transform, "Rewarded recovery",
                "REVIVE · VIDEO", 138f, "Purple"));
            var danger = IconImage((RectTransform)army.transform.parent, icons[1], "Sector Danger",
                new Vector2(.5f, 1f), new Vector2(0, 60f), 68f);
            danger.enabled = false;
            Reference(hudData, "nearbyDanger", danger);
            Reference(hudData, "sector", sector);
            hudData.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Army V1 could not save Main.");
            Debug.Log($"[Army V1] Installed {encounters.arraySize} encounters, {digs.arraySize} digs and {boundary.Length} boundary points. Gate: {gatePosition}.");
        }

        private static Transform PlaceTomb(Transform map)
        {
            const string folder = Art + "Cemetery/Props/cemetery-sarcophagus/";
            string modelPath = folder + "army-tomb.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.SaveAndReimport();
            }
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "Army Tomb.prefab");
            if (prefab == null)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var material = AssetDatabase.LoadAssetAtPath<Material>(folder + "cemetery-sarcophagus.mat");
                var root = new GameObject("Army Tomb");
                try
                {
                    var imported = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                    foreach (var renderer in imported.GetComponentsInChildren<MeshRenderer>())
                    {
                        var half = new GameObject(renderer.name);
                        half.transform.SetParent(root.transform, false);
                        half.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                        half.transform.localScale = renderer.transform.lossyScale;
                        half.AddComponent<MeshFilter>().sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                        half.AddComponent<MeshRenderer>().sharedMaterial = material;
                        var outline = half.AddComponent<Outline>();
                        outline.OutlineMode = Outline.Mode.OutlineVisible;
                        outline.OutlineWidth = 1.5f;
                        outline.OutlineColor = new Color32(26, 16, 29, 255);
                    }
                    Object.DestroyImmediate(imported);
                    if (root.transform.Find("Lid") == null || root.transform.Find("Base") == null)
                        throw new InvalidOperationException("The Army Tomb FBX must contain Base and Lid.");
                    var collider = root.AddComponent<BoxCollider>();
                    collider.center = Vector3.up * .39f;
                    collider.size = new Vector3(.9f, .8f, 1.18f);
                    prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "Army Tomb.prefab");
                }
                finally
                {
                    Object.DestroyImmediate(root);
                }
            }

            var tomb = map.Find(prefab.name);
            if (tomb == null)
            {
                Vector3 position = ClearPoint(new Vector3(-3.65f, 0f, 35.25f), 1.55f);
                tomb = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, map)).transform;
                tomb.SetPositionAndRotation(position, Quaternion.Euler(0, 21, 0));
                tomb.localScale = Vector3.one * 1.07f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(tomb);
            }
            return tomb.Find("Lid");
        }

        private static UnityEngine.UI.Button RecoveryButton(Transform parent, string name, string label, float x, string color)
        {
            var existing = parent.Find(name);
            if (existing != null)
                return existing.GetComponent<UnityEngine.UI.Button>();
            string path = "Assets/Layer Lab/GUI-TheStone/Prefabs/Prefabs_Component_Buttons/" +
                "Button_TextType-MainButton_" + color + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var button = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            button.name = name;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, -290f);
            rect.sizeDelta = new Vector2(256f, 88f);
            var text = button.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (text != null)
            {
                text.text = label;
                text.fontSize = 25f;
            }
            return button.GetComponent<UnityEngine.UI.Button>();
        }

        private static UnityEngine.UI.Image IconImage(RectTransform parent, Sprite sprite, string name,
            Vector2 anchor, Vector2 position, float size)
        {
            var existing = parent.Find(name);
            UnityEngine.UI.Image image = existing != null ? existing.GetComponent<UnityEngine.UI.Image>() :
                new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = anchor;
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static TMPro.TMP_Text NavigationCounter(Transform parent, TMPro.TMP_Text template, string name)
        {
            var counter = CopyCounter(parent, template, name);
            counter.rectTransform.anchorMin = counter.rectTransform.anchorMax = new Vector2(.75f, .14f);
            counter.rectTransform.anchoredPosition = Vector2.zero;
            counter.rectTransform.sizeDelta = new Vector2(66f, 36f);
            counter.alignment = TMPro.TextAlignmentOptions.Center;
            return counter;
        }

        private static TMPro.TMP_Text CopyCounter(Transform parent, TMPro.TMP_Text template, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
                return existing.GetComponent<TMPro.TMP_Text>();
            var counter = Object.Instantiate(template, parent);
            counter.name = name;
            counter.text = "0";
            return counter;
        }

        private static TMPro.TMP_Text ArmyRow(Transform parent, TMPro.TMP_Text template, Sprite sprite, string name, float y)
        {
            var counter = CopyCounter(parent, template, name);
            counter.rectTransform.anchorMin = counter.rectTransform.anchorMax = new Vector2(.5f, .5f);
            counter.rectTransform.anchoredPosition = new Vector2(130f, y);
            counter.rectTransform.sizeDelta = new Vector2(140f, 90f);
            var imageTransform = parent.Find(name + " Icon");
            if (imageTransform == null)
            {
                var image = new GameObject(name + " Icon", typeof(RectTransform), typeof(UnityEngine.UI.Image))
                    .GetComponent<UnityEngine.UI.Image>();
                image.rectTransform.SetParent(parent, false);
                image.rectTransform.anchoredPosition = new Vector2(-110f, y);
                image.rectTransform.sizeDelta = Vector2.one * 100f;
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            return counter;
        }

        private static GameObject ScaledProp(CemeteryPropLibrary props, string name, float height)
        {
            string path = Art + $"Cemetery/Props/{name}/{name}-gameplay.prefab";
            var root = new GameObject(name + " gameplay");
            try
            {
                props.Place(name, root.transform, Vector2.zero, 0f, height);
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Vector3 ClearPoint(Vector3 preferred, float radius)
        {
            for (int i = 0; i < 53; i++)
            {
                float angle = i * 2.399963f;
                Vector3 test = preferred + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (.34f * Mathf.Sqrt(i));
                if (!Physics.CheckBox(test + Vector3.up * 1.12f, new Vector3(radius, .65f, radius),
                        Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    return test;
            }
            throw new InvalidOperationException($"No clear Army V1 position near {preferred}.");
        }

        private static BodyPartDefinition[] Parts(string family) =>
            Enum.GetValues(typeof(AnatomicalSlot)).Cast<AnatomicalSlot>().Select(slot => Part(family, slot)).ToArray();

        private static BodyPartDefinition Part(string family, AnatomicalSlot slot) =>
            AssetDatabase.LoadAssetAtPath<BodyPartDefinition>($"{Art}Creatures/{family}_{slot}.asset") ??
            throw new InvalidOperationException($"Missing {family} {slot}.");

        private static GameObject Effect(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(Vfx + path) ??
            throw new InvalidOperationException($"Missing JMO effect {path}.");

        private static AudioClip Audio(string name) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Brototo/Gameplay/Audio/{name}.wav");

        private static Sprite Icon(string name)
        {
            string path = Art + $"UI/Army/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void Reference(SerializedObject data, string key, Object asset) =>
            data.FindProperty(key).objectReferenceValue = asset;

        private static void WriteEncounter(SerializedProperty entry, string id, Vector3 position,
            BodyPartDefinition[] parts, int health, int damage, float speed, float awareness, float leash,
            float interval, float scale, AnatomicalSlot reward, bool boss = false)
        {
            entry.FindPropertyRelative("id").stringValue = id;
            entry.FindPropertyRelative("position").vector3Value = position;
            entry.FindPropertyRelative("health").intValue = health;
            entry.FindPropertyRelative("damage").intValue = damage;
            entry.FindPropertyRelative("speed").floatValue = speed;
            entry.FindPropertyRelative("awareness").floatValue = awareness;
            entry.FindPropertyRelative("leash").floatValue = leash;
            entry.FindPropertyRelative("attackInterval").floatValue = interval;
            entry.FindPropertyRelative("scale").floatValue = scale;
            entry.FindPropertyRelative("reward").enumValueIndex = (int)reward;
            entry.FindPropertyRelative("boss").boolValue = boss;
            var slots = entry.FindPropertyRelative("parts");
            slots.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++)
                slots.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
        }
    }
}
