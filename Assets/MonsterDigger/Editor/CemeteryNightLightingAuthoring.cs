using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Brototo.Lighting;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using LightingSettings = Brototo.Lighting.LightingSettings;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    public static class CemeteryNightLightingAuthoring
    {
        private const string Art = "Assets/MonsterDigger/Art/Lighting";
        private const string Radial = "Assets/Brototo/Lighting/Art/RadialFalloff.png";
        private const string RootName = "Cemetery Lighting";
        private const float TileSize = 18f;
        internal static readonly Color Warm = new(1f, .64f, .30f);
        private static readonly Color Violet = new(.72f, .34f, 1f);
        private static readonly Color Gold = new(1f, .81f, .36f);

        [MenuItem("Tools/Monster Digger/Apply cemetery lighting refinement")]
        private static void RefineLighting()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Main in Edit Mode.");

            var roots = scene.GetRootGameObjects();
            var player = roots.Single(node => node.name == "Gravedigger").transform;
            var root = roots.Single(node => node.name == RootName).transform;
            var map = roots.Single(node => node.name == "Cemetery Layout").transform;
            // The shared profile is the source of truth, including artist adjustments.
            root.GetComponent<AmbientLightingController>().Apply();

            var fixture = player.Find("Character key");
            if (fixture == null)
                fixture = Group(player, "Character key");
            fixture.localPosition = new Vector3(.18f, 1.94f, -.32f);
            var key = fixture.GetComponent<Light>();
            if (key == null)
                key = Undo.AddComponent<Light>(fixture.gameObject);
            key.type = LightType.Point;
            key.color = new Color(1f, .81f, .63f);
            key.intensity = 1.05f;
            key.range = 2.9f;
            key.shadows = LightShadows.None;
            key.renderMode = LightRenderMode.Auto;

            RefreshWorldLighting(map, root, player);
            const string creatures = "Assets/MonsterDigger/Art/Creatures";
            foreach (string family in new[] { "Skeleton", "Frankenstein", "Mummy", "Golem", "Demon", "Werewolf" })
            {
                var surface = AssetDatabase.LoadAssetAtPath<Material>($"{creatures}/{family}.mat");
                if (surface != null)
                    ConfigureMaskedEmission(surface, surface.GetTexture("_BaseMap"), new Color(.007f, .006f, .005f));
            }
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("Tools/Monster Digger/Install cemetery daylight")]
        private static void Install()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            GameObject[] roots = scene.GetRootGameObjects();
            if (roots.Any(node => node.name == RootName))
                return;

            var map = roots.Single(node => node.name == "Cemetery Layout").transform;
            var player = roots.Single(node => node.name == "Gravedigger").transform;
            var effects = roots.Select(node => node.GetComponent<ExplorationEffects>()).Single(component => component != null);
            var primary = roots.Select(node => node.GetComponent<Light>()).Single(light => light != null);
            var settings = PrepareSettings();

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Install cemetery lighting");
            var ambient = root.AddComponent<AmbientLightingController>();
            ambient.Configure(settings, primary);
            Undo.RecordObject(primary, "Set daylight");
            ambient.Apply();

            foreach (Light lantern in map.GetComponentsInChildren<Light>(true))
            {
                if (lantern.type != LightType.Point || lantern.name != "Lantern Light")
                    continue;
                Undo.RecordObject(lantern, "Replace lantern point light with a soft halo");
                lantern.enabled = false;
            }

            var tiles = new Dictionary<Vector2Int, HaloMeshBuilder>();
            foreach (var (model, texture) in new[] { ("gothic-lamppost", "Lamppost"), ("hanging-lantern", "HangingLantern") })
                DressLanterns(map, model, texture, tiles);
            DressLandmarks(map, tiles);

            foreach (var (cell, builder) in tiles.OrderBy(tile => tile.Key.x).ThenBy(tile => tile.Key.y))
            {
                string name = $"Halo tile {cell.x} {cell.y}";
                Transform tile = Group(root.transform, name);
                tile.localPosition = TileOrigin(cell);
                tile.gameObject.AddComponent<MeshFilter>().sharedMesh = SaveMesh(builder.Build(name), $"{Art}/Tiles/{name}.asset");
                var renderer = tile.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = settings.haloMaterial;
                FakeLightSource.PrepareRenderer(renderer);
            }

            var walkingHalo = NewLight(player, "Warm footsteps", new Vector3(0f, .036f, 0f), settings, Warm, 1.12f, .065f);
            var playerLighting = Undo.AddComponent<PlayerLightController>(player.gameObject);
            ConfigureFootsteps(playerLighting);
            playerLighting.Configure(settings, walkingHalo);
            DressPlayerSurface(player);
            Undo.RegisterCreatedObjectUndo(walkingHalo.gameObject, "Put lantern glow on the player");

            var radar = NewLight(root.transform, "Detector pulse", Vector3.zero, settings, Color.green, .08f, 0f);
            var detectorLighting = root.AddComponent<DetectorLightController>();
            detectorLighting.Configure(radar);
            radar.gameObject.SetActive(false);
            SetReference(effects, "detectorLight", detectorLighting);

            foreach (var site in effects.GetComponentsInChildren<ExcavationSite>(true))
            {
                var halo = NewLight(site.transform, "Discovery glow", Vector3.up * .055f, settings, Gold, 1.0f, .27f);
                halo.gameObject.SetActive(false);
                Undo.RegisterCreatedObjectUndo(halo.gameObject, "Add discovery light");
                SetReference(site, "findGlow", halo.gameObject);
            }

            int gates = 0;
            foreach (string group in new[] { CemeteryMapAuthoring.Sector2Gates, CemeteryMapAuthoring.Sector3Gates })
            foreach (Transform gate in map.Find(group))
            {
                Transform visual = gate.Find("Locked Gate");
                Transform padlock = visual.Find("Padlock");
                float side = Mathf.Sign(padlock.localPosition.z);
                var ground = NewLight(visual, "Gate threshold glow", new Vector3(0f, .038f, side * .83f),
                    settings, Color.red, 1.55f, .16f);
                var emblem = NewLight(visual, "Gate padlock glow", padlock.localPosition + new Vector3(0f, .29f, side * .11f),
                    settings, Color.red, .41f, .13f, true);
                var gateLighting = Undo.AddComponent<PointOfInterestLightController>(visual.gameObject);
                gateLighting.Configure(ground, emblem);
                Undo.RegisterCreatedObjectUndo(ground.gameObject, "Add gate threshold light");
                Undo.RegisterCreatedObjectUndo(emblem.gameObject, "Add gate emblem light");
                gates++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save cemetery lighting.");
            Selection.activeGameObject = root;
            Debug.Log($"Daylight installed with {tiles.Count} static halo tiles, {gates} gated light accents, and no extra real-time light in Medium.");
        }

        private static void DressPlayerSurface(Transform player)
        {
            const string sourcePath = "Assets/MonsterDigger/Art/Gravedigger/Gravedigger.mat";
            var source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
            string variantPath = $"{Art}/GravediggerNight.mat";
            var variant = AssetDatabase.LoadAssetAtPath<Material>(variantPath);
            if (variant == null)
            {
                variant = new Material(source);
                ConfigureMaskedEmission(variant, source.GetTexture("_BaseMap"), new Color(.16f, .135f, .15f));
                AssetDatabase.CreateAsset(variant, variantPath);
            }

            foreach (var renderer in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                if (Array.IndexOf(materials, source) < 0)
                    continue;
                Undo.RecordObject(renderer, "Add gentle fill to the gravedigger");
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == source)
                        materials[i] = variant;
                }
                renderer.sharedMaterials = materials;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        private static void ConfigureFootsteps(PlayerLightController controller)
        {
            using var ground = new SerializedObject(controller);
            ground.FindProperty("radius").floatValue = 1.12f;
            ground.FindProperty("intensity").floatValue = .065f;
            ground.FindProperty("color").colorValue = new Color(1f, .66f, .31f);
            ground.ApplyModifiedProperties();
        }

        private static LightingSettings PrepareSettings()
        {
            string path = $"{Art}/CemeteryNight.asset";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LightingSettings>();
                settings.ambient = new Color(.68f, .735f, .825f);
                settings.directionColor = new Color(1f, .95f, .865f);
                settings.directionIntensity = 1.18f;
                settings.shadowStrength = .48f;
                AssetDatabase.CreateAsset(settings, path);
            }

            Texture2D radial = ImportLinearTexture(Radial, 128);
            var shader = Shader.Find("Brototo/Lighting/Soft Halo");
            if (shader == null || !shader.isSupported)
                throw new InvalidOperationException("The soft halo shader is unavailable.");
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{Art}/SoftHalo.mat");
            if (material == null)
            {
                material = new Material(shader) { name = "Soft Halo" };
                material.SetVector("_HaloTint", new Vector4(1f, 1f, 1f, .48f));
                AssetDatabase.CreateAsset(material, $"{Art}/SoftHalo.mat");
            }
            material.SetTexture("_Radial", radial);
            settings.haloMaterial = material;
            settings.groundHalo = UnitHalo("GroundHalo", false);
            settings.billboardHalo = UnitHalo("BillboardHalo", true);
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(settings);
            Directory.CreateDirectory($"{Art}/Tiles");
            AssetDatabase.Refresh();
            return settings;
        }

        private static Mesh UnitHalo(string name, bool billboard)
        {
            var builder = new HaloMeshBuilder();
            builder.Add(Vector3.zero, 1f, Color.white, 1f, billboard);
            return SaveMesh(builder.Build(name), $"{Art}/{name}.asset");
        }

        private static Mesh SaveMesh(Mesh draft, string path)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(draft, path);
                return draft;
            }
            EditorUtility.CopySerialized(draft, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(draft);
            return existing;
        }

        private static Texture2D ImportLinearTexture(string path, int size)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = size;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal static void RefreshWorldLighting(Transform map, Transform root, Transform player)
        {
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>($"{Art}/CemeteryNight.asset");
            var tiles = new Dictionary<Vector2Int, HaloMeshBuilder>();
            DressLanterns(map, "gothic-lamppost", "Lamppost", tiles);
            DressLanterns(map, "hanging-lantern", "HangingLantern", tiles);
            DressLandmarks(map, tiles);
            foreach (string fixture in new[] { "candle-single", "candle-group", "jack-o-lantern" })
            {
                string path = $"Assets/MonsterDigger/Art/Cemetery/Props/{fixture}";
                var material = AssetDatabase.LoadAssetAtPath<Material>($"{path}/{fixture}.mat");
                var mask = material != null ? material.GetTexture("_EmissionMap") : null;
                if (mask != null)
                    ConfigureMaskedEmission(material, mask, fixture == "jack-o-lantern"
                        ? new Color(1.75f, .90f, .24f) : new Color(2.15f, 1.49f, .56f));
            }
            foreach (Transform prop in map.GetComponentsInChildren<Transform>(true))
            {
                if (prop.name is not ("candle-single" or "candle-group" or "jack-o-lantern"))
                    continue;
                var bounds = prop.GetComponentInChildren<MeshRenderer>().bounds;
                Vector3 flame = bounds.center;
                if (prop.name != "jack-o-lantern")
                    flame.y = bounds.max.y - .06f;
                Add(tiles, Ground(flame), .70f, Warm, .16f, flicker: .08f, phase: flame.x);
                Add(tiles, flame, .14f, new Color(1f, .76f, .29f), .37f,
                    billboard: true, flicker: .16f, phase: flame.z);
            }

            foreach (Transform former in root.Cast<Transform>().Where(child => child.name.StartsWith("Halo tile ", StringComparison.Ordinal)).ToArray())
                Undo.DestroyObjectImmediate(former.gameObject);
            foreach (var (cell, builder) in tiles.OrderBy(item => item.Key.x).ThenBy(item => item.Key.y))
            {
                string name = $"Halo tile {cell.x} {cell.y}";
                Transform tile = Group(root, name);
                tile.localPosition = TileOrigin(cell);
                tile.gameObject.AddComponent<MeshFilter>().sharedMesh = SaveMesh(builder.Build(name), $"{Art}/Tiles/{name}.asset");
                var renderer = tile.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = settings.haloMaterial;
                FakeLightSource.PrepareRenderer(renderer);
            }

            ConfigureFootsteps(player.GetComponent<PlayerLightController>());
            var fill = AssetDatabase.LoadAssetAtPath<Material>($"{Art}/GravediggerNight.mat");
            if (fill != null)
            {
                ConfigureMaskedEmission(fill, fill.GetTexture("_BaseMap"), new Color(.16f, .135f, .15f));
            }
        }

        internal static void ConfigureMaskedEmission(Material material, Texture mask, Color color)
        {
            material.SetTexture("_EmissionMap", mask);
            material.SetColor("_EmissionColor", color);
            // URP's material validator rebuilds _EMISSION from GI flags. A keyword alone
            // disappears during asset validation when the material is marked EmissiveIsBlack.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            material.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(material);
        }

        private static void DressLanterns(Transform map, string model, string variant, Dictionary<Vector2Int, HaloMeshBuilder> tiles)
        {
            string maskPath = $"{Art}/{variant}Emission.png";
            Texture2D mask = ImportLinearTexture(maskPath, 256);
            var sample = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                ImageConversion.LoadImage(sample, File.ReadAllBytes(maskPath));
                string sourcePath = $"Assets/MonsterDigger/Art/Cemetery/Props/{model}/{model}.mat";
                string variantPath = $"{Art}/{variant}Lit.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(variantPath);
                if (material == null)
                {
                    material = new Material(AssetDatabase.LoadAssetAtPath<Material>(sourcePath)) { name = variant + " Lit" };
                    AssetDatabase.CreateAsset(material, variantPath);
                }
                ConfigureMaskedEmission(material, mask, new Color(2.05f, 1.34f, .47f));

                foreach (Transform prop in map.GetComponentsInChildren<Transform>(true).Where(t => t.name == model))
                {
                    var renderer = prop.GetComponentInChildren<MeshRenderer>();
                    Vector3 center = GlassCenter(renderer, sample);
                    Undo.RecordObject(renderer, "Make the lantern glass emissive");
                    renderer.sharedMaterial = material;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                    float phase = (prop.position.x + prop.position.z * 2.1f) % 7f;
                    Add(tiles, Ground(center), 1.51f, Warm, .22f, flicker: .07f, phase: phase);
                    Add(tiles, center, .23f, Warm, .46f, billboard: true, flicker: .09f, phase: phase);
                    Add(tiles, center, .10f, new Color(1f, .90f, .49f), .47f,
                        billboard: true, flicker: .09f, phase: phase);
                }
            }
            finally { Object.DestroyImmediate(sample); }
        }

        private static Vector3 GlassCenter(MeshRenderer renderer, Texture2D mask)
        {
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vertices = mesh.vertices;
            Vector2[] uv = mesh.uv;
            int[] triangles = mesh.triangles;
            Vector3 sum = Vector3.zero;
            float total = 0f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector2 center = (uv[a] + uv[b] + uv[c]) / 3f;
                float emission = mask.GetPixelBilinear(center.x, center.y).r;
                if (emission < .16f)
                    continue;
                float weight = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).magnitude * emission;
                sum += (vertices[a] + vertices[b] + vertices[c]) / 3f * weight;
                total += weight;
            }
            if (total <= 0f)
                throw new InvalidOperationException($"No lantern glass was found on {renderer.name}.");
            return renderer.transform.TransformPoint(sum / total);
        }

        private static void DressLandmarks(Transform map, Dictionary<Vector2Int, HaloMeshBuilder> tiles)
        {
            Transform terrace = map.Find("Sector 1 - Entrance and Laboratory/Laboratory Terrace");
            Transform lab = terrace.Find("Laboratory");
            Add(tiles, Ground(lab.TransformPoint(new Vector3(0f, 0f, -1.9f)), .093f), 1.90f, Warm, .27f);
            foreach (var coil in lab.Cast<Transform>().Where(child => child.name.StartsWith("Tesla Coil", StringComparison.Ordinal)))
            {
                var renderer = coil.GetComponentInChildren<MeshRenderer>();
                if (renderer == null)
                    continue;
                Bounds body = renderer.bounds;
                Add(tiles, new Vector3(body.center.x, body.max.y - body.extents.y * .32f, body.center.z),
                    .20f, Violet, .23f, billboard: true, flicker: .06f);
            }
            Add(tiles, Ground(lab.Find("Experiment Bed").position, .09f), 1.22f, new Color(.82f, .56f, .40f), .23f);
            Vector3 interiorLantern = terrace.Find("Lantern Light").position;
            Add(tiles, interiorLantern, .39f, Warm, .35f, billboard: true, flicker: .07f);

            Transform arena = map.Find("Sector 1 - Entrance and Laboratory/Arena Site");
            Vector3 entry = arena.position + Vector3.back * .80f;
            Add(tiles, Ground(entry), 2.10f, new Color(1f, .43f, .21f), .24f);
        }

        private static void Add(Dictionary<Vector2Int, HaloMeshBuilder> tiles, Vector3 center, float radius, Color color,
            float intensity, bool billboard = false, float flicker = 0f, float phase = 0f)
        {
            var cell = new Vector2Int(Mathf.FloorToInt(center.x / TileSize), Mathf.FloorToInt(center.z / TileSize));
            if (!tiles.TryGetValue(cell, out HaloMeshBuilder tile))
                tiles.Add(cell, tile = new HaloMeshBuilder());
            tile.Add(center - TileOrigin(cell), radius, color, intensity, billboard, flicker, phase);
        }

        private static Vector3 TileOrigin(Vector2Int cell) => new(cell.x * TileSize, 0f, cell.y * TileSize);
        private static Vector3 Ground(Vector3 position, float height = .033f) => new(position.x, height, position.z);

        private static FakeLightSource NewLight(Transform parent, string name, Vector3 position, LightingSettings settings,
            Color color, float radius, float intensity, bool billboard = false)
        {
            Transform node = Group(parent, name);
            node.localPosition = position;
            var renderer = node.gameObject.AddComponent<FakeLightSource>();
            renderer.Configure(settings, color, radius, intensity, billboard);
            return renderer;
        }

        private static Transform Group(Transform parent, string name)
        {
            var named = new GameObject(name).transform;
            named.SetParent(parent, false);
            return named;
        }

        private static void SetReference(Object target, string field, Object reference)
        {
            Undo.RecordObject(target, "Bind the lighting effect");
            using var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = reference;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
