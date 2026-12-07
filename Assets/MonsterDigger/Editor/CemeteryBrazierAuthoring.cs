using System;
using System.Linq;
using Brototo.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class CemeteryBrazierAuthoring
    {
        private const string Art = "Assets/MonsterDigger/Art/Cemetery/Zone02/";
        private const string ZonePath = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string EffectName = "Violet brazier flame";
        private const string RoyalFlames = "Royal violet flames";

        [MenuItem("Tools/Monster Digger/Install cemetery brazier flames")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Install brazier flames in Edit Mode.");
            Scene zone = SceneManager.GetSceneByPath(ZonePath);
            bool opened = !zone.isLoaded;
            if (opened) zone = EditorSceneManager.OpenScene(ZonePath, OpenSceneMode.Additive);
            try
            {
                if (zone.isDirty) throw new InvalidOperationException("Save Zone 02 before updating its braziers.");
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Cemetery Flame.asset");
                if (existing != null)
                {
                    Mesh draft = BuildFlame();
                    EditorUtility.CopySerialized(draft, existing);
                    Object.DestroyImmediate(draft);
                }
                var terrain = zone.GetRootGameObjects().Single(root => root.GetComponent<MeshCollider>() != null);
                Transform composition = terrain.transform.Find("Zone 02 iteration 02");
                Transform arena = composition.Find("07 - Royal mausoleum");
                foreach (Transform socket in composition.GetComponentsInChildren<Transform>(true).Where(node =>
                             node.name == "Flame socket" && !node.IsChildOf(arena)).ToArray())
                {
                    Transform prop = socket.parent;
                    Object.DestroyImmediate(socket.gameObject);
                    PlaceFlame(prop.parent, prop.position + Vector3.up * .94f, .71f);
                }

                DetachFlamesFromOutlines(composition);
                RefreshRoyal(arena);
                int count = composition.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == EffectName);
                if (count != 5) throw new InvalidOperationException($"Expected five brazier flames, found {count}.");
                if (!EditorSceneManager.SaveScene(zone)) throw new InvalidOperationException("Could not save the brazier effects.");
                AssetDatabase.SaveAssets();
                Debug.Log($"[Cemetery braziers] {count} flame meshes installed, {Effect().GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3} triangles per flame.");
            }
            finally
            {
                if (opened && !zone.isDirty) EditorSceneManager.CloseScene(zone, true);
            }
        }

        internal static int DetachFlamesFromOutlines(Transform composition)
        {
            int moved = 0;
            foreach (MeshRenderer flame in composition.GetComponentsInChildren<MeshRenderer>(true)
                         .Where(renderer => renderer.name == EffectName))
            {
                var outline = flame.GetComponentInParent<Outline>(true);
                if (outline == null) continue;

                // QuickOutline draws the whole quad when the flame is a child of the brazier model.
                flame.transform.SetParent(outline.transform.parent, true);
                PrefabUtility.RecordPrefabInstancePropertyModifications(flame.transform);
                moved++;
            }
            return moved;
        }

        internal static void RefreshRoyal(Transform arena)
        {
            Transform previous = arena.Find(RoyalFlames);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            Transform sockets = CemeteryMapAuthoring.Group(arena, RoyalFlames);
            foreach (float side in new[] { -1f, 1f })
            {
                var socket = new Vector3(side * 2.50f, .87f, 71.85f);
                PlaceFlame(sockets, socket, .93f);
                var lighting = AssetDatabase.LoadAssetAtPath<Brototo.Lighting.LightingSettings>(
                    "Assets/MonsterDigger/Art/Lighting/CemeteryNight.asset");
                Transform halo = CemeteryMapAuthoring.Group(sockets, "Violet brazier glow");
                halo.position = new Vector3(socket.x, .034f, socket.z - .16f);
                halo.gameObject.AddComponent<FakeLightSource>().Configure(lighting, new Color(.65f, .26f, .98f), .85f, .21f);
            }
        }

        internal static void PlaceFlame(Transform parent, Vector3 position, float size)
        {
            var flame = (GameObject)PrefabUtility.InstantiatePrefab(Effect(), parent);
            flame.transform.SetPositionAndRotation(position, Quaternion.identity);
            Vector3 scale = parent.lossyScale;
            flame.transform.localScale = new Vector3(size / scale.x, size / scale.y, size / scale.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(flame.transform);
        }

        private static GameObject Effect()
        {
            const string prefabPath = Art + EffectName + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab != null) return prefab;

            var shader = Shader.Find("Monster Digger/Cemetery Flame");
            if (shader == null) throw new InvalidOperationException("The cemetery flame shader has not been imported.");
            var material = new Material(shader);
            AssetDatabase.CreateAsset(material, Art + "Cemetery Flame.mat");
            Mesh mesh = BuildFlame();
            AssetDatabase.CreateAsset(mesh, Art + "Cemetery Flame.asset");

            var root = new GameObject(EffectName);
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Mesh BuildFlame()
        {
            var mesh = new Mesh { name = "Cemetery Flame" };
            mesh.vertices = new[]
            {
                new Vector3(-.69f, -.06f, 0), new Vector3(.69f, -.06f, 0),
                new Vector3(.69f, 1.49f, 0), new Vector3(-.69f, 1.49f, 0)
            };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            // Include the screen-facing quad in culling bounds at every camera angle.
            mesh.bounds = new Bounds(Vector3.up * .72f, new Vector3(3.1f, 3.1f, 3.1f));
            return mesh;
        }
    }
}
