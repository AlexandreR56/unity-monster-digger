using System;
using System.Collections.Generic;
using System.Linq;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    public static class LaboratoryAuthoring
    {
        private const string Art = "Assets/MonsterDigger/Art/Laboratory";
        private const string PrefabPath = Art + "/Laboratory.prefab";
        private static readonly Vector3 Center = new Vector3(-5.55256f, 0f, 10.582f);

        [MenuItem("Tools/Monster Digger/Install exploration laboratory")]
        public static void Install()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != CemeteryGroundAuthoring.ScenePath || scene.isDirty)
                throw new InvalidOperationException("Open saved Main in Edit Mode.");

            var roots = scene.GetRootGameObjects();
            Transform player = roots.Single(go => go.name == "Gravedigger").transform;
            Transform terrace = roots.Single(go => go.name == "Cemetery Layout").transform
                .Find("Sector 1 - Entrance and Laboratory/Laboratory Terrace");
            if (terrace.Find("Laboratory") != null)
                return;
            var marker = roots.SingleOrDefault(go => go.name == "Cube" &&
                Vector2.Distance(new Vector2(go.transform.position.x, go.transform.position.z), new Vector2(Center.x, Center.z)) < .1f);
            var location = marker != null ? marker.transform.position : Center;
            var terrain = roots.Single(go => go.name == "Cemetery Ground").GetComponent<Terrain>();
            location.y = terrain.SampleHeight(location) + terrain.transform.position.y;

            GameObject prefab = BuildPrefab();
            GameObject laboratory = (GameObject)PrefabUtility.InstantiatePrefab(prefab, terrace);
            laboratory.transform.position = location;
            PrefabUtility.RecordPrefabInstancePropertyModifications(laboratory.transform);
            Undo.RegisterCreatedObjectUndo(laboratory, "Install exploration laboratory");
            var cutaway = Undo.AddComponent<LaboratoryCanopy>(laboratory);
            cutaway.Configure(player, laboratory.transform.Find("Canopy").GetComponent<Renderer>(),
                new Bounds(new Vector3(0f, .45f, -.18f), new Vector3(4.95f, 1.85f, 2.85f)));

            Transform deposit = terrace.Find("Laboratory Anchor");
            Move(deposit, location + new Vector3(1.05f, 0f, -1.75f));
            Transform[] posts = terrace.Cast<Transform>().Where(t => t.name == "stone-post").OrderBy(t => t.position.x).ToArray();
            Move(posts[0], location + new Vector3(-3.56f, 0f, 1.12f));
            Move(posts[1], location + new Vector3(3.56f, 0f, 1.12f));
            Move(terrace.Find("hanging-lantern"), posts[0].position + new Vector3(.21f, 1.08f, -.14f));
            Transform[] lamps = terrace.Cast<Transform>().Where(t => t.name == "gothic-lamppost").OrderBy(t => t.position.x).ToArray();
            Move(lamps[0], location + new Vector3(-3.75f, 0f, -2.35f));
            Move(lamps[1], location + new Vector3(3.75f, 0f, -2.35f));
            Move(terrace.Find("Lantern Light"), location + new Vector3(.21f, 1.73f, -.28f));
            if (marker != null)
                Undo.DestroyObjectImmediate(marker);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the exploration laboratory.");
            Selection.activeGameObject = laboratory;
            Debug.Log($"Laboratory installed at {location:F3} with three shared props and an assembly camera preview.");
        }

        private static GameObject BuildPrefab()
        {
            var laboratory = new GameObject("Laboratory");
            try
            {
                Transform root = laboratory.transform;
                var pavilion = Import("Pavilion", root, 15000);
                if (OpenSide(pavilion.Renderer) > 0)
                    pavilion.Model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Bounds source = pavilion.Renderer.bounds;
                FitAndGround(pavilion.Model.transform, pavilion.Renderer,
                    new Vector3(6.65f / source.size.x, 3.12f / source.size.y, 3.76f / source.size.z),
                    new Vector3(0f, -.106f, 0f));
                BakeCanopy(root, pavilion.Renderer);
                Object.DestroyImmediate(pavilion.Model);

                var bed = Import("ExperimentBed", root, 3000);
                var capsule = Import("LiquidCapsule", root, 3000);
                var tesla = Import("TeslaCoil", root, 2500);
                if (bed.Renderer.bounds.size.x > bed.Renderer.bounds.size.z)
                    bed.Model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                if (TopEnd(bed.Renderer) < 0)
                    bed.Model.transform.Rotate(0f, 180f, 0f, Space.Self);
                float bedScale = 2.05f / bed.Renderer.bounds.size.z;
                PlaceProp(bed.Model, bed.Renderer, "Experiment Bed", bedScale, new Vector3(.10f, 0f, -.10f));
                capsule.Model.transform.localRotation = Quaternion.Euler(0f, 165f, 0f);
                PlaceProp(capsule.Model, capsule.Renderer, "Liquid Capsule", 1.64f / capsule.Renderer.bounds.size.y,
                    new Vector3(1.09f, 0f, .88f));
                tesla.Model.transform.localRotation = Quaternion.Euler(0f, 205f, 0f);
                PlaceProp(tesla.Model, tesla.Renderer, "Tesla Coil", 1.22f / tesla.Renderer.bounds.size.y,
                    new Vector3(-.83f, 0f, .65f));

                Block(root, "Rear Curtain", new Vector3(0f, .72f, 1.50f), new Vector3(5.95f, 1.5f, .26f));
                Block(root, "Left Timber and Shelf", new Vector3(-2.61f, .72f, .39f), new Vector3(.74f, 1.5f, 2.45f));
                Block(root, "Right Timber", new Vector3(2.68f, .72f, .32f), new Vector3(.64f, 1.5f, 2.32f));
                Block(root, "Left Crate", new Vector3(-2.05f, .25f, -1.13f), new Vector3(.44f, .5f, .40f));
                Block(root, "Right Crate", new Vector3(2.18f, .25f, -1.18f), new Vector3(.49f, .5f, .43f));

                Transform assembly = CemeteryMapAuthoring.Group(root, "Assembly View");
                var camera = assembly.gameObject.AddComponent<Camera>();
                FrameAssembly(camera);
                OutlineLaboratoryMeshes(laboratory);

                return PrefabUtility.SaveAsPrefabAsset(laboratory, PrefabPath) ??
                    throw new InvalidOperationException("Could not save the laboratory prefab.");
            }
            finally { Object.DestroyImmediate(laboratory); }
        }

        internal static void RestrictPrefabOutlinesToModels()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (asset.GetComponent<Outline>() == null)
                return;
            GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Object.DestroyImmediate(contents.GetComponent<Outline>());
                OutlineLaboratoryMeshes(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        private static void OutlineLaboratoryMeshes(GameObject laboratory)
        {
            foreach (var renderer in laboratory.GetComponentsInChildren<MeshRenderer>(true))
                if (!renderer.TryGetComponent<Outline>(out _) && renderer.TryGetComponent<MeshFilter>(out var filter) &&
                    filter.sharedMesh != null && filter.sharedMesh.isReadable && filter.sharedMesh.normals.Length == filter.sharedMesh.vertexCount)
                    AddOutline(renderer.gameObject);
        }

        private static void FrameAssembly(Camera camera)
        {
            var position = new Vector3(.24f, 1.88f, -4.22f);
            camera.transform.SetLocalPositionAndRotation(position,
                Quaternion.LookRotation(new Vector3(.16f, .85f, .44f) - position));
            camera.enabled = false;
            camera.fieldOfView = 51f;
            camera.nearClipPlane = .12f;
            camera.farClipPlane = 24f;
        }

        private static (GameObject Model, MeshRenderer Renderer) Import(string folder, Transform parent, int limit)
        {
            string path = $"{Art}/{folder}";
            var modelImporter = AssetImporter.GetAtPath(path + "/Model.fbx") as ModelImporter;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "/BaseColor.png");
            if (modelImporter == null || texture == null)
                throw new InvalidOperationException($"Missing generated model or albedo for {folder}.");
            modelImporter.isReadable = true;
            modelImporter.importAnimation = false;
            modelImporter.importCameras = false;
            modelImporter.importLights = false;
            modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
            modelImporter.SaveAndReimport();

            string materialPath = path + "/Albedo.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = folder };
                material.SetTexture("_BaseMap", texture);
                material.SetFloat("_Smoothness", .15f);
                AssetDatabase.CreateAsset(material, materialPath);
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelImporter.assetPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            MeshRenderer renderer = model.GetComponentsInChildren<MeshRenderer>().Single();
            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            int triangles = mesh.triangles.Length / 3;
            if (triangles > limit)
                throw new InvalidOperationException($"{folder}: {triangles} triangles exceeds {limit}.");
            renderer.sharedMaterial = material;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            return (model, renderer);
        }

        private static void FitAndGround(Transform model, Renderer renderer, Vector3 scale, Vector3 position)
        {
            // The pavilion mesh is uniformly oriented or turned by 180 degrees.
            model.localScale = Vector3.Scale(model.localScale, scale);
            Bounds bounds = renderer.bounds;
            model.localPosition += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);
        }

        private static int OpenSide(MeshRenderer renderer)
        {
            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vertices = mesh.vertices.Select(vertex => renderer.transform.TransformPoint(vertex)).ToArray();
            Bounds bounds = renderer.bounds;
            float signedArea = 0f;
            int[] triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                Vector3 center = (a + b + c) / 3f - bounds.center;
                if (Mathf.Abs(center.x) < bounds.size.x * .32f && Mathf.Abs(center.y) < bounds.size.y * .18f &&
                    Mathf.Abs(center.z) > bounds.size.z * .18f)
                    signedArea += Mathf.Sign(center.z) * Mathf.Abs(Vector3.Cross(b - a, c - a).z);
            }
            return signedArea > 0f ? -1 : 1;
        }

        private static int TopEnd(MeshRenderer renderer)
        {
            Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Bounds bounds = renderer.bounds;
            float top = bounds.max.y - bounds.size.y * .12f;
            float end = mesh.vertices.Select(vertex => renderer.transform.TransformPoint(vertex))
                .Where(vertex => vertex.y >= top).Average(vertex => vertex.z);
            return end >= bounds.center.z ? 1 : -1;
        }

        private static void BakeCanopy(Transform root, MeshRenderer source)
        {
            Mesh original = source.GetComponent<MeshFilter>().sharedMesh;
            Matrix4x4 transform = root.worldToLocalMatrix * source.localToWorldMatrix;
            Matrix4x4 normalTransform = transform.inverse.transpose;
            Vector3[] vertices = original.vertices.Select(p => transform.MultiplyPoint3x4(p)).ToArray();
            Vector3[] normals = original.normals.Select(n => normalTransform.MultiplyVector(n).normalized).ToArray();
            Vector2[] uv = original.uv;
            int[] faces = original.triangles;
            Bounds bounds = source.bounds;
            var canopy = new List<int>();
            var structure = new List<int>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                Vector3 center = (vertices[faces[i]] + vertices[faces[i + 1]] + vertices[faces[i + 2]]) / 3f;
                float height = (center.y - bounds.min.y) / bounds.size.y;
                float depth = (center.z - bounds.min.z) / bounds.size.z;
                // Keep the tall awning and its hanging front hem together for the exploration cutaway.
                List<int> target = height > .638f || (height > .552f && depth < .37f) ? canopy : structure;
                target.Add(faces[i]);
                target.Add(faces[i + 1]);
                target.Add(faces[i + 2]);
            }
            SavePart(root, "Pavilion", structure, vertices, normals, uv, source.sharedMaterial);
            SavePart(root, "Canopy", canopy, vertices, normals, uv, source.sharedMaterial);
            Debug.Log($"Laboratory pavilion {structure.Count / 3} base + {canopy.Count / 3} canopy triangles.");
        }

        private static void SavePart(Transform root, string name, List<int> faces, Vector3[] originalVertices,
            Vector3[] originalNormals, Vector2[] originalUv, Material material)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var vertexIndices = new Dictionary<int, int>();
            var triangles = new List<int>(faces.Count);
            foreach (int source in faces)
            {
                if (!vertexIndices.TryGetValue(source, out int destination))
                {
                    destination = vertices.Count;
                    vertexIndices.Add(source, destination);
                    vertices.Add(originalVertices[source]);
                    normals.Add(originalNormals[source]);
                    uv.Add(originalUv[source]);
                }
                triangles.Add(destination);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            string path = $"{Art}/Pavilion/{name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
                AssetDatabase.CreateAsset(mesh, path);
            else
            {
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                mesh = existing;
            }
            Transform part = CemeteryMapAuthoring.Group(root, name);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void PlaceProp(GameObject model, MeshRenderer renderer, string name, float scale, Vector3 position)
        {
            FitAndGround(model.transform, renderer, Vector3.one * scale, position);
            model.name = name;
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);
            Bounds bounds = renderer.bounds;
            Block(model.transform.parent, name + " Collision", bounds.center,
                Vector3.Scale(bounds.size, new Vector3(.84f, 1f, .88f)));
        }

        private static void Block(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var block = CemeteryMapAuthoring.Group(parent, name);
            block.localPosition = center;
            block.gameObject.AddComponent<BoxCollider>().size = size;
        }

        private static void Move(Transform item, Vector3 position)
        {
            Undo.RecordObject(item, "Place around laboratory terrace");
            item.position = position;
            PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }

        private static void AddOutline(GameObject item)
        {
            var outline = item.AddComponent<Outline>();
            outline.OutlineMode = Outline.Mode.OutlineVisible;
            outline.OutlineWidth = 1.5f;
            outline.OutlineColor = new Color32(26, 16, 29, 255);
        }
    }
}
