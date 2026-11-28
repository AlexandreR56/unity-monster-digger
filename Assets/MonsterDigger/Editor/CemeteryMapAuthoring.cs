using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    public static class CemeteryMapAuthoring
    {
        private const string GroundPath = "Assets/MonsterDigger/Art/Cemetery/Ground/ExpandedCemeteryGround.asset";
        private const string LayoutName = "Cemetery Layout";
        internal const string Sector2Gates = "Sector 2 Gates";
        internal const string Sector3Gates = "Sector 3 Gates";

        [MenuItem("Tools/Monster Digger/Build cemetery map")]
        public static void Build()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount != 1 ||
                scene.path != CemeteryGroundAuthoring.ScenePath)
                throw new InvalidOperationException("Open Main on its own in edit mode.");

            GameObject[] roots = scene.GetRootGameObjects();
            if (roots.Any(root => root.name == LayoutName))
            {
                Debug.Log($"[Monster Digger] {LayoutName} already exists. Edit the authored map directly in Main.");
                return;
            }

            Terrain terrain = roots.Single(root => root.name == "Cemetery Ground").GetComponent<Terrain>();
            if (terrain.terrainData.terrainLayers.Length != 5 || terrain.GetComponent<TerrainCollider>() != null)
                throw new InvalidOperationException("The flat five-layer starter Terrain is required.");
            GameObject oldBounds = roots.SingleOrDefault(root => root.name == "Exploration Bounds");

            var layout = new CemeteryMapLayout();
            var props = new CemeteryPropLibrary();
            TerrainData expanded = LoadOrCreateTerrain(terrain, layout);
            var map = new GameObject(LayoutName);
            try
            {
                BuildWalls(map.transform, layout, props);
                new CemeteryMapDecoration(layout, props).Populate(map.transform);
            }
            catch
            {
                Object.DestroyImmediate(map);
                throw;
            }

            Undo.RegisterCreatedObjectUndo(map, "Build cemetery map");
            Undo.RecordObjects(new Object[] { terrain, terrain.transform }, "Expand cemetery ground");
            terrain.terrainData = expanded;
            terrain.transform.position = CemeteryMapPaint.Origin;
            if (oldBounds != null)
                Undo.DestroyObjectImmediate(oldBounds);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the expanded cemetery.");
            Selection.activeGameObject = map;
            Debug.Log($"[Monster Digger] Cemetery map saved with {layout.Boundaries.Count} boundary segments and nine gates.");
        }

        private static TerrainData LoadOrCreateTerrain(Terrain template, CemeteryMapLayout layout)
        {
            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(GroundPath);
            if (data != null)
                return data;

            data = CemeteryMapPaint.Create(template);
            AssetDatabase.CreateAsset(data, GroundPath);
            try
            {
                CemeteryMapPaint.Paint(data, template.terrainData, template.transform.position, layout);
                AssetDatabase.SaveAssets();
                return data;
            }
            catch
            {
                AssetDatabase.DeleteAsset(GroundPath);
                throw;
            }
        }

        private static void BuildWalls(Transform map, CemeteryMapLayout layout, CemeteryPropLibrary props)
        {
            Transform outer = Group(map, "Outer Cemetery Wall");
            Transform starter = Group(map, "Starter Enclosure");
            Transform divider = Group(map, "Necropolis Boundary");
            Transform sector2 = Group(map, Sector2Gates);
            Transform sector3 = Group(map, Sector3Gates);
            int innerFenceIndex = 0;
            int outerWallIndex = 0;
            foreach (CemeteryMapLayout.BoundarySegment segment in layout.Boundaries)
            {
                Vector2 span = segment.To - segment.From;
                float yaw = Mathf.Atan2(-span.y, span.x) * Mathf.Rad2Deg;
                Transform wall = segment.WallSector switch { 0 => outer, 1 => starter, _ => divider };
                if (segment.UnlockSector != 0)
                {
                    BuildGate(segment, props, wall, segment.UnlockSector == 2 ? sector2 : sector3, yaw);
                    continue;
                }

                bool useFence = segment.WallSector != 0 && innerFenceIndex++ % 3 != 0;
                string model = useFence ? "iron-fence-panel" : "stone-wall";
                float height = useFence ? 1.22f : segment.WallSector == 0 ? 1.42f : 1.12f;
                props.Fit(model, wall, segment.Center, yaw,
                    new Vector3(segment.Length + .12f, height, useFence ? .32f : .7f));
                AddBarrier(wall, "Wall Collision", segment.Center, yaw, segment.Length + .45f);
                if (segment.WallSector == 0 && ++outerWallIndex % 8 == 0)
                    props.Place("stone-post", wall, segment.To, yaw, 1.7f);
            }
        }

        private static void BuildGate(CemeteryMapLayout.BoundarySegment segment, CemeteryPropLibrary props,
            Transform frame, Transform locked, float yaw)
        {
            float width = segment.Length;
            Vector2 center = segment.Center;
            var gate = Group(locked, $"Gate {locked.childCount + 1}");
            props.Fit("iron-gate", gate, center, yaw, new Vector3(width + .1f, 2.15f, .25f));
            AddBarrier(gate, "Gate Collision", center, yaw, width + .38f);
            if (Mathf.Abs(center.y) < 8f || segment.WallSector == 1 && center.y < -6f)
                props.Fit("stone-gate-arch", frame, center, yaw, new Vector3(width + 1.45f, 3.65f, .83f));
            else
            {
                props.Place("stone-post", frame, segment.From, yaw, 1.92f);
                props.Place("stone-post", frame, segment.To, yaw, 1.92f);
            }

            Vector2 span = (segment.To - segment.From).normalized;
            Vector2 side = new Vector2(-span.y, span.x);
            props.Place("gothic-lamppost", frame, segment.From + side * 1.23f, yaw + 15f, 1.88f);
            props.Place("gothic-lamppost", frame, segment.To - side * 1.23f, yaw - 15f, 1.88f);
        }

        private static void AddBarrier(Transform parent, string name, Vector2 point, float yaw, float length)
        {
            Transform barrier = Group(parent, name);
            barrier.SetLocalPositionAndRotation(new Vector3(point.x, 0f, point.y), Quaternion.Euler(0f, yaw, 0f));
            var collider = barrier.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, .85f, 0f);
            collider.size = new Vector3(length, 1.9f, .49f);
        }

        internal static Transform Group(Transform parent, string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }
    }
}
