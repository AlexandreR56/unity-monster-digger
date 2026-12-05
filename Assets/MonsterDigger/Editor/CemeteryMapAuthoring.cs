using System;
using System.IO;
using System.Linq;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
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
        internal const float BoundaryWidthScale = .6f;
        internal const float StoneWallDepthScale = 2.1263263f / 2.8054757f;

        [MenuItem("Tools/Monster Digger/Replace unused starter gates")]
        public static void ReplaceUnusedStarterGates()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != CemeteryGroundAuthoring.ScenePath ||
                scene.isDirty || SceneManager.sceneCount != 1)
                throw new InvalidOperationException("Open saved Main on its own in Edit Mode.");

            var map = scene.GetRootGameObjects().Single(root => root.name == LayoutName).transform;
            var enclosure = map.Find("Starter Enclosure");
            var sector = Object.FindAnyObjectByType<ArmySector>();
            using var sectorData = new SerializedObject(sector);
            var northGate = (Transform)sectorData.FindProperty("firstGate").objectReferenceValue;
            if (northGate == null) throw new InvalidOperationException("The north gate must remain assigned.");
            var sideGates = map.Find(Sector2Gates).Cast<Transform>().Where(gate => gate != northGate).ToArray();
            if (sideGates.Length == 0) return;
            if (sideGates.Length != 3) throw new InvalidOperationException("Expected the three unused starter gates.");

            var openings = sideGates.Select(gate =>
            {
                var blocker = gate.Find("Gate Collision").GetComponent<BoxCollider>();
                var arch = enclosure.Cast<Transform>().Single(item =>
                    (item.position - blocker.transform.position).sqrMagnitude < .04f &&
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item.gameObject)
                        .EndsWith("/stone-gate-arch.prefab", StringComparison.Ordinal));
                return (gate, blocker, arch);
            }).ToArray();

            var props = new CemeteryPropLibrary();
            var navigation = sector.GetComponent<CemeteryTapMovement>();
            using var navigationData = new SerializedObject(navigation);
            var blockers = navigationData.FindProperty("gateBlockers");
            var permanent = openings.Select(opening => (Object)opening.blocker).ToArray();
            var dynamicBlockers = Enumerable.Range(0, blockers.arraySize)
                .Select(index => blockers.GetArrayElementAtIndex(index).objectReferenceValue)
                .Where(reference => reference != null && !permanent.Contains(reference)).ToArray();

            foreach (var (gate, blocker, arch) in openings)
            {
                Vector3 center = enclosure.InverseTransformPoint(blocker.transform.position);
                Vector3 along = enclosure.InverseTransformDirection(blocker.transform.right);
                float yaw = Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg;
                string side = Mathf.Abs(center.x) > Mathf.Abs(center.z) ? (center.x > 0f ? "East" : "West") : "South";
                var segment = Group(enclosure, $"{side} low wall and fence");
                float width = blocker.size.x;
                const float wallHeight = .66f;
                var point = new Vector2(center.x, center.z);
                props.Fit("stone-wall", segment, point, yaw, new Vector3(width + .05f, wallHeight, .53f));
                var fence = props.Fit("iron-fence-panel", segment, point, yaw, new Vector3(width, .77f, .22f));
                fence.transform.localPosition += Vector3.up * (wallHeight - .045f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(fence.transform);
                Undo.RegisterCreatedObjectUndo(segment.gameObject, "Place low wall and fence");
                Undo.SetTransformParent(blocker.transform, segment, "Keep enclosure collision");
                Undo.RecordObject(blocker.gameObject, "Rename permanent barrier");
                blocker.name = "Enclosure collision";
                Undo.DestroyObjectImmediate(arch.gameObject);
                Undo.DestroyObjectImmediate(gate.gameObject);
            }

            blockers.arraySize = dynamicBlockers.Length;
            for (int i = 0; i < dynamicBlockers.Length; i++)
                blockers.GetArrayElementAtIndex(i).objectReferenceValue = dynamicBlockers[i];
            navigationData.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save the starter enclosure.");
            Debug.Log("[Monster Digger] East, west and south starter gates replaced with low walls and fences. North gate retained.");
        }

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
                float depth = useFence ? .32f : .7f * StoneWallDepthScale;
                Vector2 axis = span.normalized;
                float primaryWidth = segment.Length * BoundaryWidthScale;
                float remainingWidth = segment.Length - primaryWidth;
                props.Fit(model, wall, segment.From + axis * (primaryWidth * .5f), yaw,
                    new Vector3(primaryWidth + .12f, height, depth));
                props.Fit(model, wall, segment.To - axis * (remainingWidth * .5f), yaw,
                    new Vector3(remainingWidth + .12f, height, depth));
                AddBarrier(wall, "Wall Collision", segment.Center, yaw, segment.Length + .45f, depth);
                if (segment.WallSector == 0 && ++outerWallIndex % 8 == 0)
                    props.Place("stone-post", wall, segment.To, yaw, 1.7f);
            }
        }

        private static void BuildGate(CemeteryMapLayout.BoundarySegment segment, CemeteryPropLibrary props,
            Transform frame, Transform locked, float yaw)
        {
            float width = segment.Length;
            Vector2 center = segment.Center;
            Vector2 span = (segment.To - segment.From).normalized;
            float gateWidth = (width + .1f) * BoundaryWidthScale;
            Transform gate = Group(locked, $"Gate {locked.childCount + 1}");
            Transform blocker = AddBarrier(gate, "Gate Collision", center, yaw, gateWidth + .25f, .37f);
            SectorGateAuthoring.Dress(gate, blocker, props, gateWidth, segment.UnlockSector);
            if (Mathf.Abs(center.y) < 8f || segment.WallSector == 1 && center.y < -6f)
                props.Fit("stone-gate-arch", frame, center, yaw, new Vector3(gateWidth + 1.35f, 3.65f, .83f));
            else
            {
                props.Place("stone-post", frame, center - span * (gateWidth * .5f + .15f), yaw, 1.92f);
                props.Place("stone-post", frame, center + span * (gateWidth * .5f + .15f), yaw, 1.92f);
            }

            float flankLength = (width - gateWidth) * .5f;
            float flankOffset = (width + gateWidth) * .25f;
            PlaceGateFlank(props, frame, center - span * flankOffset, yaw, flankLength);
            PlaceGateFlank(props, frame, center + span * flankOffset, yaw, flankLength);
            Vector2 side = new Vector2(-span.y, span.x);
            float lampOffset = gateWidth * .5f + .48f;
            props.Place("gothic-lamppost", frame, center - span * lampOffset + side * 1.23f, yaw + 15f, 1.88f);
            props.Place("gothic-lamppost", frame, center + span * lampOffset - side * 1.23f, yaw - 15f, 1.88f);
        }

        private static void PlaceGateFlank(CemeteryPropLibrary props, Transform frame, Vector2 center, float yaw, float length)
        {
            const float depth = .7f * StoneWallDepthScale;
            props.Fit("stone-wall", frame, center, yaw, new Vector3(length + .14f, 1.12f, depth));
            AddBarrier(frame, "Gate Flank Collision", center, yaw, length + .26f, depth);
        }

        private static Transform AddBarrier(Transform parent, string name, Vector2 point, float yaw, float length, float depth = .49f)
        {
            Transform barrier = Group(parent, name);
            barrier.SetLocalPositionAndRotation(new Vector3(point.x, 0f, point.y), Quaternion.Euler(0f, yaw, 0f));
            var collider = barrier.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, .85f, 0f);
            collider.size = new Vector3(length, 1.9f, depth);
            return barrier;
        }

        internal static Transform Group(Transform parent, string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }
    }
}
