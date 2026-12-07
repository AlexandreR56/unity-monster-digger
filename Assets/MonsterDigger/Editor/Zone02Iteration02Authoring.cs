using System;
using System.IO;
using System.Linq;
using Brototo.Lighting;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class Zone02Iteration02Authoring
    {
        private const string MainPath = "Assets/MonsterDigger/Scenes/Main.unity";
        private const string ZonePath = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string Art = "Assets/MonsterDigger/Art/Cemetery/Zone02/";
        private const string Creatures = "Assets/MonsterDigger/Art/Creatures/";
        private const string Crown = "Assets/MonsterDigger/Art/Cemetery/Props/skeleton-king-crown/skeleton-king-crown-gameplay.prefab";
        private const string RoyalChest = "zone02/royal-chest";
        private const float RoyalScale = 12.32f;
        private const float RoyalWallOffset = 4.22f;
        private const float RoyalWallThickness = .59f;
        private static readonly Rect RoyalArena = new(-3.80f, 59.55f, 7.60f, 9.85f);
        private static readonly Vector3 RoyalMausoleumPosition = new(0f, .013f, 64.5f);
        private static readonly Vector3 Boss = new(0f, 0f, 65.3f);
        private static readonly Vector3 RoyalReward = new(0f, 0f, 68.7f);

        [MenuItem("Tools/Monster Digger/Install Zone 02 iteration 02")]
        public static void Install()
        {
            if (Application.isBatchMode && SceneManager.GetActiveScene().path != MainPath)
                EditorSceneManager.OpenScene(MainPath);
            Scene main = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || main.path != MainPath || main.isDirty || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Open saved Main on its own in Edit Mode.");
            AssetDatabase.Refresh();
            var building = Zone02ArtAuthoring.PrepareModel("RoyalOpenMausoleum");
            var statue = Zone02ArtAuthoring.PrepareModel("SkeletalWarriorStatue");
            var brazier = Zone02ArtAuthoring.PrepareModel("SkullBrazier");
            var tree = Zone02ArtAuthoring.PrepareModel("TwistedDeadTree", new Color(.46f, .29f, .30f));
            var helmet = CreateCrownReward();
            var sector = Object.FindAnyObjectByType<ArmySector>();
            TuneCombat(sector);
            InstallMassiveTomb(sector);
            RegisterReward(sector.GetComponent<GravediggerExploration>(), helmet);
            UpdateMap(Object.FindAnyObjectByType<WorldMapProgress>());
            InstallConnection(main);
            Scene zone = EditorSceneManager.OpenScene(ZonePath, OpenSceneMode.Additive);
            try
            {
                var terrain = zone.GetRootGameObjects().Single(root => root.GetComponent<MeshCollider>() != null).transform;
                var interactions = terrain.Find("Zone 02 interaction props");
                var existing = terrain.GetComponentsInChildren<Transform>(true).Single(node => node.name == "Ruined mausoleum");
                existing.gameObject.SetActive(false);
                var oldMagic = interactions.Find("Mausoleum magic");
                if (oldMagic != null) oldMagic.gameObject.SetActive(false);
                var oldHalo = interactions.Find("Mausoleum violet halo");
                if (oldHalo != null) oldHalo.gameObject.SetActive(false);
                var previousApproach = terrain.Find("Zone 02 scenery/Mausoleum approach");
                if (previousApproach != null) previousApproach.gameObject.SetActive(false);

                Transform composition = ReplaceGroup(terrain, "Zone 02 iteration 02");
                InstallSectors(composition, building, statue, brazier, tree);
                SetupRoyalChest(interactions, composition, helmet);
                SetupDiscovery(interactions);
                if (!EditorSceneManager.SaveScene(zone) || !EditorSceneManager.SaveScene(main))
                    throw new IOException("Unable to save Zone 02 or Main.");
                AssetDatabase.SaveAssets();
                Debug.Log("[Monster Digger] Zone 02 iteration 02 saved.");
            }
            finally
            {
                SceneManager.SetActiveScene(main);
                if (!zone.isDirty) EditorSceneManager.CloseScene(zone, true);
            }
        }

        [MenuItem("Tools/Monster Digger/Align royal mausoleum")]
        public static void AlignRoyalMausoleum()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Align the mausoleum in Edit Mode.");

            Scene main = SceneManager.GetSceneByPath(MainPath);
            Scene zone = SceneManager.GetSceneByPath(ZonePath);
            if (!main.isLoaded || main.isDirty || (zone.isLoaded && zone.isDirty))
                throw new InvalidOperationException("Open saved Main and save any edits in Zone 02.");

            bool opened = !zone.isLoaded;
            if (opened) zone = EditorSceneManager.OpenScene(ZonePath, OpenSceneMode.Additive);
            try
            {
                MeshCollider ground = zone.GetRootGameObjects().Single(root => root.GetComponent<MeshCollider>() != null)
                    .GetComponent<MeshCollider>();
                Transform royal = ground.transform.Find("Zone 02 iteration 02/07 - Royal mausoleum");
                Transform building = royal.Find("RoyalOpenMausoleum");
                building.localScale = Vector3.one * RoyalScale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(building);

                foreach (var (name, offset) in new[] { ("West wall collision", -RoyalWallOffset),
                             ("East wall collision", RoyalWallOffset) })
                {
                    Transform wall = royal.Find(name);
                    Vector3 position = wall.position;
                    position.x = RoyalMausoleumPosition.x + offset;
                    wall.position = position;
                    BoxCollider collider = wall.GetComponent<BoxCollider>();
                    Vector3 size = collider.size;
                    size.x = RoyalWallThickness;
                    collider.size = size;
                }

                var sector = main.GetRootGameObjects().Select(root => root.GetComponent<ArmySector>())
                    .Single(item => item != null);
                using var data = new SerializedObject(sector);
                var encounters = data.FindProperty("encounters");
                for (int i = 0; i < encounters.arraySize; i++)
                {
                    var item = encounters.GetArrayElementAtIndex(i);
                    if (item.FindPropertyRelative("id").stringValue != "skeleton-king") continue;
                    item.FindPropertyRelative("arena").rectValue = RoyalArena;
                    break;
                }
                data.ApplyModifiedPropertiesWithoutUndo();

                EditorSceneManager.MarkSceneDirty(zone);
                if (!EditorSceneManager.SaveScene(zone) || !EditorSceneManager.SaveScene(main))
                    throw new IOException("Unable to save the royal mausoleum.");
                var renderer = building.GetComponentInChildren<MeshRenderer>();
                int floorHits = 0;
                for (int z = 59; z <= 69; z++)
                    if (ground.Raycast(new Ray(new Vector3(0f, 2f, z), Vector3.down), out _, 3f))
                        floorHits++;
                Debug.Log($"[Royal mausoleum] Uniform scale {RoyalScale}, render size {renderer.bounds.size}. " +
                    $"Side colliders and boss arena aligned with the walls. Walkable floor: {floorHits}/11 samples.", building);
            }
            finally
            {
                if (opened && !zone.isDirty) EditorSceneManager.CloseScene(zone, true);
            }
        }

        private static void TuneCombat(ArmySector sector)
        {
            using var data = new SerializedObject(sector);
            var encounters = data.FindProperty("encounters");
            for (int i = 0; i < encounters.arraySize; i++)
            {
                var item = encounters.GetArrayElementAtIndex(i);
                switch (item.FindPropertyRelative("id").stringValue)
                {
                    case "first-skeleton":
                        Tune(item, 16, 3, 1.52f);
                        item.FindPropertyRelative("victoryGold").intValue = 8;
                        break;
                    case "corrupted-frankenstein":
                        Tune(item, 22, 4, 1.58f);
                        break;
                    case "wild-skeleton":
                        Tune(item, 24, 4, 1.48f);
                        break;
                    case "grave-hybrid":
                        Tune(item, 44, 7, 1.46f);
                        break;
                    case "zone02-chest-guard":
                        Tune(item, 29, 4, 1.68f);
                        break;
                    case "skeleton-king":
                        Tune(item, 120, 12, 1.95f);
                        item.FindPropertyRelative("position").vector3Value = Boss;
                        item.FindPropertyRelative("awareness").floatValue = 5.2f;
                        item.FindPropertyRelative("leash").floatValue = 6.1f;
                        item.FindPropertyRelative("attackWindup").floatValue = .47f;
                        item.FindPropertyRelative("arena").rectValue = RoyalArena;
                        break;
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Tune(SerializedProperty item, int health, int damage, float interval)
        {
            item.FindPropertyRelative("health").intValue = health;
            item.FindPropertyRelative("damage").intValue = damage;
            item.FindPropertyRelative("attackInterval").floatValue = interval;
        }

        private static void InstallMassiveTomb(ArmySector sector)
        {
            using var data = new SerializedObject(sector);
            var lid = (Transform)data.FindProperty("tombLid").objectReferenceValue;
            var source = lid.parent;
            var originalLabel = (TMP_Text)data.FindProperty("tombPowerLabel").objectReferenceValue;
            var existing = source.parent.Find("Massive crypt tomb");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            Transform root = Object.Instantiate(source, source.parent);
            root.name = "Massive crypt tomb";
            root.position = new Vector3(18.35f, 0f, 58.35f);
            root.localScale *= 1.18f;
            root.rotation = Quaternion.Euler(0f, -21f, 0f);
            var tomb = data.FindProperty("massiveTomb");
            tomb.FindPropertyRelative("id").stringValue = "sector2/massive-crypt-tomb";
            tomb.FindPropertyRelative("lid").objectReferenceValue = root.Find(lid.name);
            tomb.FindPropertyRelative("powerLabel").objectReferenceValue = root.Find(originalLabel.name).GetComponent<TMP_Text>();
            tomb.FindPropertyRelative("power").intValue = 40;
            tomb.FindPropertyRelative("workerRadius").floatValue = 2.05f;
            var rewards = tomb.FindPropertyRelative("rewards");
            rewards.arraySize = 2;
            rewards.GetArrayElementAtIndex(0).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(Creatures + "VioletSkeletonWarrior_Torso.asset");
            rewards.GetArrayElementAtIndex(1).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(Creatures + "SkeletonPirate_RightArm.asset");
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static BodyPartDefinition CreateCrownReward()
        {
            const string path = Creatures + "RoyalSkeleton_Head.asset";
            var head = AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(path);
            if (head == null)
            {
                head = Object.Instantiate(AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(Creatures + "Skeleton_Head.asset"));
                AssetDatabase.CreateAsset(head, path);
            }

            using var data = new SerializedObject(head);
            data.FindProperty("definitionId").stringValue = "skeleton/head/royal-crown";
            data.FindProperty("displayName").stringValue = "Crâne couronné";
            data.FindProperty("rarity").enumValueIndex = (int)PartRarity.Epic;
            data.FindProperty("health").intValue = 9;
            data.FindProperty("power").intValue = 4;
            data.FindProperty("rigidAccessory").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Crown);
            data.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/MonsterDigger/Art/UI/WorldMap/boss_portraits/01_skeleton_king.png");
            data.FindProperty("accessoryOffset").vector3Value = Vector3.up * .20f;
            data.ApplyModifiedPropertiesWithoutUndo();
            return head;
        }

        private static void RegisterReward(GravediggerExploration exploration, BodyPartDefinition reward)
        {
            using var data = new SerializedObject(exploration);
            var parts = data.FindProperty("anatomyCatalog");
            for (int i = 0; i < parts.arraySize; i++)
                if (parts.GetArrayElementAtIndex(i).objectReferenceValue == reward) return;
            parts.GetArrayElementAtIndex(parts.arraySize++).objectReferenceValue = reward;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpdateMap(WorldMapProgress map)
        {
            using var data = new SerializedObject(map);
            var catalog = (WorldMapCatalog)data.FindProperty("catalog").objectReferenceValue;
            var zone = catalog.territories.Single(area => area.access == WorldMapCatalog.Access.NorthGate);
            zone.landmarks.Single(item => item.kind == WorldMapCatalog.LandmarkKind.Boss).world = Boss;
            if (zone.landmarks.All(item => item.id != RoyalChest))
                zone.landmarks = zone.landmarks.Append(new WorldMapCatalog.Landmark
                {
                    id = RoyalChest, title = "Coffre royal", kind = WorldMapCatalog.LandmarkKind.Chest, world = RoyalReward,
                    discoveryEncounter = "encounter/skeleton-king"
                }).ToArray();
            if (zone.objectives.All(item => item.id != RoyalChest))
                zone.objectives = zone.objectives.Append(new WorldMapCatalog.Objective
                {
                    id = RoyalChest, kind = WorldMapCatalog.ObjectiveKind.CoinReward, count = 1
                }).ToArray();
            EditorUtility.SetDirty(catalog);
        }

        private static void InstallConnection(Scene main)
        {
            Transform layout = main.GetRootGameObjects().Single(root => root.name == "Cemetery Layout").transform;
            Transform bridge = layout.Find("Zone 01 to 02 - Bridge");
            Transform connection = ReplaceGroup(bridge, "Stone landing seams");
            var library = new CemeteryPropLibrary();
            for (int side = -1; side <= 1; side += 2)
            {
                library.Fit("stone-wall", connection, new Vector2(side * 2.45f, 16.8f), 90f, new Vector3(.65f, .91f, 1.5f));
                library.Fit("stone-wall", connection, new Vector2(side * 2.42f, 23.45f), 90f, new Vector3(.65f, .83f, 1.4f));
            }
            Transform backdrop = layout.Find("Cemetery void");
            using var layer = new SerializedObject(backdrop.GetComponent<CemeteryVoidParallax>());
            layer.FindProperty("abyss").objectReferenceValue = backdrop.Find("Night sky floor");
            layer.FindProperty("abyssMotion").floatValue = .10f;
            layer.FindProperty("cloudMotion").floatValue = .25f;
            layer.FindProperty("mistMotion").floatValue = .45f;
            layer.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InstallSectors(Transform root, GameObject mausoleum, GameObject statue, GameObject brazier, GameObject tree)
        {
            var props = new CemeteryPropLibrary();
            Transform arrival = CemeteryMapAuthoring.Group(root, "01 - Arrival");
            Place(tree, arrival, new Vector3(-4.3f, 0f, 27.1f), new Vector3(4.1f, 4.2f, 3.2f), 18f);
            Block(arrival, "Trunk collision", new Vector3(-4.3f, .65f, 27.1f), new Vector3(.76f, 1.3f, .80f));
            props.Place("broken-tombstone", arrival, new Vector2(-4.9f, 28.2f), 22f, .77f);

            Transform lower = CemeteryMapAuthoring.Group(root, "02 - Lower cemetery");
            props.Place("rounded-tombstone", lower, new Vector2(-12.2f, 35.1f), -15f, .65f);
            props.Place("broken-tombstone", lower, new Vector2(-13.65f, 36.1f), 13f, .8f);
            props.Place("rounded-tombstone", lower, new Vector2(-14.6f, 36.8f), 22f, 1.09f);

            Transform plaza = CemeteryMapAuthoring.Group(root, "03 - Funeral square");
            Place(statue, plaza, new Vector3(-3.3f, 0f, 42.8f), new Vector3(2.42f, 3.64f, 1.74f), 22f);
            Block(plaza, "Statue plinth", new Vector3(-3.3f, .43f, 42.8f), new Vector3(1.75f, .86f, 1.25f));
            Brazier(brazier, plaza, new Vector3(-5.1f, 0f, 41.4f));
            Brazier(brazier, plaza, new Vector3(-1.68f, 0f, 43.1f));

            Transform warriors = CemeteryMapAuthoring.Group(root, "04 - Warriors cemetery");
            props.Place("broken-tombstone", warriors, new Vector2(-10.2f, 49.5f), 43f, 1.1f);
            props.Place("broken-tombstone", warriors, new Vector2(-11.2f, 48.5f), 32f, .83f);
            props.Fit("iron-fence-panel", warriors, new Vector2(-13f, 52.3f), 18f, new Vector3(2.2f, .66f, .18f));
            var weapon = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "SkeletonSword.prefab");
            var discarded = (GameObject)PrefabUtility.InstantiatePrefab(weapon, warriors);
            discarded.transform.SetPositionAndRotation(new Vector3(-10.6f, .04f, 49.3f), Quaternion.Euler(84f, 43f, 0f));
            discarded.transform.localScale = Vector3.one * .72f;

            Transform crypt = CemeteryMapAuthoring.Group(root, "05 - Crypt");
            props.Fit("stone-wall", crypt, new Vector2(12.9f, 55.8f), 12f, new Vector3(4.2f, 1.05f, .52f));
            props.Fit("stone-wall", crypt, new Vector2(8.6f, 56.9f), -23f, new Vector3(2.7f, .75f, .64f));
            Brazier(brazier, crypt, new Vector3(13.45f, 0f, 53.75f));

            Transform treasury = CemeteryMapAuthoring.Group(root, "06 - Treasury");
            props.Fit("stone-wall", treasury, new Vector2(16.55f, 40.3f), 90f, new Vector3(3.2f, .66f, .48f));
            props.Fit("iron-fence-panel", treasury, new Vector2(14.55f, 44.55f), 15f, new Vector3(2.6f, .92f, .18f));

            Transform royal = CemeteryMapAuthoring.Group(root, "07 - Royal mausoleum");
            var building = (GameObject)PrefabUtility.InstantiatePrefab(mausoleum, royal);
            building.transform.SetPositionAndRotation(RoyalMausoleumPosition, Quaternion.Euler(0f, 180f, 0f));
            building.transform.localScale = Vector3.one * RoyalScale;
            Vector3 wallSize = new(RoyalWallThickness, 1.28f, 8.6f);
            Block(royal, "West wall collision", new Vector3(-RoyalWallOffset, .64f, 64.6f), wallSize);
            Block(royal, "East wall collision", new Vector3(RoyalWallOffset, .64f, 64.6f), wallSize);
            Brazier(brazier, royal, new Vector3(-3.45f, 0f, 67.5f));
            Brazier(brazier, royal, new Vector3(3.45f, 0f, 67.5f));
        }

        private static void SetupRoyalChest(Transform interactions, Transform root, BodyPartDefinition reward)
        {
            var template = interactions.GetComponentInChildren<GuardedCemeteryChest>(true);
            var royal = Object.Instantiate(template, root.Find("07 - Royal mausoleum"));
            royal.name = "Royal treasure chest";
            royal.transform.position = RoyalReward;
            using var data = new SerializedObject(royal);
            data.FindProperty("rewardId").stringValue = RoyalChest;
            data.FindProperty("coins").intValue = 38;
            data.FindProperty("anatomyReward").objectReferenceValue = reward;
            var guards = data.FindProperty("guardDrops");
            guards.arraySize = 1;
            guards.GetArrayElementAtIndex(0).stringValue = "encounter/skeleton-king";
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupDiscovery(Transform group)
        {
            group.Find("Mausoleum approach").position = new Vector3(0f, 0f, 55.9f);
            group.Find("Mausoleum camera focus").position = new Vector3(0f, 0f, 63.8f);
            using var data = new SerializedObject(group.GetComponent<CemeteryMausoleum>());
            var gate = (TMP_Text)data.FindProperty("gateCaption").objectReferenceValue;
            data.FindProperty("futureCaption").stringValue = "Marais déverrouillé\nÀ venir";
            data.FindProperty("triggerRadius").floatValue = 2.65f;
            gate.rectTransform.sizeDelta = new Vector2(3.8f, .92f);
            Transform previous = group.Find("Royal arena power recommendation");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var caption = Object.Instantiate(gate, group);
            caption.name = "Royal arena power recommendation";
            caption.text = "Puissance conseillée · 36";
            caption.fontSize = 1.35f;
            caption.transform.position = new Vector3(0f, 1.6f, 57.8f);
            caption.gameObject.SetActive(false);
            data.FindProperty("powerRecommendation").objectReferenceValue = caption;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Brazier(GameObject model, Transform group, Vector3 position)
        {
            var prop = Place(model, group, position, new Vector3(.81f, 1.13f, .81f), 12f);
            Transform socket = CemeteryMapAuthoring.Group(prop.transform, "Flame socket");
            socket.position = position + Vector3.up * .79f;
            var particles = socket.gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.38f, .72f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.60f, .90f);
            main.startSize = new ParticleSystem.MinMaxCurve(.28f, .48f);
            main.startColor = new Color(.76f, .38f, 1f, .54f);
            main.maxParticles = 12;
            var emission = particles.emission;
            emission.rateOverTime = 9f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = .065f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var fading = particles.colorOverLifetime;
            fading.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(.60f, 0f), new GradientAlphaKey(.78f, .18f), new GradientAlphaKey(0f, 1f) });
            fading.color = gradient;
            string path = Art + "Brazier Glow.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                    "Assets/MonsterDigger/Art/UI/WorldMap/effects/purple_fog.png");
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 2f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.One);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
                AssetDatabase.CreateAsset(material, path);
            }
            socket.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            var lighting = AssetDatabase.LoadAssetAtPath<Brototo.Lighting.LightingSettings>("Assets/MonsterDigger/Art/Lighting/CemeteryNight.asset");
            var glow = CemeteryMapAuthoring.Group(group, "Violet brazier glow");
            glow.position = position + Vector3.up * .033f;
            glow.gameObject.AddComponent<FakeLightSource>().Configure(lighting, new Color(.65f, .18f, .96f), 1.15f, .32f);
        }

        private static GameObject Place(GameObject prefab, Transform parent, Vector3 position, Vector3 size, float yaw)
        {
            var result = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            var bounds = result.GetComponentInChildren<MeshRenderer>().bounds;
            result.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            result.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            bounds = result.GetComponentInChildren<MeshRenderer>().bounds;
            result.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return result;
        }

        private static Transform ReplaceGroup(Transform parent, string name)
        {
            Transform prior = parent.Find(name);
            if (prior != null) Object.DestroyImmediate(prior.gameObject);
            return CemeteryMapAuthoring.Group(parent, name);
        }

        private static void Block(Transform group, string name, Vector3 position, Vector3 size)
        {
            Transform node = CemeteryMapAuthoring.Group(group, name);
            node.position = position;
            node.gameObject.AddComponent<BoxCollider>().size = size;
        }
    }
}
