using System;
using System.IO;
using System.Linq;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class RoyalMausoleumAuthoring
    {
        private const string MainPath = "Assets/MonsterDigger/Scenes/Main.unity";
        private const string ZonePath = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private const string Art = "Assets/MonsterDigger/Art/Cemetery/Zone02/";
        private const string Blockout = "Assets/MonsterDigger/Art/Cemetery/Zone02Blockout/";
        private const string ChainPath = "Assets/Low poly medieval/MEDIEVAL_SERIES/POLYSTYLE_MEDIEVAL_VILLAGE/_Assets/Medieval_IronFixtures/Prefbs/Medieval_IronFixtures_Chain.prefab";
        private const float Scale = 15f;
        private const float Center = 66f;
        private const float GateZ = 73.55f;
        private const float BridgeEnd = 78.72f;
        private const float Throat = 1.43f;
        private const float BridgeEdge = 1.91f;
        private static readonly Vector3 Boss = new(0f, 0f, 68.3f);
        private static readonly Vector3 Chest = new(2.4f, 0f, 70.0f);

        // These points follow the low stone courses of the imported model, from the front arch to the rear.
        private static readonly Vector2[] Wall =
        {
            new(.109f, .418f), new(.166f, .421f), new(.245f, .394f), new(.32f, .326f),
            new(.39f, .237f), new(.435f, .135f), new(.445f, .015f), new(.425f, -.09f),
            new(.365f, -.22f), new(.288f, -.317f), new(.207f, -.402f), new(.148f, -.469f),
            new(.109f, -.477f)
        };

        [MenuItem("Tools/Monster Digger/Install royal mausoleum crossing")]
        public static void Install()
        {
            if (Application.isBatchMode && SceneManager.GetActiveScene().path != MainPath)
                EditorSceneManager.OpenScene(MainPath);
            Scene main = SceneManager.GetSceneByPath(MainPath);
            Scene zone = SceneManager.GetSceneByPath(ZonePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode || !main.isLoaded || main.isDirty || (zone.isLoaded && zone.isDirty))
                throw new InvalidOperationException("Open saved Main and save any edits in Zone 02.");

            AssetDatabase.Refresh();
            GameObject model = Zone02ArtAuthoring.PrepareModel("RoyalMausoleumWalls");
            bool opened = !zone.isLoaded;
            if (opened) zone = EditorSceneManager.OpenScene(ZonePath, OpenSceneMode.Additive);
            try
            {
                Transform terrain = zone.GetRootGameObjects().Single(root => root.GetComponent<MeshCollider>() != null).transform;
                Transform interactions = terrain.Find("Zone 02 interaction props");
                Transform arena = terrain.Find("Zone 02 iteration 02/07 - Royal mausoleum");
                Transform chest = arena.GetComponentInChildren<GuardedCemeteryChest>(true).transform;
                CemeteryBrazierAuthoring.RefreshRoyal(arena);
                foreach (Transform child in arena.Cast<Transform>().ToArray())
                    if (child != chest && child.name != "Royal violet flames")
                        Object.DestroyImmediate(child.gameObject);

                Transform built = CemeteryMapAuthoring.Group(arena, "Royal arena walls and floor");
                var walls = (GameObject)PrefabUtility.InstantiatePrefab(model, built);
                walls.transform.SetPositionAndRotation(new Vector3(0f, .006f, Center), Quaternion.Euler(0f, 180f, 0f));
                walls.transform.localScale = Vector3.one * Scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(walls.transform);
                CollisionWalls(built);
                var pavingEdge = Wall.Select(p => new Vector2(p.x * Scale, Center - p.y * Scale)).ToArray();
                var paving = new[] { new Vector2(-1.31f, 58.2f), new Vector2(1.31f, 58.2f) }
                    .Concat(pavingEdge).Append(new Vector2(1.31f, 73.44f)).Append(new Vector2(-1.31f, 73.44f))
                    .Concat(pavingEdge.Reverse().Select(p => new Vector2(-p.x, p.y))).ToArray();
                // The plateau is the authoritative floor. Only the paving renderer is offset above it.
                Floor(built, "Royal arena paving", paving, new Vector2(0f, Center), .014f,
                    AssetDatabase.LoadAssetAtPath<Material>(Blockout + "Zone 02 paving.mat"));
                chest.position = Chest;
                RemovePreviousDressing(terrain, interactions);
                InstallCrossing(terrain, interactions);

                var reveal = interactions.GetComponent<CemeteryMausoleum>();
                using (var data = new SerializedObject(reveal))
                {
                    var caption = data.FindProperty("gateCaption");
                    if (caption.objectReferenceValue is Component oldCaption)
                        Object.DestroyImmediate(oldCaption.gameObject);
                    caption.objectReferenceValue = null;
                    ((Transform)data.FindProperty("approach").objectReferenceValue).position = new Vector3(0, 0, 57.4f);
                    ((Transform)data.FindProperty("focus").objectReferenceValue).position = new Vector3(0, 0, Center);
                    if (data.FindProperty("powerRecommendation").objectReferenceValue is Component power)
                        power.transform.position = new Vector3(0f, 1.6f, 58.0f);
                    data.ApplyModifiedPropertiesWithoutUndo();
                }

                UpdateBoss(main);
                Physics.SyncTransforms();
                Bounds bounds = walls.GetComponentsInChildren<MeshRenderer>().Select(item => item.bounds)
                    .Aggregate((combined, item) => { combined.Encapsulate(item); return combined; });
                Debug.Log($"[Royal crossing] Mausoleum {bounds}; gate z={GateZ}, bridge end z={BridgeEnd}.");
                if (!EditorSceneManager.SaveScene(zone) || (main.isDirty && !EditorSceneManager.SaveScene(main)))
                    throw new IOException("Unable to save the royal mausoleum crossing.");
                AssetDatabase.SaveAssets();
            }
            finally
            {
                if (opened && !zone.isDirty) EditorSceneManager.CloseScene(zone, true);
            }
        }

        private static void RemovePreviousDressing(Transform terrain, Transform interactions)
        {
            foreach (string name in new[] { "Mausoleum placeholder", "Ruined mausoleum", "Locked swamp gate placeholder" })
            {
                Transform node = terrain.Find(name);
                if (node != null) Object.DestroyImmediate(node.gameObject);
            }

            foreach (string path in new[] { "Mausoleum magic", "Mausoleum violet halo" })
            {
                Transform node = interactions.Find(path);
                if (node != null) Object.DestroyImmediate(node.gameObject);
            }

            Transform scenery = terrain.Find("Zone 02 scenery");
            Transform oldApproach = scenery.Find("Mausoleum approach");
            if (oldApproach != null) Object.DestroyImmediate(oldApproach.gameObject);
            Transform innerLamp = scenery.Cast<Transform>().FirstOrDefault(node =>
                node.name == "gothic-lamppost" && Vector3.Distance(node.position, new Vector3(2.9f, 0f, 69.2f)) < .1f);
            if (innerLamp != null) Object.DestroyImmediate(innerLamp.gameObject);
        }

        private static void CollisionWalls(Transform parent)
        {
            foreach (float side in new[] { -1f, 1f })
                for (int i = 1; i < Wall.Length; i++)
                {
                    Vector2 from = new(side * Wall[i - 1].x * Scale, Center - Wall[i - 1].y * Scale);
                    Vector2 to = new(side * Wall[i].x * Scale, Center - Wall[i].y * Scale);
                    Barrier(parent, "Stone wall", from, to, .49f, 2.35f);
                }
        }

        private static void InstallCrossing(Transform terrain, Transform interactions)
        {
            foreach (string name in new[] { "Closed swamp gate", "sector-gate-padlock", "Swamp footbridge stub" })
            {
                Transform old = interactions.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            Transform legacy = terrain.Find("Swamp exit remains closed");
            if (legacy != null) Object.DestroyImmediate(legacy.gameObject);
            foreach (Transform edge in terrain.Cast<Transform>().Where(child =>
                child.name == "Plateau edge" && Mathf.Abs(child.position.z - 73.5f) < .02f).ToArray())
                Object.DestroyImmediate(edge.gameObject);

            Transform oldCrossing = terrain.Find(CemeteryRoyalCrossing.ConnectionId);
            string configuredDestination = oldCrossing == null ? "" : new SerializedObject(
                oldCrossing.GetComponent<CemeteryRoyalCrossing>()).FindProperty("destinationScene").stringValue;
            if (oldCrossing != null) Object.DestroyImmediate(oldCrossing.gameObject);
            Transform root = CemeteryMapAuthoring.Group(terrain, CemeteryRoyalCrossing.ConnectionId);
            var props = new CemeteryPropLibrary();

            Transform royalGate = CemeteryMapAuthoring.Group(root, "Royal gate");
            Transform blocker = CemeteryMapAuthoring.Group(royalGate, "Gate Collision");
            blocker.position = new Vector3(0f, 0f, GateZ);
            var gateCollider = blocker.gameObject.AddComponent<BoxCollider>();
            gateCollider.center = Vector3.up * 1.12f;
            gateCollider.size = new Vector3(Throat * 2f + .16f, 2.24f, .26f);
            var visual = SectorGateAuthoring.Dress(royalGate, blocker, props, 2.54f, 2);
            InstallChains(visual);
            foreach (float side in new[] { -1f, 1f })
            {
                Barrier(root, "Royal portal wing", new Vector2(side * 1.57f, 73.13f),
                    new Vector2(side * Throat, GateZ), .36f, 1.75f);
                Barrier(root, "Abutment safety rail", new Vector2(side * Throat, GateZ),
                    new Vector2(side * Throat, 74.2f), .22f, 1.25f);
                Barrier(root, "Abutment safety rail", new Vector2(side * Throat, 74.2f),
                    new Vector2(side * BridgeEdge, 74.7f), .2f, 1.25f);
                Barrier(root, "Bridge safety rail", new Vector2(side * BridgeEdge, 74.7f),
                    new Vector2(side * BridgeEdge, BridgeEnd + .05f), .18f, 1.25f);
                props.Fit("stone-wall", root, new Vector2(side * 1.63f, 73.83f), 90f, new Vector3(1.18f, .80f, .44f));
            }

            // Follow the existing north shoreline on each side of the opening.
            Barrier(root, "West cliff edge", new Vector2(-4f, 74f), new Vector2(-Throat, 73.743f), .21f, 1.24f);
            Barrier(root, "East cliff edge", new Vector2(Throat, 73.457f), new Vector2(6f, 73f), .21f, 1.24f);

            var bridge = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(Art + "GothicFootbridge.prefab"), root);
            bridge.name = "Royal suspended footbridge";
            var renderers = bridge.GetComponentsInChildren<MeshRenderer>();
            var deck = renderers.Single(renderer => renderer.name.Contains("Deck"));
            var landing = renderers.Single(renderer => renderer != deck);
            // Keep the kit's stone outcrop under the far end, facing out towards the future territory.
            if (landing.bounds.center.z < deck.bounds.center.z)
                bridge.transform.Rotate(0f, 180f, 0f);
            bridge.transform.localScale = Vector3.one * (4.12f / deck.bounds.size.z);
            bridge.transform.position += new Vector3(-deck.bounds.center.x, .004f, 76.15f - deck.bounds.center.z);
            foreach (var renderer in renderers)
                renderer.enabled = true;
            foreach (var collider in bridge.GetComponentsInChildren<Collider>())
                collider.enabled = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(bridge.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bridge);

            var outline = new[] { new Vector2(-Throat, 73.20f), new Vector2(Throat, 73.20f), new Vector2(Throat, 74.2f),
                new Vector2(BridgeEdge, 74.7f), new Vector2(BridgeEdge, BridgeEnd), new Vector2(-BridgeEdge, BridgeEnd),
                new Vector2(-BridgeEdge, 74.7f), new Vector2(-Throat, 74.2f) };
            // Overlap the plateau by more than the capsule diameter so both voxelized floors meet at the seam.
            var walkSurface = (Vector2[])outline.Clone();
            walkSurface[0].y = walkSurface[1].y = 71.9f;
            var floor = Floor(root, "Royal bridge navigation", walkSurface, new Vector2(0f, 76f), 0f, null);
            var surface = floor.gameObject.AddComponent<MeshCollider>();
            surface.sharedMesh = floor.sharedMesh;
            Floor(root, "Royal footbridge backing", outline, new Vector2(0f, 76f), -.066f,
                AssetDatabase.LoadAssetAtPath<Material>(Blockout + "Bridge wood.mat"));

            Transform stop = CemeteryMapAuthoring.Group(root, "Provisional stone closure");
            Barrier(stop, "Safe end of the bridge", new Vector2(-BridgeEdge, BridgeEnd - .24f),
                new Vector2(BridgeEdge, BridgeEnd - .24f), .28f, 1.45f);
            props.Fit("stone-wall", stop, new Vector2(0f, BridgeEnd - .24f), 0f, new Vector3(3.82f, 1.1f, .54f));

            using var crossing = new SerializedObject(root.gameObject.AddComponent<CemeteryRoyalCrossing>());
            crossing.FindProperty("royalGate").objectReferenceValue = royalGate;
            crossing.FindProperty("bridgeSurface").objectReferenceValue = surface;
            crossing.FindProperty("provisionalStop").objectReferenceValue = stop.gameObject;
            crossing.FindProperty("preloadAnchor").objectReferenceValue = Anchor(root, "Zone 03 preload", 74.7f);
            crossing.FindProperty("arrivalAnchor").objectReferenceValue = Anchor(root, "Zone 03 arrival seam", BridgeEnd - .08f);
            crossing.FindProperty("returnAnchor").objectReferenceValue = Anchor(root, "Zone 02 return", 72f);
            crossing.FindProperty("destinationScene").stringValue = configuredDestination;
            crossing.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[Royal crossing] Bridge kit deck {deck.bounds}; stone landing {landing.bounds}.");
        }

        private static void InstallChains(Transform visual)
        {
            const string path = Art + "Royal gate chain.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.24f, .21f, .30f) };
                material.SetFloat("_Metallic", .26f);
                material.SetFloat("_Smoothness", .25f);
                AssetDatabase.CreateAsset(material, path);
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChainPath);
            var chains = CemeteryMapAuthoring.Group(visual, "Chains");
            foreach (float side in new[] { -1f, 1f })
            {
                var chain = (GameObject)PrefabUtility.InstantiatePrefab(prefab, chains);
                var renderer = chain.GetComponentInChildren<MeshRenderer>();
                Vector3 size = renderer.bounds.size;
                Vector3 axis = size.y >= size.x && size.y >= size.z ? Vector3.up :
                    size.x >= size.z ? Vector3.right : Vector3.forward;
                var direction = new Vector3(side * 1.03f, .25f, 0f);
                chain.transform.rotation = Quaternion.FromToRotation(axis, direction.normalized) * chain.transform.rotation;
                chain.transform.localScale *= direction.magnitude / Vector3.Dot(size, axis);
                chain.transform.position += visual.position + new Vector3(side * .56f, .93f, -.20f) - renderer.bounds.center;
                renderer.sharedMaterial = material;
                PrefabUtility.RecordPrefabInstancePropertyModifications(chain.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        private static Transform Anchor(Transform parent, string name, float z)
        {
            Transform point = CemeteryMapAuthoring.Group(parent, name);
            point.position = new Vector3(0f, 0f, z);
            return point;
        }

        private static void Barrier(Transform parent, string name, Vector2 from, Vector2 to, float thickness, float height)
        {
            Transform node = CemeteryMapAuthoring.Group(parent, name);
            Vector2 span = to - from;
            Vector2 center = (to + from) * .5f;
            node.SetPositionAndRotation(new Vector3(center.x, height * .5f, center.y),
                Quaternion.LookRotation(new Vector3(span.x, 0f, span.y)));
            node.gameObject.AddComponent<BoxCollider>().size = new Vector3(thickness, height, span.magnitude + .12f);
        }

        private static MeshFilter Floor(Transform parent, string name, Vector2[] outline, Vector2 center,
            float elevation, Material material)
        {
            var list = outline.Append(center).ToArray();
            var mesh = new Mesh { name = name };
            mesh.vertices = list.Select(p => new Vector3(p.x, elevation, p.y)).ToArray();
            mesh.uv = list.Select(p => p * .55f).ToArray();
            mesh.triangles = outline.SelectMany((_, i) => new[] { outline.Length, (i + 1) % outline.Length, i }).ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Mesh asset = SaveMesh(mesh);
            Transform node = CemeteryMapAuthoring.Group(parent, name);
            var filter = node.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = asset;
            if (material != null)
                node.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return filter;
        }

        private static Mesh SaveMesh(Mesh mesh)
        {
            string path = Art + mesh.name + ".asset";
            Mesh asset = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (asset == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                asset = mesh;
            }
            else
            {
                EditorUtility.CopySerialized(mesh, asset);
                Object.DestroyImmediate(mesh);
            }
            return asset;
        }

        private static void UpdateBoss(Scene main)
        {
            var sector = main.GetRootGameObjects().Select(root => root.GetComponent<ArmySector>()).Single(item => item != null);
            using var data = new SerializedObject(sector);
            var encounters = data.FindProperty("encounters");
            for (int i = 0; i < encounters.arraySize; i++)
            {
                var encounter = encounters.GetArrayElementAtIndex(i);
                if (encounter.FindPropertyRelative("id").stringValue != "skeleton-king") continue;
                encounter.FindPropertyRelative("position").vector3Value = Boss;
                encounter.FindPropertyRelative("arena").rectValue = new Rect(-4.2f, 61.1f, 8.4f, 9.65f);
            }
            data.ApplyModifiedPropertiesWithoutUndo();

            var catalog = AssetDatabase.LoadAssetAtPath<WorldMapCatalog>("Assets/MonsterDigger/Art/UI/WorldMap/WorldMapCatalog.asset");
            var cemetery = catalog.territories.Single(area => area.id == "abandoned-cemetery");
            cemetery.landmarks.Single(item => item.id == "skeleton-king").world = Boss;
            cemetery.landmarks.Single(item => item.id == "zone02/royal-chest").world = Chest;
            EditorUtility.SetDirty(catalog);
        }
    }
}
