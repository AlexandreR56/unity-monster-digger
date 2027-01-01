using System.Collections.Generic;
using Brototo.Movement;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal sealed class CreatureArmy
    {
        internal sealed class Member
        {
            internal readonly RevivedMonster Record;
            internal readonly CreatureLocomotion Motion;
            internal int TrailStep;
            internal bool FollowingTrail;
            internal bool Recalling, Lost;
            internal bool Shooting;
            internal Vector3 Recoil;
            internal CombatGauge Gauge;
            internal float ShowHealthUntil, Healing;
            internal int AttackSlot = -1;
            internal float AttackTime, StrikeCooldown, HitTime, Stunned;
            internal ArmyCombat.Enemy Target;

            internal Member(RevivedMonster record, CreatureLocomotion motion, int trailStep)
            {
                Record = record;
                Motion = motion;
                TrailStep = trailStep;
            }

            internal Vector3 Position => Motion.creature.position;

            internal void InterruptStrike()
            {
                if (AttackTime > 0f) Motion.EndStrike();
                AttackTime = 0f;
            }
        }

        private const int TrailSize = 192;
        private const float TrailSpacing = .38f;
        private readonly Vector3[] trail = new Vector3[TrailSize];
        private readonly List<Member> members = new();
        private int trailHead;
        private bool hasTrail;

        internal IReadOnlyList<Member> Members => members;
        internal Vector3? FirstPosition
        {
            get
            {
                foreach (var member in members)
                    if (!member.Record.Defeated)
                        return member.Position;
                return null;
            }
        }

        internal void Add(RevivedMonster record, CreatureLocomotion motion)
        {
            motion.creature.name = "Companion " + record.id;
            members.Add(new Member(record, motion, Mathf.Max(0, trailHead - 3)));
            motion.creature.gameObject.SetActive(!record.Defeated);
        }

        internal static MonsterRigBinder CreateRig(MonsterRigBinder template, Transform parent, Vector3 position,
            Quaternion rotation, IReadOnlyList<BodyPartDefinition> parts, Material outline = null)
        {
            var rig = Object.Instantiate(template, position, rotation, parent);
            rig.transform.localScale = Vector3.one * 1.2f;
            for (int i = 0; i < BodyPartInventory.SlotCount; i++)
                rig.SetPart((AnatomicalSlot)i, parts[i], outline);
            rig.gameObject.SetActive(true);
            return rig;
        }

        internal void Restore(MonsterRigBinder template, LaboratoryRevival revival,
            IReadOnlyList<RevivedMonster> records, IReadOnlyList<BodyPartDefinition> definitions)
        {
            Transform gathering = revival.Gathering;
            var parts = new BodyPartDefinition[BodyPartInventory.SlotCount];
            foreach (RevivedMonster record in records)
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    parts[i] = null;
                    foreach (var definition in definitions)
                        if (definition != null && definition.DefinitionId == record.parts[i])
                        {
                            parts[i] = definition;
                            break;
                        }
                }
                int index = members.Count;
                Vector3 position = gathering.position + gathering.right * ((index % 5 - 2) * .63f) -
                    gathering.forward * (index / 5 * .72f);
                var rig = CreateRig(template, revival.transform, position, gathering.rotation, parts);
                var motion = revival.CreateActor(rig);
                motion.creature.rotation = motion.Facing(gathering.forward);
                motion.BeginEscort(false);
                Add(record, motion);
            }
        }

        internal void Tick(PlayerMovement player, bool digging, float dt, ArmyCombat combat, MonumentalTomb tomb,
            MonumentalTomb massiveTomb)
        {
            Transform leader = player.transform;
            Vector3 position = leader.position;
            if (!hasTrail || Horizontal(position - TrailAt(trailHead)).sqrMagnitude >= TrailSpacing * TrailSpacing)
            {
                trail[++trailHead % TrailSize] = position;
                hasTrail = true;
            }

            int slot = 0;
            for (int i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (member.Record.Defeated)
                {
                    combat?.TickFallen(member, dt);
                    if (member.Lost && member.HitTime <= 0f)
                    {
                        member.Motion.DestroyWalk();
                        Object.Destroy(member.Motion.creature.gameObject);
                        members.RemoveAt(i--);
                    }
                    continue;
                }
                Vector3 goal = FormationGoal(leader, slot++, digging);
                if (combat != null && combat.PlanMember(member, dt, ref goal))
                    continue;
                bool pushing = false;
                Transform workSite = null;
                if (member.Target == null)
                    workSite = tomb?.Assign(member, ref goal, dt, out pushing) ??
                        massiveTomb?.Assign(member, ref goal, dt, out pushing);
                if (pushing)
                    continue;
                Vector3 direction = Horizontal(goal - member.Position);
                bool escorting = workSite == null && member.Target == null;
                if (escorting && direction.sqrMagnitude > .12f &&
                    !Clear(member.Position, direction.normalized, direction.magnitude))
                    direction = TrailDirection(member, position, slot - 1);
                else
                    member.FollowingTrail = false;

                // Workers have individual goals. Separation can push them out of their own slots.
                if (workSite == null)
                    direction = SteerApart(member, direction, position);
                float pace = Mathf.Lerp(.89f, 1.11f, Mathf.InverseLerp(5f, 25f, member.Record.speed));
                float speed = Mathf.Lerp(player.WalkSpeed * .82f, player.RunSpeed * 1.14f,
                    Mathf.InverseLerp(.3f, 2.4f, direction.magnitude)) * pace;
                // A short waypoint around a bend is not a reason to walk when the leader is far ahead.
                if (escorting)
                {
                    float gap = Horizontal(position - member.Position).magnitude;
                    float catchUp = Mathf.InverseLerp(3f, 7.5f, gap);
                    speed = Mathf.Lerp(speed, player.RunSpeed * 1.75f, catchUp);
                }
                Vector3 motion = direction.sqrMagnitude > .055f
                    ? Step(member.Position, direction, Mathf.Min(direction.magnitude, speed * dt), workSite, leader)
                    : Vector3.zero;
                if (motion.sqrMagnitude < .000001f && member.Target != null)
                    member.Motion.StandGuard(member.Target.Position, dt);
                else
                    member.Motion.UpdateEscort(motion, player.WalkSpeed, player.RunSpeed, dt);
            }
        }

        private static Vector3 FormationGoal(Transform leader, int index, bool digging)
        {
            int row = index / 5;
            int slot = index % 5;
            float angle = (slot switch { 0 => 20f, 1 => -36f, 2 => 65f, 3 => -82f, _ => 108f });
            if (digging)
                angle = Mathf.Clamp(angle, -70f, 70f);
            float radius = 1.55f + row * .91f + (digging ? .5f : 0f);
            return leader.position + Quaternion.AngleAxis(angle + row * 9f, Vector3.up) * -leader.forward * radius;
        }

        private Vector3 TrailDirection(Member member, Vector3 leader, int index)
        {
            int earliest = Mathf.Max(1, trailHead - TrailSize + 1);
            int latest = Mathf.Max(earliest, trailHead - 2 - index / 2);
            if (!member.FollowingTrail || member.TrailStep < earliest || member.TrailStep > latest)
            {
                member.TrailStep = latest;
                member.FollowingTrail = true;
                for (int i = latest; i >= earliest; i--)
                {
                    Vector3 delta = Horizontal(TrailAt(i) - member.Position);
                    if (delta.sqrMagnitude < 16f && Clear(member.Position, delta.normalized, delta.magnitude))
                    {
                        member.TrailStep = i;
                        break;
                    }
                }
            }

            Vector3 path = Horizontal(TrailAt(member.TrailStep) - member.Position);
            // Skip intervening footprints only when the whole shortcut clears the creature's radius.
            if (path.sqrMagnitude < 2.25f && member.TrailStep < latest)
            {
                int next = member.TrailStep + 1;
                for (int i = Mathf.Min(latest, member.TrailStep + 5); i > next; i--)
                {
                    Vector3 ahead = Horizontal(TrailAt(i) - member.Position);
                    if (!Clear(member.Position, ahead.normalized, ahead.magnitude)) continue;
                    next = i;
                    break;
                }
                if (next > member.TrailStep + 1 || path.sqrMagnitude < .24f)
                {
                    member.TrailStep = next;
                    path = Horizontal(TrailAt(next) - member.Position);
                }
            }
            return member.TrailStep == latest && path.sqrMagnitude < .16f
                ? Horizontal(leader - member.Position) : path;
        }

        private Vector3 TrailAt(int index) => trail[index % TrailSize];

        private Vector3 SteerApart(Member member, Vector3 direction, Vector3 leader)
        {
            Vector3 separation = Vector3.zero;
            foreach (var other in members)
            {
                if (other == member || other.Record.Defeated)
                    continue;
                Vector3 away = Horizontal(member.Position - other.Position);
                float distance = away.magnitude;
                if (distance > .001f && distance < .79f)
                    separation += away * ((.79f - distance) / distance);
            }

            Vector3 fromLeader = Horizontal(member.Position - leader);
            float spacing = fromLeader.magnitude;
            if (spacing > .001f && spacing < .75f)
                separation += fromLeader * ((.75f - spacing) / spacing);
            return direction + Vector3.ClampMagnitude(separation, member.FollowingTrail ? .43f : .91f);
        }

        internal static Vector3 Step(Vector3 position, Vector3 direction, float distance,
            Transform workSite = null, Transform leader = null)
        {
            direction.Normalize();
            if (!Physics.SphereCast(position + Vector3.up * .32f, .24f, direction,
                    out var obstruction, distance + .06f, ~0, QueryTriggerInteraction.Ignore))
                return direction * distance;
            // Only the assigned worker passes through the tomb or the player during this step.
            if (workSite != null && (obstruction.transform == leader || obstruction.transform.IsChildOf(workSite)))
                return direction * distance;
            Vector3 tangent = Vector3.ProjectOnPlane(direction, Horizontal(obstruction.normal)).normalized;
            return tangent.sqrMagnitude > .01f && Clear(position, tangent, distance) ? tangent * distance : Vector3.zero;
        }

        internal static bool Clear(Vector3 position, Vector3 direction, float distance) => distance <= .01f ||
            !Physics.SphereCast(position + Vector3.up * .32f, .24f, direction, out _, distance + .04f, ~0,
                QueryTriggerInteraction.Ignore);

        internal static Vector3 Horizontal(Vector3 value) => new(value.x, 0f, value.z);

        internal void Regroup(Vector3 position, Quaternion rotation)
        {
            hasTrail = false;
            trailHead = 0;
            int slot = 0;
            foreach (var member in members)
            {
                member.InterruptStrike();
                member.Target = null;
                member.AttackSlot = -1;
                member.Recalling = false;
                member.FollowingTrail = false;
                if (member.Record.Defeated)
                    continue;
                Vector3 offset = rotation * new Vector3((slot % 5 - 2) * .63f, 0f, -1.6f - slot / 5 * .72f);
                member.Motion.creature.SetPositionAndRotation(position + offset, rotation);
                slot++;
            }
        }

        internal void Dispose()
        {
            foreach (var member in members)
            {
                member.Motion.DestroyWalk();
                if (member.Motion.creature != null)
                    Object.Destroy(member.Motion.creature.gameObject);
            }
            members.Clear();
            hasTrail = false;
            trailHead = 0;
        }
    }
}
