using System;
using System.IO;
using System.Linq;
using Brototo.Movement;
using MonsterDigger.Exploration;
using MonsterDigger.Foundation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    public static class ExplorationAuthoring
    {
        private const string Art = "Assets/MonsterDigger/Art/Gravedigger";
        private const string Pickups = "Assets/3D Props - Adorable Items/Adorable 3D Items/Prefabs";
        private const string BrototoSounds = "Assets/Brototo/Gameplay/Audio";
        internal const string RootName = "GameManager";
        internal const float ShovelScale = .19978501f;
        private static readonly Color Ivory = new Color(1f, .93f, .62f, 1f);

        [MenuItem("Tools/Monster Digger/Install exploration")]
        public static void Install()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != CemeteryGroundAuthoring.ScenePath)
                throw new InvalidOperationException("Open Main in edit mode.");
            GameObject[] roots = scene.GetRootGameObjects();
            if (roots.Any(item => item.GetComponent<GravediggerExploration>() != null))
                return;

            var player = roots.Single(item => item.name == "Gravedigger").GetComponent<PlayerMovement>();
            var layout = roots.Single(item => item.name == "Cemetery Layout");
            var camera = roots.Single(item => item.name == "Main Camera").GetComponent<Camera>();
            var terrain = roots.Single(item => item.name == "Cemetery Ground").GetComponent<Terrain>();
            Transform laboratory = layout.GetComponentsInChildren<Transform>(true).Single(item => item.name == "Laboratory Anchor");
            var animator = player.GetComponentInChildren<Animator>();
            var detector = PrepareTool("gravedigger-detector", .59f, .775f);
            var shovel = PrepareTool("gravedigger-shovel", .69f, .93f);
            Sprite[] portraits = new[] { "Surprise", "Focus", "Effort", "Delight", "Frustration" }.Select(PreparePortrait).ToArray();
            var holePalette = PrepareHolePalette(terrain);

            var root = roots.SingleOrDefault(item => item.name == RootName) ?? new GameObject(RootName);
            var equipment = Group(player.transform, "Exploration Equipment");
            var radar = ((GameObject)PrefabUtility.InstantiatePrefab(detector, equipment)).transform;
            radar.SetLocalPositionAndRotation(new Vector3(.06f, .449f, .384f), Quaternion.Euler(85.472f, -2.012f, 177.803f));
            radar.localScale = Vector3.one * .73483f;
            var spade = ((GameObject)PrefabUtility.InstantiatePrefab(shovel, equipment)).transform;
            spade.SetLocalPositionAndRotation(new Vector3(.818f, .58f, .027f),
                Quaternion.Euler(2.181f, 94.716f, 2.393f));
            spade.localScale = Vector3.one * ShovelScale;
            spade.gameObject.SetActive(false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(radar);
            PrefabUtility.RecordPrefabInstancePropertyModifications(spade);
            PrefabUtility.RecordPrefabInstancePropertyModifications(spade.gameObject);
            var coil = Group(radar, "Coil Origin");
            coil.localPosition = new Vector3(0f, -.46f, 0f);
            var holder = animator.gameObject.AddComponent<GravediggerToolPose>();
            holder.Configure(player.transform, radar, spade, coil);
            var bag = Group(equipment, "Finds on Backpack");
            bag.localPosition = new Vector3(0f, .56f, -.24f);

            Material traces = Material("Exploration Trace", "Sprites/Default", Color.white);
            Material earth = Material("Turned Earth", "Universal Render Pipeline/Lit", new Color(.35f, .17f, .085f));
            Material sparks = Material("Dirt and Sparks", "Sprites/Default", Color.white);
            Mesh mound = EarthMesh("Uneven Mound");
            var sitesParent = Group(root.transform, "Buried Finds");
            GameObject secondGate = layout.transform.Find(CemeteryMapAuthoring.Sector2Gates).gameObject;
            GameObject thirdGate = layout.transform.Find(CemeteryMapAuthoring.Sector3Gates).gameObject;
            var sites = new[]
            {
                Site(sitesParent, "entry-path", -.33f, 2.05f, "bone", false, null),
                Site(sitesParent, "crooked-tree", 3.05f, 5.8f, "skull", false, null),
                Site(sitesParent, "first-tombs", -5.65f, -4.6f, "bone", false, null),
                Site(sitesParent, "old-entrance", 1.7f, -8.4f, "skull", false, null),
                Site(sitesParent, "terrace-edge", -7.75f, 6.12f, "bone", false, null),
                Site(sitesParent, "arena-path", 5.7f, 8.4f, "skull", true, null),
                Site(sitesParent, "east-enclosure", 9.15f, -2.8f, "bone", false, null),
                Site(sitesParent, "old-cemetery-path", 20.3f, 2.45f, "skull", true, secondGate),
                Site(sitesParent, "necropolis-path", 39.4f, 1.25f, "bone", true, thirdGate)
            };

            var wave = Line(root.transform, "Radar Wave", traces, .033f, true, Color.white);
            var halo = Line(root.transform, "Radar Halo", traces, .092f, true, Color.white);
            var dust = Particles(root.transform, "Soil Chips", sparks, 2.8f);
            var glints = Particles(root.transform, "Discovery Glints", sparks, .55f);
            var face = Group(root.transform, "Facial Reaction").gameObject.AddComponent<SpriteRenderer>();
            face.sortingOrder = 12;
            face.enabled = false;
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Brototo/Gameplay/Resources/GameAudio.mixer");
            audio.outputAudioMixerGroup = mixer.FindMatchingGroups("Sound FX").Single();
            Hud(root.transform, out Text caption, out Text counter);

            var effects = root.AddComponent<ExplorationEffects>();
            effects.Configure(wave, halo, dust, glints, face, portraits, animator.GetBoneTransform(HumanBodyBones.Head),
                camera, audio, new[]
                {
                    Clip($"{Art}/Feedback/RadarPing.wav"), Clip($"{Art}/Feedback/ShovelImpact.wav"),
                    Clip($"{BrototoSounds}/Discovery.wav"), Clip($"{BrototoSounds}/CollectPop.wav"),
                    Clip($"{BrototoSounds}/StarChimeFinish.wav")
                }, caption, counter);
            var exploration = root.AddComponent<GravediggerExploration>();
            exploration.Configure(player, holder, effects, bag, laboratory, sites);
            exploration.ConfigureHoles(holePalette);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save exploration in Main.");
            Debug.Log($"[Monster Digger] Exploration installed with {sites.Length} excavation sites.");
            return;

            ExcavationSite Site(Transform parent, string id, float x, float z, string pickup, bool rare, GameObject gate)
            {
                Transform point = Group(parent, id);
                point.localPosition = new Vector3(x, 0f, z);
                var bump = Model(point, "Earthen Mound", mound, new[] {earth});
                var hole = CreateHole(point);
                var hint = Line(point, "Detection Diamond", traces, .041f, false, Ivory);
                hint.positionCount = 5;
                for (int i = 0; i < 5; i++)
                {
                    float angle = i * Mathf.PI * .5f;
                    hint.SetPosition(i, new Vector3(Mathf.Sin(angle) * .57f, .065f, Mathf.Cos(angle) * .57f));
                }
                var progress = Line(point, "Dig Progress", traces, .072f, false, new Color(.53f, 1f, .30f));
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pickups}/{pickup}.prefab");
                var find = (GameObject)PrefabUtility.InstantiatePrefab(asset, point);
                var renderer = find.GetComponentInChildren<MeshRenderer>();
                Bounds limits = renderer.bounds;
                PrepareFindMaterial(renderer);
                find.transform.localScale *= (rare ? .34f : .25f) / Mathf.Max(limits.size.x, limits.size.y, limits.size.z);
                find.AddComponent<Outline>().OutlineWidth = 1.5f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(find.transform);
                bump.SetActive(false);
                find.SetActive(false);
                var site = point.gameObject.AddComponent<ExcavationSite>();
                site.Configure(id, gate, bump, hole, hint, progress, find.transform, rare);
                return site;
            }
        }

        private static GameObject PrepareTool(string id, float height, float grip)
        {
            string directory = $"{Art}/Equipment/{id}";
            string prefabPath = $"{directory}/{id}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existing != null)
                return existing;
            string meshPath = $"{directory}/{id}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(meshPath);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.isReadable = true;
            importer.SaveAndReimport();
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>($"{directory}/BaseColor.png");
            var material = Material(id, "Universal Render Pipeline/Lit", Color.white, directory);
            material.SetTexture("_BaseMap", color);
            material.SetFloat("_Smoothness", .24f);
            if (id == "gravedigger-detector")
                PrepareDetectorEmission(material);
            EditorUtility.SetDirty(material);

            var root = new GameObject(id == "gravedigger-detector" ? "Detector" : "Shovel");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(meshPath), root.transform);
                var mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                if (mesh.GetIndexCount(0) / 3 > 1200 || color == null || color.width != 1024)
                    throw new InvalidOperationException($"Check the mobile mesh and base color for {id}.");
                var renderer = model.GetComponentInChildren<MeshRenderer>();
                renderer.sharedMaterial = material;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                model.transform.localScale *= height / renderer.bounds.size.y;
                Bounds bounds = renderer.bounds;
                model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y - grip * height, -bounds.center.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                var outline = root.AddComponent<Outline>();
                outline.OutlineWidth = 1.5f;
                outline.OutlineMode = Outline.Mode.OutlineVisible;
                outline.OutlineColor = new Color32(26, 16, 29, 255);
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void PrepareFindMaterial(MeshRenderer renderer)
        {
            var source = renderer.sharedMaterial;
            if (source.shader.name == "Universal Render Pipeline/Lit")
                return;
            var material = Material($"Find {source.name}", "Universal Render Pipeline/Lit", Color.white);
            material.SetTexture("_BaseMap", source.mainTexture);
            material.SetFloat("_Smoothness", .18f);
            renderer.sharedMaterial = material;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            EditorUtility.SetDirty(material);
        }

        internal static void PrepareDetectorEmission(Material material)
        {
            const string mask = Art + "/Equipment/gravedigger-detector/EnergyMask.png";
            material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(mask));
            material.SetColor("_EmissionColor", new Color(.37f, .9f, .26f));
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
        }

        private static Sprite PreparePortrait(string name)
        {
            string path = $"{Art}/Reactions/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 730f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        internal static ExcavationHolePalette PrepareHolePalette(Terrain terrain)
        {
            var layers = terrain.terrainData.terrainLayers;
            var sprites = new Sprite[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                string path = $"Assets/MonsterDigger/Art/Cemetery/Ground/Excavation/trou-{layers[i].diffuseTexture.name}.png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    throw new InvalidOperationException($"Missing excavation sprite: {path}");
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 1000f;
                importer.mipmapEnabled = true;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return new ExcavationHolePalette(terrain, layers, sprites);
        }

        internal static SpriteRenderer CreateHole(Transform site)
        {
            Transform surface = Group(site, "Excavation Hole");
            surface.SetLocalPositionAndRotation(Vector3.up * .024f, Quaternion.Euler(90f, 0f, 0f));
            var renderer = surface.gameObject.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            return renderer;
        }

        private static Mesh EarthMesh(string name)
        {
            string path = $"{Art}/Feedback/{name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
                return existing;
            const int count = 22;
            var vertices = new Vector3[count * 2 + 1];
            var rim = new int[count * 6];
            var middle = new int[count * 3];
            vertices[0] = Vector3.up * .169f;
            for (int i = 0; i < count; i++)
            {
                float angle = 2f * Mathf.PI * i / count;
                float rough = 1f + .115f * Mathf.Sin(angle * 5f + .8f) + .065f * Mathf.Cos(angle * 9f);
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[1 + i] = radial * (.27f * rough) +
                    Vector3.up * (.135f + .015f * Mathf.Sin(angle * 7f));
                vertices[1 + count + i] = radial * (.49f * rough) + Vector3.up * .012f;
                int a = 1 + i;
                int b = 1 + (i + 1) % count;
                int c = a + count;
                int d = b + count;
                rim[i * 6] = a; rim[i * 6 + 1] = b; rim[i * 6 + 2] = c;
                rim[i * 6 + 3] = b; rim[i * 6 + 4] = d; rim[i * 6 + 5] = c;
                middle[i * 3] = 0; middle[i * 3 + 1] = b; middle[i * 3 + 2] = a;
            }
            var mesh = new Mesh { name = name, vertices = vertices };
            mesh.SetTriangles(rim.Concat(middle).ToArray(), 0);
            mesh.RecalculateNormals();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static GameObject Model(Transform root, string name, Mesh mesh, Material[] materials)
        {
            var body = Group(root, name).gameObject;
            body.AddComponent<MeshFilter>().sharedMesh = mesh;
            body.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return body;
        }

        private static ParticleSystem Particles(Transform root, string name, Material material, float gravity)
        {
            var system = Group(root, name).gameObject.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;
            main.maxParticles = 96;
            main.gravityModifier = gravity;
            var emission = system.emission;
            emission.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }

        private static LineRenderer Line(Transform parent, string name, Material material, float width, bool world, Color color)
        {
            var line = Group(parent, name).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.useWorldSpace = world;
            line.numCornerVertices = 1;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.startColor = line.endColor = color;
            line.enabled = false;
            return line;
        }

        private static void Hud(Transform root, out Text caption, out Text bag)
        {
            var canvas = new GameObject("Exploration HUD", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(root, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 20;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = .5f;
            var safe = Rect(canvas.transform, "Safe Area");
            safe.anchorMin = Vector2.zero;
            safe.anchorMax = Vector2.one;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            safe.gameObject.AddComponent<FoundationSafeArea>();
            var badge = Rect(safe, "Bag Badge");
            badge.anchorMin = badge.anchorMax = Vector2.one;
            badge.anchoredPosition = new Vector2(-126, -74);
            badge.sizeDelta = new Vector2(175, 74);
            var frame = badge.gameObject.AddComponent<Image>();
            frame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath("ae9f8677ca3c24a7c80d7217a941f886"));
            frame.raycastTarget = false;
            bag = TextLabel(badge, "Bag Count", new Vector2(.5f, .5f), new Vector2(0, 2), new Vector2(165, 66), 38);
            caption = TextLabel(safe, "Exploration Prompt", new Vector2(.5f, 0), new Vector2(0, 148),
                new Vector2(1000, 76), 36);
        }

        private static Text TextLabel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            var node = Rect(parent, name);
            node.anchorMin = node.anchorMax = anchor;
            node.anchoredPosition = position;
            node.sizeDelta = size;
            var label = node.gameObject.AddComponent<Text>();
            label.font = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath("c16eb7d7c3953489db00312b8b09df4b"));
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Ivory;
            label.raycastTarget = false;
            var shadow = node.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.12f, .075f, .15f, 1);
            shadow.effectDistance = new Vector2(2.5f, -2.5f);
            return label;
        }

        private static RectTransform Rect(Transform parent, string name)
        {
            var result = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            result.SetParent(parent, false);
            return result;
        }

        private static Material Material(string name, string shader, Color color, string directory = Art + "/Feedback")
        {
            string path = $"{directory}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find(shader)) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        private static Transform Group(Transform parent, string name) => CemeteryMapAuthoring.Group(parent, name);
    }
}
