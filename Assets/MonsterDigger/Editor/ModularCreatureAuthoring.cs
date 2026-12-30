using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MonsterDigger.Creatures;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    public static class ModularCreatureAuthoring
    {
        private const string Folder = "Assets/MonsterDigger/Art/Creatures";
        private const string Model = Folder + "/MonsterDiggerHumanoid.fbx";
        private const string ExtendedModel = Folder + "/MonsterDiggerExtendedSkins.fbx";
        private const string GothicModel = Folder + "/GothicSkeletonSkins.fbx";
        private const string RigPrefab = Folder + "/MonsterDiggerRig.prefab";
        private const string Clips = "Assets/MonsterDigger/Art/ReferenceHumanoid/Animations/";
        private static readonly AnatomicalSlot[] Slots = (AnatomicalSlot[])Enum.GetValues(typeof(AnatomicalSlot));
        private static readonly string[] ExtendedFamilies = { "Mummy", "Golem", "Demon", "Werewolf" };
        internal static readonly string[] GothicFamilies = { "VioletSkeletonWarrior", "SkeletonPirate" };

        private static List<BodyPartDefinition> InstalledParts() => AssetDatabase.FindAssets("t:BodyPartDefinition", new[] { Folder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToList();

        [MenuItem("Tools/Monster Digger/Validate installed creature skins")]
        private static void ValidateInstalled()
        {
            var parts = InstalledParts();
            var preview = EditorSceneManager.NewPreviewScene();
            var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefab));
            SceneManager.MoveGameObjectToScene(instance, preview);
            try
            {
                var binder = instance.GetComponent<MonsterRigBinder>();
                foreach (var part in parts)
                {
                    binder.SetPart(part.Slot, part);
                    VerifySkin(binder.GetRenderer(part.Slot), part.Slot, verifyWeights: true);
                    binder.SetPart(part.Slot, null);
                }
                VerifyAnimation(instance, binder, parts);
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }

        [MenuItem("Tools/Monster Digger/Import modular creature rig")]
        public static void Import() => ImportSkins(Model);

        [MenuItem("Tools/Monster Digger/Integrate additional creature families")]
        public static void IntegrateAdditionalFamilies()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the creature importer in Edit Mode.");
            ImportSkins(ExtendedModel, ExtendedFamilies);
            ValidateInstalled();
            LaboratoryAssemblyAuthoring.InstallAdditionalFinds(InstalledParts().Where(part => part.Family != "Azrak").ToArray(), ExtendedFamilies);
        }

        internal static BodyPartDefinition[] InstallZone02Skins()
        {
            foreach (string family in GothicFamilies)
            {
                var texture = (TextureImporter)AssetImporter.GetAtPath($"{Folder}/{family}BaseColor.png");
                if (texture.maxTextureSize != 1024)
                {
                    texture.maxTextureSize = 1024;
                    texture.SaveAndReimport();
                }
            }
            ImportSkins(GothicModel, GothicFamilies);
            ValidateInstalled();
            return InstalledParts().Where(part => GothicFamilies.Contains(part.Family)).ToArray();
        }

        internal static void InstallInfernalSkins()
        {
            ImportSkins(Folder + "/InfernalSkins.fbx", new[] { "Ashborn", "InfernalGuard", "Azrak" });
            ValidateInstalled();
        }

        private static void ImportSkins(string path, string[] additionalFamilies = null)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter ??
                throw new InvalidOperationException("Missing modular Humanoid FBX.");
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.isReadable = true;
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var sandbox = EditorSceneManager.NewPreviewScene();
            var instance = Object.Instantiate(model);
            SceneManager.MoveGameObjectToScene(instance, sandbox);
            try
            {
                var avatar = instance.GetComponent<Animator>()?.avatar;
                if (avatar == null || !avatar.isValid || !avatar.isHuman)
                    throw new InvalidOperationException("The shared rig must import a valid Humanoid Avatar.");
                var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
                if (skins.Length == 0)
                    throw new InvalidOperationException("The shared export contains no anatomical skins.");

                var mask = SharedMaterial("CreatureMask", "Monster Digger/Creature Mask");
                var ink = SharedMaterial("CreatureOutline", "Monster Digger/Creature Outline");
                ink.SetColor("_OutlineColor", Color.black);
                ink.SetFloat("_OutlineWidth", 1.8f);
                EditorUtility.SetDirty(ink);

                var palettes = new Dictionary<string, Material[]>();
                var parts = new List<BodyPartDefinition>();
                var skinFrame = instance.transform.worldToLocalMatrix * skins[0].transform.localToWorldMatrix;
                foreach (var skin in skins)
                {
                    if (!SameMatrix(skinFrame, instance.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix))
                        throw new InvalidOperationException($"{skin.name} uses a different skin space.");
                    string[] name = skin.name.Split('_');
                    if (name.Length != 2 || !Enum.TryParse(name[1], out AnatomicalSlot slot) || !Slots.Contains(slot))
                        throw new InvalidOperationException($"Expected Family_Slot, got {skin.name}.");

                    if (!palettes.TryGetValue(name[0], out Material[] materials))
                    {
                        var surface = SharedMaterial(name[0], "Monster Digger/Creature Surface");
                        var color = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name[0]}BaseColor.png");
                        if (color == null)
                            throw new InvalidOperationException($"Missing albedo for {name[0]}.");
                        surface.SetTexture("_BaseMap", color);
                        CemeteryNightLightingAuthoring.ConfigureMaskedEmission(surface, color, new Color(.007f, .006f, .005f));
                        surface.SetFloat("_Smoothness", .12f);
                        EditorUtility.SetDirty(surface);
                        materials = new[] { surface, mask, ink };
                        palettes.Add(name[0], materials);
                    }
                    if (skin.sharedMesh.subMeshCount != 1)
                        throw new InvalidOperationException($"Expected one material slot on {skin.name}.");
                    VerifySkin(skin, slot, verifyWeights: true);
                    parts.Add(SavePart(instance.transform, skin, name[0], slot, materials));
                }

                foreach (var family in parts.GroupBy(part => part.Family))
                    if (family.Count() != Slots.Length || family.Select(part => part.Slot).Distinct().Count() != Slots.Length)
                        throw new InvalidOperationException($"Incomplete or duplicate slots in {family.Key}.");

                if (additionalFamilies != null)
                {
                    if (parts.Count != additionalFamilies.Length * Slots.Length ||
                        parts.Any(part => !additionalFamilies.Contains(part.Family)))
                        throw new InvalidOperationException("The additional skin export contains unexpected families.");
                    AssetDatabase.SaveAssets();
                    return;
                }

                foreach (var skin in skins)
                {
                    if (skin.transform.childCount == 0 && skin.transform != instance.transform)
                        Object.DestroyImmediate(skin.gameObject);
                    else
                        Object.DestroyImmediate(skin);
                }

                var binder = instance.AddComponent<MonsterRigBinder>();
                var data = new SerializedObject(binder);
                var animations = AssetDatabase.LoadAssetAtPath<CreatureAnimationSet>(CreatureAnimationAuthoring.CatalogPath);
                if (animations != null)
                {
                    data.FindProperty("animations").objectReferenceValue = animations;
                    instance.GetComponent<Animator>().applyRootMotion = false;
                }
                var slots = data.FindProperty("slots");
                foreach (AnatomicalSlot slot in Slots)
                {
                    var node = new GameObject(slot.ToString());
                    node.transform.SetParent(instance.transform, false);
                    node.transform.SetLocalPositionAndRotation(skinFrame.GetPosition(), skinFrame.rotation);
                    node.transform.localScale = skinFrame.lossyScale;
                    var renderer = node.AddComponent<SkinnedMeshRenderer>();
                    renderer.enabled = false;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    slots.GetArrayElementAtIndex((int)slot).objectReferenceValue = renderer;
                }
                data.ApplyModifiedPropertiesWithoutUndo();

                foreach (var part in parts)
                {
                    binder.SetPart(part.Slot, part);
                    VerifySkin(binder.GetRenderer(part.Slot), part.Slot, verifyWeights: false);
                    binder.SetPart(part.Slot, null);
                }

                instance.name = "MonsterDiggerRig";
                PrefabUtility.SaveAsPrefabAsset(instance, RigPrefab);
                VerifyAnimation(instance, binder, parts);
                AssetDatabase.SaveAssets();
            }
            finally { EditorSceneManager.ClosePreviewScene(sandbox); }
        }

        private static Material SharedMaterial(string name, string shaderName)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static BodyPartDefinition SavePart(Transform root, SkinnedMeshRenderer skin, string family, AnatomicalSlot slot,
            Material[] palette)
        {
            string path = $"{Folder}/{family}_{slot}.asset";
            var part = AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(path);
            bool isNew = part == null;
            if (isNew)
            {
                part = ScriptableObject.CreateInstance<BodyPartDefinition>();
                AssetDatabase.CreateAsset(part, path);
            }
            var data = new SerializedObject(part);
            data.FindProperty("definitionId").stringValue = $"{family.ToLowerInvariant()}.{slot.ToString().ToLowerInvariant()}";
            data.FindProperty("displayName").stringValue = $"{family} {ObjectNames.NicifyVariableName(slot.ToString())}";
            data.FindProperty("family").stringValue = family;
            data.FindProperty("slot").enumValueIndex = (int)slot;
            data.FindProperty("icon").objectReferenceValue = ImportIcon(family, slot);
            data.FindProperty("mesh").objectReferenceValue = skin.sharedMesh;
            data.FindProperty("rootBonePath").stringValue = AnimationUtility.CalculateTransformPath(skin.rootBone, root);
            data.FindProperty("localBounds").boundsValue = skin.localBounds;
            var materials = data.FindProperty("materials");
            materials.arraySize = palette.Length;
            for (int i = 0; i < palette.Length; i++)
                materials.GetArrayElementAtIndex(i).objectReferenceValue = palette[i];
            var paths = data.FindProperty("bonePaths");
            paths.arraySize = skin.bones.Length;
            for (int i = 0; i < skin.bones.Length; i++)
                paths.GetArrayElementAtIndex(i).stringValue = AnimationUtility.CalculateTransformPath(skin.bones[i], root);
            if (isNew)
            {
                bool heavy = family is "Frankenstein" or "Golem" or "InfernalGuard" or "Azrak";
                bool arm = slot == AnatomicalSlot.LeftArm || slot == AnatomicalSlot.RightArm;
                bool leg = slot == AnatomicalSlot.LeftLeg || slot == AnatomicalSlot.RightLeg;
                data.FindProperty("power").intValue = arm ? (heavy ? 7 : 4) : 1;
                data.FindProperty("health").intValue = slot == AnatomicalSlot.Torso ? (heavy ? 24 : 16) : (heavy ? 5 : 3);
                data.FindProperty("speed").intValue = leg ? (heavy ? 3 : 6) : 1;
                data.FindProperty("recycleValue").intValue = 1;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            return part;
        }

        private static Sprite ImportIcon(string family, AnatomicalSlot slot)
        {
            string path = $"{Folder}/Icons/{family}_{slot}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter ??
                throw new InvalidOperationException($"Missing anatomy icon {path}.");
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void VerifySkin(SkinnedMeshRenderer skin, AnatomicalSlot slot, bool verifyWeights)
        {
            var mesh = skin.sharedMesh;
            var rest = mesh.bindposes;
            var bones = skin.bones;
            if (bones.Length == 0 || rest.Length != bones.Length || skin.rootBone == null ||
                skin.localToWorldMatrix.determinant <= 0)
                throw new InvalidOperationException($"{skin.name} has an invalid bone palette.");
            for (int i = 0; i < rest.Length; i++)
            {
                if (!bones[i] || !SameMatrix(rest[i], bones[i].worldToLocalMatrix * skin.localToWorldMatrix))
                    throw new InvalidOperationException($"{skin.name} bind pose differs on {bones[i]}.");
            }
            if (!verifyWeights)
                return;
            var counts = mesh.GetBonesPerVertex();
            var weights = mesh.GetAllBoneWeights();
            int cursor = 0;
            if (counts.Length != mesh.vertexCount)
                throw new InvalidOperationException($"{skin.name} has missing skin weights.");
            foreach (int count in counts)
            {
                if (count < 1 || count > 4)
                    throw new InvalidOperationException($"{skin.name} must use one to four influences.");
                float total = 0;
                for (int i = 0; i < count; i++)
                {
                    var weight = weights[cursor++];
                    if (weight.boneIndex < 0 || weight.boneIndex >= bones.Length || !(weight.weight > 0))
                        throw new InvalidOperationException($"{skin.name} has an invalid bone index or value.");
                    if (!AnatomicalInfluence(slot, bones[weight.boneIndex].name))
                        throw new InvalidOperationException($"{skin.name} has a weight from {bones[weight.boneIndex].name} outside {slot}.");
                    total += weight.weight;
                }
                if (Mathf.Abs(1 - total) > .002f)
                    throw new InvalidOperationException($"{skin.name} has a vertex with incomplete weights.");
            }
        }

        private static bool AnatomicalInfluence(AnatomicalSlot slot, string bone)
        {
            if (slot == AnatomicalSlot.Head)
                return bone is "head.x" or "neck.x" || bone.StartsWith("c_skull_", StringComparison.Ordinal);
            if (slot == AnatomicalSlot.Torso)
                return bone is "root.x" or "neck.x" || bone.StartsWith("spine_", StringComparison.Ordinal) ||
                    bone.StartsWith("shoulder.", StringComparison.Ordinal);
            bool leg = slot is AnatomicalSlot.LeftLeg or AnatomicalSlot.RightLeg;
            if (leg && bone == "root.x")
                return true;
            string side = slot is AnatomicalSlot.LeftLeg or AnatomicalSlot.LeftArm ? ".l" : ".r";
            if (!bone.EndsWith(side, StringComparison.Ordinal))
                return false;
            return (leg ? LegBones : ArmBones).Any(prefix => bone.StartsWith(prefix, StringComparison.Ordinal));
        }

        private static readonly string[] LegBones = { "thigh", "leg_", "foot", "toes", "c_toes" };
        private static readonly string[] ArmBones = { "shoulder", "arm_", "forearm_", "c_arm_twist_",
            "hand", "thumb", "c_thumb", "index", "middle", "ring", "pinky", "c_index", "c_middle", "c_ring", "c_pinky" };

        private static bool SameMatrix(Matrix4x4 a, Matrix4x4 b)
        {
            for (int i = 0; i < 16; i++)
                if (!float.IsFinite(a[i]) || !float.IsFinite(b[i]) || Mathf.Abs(a[i] - b[i]) > .002f)
                    return false;
            return true;
        }

        private static void VerifyAnimation(GameObject instance, MonsterRigBinder binder, List<BodyPartDefinition> parts)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(Clips + "DwarfWalk.fbx").OfType<AnimationClip>()
                .First(asset => asset.humanMotion && !asset.name.StartsWith("__preview__", StringComparison.Ordinal));
            var root = instance.GetComponent<Animator>();
            if (!root.avatar.isHuman || instance.GetComponentsInChildren<Animator>().Length != 1)
                throw new InvalidOperationException("Expected one rig and Animator per assembly.");
            var thigh = root.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            var leftFoot = root.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = root.GetBoneTransform(HumanBodyBones.RightFoot);
            var leftSoleFrame = FootYaw.SoleFrame(instance.transform, leftFoot, root.GetBoneTransform(HumanBodyBones.LeftToes));
            var rightSoleFrame = FootYaw.SoleFrame(instance.transform, rightFoot, root.GetBoneTransform(HumanBodyBones.RightToes));
            root.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            root.Rebind();
            var graph = PlayableGraph.Create("Modular rig validation");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var output = AnimationPlayableOutput.Create(graph, "Humanoid", root);
            var animation = AnimationClipPlayable.Create(graph, clip);
            animation.SetSpeed(0);
            output.SetSourcePlayable(animation);
            graph.Play();
            var sampled = new Mesh();
            int checks = 0;
            float widestYaw = 0f, correctedYaw = 0f;
            bool motionDetected = false;
            try
            {
                for (int sample = 0; sample < 24; sample++)
                {
                    animation.SetTime(clip.length * sample / 24.0);
                    graph.Evaluate(.001f);
                    MeasureFoot(leftFoot, leftSoleFrame);
                    MeasureFoot(rightFoot, rightSoleFrame);
                }
                // A dash leaves the slot empty. Each letter selects a family.
                string[] families = { "Skeleton", "Frankenstein", "Mummy", "Golem", "Demon", "Werewolf", "Ashborn", "InfernalGuard", "Azrak" };
                const string familyKeys = "SFMGDWAIZ";
                var installed = parts.Select(part => part.Family).ToHashSet();
                foreach (string composition in new[] { "SSSSSS", "FFFFFF", "FFFFSS", "SSSSFF", "SSFSSF", "FFF-F-", "SSFSFF",
                    "MMMMMM", "GGGGGG", "DDDDDD", "WWWWWW", "WMGDFM", "GDW-S-", "WDGM--", "AAAAAA", "IIIIII", "ZZZZZZ", "AIAIAI", "IAIAIA", "ASFGDI", "IWMDAA", "IAAI--" })
                {
                    if (composition.Any(key => key != '-' && !installed.Contains(families[familyKeys.IndexOf(key)])))
                        continue;
                    foreach (var slot in Slots)
                    {
                        char entry = composition[(int)slot];
                        binder.SetPart(slot, entry == '-' ? null : parts.Single(part => part.Slot == slot &&
                            part.name == $"{families[familyKeys.IndexOf(entry)]}_{slot}"));
                    }
                    Quaternion firstPose = Quaternion.identity;
                    foreach (float t in new[] { 0f, .25f, .50f, .75f })
                    {
                        animation.SetTime(clip.length * t);
                        graph.Evaluate(.001f);
                        if (composition[4] != '-' && composition[5] != '-')
                        {
                            FootYaw.Limit(instance.transform, leftFoot, leftSoleFrame, 12f, 1f);
                            FootYaw.Limit(instance.transform, rightFoot, rightSoleFrame, 12f, 1f);
                        }
                        if (t == 0f)
                            firstPose = thigh.localRotation;
                        else if (Quaternion.Angle(firstPose, thigh.localRotation) > .1f)
                            motionDetected = true;
                        foreach (var slot in Slots)
                        {
                            var renderer = binder.GetRenderer(slot);
                            if (!renderer.enabled)
                                continue;
                            renderer.BakeMesh(sampled);
                            if (sampled.vertexCount == 0 || !sampled.vertices.All(p =>
                                float.IsFinite(p.x) && float.IsFinite(p.y) && float.IsFinite(p.z)))
                                throw new InvalidOperationException($"Invalid animated skin for {slot}.");
                            VerifyEdgeLengths(renderer.sharedMesh, sampled, composition + " " + slot);
                            checks++;
                        }
                    }
                }
            }
            finally
            {
                graph.Destroy();
                Object.DestroyImmediate(sampled);
            }
            if (!motionDetected)
                throw new InvalidOperationException("The retargeted walk did not animate the left thigh.");
            Directory.CreateDirectory("Temp-agent/CreatureReview");
            string message = $"Verified {parts.Count} bind poses and weight sets, one Humanoid Avatar and Animator, " +
                $"and {checks} animated skin samples across complete, mixed and partial creatures. " +
                $"Walking foot yaw peak: {widestYaw:F1}° before, {correctedYaw:F1}° after over 48 foot samples.";
            File.WriteAllText("Temp-agent/CreatureReview/unity-rig.txt", message);
            Debug.Log(message);

            void MeasureFoot(Transform foot, Quaternion sole)
            {
                widestYaw = Mathf.Max(widestYaw, Mathf.Abs(FootYaw.Measure(instance.transform, foot, sole)));
                FootYaw.Limit(instance.transform, foot, sole, 12f, 1f);
                correctedYaw = Mathf.Max(correctedYaw, Mathf.Abs(FootYaw.Measure(instance.transform, foot, sole)));
                if (correctedYaw > 12.05f)
                    throw new InvalidOperationException("The retargeted walk exceeded its foot yaw limit.");
            }
        }

        private static void VerifyEdgeLengths(Mesh rest, Mesh pose, string label)
        {
            Vector3[] original = rest.vertices, deformed = pose.vertices;
            int[] triangles = rest.triangles;
            for (int i = 0; i < triangles.Length; i++)
            {
                int a = triangles[i], b = triangles[i % 3 == 2 ? i - 2 : i + 1];
                float limit = .08f + 2.5f * Vector3.Distance(original[a], original[b]);
                if ((deformed[a] - deformed[b]).sqrMagnitude > limit * limit)
                    throw new InvalidOperationException($"{label} has a stretched edge ({a}, {b}).");
            }
        }
    }
}
