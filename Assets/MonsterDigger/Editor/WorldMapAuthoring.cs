using System;
using System.IO;
using System.Linq;
using Brototo.Gameplay;
using Brototo.Movement;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Territory = MonsterDigger.WorldMap.WorldMapCatalog.Territory;
using Landmark = MonsterDigger.WorldMap.WorldMapCatalog.Landmark;
using LandmarkKind = MonsterDigger.WorldMap.WorldMapCatalog.LandmarkKind;
using Access = MonsterDigger.WorldMap.WorldMapCatalog.Access;

namespace MonsterDigger.Editor
{
    internal static class WorldMapAuthoring
    {
        private const string Art = "Assets/MonsterDigger/Art/UI/WorldMap/";
        private const string ResourcesFolder = "Assets/MonsterDigger/Resources/MonsterDigger";
        private const string Stone = "Assets/Layer Lab/GUI-TheStone/";
        private const string Picto = Stone + "ResourceData/Sprites/Components/Icon_PictoIcons_(orginal)/Icon_PictoIcon_";

        [MenuItem("Tools/Monster Digger/Install World Map")]
        public static void Install()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || scene.isDirty ||
                EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open saved Main in Edit Mode.");

            Directory.CreateDirectory(ResourcesFolder);
            AssetDatabase.Refresh();
            var exploration = Object.FindAnyObjectByType<GravediggerExploration>();
            var laboratory = Object.FindAnyObjectByType<LaboratoryController>();
            var sector = Object.FindAnyObjectByType<ArmySector>();
            var hud = Object.FindAnyObjectByType<ExplorationHud>(FindObjectsInactive.Include);
            var hudData = new SerializedObject(hud);
            var font = ((TMP_Text)hudData.FindProperty("gold").objectReferenceValue).font;
            var catalog = CreateCatalog(laboratory, sector);
            var art = CreateArt(catalog, font);

            var mapProgress = exploration.GetComponent<WorldMapProgress>() ??
                Undo.AddComponent<WorldMapProgress>(exploration.gameObject);
            var data = new SerializedObject(mapProgress);
            Set(data, "catalog", catalog);
            Set(data, "exploration", exploration);
            Set(data, "laboratory", laboratory);
            Set(data, "sector", sector);
            Set(data, "waystone", CreateWaystone(mapProgress.transform, catalog.territories[1].landmarks
                .Single(point => point.kind == LandmarkKind.Waystone).world, art.waystone));
            data.ApplyModifiedPropertiesWithoutUndo();

            var shortcuts = hudData.FindProperty("shortcuts");
            var map = (Button)shortcuts.GetArrayElementAtIndex(2).objectReferenceValue;
            map.name = "Map";
            map.interactable = true;
            ExplorationHudAuthoring.ConfigureNavigationIcon(map.transform, Load<Sprite>(Art + "ui/map.png"), 108f);
            if (map.GetComponent<ButtonPressBounce>() == null)
                Undo.AddComponent<ButtonPressBounce>(map.gameObject);
            Set(hudData, "mapButton", map);
            Set(hudData, "worldMap", mapProgress);
            MoveArmyPower(hudData);
            hudData.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("World map could not save Main.");
            Debug.Log($"[World Map] Installed {catalog.territories.Length} territories, {catalog.routes.Length} independent routes and 2 active territories.");
        }

