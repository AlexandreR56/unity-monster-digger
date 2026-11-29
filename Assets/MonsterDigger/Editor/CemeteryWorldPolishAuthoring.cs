using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Brototo.Lighting;
using Brototo.Gameplay;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    public static class CemeteryWorldPolishAuthoring
    {
        private const string Art = "Assets/MonsterDigger/Art/Cemetery/Polish";
        private const string Props = "Assets/MonsterDigger/Art/Cemetery/Props";
        private const string Marker = "Cemetery Ground Details";
        private const float Cell = 20f;
        private static readonly string[] Additions = { "candle-single", "candle-group", "jack-o-lantern",
            "cemetery-sarcophagus", "hooded-angel-statue", "cemetery-ghost" };
        private static readonly Color DetailTint = new(.66f, .69f, .90f, .91f);

        [MenuItem("Tools/Monster Digger/Install world polish")]
        public static void Install()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            var roots = scene.GetRootGameObjects();
            var map = roots.Single(node => node.name == "Cemetery Layout").transform;
            var terrain = roots.Single(node => node.name == "Cemetery Ground").GetComponent<Terrain>();
            var manager = roots.Single(node => node.name == "GameManager");
            var view = roots.Single(node => node.name == "Main Camera");
            var player = roots.Single(node => node.name == "Gravedigger");
            var night = roots.Single(node => node.name == "Cemetery Lighting").transform;

            var imported = Additions.Where(name => File.Exists($"{Props}/{name}/{name}.fbx")).ToArray();
            foreach (var layer in terrain.terrainData.terrainLayers)
                if (layer.name == "Mossy Stone" && (Mathf.Approximately(layer.tileSize.x, 3.4f) ||
                    Mathf.Approximately(layer.tileSize.x, 2.65f)))
                {
                    Undo.RecordObject(layer, "Scale the cobblestone pattern");
                    layer.tileSize = Vector2.one * 2.49f;
                    EditorUtility.SetDirty(layer);
                    VaryCobblestoneBlend(terrain.terrainData);
                }
            var library = new CemeteryPropLibrary(imported);
            var old = map.Find("Cemetery Compositions");
            if (old == null)
                SoftenTerrainBlend(terrain.terrainData);
            if (old != null)
                Undo.DestroyObjectImmediate(old.gameObject);
            var compositions = Group(map, "Cemetery Compositions");
            BuildCompositions(library, imported, compositions, terrain, view.transform,
                manager.GetComponentsInChildren<ExcavationSite>(true).Select(site =>
                    new Vector2(site.transform.position.x, site.transform.position.z)).ToArray());

            BuildDetails(map, terrain, roots.SingleOrDefault(node => node.name == Marker));
            ConfigureExcavation(manager);
            ConfigureCanopy(map);
            ConfigureOcclusion(map, manager, view.GetComponent<Camera>(), player.transform);
            CemeteryNightLightingAuthoring.RefreshWorldLighting(map, night, player.transform);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save World Polish in Main.");
            Debug.Log($"World polish installed. {imported.Length} new Meshy props available for the compositions.");
        }

        [MenuItem("Tools/Monster Digger/Soften painted terrain transitions")]
        private static void SoftenCurrentTerrain()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            SoftenTerrainBlend(scene.GetRootGameObjects().Single(node => node.name == "Cemetery Ground").GetComponent<Terrain>().terrainData);
            AssetDatabase.SaveAssets();
        }

        private static void SoftenTerrainBlend(TerrainData terrain)
        {
            int width = terrain.alphamapWidth, height = terrain.alphamapHeight;
            float[,,] source = terrain.GetAlphamaps(0, 0, width, height);
            var painted = (float[,,])source.Clone();
            for (int y = 1; y < height - 1; y++)
            for (int x = 1; x < width - 1; x++)
            for (int layer = 0; layer < terrain.alphamapLayers; layer++)
                painted[y, x, layer] = source[y, x, layer] * .64f + .09f *
                    (source[y - 1, x, layer] + source[y + 1, x, layer] +
                     source[y, x - 1, layer] + source[y, x + 1, layer]);
            Undo.RegisterCompleteObjectUndo(terrain, "Soften painted terrain transitions");
            terrain.SetAlphamaps(0, 0, painted);
            EditorUtility.SetDirty(terrain);
        }

        private static void VaryCobblestoneBlend(TerrainData terrain)
        {
            var layers = terrain.terrainLayers;
            int stone = Array.FindIndex(layers, layer => layer.name == "Mossy Stone");
            int moss = Array.FindIndex(layers, layer => layer.name == "Dirt and Grass");
            if (stone < 0 || moss < 0)
                return;
            int width = terrain.alphamapWidth, height = terrain.alphamapHeight;
            var paint = terrain.GetAlphamaps(0, 0, width, height);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float noise = Mathf.InverseLerp(.39f, .72f, Mathf.PerlinNoise(x * .023f + 12.1f, y * .027f + 3.7f));
                float growth = paint[y, x, stone] * noise * .27f;
                paint[y, x, stone] -= growth;
                paint[y, x, moss] += growth;
            }
            Undo.RegisterCompleteObjectUndo(terrain, "Vary moss across stone paths");
            terrain.SetAlphamaps(0, 0, paint);
            EditorUtility.SetDirty(terrain);
        }

        private static void BuildCompositions(CemeteryPropLibrary library, string[] imported, Transform compositions,
            Terrain terrain, Transform view, Vector2[] excavationSites)
        {
            var routes = new CemeteryMapLayout();
            var grave = Composition(library, "GraveCluster",
                (CemeteryPropLibrary.ClassicTombstone, -.40f, .34f, -15, .91f),
                ("rounded-tombstone", .55f, .54f, 10, .81f),
                ("broken-tombstone", -.38f, -.49f, 27, .57f),
                ("rock-small", .68f, -.31f, 42, .22f),
                ("candle-single", .14f, -.52f, 12, .24f));
            var old = Composition(library, "OldGraveCluster",
                ("broken-tombstone", -.42f, .20f, 20, .94f),
                ("rounded-tombstone", .62f, .38f, -9, .72f),
                ("broken-tombstone", .08f, -.64f, -29, .47f));
            var rocks = Composition(library, "RockCluster",
                ("rock-medium", 0, .17f, 18, .42f), ("rock-small", -.43f, -.1f, 51, .23f),
                ("rock-small", .36f, -.26f, -27, .30f));
            var fenced = Composition(library, "FencedGrave",
                ("rounded-tombstone", 0f, .19f, -8, 1.0f),
                ("broken-tombstone", -.65f, -.22f, 11, .68f),
                ("iron-fence-panel", 0, .97f, 7, .60f),
                ("stone-post", .73f, .91f, 4, .69f));
            var grove = Composition(library, "DeadTreeComposition",
                ("dead-tree-02", 0, 0, 19, 2.35f),
                ("rock-small", -.61f, -.25f, 51, .33f),
                ("rock-medium", .69f, .11f, 22, .47f));
            var placed = new List<Vector2>();
            foreach (var (prefab, point, yaw, scale) in new[]
            {
                (grave, new Vector2(4.3f, -.3f), 18f, 1f), (grave, new Vector2(-4.8f, 4.4f), -24f, .92f),
                (grave, new Vector2(-4.35f, -2.6f), 21f, .88f), (old, new Vector2(5.85f, 1.45f), -13f, .86f),
                (old, new Vector2(-7.1f, -1.45f), -18f, .95f), (old, new Vector2(-45.7f, 17.6f), -32f, .92f),
                (fenced, new Vector2(7.8f, 3.0f), 11f, 1f), (fenced, new Vector2(61.2f, 11.8f), 18f, 1f),
                (fenced, new Vector2(-3.18f, -7.8f), -21f, .85f), (fenced, new Vector2(55.3f, 7.2f), 13f, .94f),
                (rocks, new Vector2(6.15f, -.79f), 34f, 1f), (rocks, new Vector2(-7.8f, 10.1f), 19f, .85f),
                (grove, new Vector2(7.25f, 7.36f), 29f, .96f), (grove, new Vector2(-44.4f, 17.95f), -12f, 1.07f)
            })
                Place(prefab, point, yaw, scale);
            foreach (var point in new[] { new Vector2(-41.4f, 19.25f), new Vector2(-64.7f, 18.9f),
                new Vector2(57.7f, 15.6f), new Vector2(-11f, -10.6f) })
                Place(fenced, point, -18f, .88f);

            if (imported.Contains("cemetery-sarcophagus") && imported.Contains("candle-group"))
            {
                var sarcophagus = Composition(library, "SarcophagusVigil",
                    ("cemetery-sarcophagus", 0, 0, -8, .94f), ("candle-group", -.70f, -.43f, 31, .30f),
                    ("rock-small", .51f, -.42f, 42, .18f), ("rock-small", .72f, .36f, 33, .16f));
                Place(sarcophagus, new Vector2(-3.65f, 5.9f), -12f, 1f);
                Place(sarcophagus, new Vector2(60.4f, 5.13f), 12f, 1.34f);
                Place(sarcophagus, new Vector2(55.4f, 3.1f), -14f, 1.18f);
            }
            if (imported.Contains("hooded-angel-statue") && imported.Contains("candle-single"))
            {
                var statue = Composition(library, "AngelVigil",
                    ("hooded-angel-statue", 0, 0, 0, 2.04f), ("candle-single", -.59f, -.39f, 14, .25f),
                    ("candle-group", .50f, -.35f, 31, .29f));
                Place(statue, new Vector2(3.4f, -6.85f), -12f, 1f);
                Place(statue, new Vector2(-46.8f, 15.6f), 19f, 1.22f);
            }
            if (imported.Contains("jack-o-lantern"))
            {
                var pumpkins = Composition(library, "PumpkinPair",
                    ("jack-o-lantern", -.14f, .11f, 15, .31f), ("jack-o-lantern", .31f, -.08f, -21, .22f));
                Place(pumpkins, new Vector2(-2.55f, -3.8f), -8f, 1f);
                Place(pumpkins, new Vector2(-9.5f, 6.55f), 19f, 1f);
                Place(pumpkins, new Vector2(8.4f, -7.8f), 19f, 1f);
            }
            if (imported.Contains("cemetery-ghost"))
            {
                var ghost = Composition(library, "DecorativeGhost", ("cemetery-ghost", 0, 0, 4, .60f));
                int index = 0;
                foreach (Vector2 point in new[] { new Vector2(-4.4f, 2.7f), new Vector2(-45.5f, 12.2f), new Vector2(63, 9.7f) })
                {
                    var actor = (GameObject)PrefabUtility.InstantiatePrefab(ghost, compositions);
                    actor.transform.position = Ground(terrain, point, .53f);
                    actor.AddComponent<DecorativeGhost>().Configure(view, index++ * 2.8f);
                }
            }

            void Place(GameObject prefab, Vector2 point, float yaw, float scale)
            {
                if (!routes.ClearOfRoutes(point, .41f) || placed.Any(existing => (point - existing).sqrMagnitude < 1.18f) ||
                    excavationSites.Any(site => (point - site).sqrMagnitude < 2.8f))
                    return;
                Vector3 position = Ground(terrain, point, 0);
                if (Physics.OverlapBox(position + Vector3.up * .36f, new Vector3(.43f, .31f, .43f))
                    .Any(collider => collider is not TerrainCollider))
                    return;
                var node = (GameObject)PrefabUtility.InstantiatePrefab(prefab, compositions);
                node.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
                node.transform.localScale = Vector3.one * scale;
                placed.Add(point);
            }
        }

        private static GameObject Composition(CemeteryPropLibrary library, string name,
            params (string Asset, float X, float Z, float Yaw, float Height)[] pieces)
        {
            const string folder = Art + "/Compositions";
            Directory.CreateDirectory(folder);
            var root = new GameObject(name);
            try
            {
                foreach (var item in pieces)
                    library.Place(item.Asset, root.transform, new Vector2(item.X, item.Z), item.Yaw, item.Height);
                return PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{name}.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildDetails(Transform map, Terrain terrain, GameObject previous)
        {
            if (previous != null)
                Undo.DestroyObjectImmediate(previous);
            var root = new GameObject(Marker);
            Undo.RegisterCreatedObjectUndo(root, "Add batched ground details");
            var materials = GroundMaterial();
            var chunks = new Dictionary<Vector2Int, GroundTile>();
            var random = new System.Random(8471);
            foreach (Transform node in map.GetComponentsInChildren<Transform>(true))
            {
                string key = node.name.ToLowerInvariant();
                bool tree = key.StartsWith("dead-tree", StringComparison.Ordinal);
                bool grave = key.Contains("tombstone");
                bool rock = key.StartsWith("rock-", StringComparison.Ordinal);
                bool masonry = key.StartsWith("tesla coil", StringComparison.Ordinal) ||
                    key is "stone-wall" or "stone-post" or "gothic-lamppost" or "experiment bed" or
                    "cemetery-sarcophagus" or "hooded-angel-statue" or "jack-o-lantern" or "candle-group";
                if (!tree && !grave && !rock && !masonry)
                    continue;
                var mesh = node.GetComponentInChildren<MeshRenderer>();
                if (mesh == null)
                    continue;
                Vector3 world = node.position;
                Vector2 point = new(world.x, world.z);
                Vector3 size = RotatedSize(mesh, node);
                float width = tree ? Mathf.Min(1.95f, size.x * .52f) : Mathf.Max(.36f, size.x * 1.29f + .25f);
                float length = tree ? Mathf.Min(1.66f, size.z * .57f) : Mathf.Max(.38f, size.z * 1.30f + .33f);
                Add(point, new Vector2(width, length), node.eulerAngles.y, tree ? 1 : 0,
                    new Color(1, 1, 1, masonry ? .66f : .79f), .010f);
                if (grave || tree || (rock && random.Next(4) == 0))
                {
                    float yaw = random.Next(360);
                    Vector2 offset = new(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
                    int index = tree ? random.Next(12, 16) : grave ? random.Next(2, 12) : random.Next(20, 26);
                    float scale = tree ? 1.15f : Mathf.Lerp(.30f, .61f, (float)random.NextDouble());
                    Add(point + offset * (tree ? .64f : .40f), Vector2.one * scale, yaw, index, DetailTint, .018f);
                    if (random.Next(3) == 0)
                        Add(point - offset * .48f, Vector2.one * .48f, -yaw, random.Next(16, 20), DetailTint, .019f);
                }
                if (key is "cemetery-sarcophagus" or "hooded-angel-statue" or "gothic-lamppost")
                {
                    var edge = node.right * Mathf.Max(.25f, size.x * .43f);
                    Add(point + new Vector2(edge.x, edge.z), new Vector2(.56f, .42f), node.eulerAngles.y,
                        random.Next(8, 12), DetailTint, .018f);
                }
            }
            foreach (var (x, z, sprite, scale) in new[]
            {
                (-2.3f, -1.4f, 16, .64f), (2.2f, .8f, 17, .60f), (-3.1f, 5.4f, 11, .63f),
                (-7.35f, 5.25f, 7, .74f), (-9.0f, 8.0f, 19, .63f), (-9.5f, 7.05f, 20, .76f),
                (-47.3f, 14.8f, 27, .38f), (58.1f, 6.9f, 28, .43f)
            })
                Add(new Vector2(x, z), Vector2.one * scale, random.Next(360), sprite, DetailTint, .018f);

            string tiles = Art + "/Tiles";
            Directory.CreateDirectory(tiles);
            foreach (var (position, tile) in chunks)
            {
                string name = $"Ground {position.x} {position.y}";
                var obj = Group(root.transform, name);
                obj.position = Origin(position);
                var renderer = obj.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = materials;
                FakeLightSource.PrepareRenderer(renderer);
                obj.gameObject.AddComponent<MeshFilter>().sharedMesh = Save(tile.Mesh(name), $"{tiles}/{name}.asset");
            }

            void Add(Vector2 point, Vector2 size, float yaw, int sprite, Color color, float lift)
            {
                var cell = new Vector2Int(Mathf.FloorToInt(point.x / Cell), Mathf.FloorToInt(point.y / Cell));
                if (!chunks.TryGetValue(cell, out var tile))
                    chunks.Add(cell, tile = new GroundTile());
                tile.Add(Ground(terrain, point, lift) - Origin(cell), size, yaw, sprite, color);
            }
        }

        private static Vector3 RotatedSize(MeshRenderer renderer, Transform root)
        {
            var box = renderer.GetComponent<MeshFilter>().sharedMesh.bounds;
            var local = Quaternion.Inverse(root.rotation);
            Vector3 min = Vector3.one * float.PositiveInfinity, max = -min;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? box.min.x : box.max.x,
                    (i & 2) == 0 ? box.min.y : box.max.y, (i & 4) == 0 ? box.min.z : box.max.z);
                Vector3 point = local * renderer.transform.TransformPoint(corner);
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }
            return max - min;
        }

        private static void ConfigureExcavation(GameObject manager)
        {
            var hud = manager.GetComponentInChildren<ExplorationHud>(true);
            using (var controls = new SerializedObject(hud))
            {
                var inventory = ((UnityEngine.UI.Button)controls.FindProperty("shortcuts").GetArrayElementAtIndex(0).objectReferenceValue);
                if (!inventory.TryGetComponent<ButtonPressBounce>(out _))
                    Undo.AddComponent<ButtonPressBounce>(inventory.gameObject);
            }
            Sprite marker = SpriteAt("Discovery");
            Sprite[] soil = Enumerable.Range(1, 3).Select(i => SpriteAt($"Mound{i}")).ToArray();
            Sprite spoil = SpriteAt("Mound4");
            Sprite dust = SpriteAt("Dust");
            foreach (var site in manager.GetComponentsInChildren<ExcavationSite>(true))
            {
                using var settings = new SerializedObject(site);
                var hint = (LineRenderer)settings.FindProperty("hint").objectReferenceValue;
                ConfigureDiscoveryOutline(hint);
                var heap = settings.FindProperty("spoil");
                if (heap.objectReferenceValue == null)
                {
                    heap.objectReferenceValue = SpriteNode(site.transform, "Loosened earth", spoil, .044f, .49f);
                    settings.ApplyModifiedProperties();
                }
                if (settings.FindProperty("discoveryMarker").objectReferenceValue != null)
                    continue;
                var point = SpriteNode(site.transform, "Painted discovery marker", marker, .032f, .76f);
                var disturbed = SpriteNode(site.transform, "Progressive loose soil", soil[0], .068f, .83f);
                var find = (Transform)settings.FindProperty("find").objectReferenceValue;
                var part = settings.FindProperty("anatomy").objectReferenceValue;
                if (part != null)
                {
                    foreach (var old in find.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        Undo.RecordObject(old, "Use real anatomy for the find");
                        old.enabled = false;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(old);
                    }
                    var visual = Group(find, "Anatomy reward mesh");
                    var filter = visual.gameObject.AddComponent<MeshFilter>();
                    var renderer = visual.gameObject.AddComponent<MeshRenderer>();
                    FakeLightSource.PrepareRenderer(renderer);
                    settings.FindProperty("anatomyMesh").objectReferenceValue = filter;
                    settings.FindProperty("anatomyRenderer").objectReferenceValue = renderer;
                }
                settings.FindProperty("discoveryMarker").objectReferenceValue = point;
                settings.FindProperty("soil").objectReferenceValue = disturbed;
                var array = settings.FindProperty("impacts");
                array.arraySize = soil.Length;
                for (int i = 0; i < soil.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = soil[i];
                settings.ApplyModifiedProperties();
            }
            var effects = manager.GetComponent<ExplorationEffects>();
            using var feedback = new SerializedObject(effects);
            if (feedback.FindProperty("impactPuff").objectReferenceValue == null)
            {
                var puff = SpriteNode(manager.transform, "Painted impact puff", dust, .06f, 1f);
                feedback.FindProperty("impactPuff").objectReferenceValue = puff;
                feedback.ApplyModifiedProperties();
            }
            const string particles = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Assets/Graphics/cfxr star ab.mat";
            var sparks = manager.transform.Find("Discovery Glints");
            if (sparks != null)
                sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(particles);
        }

        private static void ConfigureDiscoveryOutline(LineRenderer line)
        {
            Undo.RecordObject(line, "Shape the discovery marker");
            Undo.RecordObject(line.gameObject, "Rename the discovery marker");
            line.gameObject.name = "Discovery outline";
            line.startWidth = line.endWidth = .026f;
            line.startColor = line.endColor = new Color(1f, .74f, .32f, .84f);
            line.positionCount = 41;
            for (int i = 0; i < line.positionCount; i++)
            {
                float theta = Mathf.PI * 2f * i / (line.positionCount - 1);
                float radius = .46f + .019f * Mathf.Sin(theta * 5.0f) + .014f * Mathf.Cos(theta * 3f);
                line.SetPosition(i, new Vector3(Mathf.Sin(theta) * radius, .046f, Mathf.Cos(theta) * radius));
            }
        }

        private static void ConfigureCanopy(Transform map)
        {
            var canopy = map.GetComponentInChildren<LaboratoryCanopy>(true);
            using var data = new SerializedObject(canopy);
            var roof = (Renderer)data.FindProperty("canopy").objectReferenceValue;
            data.FindProperty("fadeSurface").objectReferenceValue = FadeMaterial(roof.sharedMaterial, Art + "/CanopyFade.mat");
            data.ApplyModifiedProperties();
        }

        private static void ConfigureOcclusion(Transform map, GameObject manager, Camera view, Transform player)
        {
            var renderers = map.GetComponentsInChildren<Transform>(true)
                .Where(item => item.name is "dead-tree-01" or "dead-tree-02")
                .Select(item => item.GetComponentInChildren<MeshRenderer>(true)).Where(renderer => renderer != null)
                .Distinct().ToArray();
            var occlusion = manager.GetComponent<CemeteryOcclusion>() ?? Undo.AddComponent<CemeteryOcclusion>(manager);
            using var data = new SerializedObject(occlusion);
            data.FindProperty("view").objectReferenceValue = view;
            data.FindProperty("player").objectReferenceValue = player;
            data.FindProperty("exploration").objectReferenceValue = manager.GetComponent<GravediggerExploration>();
            var trees = data.FindProperty("trees");
            var fades = data.FindProperty("fadeMaterials");
            trees.arraySize = fades.arraySize = renderers.Length;
            for (int i = 0; i < renderers.Length; i++)
            {
                Material solid = renderers[i].sharedMaterial;
                trees.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
                fades.GetArrayElementAtIndex(i).objectReferenceValue = FadeMaterial(solid, $"{Art}/{solid.name}Fade.mat");
            }
            data.ApplyModifiedProperties();
        }

        private static Material FadeMaterial(Material source, string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(source);
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_ZWrite", 0f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                material.SetShaderPassEnabled("ShadowCaster", false);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static SpriteRenderer SpriteNode(Transform parent, string name, Sprite image, float lift, float width)
        {
            var node = Group(parent, name);
            node.localPosition = Vector3.up * lift;
            node.localRotation = Quaternion.Euler(90, 0, 0);
            node.localScale = Vector3.one * (width / image.bounds.size.x);
            var renderer = node.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = image;
            renderer.enabled = false;
            return renderer;
        }

        private static Sprite SpriteAt(string name)
        {
            string path = $"{Art}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Material GroundMaterial()
        {
            const string path = Art + "/GroundDetails.mat";
            const string texture = Art + "/GroundDetails.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(texture);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Monster Digger/Cemetery Ground Details"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh Save(Mesh draft, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(draft, path);
                return draft;
            }
            EditorUtility.CopySerialized(draft, existing);
            Object.DestroyImmediate(draft);
            return existing;
        }

        private static Transform Group(Transform parent, string name)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(node, name);
            return node.transform;
        }

        private static Vector3 Ground(Terrain terrain, Vector2 point, float lift)
        {
            var world = new Vector3(point.x, 0, point.y);
            world.y = terrain.SampleHeight(world) + terrain.transform.position.y + lift;
            return world;
        }
        private static Vector3 Origin(Vector2Int point) => new(point.x * Cell, 0, point.y * Cell);

        private sealed class GroundTile
        {
            private static readonly Vector2[] Corners = { new(-.5f, -.5f), new(.5f, -.5f), new(.5f, .5f), new(-.5f, .5f) };
            private readonly List<Vector3> vertices = new();
            private readonly List<Vector2> uv = new();
            private readonly List<Color32> colors = new();
            private readonly List<int> indices = new();
            internal void Add(Vector3 point, Vector2 size, float yaw, int sprite, Color color)
            {
                int first = vertices.Count;
                var rotation = Quaternion.Euler(0, yaw, 0);
                for (int i = 0; i < Corners.Length; i++)
                {
                    Vector2 local = Vector2.Scale(Corners[i], size);
                    vertices.Add(point + rotation * new Vector3(local.x, 0, local.y));
                    Vector2 tile = new(sprite % 8, 3 - sprite / 8);
                    Vector2 corner = Corners[i] + Vector2.one * .5f;
                    uv.Add(Vector2.Scale(tile + Vector2.one * .008f + corner * .984f, new Vector2(.125f, .25f)));
                    colors.Add(color);
                }
                indices.Add(first); indices.Add(first + 2); indices.Add(first + 1);
                indices.Add(first); indices.Add(first + 3); indices.Add(first + 2);
            }

            internal Mesh Mesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetColors(colors);
                mesh.SetTriangles(indices, 0);
                return mesh;
            }
        }
    }
}
