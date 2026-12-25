using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Editor
{
    public static class CemeteryGroundAuthoring
    {
        public const string ScenePath = "Assets/MonsterDigger/Scenes/Main.unity";
        internal static readonly Color SkyColor = new(.49f, .62f, .795f);
        private const string SourceFolder = "art-source/environments/cemetery/2d";
        private const string GroundFolder = "Assets/MonsterDigger/Art/Cemetery/Ground";
        private const string GroundDataPath = GroundFolder + "/CemeteryGround.asset";
        private static readonly Vector3 GroundOrigin = new Vector3(-23f, 0f, -20f);
        private static readonly Vector3 GroundSize = new Vector3(46f, 1f, 48f);

        [MenuItem("Tools/Monster Digger/Create main ground scene")]
        public static void CreateMainScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
                return;

            TerrainData data = LoadOrCreateGroundData();
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var ground = new GameObject("Cemetery Ground");
                ground.transform.position = GroundOrigin;
                ground.isStatic = true;
                Terrain terrain = ground.AddComponent<Terrain>();
                terrain.terrainData = data;
                terrain.drawInstanced = true;
                terrain.shadowCastingMode = ShadowCastingMode.Off;

                CreateView();
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException($"Could not save {ScenePath}.");
            }
            finally
            {
                if (previous.IsValid())
                    SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
            Debug.Log($"[Monster Digger] Ground scene saved at {ScenePath}.");
        }

        private static TerrainData LoadOrCreateGroundData()
        {
            TerrainData existing = AssetDatabase.LoadAssetAtPath<TerrainData>(GroundDataPath);
            if (existing != null)
                return existing;

            if (!AssetDatabase.IsValidFolder(GroundFolder))
            {
                Directory.CreateDirectory(GroundFolder);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            var data = new TerrainData
            {
                heightmapResolution = 33,
                alphamapResolution = 512,
                baseMapResolution = 512,
                size = GroundSize,
                terrainLayers = new[]
                {
                    LoadOrCreateLayer("Grass", "grass", 5.1f, new Vector2(.3f, 1.4f)),
                    LoadOrCreateLayer("Dirt", "dirt", 5.7f, new Vector2(1.5f, .4f)),
                    LoadOrCreateLayer("Dirt and Grass", "dirt-and-grass", 4.9f, new Vector2(2.1f, .9f)),
                    LoadOrCreateLayer("Mossy Stone", "stone-and-grass", 3.4f, new Vector2(.7f, 1.2f)),
                    LoadOrCreateLayer("Dark Dirt", "dark-dirt", 4.4f, new Vector2(.4f, 1.7f))
                }
            };
            AssetDatabase.CreateAsset(data, GroundDataPath);
            try
            {
                PaintGround(data);
                AssetDatabase.SaveAssets();
            }
            catch
            {
                AssetDatabase.DeleteAsset(GroundDataPath);
                throw;
            }
            return data;
        }

        private static TerrainLayer LoadOrCreateLayer(string name, string source, float tileSize, Vector2 offset)
        {
            string layerPath = $"{GroundFolder}/{name}.terrainlayer";
            TerrainLayer existing = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (existing != null)
                return existing;

            string texturePath = $"{GroundFolder}/{source}.png";
            if (!File.Exists(texturePath))
                File.Copy($"{SourceFolder}/{source}.png", texturePath);
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.maxTextureSize = 1024;
            importer.npotScale = TextureImporterNPOTScale.ToNearest;
            importer.wrapMode = TextureWrapMode.Mirror;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();

            var layer = new TerrainLayer
            {
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath),
                tileSize = Vector2.one * tileSize,
                tileOffset = offset,
                smoothness = 0f
            };
            if (name == "Grass")
                layer.diffuseRemapMax = new Vector4(1.26f, 1.23f, 1.32f, 1f);
            AssetDatabase.CreateAsset(layer, layerPath);
            return layer;
        }

        private static void PaintGround(TerrainData data)
        {
            int resolution = data.alphamapResolution;
            var weights = new float[resolution, resolution, data.alphamapLayers];
            for (int row = 0; row < resolution; row++)
            {
                float z = GroundOrigin.z + GroundSize.z * row / (resolution - 1);
                float pathCenter = 1.35f * Mathf.Sin(z * .21f) + .32f * Mathf.Sin(z * .62f);
                float clearing = (z - .8f) / 4.4f;
                float pathWidth = 1.05f + 1.8f * Mathf.Exp(-clearing * clearing);
                for (int column = 0; column < resolution; column++)
                {
                    float x = GroundOrigin.x + GroundSize.x * column / (resolution - 1);
                    float edge = Noise(x, z, .53f) * 1.3f + Noise(x, z, 2.1f) * .48f;
                    float overgrowth = Mathf.Max(
                        Patch(x, z, 1.55f, -2.55f, 1.15f, 1.1f, edge),
                        Patch(x, z, -1.1f, 2.85f, 1.15f, 1f, edge));
                    float path = pathWidth - Mathf.Abs(x - pathCenter) + edge - 1.35f * overgrowth;
                    float dirt = Feather(-.18f, .43f, path);
                    float grass = 1f - Feather(-1.08f, -.38f, path);

                    // The two runs of old paving leave the center as an open dirt clearing.
                    float paving = Mathf.Max(
                        PavingRun(x, z, pathCenter - .28f, -9.2f, -1.5f, 1.03f, edge),
                        PavingRun(x, z, pathCenter + .18f, 5.8f, 8.7f, .86f, edge));
                    float dampSoil = Mathf.Max(
                        Patch(x, z, -2.55f, 1.6f, .96f, 1.65f, edge),
                        Patch(x, z, 1.9f, -3.3f, .77f, 1.17f, edge),
                        Patch(x, z, -2.2f, -4.5f, .86f, .94f, edge)) * .69f;

                    float surround = (1f - paving) * (1f - dampSoil);
                    weights[row, column, 0] = grass * surround;
                    weights[row, column, 1] = dirt * surround;
                    weights[row, column, 2] = (1f - grass - dirt) * surround;
                    weights[row, column, 3] = paving;
                    weights[row, column, 4] = (1f - paving) * dampSoil;
                }
            }
            data.SetAlphamaps(0, 0, weights);
            // Unity stores the control textures as sub-assets of the TerrainData.
            EditorUtility.SetDirty(data);
            foreach (Texture2D control in data.alphamapTextures)
                EditorUtility.SetDirty(control);
        }

        private static float PavingRun(float x, float z, float center, float start, float end, float width, float edge)
        {
            float side = width - Mathf.Abs(x - center) + edge * .56f;
            float ends = Mathf.Min(z - start, end - z) + edge * .9f;
            return Feather(-.08f, .24f, side) * Feather(-.25f, .62f, ends);
        }

        private static float Patch(float x, float z, float centerX, float centerZ, float width, float length, float edge)
        {
            var offset = new Vector2((x - centerX) / width, (z - centerZ) / length);
            return 1f - Feather(.45f, 1.02f, offset.sqrMagnitude + edge * .52f);
        }

        private static float Noise(float x, float z, float scale) =>
            Mathf.PerlinNoise(x * scale + 47.3f, z * scale + 31.8f) - .5f;

        private static float Feather(float start, float end, float value) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));

        private static void CreateView()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.44f, .45f, .52f);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, .95f, .88f);
            light.intensity = 1f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(52f, -32f, 0f);

            Camera camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = SkyColor;
            camera.fieldOfView = 36f;
            camera.nearClipPlane = .15f;
            camera.farClipPlane = 65f;
            camera.transform.rotation = Quaternion.Euler(48f, 0f, 0f);
            camera.transform.position = new Vector3(0f, 10.825643f, -8.766433f);
        }
    }
}