        private static WorldMapCatalog CreateCatalog(LaboratoryController laboratory, ArmySector sector)
        {
            string path = Art + "WorldMapCatalog.asset";
            var existing = AssetDatabase.LoadAssetAtPath<WorldMapCatalog>(path);
            if (existing != null)
                return existing;

            var data = new SerializedObject(sector);
            var gate = (Transform)data.FindProperty("firstGate").objectReferenceValue;
            var blocker = gate.Find("Gate Collision");
            Vector3 gatePoint = blocker.position;
            Vector3 north = Vector3.Dot(blocker.forward, gatePoint) > 0f ? blocker.forward : -blocker.forward;
            var lab = new SerializedObject(laboratory);
            Vector3 entrance = ((Transform)lab.FindProperty("entrance").objectReferenceValue).position;
            Vector3 initial = ((PlayerMovement)lab.FindProperty("player").objectReferenceValue).transform.position;
            Vector3 labArrival = entrance + (initial - entrance).normalized * 2.05f;
            labArrival.y = initial.y;

            var boss = Enumerable.Range(0, data.FindProperty("encounters").arraySize)
                .Select(i => data.FindProperty("encounters").GetArrayElementAtIndex(i))
                .Single(entry => entry.FindPropertyRelative("boss").boolValue);
            Vector3 bossPoint = boss.FindPropertyRelative("position").vector3Value;
            string bossId = "encounter/" + boss.FindPropertyRelative("id").stringValue;
            var lid = (Transform)data.FindProperty("tombLid").objectReferenceValue;
            Vector3 waystone = FreePoint(gatePoint + north * 4.15f + Vector3.right * 1.65f);

            var result = ScriptableObject.CreateInstance<WorldMapCatalog>();
            result.territories = new[]
            {
                Make("safe-cemetery", "Luma", "Cemetery", "", "", Access.StartingTerritory, -241, -588),
                Make("abandoned-cemetery", "Ossia", "Cemetery", "Ossor",
                    "Revive your first creature", Access.NorthGate, 235, -558),
                Make("putrid-swamp", "Murka", "Swamp", "Frankenstein", "Coming soon", Access.Planned, -238, -224),
                Make("ancient-necropolis", "Khepra", "Desert", "Setek", "Coming soon", Access.Planned, 242, -212),
                Make("haunted-forest", "Sylva", "Forest", "Varko", "Coming soon", Access.Planned, -249, 126),
                Make("infernal-lands", "Ignis", "Volcano", "Azrak", "Coming soon", Access.Planned, 252, 143),
                Make("titan-ruins", "Titanor", "Mountain", "Koro", "Coming soon", Access.Planned, 247, 480),
                Make("kingdom-of-the-dead", "Noctis", "Night Realm", "Morven", "Coming soon", Access.Planned, -233, 511)
            };

            var safe = result.territories[0];
            safe.worldBounds = new Rect(-17, -17, 34, 34);
            safe.pathAnchor = new Vector2(133, -73);
            safe.landmarks = new[]
            {
                Point("laboratory", "Laboratory", LandmarkKind.Laboratory, labArrival, 3f),
                Point("north-gate", "North Gate", LandmarkKind.Gate, gatePoint, 3.2f)
            };
            safe.destinationId = "laboratory";
            safe.objectives = new[]
            {
                Objective(WorldMapCatalog.ObjectiveKind.AnatomicalSlots, "sector2/dig-", 6, true),
                Objective(WorldMapCatalog.ObjectiveKind.Landmark, "north-gate")
            };
            safe.reward = AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(
                "Assets/MonsterDigger/Art/Creatures/Mummy_Head.asset");
            safe.anatomyFamilies = new[] { "Skeleton", "Frankenstein", "Mummy", "Golem", "Demon", "Werewolf" };

            var northTerritory = result.territories[1];
            northTerritory.worldBounds = new Rect(-32, 17, 64, 42);
            northTerritory.pathAnchor = new Vector2(-133, -65);
            northTerritory.landmarks = new[]
            {
                Point("old-cemetery-waystone", "Old Cemetery Gate", LandmarkKind.Waystone, waystone, 3.3f),
                Point("skeleton-king", "Ossor", LandmarkKind.Boss, bossPoint, 8f, bossId),
                Point("monumental-tomb", "Monumental Tomb", LandmarkKind.Tomb, lid.position, 6f, "sector2/monumental-tomb")
            };
            northTerritory.destinationId = "old-cemetery-waystone";
            northTerritory.objectives = new[]
            {
                Objective(WorldMapCatalog.ObjectiveKind.AnatomicalSlots, "sector2/dig-", 6),
                Objective(WorldMapCatalog.ObjectiveKind.Landmark, "old-cemetery-waystone"),
                Objective(WorldMapCatalog.ObjectiveKind.Encounter, bossId),
                Objective(WorldMapCatalog.ObjectiveKind.Encounter, "sector2/monumental-tomb")
            };
            northTerritory.reward = AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(
                "Assets/MonsterDigger/Art/Creatures/Golem_Head.asset");
            northTerritory.anatomyFamilies = (string[])safe.anatomyFamilies.Clone();
            var bends = new[] { new Vector2(25, -108), new Vector2(-67, 45), new Vector2(0, -108),
                new Vector2(29, 52), new Vector2(0, -96), new Vector2(129, 10), new Vector2(0, -101) };
            result.routes = new WorldMapCatalog.Route[result.territories.Length - 1];
            for (int i = 0; i < result.territories.Length; i++)
            {
                var current = result.territories[i];
                current.neighbours = new[] { i > 0 ? result.territories[i - 1].id : null,
                    i + 1 < result.territories.Length ? result.territories[i + 1].id : null }
                    .Where(id => id != null).ToArray();
                if (i > 0)
                    result.routes[i - 1] = new WorldMapCatalog.Route
                    {
                        from = result.territories[i - 1].id, to = current.id, bend = bends[i - 1], bridge = i is 1 or 3 or 5 or 7
                    };
            }

            AssetDatabase.CreateAsset(result, path);
            return result;
        }

