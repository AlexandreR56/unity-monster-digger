using System;
using System.IO;
using System.Linq;
using Brototo.Gameplay;
using Brototo.Lighting;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class Zone02GameplayAuthoring
    {
        private const string MainPath = "Assets/MonsterDigger/Scenes/Main.unity";
        private const string ZonePath = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string CreatureArt = "Assets/MonsterDigger/Art/Creatures";
        private const string AudioArt = "Assets/Brototo/Gameplay/Audio";
        private const string VendorProps = "Assets/3D Props - Adorable Items/Adorable 3D Items/Prefabs/";
        private const string ChestReward = MerchantUpgrades.UnlockReceipt;
        private const string GuardId = "zone02-chest-guard";
        private static readonly Vector3 BossPosition = new Vector3(0f, 0f, 61.2f);
        private static readonly Vector3 TombPosition = new Vector3(10.7f, 0f, 53.8f);
        private static readonly Vector3 ChestPosition = new Vector3(13.2f, 0f, 40.1f);
        private static readonly Vector3 WaystonePosition = new Vector3(2.6f, 0f, 26.1f);

        [MenuItem("Tools/Monster Digger/Apply Zone 02 encounter staging")]
        public static void ApplyEncounterStaging()
        {
            if (Application.isBatchMode && SceneManager.GetActiveScene().path != MainPath)
                EditorSceneManager.OpenScene(MainPath);
            Scene main = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || main.path != MainPath || main.isDirty)
                throw new InvalidOperationException("Open saved Main in Edit Mode.");
            using var data = new SerializedObject(Object.FindAnyObjectByType<ArmySector>());
            ConfigureEncounterStaging(data.FindProperty("encounters"));
            data.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(main))
                throw new IOException("Could not save the Zone 02 encounters.");
        }

        [MenuItem("Tools/Monster Digger/Install Zone 02 gameplay")]
        public static void Install()
        {
            if (Application.isBatchMode && SceneManager.GetActiveScene().path != MainPath)
                EditorSceneManager.OpenScene(MainPath);
            Scene main = SceneManager.GetActiveScene();
            Scene zone = SceneManager.GetSceneByPath(ZonePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode || main.path != MainPath ||
                SceneManager.sceneCount != (zone.isLoaded ? 2 : 1))
                throw new InvalidOperationException("Open saved Main on its own in Edit Mode.");
            // A prior install can leave its additive scene open if a required prop was missing.
            if (main.isDirty && !zone.isLoaded)
                throw new InvalidOperationException("Save Main before authoring the zone.");
            AssetDatabase.Refresh();
            BodyPartDefinition[] parts = ModularCreatureAuthoring.InstallZone02Skins();
            ConfigureVariants(parts);
            var sector = Object.FindAnyObjectByType<ArmySector>();
            var exploration = sector.GetComponent<GravediggerExploration>();
            var hud = Object.FindAnyObjectByType<ExplorationHud>();
            var map = Object.FindAnyObjectByType<WorldMapProgress>();
            var camera = Camera.main;
            ConfigureCatalog(exploration, parts);
            ConfigureEncounters(sector);
            TMP_FontAsset font = InstallCoinFeedback(sector, hud, camera);
            InstallTombPower(sector, font);
            InstallLandmarks(map);

            if (!zone.isLoaded) zone = EditorSceneManager.OpenScene(ZonePath, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(zone);
                var root = zone.GetRootGameObjects().Single(item => item.GetComponent<MeshCollider>() != null).transform;
                Transform installed = root.Find("Zone 02 interaction props");
                if (installed != null && installed.GetComponent<CemeteryMausoleum>() == null)
                {
                    Object.DestroyImmediate(installed.gameObject);
                    installed = null;
                }
                if (installed == null)
                    AddInteractionProps(root, font);
                if (!EditorSceneManager.SaveScene(zone)) throw new IOException("Could not save Zone 02.");
            }
            finally
            {
                SceneManager.SetActiveScene(main);
                if (!zone.isDirty) EditorSceneManager.CloseScene(zone, true);
            }
            EditorSceneManager.MarkSceneDirty(main);
            if (!EditorSceneManager.SaveScene(main)) throw new IOException("Could not save Main.");
            AssetDatabase.SaveAssets();
            Debug.Log("[Monster Digger] Zone 02 gameplay saved, including both Humanoid families, chest, encounter data and map markers.");
        }

        private static void ConfigureVariants(BodyPartDefinition[] parts)
        {
            foreach (var part in parts)
            {
                using var data = new SerializedObject(part);
                bool warrior = part.Family == "VioletSkeletonWarrior";
                data.FindProperty("rarity").enumValueIndex = (int)(warrior ? PartRarity.Rare : PartRarity.Uncommon);
                if (warrior && part.Slot == AnatomicalSlot.Head)
                {
                    data.FindProperty("health").intValue = 7;
                    Accessory(data, $"{VendorProps}helmet.prefab", new Vector3(0f, .13f, -.012f), Vector3.zero, .36f);
                }
                if (warrior && part.Slot == AnatomicalSlot.Torso)
                    data.FindProperty("health").intValue = 27;
                if (warrior && part.Slot == AnatomicalSlot.LeftArm)
                {
                    data.FindProperty("shieldReduction").floatValue = .24f;
                    Accessory(data, $"{VendorProps}shield.prefab", new Vector3(.012f, -.012f, -.015f), new Vector3(0f, 90f, 35f), .38f);
                }
                if (warrior && part.Slot == AnatomicalSlot.RightArm)
                    data.FindProperty("power").intValue = 8;
                if (!warrior && part.Slot == AnatomicalSlot.RightArm)
                    data.FindProperty("shotRange").floatValue = 3.8f;
                if (!warrior && part.Slot == AnatomicalSlot.LeftArm)
                    data.FindProperty("strikeDelay").floatValue = .78f;
                if (!warrior && (part.Slot == AnatomicalSlot.LeftLeg || part.Slot == AnatomicalSlot.RightLeg))
                    data.FindProperty("speed").intValue = 7;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void Accessory(SerializedObject data, string source, Vector3 offset, Vector3 rotation, float scale)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            if (model == null) throw new InvalidOperationException($"Missing accessory {source}");
            data.FindProperty("rigidAccessory").objectReferenceValue = model;
            data.FindProperty("accessoryOffset").vector3Value = offset;
            data.FindProperty("accessoryAngles").vector3Value = rotation;
            data.FindProperty("accessoryScale").floatValue = scale;
        }

        internal static void ConfigureCatalog(GravediggerExploration exploration, BodyPartDefinition[] newParts)
        {
            using var data = new SerializedObject(exploration);
            var catalog = data.FindProperty("anatomyCatalog");
            var installed = Enumerable.Range(0, catalog.arraySize)
                .Select(index => (BodyPartDefinition)catalog.GetArrayElementAtIndex(index).objectReferenceValue)
                .Concat(newParts).Where(part => part != null).Distinct().ToArray();
            catalog.arraySize = installed.Length;
            for (int i = 0; i < installed.Length; i++)
                catalog.GetArrayElementAtIndex(i).objectReferenceValue = installed[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static BodyPartDefinition[] Parts(string family) => Enum.GetValues(typeof(AnatomicalSlot)).Cast<AnatomicalSlot>()
            .Select(slot => AssetDatabase.LoadAssetAtPath<BodyPartDefinition>($"{CreatureArt}/{family}_{slot}.asset")).ToArray();

        private static void ConfigureEncounters(ArmySector sector)
        {
            using var data = new SerializedObject(sector);
            data.FindProperty("protectBridgeFromCombat").boolValue = true;
            data.FindProperty("shotClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioArt}/CollectPop.wav");
            var encounters = data.FindProperty("encounters");
            encounters.arraySize = 6;
            WriteEncounter(encounters.GetArrayElementAtIndex(0), "first-skeleton", new Vector3(-2.2f, 0f, 27.1f),
                Parts("Skeleton"), 16, 3, 1.62f, 4f, 6f, 1.52f, 1f, AnatomicalSlot.Head, ArmySector.Arrival.Buried);
            WriteEncounter(encounters.GetArrayElementAtIndex(1), "wild-skeleton", new Vector3(11.25f, 0f, 39.1f),
                Parts("Skeleton"), 26, 4, 1.75f, 4.1f, 7f, 1.35f, 1f, AnatomicalSlot.LeftArm, ArmySector.Arrival.Patrol);
            WriteEncounter(encounters.GetArrayElementAtIndex(2), "corrupted-frankenstein", new Vector3(-10.2f, 0f, 36.3f),
                Parts("Skeleton"), 34, 6, 1.54f, 3.5f, 7f, 1.46f, 1.08f, AnatomicalSlot.Torso, ArmySector.Arrival.Dormant);
            WriteEncounter(encounters.GetArrayElementAtIndex(3), "grave-hybrid", new Vector3(-10.4f, 0f, 51.3f),
                Parts("VioletSkeletonWarrior"), 55, 9, 1.56f, 4.6f, 9f, 1.26f, 1.08f, AnatomicalSlot.LeftArm,
                ArmySector.Arrival.Resting);
            var boss = Parts("Skeleton");
            boss[(int)AnatomicalSlot.Torso] = Parts("Golem")[(int)AnatomicalSlot.Torso];
            WriteEncounter(encounters.GetArrayElementAtIndex(4), "skeleton-king", BossPosition, boss,
                168, 19, 1.43f, 4.8f, 9f, 1.65f, 1.58f, AnatomicalSlot.Torso, ArmySector.Arrival.Standing, true);
            WriteEncounter(encounters.GetArrayElementAtIndex(5), GuardId, new Vector3(14.25f, 0f, 42.35f),
                Parts("SkeletonPirate"), 36, 5, 1.83f, 5.1f, 8f, 1.44f, 1f, AnatomicalSlot.RightArm, ArmySector.Arrival.Standing);
            ConfigureEncounterStaging(encounters);

            var digs = data.FindProperty("digs");
            digs.arraySize = 10;
            AssignDig(digs, 6, new Vector3(-10.8f, 0f, 52.9f), "SkeletonPirate", "VioletSkeletonWarrior", AnatomicalSlot.Torso, .45f);
            AssignDig(digs, 7, new Vector3(-8.1f, 0f, 55.8f), "SkeletonPirate", "VioletSkeletonWarrior", AnatomicalSlot.LeftLeg, .40f);
            AssignDig(digs, 8, new Vector3(9f, 0f, 46.3f), "Skeleton", "SkeletonPirate", AnatomicalSlot.LeftArm, .65f);
            AssignDig(digs, 9, new Vector3(-5.3f, 0f, 58.2f), "SkeletonPirate", "VioletSkeletonWarrior", AnatomicalSlot.RightArm, .50f);
            var lid = (Transform)data.FindProperty("tombLid").objectReferenceValue;
            lid.parent.position = TombPosition;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureEncounterStaging(SerializedProperty encounters)
        {
            for (int i = 0; i < encounters.arraySize; i++)
            {
                var entry = encounters.GetArrayElementAtIndex(i);
                switch (entry.FindPropertyRelative("id").stringValue)
                {
                    case "first-skeleton":
                        Stage(ArmySector.Arrival.Buried, new Vector3(2.85f, 0f, 31.9f), 205f);
                        break;
                    case "wild-skeleton":
                        Stage(ArmySector.Arrival.Patrol, new Vector3(8.35f, 0f, 39.65f), 0f);
                        entry.FindPropertyRelative("patrolOffset").vector2Value = new Vector2(.48f, 1.8f);
                        break;
                    case "corrupted-frankenstein":
                        Stage(ArmySector.Arrival.Dormant, new Vector3(-10.2f, 0f, 36.3f), 147f);
                        break;
                    case "grave-hybrid":
                        Stage(ArmySector.Arrival.Resting, new Vector3(-12.15f, 0f, 51.25f), 65f);
                        break;
                }

                void Stage(ArmySector.Arrival arrival, Vector3 position, float heading)
                {
                    entry.FindPropertyRelative("arrival").enumValueIndex = (int)arrival;
                    entry.FindPropertyRelative("position").vector3Value = position;
                    entry.FindPropertyRelative("arrivalHeading").floatValue = heading;
                }
            }
        }

        private static void AssignDig(SerializedProperty digs, int index, Vector3 position, string family,
            string alternative, AnatomicalSlot slot, float alternativeChance)
        {
            var dig = digs.GetArrayElementAtIndex(index);
            dig.FindPropertyRelative("position").vector3Value = position;
            dig.FindPropertyRelative("part").objectReferenceValue = Parts(family)[(int)slot];
            dig.FindPropertyRelative("alternative").objectReferenceValue = Parts(alternative)[(int)slot];
            dig.FindPropertyRelative("alternativeChance").floatValue = alternativeChance;
        }

        private static void WriteEncounter(SerializedProperty encounter, string id, Vector3 position, BodyPartDefinition[] parts,
            int health, int damage, float speed, float awareness, float leash, float cooldown, float size,
            AnatomicalSlot reward, ArmySector.Arrival arrival, bool boss = false)
        {
            if (parts.Any(part => part == null)) throw new InvalidOperationException($"Missing anatomy for {id}");
            encounter.FindPropertyRelative("id").stringValue = id;
            encounter.FindPropertyRelative("victoryGold").intValue = MerchantAuthoring.VictoryGold(id);
            encounter.FindPropertyRelative("position").vector3Value = position;
            var anatomy = encounter.FindPropertyRelative("parts");
            anatomy.arraySize = parts.Length;
            for (int i = 0; i < parts.Length; i++) anatomy.GetArrayElementAtIndex(i).objectReferenceValue = parts[i];
            encounter.FindPropertyRelative("health").intValue = health;
            encounter.FindPropertyRelative("damage").intValue = damage;
            encounter.FindPropertyRelative("speed").floatValue = speed;
            encounter.FindPropertyRelative("awareness").floatValue = awareness;
            encounter.FindPropertyRelative("leash").floatValue = leash;
            encounter.FindPropertyRelative("attackInterval").floatValue = cooldown;
            encounter.FindPropertyRelative("scale").floatValue = size;
            encounter.FindPropertyRelative("reward").enumValueIndex = (int)reward;
            encounter.FindPropertyRelative("arrival").enumValueIndex = (int)arrival;
            encounter.FindPropertyRelative("boss").boolValue = boss;
        }

        private static TMP_FontAsset InstallCoinFeedback(ArmySector sector, ExplorationHud hud, Camera camera)
        {
            var wallet = sector.GetComponent<EconomyState>();
            var feedback = wallet.GetComponent<CoinRewardFeedback>();
            using var ui = new SerializedObject(hud);
            var counter = (TMP_Text)ui.FindProperty("gold").objectReferenceValue;
            if (feedback == null)
            {
                var clip = wallet.gameObject.AddComponent<AudioSource>();
                clip.playOnAwake = false;
                clip.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioArt}/CoinCollect.wav");
                var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(
                    "Assets/Brototo/Gameplay/Resources/GameAudio.mixer");
                clip.outputAudioMixerGroup = mixer.FindMatchingGroups("Sound FX")[0];
                feedback = wallet.gameObject.AddComponent<CoinRewardFeedback>();
                var coin = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Brototo/Gameplay/Prefabs/RewardCoin.prefab");
                feedback.Configure(coin, camera, counter.rectTransform, clip);
            }
            ui.FindProperty("coinFeedback").objectReferenceValue = feedback;
            ui.ApplyModifiedPropertiesWithoutUndo();
            return counter.font;
        }

        private static void InstallLandmarks(WorldMapProgress map)
        {
            using var data = new SerializedObject(map);
            var catalog = (WorldMapCatalog)data.FindProperty("catalog").objectReferenceValue;
            var zone = catalog.territories.Single(area => area.access == WorldMapCatalog.Access.NorthGate);
            zone.worldBounds = new Rect(-27f, 23f, 52f, 51f);
            zone.anatomyFamilies = zone.anatomyFamilies.Concat(ModularCreatureAuthoring.GothicFamilies).Distinct().ToArray();
            zone.landmarks.Single(item => item.kind == WorldMapCatalog.LandmarkKind.Boss).world = BossPosition;
            zone.landmarks.Single(item => item.kind == WorldMapCatalog.LandmarkKind.Tomb).world = TombPosition;
            zone.landmarks.Single(item => item.kind == WorldMapCatalog.LandmarkKind.Waystone).world = WaystonePosition;
            var waystone = (GameObject)data.FindProperty("waystone").objectReferenceValue;
            waystone.transform.position = WaystonePosition;
            if (zone.landmarks.All(item => item.id != ChestReward))
                zone.landmarks = zone.landmarks.Append(new WorldMapCatalog.Landmark
                {
                    id = ChestReward, title = "Guarded Chest", kind = WorldMapCatalog.LandmarkKind.Chest, world = ChestPosition
                }).ToArray();
            if (zone.objectives.All(item => item.id != ChestReward))
                zone.objectives = zone.objectives.Append(new WorldMapCatalog.Objective
                {
                    id = ChestReward, kind = WorldMapCatalog.ObjectiveKind.CoinReward, count = 1
                }).ToArray();
            EditorUtility.SetDirty(catalog);
        }

        private static void InstallTombPower(ArmySector sector, TMP_FontAsset font)
        {
            using var data = new SerializedObject(sector);
            Transform lid = (Transform)data.FindProperty("tombLid").objectReferenceValue;
            var power = data.FindProperty("tombPowerLabel");
            if (power.objectReferenceValue == null)
            {
                var caption = Caption(lid.parent, font, "", TombPosition + new Vector3(.3f, 1.65f, -.3f), 1.5f, .52f);
                caption.name = "Tomb power";
                var icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/MonsterDigger/Art/UI/Army/power.png");
                Emblem(caption.transform, icon, caption.transform.position + new Vector3(-.72f, 0f, 0f), .38f);
                caption.gameObject.SetActive(false);
                power.objectReferenceValue = caption;
            }
            data.FindProperty("requiredTombPower").intValue = 24;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddInteractionProps(Transform root, TMP_FontAsset font)
        {
            var props = new CemeteryPropLibrary(new[] { "iron-gate" });
            Transform group = CemeteryMapAuthoring.Group(root, "Zone 02 interaction props");
            const string vendorChest = "Assets/PickUp items pack/Prefab/Chest_wood.prefab";
            var chest = PlacePrefab(vendorChest, group, ChestPosition, .55f);
            chest.name = "Guarded treasure chest";
            Transform lid = chest.transform.Find("Chest_cap");
            if (lid == null) throw new InvalidOperationException("The existing chest needs a separate lid.");
            Bounds bounds = chest.GetComponentsInChildren<Renderer>().Aggregate(new Bounds(chest.transform.position, Vector3.zero),
                (sum, renderer) => { sum.Encapsulate(renderer.bounds); return sum; });
            chest.transform.position += Vector3.up * (ChestPosition.y - bounds.min.y);
            var lockVisual = props.Place(SectorGateAuthoring.Padlock, chest.transform, new Vector2(0f, -.69f), 0f, .37f);
            lockVisual.transform.localPosition += Vector3.up * .74f;
            Vector3 hinge = lid.InverseTransformPoint(lid.GetComponentInChildren<Renderer>().bounds.center);
            var chestController = chest.AddComponent<GuardedCemeteryChest>();
            using (var data = new SerializedObject(chestController))
            {
                data.FindProperty("coins").intValue = MerchantUpgrades.FirstChestCoins;
                data.FindProperty("lid").objectReferenceValue = lid;
                data.FindProperty("lockVisual").objectReferenceValue = lockVisual;
                data.FindProperty("openRotation").vector3Value = Mathf.Abs(hinge.x) > Mathf.Abs(hinge.z)
                    ? new Vector3(0f, 0f, 101f * Mathf.Sign(hinge.x)) : new Vector3(-101f * Mathf.Sign(hinge.z), 0f, 0f);
                var guards = data.FindProperty("guardDrops");
                guards.arraySize = 2;
                guards.GetArrayElementAtIndex(0).stringValue = "encounter/wild-skeleton";
                guards.GetArrayElementAtIndex(1).stringValue = "encounter/" + GuardId;
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            var gate = props.Fit("iron-gate", group, new Vector2(1f, 70.7f), 0f, new Vector3(3.2f, 2.35f, .22f));
            gate.name = "Closed swamp gate";
            var padlock = props.Place(SectorGateAuthoring.Padlock, group, new Vector2(1f, 70.48f), 0f, .52f);
            padlock.transform.localPosition += Vector3.up * 1.12f;
            var message = Caption(group, font, "Defeat the King", new Vector3(1f, 2.55f, 70.09f), 2f, .79f);
            EntranceSign(group, 2, 23f, font);

            var focus = CemeteryMapAuthoring.Group(group, "Mausoleum camera focus");
            focus.position = new Vector3(-3.3f, 0f, 64.3f);
            var approach = CemeteryMapAuthoring.Group(group, "Mausoleum approach");
            approach.position = new Vector3(-.2f, 0f, 55.5f);
            var reveal = group.gameObject.AddComponent<CemeteryMausoleum>();
            using (var data = new SerializedObject(reveal))
            {
                data.FindProperty("focus").objectReferenceValue = focus;
                data.FindProperty("approach").objectReferenceValue = approach;
                data.FindProperty("gateCaption").objectReferenceValue = message;
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            var settings = AssetDatabase.LoadAssetAtPath<Brototo.Lighting.LightingSettings>(
                "Assets/MonsterDigger/Art/Lighting/CemeteryNight.asset");
            var light = CemeteryMapAuthoring.Group(group, "Mausoleum violet halo");
            light.position = new Vector3(-4.5f, .045f, 64.1f);
            light.gameObject.AddComponent<FakeLightSource>().Configure(settings, new Color(.73f, .27f, 1f), 2.25f, .49f);
            var resting = PlacePrefab($"{VendorProps}skull.prefab", group, new Vector3(-5.3f, .08f, 30f), .43f);
            resting.name = "Inert funerary skull";
        }

        private static TextMeshPro Caption(Transform group, TMP_FontAsset font, string label, Vector3 position, float width, float height)
        {
            var node = new GameObject("World caption", typeof(RectTransform)).transform;
            node.SetParent(group, false);
            node.SetPositionAndRotation(position, Quaternion.Euler(55f, 0f, 0f));
            var text = node.gameObject.AddComponent<TextMeshPro>();
            text.font = font;
            text.text = label;
            text.fontSize = 2.4f;
            text.color = new Color(1f, .80f, .39f);
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(width, height);
            return text;
        }

        internal static void EntranceSign(Transform root, int zone, float shore, TMP_FontAsset font = null)
        {
            string boss = zone switch
            {
                2 => "01_skeleton_king",
                3 => null,
                4 => "03_cursed_pharaoh",
                5 => "04_alpha_werewolf",
                _ => throw new ArgumentOutOfRangeException(nameof(zone))
            };
            font ??= SwampAuthoring.Asset<TMP_FontAsset>(
                "Assets/Layer Lab/GUI-TheStone/ResourceData/Fonts/Changa-Bold_Underlay SDF.asset");
            var portrait = zone == 3 ? SwampAuthoring.FrankensteinPortrait : SwampAuthoring.Asset<Sprite>(
                $"Assets/MonsterDigger/Art/UI/WorldMap/boss_portraits/{boss}.png");
            var caption = new Vector3(0f, 5.94f, shore + 2.32f);
            Caption(root, font, $"ZONE {zone}", caption, 1.25f, .56f).name = $"Zone {zone:00} sign";
            Emblem(root, portrait, caption + new Vector3(0f, .55f, .11f), .55f,
                zone == 2 ? "Skeleton King emblem" : $"Zone {zone:00} emblem");
        }

        private static void Emblem(Transform root, Sprite portrait, Vector3 position, float width, string name = "Power icon")
        {
            if (portrait == null) return;
            var node = CemeteryMapAuthoring.Group(root, name);
            node.SetPositionAndRotation(position, Quaternion.Euler(55f, 0f, 0f));
            node.localScale = Vector3.one * (width / portrait.bounds.size.x);
            node.gameObject.AddComponent<SpriteRenderer>().sprite = portrait;
        }

        private static GameObject PlacePrefab(string path, Transform parent, Vector3 position, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException($"Missing Unity prefab {path}");
            var result = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            result.transform.position = position;
            result.transform.localScale *= scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(result.transform);
            return result;
        }
    }
}
