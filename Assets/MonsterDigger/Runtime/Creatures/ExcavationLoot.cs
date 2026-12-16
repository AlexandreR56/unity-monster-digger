using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal static class ExcavationLoot
    {
        private static readonly string[] Starters = { "Skeleton", "Frankenstein", "Werewolf" };
        private static readonly string[] Native = { null, null, "Skeleton", "Frankenstein", "Mummy", "Werewolf" };

        internal static PartRarity SafeQuality(float roll) => roll < .05f ? PartRarity.Legendary :
            roll < .15f ? PartRarity.Epic : roll < .35f ? PartRarity.Rare : PartRarity.Common;

        // Preserve the authored slot so a bad roll cannot strand a player without a torso or legs.
        internal static BodyPartDefinition Draw(BodyPartDefinition[] catalog, BodyPartDefinition original,
            int zone, float rareWeight)
        {
            string target = zone < 2 ? Starters[Random.Range(0, Starters.Length)] : Native[zone];
            bool local = zone < 2 || Random.value < .8f;
            float total = 0f;
            BodyPartDefinition choice = original;
            foreach (var part in catalog)
            {
                if (part == null || part.Slot != original.Slot || part.Rarity >= PartRarity.Epic) continue;
                if (part.Family == target)
                {
                    if (local) return part;
                    continue;
                }
                if (local) continue;
                // The merchant affects only the guest pool, never the 80% native share.
                float weight = part.Rarity == PartRarity.Rare ? rareWeight : 1f;
                total += weight;
                if (Random.value * total <= weight) choice = part;
            }
            return choice;
        }
    }
}
