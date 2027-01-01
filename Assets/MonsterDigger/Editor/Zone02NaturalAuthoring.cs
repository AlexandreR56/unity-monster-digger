using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class Zone02NaturalAuthoring
    {
        private const string ScenePath = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string Folder = "Assets/MonsterDigger/Art/Cemetery/Zone02/Natural";
        private const string Blockout = "Assets/MonsterDigger/Art/Cemetery/Zone02Blockout/";
        private const string GroundDetail = "Assets/MonsterDigger/Art/Cemetery/Polish/GroundDetails.mat";
        private const string RootName = "Natural cemetery composition";
        private const string RemainsName = "Decorative remains";
        private static readonly Vector2 GroundCenter = new(0f, 46f);

        // The two bridge connections keep the authored shore points. The other points follow the
        // embankments around the lower cemetery, the crypt and the northern rocky shoulder.
        private static readonly Vector2[] Shore =
        {
            new(-2.2f, 23f), new(2.2f, 23f), new(4.1f, 23.5f), new(7.7f, 24.5f), new(9f, 26.1f),
            new(12.8f, 27.5f), new(15.9f, 30.4f), new(17.2f, 33.2f), new(21.2f, 34.9f), new(23.7f, 38.7f),
            new(22.7f, 42.2f), new(25.1f, 46.2f), new(25.7f, 49.8f), new(24.4f, 53f), new(24.2f, 56.6f),
            new(21.8f, 60.9f), new(18.2f, 63.4f), new(16.65f, 66.8f), new(13.2f, 68.4f), new(7.8f, 70.4f),
            new(6f, 73f), new(-4f, 74f), new(-8.6f, 72.9f), new(-11.8f, 70.4f), new(-16.2f, 69f),
            new(-18.3f, 66.8f), new(-22.8f, 64.7f), new(-24.4f, 61.1f), new(-23.75f, 58.4f),
            new(-26.7f, 55.25f), new(-27.9f, 50.4f), new(-26.05f, 46.5f), new(-27.3f, 42f),
            new(-24.4f, 37.7f), new(-21f, 36.1f), new(-18.35f, 31.7f), new(-14.65f, 31.3f),
            new(-11f, 27.35f), new(-7.3f, 26.2f), new(-5.1f, 24.4f)
        };

        // Approach widths are in world units. The end of each branch follows its point of interest.
        private static readonly Vector3[] MainWalk =
        {
            // Between the cages, around the fallen trees to the east, then through the west breach.
            new(0,23,3.8f), new(-.24f,26.8f,3.3f), new(.08f,30.7f,2.1f), new(1.7f,32.85f,2.7f),
            new(3.9f,34.45f,2.55f), new(4.14f,36.73f,2.25f), new(2.48f,39.12f,2.94f),
            new(.25f,41.28f,3.8f), new(-.97f,43.2f,3.35f), new(-2.39f,45.55f,2.43f),
            new(-1.84f,47.26f,2.44f), new(1.35f,49.5f,3.15f), new(2.92f,52.86f,2.57f),
            new(1.11f,56.2f,3.81f), new(0,58.4f,3.72f), new(0,59.9f,2.65f)
        };
        private static readonly Vector3[] LowerWalk =
        {
            new(1.72f,32.85f,2.42f), new(-1.17f,33.73f,1.79f), new(-5.3f,34.08f,1.36f),
            new(-7.2f,35.18f,1.73f), new(-8.57f,37.42f,2.11f), new(-11.92f,38.12f,1.57f), new(-14,39,2.55f)
        };
        private static readonly Vector3[] WarriorWalk =
        {
            new(-2.13f,45.38f,2.32f), new(-4.42f,46.94f,1.51f), new(-7.56f,46.98f,1.44f),
            new(-8.57f,48.55f,1.72f), new(-9.63f,50.12f,1.34f), new(-11.7f,53.35f,1.78f)
        };
        private static readonly Vector3[] TreasuryWalk =
        {
            new(.55f,40.86f,2.77f), new(4.6f,41.95f,1.99f), new(7.21f,41.44f,1.64f),
            new(9.46f,39.84f,1.8f), new(11.9f,39.48f,2.15f), new(13.45f,40.2f,1.73f)
        };
        private static readonly Vector3[] CryptWalk =
        {
            new(1.35f,49.5f,2.36f), new(4.22f,50.35f,1.95f), new(7.64f,52.8f,1.32f),
            new(10.27f,53.13f,2.53f), new(12.85f,53.65f,1.97f), new(15.06f,56.15f,1.58f), new(18.35f,57.4f,2.33f)
        };

        [MenuItem("Tools/Monster Digger/Compose natural Zone 02")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the composition in Edit Mode.");
            Scene zone = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !zone.isLoaded;
            if (opened) zone = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            if (zone.isDirty) throw new InvalidOperationException("Save Zone 02 before rebuilding its authored composition.");
            try
            {
                Transform terrain = zone.GetRootGameObjects().Single(root => root.GetComponent<MeshCollider>() != null).transform;
                Compose(terrain);
                EditorSceneManager.MarkSceneDirty(zone);
                if (!EditorSceneManager.SaveScene(zone)) throw new IOException("Unable to save Zone 02 composition.");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (opened && !zone.isDirty) EditorSceneManager.CloseScene(zone, true);
            }
        }

        [MenuItem("Tools/Monster Digger/Place decorative remains in Zone 02")]
        public static void InstallRemains()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the composition in Edit Mode.");
            Scene zone = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !zone.isLoaded;
            if (opened) zone = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            if (zone.isDirty) throw new InvalidOperationException("Save Zone 02 before updating the remains.");
            try
            {
                Transform terrain = zone.GetRootGameObjects().Single(root => root.GetComponent<MeshCollider>() != null).transform;
                DressRemains(terrain.Find(RootName));
                if (!EditorSceneManager.SaveScene(zone)) throw new IOException("Unable to save the decorative remains.");
            }
            finally
            {
                if (opened && !zone.isDirty) EditorSceneManager.CloseScene(zone, true);
            }
        }

        internal static void Compose(Transform terrain)
        {
            const string parent = "Assets/MonsterDigger/Art/Cemetery/Zone02";
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(parent, "Natural");
            Transform previous = terrain.Find(RootName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            Transform root = CemeteryMapAuthoring.Group(terrain, RootName);

            foreach (string name in new[] { "Main path", "West loop", "East loop", "Funerary crossroads" })
            {
                Transform legacyPath = terrain.Find(name);
                if (legacyPath != null) legacyPath.gameObject.SetActive(false);
            }
            foreach (Transform child in terrain.Cast<Transform>().Where(item => item.name == "Plateau edge").ToArray())
                Object.DestroyImmediate(child.gameObject);

            BuildPlateau(terrain);
            var decals = new CemeteryWorldPolishAuthoring.GroundTile();
            BuildVerge(root, terrain, decals);
            BuildPaths(root);
            DressPlaces(root, decals);
            DressRemains(root);
            CreateRenderer(root, "Zone 02 painted ground details", decals.Mesh("Zone 02 painted ground details"),
                AssetDatabase.LoadAssetAtPath<Material>(GroundDetail));
            Debug.Log($"[Zone 02 composition] Plateau area {Zone02CompositionReview.Area(terrain.GetComponent<MeshFilter>().sharedMesh):0.00} m².");
        }

        private static void DressRemains(Transform root)
        {
            const string props = "Assets/3D Props - Adorable Items/Adorable 3D Items/Prefabs/";
            var skull = AssetDatabase.LoadAssetAtPath<GameObject>(props + "skull.prefab");
            var bone = AssetDatabase.LoadAssetAtPath<GameObject>(props + "bone.prefab");
            if (skull == null || bone == null) throw new InvalidOperationException("The existing skull and bone props are required.");
            Transform previous = root.Find(RemainsName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            Transform remains = CemeteryMapAuthoring.Group(root, RemainsName);
            foreach (var (position, yaw) in new[]
            {
                (new Vector3(-3.56f, 0f, 26.31f), 37f),
                (new Vector3(-11.12f, 0f, 39.5f), 154f),
                (new Vector3(-13.65f, 0f, 50.55f), 272f)
            })
            {
                Transform heap = CemeteryMapAuthoring.Group(remains, "Bones by the gravestone");
                heap.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                PlaceRemainsMesh(heap, skull, new Vector3(-.14f, 0f, .03f), 16f, .24f);
                PlaceRemainsMesh(heap, bone, new Vector3(.13f, 0f, -.06f), 55f, .29f);
                PlaceRemainsMesh(heap, bone, new Vector3(.10f, 0f, .15f), -37f, .25f);
                var outline = heap.gameObject.AddComponent<Outline>();
                outline.OutlineMode = Outline.Mode.OutlineVisible;
                outline.OutlineWidth = 1.5f;
                outline.OutlineColor = new Color(.075f, .04f, .105f);
            }
        }

        private static void PlaceRemainsMesh(Transform parent, GameObject prefab, Vector3 position, float angle, float size)
        {
            Transform prop = CemeteryMapAuthoring.Group(parent, prefab.name);
            Mesh mesh = prefab.GetComponent<MeshFilter>().sharedMesh;
            Bounds bounds = mesh.bounds;
            float scale = size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            prop.SetLocalPositionAndRotation(position + Vector3.up * (.02f - bounds.min.y * scale),
                Quaternion.Euler(0f, angle, 0f));
            prop.localScale = Vector3.one * scale;
            prop.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            prop.gameObject.AddComponent<MeshRenderer>().sharedMaterials = prefab.GetComponent<MeshRenderer>().sharedMaterials;
        }

        private static void BuildPlateau(Transform terrain)
        {
            MeshFilter filter = terrain.GetComponent<MeshFilter>();
            Mesh floor = filter.sharedMesh;
            var points = Shore.Append(GroundCenter).ToArray();
            floor.Clear();
            floor.vertices = points.Select(p => World(p)).ToArray();
            floor.uv = points.Select(p => p * .235f).ToArray();
            floor.triangles = Shore.SelectMany((_, i) => new[] { Shore.Length, (i + 1) % Shore.Length, i }).ToArray();
            floor.RecalculateNormals();
            floor.RecalculateBounds();
            EditorUtility.SetDirty(floor);
            var collider = terrain.GetComponent<MeshCollider>();
            collider.sharedMesh = null;
            collider.sharedMesh = floor;

            Transform wall = terrain.Find("Abandoned cemetery cliff");
            Mesh cliff = wall.GetComponent<MeshFilter>().sharedMesh;
            // Each vertical band follows the same upper lip. The lower bands vary in depth and overhang.
            int columns = Shore.Length + 1;
            var vertices = new List<Vector3>(columns * 4);
            var tex = new List<Vector2>(columns * 4);
            var indices = new List<int>((columns - 1) * 18);
            float run = 0f;
            for (int i = 0; i < columns; i++)
            {
                int index = i % Shore.Length;
                Vector2 point = Shore[index];
                Vector2 outwards = (point - GroundCenter).normalized;
                if (i > 0) run += Vector2.Distance(point, Shore[(i - 1) % Shore.Length]);
                float slope = .55f + .38f * Mathf.Cos(index * 2.11f);
                float belly = .80f + .47f * Mathf.Sin(index * 1.75f + .15f);
                float foot = 2.8f + 1.55f * Mathf.Cos(index * .53f);
                vertices.Add(World(point, -.008f));
                vertices.Add(World(point + outwards * slope, -.72f - .35f * Mathf.Sin(index * 1.44f)));
                vertices.Add(World(point + outwards * belly, -2.35f - .48f * Mathf.Cos(index * 1.8f)));
                vertices.Add(World(point - outwards * (1.35f + .47f * belly), -foot - 2.65f));
                tex.Add(new Vector2(run * .24f, .98f));
                tex.Add(new Vector2(run * .24f + .025f, .71f));
                tex.Add(new Vector2(run * .24f - .025f, .36f));
                tex.Add(new Vector2(run * .24f + .06f, .04f));
                if (i == 0) continue;
                for (int row = 0; row < 3; row++)
                {
                    int a = (i - 1) * 4 + row, b = i * 4 + row;
                    indices.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
                }
            }
            cliff.Clear();
            cliff.SetVertices(vertices);
            cliff.SetUVs(0, tex);
            cliff.SetTriangles(indices, 0);
            cliff.RecalculateNormals();
            cliff.RecalculateBounds();
            EditorUtility.SetDirty(cliff);
            wall.GetComponent<MeshRenderer>().sharedMaterial = CliffMaterial();
        }

        private static void BuildVerge(Transform root, Transform terrain, CemeteryWorldPolishAuthoring.GroundTile decals)
        {
            Transform rails = CemeteryMapAuthoring.Group(root, "Cliff walk limit");
            Transform accents = CemeteryMapAuthoring.Group(root, "Rocks and broken edges");
            var props = new CemeteryPropLibrary();
            Material edging = AssetDatabase.LoadAssetAtPath<Material>(Blockout + "Safe Rim Stone.mat");
            var stoneVertices = new List<Vector3>();
            var stoneUv = new List<Vector2>();
            var random = new System.Random(4813);
            bool installedRoyalCrossing = terrain.Find("zone02-to-zone03") != null;

            float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

            for (int i = 0; i < Shore.Length; i++)
            {
                Vector2 a = Shore[i], b = Shore[(i + 1) % Shore.Length];
                bool entry = i == 0;
                bool royal = a == new Vector2(6f, 73f) && b == new Vector2(-4f, 74f);
                if (entry || (royal && installedRoyalCrossing)) continue;

                Vector2 tangent = (b - a).normalized;
                Vector2 outward = new(tangent.y, -tangent.x);
                float length = Vector2.Distance(a, b);
                Vector2 center = (a + b) * .5f;
                var barrier = CemeteryMapAuthoring.Group(rails, $"Shore section {i:00}");
                const float wallHeight = 1.25f;
                barrier.SetPositionAndRotation(World(center + .018f * outward, wallHeight * .5f),
                    Quaternion.LookRotation(World(tangent)));
                barrier.gameObject.AddComponent<BoxCollider>().size = new Vector3(.20f, wallHeight, length + .13f);

                if (i is 1 or 2 or 10 or 14 or 21 or 27 or 31 or 36)
                {
                    var rock = props.Place(i is 10 or 21 or 31 ? "rock-large" : "rock-medium", accents,
                        center + outward * Range(.18f, .55f),
                        Mathf.Atan2(tangent.x, tangent.y) * Mathf.Rad2Deg + Range(-19, 19), Range(1.35f, 2.65f));
                    rock.transform.position += Vector3.down * Range(1.02f, 1.37f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(rock.transform);
                }
                if (i is 7 or 13 or 17 or 23 or 29 or 34)
                {
                    string asset = i is 7 or 29 or 34 ? "iron-fence-panel" : "stone-wall";
                    props.Fit(asset, accents, center + outward * -.16f, Mathf.Atan2(-tangent.y, tangent.x) * Mathf.Rad2Deg,
                        new Vector3(Mathf.Min(length * .72f, 3.1f), Range(.48f, .91f), Range(.28f, .51f)));
                }

                int counts = Mathf.CeilToInt(length / 1.12f);
                for (int j = 0; j < counts; j++)
                {
                    float t = (j + Range(.32f, .67f)) / counts;
                    Vector2 point = Vector2.Lerp(a, b, t);
                    if (random.NextDouble() > .31)
                    {
                        Vector2 size = new(Range(.82f, 1.68f), Range(.55f, 1.15f));
                        Zone02BlockoutAuthoring.AddRimStone(stoneVertices, stoneUv, point + outward * Range(-.13f, .05f),
                            size, Mathf.Atan2(-tangent.y, tangent.x) * Mathf.Rad2Deg + Range(-36, 36), Range(.13f, .37f), random);
                    }
                    if (j % 2 == 0)
                    {
                        decals.Add(World(point - outward * Range(.6f, .98f), .015f),
                            new Vector2(Range(.95f, 1.72f), Range(.65f, 1.15f)), Range(0, 360), 30 + random.Next(2),
                            new Color(.62f, .66f, .67f, .49f));
                        if (random.NextDouble() < .48)
                            decals.Add(World(point - outward * Range(.42f, 1.05f), .027f), Vector2.one * Range(.34f, .7f),
                                Range(0, 360), random.Next(16, 25), new Color(.62f, .61f, .66f, .74f));
                    }
                }
            }

            var stones = new Mesh { name = "Zone 02 stone lip" };
            stones.SetVertices(stoneVertices);
            stones.SetUVs(0, stoneUv);
            stones.SetTriangles(Enumerable.Range(0, stoneVertices.Count).ToArray(), 0);
            stones.RecalculateNormals();
            CreateRenderer(accents, "Zone 02 stone lip", stones, edging);
        }

        private static void BuildPaths(Transform root)
        {
            Transform paths = CemeteryMapAuthoring.Group(root, "Paths to places");
            var stone = AssetDatabase.LoadAssetAtPath<Material>(Blockout + "Zone 02 paving.mat");
            var earth = LocalGroundMaterial("Worn earth", "dirt.png");
            CreateRenderer(paths, "Funerary square stone", FunerarySquare(), stone);
            CreateRenderer(paths, "North funeral road", Ribbon("North funeral road", MainWalk, .021f, true, .96f), stone);
            CreateRenderer(paths, "Lower cemetery path", Ribbon("Lower cemetery path", LowerWalk, .019f, false, .82f), earth);
            CreateRenderer(paths, "Warriors path", Ribbon("Warriors path", WarriorWalk, .019f, false, .77f), earth);
            CreateRenderer(paths, "Treasury approach", Ribbon("Treasury approach", TreasuryWalk, .017f, false, .87f), stone);
            CreateRenderer(paths, "Crypt path", Ribbon("Crypt path", CryptWalk, .019f, false, .83f), earth);
        }

        private static Mesh FunerarySquare()
        {
            const int sectors = 24;
            var center = new Vector2(-2.85f, 42.6f);
            var vertices = new List<Vector3> { World(center, .017f) };
            var colors = new List<Color> { new(.76f, .73f, .80f, .93f) };
            var triangles = new List<int>();
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < sectors; i++)
                {
                    float angle = i * (2f * Mathf.PI / sectors);
                    float radius = (ring == 0 ? .70f : 1f) * (1f + .07f * Mathf.Cos(angle * 5f));
                    Vector2 offset = new(Mathf.Cos(angle) * 3.25f, Mathf.Sin(angle) * 2.45f);
                    vertices.Add(World(center + offset * radius, .017f));
                    colors.Add(new Color(.76f, .73f, .80f, ring == 0 ? .93f : 0f));
                    if (ring == 0) continue;
                    int a = 1 + i, b = 1 + (i + 1) % sectors;
                    triangles.AddRange(new[] { 0, b, a, a, b, a + sectors, b, b + sectors, a + sectors });
                }
            var mesh = new Mesh { name = "Funerary square stone" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, vertices.Select(point => new Vector2(point.x, point.z) / 3.85f).ToArray());
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private static Mesh Ribbon(string name, Vector3[] knots, float y, bool main, float opacity)
        {
            var vertices = new List<Vector3>();
            var tex = new List<Vector2>();
            var colors = new List<Color>();
            var indices = new List<int>();
            var samples = new List<Vector3>();
            for (int i = 0; i < knots.Length - 1; i++)
            {
                Vector3 a = knots[Mathf.Max(0, i - 1)], b = knots[i], c = knots[i + 1], d = knots[Mathf.Min(knots.Length - 1, i + 2)];
                int count = Mathf.CeilToInt(Vector2.Distance(b, c) / .56f);
                for (int j = 0; j < count; j++)
                {
                    float t = j / (float)count;
                    float t2 = t * t, t3 = t2 * t;
                    Vector3 p = .5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 +
                        (-a + 3f * b - 3f * c + d) * t3);
                    samples.Add(p);
                }
            }
            samples.Add(knots[^1]);
            float distance = 0f;
            float[] across = { -1f, -.67f, 0f, .67f, 1f };
            for (int row = 0; row < samples.Count; row++)
            {
                Vector3 p = samples[row];
                Vector2 at = p;
                if (row > 0) distance += Vector2.Distance(at, samples[row - 1]);
                Vector2 tangent = (Vector2)(samples[Mathf.Min(row + 1, samples.Count - 1)] - samples[Mathf.Max(0, row - 1)]);
                tangent.Normalize();
                Vector2 side = new(tangent.y, -tangent.x);
                float fade = Mathf.Clamp01((samples.Count - 1 - row) / 5f) * (main ? 1f : Mathf.Clamp01(row / 5f));
                if (main) fade = Mathf.Lerp(.70f, 1f, fade);
                for (int j = 0; j < across.Length; j++)
                {
                    float wear = Mathf.PerlinNoise(distance * .92f, j * 3.2f + .45f);
                    float roughness = 1f + (wear - .5f) * .64f * Mathf.Min(1f, row / 5f);
                    Vector2 point = at + side * (p.z * .5f * across[j] * roughness);
                    vertices.Add(World(point, y));
                    tex.Add(main ? new Vector2(.94f*point.x-.34f*point.y,.34f*point.x+.94f*point.y)/3.17f : point/2.55f);
                    float intensity = .92f + .07f * Mathf.Sin(distance * 1.15f + j * 1.47f);
                    Color tint = main ? new Color(.79f, .79f, .86f) : new Color(.48f, .57f, .72f);
                    tint *= intensity;
                    tint.a = j is 0 or 4 ? 0f : opacity * fade * (.62f + .48f * wear);
                    colors.Add(tint);
                    if (row == 0 || j == 4) continue;
                    int v = vertices.Count - 1;
                    indices.AddRange(new[] { v - 5, v, v - 4, v - 4, v, v + 1 });
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, tex);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }

        private static void DressPlaces(Transform root, CemeteryWorldPolishAuthoring.GroundTile decals)
        {
            var props = new CemeteryPropLibrary(new[] { "candle-single", "candle-group" });
            void Place(Transform parent, string prefab, float x, float z, float angle, float height, bool shade = true)
            {
                if (!InShore(new Vector2(x, z), .45f))
                    throw new InvalidOperationException($"{prefab} is outside the cemetery at {x}, {z}.");
                var item = props.Place(prefab, parent, new Vector2(x, z), angle, height);
                var bounds = item.GetComponentInChildren<MeshRenderer>().bounds;
                if (shade)
                    decals.Add(World(new Vector2(x, z), .026f), new Vector2(Mathf.Max(.63f, bounds.size.x * 1.16f),
                        Mathf.Max(.57f, bounds.size.z * 1.15f)), angle, prefab.StartsWith("dead-tree") ? 1 : 0,
                        new Color(1f, 1f, 1f, .54f));
            }

            Transform entry = CemeteryMapAuthoring.Group(root, "Funerary tree and landing");
            Place(entry, "broken-tombstone", -4.35f, 26.6f, 27, .73f);
            Place(entry, "rock-small", 3.65f, 24.85f, -21, .29f);
            Place(entry, "rock-medium", -3.1f, 24.23f, 66, .72f);
            Place(entry, "stone-post", 2.99f, 25.78f, 7, .85f);
            Place(entry, "candle-single", -3.78f, 26.37f, -38, .20f);

            Transform lower = CemeteryMapAuthoring.Group(root, "Old graves along the earth path");
            Place(lower, "rounded-tombstone", -7.65f, 39.55f, -13, .70f);
            Place(lower, "broken-tombstone", -10.38f, 40.1f, 11, .56f);
            Place(lower, "rounded-tombstone", -11.93f, 40.63f, 29, .79f);
            Place(lower, "broken-tombstone", -15.25f, 37.05f, -24, .69f);
            Place(lower, "candle-group", -11.5f, 40.18f, 36, .34f);
            Place(lower, "rock-small", -14.73f, 37.74f, 9, .35f);

            Transform plaza = CemeteryMapAuthoring.Group(root, "Funerary square corners");
            Place(plaza, "stone-post", -5.42f, 43.86f, -32, .94f);
            Place(plaza, "stone-wall", -5.3f, 45.3f, 14, .53f);
            Place(plaza, "candle-group", -4.63f, 43.91f, 21, .31f);
            Place(plaza, "rock-small", -6f, 45.68f, -4, .34f);

            Transform warriors = CemeteryMapAuthoring.Group(root, "Buried warriors along the broken fence");
            Place(warriors, "rounded-tombstone", -13f, 50.8f, 18, .99f);
            Place(warriors, "broken-tombstone", -14.6f, 52.15f, -28, .84f);
            Place(warriors, "stone-post", -13.6f, 54.45f, 43, .95f);
            Place(warriors, "rock-small", -14.8f, 51.38f, -35, .39f);
            Place(warriors, "candle-single", -12.64f, 50.08f, -8, .26f);

            Transform crypt = CemeteryMapAuthoring.Group(root, "Procession to the existing crypt");
            Place(crypt, "stone-post", 16.25f, 55.2f, 15, 1.04f);
            Place(crypt, "broken-tombstone", 16.82f, 55.08f, -15, .73f);
            Place(crypt, "candle-group", 16.36f, 55.84f, 17, .27f);
            Place(crypt, "candle-group", 18.9f, 56.9f, 45, .3f);

            Transform treasury = CemeteryMapAuthoring.Group(root, "Breach in the treasury enclosure");
            Place(treasury, "stone-post", 10.1f, 39.28f, 5, 1.1f);
            Place(treasury, "stone-post", 10.24f, 42.1f, -8, .86f);
            Place(treasury, "stone-wall", 11.39f, 38.86f, -25, .48f);
            Place(treasury, "iron-fence-panel", 12.22f, 44.12f, -19, .60f);
            Place(treasury, "rock-small", 11.25f, 38.43f, 33, .29f);

            Transform crown = CemeteryMapAuthoring.Group(root, "Royal avenue boundary");
            Place(crown, "stone-post", -2.45f, 57.12f, -4, .96f);
            Place(crown, "stone-post", 2.45f, 57.12f, 4, .96f);
            Place(crown, "candle-group", -2.53f, 56.62f, -21, .27f);
            Place(crown, "candle-group", 2.53f, 56.62f, 21, .27f);

            Transform northRim = CemeteryMapAuthoring.Group(root, "Rooted outcrops");
            Place(northRim, "dead-tree-02", -23.3f, 61.4f, 45, 3.05f);
            Place(northRim, "dead-tree-01", 21.65f, 55.95f, -34, 3.18f);
            Place(northRim, "stone-wall", -23.20f, 59.88f, 48, .54f);

            var random = new System.Random(2731);
            foreach (var (center, radii, count) in new (Vector2, Vector2, int)[]
            {
                (new(-3.4f,27.1f), new(1.95f, 1.5f), 9), (new(-11.85f,40.1f), new(5.3f,2.2f), 15),
                (new(-4.8f,44f), new(2.6f,2.15f), 8), (new(-13.35f,51.3f), new(3.35f,2.7f), 12),
                (new(16.9f,56.5f), new(2.4f,1.55f), 8), (new(12.85f,40.9f), new(3.3f,2.75f), 8),
                (new(2.9f,56.8f), new(1.1f,2.05f), 5), (new(-3.2f,56.8f), new(1.1f,2.05f), 5),
                (new(9f,31.3f), new(3.5f,2.1f), 7), (new(-18f,47f), new(4.5f,4.0f), 11),
                (new(17f,47f), new(3.25f,4.2f), 9)
            })
            {
                decals.Add(World(center, .015f), radii * 1.45f, random.Next(-35, 36), 30 + random.Next(2),
                    new Color(.78f, .78f, .82f, .51f));
                for (int i = 0; i < count; i++)
                {
                    Vector2 point = center + Vector2.Scale(radii,
                        new Vector2((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f));
                    float size = .29f + (float)random.NextDouble() * .50f;
                    if (InShore(point, .66f))
                        decals.Add(World(point, .029f), Vector2.one * size, random.Next(360), random.Next(3, 26),
                            new Color(.75f, .75f, .82f, .84f));
                }
            }
        }

        private static bool InShore(Vector2 point, float margin)
        {
            for (int i = 0; i < Shore.Length; i++)
            {
                Vector2 a = Shore[i], span = Shore[(i + 1) % Shore.Length] - a;
                float placement = Mathf.Clamp01(Vector2.Dot(point - a, span) / span.sqrMagnitude);
                if ((a + span * placement - point).sqrMagnitude < margin * margin) return false;
            }
            bool inside = false;
            for (int i = 0, j = Shore.Length - 1; i < Shore.Length; j = i++)
            {
                Vector2 a = Shore[i], b = Shore[j];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private static Material LocalGroundMaterial(string name, string texture)
        {
            string path = $"{Folder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Monster Digger/Cemetery Ground Details"));
                material.SetVector("_DayTint", new Vector4(2.25f, 2.70f, 2.35f, 1f));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/MonsterDigger/Art/Cemetery/Ground/" + texture));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material CliffMaterial()
        {
            const string path = Folder + "/Weathered cliff.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(AssetDatabase.LoadAssetAtPath<Material>(Blockout + "Zone 02 cliff.mat"));
                AssetDatabase.CreateAsset(material, path);
            }
            var stone = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/MonsterDigger/Art/Cemetery/Ground/stone-and-grass.png");
            material.SetTexture("_BaseMap", stone);
            material.color = new Color(.74f, .70f, .84f);
            material.SetTexture("_EmissionMap", stone);
            material.SetColor("_EmissionColor", new Color(.19f, .15f, .24f));
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void CreateRenderer(Transform parent, string name, Mesh draft, Material material)
        {
            string path = $"{Folder}/{name}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                AssetDatabase.CreateAsset(draft, path);
                mesh = draft;
            }
            else
            {
                EditorUtility.CopySerialized(draft, mesh);
                Object.DestroyImmediate(draft);
            }
            Transform node = CemeteryMapAuthoring.Group(parent, name);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Vector3 World(Vector2 point, float y = 0f) => new(point.x, y, point.y);
    }
}
