using System;
using System.Collections.Generic;
using System.Linq;
using Brototo.Lighting;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class SwampAuthoring
    {
        internal const string ScenePath = "Assets/MonsterDigger/Scenes/Zone03_PutridSwamp.unity";
        private const string MainPath = "Assets/MonsterDigger/Scenes/Main.unity";
        private const string CemeteryPath = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string Art = "Assets/MonsterDigger/Art/Swamp/";
        private const string CreatureArt = "Assets/MonsterDigger/Art/Creatures/";
        private const string Jmo = "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Liquids/";
        private const string MapPath = "Assets/MonsterDigger/Art/UI/WorldMap/WorldMapCatalog.asset";
        private static readonly Vector2 Center = new(0f, 103f);

        // Start at the southern opening. The walk surface and the cliff share these vertices.
        internal static readonly Vector2[] Shore =
        {
            new(-2.01f,77.84f), new(2.01f,77.84f), new(4.3f,79.7f), new(8.7f,81.1f), new(12.1f,81.5f),
            new(15.7f,83.8f), new(20.3f,84.8f), new(21.3f,88.6f), new(23.8f,92.9f), new(22.4f,96.2f),
            new(24.8f,100.8f), new(24.1f,105.5f), new(22.4f,107.8f), new(22.8f,112.3f), new(19.2f,114.3f),
            new(17.5f,118.5f), new(14.3f,120.8f), new(10.2f,121.2f), new(7.5f,124.1f), new(2.3f,124.35f),
            new(-2.3f,124.35f), new(-6.3f,125.9f), new(-11.4f,124.1f), new(-14.6f,120.7f), new(-17.9f,119.7f),
            new(-21.7f,115.9f), new(-21.4f,111.7f), new(-24.4f,107.5f), new(-23.1f,103.3f), new(-24.5f,99.9f),
            new(-22.7f,96.5f), new(-24.0f,91.8f), new(-20.9f,88.7f), new(-19.1f,85.0f), new(-14f,84.3f),
            new(-10.2f,82f), new(-6.1f,81.8f), new(-3.8f,79.8f)
        };

        private static readonly SwampWater.Pool[] Pools =
        {
            Pond(-13.0f,92.1f,7.9f,5.6f,-21f,.4f),
            Pond( 12.4f,92.8f,7.2f,5.6f,24f,1.8f),
            Pond(  0.1f,101.2f,7.2f,4.0f,-24f,3.8f),
            Pond( 13.7f,107.8f,7.2f,6.6f,23f,.8f),
            Pond(-13.6f,110.4f,6.5f,5.4f,-35f,2.1f),
            Pond(  6.8f,117.4f,4.2f,2.5f,27f,5.2f)
        };

        private static readonly Vector2[][] Routes =
        {
            // Two banks around the sunken causeway. Leave the water surface uninterrupted.
            new Vector2[] { new(0,78),new(-.41f,83),new(.12f,86.6f),new(-2,89.3f),new(-3.62f,92),
                new(-4.8f,93.5f),new(-5.44f,96.68f),new(-8.05f,99.17f),new(-8.4f,102.2f),
                new(-6.87f,104.12f),new(-4.42f,105.27f),new(-2.68f,109.54f),new(-2.4f,113.8f),
                new(-2.83f,117.51f),new(-2.4f,119.7f),new(-.8f,122.4f),new(0,123.64f) },
            new Vector2[] { new(.12f,86.6f),new(2.57f,87.49f),new(4.47f,91.13f),new(4.05f,95.3f),
                new(6.6f,98.12f),new(7.03f,101.31f),new(4.82f,103.71f),new(2.46f,106.34f),
                new(-.4f,108.7f),new(-2.4f,113.8f) },
            new Vector2[] { new(-8.05f,99.17f),new(-11.72f,100.45f),new(-13.8f,102.8f),new(-16.91f,104.22f) },
            new Vector2[] { new(2.57f,87.49f),new(6.43f,86.75f),new(9,85.22f),new(12.9f,86) },
            new Vector2[] { new(7.03f,101.31f),new(10.77f,100.23f),new(14.03f,100.74f),new(17.25f,103.26f) },
            new Vector2[] { new(-.4f,108.7f),new(3.49f,112.81f),new(7.72f,114.02f),new(11.45f,115.21f),new(14,115) }
        };

        private static readonly Vector2[] Lamps =
        {
            new(-2.4f,82.8f), new(2.7f,83.8f), new(-5.4f,96.4f), new(8.9f,98.8f),
            new(-14.5f,101.7f), new(4.7f,111.7f), new(-5.4f,120.1f), new(.7f,119.7f)
        };

        private static readonly (Vector2 Point, string Part)[] Finds =
        {
            (new(2.0f,86.9f), "Werewolf_LeftLeg"), (new(-4.9f,93.5f), "Mummy_RightArm"),
            (new(7.0f,101.3f), "Golem_LeftArm"), (new(-13.8f,102.8f), "Werewolf_Torso"),
            (new(3.0f,112.8f), "Mummy_Head"), (new(-4.9f,113.1f), "Werewolf_RightLeg")
        };

        [MenuItem("Tools/Monster Digger/Install Murka swamp")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the swamp authoring in Edit Mode.");
            AssetDatabase.Refresh();
            Scene main = RequireScene(MainPath, OpenSceneMode.Single);
            Scene cemetery = RequireScene(CemeteryPath, OpenSceneMode.Additive);
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (scene.isLoaded && scene.isDirty)
                throw new InvalidOperationException("Save edits to Murka before rebuilding it.");
            if (!scene.isLoaded)
                scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null
                    ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                    : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            if (SceneManager.GetActiveScene() != scene && !SceneManager.SetActiveScene(scene))
                throw new InvalidOperationException("Cannot activate Murka for authoring.");
            Transform old = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "Murka")?.transform;
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var root = new GameObject("Murka").transform;
            Zone02GameplayAuthoring.EntranceSign(root, 3, Shore[0].y);
            var ground = MakeGround(Shore, Center, GroundBlend, "Murka ground", detail: 2);
            Render(root, ground, GroundMaterial());
            root.gameObject.AddComponent<MeshCollider>().sharedMesh = MakeFooting(Shore, Center, "Murka footing");
            MakeWater(root, Pools, LanternGlow, "Murka");
            BuildShore(root, Shore, Center, "Murka banks", 19);
            Transform tall = DressLandmarks(root);
            DressAtlas(root);
            var effects = root.gameObject.AddComponent<SwampWater>();
            effects.Configure(Pools, tall,
                Asset<ParticleSystem>(Jmo + "CFXR Water Ripples.prefab"),
                Asset<ParticleSystem>(Jmo + "Variants/CFXR Water Splash (Smaller, No foam).prefab"));

            effects.SetSplashHeight(.32f);
            NecropolisAuthoring.Crossing(cemetery, root, false);
            ConfigureFinds(main);
            ConfigureBoss(main);
            ConfigureCrossing(cemetery);
            ConfigureMap();
            EditorSceneManager.SetActiveScene(main);
            if (!EditorSceneManager.SaveScene(scene, ScenePath) || !EditorSceneManager.SaveScene(main) ||
                !EditorSceneManager.SaveScene(cemetery))
                throw new InvalidOperationException("Could not save Murka and its two connections.");

            if (!EditorBuildSettings.scenes.Any(entry => entry.path == ScenePath && entry.enabled))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(entry => entry.path != ScenePath)
                    .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Murka] {Zone02CompositionReview.Area(ground):F0} m², {ground.triangles.Length / 3} floor triangles, {Pools.Length} wading pools.");
        }

        internal static Scene RequireScene(string path, OpenSceneMode mode)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            if (!scene.isLoaded) return EditorSceneManager.OpenScene(path, mode);
            if (scene.isDirty) throw new InvalidOperationException("Save scene before updating the swamp connection: " + path);
            return scene;
        }

        private static SwampWater.Pool Pond(float x, float z, float width, float length, float angle, float phase) =>
            new() { center = new Vector2(x, z), radii = new Vector2(width, length), orientation = angle, phase = phase };

        internal static Mesh MakeGround(Vector2[] rimPoints, Vector2 center, Func<Vector2, Color> blend, string label,
            string folder = Art, int detail = 1)
        {
            // Extra samples only on painted surfaces. Footing and water colliders stay unchanged.
            int radialBands = 26 * detail;
            int steps = 3 * detail;
            Vector2[] rim = Enumerable.Range(0, rimPoints.Length * steps).Select(i =>
                Vector2.Lerp(rimPoints[i / steps], rimPoints[(i / steps + 1) % rimPoints.Length], (i % steps) / (float)steps)).ToArray();
            var vertices = new List<Vector3> { ToWorld(center) };
            var colors = new List<Color> { blend(center) };
            var indices = new List<int>();
            for (int band = 1; band <= radialBands; band++)
            {
                for (int i = 0; i < rim.Length; i++)
                {
                    Vector2 point = Vector2.Lerp(center, rim[i], band / (float)radialBands);
                    vertices.Add(ToWorld(point));
                    colors.Add(blend(point));
                    int start = 1 + (band - 1) * rim.Length;
                    int first = start + i, next = start + (i + 1) % rim.Length;
                    if (band == 1) Triangle(indices, 0, next, first);
                    else
                    {
                        Triangle(indices, first - rim.Length, next, first);
                        Triangle(indices, first - rim.Length, next - rim.Length, next);
                    }
                }
            }

            return SaveMesh(label, vertices, indices, null, colors, folder);
        }

        internal static Mesh MakeFooting(Vector2[] rimPoints, Vector2 center, string label, string folder = Art)
        {
            var vertices = rimPoints.Select(point => ToWorld(point)).ToList();
            vertices.Add(ToWorld(center));
            var triangles = new List<int>();
            for (int i = 0; i < rimPoints.Length; i++)
                Triangle(triangles, rimPoints.Length, (i + 1) % rimPoints.Length, i);
            return SaveMesh(label, vertices, triangles, null, null, folder);
        }

        private static Color GroundBlend(Vector2 point)
        {
            float route = DistanceToRoutes(point, Routes, 2);
            float mottling = Mathf.PerlinNoise(point.x * .27f + 25f, point.y * .24f);
            float plants = Mathf.SmoothStep(0f, .79f, Mathf.InverseLerp(1.7f, 6.8f, route + 1.8f * (mottling - .5f)));
            float low = 0f;
            foreach (var pool in Pools)
            {
                Vector2 delta = point - pool.center;
                float r = delta.magnitude / Mathf.Max(pool.radii.x, pool.radii.y);
                low = Mathf.Max(low, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.58f, 1.38f, r)));
            }
            float edge = Mathf.PerlinNoise(point.x*.74f + 32, point.y*.61f);
            float stone = Mathf.SmoothStep(1,0,Mathf.InverseLerp(.47f,2.12f,route+(edge-.5f)*1.13f)) *
                Mathf.Lerp(.61f,1f,mottling) * (1f - low * .44f);
            return new Color(low * .8f, plants * (.65f + .35f * mottling), stone, LanternGlow(point));
        }

        internal static float DistanceToRoutes(Vector2 point, Vector2[][] routes = null, int mainRoutes = int.MaxValue)
        {
            float distance = float.PositiveInfinity;
            routes ??= Routes;
            for (int r = 0; r < routes.Length; r++)
            {
                var route = routes[r];
                float weight = r < mainRoutes ? 1f : 2.25f;
                for (int i = 1; i < route.Length; i++)
                {
                    Vector2 edge = route[i] - route[i - 1];
                    float along = Mathf.Clamp01(Vector2.Dot(point - route[i - 1], edge) / edge.sqrMagnitude);
                    distance = Mathf.Min(distance, (point - route[i - 1] - edge * along).sqrMagnitude * weight);
                }
            }
            return Mathf.Sqrt(distance);
        }

        private static float LanternGlow(Vector2 point)
        {
            float warmth = 0f;
            foreach (var lamp in Lamps)
                warmth = Mathf.Max(warmth, 1f - Mathf.SmoothStep(.2f, 14f, (point - lamp).sqrMagnitude));
            return warmth;
        }

        private static Material GroundMaterial()
        {
            var material = MaterialAt("Murka soil", "Monster Digger/Swamp Ground");
            material.SetTexture("_Mud", Texture("mud", false));
            material.SetTexture("_WetBank", Texture("wet-bank", false));
            material.SetTexture("_Reeds", Texture("overgrown-ground", false));
            material.SetTexture("_Stones", Texture("stone-and-timber", false));
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material MarshWaterMaterial()
        {
            // Khepra and Sylva still use the original shared water.
            var material = MaterialAt("Murka bubbling pools", "Monster Digger/Swamp Surface");
            material.EnableKeyword("_MARSH");
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static void MakeWater(Transform root, SwampWater.Pool[] pools, Func<Vector2, float> glow, string prefix, string folder = Art)
        {
            const int segments = 48;
            float[] rings = { .62f, .83f, .94f, 1f };
            float[] opacity = { 1f, .91f, .64f, 0f };
            var material = folder == Art ? MarshWaterMaterial() : MaterialAt("Murka water", "Monster Digger/Swamp Surface");
            for (int pond = 0; pond < pools.Length; pond++)
            {
                SwampWater.Pool pool = pools[pond];
                var vertices = new List<Vector3> { ToWorld(pool.center, SwampWater.SurfaceHeight) };
                var colors = new List<Color> { new(glow(pool.center), 0f, 0f, 1f) };
                var indices = new List<int>();
                for (int ring = 0; ring < rings.Length; ring++)
                    for (int i = 0; i < segments; i++)
                    {
                        Vector2 point = pool.Point(i * Mathf.PI * 2f / segments, rings[ring]);
                        vertices.Add(ToWorld(point, SwampWater.SurfaceHeight + pond * .00035f));
                        colors.Add(new Color(glow(point), 0f, 0f, opacity[ring]));
                        int start = 1 + ring * segments;
                        int first = start + i, next = start + (i + 1) % segments;
                        if (ring == 0) Triangle(indices, 0, next, first);
                        else
                        {
                            Triangle(indices, first - segments, next, first);
                            Triangle(indices, first - segments, next - segments, next);
                        }
                    }
                string label = $"{prefix} wading pool {pond + 1}";
                Render(Group(root, label), SaveMesh(label, vertices, indices, null, colors, folder), material);
            }
        }

        internal static void BuildShore(Transform root, Vector2[] rimPoints, Vector2 center, string label, int northExit, Material rock = null, string folder = Art,
            HashSet<int> bridgeOpenings = null)
        {
            var cliff = Group(root, rock == null ? "Eroded peat banks" : "Sandstone cliffs");
            float[] levels = { 0f, -.62f, -1.85f, -4.4f };
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new List<int>();
            for (int band = 0; band < levels.Length; band++)
            {
                float distance = 0f;
                for (int i = 0; i < rimPoints.Length; i++)
                {
                    Vector2 point = rimPoints[i];
                    Vector2 outward = (point - center).normalized;
                    float turn = Mathf.Sin(i * 2.41f) * .28f;
                    vertices.Add(ToWorld(point + outward * band * (.32f + turn),
                        levels[band] + turn * band));
                    uv.Add(new Vector2(distance * .25f, levels[band] * .33f));
                    if (i < rimPoints.Length - 1) distance += Vector2.Distance(point, rimPoints[i + 1]);
                    if (band == 0 || (i == 0 && bridgeOpenings == null)) continue;
                    int next = band * rimPoints.Length + (i + 1) % rimPoints.Length;
                    int here = band * rimPoints.Length + i;
                    Triangle(faces, here - rimPoints.Length, next - rimPoints.Length, here);
                    Triangle(faces, next - rimPoints.Length, next, here);
                }
            }
            var material = rock ?? Asset<Material>("Assets/MonsterDigger/Art/Cemetery/Zone02Blockout/Zone 02 cliff.mat");
            Render(cliff, SaveMesh(label, vertices, faces, uv, null, folder), material);

            var limits = Group(root, "Bank collision");
            for (int i = bridgeOpenings == null ? 1 : 0; i < rimPoints.Length; i++)
            {
                if (i == northExit || bridgeOpenings?.Contains(i) == true) continue;
                Vector2 a = rimPoints[i], b = rimPoints[(i + 1) % rimPoints.Length];
                Vector2 edge = b - a;
                Vector2 mid = (a + b) * .5f;
                Vector2 inward = new Vector2(-edge.y, edge.x).normalized;
                Transform wall = Group(limits, "Protected bank");
                wall.SetPositionAndRotation(ToWorld(mid + inward * .085f, .51f),
                    Quaternion.LookRotation(ToWorld(edge.normalized)));
                wall.gameObject.AddComponent<BoxCollider>().size = new Vector3(.26f, 1.16f, edge.magnitude + .25f);
            }
        }

        private static Transform DressLandmarks(Transform root)
        {
            var props = new CemeteryPropLibrary();
            Transform tall = Group(root, "Fadable landmarks");
            Transform stone = Group(root, "Ruins and boulders");
            foreach (var (position, yaw, height) in new[]
            {
                (new Vector2(-8.8f,86f), 32f, 3.8f), (new Vector2(17f,95.3f), -47f, 4.7f),
                (new Vector2(-17.7f,105.2f), 122f, 5.2f), (new Vector2(-10f,115.1f), 51f, 4.2f),
                (new Vector2(10.7f,118.2f), 195f, 4.5f)
            })
                props.Place(height > 4.5f ? "dead-tree-02" : "dead-tree-01", tall, position, yaw, height);

            props.Place("stone-gate-arch", tall, new Vector2(-2.4f,121.4f), 180f, 3.85f);
            props.Fit("stone-wall", stone, new Vector2(-6.1f,121f), -12f, new Vector3(3.3f,1.04f,.49f));
            props.Fit("stone-wall", stone, new Vector2(.9f,121.0f), 15f, new Vector3(2.7f,.80f,.58f));

            props.Place("stone-post", stone, new Vector2(-5.7f,119.4f), 13f, 1.15f);
            props.Place("stone-post", stone, new Vector2(1.1f,119.5f), -10f, 1.32f);
            foreach (var (point, height, angle) in new[]
            {
                (new Vector2(-5.1f,85.8f),1.2f,30f),(new Vector2(5.5f,86.9f),.86f,-22f),
                (new Vector2(-10f,94.7f),1.22f,78f),(new Vector2(-1.7f,96.2f),.58f,46f),
                (new Vector2(14.7f,99f),1.42f,14f),(new Vector2(-16.7f,101.3f),.75f,-16f),
                (new Vector2(-9.75f,105.6f),1.1f,70f),(new Vector2(-7.3f,115.1f),.84f,47f),
                (new Vector2(7.9f,113.9f),1.31f,-35f),(new Vector2(.55f,117.8f),.72f,5f)
            })
                props.Place(height > 1f ? "rock-large" : "rock-medium", stone, point, angle, height);

            // Large rock silhouettes alternate with exposed peat and vegetation between the shore vertices.
            for (int i = 2; i < Shore.Length; i++)
            {
                if (i % 5 == 0) continue;
                if (i == 19) continue;
                Vector2 point = Vector2.MoveTowards(Shore[i], Center, .75f);
                props.Place(i % 3 == 0 ? "rock-large" : "rock-medium", stone, point,
                    (i * 127f) % 360f, i % 3 == 0 ? 1.48f : .91f);
            }

            Transform lighting = Group(root, "Lantern posts");
            var lightingProfile = Asset<Brototo.Lighting.LightingSettings>("Assets/MonsterDigger/Art/Lighting/CemeteryNight.asset");
            for (int i = 0; i < Lamps.Length; i++)
            {
                var post = props.Place("gothic-lamppost", lighting, Lamps[i], 20f + i * 41f, 1.97f);
                // QuickOutline walks the post hierarchy. Keep the transparent halo mesh outside it.
                Transform glow = Group(lighting, "Swamp lantern halo");
                glow.position = post.transform.position + Vector3.up * 1.32f;
                glow.gameObject.AddComponent<FakeLightSource>().Configure(lightingProfile,
                    new Color(1f, .66f, .21f), 1.4f, .38f);
            }
            return tall;
        }

        internal static void DressAtlas(Transform root)
        {
            var texture = Texture("decorations", true);
            var material = MaterialAt("Murka painted details", "Monster Digger/Cemetery Ground Details");
            material.SetTexture("_BaseMap", texture);
            // Water renders first so the floating foliage and low plants can overlap the surface.
            material.renderQueue = 2980;
            EditorUtility.SetDirty(material);
            RectInt[] grasses = { new(24,16,203,172), new(245,52,192,132), new(465,83,115,91) };
            RectInt[] reeds = { new(18,530,205,147), new(254,537,143,134), new(415,549,135,125) };
            RectInt[] moss = { new(17,389,280,132), new(320,433,120,84), new(464,398,216,132),
                new(831,388,218,139), new(1100,416,128,96) };
            RectInt[] lilies = { new(25,679,237,106), new(308,695,160,91), new(503,696,155,87),
                new(690,706,105,66), new(835,717,119,51), new(977,690,140,83), new(1125,702,110,71) };
            var random = new System.Random(33489);
            for (int sector = 0; sector < Pools.Length; sector++)
            {
                SwampWater.Pool pool = Pools[sector];
                var batch = new DetailMesh();
                for (int n = 0; n < 24; n++)
                {
                    float angle = n * (Mathf.PI * 2f / 24f) + Range(random, -.17f, .17f);
                    bool floating = n % 3 == 0;
                    Vector2 point = pool.Point(angle, floating ? Range(random, .23f, .74f) : Range(random, .92f, 1.16f));
                    if (!Inside(point)) continue;
                    RectInt tile = Pick(floating ? lilies : moss, random);
                    batch.Add(point, floating ? SwampWater.SurfaceHeight + .014f : .027f, tile,
                        Range(random, .74f, floating ? 1.35f : 2.3f), false);
                    if (floating || n % 5 == 0 || DistanceToRoutes(point) < 1.0f) continue;
                    Vector2 back = pool.Point(angle, Range(random, .98f, 1.14f));
                    if (Inside(back))
                        batch.Add(back, .04f, Pick(n % 3 == 1 ? reeds : grasses, random),
                            Range(random, .85f, 1.7f), true);
                }

                for (int n = 0; n < 16; n++)
                {
                    Vector2 point = pool.center + new Vector2(Range(random, -12f, 12f), Range(random,-9f,9f));
                    if (!Inside(point) || Pools.Any(item => item.Covers(point))) continue;
                    float distance = DistanceToRoutes(point);
                    bool high = distance > 1.5f && n % 3 != 0;
                    batch.Add(point, .032f, Pick(high ? grasses : moss, random), Range(random, .55f, 1.60f), high);
                }
                batch.Save(root, $"Murka vegetation {sector + 1}", material);
            }

            var landmarks = new DetailMesh();
            landmarks.Add(new Vector2(-17.2f,104.1f), .04f, new RectInt(318,1023,176,125), 2.05f, true);
            landmarks.Add(new Vector2(-15.9f,103.6f), .04f, new RectInt(529,1047,114,103), 1.27f, true);
            landmarks.Add(new Vector2(-17f,102.1f), .04f, new RectInt(27,1022,158,121), 1.60f, true);
            landmarks.Add(new Vector2(5.2f,106f), .035f, new RectInt(21,799,258,109), 2.5f, true);
            landmarks.Add(new Vector2(16.7f,96.6f), .04f, new RectInt(459,915,201,105), 2.1f, true);
            landmarks.Add(new Vector2(15.3f,97.6f), .04f, new RectInt(25,922,149,104), 1.36f, true);
            landmarks.Add(new Vector2(-7.1f,115.4f), .04f, new RectInt(1001,1021,210,127), 1.75f, true);
            landmarks.Add(new Vector2(2.4f,82.0f), .032f, new RectInt(872,804,148,91), 1.43f, false);
            landmarks.Add(new Vector2(4.3f,90.4f), .032f, new RectInt(873,806,146,88), 1.76f, false);
            landmarks.Add(new Vector2(4.8f,91.05f), .035f, new RectInt(1052,823,101,64), 1.53f, false);
            landmarks.Add(new Vector2(5.3f,91.7f), .035f, new RectInt(872,805,147,90), 1.72f, false);
            landmarks.Add(new Vector2(-4.45f,115.6f), .033f, new RectInt(18,210,271,170), 1.85f, false);
            landmarks.Add(new Vector2(-2.1f,117.3f), .033f, new RectInt(316,241,172,129), 1.53f, false);
            landmarks.Add(new Vector2(-1.6f,118.8f), .034f, new RectInt(758,257,148,92), 1.42f, false);
            landmarks.Save(root, "Murka landmark details", material);
        }

        private sealed class DetailMesh
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<int> indices = new();
            private readonly List<Vector2> uv = new();
            private readonly List<Color> colors = new();

            internal void Add(Vector2 point, float y, RectInt tile, float width, bool upright)
            {
                if (Vector2.Distance(point,new Vector2(BossPosition.x,BossPosition.z)) < 4.65f) return;
                float height = width * tile.height / tile.width;
                Vector3 center = ToWorld(point, y);
                Vector3 right = Vector3.right * (width * .5f);
                // Face the existing camera with a gently inclined card rather than following it.
                Vector3 up = upright ? new Vector3(0, .91f, .41f) * height : Vector3.forward * height;
                Vector3 bottom = upright ? center : center - up * .5f;
                int first = vertices.Count;
                vertices.Add(bottom - right);
                vertices.Add(bottom + right);
                vertices.Add(bottom - right + up);
                vertices.Add(bottom + right + up);
                const float sourceSize = 1254f;
                float u0 = (tile.xMin + 1f) / sourceSize, u1 = (tile.xMax - 1f) / sourceSize;
                float v0 = 1f - (tile.yMax - 1f) / sourceSize, v1 = 1f - (tile.yMin + 1f) / sourceSize;
                uv.Add(new Vector2(u0, v0)); uv.Add(new Vector2(u1, v0));
                uv.Add(new Vector2(u0, v1)); uv.Add(new Vector2(u1, v1));
                Color tint = Color.Lerp(new Color(.65f,.73f,.85f,.93f),
                    new Color(1f,.88f,.66f,1f), LanternGlow(point));
                for (int i = 0; i < 4; i++) colors.Add(tint);
                Triangle(indices, first, first + 2, first + 1);
                Triangle(indices, first + 1, first + 2, first + 3);
            }

            internal void Save(Transform parent, string label, Material material) =>
                Render(Group(parent, label), SaveMesh(label, vertices, indices, uv, colors), material);
        }

        private static void ConfigureFinds(Scene main)
        {
            ArmySector sector = main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ArmySector>()).Single();
            using var serialized = new SerializedObject(sector);
            var digs = serialized.FindProperty("swampDigs");
            digs.arraySize = Finds.Length;
            for (int i = 0; i < Finds.Length; i++)
            {
                var (point, part) = Finds[i];
                if (!Inside(point) || Pools.Any(pool => pool.Covers(point)))
                    throw new InvalidOperationException($"Swamp dig {i + 1} must be on dry ground.");
                var entry = digs.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("position").vector3Value = ToWorld(point);
                entry.FindPropertyRelative("part").objectReferenceValue = Asset<BodyPartDefinition>(CreatureArt + part + ".asset");
                entry.FindPropertyRelative("alternative").objectReferenceValue = null;
                entry.FindPropertyRelative("alternativeChance").floatValue = 0f;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureCrossing(Scene cemetery)
        {
            var crossing = cemetery.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CemeteryRoyalCrossing>()).Single();
            using var configured = new SerializedObject(crossing);
            configured.FindProperty("destinationScene").stringValue = ScenePath;
            configured.ApplyModifiedPropertiesWithoutUndo();
        }

        private const string BossId = "murka-frankenstein";
        internal static readonly Vector3 BossPosition = new(-2.4f, 0f, 113.8f);
        internal static Sprite FrankensteinPortrait =>
            Asset<BodyPartDefinition>("Assets/MonsterDigger/Art/Creatures/Frankenstein_Head.asset").Icon;

        internal static void ConfigureBoss(Scene main)
        {
            var sector = main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ArmySector>()).Single();
            var parts = Zone02GameplayAuthoring.Parts("Frankenstein");
            ArmySector.Encounter Guard(string id, Vector3 position, int health, int damage, AnatomicalSlot slot) => new()
            {
                id = "murka-" + id, position = position, parts = parts, health = health,
                damage = damage, speed = 1.65f, awareness = 4f, leash = 5.2f, attackInterval = 1.66f,
                arrival = ArmySector.Arrival.Patrol, patrolOffset = new Vector2(1.3f, .5f),
                reward = slot, victoryGold = 14
            };
            sector.swampEncounters = new[]
            {
                Guard("reeds", new Vector3(-2.2f, 0, 91.2f), 80, 5, AnatomicalSlot.LeftArm),
                Guard("bank", new Vector3(-10.8f, 0, 101.9f), 100, 6, AnatomicalSlot.Torso),
                Guard("ford", new Vector3(3.2f, 0, 106.5f), 120, 7, AnatomicalSlot.RightLeg),
                new ArmySector.Encounter
                {
                    id = BossId, position = BossPosition, parts = parts,
                    health = 290, damage = 8, speed = 1.77f, awareness = 6.2f, leash = 7f,
                    attackInterval = 1.9f, attackWindup = .74f, scale = 1.56f,
                    boss = true, arrival = ArmySector.Arrival.Standing, arena = new Rect(-8.4f, 107f, 12f, 13f),
                    reward = AnatomicalSlot.Head, victoryGold = 58
                }
            };
            EditorSceneManager.MarkSceneDirty(main);
        }

        internal static void ConfigureMap()
        {
            var catalog = Asset<WorldMapCatalog>(MapPath);
            var swamp = catalog.territories.Single(area => area.id == CemeteryRoyalCrossing.DestinationId);
            var art = Asset<WorldMapArt>("Assets/MonsterDigger/Resources/MonsterDigger/WorldMap.asset");
            art.territories.Single(t => t.id == swamp.id).portrait = FrankensteinPortrait;
            EditorUtility.SetDirty(art);
            swamp.boss = "Frankenstein";
            var boss = Landmark(BossId, swamp.boss, WorldMapCatalog.LandmarkKind.Boss, BossPosition);
            boss.discoveryEncounter = "encounter/" + BossId;
            swamp.access = WorldMapCatalog.Access.RoyalGate;
            swamp.unlockHint = "Defeat the Skeleton King";
            swamp.worldBounds = new Rect(-25f, 78f, 50f, 48f);
            swamp.destinationId = "swamp-landing";
            swamp.landmarks = new[]
            {
                Landmark("swamp-landing", "Swamp Landing", WorldMapCatalog.LandmarkKind.Waystone, SwampWater.Arrival),
                Landmark("swamp-fungal-bank", "Fungal Bank", WorldMapCatalog.LandmarkKind.Waystone, new Vector3(-14f,0f,102.7f)),
                Landmark("swamp-ruined-gate", "Ruined Gate", WorldMapCatalog.LandmarkKind.Waystone, new Vector3(-2.4f,0f,118.9f)),
                boss
            };
            swamp.objectives = swamp.landmarks.Select(point => new WorldMapCatalog.Objective
            {
                kind = point == boss ? WorldMapCatalog.ObjectiveKind.Encounter : WorldMapCatalog.ObjectiveKind.Landmark,
                id = point == boss ? boss.discoveryEncounter : point.id
            }).Append(new WorldMapCatalog.Objective
            {
                kind = WorldMapCatalog.ObjectiveKind.AnatomicalSlots, id = "sector3/dig-", count = Finds.Length
            }).ToArray();
            swamp.anatomyFamilies = new[] { "Werewolf", "Mummy", "Golem", "Frankenstein" };
            EditorUtility.SetDirty(catalog);
        }

        internal static WorldMapCatalog.Landmark Landmark(string id, string label, WorldMapCatalog.LandmarkKind kind, Vector3 world) =>
            new() { id = id, title = label, kind = kind, world = world, radius = 3.6f };

        internal static bool Inside(Vector2 point, Vector2[] rim = null)
        {
            rim ??= Shore;
            bool inside = false;
            for (int i = 0, j = rim.Length - 1; i < rim.Length; j = i++)
            {
                Vector2 a = rim[i], b = rim[j];
                if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private static T Pick<T>(T[] choices, System.Random random) => choices[random.Next(choices.Length)];
        private static float Range(System.Random random, float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        private static Vector3 ToWorld(Vector2 point, float y = 0f) => new(point.x, y, point.y);
        private static Transform Group(Transform parent, string title) => CemeteryMapAuthoring.Group(parent, title);

        internal static void Triangle(List<int> indices, int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        internal static Mesh SaveMesh(string label, List<Vector3> vertices, List<int> indices,
            List<Vector2> uv, List<Color> colors, string folder = Art)
        {
            string path = folder + label + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = label };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            if (uv != null) mesh.SetUVs(0, uv);
            if (colors != null) mesh.SetColors(colors);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        internal static void Render(Transform node, Mesh mesh, Material material)
        {
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        internal static Material MaterialAt(string label, string shader, string folder = Art)
        {
            string path = folder + label + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader source = Shader.Find(shader);
            if (source == null) throw new InvalidOperationException($"Missing shader {shader}.");
            if (material == null)
            {
                material = new Material(source);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        internal static Texture2D Texture(string name, bool atlas, string folder = Art)
        {
            string path = folder + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var wrap = atlas ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            int aniso = atlas ? 1 : 4;
            if (importer.maxTextureSize != 1024 || importer.wrapMode != wrap ||
                importer.alphaIsTransparency != atlas || importer.anisoLevel != aniso)
            {
                importer.maxTextureSize = 1024;
                importer.wrapMode = wrap;
                importer.alphaIsTransparency = atlas;
                importer.mipmapEnabled = true;
                importer.anisoLevel = aniso;
                importer.SaveAndReimport();
            }
            return Asset<Texture2D>(path);
        }

        internal static T Asset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null && typeof(T) == typeof(ParticleSystem))
                asset = AssetDatabase.LoadAssetAtPath<GameObject>(path)?.GetComponent<ParticleSystem>() as T;
            if (asset == null) throw new InvalidOperationException($"Missing Murka asset: {path}");
            return asset;
        }
    }
}
