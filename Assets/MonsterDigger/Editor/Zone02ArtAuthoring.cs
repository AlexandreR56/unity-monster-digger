using System;
using System.Linq;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class Zone02ArtAuthoring
    {
        private const string MainPath = "Assets/MonsterDigger/Scenes/Main.unity";
        private const string ZonePath = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string Art = "Assets/MonsterDigger/Art/Cemetery/Zone02/";
        private const string Creatures = "Assets/MonsterDigger/Art/Creatures/";

        [MenuItem("Tools/Monster Digger/Install Zone 02 art")]
        public static void Install()
        {
            if (Application.isBatchMode && SceneManager.GetActiveScene().path != MainPath)
                EditorSceneManager.OpenScene(MainPath);
            Scene main = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || main.path != MainPath || main.isDirty || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Open saved Main on its own in Edit Mode.");

            AssetDatabase.Refresh();
            var bridgeModel = PrepareModel("GothicFootbridge");
            var mausoleum = PrepareModel("RuinedMausoleum");
            var sword = PrepareModel("SkeletonSword");
            var pistol = PrepareModel("SkeletonPistol");
            var dagger = PrepareModel("SkeletonDagger");

            Scene zone = EditorSceneManager.OpenScene(ZonePath, OpenSceneMode.Additive);
            try
            {
                Transform terrain = zone.GetRootGameObjects().Single(root => root.GetComponent<MeshCollider>() != null).transform;
                Transform standIn = terrain.Find("Mausoleum placeholder");
                if (standIn != null)
                {
                    var building = Place(mausoleum, standIn.parent, "Ruined mausoleum");
                    SetBounds(building, new Vector3(6.7f, 4.8f, 4.6f), new Vector3(-4.5f, 0f, 65.2f));
                    standIn.gameObject.SetActive(false);
                    Transform interactions = terrain.Find("Zone 02 interaction props");
                    interactions.Find("Mausoleum approach").position = new Vector3(-4.15f, 0f, 56.8f);
                    interactions.Find("Mausoleum camera focus").position = new Vector3(-3.8f, 0f, 63.4f);
                    InstallMausoleumMagic(interactions);
                    InstallSwampApproach(interactions, bridgeModel);
                }

                var bridge = main.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == "Zone 01 to 02 - Bridge");
                InstallBridge(bridge, bridgeModel);
                InstallVoid(bridge.parent, Camera.main);
                Attach("VioletSkeletonWarrior_RightArm", sword, .76f, new Vector3(0f, -.035f, .025f), new Vector3(0f, 0f, 90f));
                Attach("SkeletonPirate_RightArm", pistol, .47f, new Vector3(0f, -.04f, .02f), new Vector3(0f, 0f, 0f));
                Attach("SkeletonPirate_LeftArm", dagger, .43f, new Vector3(0f, -.031f, .025f), new Vector3(0f, 0f, -90f));
                EditorSceneManager.SaveScene(zone);
                EditorSceneManager.SaveScene(main);
                AssetDatabase.SaveAssets();
                Debug.Log("[Monster Digger] Zone 02 art installed in Main and the additive cemetery.");
            }
            finally
            {
                SceneManager.SetActiveScene(main);
                if (!zone.isDirty) EditorSceneManager.CloseScene(zone, true);
            }
        }

        [MenuItem("Tools/Monster Digger/Match footbridge proportions")]
        public static void MatchFootbridgeProportions()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Set bridge proportions in Edit Mode.");

            Scene main = SceneManager.GetSceneByPath(MainPath);
            if (!main.isLoaded)
                throw new InvalidOperationException("Open Main in Edit Mode.");
            Scene zone = SceneManager.GetSceneByPath(ZonePath);
            if (main.isDirty || (zone.isLoaded && zone.isDirty))
                throw new InvalidOperationException("Save scene edits before adjusting the bridges.");

            bool openForEdit = !zone.isLoaded;
            if (openForEdit) zone = EditorSceneManager.OpenScene(ZonePath, OpenSceneMode.Additive);
            try
            {
                Transform FindBridge(Scene scene, string name) => scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .SingleOrDefault(item => item.name == name);

                Transform crossing = FindBridge(main, "Gothic footbridge art");
                Transform swamp = FindBridge(zone, "Swamp footbridge stub");
                MatchExistingBridge(crossing);
                if (swamp != null) MatchExistingBridge(swamp);
                if (!EditorSceneManager.SaveScene(main) || !EditorSceneManager.SaveScene(zone))
                    throw new InvalidOperationException("Could not save both bridge instances.");
            }
            finally
            {
                if (openForEdit && !zone.isDirty) EditorSceneManager.CloseScene(zone, true);
            }
        }

        private static void MatchExistingBridge(Transform bridge)
        {
            MeshRenderer deck = FootbridgeDeck(bridge);
            Bounds before = deck.bounds;
            float scale = bridge.localScale.z;
            SetFootbridgeScale(bridge, deck, scale, before.center.x, before.center.z);
            Bounds after = deck.bounds;
            Debug.Log($"[Footbridge] {bridge.name} at uniform {scale:0.#####}. " +
                $"Deck width {before.size.x:0.00} → {after.size.x:0.00}, " +
                $"length {before.size.z:0.00} → {after.size.z:0.00}.", bridge);
        }

        private static MeshRenderer FootbridgeDeck(Transform bridge) =>
            bridge.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name.Contains("Deck"));

        private static void SetFootbridgeScale(Transform bridge, MeshRenderer deck, float scale, float centerX, float centerZ)
        {
            bridge.localScale = Vector3.one * scale;
            Vector3 center = deck.bounds.center;
            bridge.position += new Vector3(centerX - center.x, 0f, centerZ - center.z);
        }

        private static void InstallBridge(Transform parent, GameObject model)
        {
            var bridge = Place(model, parent, "Gothic footbridge art");
            bridge.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            MeshRenderer deck = FootbridgeDeck(bridge.transform);
            // The deck is modeled around Y = 0. Keep that datum near the separate walkable plane.
            bridge.transform.position += Vector3.down * .04f;
            SetFootbridgeScale(bridge.transform, deck, 6.65f / deck.bounds.size.z, 0f, 19.95f);
            foreach (Transform item in parent)
            {
                if (item.name is "Deck board" or "Bridge post")
                    item.GetComponent<MeshRenderer>().enabled = false;
                else if (item.name == "Bridge railing")
                    foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>()) renderer.enabled = false;
            }
        }

        private static void InstallVoid(Transform parent, Camera view)
        {
            Transform previous = parent.Find("Cemetery void");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            Transform root = CemeteryMapAuthoring.Group(parent, "Cemetery void");
            root.position = new Vector3(0f, 0f, 25f);
            Material bottom = AssetDatabase.LoadAssetAtPath<Material>(Art + "Void Blue.mat");
            if (bottom == null)
            {
                bottom = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = CemeteryGroundAuthoring.SkyColor };
                AssetDatabase.CreateAsset(bottom, Art + "Void Blue.mat");
            }
            var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plane.name = "Night sky floor";
            plane.transform.SetParent(root, false);
            plane.transform.SetLocalPositionAndRotation(new Vector3(0f, -21f, 0f), Quaternion.Euler(90f, 0f, 0f));
            plane.transform.localScale = new Vector3(360f, 360f, 1f);
            Object.DestroyImmediate(plane.GetComponent<Collider>());
            plane.GetComponent<MeshRenderer>().sharedMaterial = bottom;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/MonsterDigger/Art/UI/WorldMap/effects/purple_fog.png");
            var clouds = CemeteryMapAuthoring.Group(root, "Clouds");
            var mist = CemeteryMapAuthoring.Group(root, "Cliff mist");
            Cloud(clouds, sprite, new Vector3(-23f, -15f, -15f), 55f, .43f, 27f);
            Cloud(clouds, sprite, new Vector3(17f, -15f, 11f), 59f, .42f, -31f);
            Cloud(clouds, sprite, new Vector3(-29f, -15f, 34f), 51f, .36f, 56f);
            Cloud(mist, sprite, new Vector3(-9f, -4.5f, -7f), 21f, .28f, 39f);
            Cloud(mist, sprite, new Vector3(14f, -4.5f, -5f), 27f, .33f, -47f);
            Cloud(mist, sprite, new Vector3(33f, -4.5f, 27f), 31f, .25f, 75f);
            using var data = new SerializedObject(root.gameObject.AddComponent<CemeteryVoidParallax>());
            data.FindProperty("view").objectReferenceValue = view.transform;
            data.FindProperty("clouds").objectReferenceValue = clouds;
            data.FindProperty("mist").objectReferenceValue = mist;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void InstallMausoleumMagic(Transform parent)
        {
            Transform previous = parent.Find("Mausoleum magic");
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            Transform magic = CemeteryMapAuthoring.Group(parent, "Mausoleum magic");
            magic.SetPositionAndRotation(new Vector3(-4.6f, 1.94f, 65f), Quaternion.identity);
            var glow = magic.gameObject.AddComponent<SpriteRenderer>();
            glow.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/MonsterDigger/Art/UI/WorldMap/effects/purple_fog.png");
            glow.color = new Color(.93f, .52f, 1f, .92f);
            if (glow.sprite != null)
                magic.localScale = new Vector3(1.95f / glow.sprite.bounds.size.x, 3.75f / glow.sprite.bounds.size.y, 1f);
        }

        private static void InstallSwampApproach(Transform parent, GameObject model)
        {
            var bridge = Place(model, parent, "Swamp footbridge stub");
            MeshRenderer deck = FootbridgeDeck(bridge.transform);
            foreach (var renderer in bridge.GetComponentsInChildren<MeshRenderer>())
                renderer.enabled = renderer == deck;
            bridge.transform.position += Vector3.down * .04f;
            SetFootbridgeScale(bridge.transform, deck, 3f / deck.bounds.size.z, 1f, 74f);
        }

        internal static void Cloud(Transform layer, Sprite sprite, Vector3 position, float width, float opacity, float angle)
        {
            if (sprite == null) return;
            Transform cloud = CemeteryMapAuthoring.Group(layer, "Violet cloud");
            cloud.SetLocalPositionAndRotation(position, Quaternion.Euler(90f, angle, 0f));
            float scale = width / sprite.bounds.size.x;
            cloud.localScale = new Vector3(scale, scale * .76f, 1f);
            var renderer = cloud.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(.86f, .77f, 1f, opacity);
        }

        private static void SetBounds(GameObject model, Vector3 size, Vector3 groundCenter)
        {
            Bounds bounds = BoundsOf(model);
            model.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            bounds = BoundsOf(model);
            model.transform.position += groundCenter - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        private static Bounds BoundsOf(GameObject model)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        private static GameObject Place(GameObject model, Transform parent, string name)
        {
            Transform previous = parent.Find(name);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var view = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            view.name = name;
            return view;
        }

        private static void Attach(string id, GameObject prop, float length, Vector3 offset, Vector3 rotation)
        {
            var part = AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(Creatures + id + ".asset");
            using var data = new SerializedObject(part);
            data.FindProperty("rigidAccessory").objectReferenceValue = prop;
            data.FindProperty("accessoryOffset").vector3Value = offset;
            data.FindProperty("accessoryAngles").vector3Value = rotation;
            data.FindProperty("accessoryScale").floatValue = length;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static GameObject PrepareModel(string name, Color? untexturedColor = null)
        {
            string modelPath = Art + name + ".fbx";
            string texturePath = Art + name + ".png";
            var texture = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if ((texture == null && !untexturedColor.HasValue) ||
                AssetImporter.GetAtPath(modelPath) is not ModelImporter importer)
                throw new InvalidOperationException("Missing Zone 02 art source: " + name);
            if (texture != null && texture.maxTextureSize != 1024)
            {
                texture.maxTextureSize = 1024;
                texture.SaveAndReimport();
            }
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.isReadable == false)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            Material material = AssetDatabase.LoadAssetAtPath<Material>(Art + name + ".mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetFloat("_Smoothness", .14f);
                AssetDatabase.CreateAsset(material, Art + name + ".mat");
            }
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            material.color = texture == null ? untexturedColor.Value :
                name == "GothicFootbridge" ? new Color(1.16f, 1.18f, 1.15f) : Color.white;
            EditorUtility.SetDirty(material);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var view = new GameObject(name);
            try
            {
                var baked = (GameObject)PrefabUtility.InstantiatePrefab(model, view.transform);
                foreach (var renderer in baked.GetComponentsInChildren<MeshRenderer>())
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => material).ToArray();
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                var outline = view.AddComponent<Outline>();
                outline.OutlineWidth = 1.5f;
                outline.OutlineMode = Outline.Mode.OutlineVisible;
                outline.OutlineColor = new Color(.075f, .04f, .105f);
                return PrefabUtility.SaveAsPrefabAsset(view, Art + name + ".prefab");
            }
            finally
            {
                Object.DestroyImmediate(view);
            }
        }
    }
}
