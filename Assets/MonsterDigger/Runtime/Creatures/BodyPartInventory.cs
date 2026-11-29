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

    internal sealed class BodyPartInventory
    {
        internal const int SlotCount = 6;
        private readonly List<BodyPartInstance> reserve = new();
        private readonly Dictionary<string, BodyPartInstance> byId = new(StringComparer.Ordinal);
        private string[] draft = new string[SlotCount];
        private BodyPartDefinition[] testDraft;

        internal bool Unlimited => testDraft != null;
        internal BodyPartDefinition At(int slot) => Unlimited ? testDraft[slot] : Part(draft[slot]);
        internal string[] Draft => draft;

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
            draft = new string[SlotCount];
            if (Unlimited)
                Array.Clear(testDraft, 0, SlotCount);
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
            if (saved == null)
                return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int slot = 0; slot < SlotCount; slot++)
                if (Part(saved[slot]) is { } part && (int)part.Slot == slot && seen.Add(saved[slot]))
                    draft[slot] = saved[slot];
        }

        internal int Available(BodyPartDefinition definition)
        {
            int count = 0;
            foreach (var item in reserve)
                if (item.Definition == definition && Array.IndexOf(draft, item.Id) < 0)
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
                    if (item.Definition == part && Array.IndexOf(draft, item.Id) < 0)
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
