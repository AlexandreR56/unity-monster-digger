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

        internal static void Apply(GravediggerExploration exploration,
            SerializedProperty bag, SerializedProperty boots, string art)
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
