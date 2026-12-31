using System;
using System.Collections.Generic;

namespace MonsterDigger.Creatures
{
    internal readonly struct BodyPartInstance
    {
        internal readonly string Id;
        internal readonly BodyPartDefinition Definition;

        internal BodyPartInstance(string id, BodyPartDefinition definition)
        {
            Id = id;
            Definition = definition;
        }
    }

    [Serializable]
    internal sealed class RevivedMonster
    {
        public string id;
        public string[] parts;
        public string[] sources;
        public int power, speed, health;
        public int damage, wins;
        public string nickname;
        public long freeAt;
        internal int Level => 1 + wins / 3;
        internal int SecondsToFree => (int)Math.Max(0, Math.Ceiling((freeAt - DateTime.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond));
        private static readonly string[] Starts = { "Bo", "Ru", "Lu", "Mo", "Ki", "Ba", "To", "Ze", "Pi", "Fo", "Ra", "No" };
        private static readonly string[] Ends = { "ki", "go", "lo", "mi", "xo", "bi", "na", "rum", "zo", "sha", "rin", "tu" };
        internal string Name
        {
            get
            {
                if (!string.IsNullOrEmpty(nickname)) return nickname;
                int seed = 0;
                foreach (char c in id) seed = (seed * 31 + c) % (Starts.Length * Ends.Length);
                return nickname = Starts[seed / Ends.Length] + Ends[seed % Ends.Length];
            }
        }
        public long recoveryUtcTicks;
        public string recoveryPayment;
        public int recoveryCost;
        internal bool Defeated => damage >= System.Math.Max(1, health);
    }

    internal sealed class BodyPartInventory
    {
        internal const int SlotCount = 6;
        private readonly List<BodyPartInstance> reserve = new();
        private readonly Dictionary<string, BodyPartInstance> byId = new(StringComparer.Ordinal);
        private readonly HashSet<string> used = new(StringComparer.Ordinal);
        private string[] draft = new string[SlotCount];
        private BodyPartDefinition[] testDraft;

        internal bool Unlimited => testDraft != null;
        internal BodyPartDefinition At(int slot) => Unlimited ? testDraft[slot] : Part(draft[slot]);
        internal string[] Draft => draft;
        internal bool CanRevive => At((int)AnatomicalSlot.Torso) != null && Stats.Count >= 4;

        internal bool SetUnlimited(bool enabled)
        {
            if (enabled == Unlimited)
                return false;
            if (enabled)
            {
                testDraft = new BodyPartDefinition[SlotCount];
                for (int slot = 0; slot < SlotCount; slot++)
                    testDraft[slot] = Part(draft[slot]);
            }
            else
                testDraft = null;
            return true;
        }

        internal void Reset()
        {
            reserve.Clear();
            byId.Clear();
            used.Clear();
            draft = new string[SlotCount];
            if (Unlimited)
                Array.Clear(testDraft, 0, SlotCount);
        }

        internal bool IsUnusedSource(string id) =>
            byId.ContainsKey(id) && !used.Contains(id) && Array.IndexOf(draft, id) < 0;

        internal bool TakeUnusedSource(string id)
        {
            if (!IsUnusedSource(id))
                return false;
            ConsumeSource(id);
            return true;
        }

        internal void ConsumeSource(string id)
        {
            if (string.IsNullOrEmpty(id) || !byId.Remove(id, out var item)) return;
            reserve.Remove(item);
            used.Remove(id);
        }

        internal string DominantFamily => Dominant(slot => At((int)slot), out _);

        internal static string Dominant(Func<AnatomicalSlot, BodyPartDefinition> get, out int best)
        {
            string torso = get(AnatomicalSlot.Torso)?.Family, result = torso;
            best = 0;
            for (int i = 0; i < SlotCount; i++)
            {
                string family = get((AnatomicalSlot)i)?.Family;
                if (family == null) continue;
                int count = 0;
                for (int j = 0; j < SlotCount; j++)
                    if (get((AnatomicalSlot)j)?.Family == family) count++;
                if (count > best || (count == best && family == torso))
                {
                    best = count;
                    result = family;
                }
            }
            return result;
        }

