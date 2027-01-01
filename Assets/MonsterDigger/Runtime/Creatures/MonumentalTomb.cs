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
        private readonly int requiredPower;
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
            requiredPower = setup?.power ?? sector.requiredTombPower;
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
            opened = true;
            for (int i = 0; i < rewards.Length; i++)
                opened &= exploration.HasCombatDrop(DropId(i));
            progress = opened ? 1f : 0f;
            workers.Clear();
            SetPushReady(false);
            ShowPower(false, 0);
            MoveLid();
        }

        internal void Tick(CreatureArmy army, Vector3 leader, float dt)
        {
            if (opened)
                return;
            workers.Clear();
            bool near = (leader - lid.parent.position).sqrMagnitude <= 4.1f * 4.1f;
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
                    string id = DropId(i);
                    if (exploration.HasCombatDrop(id)) continue;
                    Vector3 position = drop + root.right * ((i - (rewards.Length - 1) * .5f) * .85f);
                    if (exploration.CreateCombatDrop(id, rewards[i], position, present: i == 0)) continue;
                    opened = false;
                    break;
                }
                if (opened)
                {
                    SetPushReady(false);
                    ShowPower(false, 0);
                    combat.Play(sector.gateBurst,
                        new Vector3(lid.position.x, root.position.y + .08f, lid.position.z), sector.gateClip);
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

        private string DropId(int index) => index == 0 ? rewardId : rewardId + "/" + (index + 1);
    }
}
