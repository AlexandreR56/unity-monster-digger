using System;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    public enum AnatomicalSlot { Head, Torso, LeftArm, RightArm, LeftLeg, RightLeg }
    public enum PartRarity { Common, Uncommon, Rare, Epic }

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
    }
}