        internal bool HasSlot(AnatomicalSlot slot, string family)
        {
            foreach (var item in reserve)
                if (!used.Contains(item.Id) && item.Definition.Slot == slot && item.Definition.Family == family)
                    return true;
            return false;
        }

        internal int Coverage(string family)
        {
            int count = 0;
            for (int i = 0; i < SlotCount; i++)
                if (HasSlot((AnatomicalSlot)i, family)) count++;
            return count;
        }

        internal int FreeSlots()
        {
            int mask = 0;
            foreach (var item in reserve)
                if (!used.Contains(item.Id)) mask |= 1 << (int)item.Definition.Slot;
            return mask;
        }

        internal void Deposit(string id, BodyPartDefinition definition)
        {
            if (definition == null || byId.ContainsKey(id))
                return;
            var instance = new BodyPartInstance(id, definition);
            byId.Add(id, instance);
            reserve.Add(instance);
        }

        private BodyPartDefinition Part(string id) => !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out var item)
            ? item.Definition : null;
        internal BodyPartDefinition DefinitionAtSite(string siteId) => Part(siteId);

        internal void RestoreDraft(string[] saved)
        {
            if (saved?.Length != SlotCount)
                return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int slot = 0; slot < SlotCount; slot++)
                if (Part(saved[slot]) is { } part && (int)part.Slot == slot && !used.Contains(saved[slot]) && seen.Add(saved[slot]))
                    draft[slot] = saved[slot];
        }

        internal int Available(BodyPartDefinition definition)
        {
            int count = 0;
            foreach (var item in reserve)
                if (item.Definition == definition && !used.Contains(item.Id) && Array.IndexOf(draft, item.Id) < 0)
                    count++;
            return count;
        }

        internal bool ChangeDraft(int slot, BodyPartDefinition part, Func<string[], bool> commit)
        {
            if (slot < 0 || slot >= SlotCount || (part != null && (int)part.Slot != slot) || At(slot) == part)
                return false;
            if (Unlimited)
            {
                testDraft[slot] = part;
                return true;
            }

            string id = null;
            if (part != null)
            {
                foreach (var item in reserve)
                    if (item.Definition == part && !used.Contains(item.Id) && Array.IndexOf(draft, item.Id) < 0)
                    {
                        id = item.Id;
                        break;
                    }
                if (id == null)
                    return false;
            }

            string[] next = (string[])draft.Clone();
            next[slot] = id;
            if (!commit(next))
                return false;
            draft = next;
            return true;
        }

        internal RevivedMonster CreateRevival()
        {
            if (!CanRevive)
                return null;
            var stats = Stats;
            var result = new RevivedMonster
            {
                id = Guid.NewGuid().ToString("N"),
                parts = new string[SlotCount],
                sources = Unlimited ? new string[SlotCount] : (string[])draft.Clone(),
                power = stats.Power,
                speed = stats.Speed,
                health = stats.Health
            };
            for (int slot = 0; slot < SlotCount; slot++)
                result.parts[slot] = At(slot)?.DefinitionId;
            return result;
        }

        internal void RestoreMonster(RevivedMonster monster)
        {
            foreach (string source in monster.sources)
                if (!string.IsNullOrEmpty(source))
                    used.Add(source);
        }

        internal void FinishRevival(RevivedMonster monster)
        {
            if (Unlimited)
                Array.Clear(testDraft, 0, SlotCount);
            else
            {
                RestoreMonster(monster);
                Array.Clear(draft, 0, SlotCount);
            }
        }

        internal (int Power, int Speed, int Health, int Count) Stats
        {
            get
            {
                int power = 0, speed = 0, health = 0, count = 0;
                for (int slot = 0; slot < SlotCount; slot++)
                    if (At(slot) is { } part)
                    {
                        power += part.Power;
                        speed += part.Speed;
                        health += part.Health;
                        count++;
                    }
                return (power, speed, health, count);
            }
        }
    }
}
