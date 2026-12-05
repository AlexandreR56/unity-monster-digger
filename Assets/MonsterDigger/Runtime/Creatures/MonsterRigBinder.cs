using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class MonsterRigBinder : MonoBehaviour
    {
        [SerializeField] private SkinnedMeshRenderer[] slots = new SkinnedMeshRenderer[6];
        [SerializeField] private CreatureAnimationSet animations;
        private readonly BodyPartDefinition[] parts = new BodyPartDefinition[BodyPartInventory.SlotCount];
        private readonly GameObject[] accessories = new GameObject[BodyPartInventory.SlotCount];
        private readonly Dictionary<string, Transform> bonesByPath = new(StringComparer.Ordinal);

        internal BodyPartDefinition PartAt(AnatomicalSlot slot) => parts[(int)slot];

        internal CreatureMotion Motion => animations != null ? animations.Select(this) : new(CreatureGait.Light, 1f, 0f);

        public SkinnedMeshRenderer GetRenderer(AnatomicalSlot slot) => slots[(int)slot];

        public void SetPart(AnatomicalSlot slot, BodyPartDefinition part)
        {
            SkinnedMeshRenderer renderer = GetRenderer(slot);
            if (part == null)
            {
                UpdateAccessory(slot, null);
                renderer.enabled = false;
                renderer.sharedMesh = null;
                parts[(int)slot] = null;
                return;
            }
            if (part.Slot != slot || part.Mesh == null || part.BonePaths == null ||
                part.BonePaths.Length != part.Mesh.bindposeCount)
                throw new ArgumentException($"Invalid skin for slot {slot}.", nameof(part));

            var skinBones = new Transform[part.BonePaths.Length];
            for (int i = 0; i < skinBones.Length; i++)
                skinBones[i] = ResolveBone(part.BonePaths[i]);

            Transform root = ResolveBone(part.RootBonePath);
            // Unregister the current mesh before changing its palette. The GPU skinning
            // renderer can otherwise retain the previous vertex stream on a live swap.
            renderer.enabled = false;
            renderer.sharedMesh = null;
            renderer.rootBone = root;
            renderer.bones = skinBones;
            renderer.sharedMaterials = part.Materials;
            renderer.sharedMesh = part.Mesh;
            renderer.localBounds = part.LocalBounds;
            renderer.enabled = true;
            parts[(int)slot] = part;
            UpdateAccessory(slot, part);
        }

        private void UpdateAccessory(AnatomicalSlot slot, BodyPartDefinition part)
        {
            int index = (int)slot;
            if (accessories[index] != null)
            {
                accessories[index].SetActive(false);
                if (Application.isPlaying) Destroy(accessories[index]);
                else DestroyImmediate(accessories[index]);
                accessories[index] = null;
            }
            if (part == null || part.RigidAccessory == null) return;
            HumanBodyBones anchor = slot switch
            {
                AnatomicalSlot.Head => HumanBodyBones.Head,
                AnatomicalSlot.LeftArm => HumanBodyBones.LeftHand,
                AnatomicalSlot.RightArm => HumanBodyBones.RightHand,
                _ => HumanBodyBones.LastBone
            };
            if (anchor == HumanBodyBones.LastBone) return;
            Transform bone = GetComponent<Animator>().GetBoneTransform(anchor);
            if (bone == null) return;
            var instance = Instantiate(part.RigidAccessory, bone, false);
            instance.transform.SetLocalPositionAndRotation(part.AccessoryOffset, Quaternion.Euler(part.AccessoryAngles));
            instance.transform.localScale *= part.AccessoryScale;
            accessories[index] = instance;
        }

        private Transform ResolveBone(string path)
        {
            if (bonesByPath.TryGetValue(path, out Transform bone))
                return bone;
            bone = string.IsNullOrEmpty(path) ? transform : transform.Find(path);
            if (bone == null)
                throw new InvalidOperationException($"Rig {name} does not contain {path}.");
            bonesByPath.Add(path, bone);
            return bone;
        }
    }
}