        private static Color32 PortraitGlow(string territoryId) => territoryId switch
        {
            "abandoned-cemetery" => new Color32(58, 100, 202, 255),
            "putrid-swamp" => new Color32(165, 88, 228, 255),
            "ancient-necropolis" => new Color32(17, 158, 181, 255),
            "haunted-forest" => new Color32(87, 239, 213, 255),
            "infernal-lands" => new Color32(255, 182, 56, 255),
            "titan-ruins" => new Color32(38, 100, 180, 255),
            "kingdom-of-the-dead" => new Color32(71, 241, 172, 255),
            _ => new Color32(81, 132, 216, 255)
        };

        private static WorldMapArt CreateArt(WorldMapCatalog catalog, TMP_FontAsset font)
        {
            string path = ResourcesFolder + "/WorldMap.asset";
            var portraitFrame = Load<Sprite>("Assets/MonsterDigger/Art/Creatures/PolishUI/AnatomyFrame.png");
            var palette = AssetDatabase.LoadAssetAtPath<WorldMapArt>(path);
            if (palette != null)
            {
                palette.territories.Single(t => t.id == "putrid-swamp").portrait = SwampAuthoring.FrankensteinPortrait;
                palette.portraitFrame = portraitFrame;
                palette.gate = Load<Sprite>(Picto + "Unlock.png");
                EditorUtility.SetDirty(palette);
                return palette;
            }

            var artwork = ScriptableObject.CreateInstance<WorldMapArt>();
            var biomes = Directory.GetFiles(Art + "biomes", "*.png").OrderBy(name => name).Select(SpriteAt).ToArray();
            var silhouettes = Directory.GetFiles(Art + "boss_silhouettes", "*.png").OrderBy(name => name).Select(SpriteAt).ToArray();
            var portraits = Directory.GetFiles(Art + "boss_portraits", "*.png").OrderBy(name => name).Select(SpriteAt).ToArray();
            artwork.territories = catalog.territories.Select((territory, i) => new WorldMapArt.TerritoryArt
            {
                id = territory.id, illustration = biomes[i], silhouette = i > 0 ? silhouettes[i - 1] : null,
                portrait = territory.id == "putrid-swamp" ? SwampAuthoring.FrankensteinPortrait : i > 0 ? portraits[i - 1] : biomes[i],
                portraitGlow = PortraitGlow(territory.id)
            }).ToArray();
            artwork.portraitFrame = portraitFrame;
            artwork.fog = SpriteAt(Art + "effects/purple_fog.png");
            artwork.player = SpriteAt(Art + "ui/player_marker.png");
            artwork.laboratory = SpriteAt(Art + "ui/laboratory.png");
            artwork.waystone = SpriteAt(Art + "ui/teleport.png");
            artwork.gate = Load<Sprite>(Picto + "Unlock.png");
            artwork.lockFrame = Load<Sprite>(Picto + "Lock.png");
            artwork.skull = Load<Sprite>("Assets/MonsterDigger/Art/UI/Army/danger.png");
            artwork.crown = Load<Sprite>("Assets/MonsterDigger/Art/UI/Army/boss.png");
            artwork.font = font;
            artwork.teleportButton = Load<GameObject>(Stone + "Prefabs/Prefabs_Component_Buttons/Button_TextType-MainButton_Green.prefab");
            artwork.actionButton = Load<GameObject>(Stone + "Prefabs/Prefabs_Component_Buttons/Button_TextType-MainButton_Purple.prefab");
            artwork.closeButton = Load<GameObject>(Stone + "Prefabs/Prefabs_Demo_UI/Button_Close.prefab");

            var tile = WorldTerritoryView.CreateTemplate(font);
            try
            {
                artwork.territoryPrefab = PrefabUtility.SaveAsPrefabAsset(tile.gameObject, Art + "World Territory.prefab")
                    .GetComponent<WorldTerritoryView>();
            }
            finally
            {
                Object.DestroyImmediate(tile.gameObject);
            }

            BuildAtlas("World Landscape", biomes.Cast<Object>().Append(artwork.fog).ToArray());
            BuildAtlas("World Bosses", silhouettes.Concat(portraits).Cast<Object>().ToArray());
            AssetDatabase.CreateAsset(artwork, path);
            return artwork;
        }

