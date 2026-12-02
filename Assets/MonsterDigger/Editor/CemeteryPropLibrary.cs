using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal sealed class CemeteryPropLibrary
    {
        private const string Folder = "Assets/MonsterDigger/Art/Cemetery/Props";
        private static readonly string[] Names =
        {
            "rounded-tombstone", "broken-tombstone", "rock-small", "rock-medium", "rock-large",
            "dead-tree-01", "dead-tree-02", "stone-wall", "stone-post", "iron-fence-panel",
            SectorGateAuthoring.Leaf, SectorGateAuthoring.Padlock, "stone-gate-arch", "gothic-lamppost", "hanging-lantern"
        };
        internal const string ClassicTombstone = "classic-tombstone";
        private const string ClassicPath =
            "Assets/MonsterDigger/Art/Cemetery/ClassicTombstone/ClassicTombstone.prefab";
        private readonly Dictionary<string, (GameObject Prefab, Vector3 Size)> props = new();

        internal CemeteryPropLibrary(IEnumerable<string> additions = null)
        {
            foreach (string name in Names.Concat(additions ?? Array.Empty<string>()))
            {
                GameObject prefab = GetOrCreate(name);
                MeshRenderer renderer = prefab.GetComponentsInChildren<MeshRenderer>().Single();
                Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                var color = (Texture2D)renderer.sharedMaterial.GetTexture("_BaseMap");
                int limit = name switch
                {
                    SectorGateAuthoring.Leaf => 1900,
                    SectorGateAuthoring.Padlock => 3500,
                    "cemetery-sarcophagus" => 1600,
                    "hooded-angel-statue" => 2200,
                    "giant-grave-worm" => 5000,
                    _ => 1200
                };
                if (!mesh.isReadable || mesh.subMeshCount != 1 || mesh.GetIndexCount(0) / 3 > limit ||
                    color == null || color.width != 1024 || color.height != 1024)
                    throw new InvalidOperationException($"Invalid mobile mesh or albedo for {name}.");
                props.Add(name, (prefab, renderer.bounds.size));
            }
            GameObject classic = AssetDatabase.LoadAssetAtPath<GameObject>(ClassicPath);
            props.Add(ClassicTombstone, (classic, classic.GetComponentInChildren<MeshRenderer>().bounds.size));
        }

        internal MeshRenderer RendererFor(string name) => props[name].Prefab.GetComponentInChildren<MeshRenderer>();

        internal GameObject Place(string name, Transform parent, Vector2 center, float yaw, float height)
        {
            float scale = height / props[name].Size.y;
            return Place(name, parent, center, yaw, Vector3.one * scale);
        }

        internal GameObject Fit(string name, Transform parent, Vector2 center, float yaw, Vector3 size) =>
            Place(name, parent, center, yaw, Divide(size, props[name].Size));

        private GameObject Place(string name, Transform parent, Vector2 center, float yaw, Vector3 scale)
        {
            var prop = (GameObject)PrefabUtility.InstantiatePrefab(props[name].Prefab, parent);
            prop.transform.localScale = scale;
            if (name is "rounded-tombstone" or "broken-tombstone")
                yaw += 180f;
            prop.transform.SetLocalPositionAndRotation(new Vector3(center.x, 0f, center.y),
                Quaternion.Euler(0f, yaw, 0f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(prop.transform);
            return prop;
        }

        private static Vector3 Divide(Vector3 a, Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);

        private static GameObject GetOrCreate(string name)
        {
            string folder = $"{Folder}/{name}";
            string prefabPath = $"{folder}/{name}.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (existing != null)
                return existing;

            string modelPath = $"{folder}/{name}.fbx";
            string texturePath = $"{folder}/BaseColor.png";
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            var textureImporter = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null || textureImporter == null)
                throw new InvalidOperationException($"Mobile FBX and BaseColor.png are required for {name}.");
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();

            textureImporter.maxTextureSize = 1024;
            textureImporter.sRGBTexture = true;
            textureImporter.mipmapEnabled = true;
            textureImporter.SaveAndReimport();

            string materialPath = $"{folder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                string shader = name == "cemetery-ghost" ? "Monster Digger/Ghost Veil" : "Universal Render Pipeline/Lit";
                material = new Material(Shader.Find(shader)) { name = name };
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
                if (material.HasProperty("_Smoothness"))
                    material.SetFloat("_Smoothness", .12f);
                var glow = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/Glow.png");
                if (glow != null)
                {
                    CemeteryNightLightingAuthoring.ConfigureMaskedEmission(material, glow, name == "jack-o-lantern"
                        ? new Color(1.75f, .90f, .24f) : new Color(2.15f, 1.49f, .56f));
                }
                AssetDatabase.CreateAsset(material, materialPath);
            }

            var root = new GameObject(ObjectNames.NicifyVariableName(name.Replace('-', ' ')));
            try
            {
                var imported = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(imported, root.transform);
                var renderer = model.GetComponentsInChildren<MeshRenderer>().Single();
                renderer.sharedMaterial = material;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                Bounds bounds = renderer.bounds;
                model.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
                if (name is "rounded-tombstone" or "broken-tombstone")
                {
                    var collider = root.AddComponent<BoxCollider>();
                    collider.center = new Vector3(0f, bounds.size.y * .45f, 0f);
                    collider.size = Vector3.Scale(bounds.size, new Vector3(.75f, .9f, .76f));
                }

                Outline outline = root.AddComponent<Outline>();
                outline.OutlineMode = Outline.Mode.OutlineVisible;
                outline.OutlineWidth = 1.5f;
                outline.OutlineColor = new Color32(26, 16, 29, 255);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (prefab == null)
                    throw new InvalidOperationException($"Could not save {prefabPath}.");
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
