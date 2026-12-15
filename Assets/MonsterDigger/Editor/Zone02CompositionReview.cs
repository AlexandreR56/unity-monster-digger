using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Brototo.Movement;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class Zone02CompositionReview
    {
        private const string MainPath = "Assets/MonsterDigger/Scenes/Main.unity";
        private const string ZonePath = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        private static readonly (string Name, Vector3 Target)[] Views =
        {
            ("01-entree-pont", new Vector3(.1f, 0f, 23.8f)),
            ("02-place-funeraire", new Vector3(-2.2f, 0f, 41f)),
            ("03-cimetiere-inferieur", new Vector3(-10.8f, 0f, 37f)),
            ("04-bordure-rocheuse", new Vector3(-25f, 0f, 49.5f)),
            ("05-allee-royale", new Vector3(0f, 0f, 56.9f)),
            ("06-bord-du-vide", new Vector3(19.2f, 0f, 60.8f))
        };

        [MenuItem("Tools/Monster Digger/Capture Zone 02 before composition")]
        private static void Before() => Capture("avant");

        [MenuItem("Tools/Monster Digger/Capture Zone 02 after composition")]
        private static void After() => Capture("apres");

        [MenuItem("Tools/Monster Digger/Validate Zone 02 walkable layout")]
        public static void ValidateLayout()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the layout validation with Main open in Edit Mode.");
            if (Application.isBatchMode && SceneManager.GetActiveScene().path != MainPath)
                EditorSceneManager.OpenScene(MainPath);
            var streaming = Object.FindAnyObjectByType<CemeteryTerritoryStreaming>();
            using var streamData = new SerializedObject(streaming);
            var entryStop = (Collider)streamData.FindProperty("bridgeBarrier").objectReferenceValue;
            using var sector = new SerializedObject(Object.FindAnyObjectByType<ArmySector>());
            var firstGate = ((Transform)sector.FindProperty("firstGate").objectReferenceValue).Find("Gate Collision").gameObject;
            var player = Object.FindAnyObjectByType<PlayerMovement>();
            var capsule = player.GetComponent<CharacterController>();
            Scene zone = SceneManager.GetSceneByPath(ZonePath);
            bool opened = !zone.isLoaded;
            if (opened) zone = EditorSceneManager.OpenScene(ZonePath, OpenSceneMode.Additive);
            var plateau = zone.GetRootGameObjects().Select(node => node.GetComponent<MeshCollider>()).Single(item => item != null);
            var crossing = plateau.GetComponentInChildren<CemeteryRoyalCrossing>();
            using var crossingData = new SerializedObject(crossing);
            var bridge = (MeshCollider)crossingData.FindProperty("bridgeSurface").objectReferenceValue;
            var royalGate = ((Transform)crossingData.FindProperty("royalGate").objectReferenceValue).Find("Gate Collision").gameObject;
            bool entryEnabled = entryStop.enabled, firstClosed = firstGate.activeSelf, royalClosed = royalGate.activeSelf;
            try
            {
                entryStop.enabled = false;
                firstGate.SetActive(false);
                royalGate.SetActive(true);
                CheckPaths(false);
                royalGate.SetActive(false);
                CheckPaths(true);
                var digs = sector.FindProperty("digs");
                for (int i = 0; i < digs.arraySize; i++)
                {
                    var dig = digs.GetArrayElementAtIndex(i).FindPropertyRelative("position").vector3Value;
                    if (!plateau.Raycast(new Ray(dig + Vector3.up, Vector3.down), out _, 2f))
                        throw new InvalidOperationException($"Excavation point {i} is outside the plateau.");
                }
                ValidateTomb((Transform)sector.FindProperty("tombLid").objectReferenceValue, plateau);
                ValidateTomb((Transform)sector.FindProperty("massiveTomb").FindPropertyRelative("lid")
                    .objectReferenceValue, plateau);
                Debug.Log($"[Zone 02 layout] PASS paths with royal gate closed and open, return to Main, " +
                    $"provisional stop, support for {digs.arraySize} excavations, encounters and both tomb cavities.");
            }
            finally
            {
                entryStop.enabled = entryEnabled;
                firstGate.SetActive(firstClosed);
                royalGate.SetActive(royalClosed);
                if (opened) EditorSceneManager.CloseScene(zone, true);
            }

            void CheckPaths(bool unlocked)
            {
                Physics.SyncTransforms();
                var bounds = new Bounds(new Vector3(0f, 1f, 32f), new Vector3(75f, 8f, 104f));
                var sources = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(bounds, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders,
                    1, new List<NavMeshBuildMarkup>(), sources);
                sources.RemoveAll(source => source.component is not Collider collider || collider.isTrigger ||
                    !collider.enabled || !collider.gameObject.activeInHierarchy || collider.attachedRigidbody != null ||
                    collider.transform.IsChildOf(player.transform));
                var floors = streamData.FindProperty("permanentSurfaces");
                for (int i = 0; i < floors.arraySize; i++) AddSurface((MeshCollider)floors.GetArrayElementAtIndex(i).objectReferenceValue);
                AddSurface(plateau);
                AddSurface(bridge);
                var settings = NavMesh.GetSettingsByIndex(0);
                settings.agentRadius = capsule.radius + capsule.skinWidth + .06f;
                settings.agentHeight = capsule.height;
                settings.agentClimb = 0f;
                settings.overrideVoxelSize = true;
                settings.voxelSize = .1f;
                settings.maxJobWorkers = 2;
                var data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
                var instance = NavMesh.AddNavMeshData(data);
                var link = unlocked ? CemeteryRoyalCrossing.LinkPortal(royalGate.transform.parent, settings.agentTypeID) : default;
                try
                {
                    Vector3 passage = new(0f, 0f, 15.85f);
                    Vector3 arrival = new(0f, 0f, 26f);
                    Vector3 arena = new(0f, 0f, 64f);
                    Vector3 deck = new(0f, 0f, 76f);
                    RequirePath(passage, arrival, true);
                    RequirePath(arrival, passage, true);
                    RequirePath(arrival, arena, true);
                    foreach (Vector3 point in new[] { new Vector3(-11f, 0f, 38f), new Vector3(-10f, 0f, 49f),
                        new Vector3(13.1f, 0f, 39.8f), new Vector3(17.2f, 0f, 56.9f), new Vector3(-24.4f, 0f, 49.5f) })
                        RequirePath(arrival, point, true);
                    var encounters = sector.FindProperty("encounters");
                    for (int i = 0; i < encounters.arraySize; i++)
                    {
                        var encounter = encounters.GetArrayElementAtIndex(i);
                        var mode = (ArmySector.Arrival)encounter.FindPropertyRelative("arrival").enumValueIndex;
                        if (mode == ArmySector.Arrival.Standing) continue;
                        Vector3 point = encounter.FindPropertyRelative("position").vector3Value;
                        string id = encounter.FindPropertyRelative("id").stringValue;
                        if (!plateau.Raycast(new Ray(point + Vector3.up, Vector3.down), out _, 2f))
                            throw new InvalidOperationException($"Encounter {id} is outside the plateau.");
                        RequirePath(arrival, point, true);
                        if (mode != ArmySector.Arrival.Patrol) continue;
                        Vector2 patrol = encounter.FindPropertyRelative("patrolOffset").vector2Value;
                        var endPoint = point + new Vector3(patrol.x, 0f, patrol.y);
                        if (!NavMesh.SamplePosition(point, out var from, .52f, NavMesh.AllAreas) ||
                            !NavMesh.SamplePosition(endPoint, out var to, .4f, NavMesh.AllAreas) ||
                            NavMesh.Raycast(from.position, to.position, out _, NavMesh.AllAreas))
                            throw new InvalidOperationException($"Encounter {id} cannot walk its full patrol.");
                    }
                    RequirePath(arena, deck, unlocked);
                    RequirePath(deck, arena, unlocked);
                    RequirePath(deck, new Vector3(0f, 0f, 79.5f), false);
                }
                finally
                {
                    if (link.valid) link.Remove();
                    instance.Remove();
                    Object.DestroyImmediate(data);
                }

                void AddSurface(MeshCollider surface)
                {
                    sources.RemoveAll(source => source.component == surface);
                    sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh,
                        transform = surface.transform.localToWorldMatrix, sourceObject = surface.sharedMesh, area = 0 });
                }

                void RequirePath(Vector3 from, Vector3 to, bool expected)
                {
                    var filter = new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = 1 };
                    var path = new NavMeshPath();
                    bool hasStart = NavMesh.SamplePosition(from, out var start, .55f, filter);
                    bool hasEnd = NavMesh.SamplePosition(to, out var end, .55f, filter);
                    bool connected = hasStart && hasEnd && NavMesh.CalculatePath(start.position, end.position, filter, path) &&
                        path.status == NavMeshPathStatus.PathComplete;
                    if (connected != expected)
                    {
                        string seam = string.Join(" / ", Enumerable.Range(0, 25).Select(i =>
                        {
                            Vector3 point = new(0f, .5f, 71.5f + .2f * i);
                            var solids = sources.Where(source => source.component is Collider collider &&
                                collider.bounds.min.x <= .02f && collider.bounds.max.x >= -.02f &&
                                collider.bounds.min.z <= point.z && collider.bounds.max.z >= point.z)
                                .Select(source => source.component.name);
                            bool bridgeHit = bridge.Raycast(new Ray(point, Vector3.down), out _, 1f);
                            bool plateauHit = plateau.Raycast(new Ray(point, Vector3.down), out _, 1f);
                            return $"{point.z:0.0} {(NavMesh.SamplePosition(point - Vector3.up * .5f, out _, .18f, filter) ? "+" : "-")}" +
                                $" {bridgeHit}:{plateauHit} {string.Join(",", solids)}";
                        }));
                        throw new InvalidOperationException($"Incorrect path from {from} to {to}, royal gate open: {unlocked}. " +
                            $"Samples {hasStart}/{hasEnd}; last corner {path.corners.LastOrDefault()}. {seam}");
                    }
                }
            }
        }

        private static void ValidateTomb(Transform lid, MeshCollider plateau)
        {
            var body = lid.parent.Find("Base");
            var mesh = body.GetComponent<MeshFilter>().sharedMesh;
            Bounds bounds = body.GetComponent<MeshRenderer>().bounds;
            var probe = new GameObject("Tomb cavity measurement");
            try
            {
                probe.transform.SetPositionAndRotation(body.position, body.rotation);
                probe.transform.localScale = body.lossyScale;
                var collider = probe.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                Physics.SyncTransforms();
                var ray = new Ray(bounds.center + Vector3.up, Vector3.down);
                if (!collider.Raycast(ray, out var floor, 2f) ||
                    !plateau.Raycast(ray, out var ground, 2f) ||
                    floor.point.y < ground.point.y + .05f || floor.point.y > bounds.max.y - bounds.size.y * .45f)
                    throw new InvalidOperationException($"{lid.parent.name} needs a recessed floor above the plateau.");
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        private static void Capture(string label)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Capture the saved composition with Main open in Edit Mode.");
            var follow = Object.FindAnyObjectByType<PlayerCameraFollow>();
            if (follow == null) throw new InvalidOperationException("Open Main to use its gameplay camera.");
            using var cameraData = new SerializedObject(follow);
            Vector3 offset = cameraData.FindProperty("offset").vector3Value;
            var target = (Transform)cameraData.FindProperty("target").objectReferenceValue;
            var originalPosition = target.position;
            Scene zone = SceneManager.GetSceneByPath(ZonePath);
            bool opened = !zone.isLoaded;
            if (opened) zone = EditorSceneManager.OpenScene(ZonePath, OpenSceneMode.Additive);
            Camera camera = Object.Instantiate(follow.GetComponent<Camera>());
            camera.enabled = false;
            camera.GetComponent<PlayerCameraFollow>().enabled = false;
            camera.GetComponent<AudioListener>().enabled = false;
            string folder = Path.Combine("Temp-agent", "Zone02NaturalComparison", label);
            Directory.CreateDirectory(folder);
            try
            {
                foreach (var (name, point) in Views)
                {
                    target.position = point;
                    camera.transform.SetPositionAndRotation(point + offset, follow.transform.rotation);
                    WriteFrame(camera, folder, name, 540, 960);
                }
                target.position = originalPosition;
                camera.usePhysicalProperties = false;
                camera.orthographic = true;
                camera.orthographicSize = 31f;
                camera.farClipPlane = 160f;
                camera.layerCullDistances = new float[32];
                camera.useOcclusionCulling = false;
                camera.ResetProjectionMatrix();
                camera.ResetCullingMatrix();
                camera.transform.SetPositionAndRotation(new Vector3(0f, 47f, 51f), Quaternion.Euler(90f, 0f, 0f));
                WriteFrame(camera, folder, "00-vue-globale", 1180, 1000);

                var terrain = zone.GetRootGameObjects().Single(root => root.GetComponent<MeshCollider>() != null);
                double area = Area(terrain.GetComponent<MeshFilter>().sharedMesh);
                var renderers = terrain.GetComponentsInChildren<MeshRenderer>().Where(item => item.enabled).ToArray();
                var rawTriangles = renderers.Sum(item =>
                {
                    if (!item.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) return 0L;
                    Mesh mesh = filter.sharedMesh;
                    return Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i) / 3);
                });
                string stats = $"Ground area m²: {area:0.00}\nEnabled MeshRenderers: {renderers.Length}\n" +
                    $"Authored mesh triangles before culling: {rawTriangles}\n" +
                    $"Enabled static colliders: {terrain.GetComponentsInChildren<Collider>().Count(collider => collider.enabled)}\n";
                File.WriteAllText(Path.Combine(folder, "geometrie.txt"), stats);
                Debug.Log($"[Zone 02 composition] {label}: {stats.Trim()}");
            }
            finally
            {
                target.position = originalPosition;
                Object.DestroyImmediate(camera.gameObject);
                if (opened) EditorSceneManager.CloseScene(zone, true);
            }
        }

        internal static double Area(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            double sum = 0;
            for (int i = 0; i < triangles.Length; i += 3)
                sum += Vector3.Cross(vertices[triangles[i + 1]] - vertices[triangles[i]],
                    vertices[triangles[i + 2]] - vertices[triangles[i]]).y * .5;
            return sum;
        }

        private static void WriteFrame(Camera camera, string folder, string name, int width, int height)
        {
            var previous = RenderTexture.active;
            var buffer = RenderTexture.GetTemporary(width, height, 24);
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = buffer;
                camera.aspect = width / (float)height;
                camera.Render();
                RenderTexture.active = buffer;
                shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(90));
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(buffer);
                Object.DestroyImmediate(shot);
            }
        }
    }
}
