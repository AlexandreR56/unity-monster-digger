using System;
using System.IO;
using System.Linq;
using MonsterDigger.Creatures;
using UnityEditor;
using UnityEngine;

namespace MonsterDigger.Editor
{
    public static class CreatureAnimationAuthoring
    {
        private const string Folder = "Assets/MonsterDigger/Art/Creatures/Animations";
        internal const string CatalogPath = Folder + "/CreatureAnimationSet.asset";
        private const string RigPath = "Assets/MonsterDigger/Art/Creatures/MonsterDiggerRig.prefab";

        [MenuItem("Tools/Monster Digger/Import creature animations")]
        public static void Import()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Import the creature animations in Edit Mode.");

            var loops = new[] { "Running", "Zombie Run", "Mutant Run", "Running Crawl", "Zombie Idle", "Zombie Crawl" };
            var gestures = new[] { "Zombie Scream", "Mutant Roaring", "Kicking", "Punching", "Stabbing", "Zombie Attack" };
            var imported = loops.Concat(gestures).ToDictionary(name => name, name => ImportClip(name, loops.Contains(name)));
            var catalog = AssetDatabase.LoadAssetAtPath<CreatureAnimationSet>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CreatureAnimationSet>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            using (var fields = new SerializedObject(catalog))
            {
                foreach (var (field, clip) in new[]
                {
                    ("lightRun", "Running"), ("zombieRun", "Zombie Run"), ("mutantRun", "Mutant Run"),
                    ("runningCrawl", "Running Crawl"), ("zombieIdle", "Zombie Idle"), ("zombieCrawl", "Zombie Crawl"),
                    ("zombieScream", "Zombie Scream"), ("mutantRoar", "Mutant Roaring")
                })
                    fields.FindProperty(field).objectReferenceValue = imported[clip];
                fields.ApplyModifiedPropertiesWithoutUndo();
            }

            using (var contents = new PrefabUtility.EditPrefabContentsScope(RigPath))
            using (var fields = new SerializedObject(contents.prefabContentsRoot.GetComponent<MonsterRigBinder>()))
            {
                fields.FindProperty("animations").objectReferenceValue = catalog;
                fields.ApplyModifiedPropertiesWithoutUndo();
                contents.prefabContentsRoot.GetComponent<Animator>().applyRootMotion = false;
            }
            AssetDatabase.SaveAssets();
            string report = string.Join("\n", imported.Select(item =>
                $"{item.Key}: {item.Value.length:F2}s, {item.Value.frameRate:F0} fps, loop={item.Value.isLooping}"));
            Directory.CreateDirectory("Temp-agent/CreatureAnimations");
            File.WriteAllText("Temp-agent/CreatureAnimations/import.txt", report);
            Debug.Log($"Imported {imported.Count} humanoid creature clips.\n{report}");
        }

        private static AnimationClip ImportClip(string name, bool loop) => ImportClip(Folder, name, loop);

        internal static AnimationClip ImportClip(string folder, string name, bool loop)
        {
            string path = $"{folder}/{name}.fbx";
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                throw new InvalidOperationException($"Missing FBX for {name}.");

            if (importer.animationType != ModelImporterAnimationType.Human ||
                importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importCameras = importer.importLights = false;
                importer.SaveAndReimport();
            }

            var settings = importer.clipAnimations;
            if (settings.Length == 0)
                settings = importer.defaultClipAnimations;
            if (settings.Length != 1)
                throw new InvalidOperationException($"Expected one FBX take for {name}, found {settings.Length}.");
            var take = settings[0];
            bool reimport = take.name != name || take.loopTime != loop || take.loopPose != loop ||
                !take.lockRootRotation || !take.lockRootHeightY || !take.lockRootPositionXZ ||
                !take.keepOriginalOrientation || !take.keepOriginalPositionY || take.keepOriginalPositionXZ;
            take.name = name;
            take.loopTime = loop;
            take.loopPose = loop;
            take.lockRootRotation = take.lockRootHeightY = take.lockRootPositionXZ = true;
            take.keepOriginalOrientation = true;
            take.keepOriginalPositionY = true;
            take.keepOriginalPositionXZ = false;
            if (reimport)
            {
                importer.clipAnimations = settings;
                importer.SaveAndReimport();
            }

            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            var avatar = assets.OfType<Avatar>().SingleOrDefault();
            var clip = assets.OfType<AnimationClip>().SingleOrDefault(candidate => candidate.name == name);
            if (avatar == null || !avatar.isValid || !avatar.isHuman || clip == null || !clip.humanMotion ||
                clip.length <= 0f || clip.isLooping != loop)
                throw new InvalidOperationException($"{name} did not import as a valid Humanoid clip.");
            return clip;
        }
    }
}
