using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class MerchantPlayerEquipmentAuthoring
    {
        private const string Player = "Assets/MonsterDigger/Art/Gravedigger/Gravedigger.fbx";
        private const string Selection = "Assets/MonsterDigger/Editor/Merchant/PlayerEquipmentUV.png";

        internal static (Renderer Bag, Renderer Boots) Apply(GravediggerExploration exploration,
            SerializedProperty bag, SerializedProperty boots, Transform showcase, string art)
        {
            using var state = new SerializedObject(exploration);
            var player = (Component)state.FindProperty("player").objectReferenceValue;
            var renderer = player.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .OrderByDescending(candidate => candidate.sharedMesh.vertexCount).First();
            Mesh original = AssetDatabase.LoadAllAssetsAtPath(Player).OfType<Mesh>()
                .Single(mesh => mesh.name == "GravediggerMesh");
            Material baseMaterial = renderer.sharedMaterials[0];
            int bodyIndex = Enumerable.Range(0, original.subMeshCount)
                .OrderByDescending(index => original.GetIndexCount(index)).First();
            int[][] faces = SplitFaces(original, bodyIndex);
            var preserved = Enumerable.Range(0, original.subMeshCount).Where(index => index != bodyIndex).ToArray();
            var sourceRenderer = PrefabUtility.GetCorrespondingObjectFromSource(renderer);
            var sourceMaterials = sourceRenderer.sharedMaterials;
            if (sourceMaterials.Length != original.subMeshCount)
                throw new InvalidOperationException("The player's original material slots could not be preserved.");
            var mesh = Object.Instantiate(original);
            mesh.name = "Gravedigger with equipment materials";
            mesh.subMeshCount = faces.Length + preserved.Length;
            for (int i = 0; i < faces.Length; i++)
                mesh.SetTriangles(faces[i], i, false);
            for (int i = 0; i < preserved.Length; i++)
                mesh.SetTriangles(original.GetTriangles(preserved[i]), faces.Length + i, false);
            renderer.sharedMesh = SaveMesh(mesh, art + "Gravedigger equipment mesh.asset");
            renderer.sharedMaterials = new[] { baseMaterial, baseMaterial, baseMaterial }
                .Concat(preserved.Select(index => sourceMaterials[index])).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            state.FindProperty("equipmentRenderer").objectReferenceValue = renderer;
            state.ApplyModifiedPropertiesWithoutUndo();

            MerchantAuthoring.BindMaterials(bag, baseMaterial, "PlayerEquipment");
            MerchantAuthoring.BindMaterials(boots, baseMaterial, "PlayerEquipment");

            return (
                Preview(showcase, original, faces[1], baseMaterial, art, "Bag", .58f, 180f),
                Preview(showcase, original, faces[2], baseMaterial, art, "Boots", .43f, -23f)
            );
        }

        private static int[][] SplitFaces(Mesh original, int bodyIndex)
        {
            var mask = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!ImageConversion.LoadImage(mask, File.ReadAllBytes(Selection)))
                    throw new InvalidOperationException("The equipment UV selection could not be decoded.");
                var faces = new[] { new List<int>(), new List<int>(), new List<int>() };
                Vector2[] uv = original.uv;
                int[] triangles = original.GetTriangles(bodyIndex);
                Color32[] pixels = mask.GetPixels32();
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector2 center = (uv[triangles[i]] + uv[triangles[i + 1]] + uv[triangles[i + 2]]) / 3;
                    int x = Mathf.Clamp(Mathf.RoundToInt(center.x * (mask.width - 1)), 0, mask.width - 1);
                    int y = Mathf.Clamp(Mathf.RoundToInt(center.y * (mask.height - 1)), 0, mask.height - 1);
                    Color32 selection = pixels[y * mask.width + x];
                    var list = faces[selection.r > 128 ? 1 : selection.g > 128 ? 2 : 0];
                    list.Add(triangles[i]);
                    list.Add(triangles[i + 1]);
                    list.Add(triangles[i + 2]);
                }

                if (faces[1].Count / 3 is < 760 or > 840 || faces[2].Count / 3 is < 550 or > 620)
                    throw new InvalidOperationException($"Equipment UV selection no longer fits {original.name} " +
                        $"(bag {faces[1].Count / 3}, boots {faces[2].Count / 3}).");
                return faces.Select(region => region.ToArray()).ToArray();
            }
            finally
            {
                Object.DestroyImmediate(mask);
            }
        }

        private static Renderer Preview(Transform parent, Mesh original, int[] faces, Material material,
            string art, string name, float height, float angle)
        {
            var remapped = new Dictionary<int, int>();
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var coordinates = new List<Vector2>();
            Vector3[] source = original.vertices;
            Vector3[] sourceNormals = original.normals;
            Vector2[] uv = original.uv;
            var indices = new int[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                int index = faces[i];
                if (!remapped.TryGetValue(index, out int replacement))
                {
                    replacement = positions.Count;
                    remapped.Add(index, replacement);
                    positions.Add(source[index]);
                    normals.Add(sourceNormals[index]);
                    coordinates.Add(uv[index]);
                }
                indices[i] = replacement;
            }
            var mesh = new Mesh { name = name + " preview" };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, coordinates);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();

            var holder = new GameObject(name + " preview").transform;
            holder.SetParent(parent, false);
            holder.localRotation = Quaternion.Euler(0, angle, 0);
            var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(holder, false);
            float scale = height / Mathf.Max(.01f, mesh.bounds.size.y);
            item.transform.localScale = Vector3.one * scale;
            item.transform.localPosition = -mesh.bounds.center * scale;
            item.GetComponent<MeshFilter>().sharedMesh = SaveMesh(mesh, art + name + " Preview.asset");
            var renderer = item.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            var outline = item.AddComponent<Outline>();
            outline.OutlineWidth = 1.5f;
            outline.OutlineMode = Outline.Mode.OutlineVisible;
            outline.OutlineColor = new Color32(26, 16, 29, 255);
            holder.gameObject.SetActive(false);
            return renderer;
        }

        private static Mesh SaveMesh(Mesh source, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(source, path);
                return source;
            }
            EditorUtility.CopySerialized(source, existing);
            Object.DestroyImmediate(source);
            return existing;
        }
    }
}
