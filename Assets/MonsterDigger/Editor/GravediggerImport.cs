using System;
using System.Linq;
using Brototo.Movement;
using UnityEditor;
using UnityEngine;

namespace MonsterDigger.Foundation
{
    /// <summary>Replaces the visual on the existing player prefab, preserving scene overrides.</summary>
    public static class GravediggerImport
    {
        private const string Folder = "Assets/MonsterDigger/Art/Gravedigger";
        private const string ModelPath = Folder + "/Gravedigger.fbx";
        private const string TexturePath = Folder + "/GravediggerBaseColor.png";
        private const string MaterialPath = Folder + "/Gravedigger.mat";
        private const string InkMaterialPath = Folder + "/GravediggerInk.mat";

        [MenuItem("Tools/Monster Digger/Import gravedigger")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before replacing the character visual.");

            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            var textureImporter = AssetImporter.GetAtPath(TexturePath) as TextureImporter;
            if (importer == null || textureImporter == null)
                throw new InvalidOperationException("The gravedigger FBX and standalone base color are required.");

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = true; // QuickOutline prepares the skinned mesh's normal channel.
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();

            textureImporter.maxTextureSize = 1024;
            textureImporter.sRGBTexture = true;
            textureImporter.mipmapEnabled = true;
            textureImporter.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var modelAnimator = model.GetComponentInChildren<Animator>();
            var renderer = model.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
            if (modelAnimator == null || modelAnimator.avatar == null ||
                !modelAnimator.avatar.isValid || !modelAnimator.avatar.isHuman || renderer.bones.Length == 0)
                throw new InvalidOperationException("A valid Humanoid avatar and skinned mesh are required.");

            if (!renderer.sharedMaterials.Any(source => source != null && source.name == "GravediggerInk"))
                throw new InvalidOperationException("The exported skinned mesh requires a separate ink submesh.");
            var material = AuthorMaterial(MaterialPath, "Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", .12f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            var ink = AuthorMaterial(InkMaterialPath, "Universal Render Pipeline/Unlit");
            ink.SetColor("_BaseColor", new Color32(26, 16, 29, 255));
            EditorUtility.SetDirty(ink);
            var player = PrefabUtility.LoadPrefabContents(FoundationScene.PlayerPath);
            try
            {
                var previousAnimator = player.GetComponentInChildren<Animator>(true);
                var controller = previousAnimator != null ? previousAnimator.runtimeAnimatorController : null;
                var driver = player.GetComponent<PlayerAnimation>();
                var movement = player.GetComponent<PlayerMovement>();
                if (controller == null || driver == null || movement == null)
                    throw new InvalidOperationException("The current player requires a movement driver and animator controller.");

                Transform oldVisual = previousAnimator.transform;
                while (oldVisual.parent != player.transform)
                    oldVisual = oldVisual.parent;
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, player.transform);
                visual.name = "Gravedigger Visual";
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                visual.transform.localScale = Vector3.one;
                var animator = visual.GetComponentInChildren<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                var skin = visual.GetComponentInChildren<SkinnedMeshRenderer>();
                skin.sharedMaterials = skin.sharedMaterials
                    .Select(source => source != null && source.name == "GravediggerInk" ? ink : material).ToArray();
                var outline = skin.gameObject.AddComponent<Outline>();
                outline.OutlineMode = Outline.Mode.OutlineVisible;
                outline.OutlineColor = new Color32(26, 16, 29, 255);
                outline.OutlineWidth = 1.5f;
                driver.Configure(movement, animator);
                var feet = player.GetComponent<GravediggerFootAlignment>();
                if (feet == null)
                    feet = player.AddComponent<GravediggerFootAlignment>();
                feet.Configure(movement, animator);
                UnityEngine.Object.DestroyImmediate(oldVisual.gameObject);
                PrefabUtility.SaveAsPrefabAsset(player, FoundationScene.PlayerPath, out bool saved);
                if (!saved) throw new InvalidOperationException("Could not save the player prefab.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Monster Digger] Gravedigger visual installed on Foundation player. The existing movement and controller are wired to the new Humanoid avatar.");
        }

        private static Material AuthorMaterial(string path, string shaderName)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Could not find " + shaderName);
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
