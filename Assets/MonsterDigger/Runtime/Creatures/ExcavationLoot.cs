using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal static class ExcavationLoot
    {
        private static readonly string[] Starters = { "Skeleton", "Frankenstein", "Werewolf" };
        private static readonly string[] Native = { null, null, "Skeleton", "Frankenstein", "Mummy", "Werewolf" };

        // Per thousand, from world 1 to 12. The safe area (zone 0) belongs to world 1.
        private static readonly (int common, int uncommon, int rare, int epic, int legendary)[] Rates =
        {
            (760, 180,  50,  10,  0),
            (700, 210,  70,  20,  0),
            (640, 240,  90,  28,  2),
            (580, 260, 120,  36,  4),
            (520, 280, 150,  44,  6),
            (460, 300, 180,  52,  8),
            (400, 310, 210,  70, 10),
            (350, 310, 240,  85, 15),
            (300, 300, 280, 100, 20),
            (250, 290, 310, 120, 30),
            (200, 280, 340, 140, 40),
            (150, 260, 370, 170, 50)
        };

        internal static PartRarity Quality(int zone, float rareWeight, float roll)
        {
            var rates = Rates[Mathf.Clamp(zone, 1, Rates.Length) - 1];
            float pick = roll * 1000f;
            if (pick < rates.legendary) return PartRarity.Legendary;
            int premium = rates.legendary + rates.epic;
            if (pick < premium) return PartRarity.Epic;

            // Rare Finds reweights the three lower tiers without diluting epic or legendary.
            float pool = rates.common + rates.uncommon + rates.rare * rareWeight;
            pick = (pick - premium) * pool / (1000 - premium);
            if (pick < rates.common) return PartRarity.Common;
            if (pick < rates.common + rates.uncommon) return PartRarity.Uncommon;
            return PartRarity.Rare;
        }

        // Preserve the authored slot so a bad roll cannot strand a player without a torso or legs.
        internal static BodyPartDefinition Draw(BodyPartDefinition[] catalog, BodyPartDefinition original,
            int zone, PartRarity quality)
        {
            string target = zone < 2 ? Starters[Random.Range(0, Starters.Length)] :
                zone < Native.Length ? Native[zone] : original.Family;
            bool local = zone < 2 || Random.value < .8f;
            int candidates = 0;
            BodyPartDefinition choice = original;
            foreach (var part in catalog)
            {
                if (part == null || part.Slot != original.Slot || part.Rarity > quality ||
                    part.Rarity >= PartRarity.Epic) continue;
                if (zone < 6 && part.Family is "Ashborn" or "InfernalGuard") continue;
                if (part.Family == target)
                {
                    if (local) return part;
                    continue;
                }
                if (local) continue;
                if (Random.Range(0, ++candidates) == 0) choice = part;
            }
            return choice;
        }
    }
}