        private static void BuildAtlas(string name, Object[] sprites)
        {
            string path = Art + name + ".spriteatlas";
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, path);
            }
            var packing = atlas.GetPackingSettings();
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.padding = 4;
            atlas.SetPackingSettings(packing);
            var packingPlatform = atlas.GetPlatformSettings("DefaultTexturePlatform");
            packingPlatform.maxTextureSize = 2048;
            atlas.SetPlatformSettings(packingPlatform);
            atlas.Add(sprites);
            EditorUtility.SetDirty(atlas);
        }

        private static void MoveArmyPower(SerializedObject hud)
        {
            var power = (TMP_Text)hud.FindProperty("armyPower").objectReferenceValue;
            var armyPage = (GameObject)hud.FindProperty("pages").GetArrayElementAtIndex(1).objectReferenceValue;
            if (power == null || power.transform.parent == armyPage.transform)
                return;
            power.transform.SetParent(armyPage.transform, false);
            power.rectTransform.anchorMin = power.rectTransform.anchorMax = new Vector2(.5f, .5f);
            power.rectTransform.anchoredPosition = new Vector2(130f, 162f);
            power.rectTransform.sizeDelta = new Vector2(142f, 90f);
            var icon = new GameObject("Army Power Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            icon.transform.SetParent(armyPage.transform, false);
            icon.rectTransform.anchoredPosition = new Vector2(-110f, 162f);
            icon.rectTransform.sizeDelta = Vector2.one * 100f;
            icon.sprite = Load<Sprite>("Assets/MonsterDigger/Art/UI/Army/power.png");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
        }

        private static GameObject CreateWaystone(Transform parent, Vector3 position, Sprite sprite)
        {
            var previous = parent.Find("Cemetery Waystone");
            if (previous != null)
                return previous.gameObject;
            var marker = new GameObject("Cemetery Waystone");
            marker.transform.SetParent(parent, true);
            Camera camera = Camera.main;
            marker.transform.SetPositionAndRotation(position + Vector3.up * .86f,
                camera != null ? camera.transform.rotation : Quaternion.Euler(46f, 0, 0));
            marker.transform.localScale = Vector3.one * .52f;
            var renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(.86f, .68f, 1f, .92f);
            marker.SetActive(false);
            return marker;
        }

        private static Vector3 FreePoint(Vector3 preferred)
        {
            Physics.SyncTransforms();
            for (int i = 0; i < 24; i++)
            {
                float angle = 2.399963f * i;
                Vector3 point = preferred + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (.34f * Mathf.Sqrt(i));
                if (!Physics.CheckSphere(point + Vector3.up * .66f, .44f, ~0, QueryTriggerInteraction.Ignore))
                    return point;
            }
            throw new InvalidOperationException("No clear waystone position beyond the north gate.");
        }

        private static Territory Make(string id, string title, string biome, string boss, string hint, Access access, float x, float y) =>
            new()
            {
                id = id, title = title, biome = biome, boss = boss, unlockHint = hint, access = access,
                position = new Vector2(x, y), size = new Vector2(500f, 458f), pathAnchor = new Vector2(0f, -72f),
                landmarks = Array.Empty<Landmark>(), objectives = Array.Empty<WorldMapCatalog.Objective>()
            };

        private static Landmark Point(string id, string title, LandmarkKind kind, Vector3 position, float radius, string encounter = null) =>
            new() { id = id, title = title, kind = kind, world = position, radius = radius, discoveryEncounter = encounter };

        private static WorldMapCatalog.Objective Objective(WorldMapCatalog.ObjectiveKind kind, string id, int count = 1, bool exclude = false) =>
            new() { kind = kind, id = id, count = count, excludePrefix = exclude };

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing world map asset " + path);

        private static Sprite SpriteAt(string path)
        {
            path = path.Replace('\\', '/');
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            int size = path.Contains("/ui/") ? 256 : 512;
            if (importer.textureType != TextureImporterType.Sprite || importer.maxTextureSize != size)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 256f;
                importer.maxTextureSize = size;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return Load<Sprite>(path);
        }

        private static void Set(SerializedObject data, string key, Object value) =>
            data.FindProperty(key).objectReferenceValue = value;
    }
}
