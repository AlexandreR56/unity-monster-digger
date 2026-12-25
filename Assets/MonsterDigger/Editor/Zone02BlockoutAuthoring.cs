using System;
using System.Collections.Generic;
using System.Linq;
using Brototo.Lighting;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using LightingSettings = Brototo.Lighting.LightingSettings;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class Zone02BlockoutAuthoring
    {
        private const string ScenePath = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string Folder = "Assets/MonsterDigger/Art/Cemetery/Zone02Blockout";
        private const string Menu = "Tools/Monster Digger/Install Zone 02 blockout";
        private const string DressingRoot = "Zone 02 scenery";
        private const float FarShore = 23f;
        private const float HalfBridge = 2.2f;
        private const float SafeRim = .65f;
        private const int SafeHeightmapResolution = 1025;
        private static readonly Vector2[] Shore =
        {
            new(-HalfBridge, FarShore), new(HalfBridge, FarShore), new(9f, 25f), new(16f, 31f),
            new(23f, 38f), new(25f, 48f), new(23f, 59f), new(16f, 68f), new(6f, 73f),
            new(-4f, 74f), new(-15f, 69f), new(-24f, 61f), new(-27f, 49f), new(-25f, 38f),
            new(-17f, 31f), new(-9f, 26f)
        };

        [MenuItem(Menu)]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before installing the blockout.");
            Scene main = SceneManager.GetActiveScene();
            if (main.path != CemeteryGroundAuthoring.ScenePath || main.isDirty || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Open saved Main on its own.");
            var sector = Object.FindAnyObjectByType<ArmySector>();
            var laboratory = sector.GetComponent<LaboratoryController>();
            var exploration = sector.GetComponent<GravediggerExploration>();
            var navigation = sector.GetComponent<CemeteryTapMovement>();
            var terrain = Object.FindAnyObjectByType<Terrain>();
            using var sectorData = new SerializedObject(sector);
            var boundary = sectorData.FindProperty("safeBoundary");
            Vector2[] safe = Enumerable.Range(0, boundary.arraySize)
                .Select(index => boundary.GetArrayElementAtIndex(index).vector2Value).ToArray();
            var layout = main.GetRootGameObjects().Single(root => root.name == "Cemetery Layout").transform;
            Vector2[] rim = OffsetOutline(safe, SafeRim);
            SerializedProperty firstDig = sectorData.FindProperty("digs").GetArrayElementAtIndex(0)
                .FindPropertyRelative("position");
            Vector3 entryFind = firstDig.vector3Value;
            if (!Inside(Shore, new Vector2(entryFind.x, entryFind.z)))
            {
                // The old first find sat just outside the new eastern edge of the landing.
                // Keep its index and anatomy so existing save records still resolve.
                firstDig.vector3Value = new Vector3(5f, 0f, 26.3f);
                sectorData.ApplyModifiedPropertiesWithoutUndo();
            }
            if (Object.FindAnyObjectByType<CemeteryTerritoryStreaming>() != null)
            {
                CloneSafeTerrain(terrain, rim);
                Floor("Safe ground navigation", layout, rim, Vector2.zero, null, "safe-ground", refresh: true);
                Cliff("Safe cliff", layout, rim, AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Cliff.mat"),
                    "safe-cliff", refresh: true);
                DressSafeRim(layout, rim);
                RemoveBridgeLandingSlabs(layout);
                BackBridgeDeck(layout.Find("Zone 01 to 02 - Bridge/Bridge ground navigation").GetComponent<MeshFilter>(),
                    AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Bridge wood.mat"));
                RetireLegacyScenery(main, layout, safe);
                SaveMain(main);
                return;
            }
            var gate = (Transform)sectorData.FindProperty("firstGate").objectReferenceValue;
            Vector3 gatePosition = gate.Find("Gate Collision").position;

            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/MonsterDigger/Art/Cemetery", "Zone02Blockout");
            Material cliff = Material("Cliff", new Color(.22f, .15f, .28f));
            Material soil = Material("Cold soil", new Color(.35f, .23f, .34f));
            Material paving = Material("Slate", new Color(.47f, .37f, .52f));
            Material wood = Material("Bridge wood", new Color(.37f, .23f, .20f));
            var props = new CemeteryPropLibrary();
            PrepareZoneScene(cliff, soil, paving, props);

            SceneManager.SetActiveScene(main);
            CloneSafeTerrain(terrain, rim);
            RetireLegacyScenery(main, layout, safe);
            var bridge = Group("Zone 01 to 02 - Bridge", layout);
            float start = gatePosition.z - .48f;
            var bridgeOutline = new[]
            {
                new Vector2(-HalfBridge, start), new Vector2(HalfBridge, start),
                new Vector2(HalfBridge, FarShore + .4f), new Vector2(-HalfBridge, FarShore + .4f)
            };
            MeshCollider oldGround = Floor("Safe ground navigation", layout, rim, Vector2.zero, null, "safe-ground");
            MeshCollider bridgeGround = Floor("Bridge ground navigation", bridge, bridgeOutline, new Vector2(0f, 20f),
                null, "bridge-ground");
            BackBridgeDeck(bridgeGround.GetComponent<MeshFilter>(), wood);
            Cliff("Safe cliff", layout, rim, cliff, "safe-cliff");
            DressSafeRim(layout, rim);
            for (float z = gatePosition.z + .08f; z < FarShore + .24f; z += .31f)
                Cube("Deck board", bridge, new Vector3(0f, -.10f, z), new Vector3(4.4f, .23f, .308f), wood);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 first = new Vector3(side * 2.16f, .42f, gatePosition.z + .05f);
                Vector3 last = new Vector3(side * 2.16f, .42f, FarShore + .04f);
                Barrier("Bridge railing", bridge, first, last, wood, .86f);
                for (int i = 0; i <= 4; i++)
                {
                    Vector3 position = Vector3.Lerp(first, last, i / 4f);
                    Cube("Bridge post", bridge, position, new Vector3(.21f, 1f, .21f), paving);
                }
            }
            Collider stop = Barrier("Far shore loading barrier", bridge,
                new Vector3(-HalfBridge, .6f, FarShore - .35f), new Vector3(HalfBridge, .6f, FarShore - .35f),
                null, 1.2f);

            var streaming = sector.gameObject.AddComponent<CemeteryTerritoryStreaming>();
            using (var data = new SerializedObject(streaming))
            {
                data.FindProperty("exploration").objectReferenceValue = exploration;
                data.FindProperty("laboratory").objectReferenceValue = laboratory;
                data.FindProperty("bridgeBarrier").objectReferenceValue = stop;
                data.FindProperty("destinationScene").stringValue = ScenePath;
                data.FindProperty("farShore").floatValue = FarShore;
                var floors = data.FindProperty("permanentSurfaces");
                floors.arraySize = 2;
                floors.GetArrayElementAtIndex(0).objectReferenceValue = oldGround;
                floors.GetArrayElementAtIndex(1).objectReferenceValue = bridgeGround;
                data.ApplyModifiedPropertiesWithoutUndo();
            }
            BindStreaming(laboratory, streaming);
            BindStreaming(navigation, streaming);
            sectorData.FindProperty("encounters").GetArrayElementAtIndex(0)
                .FindPropertyRelative("position").vector3Value = new Vector3(-2.2f, 0f, 27.1f);
            sectorData.ApplyModifiedPropertiesWithoutUndo();

            var scenes = EditorBuildSettings.scenes.Where(entry => entry.path != ScenePath).ToList();
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            SaveMain(main);
        }

        private static void SaveMain(Scene main)
        {
            EditorSceneManager.MarkSceneDirty(main);
            if (!EditorSceneManager.SaveScene(main))
                throw new InvalidOperationException("Could not save Main.");
            AssetDatabase.SaveAssets();
            Debug.Log("[Monster Digger] Zone 02 blockout and connected cemetery ground saved.");
        }

        private static void RetireLegacyScenery(Scene main, Transform layout, Vector2[] safe)
        {
            foreach (string child in new[] { "Outer Cemetery Wall", "Necropolis Boundary",
                "Sector 2 - Old Cemetery", "Sector 3 - Necropolis", "Sector 3 Gates" })
                layout.Find(child).gameObject.SetActive(false);
            var details = main.GetRootGameObjects().Single(root => root.name == "Cemetery Ground Details");
            foreach (var filter in details.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                string destination = $"{Folder}/Safe {filter.name}.asset";
                if (AssetDatabase.GetAssetPath(mesh) == destination || !mesh.isReadable)
                    continue;
                Vector3[] vertices = mesh.vertices;
                int[] triangles = mesh.triangles;
                var visible = new System.Collections.Generic.List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 middle = filter.transform.TransformPoint((vertices[triangles[i]] + vertices[triangles[i + 1]]
                        + vertices[triangles[i + 2]]) / 3f);
                    if (Inside(safe, new Vector2(middle.x, middle.z)))
                        visible.AddRange(new[] { triangles[i], triangles[i + 1], triangles[i + 2] });
                }
                if (visible.Count == 0)
                    filter.gameObject.SetActive(false);
                else if (visible.Count < triangles.Length)
                {
                    Mesh trimmed = Object.Instantiate(mesh);
                    trimmed.SetTriangles(visible, 0);
                    AssetDatabase.CreateAsset(trimmed, destination);
                    filter.sharedMesh = trimmed;
                }
            }
        }

        private static void PrepareZoneScene(Material cliff, Material soil, Material paving, CemeteryPropLibrary props)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var floor = Floor("Abandoned cemetery plateau", null, Shore, new Vector2(0f, 46f), soil, "zone02-ground");
            Transform root = floor.transform;
            Cliff("Abandoned cemetery cliff", root, Shore, cliff, "zone02-cliff");
            for (int i = 1; i < Shore.Length; i++)
                Barrier("Plateau edge", root, GroundPoint(Shore[i], .62f),
                    GroundPoint(Shore[(i + 1) % Shore.Length], .62f), null, 1.24f);

            Route(root, "Main path", paving, 2.6f, new(0, 23), new(1, 29), new(-2, 36), new(0, 42),
                new(2, 51), new(0, 60), new(1, 71));
            Route(root, "West loop", paving, 1.8f, new(-1, 29), new(-9, 33), new(-14, 43), new(-12, 53),
                new(-8, 58), new(0, 60));
            Route(root, "East loop", paving, 1.8f, new(0, 34), new(10, 36), new(15, 44), new(13, 53),
                new(8, 59), new(0, 60));
            Route(root, "Funerary crossroads", paving, 1.6f, new(-14, 43), new(-7, 45), new(0, 42), new(7, 44), new(15, 44));
            Place(root, "Entry sign placeholder", new(-2.6f, 24.7f), "stone-post", 1.9f, props);
            Place(root, "First skeleton tree", new(-4.4f, 28.1f), "dead-tree-01", 3.6f, props);
            Place(root, "Introduction tomb", new(4.5f, 29.8f), "broken-tombstone", 1.05f, props);
            Place(root, "Funerary crossroads landmark", new(-4.3f, 42.8f), "stone-post", 1.9f, props);
            Group("Dig pits", root).position = new Vector3(-12f, 0f, 37f);
            Group("Guarded chest court", root).position = new Vector3(13f, 0f, 40f);
            Group("Rare dig court", root).position = new Vector3(-11f, 0f, 53f);
            Group("Collective tomb court", root).position = new Vector3(12f, 0f, 53f);
            Group("Boss esplanade", root).position = new Vector3(0f, 0f, 61f);
            Place(root, "Mausoleum placeholder", new(-4.5f, 64.5f), "stone-gate-arch", 4f, props);
            Place(root, "Locked swamp gate placeholder", new(1f, 70.7f), "stone-gate-arch", 3.8f, props);
            Barrier("Swamp exit remains closed", root, new Vector3(-3.5f, .75f, 71.4f), new Vector3(5.5f, .75f, 71.4f),
                null, 1.5f);
            Dress(root, props);
            Zone02NaturalAuthoring.Compose(root);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save the abandoned cemetery scene.");
            EditorSceneManager.CloseScene(scene, true);
        }

        [MenuItem("Tools/Monster Digger/Dress Zone 02 blockout")]
        public static void DressInstalledZone()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play Mode before dressing Zone 02.");
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                if (scene.isDirty) throw new InvalidOperationException("Save Zone 02 before dressing it.");
                SceneManager.SetActiveScene(scene);
                Transform root = scene.GetRootGameObjects().Single(root => root.GetComponent<MeshCollider>() != null).transform;
                if (root.Find(DressingRoot) == null)
                    Dress(root, new CemeteryPropLibrary());
                else
                    DressPaving(root, AssetDatabase.LoadAssetAtPath<Texture2D>(
                        "Assets/MonsterDigger/Art/Cemetery/Ground/stone-and-grass.png"));
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save the dressed Zone 02 blockout.");
                AssetDatabase.SaveAssets();
                Debug.Log("[Monster Digger] Zone 02 scenery saved with reused props, surface textures and lantern halos.");
            }
            finally
            {
                if (previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (openedHere && !scene.isDirty) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void Dress(Transform root, CemeteryPropLibrary props)
        {
            const string groundArt = "Assets/MonsterDigger/Art/Cemetery/Ground";
            const string lightingArt = "Assets/MonsterDigger/Art/Lighting";
            Material lanternMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{lightingArt}/LamppostLit.mat");
            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>($"{lightingArt}/CemeteryNight.asset");
            var dirt = AssetDatabase.LoadAssetAtPath<Texture2D>($"{groundArt}/dark-dirt.png");
            var slabs = AssetDatabase.LoadAssetAtPath<Texture2D>($"{groundArt}/stone-and-grass.png");
            if (lanternMaterial == null || lighting == null || dirt == null || slabs == null)
                throw new InvalidOperationException("Zone 02 dressing requires the existing cemetery textures and lighting.");

            Material soil = SurfaceMaterial("Zone 02 soil", dirt, new Color(1.57f, 1.61f, 1.41f));
            Material rock = SurfaceMaterial("Zone 02 cliff", dirt, new Color(.49f, .43f, .62f));
            ApplySurface(root, soil, 4.8f);
            DressPaving(root, slabs);
            ApplySurface(root.Find("Abandoned cemetery cliff"), rock, 2.8f, cliff: true);

            Transform scenery = Group(DressingRoot, root);
            Transform gateside = Group("Arrival and graves", scenery);
            Transform west = Group("West burial grounds", scenery);
            Transform east = Group("East boundary and courtyard", scenery);
            Transform north = Group("Mausoleum approach", scenery);

            props.Place("broken-tombstone", gateside, new(-4.4f, 30.7f), 13f, .95f);
            props.Place(CemeteryPropLibrary.ClassicTombstone, gateside, new(5.4f, 32.2f), -18f, 1.15f);
            props.Place("rounded-tombstone", gateside, new(6.7f, 31.3f), 8f, .89f);
            props.Place("rock-medium", gateside, new(-5.4f, 25.9f), 27f, .64f);
            props.Place("rock-small", gateside, new(5.6f, 24.9f), -15f, .39f);

            props.Place("dead-tree-02", west, new(-14.8f, 35.1f), 47f, 3.8f);
            props.Place("broken-tombstone", west, new(-10.2f, 39.4f), 11f, 1.06f);
            props.Place("rounded-tombstone", west, new(-11.1f, 40.3f), -9f, .88f);
            props.Place("rock-large", west, new(-19.1f, 41.4f), 23f, 1.55f);
            props.Place("rock-medium", west, new(-20.3f, 40.7f), -17f, .96f);
            props.Place("dead-tree-01", west, new(-17.7f, 53.8f), -12f, 4.25f);
            props.Place("broken-tombstone", west, new(-8.1f, 54.6f), 21f, 1.12f);
            props.Place("rock-small", west, new(-7.3f, 53.4f), -12f, .44f);

            props.Place("stone-post", east, new(17.5f, 40.8f), 6f, 1.55f);
            props.Fit("iron-fence-panel", east, new(17.9f, 42.6f), 81f, new Vector3(3.35f, 1.15f, .22f));
            props.Place("stone-post", east, new(18.2f, 44.4f), -8f, 1.48f);
            props.Place("dead-tree-02", east, new(19.2f, 52.3f), 205f, 4.35f);
            props.Place("rock-large", east, new(21.3f, 53.5f), -17f, 1.36f);
            props.Place("rock-medium", east, new(20.3f, 54.9f), 68f, .8f);
            props.Place("rounded-tombstone", east, new(9.7f, 47.8f), 9f, 1.18f);
            props.Place("broken-tombstone", east, new(10.3f, 49.3f), -28f, .91f);

            props.Place("stone-wall", north, new(-7.3f, 65.1f), 16f, 1.55f);
            props.Place("stone-wall", north, new(-1.6f, 65.3f), -9f, 1.34f);
            props.Place("rounded-tombstone", north, new(5f, 64.1f), 17f, 1.34f);
            props.Place(CemeteryPropLibrary.ClassicTombstone, north, new(6.3f, 64.7f), -11f, 1.06f);
            props.Place("rock-large", north, new(5.4f, 69.1f), -23f, 1.45f);
            props.Place("dead-tree-02", north, new(-8.3f, 67.2f), 103f, 3.6f);

            var halos = new HaloMeshBuilder();
            foreach (Vector2 at in new Vector2[] { new(-3.9f, 25.5f), new(3.6f, 27.1f), new(3.9f, 40.5f),
                new(-11.4f, 46.5f), new(13.7f, 46.1f), new(-3.2f, 59.4f), new(4.1f, 60.8f), new(2.9f, 69.2f) })
            {
                var lamp = props.Place("gothic-lamppost", scenery, at, 0f, 2.25f);
                var renderer = lamp.GetComponentInChildren<MeshRenderer>();
                renderer.sharedMaterial = lanternMaterial;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                halos.Add(GroundPoint(at, .038f), 1.42f, new Color(1f, .64f, .30f), .22f);
            }
            Transform lights = Group("Batched lantern halos", scenery);
            Mesh haloMesh = halos.Build("Zone 02 lantern halos");
            AssetDatabase.CreateAsset(haloMesh, $"{Folder}/zone02-lantern-halos.asset");
            lights.gameObject.AddComponent<MeshFilter>().sharedMesh = haloMesh;
            var haloRenderer = lights.gameObject.AddComponent<MeshRenderer>();
            haloRenderer.sharedMaterial = lighting.haloMaterial;
            FakeLightSource.PrepareRenderer(haloRenderer);
        }

        private static void DressPaving(Transform root, Texture2D texture)
        {
            const string asset = Folder + "/Zone 02 paving.mat";
            var shader = Shader.Find("Monster Digger/Cemetery Ground Details");
            var paving = AssetDatabase.LoadAssetAtPath<Material>(asset);
            if (paving == null)
            {
                paving = new Material(shader) { name = "Zone 02 paving" };
                paving.SetVector("_DayTint", new Vector4(2.05f, 2.48f, 2.10f, 1f));
                AssetDatabase.CreateAsset(paving, asset);
            }
            paving.shader = shader;
            paving.SetTexture("_BaseMap", texture);
            EditorUtility.SetDirty(paving);
            foreach (string route in new[] { "Main path", "West loop", "East loop", "Funerary crossroads" })
            {
                Transform strip = root.Find(route);
                var renderer = strip.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = paving;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mesh = strip.GetComponent<MeshFilter>().sharedMesh;
                if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) continue;
                SoftenPavingEdges(mesh);
            }
        }

        private static void SoftenPavingEdges(Mesh mesh)
        {
            Vector3[] source = mesh.vertices;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            float distance = 0f;
            float[] across = { -1f, -.55f, .55f, 1f };
            for (int i = 0; i < source.Length - 2; i += 2)
            {
                Vector3 centerA = (source[i] + source[i + 1]) * .5f;
                Vector3 centerB = (source[i + 2] + source[i + 3]) * .5f;
                Vector3 sideA = (source[i + 1] - source[i]) * .5f;
                Vector3 sideB = (source[i + 3] - source[i + 2]) * .5f;
                float length = Vector3.Distance(centerA, centerB);
                int segments = Mathf.CeilToInt(length / .65f);
                int rows = i + 4 == source.Length ? segments + 1 : segments;
                for (int row = 0; row < rows; row++)
                {
                    float t = row / (float)segments;
                    float at = distance + length * t;
                    Vector3 middle = Vector3.Lerp(centerA, centerB, t);
                    Vector3 lateral = Vector3.Lerp(sideA, sideB, t);
                    int start = points.Count;
                    for (int column = 0; column < across.Length; column++)
                    {
                        float scale = 1f + .11f * Mathf.Sin(at * 2.6f + column * 1.7f);
                        Vector3 point = middle + lateral * (across[column] * scale);
                        points.Add(point);
                        uv.Add(new Vector2(point.x, point.z) / 2.45f);
                        colors.Add(new Color(.45f, .43f, .62f, column is 0 or 3 ? 0f : .94f));
                        if (start == 0 || column == 3) continue;
                        int current = start + column;
                        triangles.Add(current - 4); triangles.Add(current); triangles.Add(current - 3);
                        triangles.Add(current - 3); triangles.Add(current); triangles.Add(current + 1);
                    }
                }
                distance += length;
            }
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            EditorUtility.SetDirty(mesh);
        }

        private static Material SurfaceMaterial(string name, Texture2D texture, Color tint)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) material = Material(name, tint);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ApplySurface(Transform surface, Material material, float tile, bool cliff = false)
        {
            var mesh = surface.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vertices = mesh.vertices;
            var uv = new Vector2[vertices.Length];
            if (cliff)
            {
                float distance = 0f;
                for (int i = 0; i < vertices.Length; i += 4)
                {
                    float next = distance + Vector3.Distance(vertices[i], vertices[i + 1]);
                    uv[i] = new Vector2(distance, vertices[i].y) / tile;
                    uv[i + 1] = new Vector2(next, vertices[i + 1].y) / tile;
                    uv[i + 2] = new Vector2(distance, vertices[i + 2].y) / tile;
                    uv[i + 3] = new Vector2(next, vertices[i + 3].y) / tile;
                    distance = next;
                }
            }
            else
                for (int i = 0; i < vertices.Length; i++)
                    uv[i] = new Vector2(vertices[i].x, vertices[i].z) / tile;
            mesh.uv = uv;
            EditorUtility.SetDirty(mesh);
            surface.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void BindStreaming(Component component, CemeteryTerritoryStreaming streaming)
        {
            using var data = new SerializedObject(component);
            data.FindProperty("territoryStreaming").objectReferenceValue = streaming;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CloneSafeTerrain(Terrain terrain, Vector2[] boundary)
        {
            const string assetPath = Folder + "/Safe Cemetery Terrain.asset";
            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(assetPath);
            if (data == null)
            {
                data = Object.Instantiate(terrain.terrainData);
                data.name = "Safe cemetery terrain";
                AssetDatabase.CreateAsset(data, assetPath);
            }

            Vector3 origin = terrain.GetPosition();
            Vector3 size = data.size;
            if (data.heightmapResolution < SafeHeightmapResolution)
            {
                // Hole texels use the heightmap grid. Keep the existing paint and its world-space tiling.
                float step = 1f / (SafeHeightmapResolution - 1);
                float[,] heights = data.GetInterpolatedHeights(0f, 0f, SafeHeightmapResolution,
                    SafeHeightmapResolution, step, step);
                for (int z = 0; z < SafeHeightmapResolution; z++)
                    for (int x = 0; x < SafeHeightmapResolution; x++)
                        heights[z, x] /= size.y;
                data.heightmapResolution = SafeHeightmapResolution;
                data.size = size;
                data.SetHeights(0, 0, heights);
            }

            int res = data.holesResolution;
            var solid = new bool[res, res];
            Vector2 cell = new Vector2(size.x, size.z) / res;
            Vector2 start = new Vector2(origin.x, origin.z);
            float margin = cell.magnitude * .5f;
            int left = Mathf.Max(0, Mathf.FloorToInt((boundary.Min(point => point.x) - margin - start.x) / cell.x));
            int right = Mathf.Min(res - 1, Mathf.CeilToInt((boundary.Max(point => point.x) + margin - start.x) / cell.x));
            int bottom = Mathf.Max(0, Mathf.FloorToInt((boundary.Min(point => point.y) - margin - start.y) / cell.y));
            int top = Mathf.Min(res - 1, Mathf.CeilToInt((boundary.Max(point => point.y) + margin - start.y) / cell.y));
            for (int z = bottom; z <= top; z++)
                for (int x = left; x <= right; x++)
                {
                    Vector2 center = start + Vector2.Scale(cell, new Vector2(x + .5f, z + .5f));
                    // Keep all cells whose square can touch the continuous physical plateau.
                    solid[z, x] = Inside(boundary, center) || NearOutline(boundary, center, margin * margin);
                }
            data.SetHoles(0, 0, solid);
            terrain.terrainData = data;
            EditorUtility.SetDirty(data);
        }

        private static Vector2[] OffsetOutline(Vector2[] outline, float thickness)
        {
            var rim = new Vector2[outline.Length];
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 before = (outline[i] - outline[(i + outline.Length - 1) % outline.Length]).normalized;
                Vector2 after = (outline[(i + 1) % outline.Length] - outline[i]).normalized;
                var outward = new Vector2(before.y + after.y, -before.x - after.x);
                rim[i] = outline[i] + outward * (thickness / (1f + Vector2.Dot(before, after)));
            }
            return rim;
        }

        private static bool NearOutline(Vector2[] outline, Vector2 point, float distanceSquared)
        {
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 start = outline[i];
                Vector2 segment = outline[(i + 1) % outline.Length] - start;
                float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude);
                if ((point - (start + segment * t)).sqrMagnitude <= distanceSquared) return true;
            }
            return false;
        }

        private static void RemoveBridgeLandingSlabs(Transform layout)
        {
            Transform seams = layout.Find("Zone 01 to 02 - Bridge/Stone landing seams");
            if (seams == null) return;
            foreach (string name in new[] { "South landing", "North landing" })
            {
                Transform slab = seams.Find(name);
                if (slab != null) Object.DestroyImmediate(slab.gameObject);
            }
        }

        private static void BackBridgeDeck(MeshFilter floor, Material wood)
        {
            const string name = "Bridge deck backing";
            Transform backing = floor.transform.Find(name);
            if (backing == null)
            {
                backing = Group(name, floor.transform);
                backing.localPosition = Vector3.down * .12f;
                backing.gameObject.AddComponent<MeshFilter>();
                backing.gameObject.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // This wood layer closes cracks between the textured boards without adding a walk surface.
            backing.GetComponent<MeshFilter>().sharedMesh = floor.sharedMesh;
            backing.GetComponent<MeshRenderer>().sharedMaterial = wood;
        }

        private static void DressSafeRim(Transform layout, Vector2[] rim)
        {
            const string name = "Natural rock edging";
            string path = Folder + "/Safe Rim Stone.mat";
            Material stone = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (stone == null)
            {
                stone = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                stone.SetFloat("_Smoothness", .10f);
                AssetDatabase.CreateAsset(stone, path);
            }
            stone.color = new Color(.91f, .87f, .92f);
            stone.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/MonsterDigger/Art/Cemetery/Props/rock-medium/BaseColor.png");
            EditorUtility.SetDirty(stone);

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var random = new System.Random(2719);
            float Variation(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            for (int i = 0; i < rim.Length; i++)
            {
                Vector2 start = rim[i], end = rim[(i + 1) % rim.Length];
                Vector2 span = end - start;
                Vector2 axis = span.normalized;
                Vector2 outward = new Vector2(axis.y, -axis.x);
                int count = Mathf.CeilToInt(span.magnitude / .95f);
                float spacing = span.magnitude / count;
                for (int j = 0; j < count; j++)
                {
                    Vector2 center = start + axis * ((j + .5f) * spacing + Variation(-.12f, .12f));
                    if (center.y > 16.3f && Mathf.Abs(center.x) < HalfBridge + .35f)
                        continue;
                    center += outward * Variation(.05f, .15f);
                    Vector2 dimensions = new Vector2(spacing * Variation(1.32f, 1.64f), Variation(.80f, 1.02f));
                    float yaw = Mathf.Atan2(-axis.y, axis.x) * Mathf.Rad2Deg + Variation(-21f, 21f);
                    AddRimStone(vertices, uvs, center, dimensions, yaw, Variation(.09f, .25f), random);
                    if (random.NextDouble() < .20)
                        AddRimStone(vertices, uvs, center + outward * .28f + axis * Variation(-.28f, .28f),
                            dimensions * .55f, yaw + Variation(-35f, 35f), Variation(.02f, .12f), random);
                }
            }

            Vector3[] positions = vertices.ToArray();
            int[] indices = Enumerable.Range(0, positions.Length).ToArray();
            var savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "/safe-rim-rocks.asset");
            if (layout.Find(name) == null && savedMesh != null)
            {
                Transform recovered = Group(name, layout);
                recovered.gameObject.AddComponent<MeshFilter>().sharedMesh = savedMesh;
                recovered.gameObject.AddComponent<MeshRenderer>();
            }
            bool refresh = layout.Find(name) != null;
            Transform edging = MeshObject(name, layout, positions, indices, stone, "safe-rim-rocks", refresh);
            Mesh mesh = edging.GetComponent<MeshFilter>().sharedMesh;
            mesh.SetUVs(0, uvs);
            EditorUtility.SetDirty(mesh);
            var renderer = edging.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = stone;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        internal static void AddRimStone(List<Vector3> faces, List<Vector2> uvs, Vector2 center, Vector2 size,
            float yaw, float top, System.Random random)
        {
            int sides = random.Next(6, 9);
            var cap = new Vector3[sides];
            var shoulder = new Vector3[sides];
            var baseRing = new Vector3[sides];
            Vector3 origin = GroundPoint(center, 0f);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Quaternion inverse = Quaternion.Inverse(turn);
            // Sample individual stone faces from the existing prop atlas, including its moss accents.
            Vector2 patch = random.Next(5) switch
            {
                0 => new Vector2(.222f, .901f),
                1 => new Vector2(.632f, .566f),
                _ => new Vector2(.218f, .225f)
            };
            for (int i = 0; i < sides; i++)
            {
                float angle = (i + .32f + (float)random.NextDouble() * .28f) * Mathf.PI * 2f / sides;
                float radius = .43f + (float)random.NextDouble() * .12f;
                Vector3 edge = turn * new Vector3(Mathf.Cos(angle) * size.x * radius, 0f, Mathf.Sin(angle) * size.y * radius);
                cap[i] = origin + edge * .72f + Vector3.up * (top + (float)random.NextDouble() * .08f);
                shoulder[i] = origin + edge - Vector3.up * .03f;
                baseRing[i] = origin + edge * .69f - Vector3.up * (.36f + (float)random.NextDouble() * .21f);
            }

            Vector3 peak = origin + turn * new Vector3(size.x * .09f, top + .07f, -size.y * .12f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Triangle(peak, cap[next], cap[i]);
                Triangle(cap[i], cap[next], shoulder[i]);
                Triangle(cap[next], shoulder[next], shoulder[i]);
                Triangle(shoulder[i], shoulder[next], baseRing[i]);
                Triangle(shoulder[next], baseRing[next], baseRing[i]);
            }

            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                Add(a);
                Add(b);
                Add(c);
            }

            void Add(Vector3 position)
            {
                faces.Add(position);
                Vector3 local = inverse * (position - origin);
                uvs.Add(patch + new Vector2(local.x / size.x, local.z / size.y + local.y * .28f) * .16f);
            }
        }

        private static bool Inside(Vector2[] outline, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, previous = outline.Length - 1; i < outline.Length; previous = i++)
            {
                Vector2 a = outline[i], b = outline[previous];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private static MeshCollider Floor(string name, Transform parent, Vector2[] outline, Vector2 center,
            Material material, string asset, bool refresh = false)
        {
            var vertices = outline.Select(point => GroundPoint(point, 0)).Append(GroundPoint(center, 0)).ToArray();
            var indices = new int[outline.Length * 3];
            for (int i = 0; i < outline.Length; i++)
            {
                indices[i * 3] = outline.Length;
                indices[i * 3 + 1] = (i + 1) % outline.Length;
                indices[i * 3 + 2] = i;
            }
            var obj = MeshObject(name, parent, vertices, indices, material, asset, refresh);
            var collider = refresh ? obj.GetComponent<MeshCollider>() : obj.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = null;
            collider.sharedMesh = obj.GetComponent<MeshFilter>().sharedMesh;
            return collider;
        }

        private static void Cliff(string name, Transform parent, Vector2[] outline, Material material, string asset, bool refresh = false)
        {
            var vertices = new Vector3[outline.Length * 4];
            var indices = new int[outline.Length * 6];
            Vector2 center = outline.Aggregate(Vector2.zero, (sum, point) => sum + point) / outline.Length;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 from = outline[i], to = outline[(i + 1) % outline.Length];
                int v = i * 4, k = i * 6;
                vertices[v] = GroundPoint(from, -.01f);
                vertices[v + 1] = GroundPoint(to, -.01f);
                vertices[v + 2] = GroundPoint(Vector2.Lerp(from, center, .13f), -3.2f - i % 3 * .55f);
                vertices[v + 3] = GroundPoint(Vector2.Lerp(to, center, .13f), -3.2f - ((i + 1) % outline.Length) % 3 * .55f);
                indices[k] = v; indices[k + 1] = v + 1; indices[k + 2] = v + 2;
                indices[k + 3] = v + 1; indices[k + 4] = v + 3; indices[k + 5] = v + 2;
            }
            MeshObject(name, parent, vertices, indices, material, asset, refresh);
        }

        private static void Route(Transform parent, string name, Material material, float width, params Vector2[] points)
        {
            var vertices = new Vector3[points.Length * 2];
            var indices = new int[(points.Length - 1) * 6];
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 direction = (points[Math.Min(i + 1, points.Length - 1)] - points[Math.Max(0, i - 1)]).normalized;
                Vector2 side = new Vector2(direction.y, -direction.x) * (width * .5f);
                int v = i * 2, k = i * 6;
                vertices[v] = GroundPoint(points[i] - side, .013f);
                vertices[v + 1] = GroundPoint(points[i] + side, .013f);
                if (i == points.Length - 1) continue;
                indices[k] = v; indices[k + 1] = v + 2; indices[k + 2] = v + 1;
                indices[k + 3] = v + 1; indices[k + 4] = v + 2; indices[k + 5] = v + 3;
            }
            MeshObject(name, parent, vertices, indices, material, name.ToLowerInvariant().Replace(' ', '-'));
        }

        private static Transform MeshObject(string name, Transform parent, Vector3[] vertices, int[] indices,
            Material material, string asset, bool refresh = false)
        {
            Transform obj = refresh ? parent.Find(name) : Group(name, parent);
            var filter = refresh ? obj.GetComponent<MeshFilter>() : obj.gameObject.AddComponent<MeshFilter>();
            Mesh mesh = refresh ? filter.sharedMesh : new Mesh { name = name };
            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (refresh)
                EditorUtility.SetDirty(mesh);
            else
            {
                AssetDatabase.CreateAsset(mesh, $"{Folder}/{asset}.asset");
                filter.sharedMesh = mesh;
                if (material != null) obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            return obj;
        }

        private static Material Material(string name, Color color)
        {
            var result = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            result.SetFloat("_Smoothness", .08f);
            AssetDatabase.CreateAsset(result, $"{Folder}/{name}.mat");
            return result;
        }

        private static void Place(Transform parent, string name, Vector2 at, string asset, float height, CemeteryPropLibrary props)
        {
            var item = props.Place(asset, parent, at, 0f, height);
            item.name = name;
        }

        private static Transform Group(string name, Transform parent = null)
        {
            var obj = new GameObject(name).transform;
            if (parent != null) obj.SetParent(parent, false);
            return obj;
        }

        private static void Cube(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(obj.GetComponent<BoxCollider>());
        }

        private static BoxCollider Barrier(string name, Transform parent, Vector3 from, Vector3 to, Material visible, float height)
        {
            Transform obj = Group(name, parent);
            Vector3 span = to - from;
            obj.localPosition = (from + to) * .5f;
            obj.localRotation = Quaternion.LookRotation(span);
            var collider = obj.gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(.16f, height, span.magnitude + .12f);
            if (visible != null)
                Cube("Rail", obj, new Vector3(0f, .12f, 0f), new Vector3(.12f, .11f, span.magnitude), visible);
            return collider;
        }

        private static Vector3 GroundPoint(Vector2 point, float y) => new Vector3(point.x, y, point.y);
    }
}
