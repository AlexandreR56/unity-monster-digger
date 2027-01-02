using System.Collections.Generic;
using MonsterDigger.Exploration;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal sealed class MonumentalTomb
    {
        private const string RewardId = "sector2/monumental-tomb";
        private readonly ArmySector sector;
        private readonly GravediggerExploration exploration;
        private readonly ArmyCombat combat;
        private readonly string rewardId;
        private readonly Transform lid;
        private readonly TMPro.TMP_Text powerLabel;
        private readonly int basePower;
        private int requiredPower, cycle;
        private long readyUtc;
        private ExcavationSite[] loot;
        private readonly float workerRadius;
        private readonly BodyPartDefinition[] rewards;
        private readonly Renderer lidRenderer;
        private readonly (Outline effect, Color rest)[] outlines;
        private float sparkleDelay;
        private readonly Vector3 lidRest;
        private readonly float lidGroundOffset;
        private readonly List<CreatureArmy.Member> workers = new();
        private float progress;
        private bool opened;
        private bool canPush;
        internal bool Pushing => canPush && !opened;
        private readonly GroundPower display;

        internal MonumentalTomb(ArmySector sector, GravediggerExploration exploration, ArmyCombat combat,
            ArmySector.CollectiveTomb setup = null)
        {
            this.sector = sector;
            this.exploration = exploration;
            this.combat = combat;
            lid = setup?.lid ?? sector.tombLid;
            powerLabel = setup?.powerLabel ?? sector.tombPowerLabel;
            basePower = requiredPower = setup?.power ?? sector.requiredTombPower;
            workerRadius = setup != null && setup.workerRadius > 0f ? setup.workerRadius : 1.26f;
            rewards = setup?.rewards ?? new[] { sector.tombReward };
            rewardId = setup?.id ?? RewardId;
            if (powerLabel != null) powerLabel.gameObject.SetActive(false);
            Vector3 spot = lid.parent.position + Vector3.back * 1.65f;
            spot.y = 0;
            display = new GroundPower(sector, lid.parent, spot,
                requiredPower > 0 ? requiredPower : sector.requiredWorkers,
                requiredPower > 0 ? GroundPower.Purpose.TombPower : GroundPower.Purpose.TombWorkers);
            lidRest = lid.localPosition;
            lidRenderer = lid.GetComponent<Renderer>();
            var halves = lid.parent.GetComponentsInChildren<Outline>(true);
            outlines = new (Outline, Color)[halves.Length];
            for (int i = 0; i < halves.Length; i++)
                outlines[i] = (halves[i], halves[i].OutlineColor);
            float lowering = lid.parent.position.y + .018f - lidRenderer.bounds.min.y;
            lidGroundOffset = lid.parent.InverseTransformVector(Vector3.up * lowering).y;
            Reset();
        }

        internal void Reset()
        {
            // The first receipt remains the permanent map objective and inventory source.
            cycle = 0;
            while (exploration.HasCombatDrop(DropId(0, cycle + 1))) cycle++;
            PrepareCycle();
            opened = true;
            for (int i = 0; i < loot.Length; i++)
            {
                loot[i] = exploration.CombatDrop(DropId(i, cycle));
                if (loot[i] == null) opened = false;
            }
            if (opened)
            {
                BindLoot();
                // Older saves can already contain a fully collected tomb.
                if (StartCooldown(loot)) exploration.SaveArmy();
                if (loot[0].ReturnAfterUtc > 0) NextCycle();
            }
            progress = opened ? 1f : 0f;
            workers.Clear();
            SetPushReady(false);
            ShowPower(false, 0);
            MoveLid();
        }

        private void PrepareCycle()
        {
            readyUtc = 0;
            loot = new ExcavationSite[rewards.Length];
            requiredPower = basePower + Mathf.CeilToInt(basePower * cycle * sector.tombPowerStep);
            display.SetTarget(requiredPower > 0 ? requiredPower : sector.requiredWorkers);
        }

        private void BindLoot()
        {
            foreach (var item in loot) item.TombLoot = loot;
        }

        internal static bool StartCooldown(ExcavationSite[] items)
        {
            foreach (var item in items)
                if (item.State == ExcavationSite.Stage.Unearthed) return false;
            foreach (var item in items) item.TombLoot = null;
            if (items[0].ReturnAfterUtc > 0) return false;
            items[0].ReturnAfterUtc = System.DateTime.UtcNow.AddSeconds(Random.Range(60, 181)).Ticks;
            return true;
        }

        private void NextCycle()
        {
            long deadline = loot[0].ReturnAfterUtc;
            opened = false;
            cycle++;
            PrepareCycle();
            readyUtc = deadline;
        }

        private BodyPartDefinition RollReward(BodyPartDefinition source)
        {
            if (cycle == 0 || source.Rarity >= PartRarity.Legendary) return source;
            float chance = Mathf.Clamp01(cycle * sector.tombPromotionStep);
            var quality = source.Rarity;
            // Each extra tier is less likely, even at the guaranteed first upgrade.
            while (quality < PartRarity.Legendary && (chance >= 1f || Random.value < chance))
            {
                quality++;
                chance *= .5f;
            }
            return exploration.WithQuality(source, quality) ?? source;
        }

        internal void Tick(CreatureArmy army, Vector3 leader, float dt)
        {
            if (opened)
            {
                if (loot[0].ReturnAfterUtc == 0) return;
                NextCycle();
            }
            workers.Clear();
            bool near = (leader - lid.parent.position).sqrMagnitude <= 4.1f * 4.1f;
            if (readyUtc > 0)
            {
                if (progress > 0)
                {
                    progress = Mathf.MoveTowards(progress, 0, dt / .75f);
                    MoveLid();
                }
                if (!near)
                {
                    ShowPower(false, 0);
                    return;
                }
                long left = readyUtc - System.DateTime.UtcNow.Ticks;
                if (left > 0)
                {
                    display.Countdown(Mathf.CeilToInt((float)left / System.TimeSpan.TicksPerSecond));
                    return;
                }
                readyUtc = 0;
                progress = 0f;
            }
            int power = 0;
            if (near)
            {
                foreach (var member in army.Members)
                {
                    if (member.Record.Defeated || member.Target != null)
                        continue;
                    power += member.Record.power;
                    if (workers.Count < sector.requiredWorkers)
                        workers.Add(member);
                }
            }

            SetPushReady(requiredPower > 0
                ? workers.Count > 0 && power >= requiredPower
                : workers.Count >= sector.requiredWorkers);
            ShowPower(near, requiredPower > 0 ? power : workers.Count);
            bool pushing = canPush;
            for (int i = 0; pushing && i < workers.Count; i++)
                pushing = CreatureArmy.Horizontal(workers[i].Position - WorkerPosition(i)).sqrMagnitude < .32f;
            progress = Mathf.MoveTowards(progress, pushing ? 1f : 0f, dt / 2.15f);
            if (progress >= 1f)
            {
                Transform root = lid.parent;
                Vector3 drop = root.position - root.forward * 1.6f;
                opened = true;
                for (int i = 0; i < rewards.Length; i++)
                {
                    if (loot[i] != null) continue;
                    string id = DropId(i, cycle);
                    Vector3 position = drop + root.right * ((i - (rewards.Length - 1) * .5f) * .85f);
                    if (exploration.CreateCombatDrop(id, RollReward(rewards[i]), position, present: i == 0))
                    {
                        loot[i] = exploration.CombatDrop(id);
                        continue;
                    }
                    opened = false;
                    break;
                }
                if (opened)
                {
                    BindLoot();
                    SetPushReady(false);
                    ShowPower(false, 0);
                    combat.Play(sector.gateBurst,
                        new Vector3(lid.position.x, root.position.y + .08f, lid.position.z), sector.gateClip);
                    exploration.OfferActionInterstitial("tomb_open");
                }
                else
                    progress = .92f;
            }
            MoveLid();
            if (!canPush) return;
            sparkleDelay -= dt;
            if (sparkleDelay <= 0f)
            {
                exploration.TreasureGlint(lidRenderer.bounds);
                sparkleDelay = .18f;
            }
        }

        private void SetPushReady(bool ready)
        {
            if (canPush == ready) return;
            canPush = ready;
            sparkleDelay = 0f;
            foreach (var (effect, rest) in outlines)
                effect.OutlineColor = ready ? new Color(1f, .73f, .08f) : rest;
        }

        internal Transform Assign(CreatureArmy.Member member, ref Vector3 goal, float dt, out bool pushing)
        {
            pushing = false;
            if (opened || !canPush)
                return null;
            int index = workers.IndexOf(member);
            if (index < 0)
                return null;
            goal = WorkerPosition(index);
            pushing = CreatureArmy.Horizontal(goal - member.Position).sqrMagnitude <= .32f;
            if (pushing)
            {
                Bounds bounds = lidRenderer.bounds;
                Vector3 contact = bounds.ClosestPoint(member.Position);
                contact.y = bounds.max.y;
                // Keep facing the tomb as the lid slides away and the worker lets go.
                Vector3 center = lid.parent.position;
                center.y = contact.y;
                member.Motion.Push(Vector3.Lerp(contact, center, Mathf.InverseLerp(.45f, .72f, progress)), progress, dt);
            }
            return lid.parent;
        }

        private Vector3 WorkerPosition(int index)
        {
            Transform root = lid.parent;
            float angle = workers.Count == 1 ? 180f : Mathf.Lerp(264f, 96f, index / (workers.Count - 1f));
            return root.position + Quaternion.AngleAxis(angle, Vector3.up) * root.forward * workerRadius;
        }

        private void ShowPower(bool visible, int power) => display.Show(visible, power);

        private void MoveLid()
        {
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .68f, progress));
            float lift = .10f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .22f, progress));
            float fall = Mathf.InverseLerp(.69f, .96f, progress);
            float height = Mathf.Lerp(lift, lidGroundOffset, fall * fall);
            lid.localPosition = lidRest + new Vector3(slide * 1.17f, height, 0f);
        }

        private string DropId(int index, int round)
        {
            string key = round == 0 ? rewardId : $"{rewardId}/repeat/{round}";
            return index == 0 ? key : key + "/" + (index + 1);
        }
    }
}
