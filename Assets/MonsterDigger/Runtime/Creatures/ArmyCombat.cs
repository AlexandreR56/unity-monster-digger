using System;
using System.Collections.Generic;
using Brototo.Gameplay;
using Brototo.Movement;
using MonsterDigger.Exploration;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace MonsterDigger.Creatures
{
    internal sealed partial class ArmyCombat
    {
        internal sealed class Enemy
        {
            internal ArmySector.Encounter Setup;
            internal ExcavationSite PreviousVictory;
            internal CreatureLocomotion Motion;
            internal Transform Root;
            internal CombatGauge Gauge;
            internal BossPulse Pulse;
            internal float Alert, CastDelay = 3.6f, Frenzy;
            internal string Intro;
            internal GroundPower Recommendation;
            internal CreatureArmy.Member Target;
            internal int World, HealthPoints;
            internal int MaxHealth => Setup.health;
            internal float Stunned;
            internal float AttackTime, Cooldown, HitTime, FallTime, ForgetTime;
            internal float RiseTime;
            internal Vector3 Home, PatrolEnd;
            internal Vector2 PatrolOffset;
            internal bool Patrol => Setup.arrival == ArmySector.Arrival.Patrol || PatrolOffset.sqrMagnitude > 0f;
            internal Detour Route;
            internal float PatrolUntil, RestUntil;
            internal bool Emerged, NeedsFloor;
            internal int TestedMeleeSlots, OpenMeleeSlots;
            internal bool Awakened;
            internal float? FirstStrike;
            internal bool Shooting;
            internal bool? ShovelAggro;
            internal bool ThreatensPlayer, Returning, Defeated, Dormant;
            internal Vector3 Position => Root.position;
            internal string DropId => "encounter/" + Setup.id;
        }

        internal const float StrikeDuration = .58f, ImpactAt = .27f;
        private const float Reach = 1.15f, RecallRange = 7.5f, EngageRange = 5.25f;
        private const int MeleeSlots = 8;
        private static readonly Vector3[] MeleeDirections = BuildMeleeDirections();
        private readonly ArmySector sector;
        private readonly CreatureArmy army;
        private readonly PlayerMovement player;
        private readonly CharacterController playerCollider;
        private readonly CemeteryTapMovement navigation;
        private readonly GravediggerExploration exploration;
        private readonly LaboratoryRevival revival;
        private readonly MonsterRigBinder template;
        private readonly CoinRewardFeedback coinFeedback;
        private readonly List<Enemy> enemies = new();
        internal IReadOnlyList<Enemy> Enemies => enemies;
        internal Enemy ArenaBoss { get; private set; }
        private readonly Queue<ParticleSystem> effects = new();
        private readonly StrikeEffects strikes;
        private Material enemyInk;
        private int currentHealth;
        private float playerHealing;
        internal InfernalLands Ignis { get; set; }
        private ParticleSystem flames;
        private int burnTicks;
        private float nextBurnTick;
        private CombatGauge playerGauge;
        private int MaxPlayerHealth => sector.playerHealth * 2;
        private Enemy shovelTarget;
        private float nextShovelStrike;
        private float scanTime;
        private bool groupEngaged;
        private float defeatTime;
        private Transform rescueGhost;
        private Quaternion defeatRotation;
        private readonly Action respawn;
        private static readonly Vector3 Raised = Vector3.up * .8f;

        internal ArmyCombat(ArmySector sector, CreatureArmy army, PlayerMovement player,
            GravediggerExploration exploration, LaboratoryRevival revival, MonsterRigBinder template, Action respawn)
        {
            this.sector = sector;
            strikes = new StrikeEffects(sector);
            this.army = army;
            this.player = player;
            playerCollider = player.GetComponent<CharacterController>();
            navigation = sector.GetComponent<CemeteryTapMovement>();
            this.exploration = exploration;
            this.revival = revival;
            this.template = template;
            coinFeedback = sector.economy != null ? sector.economy.GetComponent<CoinRewardFeedback>() : null;
            this.respawn = respawn;
            currentHealth = MaxPlayerHealth;
        }

        internal bool PlayerFalling => defeatTime > 0f;
        internal bool IsEngaged
        {
            get
            {
                foreach (var enemy in enemies)
                    if (!enemy.Defeated && !enemy.Returning && !enemy.Dormant &&
                        (enemy.ThreatensPlayer || enemy.Target != null))
                        return true;
                foreach (var member in army.Members)
                    if (!member.Record.Defeated && member.Target != null && !member.Target.Defeated)
                        return true;
                return false;
            }
        }

        internal void GuardTreasure(string receipt, Vector3 chest)
        {
            // Keep each encounter on its authored side. Move a distant guard's escort
            // instead of pulling the entire group away from the original trail.
            foreach (var guard in enemies)
            {
                if (guard.Setup.boss || guard.DropId != receipt || guard.Defeated) continue;
                var sentry = guard;
                if (Distance(guard.Home, chest) > 5)
                    sentry = enemies.Find(e => e.Setup.id == guard.Setup.id + "-escort-1");
                if (sentry == null || !sentry.Dormant || sentry.Defeated) return;
                Vector3 side = CreatureArmy.Horizontal(sentry.Home - chest).normalized;
                if (side.sqrMagnitude < .5f) return;
                chest.y = sentry.Home.y;
                sentry.Home = sentry.PatrolEnd = sentry.Root.position = chest + side * 2.45f;
                sentry.NeedsFloor = true;
                return;
            }
        }

        internal void RemoveTerritoryParty(string prefix)
        {
            ClearReturns(prefix);
            for (int i = enemies.Count - 1; i >= 0; i--)
                if (enemies[i].Setup.id.StartsWith(prefix, StringComparison.Ordinal)) RemoveEnemyAt(i);
        }

        private void RemoveEnemyAt(int index)
        {
            var enemy = enemies[index];
            if (shovelTarget == enemy) shovelTarget = null;
            if (ArenaBoss == enemy) ArenaBoss = null;
            foreach (var member in army.Members)
                if (member.Target == enemy)
                {
                    member.InterruptStrike();
                    member.Target = null;
                }
            if (enemy.Recommendation != null) Object.Destroy(enemy.Recommendation.Root.gameObject);
            enemy.Motion.DestroyWalk();
            Object.Destroy(enemy.Root.gameObject);
            enemies.RemoveAt(index);
        }

        internal void Spawn(ArmySector.Encounter[] encounters = null, int world = 2)
        {
            foreach (var setup in Formations(encounters ?? sector.encounters))
            {
                var receipt = exploration.CombatDrop("encounter/" + setup.id);
                if (receipt == null)
                {
                    SpawnActor(setup, world, setup.position);
                    continue;
                }
                AwardVictoryGold(setup, setup.position, false);
                if (receipt.RematchWins > 0) AwardVictoryGold(setup, setup.position, false, receipt.RematchWins);
                QueueReturn(setup, world, receipt);
            }
        }

        private Enemy SpawnActor(ArmySector.Encounter setup, int world, Vector3 position,
            ExcavationSite previousVictory = null)
        {
            bool ready = previousVictory != null || (setup.arrival is ArmySector.Arrival.Standing or ArmySector.Arrival.Patrol);
            var heading = Quaternion.Euler(0f, setup.boss ? 180f : ready ? 0f : setup.arrivalHeading, 0f);
            var head = setup.parts[(int)AnatomicalSlot.Head];
            if (enemyInk == null)
            {
                enemyInk = new Material(head.Materials[2]);
                enemyInk.SetColor("_OutlineColor", Color.red);
            }
            var rig = CreatureArmy.CreateRig(template, sector.transform, position, heading, setup.parts, enemyInk);
            rig.name = setup.id;
            rig.transform.localScale *= setup.scale * (setup.boss ? 1.24f : 1f);
            var motion = revival.CreateActor(rig);
            motion.BeginEscort(false);
            if (setup.boss && head.Family != "Azrak" && head.RigidAccessory == null && sector.crown != null && motion.head.Bone != null)
            {
                var accessory = Object.Instantiate(sector.crown, motion.head.Bone);
                accessory.transform.SetLocalPositionAndRotation(new Vector3(0f, .20f, 0f), Quaternion.identity);
                MonsterRigBinder.OutlineAccessory(accessory, head.Materials[1], enemyInk);
            }

            var enemy = new Enemy
            {
                Setup = setup, Motion = motion, Root = rig.transform, World = world,
                Awakened = ready, Emerged = previousVictory != null, Dormant = true,
                Home = position, PatrolEnd = position, PreviousVictory = previousVictory,
                PatrolOffset = setup.arrival == ArmySector.Arrival.Patrol ? setup.patrolOffset : Vector2.zero,
                NeedsFloor = setup.id.Contains("-escort-")
            };
            if (!enemy.Awakened)
            {
                motion.Rise(setup.arrival, 0f, setup.slowEmergence);
                motion.SetFill(Color.black);
            }
            enemy.HealthPoints = enemy.MaxHealth;
            if (setup.boss)
            {
                enemy.Intro = "boss-intro/" + setup.id;
                enemy.Pulse = new BossPulse(sector, enemy.Root, setup.id);
                int target = world switch { 2 => 36, 3 => 55, 4 => 80, 5 => 115, 6 => 160, _ => 210 };
                enemy.Recommendation = new GroundPower(sector, sector.transform,
                    new Vector3(setup.position.x, 0f, setup.arena.yMin - .65f), target, GroundPower.Purpose.Boss);
            }
            enemy.Gauge = CombatGauge.Create(enemy.Root,sector,setup.boss,false);
            enemy.Root.gameObject.SetActive(false);
            enemies.Add(enemy);
            return enemy;
        }

        internal bool TickPlayerDefeat(float dt)
        {
            if (defeatTime <= 0f)
                return false;
            defeatTime -= dt;
            float fall = Mathf.SmoothStep(0f, 1f, 1f - defeatTime / 1.15f);
            player.transform.rotation = defeatRotation * Quaternion.Euler(0f, 0f, 72f * fall);
            if (rescueGhost != null)
                rescueGhost.position += Vector3.up * (.65f * dt);
            if (defeatTime > 0f)
                return true;
            defeatTime = 0f;
            currentHealth = MaxPlayerHealth;
            playerHealing = 0f;
            if (rescueGhost != null)
                Object.Destroy(rescueGhost.gameObject);
            respawn();
            return false;
        }

        internal void RecoverAtLaboratory()
        {
            long now = DateTime.UtcNow.Ticks;
            int restored = 0;
            foreach (var member in army.Members)
            {
                if (member.Lost || !member.Record.Defeated || member.Record.recoveryUtcTicks > now)
                    continue;
                if (!string.IsNullOrEmpty(member.Record.recoveryPayment) && !FinishPaidRecovery(member.Record))
                {
                    member.Record.recoveryPayment = null;
                    member.Record.recoveryCost = 0;
                }
                RestoreMember(member, restored++);
            }
            if (restored > 0)
                RecoveryFeedback();
        }

        internal bool CanBuyRecovery => sector.RecoveryInReach && sector.recoveryPrice > 0 &&
            sector.economy != null && sector.economy.CanSpendCoins(sector.recoveryPrice) &&
            GetRecoveryCandidate() != null;

        internal void BuyRecovery()
        {
            if (!CanBuyRecovery)
                return;
            var member = GetRecoveryCandidate();
            var record = member.Record;
            record.recoveryPayment = Guid.NewGuid().ToString("N");
            record.recoveryCost = sector.recoveryPrice;
            if (!exploration.TrySaveArmy() || !FinishPaidRecovery(record))
                return;
            RestoreMember(member, 0);
            RecoveryFeedback();
        }

        internal CreatureArmy.Member GetRecoveryCandidate()
        {
            foreach (var member in army.Members)
                if (member.Record.Defeated && member.Record.recoveryUtcTicks > DateTime.UtcNow.Ticks &&
                    string.IsNullOrEmpty(member.Record.recoveryPayment))
                    return member;
            return null;
        }

        internal void RecoverRewarded(CreatureArmy.Member member)
        {
            if (member == null || !member.Record.Defeated)
                return;
            RestoreMember(member, 0);
            exploration.Analytics?.Track("monster_recovered", ("source", "army"));
            RecoveryFeedback();
        }

        internal void ReconcileRecoveryPayments()
        {
            foreach (var member in army.Members)
            {
                if (!member.Record.Defeated || string.IsNullOrEmpty(member.Record.recoveryPayment))
                    continue;
                if (FinishPaidRecovery(member.Record))
                {
                    RestoreMember(member, 0);
                    exploration.SaveArmy();
                }
            }
        }

        private bool FinishPaidRecovery(RevivedMonster record)
        {
            if (sector.economy == null ||
                !sector.economy.TrySpendCoinsForRecovery(record.recoveryCost, record.recoveryPayment))
                return false;
            record.recoveryPayment = null;
            record.recoveryCost = 0;
            return true;
        }

        private void RestoreMember(CreatureArmy.Member member, int slot)
        {
            member.Record.damage = 0;
            member.Record.recoveryUtcTicks = 0;
            member.HitTime = member.AttackTime = member.StrikeCooldown = 0f;
            member.Target = null;
            member.Recalling = false;
            Vector3 position = revival.Gathering.position + revival.Gathering.right * (slot * .65f);
            member.Motion.creature.SetPositionAndRotation(position, revival.Gathering.rotation);
            member.Motion.creature.gameObject.SetActive(true);
            member.Motion.BeginEscort(true);
        }

        private void RecoveryFeedback()
        {
            Play(sector.soulBurst, revival.Gathering.position + Raised, sector.defeatClip);
            exploration.SaveArmy();
        }

        internal void Tick(float dt, bool allowed)
        {
            strikes.Tick(dt);
            groupEngaged = allowed && IsEngaged;
            if (!allowed || PlayerFalling)
            {
                shovelTarget = null;
                return;
            }
            Vector3 position = player.transform.position;
            bool playerSafe = !sector.CanFightAt(position);
            if (!playerSafe && !groupEngaged && !exploration.IsDigging) TickReturns(position);
            // Once inside, finish the arena encounter without pulling in the approach patrol.
            ArenaBoss = null;
            foreach (var boss in enemies)
                if (boss.Setup.boss && !boss.Defeated && boss.Setup.arena.width > 0 && boss.Setup.InArena(position))
                {
                    ArenaBoss = boss;
                    break;
                }
            bool insideArena = ArenaBoss != null;
            bool scan = (scanTime -= dt) <= 0f;
            if (scan)
                scanTime = .16f;

            foreach (var enemy in enemies)
            {
                if (enemy.Recommendation != null && !enemy.Defeated)
                {
                    int force = 0;
                    foreach (var ally in army.Members)
                        if (!ally.Record.Defeated) force += ally.Record.power;
                    enemy.Recommendation.Show(Distance(position, enemy.Recommendation.Root.position) < 6f, force);
                }
                if (enemy.Defeated)
                {
                    if (enemy.FallTime <= 0f)
                        continue;
                    enemy.FallTime = Mathf.Max(0f, enemy.FallTime - dt);
                    enemy.Motion.Collapse(1f - enemy.FallTime / .48f);
                    if (enemy.FallTime <= 0f)
                    {
                        enemy.Root.gameObject.SetActive(false);
                        var receipt = enemy.PreviousVictory ?? exploration.CombatDrop(enemy.DropId);
                        AwardVictoryGold(enemy.Setup, enemy.Position, true, receipt.RematchWins);
                        QueueReturn(enemy.Setup, enemy.World, receipt);
                    }
                    continue;
                }

                float playerDistance = Distance(position, enemy.Position);
                if (scan)
                {
                    enemy.TestedMeleeSlots = enemy.OpenMeleeSlots = 0;
                    bool dormant = !sector.Laboratory.CombatTerritoryResident ||
                        (enemy.PreviousVictory == null && playerDistance > 29f && (enemy.Setup.arrival == ArmySector.Arrival.Patrol ||
                            Distance(enemy.Home, enemy.Position) < .7f));
                    if (enemy.Dormant != dormant)
                    {
                        if (dormant) Forget(enemy);
                        enemy.Dormant = dormant;
                        enemy.Root.gameObject.SetActive(!dormant &&
                            (enemy.Setup.arrival != ArmySector.Arrival.Buried || enemy.Emerged));
                    }
                }
                if (enemy.Dormant)
                    continue;
                if (enemy.PreviousVictory != null && playerDistance > 29f && !enemy.Returning &&
                    !enemy.ThreatensPlayer && enemy.Target == null) continue;
                if (enemy.NeedsFloor && navigation != null)
                {
                    if (!scan || !navigation.EnsureNavigationReady() ||
                        (!navigation.TrySampleWalkable(enemy.Home, 1.1f, out var spot) &&
                         !navigation.TrySampleWalkable(enemy.Setup.position, 1.1f, out spot)))
                    {
                        enemy.Root.gameObject.SetActive(false);
                        continue;
                    }
                    enemy.Root.position = enemy.Home = spot;
                    enemy.NeedsFloor = false;
                    enemy.Root.gameObject.SetActive(enemy.Setup.arrival != ArmySector.Arrival.Buried || enemy.Emerged);
                }
                enemy.Alert -= dt;
                enemy.Frenzy -= dt;
                if (!enemy.Awakened && !TickArrival(enemy, playerDistance, playerSafe, scan, dt))
                    continue;

                enemy.HitTime -= dt;
                if (enemy.Stunned > 0f)
                {
                    UpdateDisplay(enemy, true, false);
                    enemy.Stunned -= dt;
                    enemy.Motion.StandGuard(position, dt);
                    continue;
                }
                bool patrol = enemy.Patrol;
                bool pursuing = enemy.ThreatensPlayer || enemy.Target != null;
                bool exceedsLeash = Distance(enemy.Position, enemy.Home) > enemy.Setup.leash ||
                    ((!patrol || pursuing) && Distance(position, enemy.Home) > enemy.Setup.leash + 2f);
                bool retreat = (playerSafe && (!patrol || pursuing)) || exceedsLeash ||
                    !enemy.Setup.InArena(position) || (insideArena && enemy.Setup.arena.width <= 0);
                if (retreat)
                {
                    EndFight(enemy, "retreat");
                    Forget(enemy);
                    if (!enemy.Returning) enemy.Route.Reset();
                    enemy.Returning = true;
                }
                if (enemy.Returning)
                {
                    if (enemy.Pulse?.Active == true) enemy.Pulse.Cancel();
                    bool home = Distance(enemy.Position, enemy.Home) < .55f;
                    // Finish the reset even if the player re-entered while the boss walked back.
                    if (home && enemy.Setup.boss)
                    {
                        enemy.HealthPoints = enemy.MaxHealth;
                        enemy.Frenzy = 0;
                        enemy.CastDelay = 3.6f;
                    }
                    if (home && !retreat)
                    {
                        enemy.Returning = false;
                        enemy.ForgetTime = 1.25f;
                    }
                }

                bool enraged = enemy.Setup.boss && enemy.HealthPoints * 4 <= enemy.MaxHealth;
                float attackRate = enraged ? 1.25f : 1f;
                float attackDt = dt * attackRate;
                enemy.Cooldown -= attackDt;
                enemy.ForgetTime -= dt;
                if (scan && !enemy.Returning && enemy.ForgetTime <= 0f)
                    ChooseTarget(enemy, position, playerDistance);

                var target = enemy.Target;
                bool allyValid = target != null && !target.Record.Defeated && !target.Recalling &&
                    sector.CanFightAt(target.Position);
                // A fallen or recalled target must not redirect an attack to the player mid-swing.
                bool engaged = !enemy.Returning && !playerSafe && (allyValid || (target == null && enemy.ThreatensPlayer));
                Vector3 goal = engaged ? (allyValid ? target.Position : position) : IdleGoal(enemy, scan);
                Vector3 delta = CreatureArmy.Horizontal(goal - enemy.Position);
                float melee = Reach * enemy.Setup.scale;
                float ranged = enemy.Motion.Reach;
                if (enemy.AttackTime <= 0f)
                    enemy.Shooting = ranged > melee && (enemy.Motion.ShotRange > 0 || delta.sqrMagnitude > .45f);
                float stop = engaged ? (enemy.Shooting ? ranged : melee) : .32f;
                bool close = delta.sqrMagnitude <= stop * stop;
                bool inRange = engaged && close &&
                    ClearStrike(enemy.Position, goal, allyValid ? null : playerCollider);
                UpdateDisplay(enemy, engaged, enraged);
                if (enemy.Setup.boss && engaged && Cast(enemy, attackDt))
                {
                    if (PlayerFalling) return;
                    continue;
                }
                if (inRange && enemy.AttackTime <= 0f && enemy.Cooldown <= 0f)
                {
                    enemy.AttackTime = .001f;
                    enemy.Cooldown = enemy.Setup.attackInterval * (enemy.Frenzy > 0 ? .52f : 1f) *
                        (enemy.Shooting ? 1.24f : enemy.Motion.StrikeDelay);
                }
                if (!engaged && enemy.AttackTime > 0f)
                {
                    enemy.Motion.EndStrike();
                    enemy.AttackTime = 0;
                }
                if (enemy.AttackTime > 0f && engaged)
                {
                    float previous = enemy.AttackTime;
                    enemy.AttackTime += attackDt;
                    float windup = enemy.Setup.attackWindup;
                    float impactAt = ImpactAt + windup;
                    float duration = StrikeDuration + windup;
                    AnimateStrike(enemy.Motion, goal, previous - windup, enemy.AttackTime - windup,
                        dt, enemy.Shooting, windup, attackRate);
                    if (inRange && previous < impactAt && enemy.AttackTime >= impactAt)
                    {
                        RecordFight(enemy);
                        strikes.Impact(enemy.Motion, goal);
                        if (allyValid)
                        {
                            if (enemy.Motion.ControlDuration > 0)
                            {
                                target.Stunned = enemy.Motion.ControlDuration;
                                target.InterruptStrike();
                            }
                            HurtMember(target, enemy.Setup.damage, enemy.Position);
                        }
                        else
                        {
                            HurtPlayer(enemy.Setup.damage);
                            if (PlayerFalling) return;
                        }
                    }
                    if (enemy.AttackTime >= duration)
                    {
                        enemy.Motion.CompleteStrike(enemy.Shooting);
                        enemy.AttackTime = 0f;
                    }
                    continue;
                }

                float speed = !engaged && !enemy.Returning && patrol ? .72f : enemy.Setup.speed;
                Vector3 step = Vector3.zero;
                if (engaged ? !inRange : !close)
                {
                    // A target within reach behind a wall still requires a detour.
                    if (enemy.Returning || engaged)
                        step = Approach(ref enemy.Route, enemy.Position, goal, speed * dt, engaged && !close ? stop : 0f);
                    else
                        step = CreatureArmy.Step(enemy.Position, delta, Mathf.Min(delta.magnitude, speed * dt));
                }
                if (!sector.CanFightAt(enemy.Position + step) || !enemy.Setup.InArena(enemy.Position + step))
                    step = Vector3.zero;
                if ((enemy.Setup.boss || engaged) && step.sqrMagnitude < .000001f)
                    enemy.Motion.StandGuard(engaged ? goal : enemy.Position, dt, enemy.Setup.boss);
                else
                    enemy.Motion.UpdateEscort(step, 1.2f, 2.45f, dt);
            }
            if (playerSafe || PlayerFalling)
            {
                shovelTarget = null;
                exploration.ReserveShovelForCombat(false);
            }
            else if (shovelTarget != null || groupEngaged || scan)
                TickShovel(position, insideArena);
        }

        // A short-lived path per blocked actor. Keep the physical sweep in Step as the final check.
        internal struct Detour
        {
            private NavMeshPath path;
            private Vector3[] corners;
            private int index, count;
            private float refreshAt;
            private Vector3 destination;

            internal void Reset() => refreshAt = 0f;

            internal Vector3 Direction(Vector3 position, Vector3 goal, Vector3 fallback)
            {
                if (Time.time >= refreshAt || CreatureArmy.Horizontal(destination - goal).sqrMagnitude > 2.25f)
                {
                    refreshAt = Time.time + .6f;
                    destination = goal;
                    count = index = 0;
                    const int walkable = 1;
                    if (!NavMesh.SamplePosition(position, out var start, .9f, walkable) ||
                        !NavMesh.SamplePosition(goal, out var end, .9f, walkable)) return fallback;
                    path ??= new NavMeshPath();
                    if (!NavMesh.CalculatePath(start.position, end.position, walkable, path) ||
                        path.status != NavMeshPathStatus.PathComplete) return fallback;
                    corners ??= new Vector3[32];
                    count = path.GetCornersNonAlloc(corners);
                }
                while (index < count)
                {
                    Vector3 delta = CreatureArmy.Horizontal(corners[index] - position);
                    if (delta.sqrMagnitude > .0225f) return delta;
                    index++;
                }
                return fallback;
            }
        }

        internal static Vector3 Approach(ref Detour route, Vector3 position, Vector3 goal,
            float maxStep, float reach)
        {
            Vector3 delta = CreatureArmy.Horizontal(goal - position);
            if (!CreatureArmy.Clear(position, delta.normalized, delta.magnitude - reach))
                delta = route.Direction(position, goal, delta);
            else
                route.Reset();
            return CreatureArmy.Step(position, delta, Mathf.Min(delta.magnitude, maxStep));
        }

        private void TickShovel(Vector3 position, bool insideArena)
        {
            if (shovelTarget != null)
            {
                if (exploration.ShovelWindingUp) return;
                var target = shovelTarget;
                shovelTarget = null;
                // The player can turn or leave melee range during the backswing.
                if (exploration.SwingingShovel && CanHitWithShovel(target, position, insideArena, sector.shovelReach))
                {
                    exploration.ShovelHit(target.Position);
                    HurtEnemy(target, sector.shovelDamage, position);
                    if (!target.Defeated && !target.ShovelAggro.HasValue)
                    {
                        // Roll once per opponent, never on a miss or on a periodic target scan.
                        target.ShovelAggro = UnityEngine.Random.Range(0, 4) == 0;
                        ChooseTarget(target, position, Distance(position, target.Position));
                    }
                }
                return;
            }

            if (exploration.SwingingShovel) return;
            // Recheck the front arc between strikes so the cooldown never starts a dig.
            Enemy nearestEnemy = null;
            float nearest = sector.shovelReach;
            foreach (var enemy in enemies)
            {
                if (!CanHitWithShovel(enemy, position, insideArena, nearest)) continue;
                nearest = Distance(position, enemy.Position);
                nearestEnemy = enemy;
            }
            exploration.ReserveShovelForCombat(nearestEnemy != null);
            if (nearestEnemy == null || Time.time < nextShovelStrike) return;
            shovelTarget = nearestEnemy;
            exploration.SwingShovel(shovelTarget.Root);
            nextShovelStrike = Time.time + sector.shovelInterval * (sector.Laboratory.WadingInSwamp ? 1.5f : 1f);
        }

        private bool CanHitWithShovel(Enemy enemy, Vector3 position, bool insideArena, float reach)
        {
            if (!CanEngage(enemy, position, reach) || (insideArena && enemy.Setup.arena.width <= 0f))
                return false;
            Vector3 offset = CreatureArmy.Horizontal(enemy.Position - position);
            // 60 degrees to either side of the player's heading.
            return Vector3.Dot(player.transform.forward, offset) >= .5f * offset.magnitude &&
                ClearStrike(position, enemy.Position);
        }

        private Vector3 IdleGoal(Enemy enemy, bool scan)
        {
            if (enemy.Returning || !enemy.Patrol) return enemy.Home;
            if (Distance(enemy.Position, enemy.PatrolEnd) > .36f && Time.time < enemy.PatrolUntil)
                return enemy.PatrolEnd;
            if (!scan || Time.time < enemy.RestUntil) return enemy.Position;
            if (enemy.RestUntil <= 0f)
            {
                enemy.RestUntil = Time.time + UnityEngine.Random.Range(.6f,2.4f);
                return enemy.Position;
            }
            enemy.RestUntil = 0f;
            if (navigation != null && !navigation.EnsureNavigationReady()) return enemy.Position;
            Vector2 axis = enemy.PatrolOffset;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                Vector2 point = axis*.36f + UnityEngine.Random.insideUnitCircle * Mathf.Min(axis.magnitude,2.6f);
                Vector3 end = enemy.Home + new Vector3(point.x,0,point.y);
                if (Distance(enemy.Position,end) < .75f || !sector.CanFightAt(end) ||
                    (enemy.PreviousVictory != null && (InBossArena(end) || (Ignis != null && Ignis.OnLava(end)))) ||
                    !exploration.CanExcavateAt(end) || (navigation != null &&
                    (!navigation.TrySampleWalkable(end,.4f,out end) || !navigation.HasWalkableSegment(enemy.Position,end))) ||
                    !CreatureArmy.Clear(enemy.Position,(end-enemy.Position).normalized,Distance(enemy.Position,end))) continue;
                enemy.PatrolUntil = Time.time + 8;
                return enemy.PatrolEnd = end;
            }
            return enemy.Position;
        }

        internal Enemy ArenaAt(Vector3 position)
        {
            foreach (var e in enemies)
                if (e.Setup.boss && e.PreviousVictory == null && !e.Defeated && !e.Dormant &&
                    Distance(position,e.Recommendation.Root.position) < 3.8f &&
                    !exploration.KnowsMapPoint(e.Intro)) return e;
            return null;
        }

        private bool Cast(Enemy enemy, float attackDt)
        {
            if (!enemy.Pulse.Active)
            {
                enemy.CastDelay -= attackDt;
                if (enemy.CastDelay > 0f || enemy.AttackTime > 0) return false;
            }
            enemy.Motion.StandGuard(player.transform.position, attackDt, true);
            if (enemy.Pulse.Tick(attackDt, exploration.View))
            {
                RecordFight(enemy);
                Play(sector.hitBurst,enemy.Position + Raised,sector.gateClip);
                int impact = enemy.Pulse.Damage;
                if (enemy.Setup.id == "khepra-setek") exploration.SandEruption(enemy.Position);
                foreach (var ally in army.Members)
                {
                    Vector3 away = CreatureArmy.Horizontal(ally.Position-enemy.Position);
                    if (ally.Record.Defeated || away.sqrMagnitude > enemy.Pulse.Radius * enemy.Pulse.Radius ||
                        !ClearStrike(enemy.Position, ally.Position)) continue;
                    HurtMember(ally, impact, enemy.Position);
                    if (ally.Record.Defeated) continue;
                    ally.Recoil = (away.sqrMagnitude < .001f ? Vector3.back : away.normalized) * 2.15f;
                    ally.InterruptStrike();
                    if (enemy.Setup.id == "murka-frankenstein") ally.Stunned = .9f;
                    if (enemy.Setup.id == "khepra-setek") ally.StrikeCooldown += 1.4f;
                }
                if (enemy.Setup.id == "sylva-varko") enemy.Frenzy = 3.5f;
                // The warning ring is avoidable even when a companion holds aggro.
                Vector3 feet = player.transform.position;
                if (Distance(enemy.Position, feet) <= enemy.Pulse.Radius &&
                    ClearStrike(enemy.Position, feet, playerCollider))
                {
                    HurtPlayer(impact);
                    if (!PlayerFalling && enemy.Setup.id == "ignis-azrak") Ignite();
                }
            }
            if (!enemy.Pulse.Active) enemy.CastDelay = 5.2f;
            return true;
        }

        private IEnumerable<ArmySector.Encounter> Formations(ArmySector.Encounter[] sources)
        {
            foreach (var setup in sources)
            {
                yield return setup;
                int count = setup.id switch
                {
                    "wild-skeleton" or "murka-bank" or "khepra-watch" or "khepra-keeper" or
                    "sylva-ford" or "sylva-cabin" or "ignis-arch" or "ignis-keeper" => 1,
                    "grave-hybrid" or "murka-ford" or "khepra-sentry" or "sylva-camp" or
                    "sylva-lookout" or "ignis-priest" or "ignis-warden" => 2,
                    _ => setup.boss ? 2 : 0
                };
                if (count == 0 || exploration.HasCombatDrop("encounter/" + setup.id) && setup.boss) continue;
                for (int i=0;i<count;i++)
                {
                    var offset = new Vector3((i==0 ? -1 : 1)*(setup.boss ? 2.15f : 1.22f),0,setup.boss ? -2.35f : -.65f);
                    var escort = setup.Escort("-escort-" + (i+1),setup.position+offset,22);
                    if (setup.boss)
                    {
                        foreach (var regular in sources)
                            if (!regular.boss && regular.parts[1].Family == (setup.id == "ignis-azrak" ? "InfernalGuard" : setup.parts[1].Family))
                            {
                                escort.parts = regular.parts;
                                break;
                            }
                    }
                    yield return escort;
                }
            }
        }

        private bool TickArrival(Enemy enemy, float distance, bool playerSafe, bool scan, float dt)
        {
            var setup = enemy.Setup;
            bool buried = setup.arrival == ArmySector.Arrival.Buried;
            if (enemy.RiseTime <= 0f)
            {
                if (!scan || playerSafe || distance > setup.awareness ||
                    !ClearStrike(enemy.Home, player.transform.position, playerCollider))
                    return false;
                int rising = 0;
                foreach (var other in enemies)
                    if (!other.Dormant && !other.Awakened && other.RiseTime > 0f)
                        rising++;
                if (rising >= sector.simultaneousArrivals)
                    return false;
                if (navigation != null)
                {
                    if (!navigation.EnsureNavigationReady() ||
                        !navigation.TrySampleWalkable(enemy.Home, .52f, out var floor) ||
                        !exploration.CanExcavateAt(floor))
                        return false;
                    enemy.Root.position = enemy.Home = floor;
                }
                if (buried)
                    exploration.DisturbGrave(enemy.Home, false);
            }
            enemy.RiseTime += dt;
            float lead = buried ? (setup.slowEmergence ? .57f : .33f) : .08f;
            float duration = setup.arrivalDuration > lead + .26f ? setup.arrivalDuration :
                buried ? (setup.slowEmergence ? 1.92f : 1.55f) : 1.15f;
            if (enemy.RiseTime < lead)
                return false;
            if (buried && !enemy.Emerged)
            {
                enemy.Emerged = true;
                enemy.Root.gameObject.SetActive(true);
                exploration.DisturbGrave(enemy.Home, true);
                if (enemy.Motion.Family == "Mummy") exploration.SandEruption(enemy.Home);
            }
            float progress = Mathf.Clamp01((enemy.RiseTime - lead) / (duration - lead - .19f));
            enemy.Motion.Rise(setup.arrival, progress, setup.slowEmergence);
            enemy.Awakened = enemy.RiseTime >= duration;
            return enemy.Awakened;
        }

        internal bool PlanMember(CreatureArmy.Member member, float dt, ref Vector3 goal)
        {
            Vector3 position = player.transform.position;
            bool home = sector.IsSafe(position);
            var record = member.Record;
            if (home && record.damage > 0)
            {
                member.Healing += dt * record.health / 120f;
                int amount = Mathf.Min(record.damage, Mathf.FloorToInt(member.Healing));
                if (amount > 0)
                {
                    record.damage -= amount;
                    member.Healing = record.damage == 0 ? 0 : member.Healing - amount;
                    exploration.MarkArmyDirty();
                }
            }
            if (home || member.Target != null || groupEngaged) member.ShowHealthUntil = Time.time + .55f;
            if (member.ShowHealthUntil > Time.time)
            {
                member.Gauge ??= CombatGauge.Create(member.Motion.creature,sector,false,true);
                member.Gauge.Show(exploration.View,1f-(float)member.Record.damage / Mathf.Max(1,member.Record.health), healing: home && record.damage > 0);
            }
            else member.Gauge?.Hide();
            if (member.Recoil.sqrMagnitude > .0001f)
            {
                var step = CreatureArmy.Step(member.Position, member.Recoil, Mathf.Min(8f*dt, member.Recoil.magnitude));
                if (step.sqrMagnitude > 0 && sector.CanFightAt(member.Position+step) &&
                    (navigation == null || navigation.HasWalkableSegment(member.Position,member.Position+step)))
                    member.Motion.creature.position += step;
                member.Recoil = Vector3.MoveTowards(member.Recoil,Vector3.zero,8f*dt);
                return true;
            }
            float distance = Distance(member.Position, position);
            bool safe = !sector.CanFightAt(position);
            if (safe || distance > RecallRange)
                member.Recalling = true;
            else if (member.Recalling && distance < 3.2f)
                member.Recalling = false;

            if (member.Stunned > 0f && !safe && !member.Recalling)
            {
                member.Stunned -= dt;
                member.Motion.StandGuard(position, dt);
                return true;
            }
            member.Stunned = 0;
            member.StrikeCooldown -= dt;
            member.HitTime = Mathf.Max(0f, member.HitTime - dt);
            if (member.Recalling || safe)
            {
                member.Target = null;
                member.AttackSlot = -1;
                member.InterruptStrike();
                return false;
            }

            if (member.Target == null || !CanEngage(member.Target, position))
            {
                member.InterruptStrike();
                member.Target = null;
                member.AttackSlot = -1;
                if (scanTime < .16f - dt)
                    return false;
                member.Target = FindThreat(member.Position, position);
            }
            var enemy = member.Target;
            if (enemy == null)
                return false;
            Vector3 target = enemy.Position;
            float melee = Reach + (enemy.Setup.scale - 1f) * .22f;
            float distanceToEnemy = Distance(member.Position, target);
            if (member.AttackTime <= 0f)
                member.Shooting = member.Motion.Reach > melee && (member.Motion.ShotRange > 0 || distanceToEnemy > .45f);
            float reach = member.Shooting ? member.Motion.Reach : melee;
            bool inRange = distanceToEnemy <= reach && ClearStrike(member.Position, target);
            goal = target;
            if (member.AttackTime <= 0f)
            {
                bool positioned = true;
                if (member.Shooting)
                {
                    member.AttackSlot = -1;
                    if (inRange) goal = member.Position;
                }
                else
                {
                    goal = MeleeGoal(member, enemy, melee, out bool waiting);
                    positioned = !waiting && Distance(member.Position, goal) < .44f;
                }
                if (positioned && inRange && member.StrikeCooldown <= 0f)
                {
                    member.AttackTime = .001f;
                    member.StrikeCooldown = Mathf.Lerp(1.38f, .8f, Mathf.InverseLerp(6, 22, member.Record.speed))
                        * (member.Shooting ? 1.24f : member.Motion.StrikeDelay);
                }
            }
            if (member.AttackTime > 0f)
            {
                float previous = member.AttackTime;
                member.AttackTime += dt;
                AnimateStrike(member.Motion, target, previous, member.AttackTime, dt, member.Shooting);
                if (inRange && previous < ImpactAt && member.AttackTime >= ImpactAt)
                {
                    strikes.Impact(member.Motion, target);
                    if (member.Motion.ControlDuration > 0 && !enemy.Setup.boss)
                    {
                        enemy.Motion.EndStrike();
                        enemy.AttackTime = 0;
                        enemy.Stunned = member.Motion.ControlDuration;
                    }
                    int hit = Mathf.Max(2, Mathf.RoundToInt(member.Record.power * .73f));
                    HurtEnemy(enemy, hit, member.Position);
                }
                if (member.AttackTime >= StrikeDuration)
                {
                    member.Motion.CompleteStrike(member.Shooting);
                    member.AttackTime = 0f;
                }
                return true;
            }
            return false;
        }

        private Vector3 MeleeGoal(CreatureArmy.Member member, Enemy enemy, float reach, out bool waiting)
        {
            int reserved = 0;
            foreach (var other in army.Members)
                if (other != member && other.Target == enemy && other.AttackSlot >= 0 &&
                    !other.Recalling && !other.Record.Defeated)
                    reserved |= 1 << other.AttackSlot;

            float radius = reach * .79f;
            Vector3 target = enemy.Position;
            int current = member.AttackSlot;
            if (current >= 0 && (reserved & (1 << current)) == 0 &&
                CanUseSlot(enemy, current, radius))
            {
                waiting = false;
                return target + MeleeDirections[current] * radius;
            }

            member.AttackSlot = -1;
            Vector3 goal = target;
            float best = float.MaxValue;
            for (int i = 0; i < MeleeSlots; i++)
            {
                if ((reserved & (1 << i)) != 0)
                    continue;
                Vector3 candidate = target + MeleeDirections[i] * radius;
                float score = (candidate - member.Position).sqrMagnitude;
                if (score >= best || !CanUseSlot(enemy, i, radius))
                    continue;
                best = score;
                goal = candidate;
                member.AttackSlot = i;
            }
            waiting = member.AttackSlot < 0 && reserved != 0;
            if (waiting)
            {
                Vector3 outward = CreatureArmy.Horizontal(member.Position - target).normalized;
                return target + outward * (reach + .62f);
            }
            // A narrow passage may only leave room for a direct approach.
            if (member.AttackSlot < 0 && Distance(member.Position, target) <= reach)
                return member.Position;
            return goal;
        }

        private bool CanUseSlot(Enemy enemy, int slot, float radius)
        {
            int bit = 1 << slot;
            if ((enemy.TestedMeleeSlots & bit) != 0)
                return (enemy.OpenMeleeSlots & bit) != 0;
            enemy.TestedMeleeSlots |= bit;
            Vector3 direction = MeleeDirections[slot];
            Vector3 candidate = enemy.Position + direction * radius;
            bool usable = sector.CanFightAt(candidate) && enemy.Setup.InArena(candidate) &&
                exploration.CanExcavateAt(candidate) &&
                (candidate - player.transform.position).sqrMagnitude > .45f &&
                CreatureArmy.Clear(enemy.Position, direction, radius);
            if (usable)
                enemy.OpenMeleeSlots |= bit;
            return usable;
        }

        private static Vector3[] BuildMeleeDirections()
        {
            var directions = new Vector3[MeleeSlots];
            for (int i = 0; i < directions.Length; i++)
                directions[i] = Quaternion.Euler(0f, i * (360f / MeleeSlots), 0f) * Vector3.forward;
            return directions;
        }

        private Enemy FindThreat(Vector3 origin, Vector3 leader)
        {
            Enemy chosen = null;
            float best = float.MaxValue;
            foreach (var enemy in enemies)
            {
                if (!CanEngage(enemy, leader) || !ClearStrike(origin, enemy.Position))
                    continue;
                float score = Distance(origin, enemy.Position) - (enemy.ThreatensPlayer ? 3f : 0f);
                // Split the front line across the boss and its guards before doubling up.
                if (enemy.Setup.arena.width > 0)
                {
                    if (enemy.ThreatensPlayer && enemy.Target == null) score -= 2f;
                    foreach (var ally in army.Members)
                        if (ally.Target == enemy && !ally.Record.Defeated) score += 5f;
                }
                if (score >= best)
                    continue;
                best = score;
                chosen = enemy;
            }
            return chosen;
        }

        private static bool CanEngage(Enemy enemy, Vector3 leader, float range = EngageRange) =>
            !enemy.Defeated && !enemy.Returning && !enemy.Dormant && enemy.Awakened &&
            enemy.Setup.InArena(leader) && Distance(enemy.Position, leader) <= range;

        private void ChooseTarget(Enemy enemy, Vector3 playerPosition, float distance)
        {
            bool detected = enemy.ThreatensPlayer || (distance <= enemy.Setup.awareness &&
                ClearStrike(enemy.Position, playerPosition, playerCollider));
            enemy.Target = null;
            if (detected && enemy.ShovelAggro == true)
            {
                enemy.ThreatensPlayer = true;
                return;
            }
            float range = detected ? enemy.Setup.awareness + RecallRange : enemy.Setup.awareness;
            bool hasFighter = false;
            foreach (var member in army.Members)
            {
                if (member.Record.Defeated || member.Recalling || !sector.CanFightAt(member.Position) ||
                    !enemy.Setup.InArena(member.Position))
                    continue;
                hasFighter = true;
                float candidate = Distance(member.Position, enemy.Position);
                if (candidate < range && ClearStrike(enemy.Position, member.Position))
                {
                    range = candidate;
                    enemy.Target = member;
                }
            }
            bool pursuing = detected && (!hasFighter || enemy.Target != null);
            if (pursuing && !enemy.ThreatensPlayer)
            {
                enemy.Alert = 1.1f;
                exploration.ShowDanger();
            }
            enemy.ThreatensPlayer = pursuing;
        }

        private static void Forget(Enemy enemy)
        {
            enemy.Target = null;
            enemy.ThreatensPlayer = false;
            enemy.ShovelAggro = null;
            enemy.Motion.EndStrike();
            enemy.AttackTime = 0f;
        }

        internal const string KingFight = "encounter/skeleton-king/engaged";

        private void EndFight(Enemy enemy, string result)
        {
            if (!enemy.FirstStrike.HasValue) return;
            int seconds = (int)(Time.time - enemy.FirstStrike.Value);
            enemy.FirstStrike = null;
            exploration.Analytics?.Track("combat_end", ("enemy", enemy.Setup.id), ("boss", enemy.Setup.boss ? 1 : 0),
                ("result", result), ("duration_s", seconds));
            if (enemy.Setup.boss && enemy.PreviousVictory == null)
                exploration.OfferActionInterstitial("boss_end");
        }

        private void RecordFight(Enemy enemy)
        {
            if (!enemy.FirstStrike.HasValue)
            {
                enemy.FirstStrike = Time.time;
                exploration.Analytics?.Track("combat_start", ("enemy", enemy.Setup.id), ("boss", enemy.Setup.boss ? 1 : 0));
            }
            if (!enemy.Setup.boss || enemy.Setup.id != "skeleton-king" || exploration.KnowsMapPoint(KingFight)) return;
            // Keep a retreat or defeat distinct from the victory drop that opens the gate.
            exploration.LearnMapPoint(KingFight);
            exploration.SaveArmy();
        }

        private void HurtEnemy(Enemy enemy, int damage, Vector3 source)
        {
            if (enemy.Defeated)
                return;
            RecordFight(enemy);
            float shield = enemy.Motion.ShieldReduction;
            enemy.HealthPoints = Mathf.Max(0, enemy.HealthPoints - Mathf.Max(1, Mathf.RoundToInt(damage * (1f - shield))));
            enemy.Motion.ReactToHit(source, enemy.Setup.boss ? 6f : 17f);
            enemy.HitTime = .17f;
            Play(sector.hitBurst, enemy.Position + Raised, sector.hitClip);
            if (enemy.HealthPoints > 0)
                return;
            long deadline = ReturnDeadline(enemy.Setup);
            bool saved;
            if (enemy.PreviousVictory != null)
                saved = exploration.SaveRematch(enemy.PreviousVictory, deadline);
            else
            {
                var reward = enemy.Setup.rewardOverride != null ? enemy.Setup.rewardOverride : enemy.Setup.parts[(int)enemy.Setup.reward];
                if (enemy.Setup.boss) reward = exploration.WithQuality(reward, PartRarity.Legendary);
                saved = exploration.CreateCombatDrop(enemy.DropId, reward, enemy.Position,
                    present: false, world: enemy.World, returnAfterUtc: deadline);
            }
            if (!saved)
            {
                enemy.HealthPoints = 1;
                return;
            }
            enemy.Defeated = true;
            enemy.Recommendation?.Show(false, 0);
            if (!enemy.Setup.boss) exploration.RecordBattleWin();
            EndFight(enemy, "win");
            enemy.FallTime = .48f;
            enemy.Gauge.Hide();
            enemy.Pulse?.Cancel();
            Play(sector.soulBurst, enemy.Position + Raised, null);
        }

        private void AwardVictoryGold(ArmySector.Encounter setup, Vector3 position, bool animate, int rematch = 0)
        {
            int amount = rematch == 0 ? setup.victoryGold : Mathf.RoundToInt(setup.victoryGold * sector.rematchGoldFraction);
            string key = rematch == 0 ? "victory/" + setup.id : $"rematch/{setup.id}/{rematch}";
            if (amount > 0 && sector.economy != null && sector.economy.TryClaimCoinReward(key, amount) && animate)
                coinFeedback?.Play(position + Raised, position, amount);
        }

        private void HurtMember(CreatureArmy.Member member, int damage, Vector3 source)
        {
            if (member.Record.Defeated)
                return;
            int hit = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - member.Motion.ShieldReduction)));
            int next = member.Record.damage + hit;
            Play(sector.hitBurst, member.Position + Raised, sector.hitClip);
            if (next < Mathf.Max(1, member.Record.health))
            {
                member.Motion.ReactToHit(source, 15f);
                member.Record.damage = next;
                exploration.MarkArmyDirty();
                return;
            }
            exploration.LoseMonster(member.Record, member.Position);
            member.Lost = true;
            member.Gauge?.Hide();
            member.HitTime = .54f;
            member.Target = null;
            member.AttackSlot = -1;
            member.InterruptStrike();
            Play(sector.soulBurst, member.Position + Raised, sector.defeatClip);
        }

        internal void TickFallen(CreatureArmy.Member member, float dt)
        {
            if (member.HitTime <= 0f)
                return;
            member.HitTime = Mathf.Max(0f, member.HitTime - dt);
            member.Motion.Collapse(1f - member.HitTime / .54f);
            if (member.HitTime <= 0f)
                member.Motion.creature.gameObject.SetActive(false);
        }

        private void Ignite()
        {
            if (burnTicks > 0 || Ignis == null) return;
            burnTicks = 5;
            nextBurnTick = 1f;
            playerHealing = 0f;
            if (flames == null)
            {
                flames = Object.Instantiate(Ignis.flame, player.transform);
                flames.transform.localPosition = Vector3.up * .32f;
                flames.transform.localScale = Vector3.one * .72f;
                var main = flames.main;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
            }
            flames.gameObject.SetActive(true);
            flames.Play();
        }

        private bool TickBurn(float dt)
        {
            if (burnTicks == 0)
            {
                if (Ignis == null || !Ignis.OnLava(player.transform.position)) return false;
                Ignite();
            }
            nextBurnTick -= dt;
            while (nextBurnTick <= 0f && burnTicks > 0)
            {
                nextBurnTick += 1f;
                burnTicks--;
                HurtPlayer(2, burning: true);
            }
            if (burnTicks == 0) flames.gameObject.SetActive(false);
            return true;
        }

        internal void TickPlayerHealth(float dt, bool exploring)
        {
            if (!exploring || PlayerFalling)
            {
                playerGauge?.Hide();
                return;
            }

            bool burning = TickBurn(dt);
            int ceiling = sector.IsSafe(player.transform.position) ? MaxPlayerHealth : MaxPlayerHealth * 3 / 4;
            bool healing = !burning && currentHealth < ceiling && !IsEngaged && !exploration.SwingingShovel &&
                !sector.Laboratory.WadingInSwamp;
            if (healing)
            {
                playerHealing += dt * MaxPlayerHealth / 20f;
                int restored = Mathf.FloorToInt(playerHealing);
                currentHealth = Mathf.Min(ceiling, currentHealth + restored);
                playerHealing = currentHealth == ceiling ? 0f : playerHealing - restored;
            }
            if (PlayerFalling || currentHealth >= MaxPlayerHealth)
            {
                playerGauge?.Hide();
                return;
            }

            if (playerGauge == null)
            {
                playerGauge = CombatGauge.Create(player.transform, sector, false, true, player: true);
                playerGauge.transform.localScale = Vector3.one * 1.35f;
            }
            playerGauge.Show(exploration.View, (float)currentHealth / MaxPlayerHealth,
                healing: healing, critical: currentHealth * 4 <= MaxPlayerHealth);
        }

        private void HurtPlayer(int damage, bool burning = false)
        {
            if (PlayerFalling || (!burning && sector.IsSafe(player.transform.position)))
                return;
            currentHealth -= damage;
            Play(sector.hitBurst, player.transform.position + Raised, sector.hitClip);
            if (currentHealth > 0)
                return;
            burnTicks = 0;
            if (flames != null) flames.gameObject.SetActive(false);
            defeatTime = 1.15f;
            shovelTarget = null;
            defeatRotation = player.transform.rotation;
            player.StopMotion();
            exploration.ShowDefeat();
            exploration.Analytics?.Track("player_defeated");
            player.SetInputSuppressed(true);
            exploration.SuspendForLaboratory(true);
            foreach (var enemy in enemies)
            {
                EndFight(enemy, "defeat");
                Forget(enemy);
                if (!enemy.Setup.boss || enemy.Defeated) continue;
                enemy.Pulse.Cancel();
                enemy.Frenzy = 0;
                enemy.CastDelay = 3.6f;
                enemy.HealthPoints = enemy.MaxHealth;
                enemy.Returning = true;
            }
            if (sector.ghost != null)
                rescueGhost = Object.Instantiate(sector.ghost, player.transform.position + Vector3.up * .32f,
                    Quaternion.identity, sector.transform).transform;
            Play(sector.soulBurst, player.transform.position + Raised, sector.defeatClip);
        }

        private void UpdateDisplay(Enemy enemy, bool engaged, bool enraged)
        {
            bool preparing = enemy.Setup.attackWindup > 0f && enemy.AttackTime > 0f &&
                enemy.AttackTime < ImpactAt + enemy.Setup.attackWindup;
            Color fill = preparing ? new Color(.83f, .26f, .91f) : new Color(.20f, .12f, .15f);
            if (enraged)
            {
                float pulse = .5f - .5f * Mathf.Cos(Time.time * Mathf.PI * 2.5f);
                fill = Color.Lerp(fill, new Color(.86f, .035f, .025f), .8f * pulse);
            }
            enemy.Motion.SetFill(enemy.HitTime > 0f ? new Color(.92f, .29f, .27f) : fill);
            bool visible = engaged || enemy.Setup.boss;
            if (visible) enemy.Gauge.Show(exploration.View, (float)enemy.HealthPoints / enemy.MaxHealth, enemy.Alert);
            else enemy.Gauge.Hide();
        }

        private void AnimateStrike(CreatureLocomotion actor, Vector3 target, float previous, float elapsed,
            float dt, bool shooting, float warning = 0f, float rate = 1f)
        {
            actor.Attack(target, elapsed, dt, shooting, warning);
            if (!shooting || previous >= actor.LaunchAt || elapsed < actor.LaunchAt) return;
            // A long frame can cross both release and impact. Never spawn a projectile after its hit.
            if (elapsed < ImpactAt) strikes.Fire(actor, target, (ImpactAt - elapsed) / rate);
            Play(sector.hitBurst, actor.ShotOrigin, sector.shotClip);
        }

        internal void Play(GameObject effect, Vector3 position, AudioClip clip)
        {
            if (effect != null)
            {
                ParticleSystem particle = null;
                int count = effects.Count;
                for (int i = 0; i < count; i++)
                {
                    var candidate = effects.Dequeue();
                    if (candidate == null)
                        continue;
                    if (particle == null && !candidate.IsAlive(true) && candidate.name == effect.name)
                        particle = candidate;
                    else
                        effects.Enqueue(candidate);
                }
                if (particle == null && effects.Count < 20)
                {
                    var instance = Object.Instantiate(effect, sector.transform);
                    instance.name = effect.name;
                    if (effect == sector.hitBurst || effect == sector.soulBurst)
                    {
                        instance.transform.localScale *= effect == sector.hitBurst ? .46f : .52f;
                        foreach (var system in instance.GetComponentsInChildren<ParticleSystem>(true))
                        {
                            var main = system.main;
                            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                        }
                    }
                    particle = instance.GetComponent<ParticleSystem>();
                    foreach (var behaviour in instance.GetComponentsInChildren<CartoonFX.CFXR_Effect>(true))
                    {
                        behaviour.clearBehavior = CartoonFX.CFXR_Effect.ClearBehavior.None;
                        if (effect == sector.hitBurst || effect == sector.soulBurst)
                            behaviour.animatedLights = Array.Empty<CartoonFX.CFXR_Effect.AnimatedLight>();
                    }
                    if (particle == null)
                        Object.Destroy(instance);
                }
                if (particle != null)
                {
                    particle.transform.position = position;
                    particle.Play(true);
                    effects.Enqueue(particle);
                }
            }
            if (clip != null && sector.sound != null)
                sector.sound.PlayOneShot(clip, .7f);
        }

        private static float Distance(Vector3 a, Vector3 b) => CreatureArmy.Horizontal(a - b).magnitude;
        private static bool ClearStrike(Vector3 a, Vector3 b, Collider target = null)
        {
            Vector3 delta = CreatureArmy.Horizontal(b - a);
            return delta.sqrMagnitude < .01f || !Physics.Raycast(a + Raised, delta.normalized, out var hit,
                delta.magnitude, ~0, QueryTriggerInteraction.Ignore) || hit.collider == target;
        }

        internal void Dispose()
        {
            if (flames != null) Object.Destroy(flames.gameObject);
            if (playerGauge != null) Object.Destroy(playerGauge.gameObject);
            playerGauge = null;
            currentHealth = MaxPlayerHealth;
            playerHealing = 0f;
            shovelTarget = null;
            nextShovelStrike = 0f;
            if (exploration != null) exploration.ReserveShovelForCombat(false);
            ClearReturns();
            strikes.Dispose();
            if (enemyInk != null) Object.Destroy(enemyInk);
            foreach (var enemy in enemies)
            {
                if (enemy.Recommendation != null) Object.Destroy(enemy.Recommendation.Root.gameObject);
                enemy.Motion.DestroyWalk();
                if (enemy.Root != null)
                    Object.Destroy(enemy.Root.gameObject);
            }
            enemies.Clear();
            defeatTime = 0f;
            if (rescueGhost != null)
                Object.Destroy(rescueGhost.gameObject);
            rescueGhost = null;
            foreach (var particle in effects)
                if (particle != null)
                    Object.Destroy(particle.gameObject);
            effects.Clear();
        }

        internal static class SpriteUtility
        {
            private static Sprite white;
            internal static Sprite White => white != null ? white : white = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(.5f, .5f),
                Texture2D.whiteTexture.width);
        }
    }
}
