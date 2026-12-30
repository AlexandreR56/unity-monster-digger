using System;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    public enum AnatomicalSlot { Head, Torso, LeftArm, RightArm, LeftLeg, RightLeg }
    public enum PartRarity { Common, Uncommon, Rare, Epic, Legendary }

    [CreateAssetMenu(menuName = "Monster Digger/Body Part")]
    public sealed class BodyPartDefinition : ScriptableObject
    {
        [SerializeField] private string definitionId;
        [SerializeField] private string displayName;
        [SerializeField] private string family;
        [SerializeField] private AnatomicalSlot slot;
        [SerializeField] private PartRarity rarity;
        [SerializeField] private Sprite icon;
        [SerializeField, Min(0)] private int power;
        [SerializeField, Min(0)] private int health;
        [SerializeField, Min(0)] private int speed;
        [SerializeField] private string[] abilityIds = Array.Empty<string>();
        [SerializeField, Min(0)] private int recycleValue;
        [SerializeField] private GameObject rigidAccessory;
        [SerializeField] private Vector3 accessoryOffset;
        [SerializeField] private Vector3 accessoryAngles;
        [SerializeField, Min(.01f)] private float accessoryScale = 1f;
        [SerializeField, Min(0f)] private float shotRange;
        [SerializeField, Range(.55f, 1.8f)] private float strikeDelay = 1f;
        [SerializeField, Range(0f, .65f)] private float shieldReduction;
        [SerializeField] private Mesh mesh;
        [SerializeField] private Material[] materials;
        [SerializeField] private string[] bonePaths;
        [SerializeField] private string rootBonePath;
        [SerializeField] private Bounds localBounds;

        public string DefinitionId => definitionId;
        public string DisplayName => displayName;
        public string Family => family;
        public AnatomicalSlot Slot => slot;
        public PartRarity Rarity => rarity;
        internal int OriginWorld { get; private set; }

        internal BodyPartDefinition FromWorld(int world)
        {
            var copy = Instantiate(this);
            copy.definitionId = definitionId + "@" + world;
            copy.OriginWorld = world;
            int tier = world - 2;
            // Keep the roles of the limbs and the rarity bonus independent of provenance.
            copy.power += slot switch
            {
                AnatomicalSlot.LeftArm or AnatomicalSlot.RightArm => 2 * tier,
                AnatomicalSlot.Head or AnatomicalSlot.Torso => tier / 2,
                _ => 0
            };
            copy.health += (slot == AnatomicalSlot.Torso ? 4 : 2) * tier;
            return copy;
        }
        public Color RarityColor => rarity switch
        {
            PartRarity.Legendary => new Color32(255, 195, 37, 255),
            PartRarity.Epic => new Color32(193, 91, 255, 255),
            PartRarity.Rare => new Color32(50, 153, 255, 255),
            PartRarity.Uncommon => new Color32(85, 206, 115, 255),
            _ => Color.white
        };

        internal BodyPartDefinition Promote(PartRarity quality)
        {
            var copy = Instantiate(this);
            copy.definitionId = definitionId + "#" + quality;
            copy.rarity = quality;
            // Common and Uncommon share the base stats. Higher tiers already include their bonuses.
            int bonus = (int)quality - Mathf.Max((int)rarity, (int)PartRarity.Uncommon);
            copy.power += bonus;
            copy.health += bonus * 2;
            return copy;
        }

        public Sprite Icon => icon;
        public int Power => power;
        public int Health => health;
        public int Speed => speed;
        public int RecycleValue => recycleValue;
        public System.Collections.Generic.IReadOnlyList<string> AbilityIds => abilityIds;
        internal Mesh Mesh => mesh;
        internal Material[] Materials => materials;
        internal string[] BonePaths => bonePaths;
        internal string RootBonePath => rootBonePath;
        internal Bounds LocalBounds => localBounds;
        internal GameObject RigidAccessory => rigidAccessory;
        internal Vector3 AccessoryOffset => accessoryOffset;
        internal Vector3 AccessoryAngles => accessoryAngles;
        internal float AccessoryScale => accessoryScale;
        internal float ShotRange => shotRange;
        internal float StrikeDelay => strikeDelay > 0f ? strikeDelay : 1f;
        internal float ShieldReduction => shieldReduction;
    }
}
