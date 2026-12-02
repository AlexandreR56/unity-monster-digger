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
        private readonly Vector3 lidRest;
        private readonly List<CreatureArmy.Member> workers = new();
        private float progress;
        private bool opened;

        internal MonumentalTomb(ArmySector sector, GravediggerExploration exploration, ArmyCombat combat)
        {
            this.sector = sector;
            this.exploration = exploration;
            this.combat = combat;
            lidRest = sector.tombLid.localPosition;
            Reset();
        }

        internal void Reset()
        {
            opened = exploration.HasCombatDrop(RewardId);
            progress = opened ? 1f : 0f;
            workers.Clear();
            MoveLid();
        }

        internal void Tick(CreatureArmy army, Vector3 leader, float dt)
        {
            if (opened)
                return;
            workers.Clear();
            if ((leader - sector.tombLid.position).sqrMagnitude <= 4.1f * 4.1f)
            {
                foreach (var member in army.Members)
                {
                    if (member.Record.Defeated || member.Target != null)
                        continue;
                    workers.Add(member);
                    if (workers.Count >= sector.requiredWorkers)
                        break;
                }
            }

            bool pushing = workers.Count >= sector.requiredWorkers;
            for (int i = 0; pushing && i < workers.Count; i++)
                pushing = CreatureArmy.Horizontal(workers[i].Position - WorkerPosition(i)).sqrMagnitude < .32f;
            progress = Mathf.MoveTowards(progress, pushing ? 1f : 0f, dt / 2.15f);
            if (progress >= 1f)
            {
                Vector3 drop = sector.tombLid.parent.position - sector.tombLid.parent.forward * 1.6f;
                if (exploration.CreateCombatDrop(RewardId, sector.tombReward, drop))
                {
                    opened = true;
                    combat.Play(sector.gateBurst, sector.tombLid.position, sector.gateClip);
                }
                else
                    progress = .92f;
            }
            MoveLid();
        }

        internal bool Assign(CreatureArmy.Member member, ref Vector3 goal, float dt)
        {
            if (opened || workers.Count < sector.requiredWorkers)
                return false;
            int index = workers.IndexOf(member);
            if (index < 0)
                return false;
            goal = WorkerPosition(index);
            if (CreatureArmy.Horizontal(goal - member.Position).sqrMagnitude > .32f)
                return false;
            member.Motion.Push(sector.tombLid.parent.position, progress, dt);
            return true;
        }

        private Vector3 WorkerPosition(int index)
        {
            Transform root = sector.tombLid.parent;
            float angle = sector.requiredWorkers == 1 ? 180f : Mathf.Lerp(96f, 264f, index / (sector.requiredWorkers - 1f));
            return root.position + Quaternion.AngleAxis(angle, Vector3.up) * root.forward * 1.26f;
        }

        private void MoveLid()
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            sector.tombLid.localPosition = lidRest + new Vector3(eased * 1.17f, eased * .10f, 0f);
        }
    }
}
