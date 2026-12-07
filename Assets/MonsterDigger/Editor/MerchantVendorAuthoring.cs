using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static class MerchantVendorAuthoring
    {
        internal static GameObject Build(string folder, Material finish)
        {
            string path = folder + "MerchantGoblin.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.animationType != ModelImporterAnimationType.Human || !importer.isReadable)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = false;
                importer.importCameras = importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.isReadable = true;
                importer.SaveAndReimport();
            }

            var root = new GameObject("Merchant Goblin");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),
                    root.transform);
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
                var animator = model.GetComponentInChildren<Animator>();
                if (!animator.isHuman || !animator.avatar.isValid || skin == null || skin.bones.Length == 0)
                    throw new InvalidOperationException("The merchant requires a valid skinned Humanoid export.");
                skin.sharedMaterial = finish;
                var outline = skin.gameObject.AddComponent<Outline>();
                outline.OutlineWidth = 1.5f;
                outline.OutlineMode = Outline.Mode.OutlineVisible;
                outline.OutlineColor = new Color32(26, 16, 29, 255);
                animator.runtimeAnimatorController = Controller(folder);
                animator.applyRootMotion = false;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.keepAnimatorStateOnDisable = true;
                return PrefabUtility.SaveAsPrefabAsset(root, folder + "Merchant Goblin.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static AnimatorController Controller(string folder)
        {
            string path = folder + "Merchant Goblin.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller != null) return controller;

            string clips = folder + "Animations";
            AnimationClip idle = CreatureAnimationAuthoring.ImportClip(clips, "Neutral Idle", true);
            AnimationClip wave = CreatureAnimationAuthoring.ImportClip(clips, "Waving", false);
            AnimationClip dwarf = CreatureAnimationAuthoring.ImportClip(clips, "Dwarf Idle", false);
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var states = controller.layers[0].stateMachine;
            var idleState = states.AddState("Idle");
            idleState.motion = idle;
            states.defaultState = idleState;
            AddOneShot(states, idleState, "Greeting", wave);
            AddOneShot(states, idleState, "Dwarf", dwarf);
            return controller;
        }

        private static void AddOneShot(AnimatorStateMachine states, AnimatorState idle, string name, AnimationClip clip)
        {
            var state = states.AddState(name);
            state.motion = clip;
            var transition = state.AddTransition(idle);
            transition.hasExitTime = true;
            transition.exitTime = .96f;
            transition.hasFixedDuration = true;
            transition.duration = .15f;
        }
    }
}
