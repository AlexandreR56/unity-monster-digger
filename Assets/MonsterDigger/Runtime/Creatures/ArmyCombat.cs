using System;
using System.Collections.Generic;
using Brototo.Gameplay;
using Brototo.Movement;
using MonsterDigger.Exploration;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MonsterDigger.Creatures
{
    internal sealed class ArmyCombat
    {
        internal sealed class Enemy
        {
            internal ArmySector.Encounter Setup;
            internal CreatureLocomotion Motion;
            internal Transform Root;
            internal SpriteRenderer Warning, Health;
            internal CreatureArmy.Member Target;
            internal int HealthPoints;
            internal float AttackTime, Cooldown, HitTime, FallTime, ForgetTime;
            internal float RiseTime;
            internal Quaternion SpawnOrientation;
            internal bool Awakened;
            internal bool Shooting;
            internal bool ThreatensPlayer, Returning, Defeated, Dormant, IsWorm;
            internal Vector3 Position => Root.position;
            internal string DropId => "encounter/" + Setup.id;
        }

        private const float StrikeDuration = .58f, ImpactAt = .27f;
        private const float Reach = 1.15f, RecallRange = 7.5f, EngageRange = 5.25f;
        private readonly ArmySector sector;
        private readonly CreatureArmy army;
        private readonly PlayerMovement player;
        private readonly CharacterController playerCollider;
        private readonly GravediggerExploration exploration;
        private readonly LaboratoryRevival revival;
        private readonly MonsterRigBinder template;
        private readonly CoinRewardFeedback coinFeedback;
        private readonly List<Enemy> enemies = new();
        private readonly Queue<ParticleSystem> effects = new();
        private int currentHealth;
        private float scanTime;
        private float defeatTime;
        private Vector3 wormPosition;
        private float wormDelay, harmlessTime;
        private Transform harmlessWorm, rescueGhost;
        private Quaternion defeatRotation;
        private bool aggressiveWorm;
        private Enemy activeWorm;
        private readonly Action respawn;
        private static readonly Vector3 Raised = Vector3.up * .8f;

        internal ArmyCombat(ArmySector sector, CreatureArmy army, PlayerMovement player,
            GravediggerExploration exploration, LaboratoryRevival revival, MonsterRigBinder template, Action respawn)
        {
            this.sector = sector;
            this.army = army;
            this.player = player;
            playerCollider = player.GetComponent<CharacterController>();
            this.exploration = exploration;
            this.revival = revival;
            this.template = template;
            coinFeedback = sector.economy != null ? sector.economy.GetComponent<CoinRewardFeedback>() : null;
            this.respawn = respawn;
            currentHealth = sector.playerHealth;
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

        internal void Spawn()
        {
            foreach (var setup in sector.encounters)
            {
                if (exploration.HasCombatDrop("encounter/" + setup.id))
                {
                    AwardVictoryGold(setup, setup.position, false);
                    continue;
                }
                var heading = setup.boss ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                var rig = CreatureArmy.CreateRig(template, sector.transform, setup.position, heading, setup.parts);
                rig.name = setup.id;
                rig.transform.localScale *= setup.scale;
                var motion = revival.CreateActor(rig);
                motion.BeginEscort(false);
                if (setup.boss && sector.crown != null && motion.head.Bone != null)
                {
                    var accessory = Object.Instantiate(sector.crown, motion.head.Bone);
                    accessory.transform.SetLocalPositionAndRotation(new Vector3(0f, .20f, 0f), Quaternion.identity);
                }
                var enemy = new Enemy
                {
                    Setup = setup, Motion = motion, Root = rig.transform, HealthPoints = setup.health,
                    Awakened = setup.arrival == ArmySector.Arrival.Standing,
                    SpawnOrientation = Quaternion.Euler(0f, 170f, 0f)
                };
                if (!enemy.Awakened)
                {
                    motion.Rise(setup.arrival, setup.position, enemy.SpawnOrientation, 0f);
                    motion.SetFill(Color.black);
                }
                enemy.Warning = Billboard(setup.boss ? sector.bossIcon : sector.dangerIcon, enemy.Root, "Danger", .38f);
                enemy.Health = HealthBar(enemy.Root, setup.boss);
                enemies.Add(enemy);
            }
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
            currentHealth = sector.playerHealth;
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
                if (!member.Record.Defeated || member.Record.recoveryUtcTicks > now)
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
            if (!allowed || PlayerFalling)
                return;
            TickWorm(dt);
            Vector3 position = player.transform.position;
            bool playerSafe = !sector.CanFightAt(position);
            if (playerSafe)
                currentHealth = sector.playerHealth;
            bool scan = (scanTime -= dt) <= 0f;
            if (scan)
                scanTime = .16f;

            foreach (var enemy in enemies)
            {
                if (enemy.Defeated)
                {
                    if (enemy.FallTime <= 0f)
                        continue;
                    enemy.FallTime = Mathf.Max(0f, enemy.FallTime - dt);
                    if (enemy.Motion != null)
                        enemy.Motion.Collapse(1f - enemy.FallTime / .48f);
                    else
                        enemy.Root.localScale = Vector3.one * Mathf.Max(.01f, enemy.FallTime / .48f);
                    if (enemy.FallTime <= 0f)
                    {
                        enemy.Root.gameObject.SetActive(false);
                        AwardVictoryGold(enemy.Setup, enemy.Position, true);
                    }
                    continue;
                }

                float playerDistance = Distance(position, enemy.Position);
                if (scan)
                {
                    bool dormant = !sector.Laboratory.CombatTerritoryResident ||
                        (playerDistance > 29f && Distance(enemy.Setup.position, enemy.Position) < .7f);
                    if (enemy.Dormant != dormant)
                    {
                        enemy.Dormant = dormant;
                        enemy.Root.gameObject.SetActive(!dormant);
                    }
                }
                if (enemy.Dormant)
                    continue;
                if (!enemy.IsWorm && !enemy.Awakened && !TickArrival(enemy, playerDistance, playerSafe, dt))
                    continue;

                bool exceedsLeash = Distance(enemy.Position, enemy.Setup.position) > enemy.Setup.leash ||
                    Distance(position, enemy.Setup.position) > enemy.Setup.leash + 2f;
                if (playerSafe || exceedsLeash || !enemy.Setup.InArena(position))
                {
                    Forget(enemy);
                    enemy.Returning = true;
                }
                else if (enemy.Returning && Distance(enemy.Position, enemy.Setup.position) < .55f)
                {
                    enemy.Returning = false;
                    enemy.ForgetTime = 1.25f;
                }
                if (enemy.Setup.boss && enemy.Returning && Distance(enemy.Position, enemy.Setup.position) < .55f)
                    enemy.HealthPoints = enemy.Setup.health;

                enemy.Cooldown -= dt;
                enemy.ForgetTime -= dt;
                enemy.HitTime -= dt;
                if (scan && !enemy.Returning && enemy.ForgetTime <= 0f)
                    ChooseTarget(enemy, position, playerDistance);

                var target = enemy.Target;
                bool allyValid = target != null && !target.Record.Defeated && !target.Recalling &&
                    sector.CanFightAt(target.Position);
                bool engaged = !enemy.Returning && !playerSafe && (allyValid || enemy.ThreatensPlayer);
                Vector3 goal = engaged ? (allyValid ? target.Position : position) : enemy.Setup.position;
                Vector3 delta = CreatureArmy.Horizontal(goal - enemy.Position);
                float melee = Reach * enemy.Setup.scale;
                float ranged = enemy.Motion?.ShotRange ?? 0f;
                if (enemy.AttackTime <= 0f)
                    enemy.Shooting = ranged > melee && delta.sqrMagnitude > melee * melee;
                float stop = engaged ? (enemy.Shooting ? ranged : melee) : .32f;
                bool inRange = engaged && delta.sqrMagnitude <= stop * stop &&
                    ClearStrike(enemy.Position, goal, allyValid ? null : playerCollider);
                UpdateDisplay(enemy, engaged);
                if (inRange && enemy.AttackTime <= 0f && enemy.Cooldown <= 0f)
                {
                    enemy.AttackTime = .001f;
                    enemy.Cooldown = enemy.Setup.attackInterval *
                        (enemy.Shooting ? 1.24f : (enemy.Motion?.StrikeDelay ?? 1f));
                }
                if (enemy.AttackTime > 0f && engaged)
                {
                    float previous = enemy.AttackTime;
                    enemy.AttackTime += dt;
                    float windup = enemy.Setup.attackWindup;
                    float impactAt = ImpactAt + windup;
                    float duration = StrikeDuration + windup;
                    if (enemy.Motion != null)
                        enemy.Motion.Attack(goal, Mathf.Clamp01((enemy.AttackTime - windup) / StrikeDuration), dt,
                            enemy.Shooting, royalPose: enemy.Setup.boss);
                    else
                        MoveWorm(enemy.Root, goal, Vector3.zero, .83f + .38f *
                            Mathf.Sin(Mathf.PI * enemy.AttackTime / StrikeDuration));
                    if (inRange && previous < impactAt && enemy.AttackTime >= impactAt)
                    {
                        if (enemy.Shooting) PlayShot(enemy.Position);
                        if (allyValid)
                            HurtMember(target, enemy.Setup.damage);
                        else
                            HurtPlayer(enemy.Setup.damage);
                    }
                    if (enemy.AttackTime >= duration)
                        enemy.AttackTime = 0f;
                    continue;
                }

                Vector3 step = delta.sqrMagnitude > stop * stop ?
                    CreatureArmy.Step(enemy.Position, delta, Mathf.Min(delta.magnitude, enemy.Setup.speed * dt)) : Vector3.zero;
                if (!sector.CanFightAt(enemy.Position + step) || !enemy.Setup.InArena(enemy.Position + step))
                    step = Vector3.zero;
                if (enemy.Setup.boss && step.sqrMagnitude < .000001f && enemy.Motion != null)
                    enemy.Motion.StandGuard(dt);
                else if (enemy.Motion != null)
                    enemy.Motion.UpdateEscort(step, 1.2f, 2.45f, dt);
                else
                    MoveWorm(enemy.Root, goal, step, 1f + .055f * Mathf.Sin(Time.time * 14f));
            }
        }

        private bool TickArrival(Enemy enemy, float distance, bool playerSafe, float dt)
        {
            if (enemy.RiseTime <= 0f)
            {
                if (playerSafe || distance > enemy.Setup.awareness ||
                    !ClearStrike(enemy.Setup.position, player.transform.position, playerCollider))
                    return false;
                Play(enemy.Setup.arrival == ArmySector.Arrival.Buried ? sector.soulBurst : sector.hitBurst,
                    enemy.Setup.position + Vector3.up * .32f, sector.defeatClip);
                enemy.Warning.enabled = true;
            }
            enemy.RiseTime += dt;
            float duration = enemy.Setup.arrival == ArmySector.Arrival.Slumped ? 1.08f : .78f;
            float progress = Mathf.Clamp01((enemy.RiseTime - .16f) / duration);
            enemy.Motion.Rise(enemy.Setup.arrival, enemy.Setup.position, enemy.SpawnOrientation, progress);
            enemy.Motion.SetFill(Color.Lerp(new Color(.53f, .20f, .91f), new Color(.19f, .16f, .13f), progress));
            enemy.Awakened = progress >= 1f;
            return enemy.Awakened;
        }

        internal void OnExcavation(Vector3 position)
        {
            if (sector.worm == null || wormDelay > 0f || harmlessTime > 0f ||
                (activeWorm != null && !activeWorm.Defeated) || UnityEngine.Random.value >= sector.wormChance)
                return;
            wormPosition = position;
            wormDelay = .54f;
            aggressiveWorm = sector.CanFightAt(position) && army.ActiveCount > 0;
            Play(sector.hitBurst, position, null);
        }

        private void TickWorm(float dt)
        {
            if (wormDelay > 0f)
            {
                wormDelay -= dt;
                if (wormDelay <= 0f)
                    EmergeWorm();
            }
            if (harmlessTime <= 0f)
                return;
            harmlessTime -= dt;
            if (harmlessTime <= 0f)
            {
                harmlessWorm.gameObject.SetActive(false);
                return;
            }

            Vector3 away = CreatureArmy.Horizontal(harmlessWorm.position - player.transform.position);
            if (away.sqrMagnitude < .01f)
                away = player.transform.forward;
            Vector3 step = CreatureArmy.Step(harmlessWorm.position, away, dt * 2.6f);
            float emerge = Mathf.Min(Mathf.Clamp01((1.2f - harmlessTime) * 5f), Mathf.Clamp01(harmlessTime * 6f));
            MoveWorm(harmlessWorm, harmlessWorm.position + away, step, emerge);
        }

        private void EmergeWorm()
        {
            if (!aggressiveWorm || army.ActiveCount == 0 || !sector.CanFightAt(player.transform.position))
            {
                if (harmlessWorm == null)
                    harmlessWorm = Object.Instantiate(sector.worm, sector.transform).transform;
                harmlessWorm.position = wormPosition;
                harmlessWorm.localScale = Vector3.one * .05f;
                harmlessWorm.gameObject.SetActive(true);
                harmlessTime = 1.2f;
                return;
            }

            if (activeWorm == null)
            {
                Transform root = Object.Instantiate(sector.worm, sector.transform).transform;
                activeWorm = new Enemy { Root = root, IsWorm = true };
                activeWorm.Warning = Billboard(sector.dangerIcon, root, "Danger", .38f);
                activeWorm.Health = HealthBar(root, false);
                enemies.Add(activeWorm);
            }
            activeWorm.Setup = new ArmySector.Encounter
            {
                id = "worm", position = wormPosition, health = 22, damage = 4,
                speed = 1.75f, awareness = 5f, leash = 7f
            };
            activeWorm.Root.position = wormPosition;
            activeWorm.Root.gameObject.SetActive(true);
            activeWorm.HealthPoints = activeWorm.Setup.health;
            activeWorm.Defeated = activeWorm.Returning = activeWorm.Dormant = false;
            activeWorm.ThreatensPlayer = true;
            activeWorm.Cooldown = .65f;
            activeWorm.FallTime = activeWorm.ForgetTime = 0f;
        }

        private static void MoveWorm(Transform root, Vector3 goal, Vector3 step, float stretch)
        {
            Vector3 direction = CreatureArmy.Horizontal(goal - root.position);
            if (direction.sqrMagnitude > .01f)
                root.rotation = Quaternion.LookRotation(direction);
            root.position += step;
            root.localScale = new Vector3(1f, Mathf.Max(.02f, stretch), 1f);
        }

        internal bool PlanMember(CreatureArmy.Member member, float dt, ref Vector3 goal)
        {
            Vector3 position = player.transform.position;
            float distance = Distance(member.Position, position);
            bool safe = !sector.CanFightAt(position);
            if (safe || distance > RecallRange)
                member.Recalling = true;
            else if (member.Recalling && distance < 3.2f)
                member.Recalling = false;

            member.StrikeCooldown -= dt;
            member.HitTime = Mathf.Max(0f, member.HitTime - dt);
            if (member.Recalling || safe)
            {
                member.Target = null;
                member.AttackTime = 0f;
                return false;
            }

            if (member.Target == null || !CanEngage(member.Target, position))
            {
                member.AttackTime = 0f;
                member.Target = null;
                if (scanTime < .16f - dt)
                    return false;
                member.Target = FindThreat(member.Position, position);
            }
            var enemy = member.Target;
            if (enemy == null)
                return false;
            goal = enemy.Position;
            float melee = Reach + (enemy.Setup.scale - 1f) * .22f;
            float distanceToEnemy = Distance(member.Position, goal);
            if (member.AttackTime <= 0f)
                member.Shooting = member.Motion.ShotRange > melee && distanceToEnemy > melee;
            float reach = member.Shooting ? member.Motion.ShotRange : melee;
            bool inRange = distanceToEnemy <= reach && ClearStrike(member.Position, goal);
            if (inRange && member.StrikeCooldown <= 0f && member.AttackTime <= 0f)
            {
                member.AttackTime = .001f;
                member.StrikeCooldown = Mathf.Lerp(1.38f, .8f, Mathf.InverseLerp(6, 22, member.Record.speed))
                    * (member.Shooting ? 1.24f : member.Motion.StrikeDelay);
            }
            if (member.AttackTime > 0f)
            {
                float previous = member.AttackTime;
                member.AttackTime += dt;
                member.Motion.Attack(goal, member.AttackTime / StrikeDuration, dt, member.Shooting);
                if (inRange && previous < ImpactAt && member.AttackTime >= ImpactAt)
                {
                    if (member.Shooting) PlayShot(member.Position);
                    HurtEnemy(enemy, Mathf.Max(2, Mathf.RoundToInt(member.Record.power * .73f)));
                }
                if (member.AttackTime >= StrikeDuration)
                    member.AttackTime = 0f;
                return true;
            }
            if (inRange)
                goal = member.Position;
            return false;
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
                if (score >= best)
                    continue;
                best = score;
                chosen = enemy;
            }
            return chosen;
        }

        private static bool CanEngage(Enemy enemy, Vector3 leader) =>
            !enemy.Defeated && !enemy.Returning && !enemy.Dormant && (enemy.Awakened || enemy.IsWorm) &&
            enemy.Setup.InArena(leader) && Distance(enemy.Position, leader) <= EngageRange;

        private void ChooseTarget(Enemy enemy, Vector3 playerPosition, float distance)
        {
            if (!enemy.ThreatensPlayer && distance <= enemy.Setup.awareness &&
                ClearStrike(enemy.Position, playerPosition, playerCollider))
            {
                enemy.ThreatensPlayer = true;
                exploration.ShowDanger();
            }

            enemy.Target = null;
            float range = Mathf.Min(enemy.Setup.awareness, distance + 1.2f);
            foreach (var member in army.Members)
            {
                if (member.Record.Defeated || member.Recalling || !sector.CanFightAt(member.Position) ||
                    !enemy.Setup.InArena(member.Position))
                    continue;
                float candidate = Distance(member.Position, enemy.Position);
                if (candidate < range && ClearStrike(enemy.Position, member.Position))
                {
                    range = candidate;
                    enemy.Target = member;
                }
            }
        }

        private static void Forget(Enemy enemy)
        {
            enemy.Target = null;
            enemy.ThreatensPlayer = false;
            enemy.AttackTime = 0f;
        }

        private void HurtEnemy(Enemy enemy, int damage)
        {
            if (enemy.Defeated)
                return;
            float shield = enemy.Motion?.ShieldReduction ?? 0f;
            enemy.HealthPoints = Mathf.Max(0, enemy.HealthPoints - Mathf.Max(1, Mathf.RoundToInt(damage * (1f - shield))));
            enemy.HitTime = .17f;
            Play(sector.hitBurst, enemy.Position + Raised, sector.hitClip);
            if (enemy.HealthPoints > 0)
                return;
            if (enemy.IsWorm)
                sector.economy?.TryCreditCoins(4);
            else
            {
                var reward = enemy.Setup.parts[(int)enemy.Setup.reward];
                if (!exploration.CreateCombatDrop(enemy.DropId, reward, enemy.Position))
                {
                    enemy.HealthPoints = 1;
                    return;
                }
            }
            enemy.Defeated = true;
            enemy.FallTime = .48f;
            enemy.Warning.enabled = enemy.Health.enabled = false;
            Play(sector.soulBurst, enemy.Position + Raised, null);
        }

        private void AwardVictoryGold(ArmySector.Encounter setup, Vector3 position, bool animate)
        {
            if (setup.victoryGold > 0 && sector.economy != null &&
                sector.economy.TryClaimCoinReward("victory/" + setup.id, setup.victoryGold) && animate)
                coinFeedback?.Play(position + Raised, position, setup.victoryGold);
        }

        private void HurtMember(CreatureArmy.Member member, int damage)
        {
            if (member.Record.Defeated)
                return;
            int hit = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - member.Motion.ShieldReduction)));
            int next = member.Record.damage + hit;
            Play(sector.hitBurst, member.Position + Raised, sector.hitClip);
            if (next < Mathf.Max(1, member.Record.health))
            {
                member.Record.damage = next;
                exploration.MarkArmyDirty();
                return;
            }
            exploration.DefeatMonster(member.Record, sector.freeRecoverySeconds);
            member.HitTime = .54f;
            member.Target = null;
            member.AttackTime = 0f;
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

        private void HurtPlayer(int damage)
        {
            if (PlayerFalling || sector.IsSafe(player.transform.position))
                return;
            currentHealth -= damage;
            Play(sector.hitBurst, player.transform.position + Raised, sector.hitClip);
            if (currentHealth > 0)
                return;
            defeatTime = 1.15f;
            defeatRotation = player.transform.rotation;
            player.StopMotion();
            exploration.ShowDefeat();
            player.SetInputSuppressed(true);
            exploration.SuspendForLaboratory(true);
            foreach (var enemy in enemies)
                Forget(enemy);
            if (sector.ghost != null)
                rescueGhost = Object.Instantiate(sector.ghost, player.transform.position + Vector3.up * .32f,
                    Quaternion.identity, sector.transform).transform;
            Play(sector.soulBurst, player.transform.position + Raised, sector.defeatClip);
        }

        private void UpdateDisplay(Enemy enemy, bool engaged)
        {
            enemy.Warning.enabled = (enemy.ThreatensPlayer || enemy.Setup.boss) && !enemy.Defeated;
            enemy.Health.enabled = engaged;
            bool preparing = enemy.Setup.attackWindup > 0f && enemy.AttackTime > 0f &&
                enemy.AttackTime < ImpactAt + enemy.Setup.attackWindup;
            enemy.Motion?.SetFill(enemy.HitTime > 0f ? new Color(.92f, .29f, .27f) :
                preparing ? new Color(.83f, .26f, .91f) : new Color(.20f, .12f, .15f));
            var rotation = Quaternion.LookRotation(exploration.View.transform.forward, exploration.View.transform.up);
            enemy.Warning.transform.rotation = rotation;
            enemy.Health.transform.rotation = rotation;
            enemy.Health.transform.localScale = new Vector3(.7f * enemy.HealthPoints / enemy.Setup.health, .06f, 1f);
        }

        private static SpriteRenderer Billboard(Sprite icon, Transform root, string name, float width)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(root, false);
            renderer.transform.localPosition = Vector3.up * 1.73f;
            renderer.sprite = icon;
            if (icon != null)
                renderer.transform.localScale = Vector3.one * (width / icon.bounds.size.x);
            renderer.enabled = false;
            return renderer;
        }

        private SpriteRenderer HealthBar(Transform root, bool boss)
        {
            var renderer = Billboard(SpriteUtility.White, root, "Health", 1f);
            renderer.transform.localPosition = Vector3.up * (boss ? 2.05f : 1.55f);
            renderer.color = boss ? new Color(.94f, .59f, .13f) : new Color(.88f, .19f, .21f);
            return renderer;
        }

        private void PlayShot(Vector3 position) => Play(sector.hitBurst, position + Raised, sector.shotClip);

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
                    particle = instance.GetComponent<ParticleSystem>();
                    foreach (var behaviour in instance.GetComponentsInChildren<CartoonFX.CFXR_Effect>(true))
                    {
                        behaviour.clearBehavior = CartoonFX.CFXR_Effect.ClearBehavior.None;
                        if (effect == sector.hitBurst)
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
            foreach (var enemy in enemies)
            {
                enemy.Motion?.DestroyWalk();
                if (enemy.Root != null)
                    Object.Destroy(enemy.Root.gameObject);
            }
            enemies.Clear();
            activeWorm = null;
            wormDelay = harmlessTime = defeatTime = 0f;
            if (harmlessWorm != null)
                Object.Destroy(harmlessWorm.gameObject);
            if (rescueGhost != null)
                Object.Destroy(rescueGhost.gameObject);
            harmlessWorm = rescueGhost = null;
            foreach (var particle in effects)
                if (particle != null)
                    Object.Destroy(particle.gameObject);
            effects.Clear();
        }

        private static class SpriteUtility
        {
            private static Sprite white;
            internal static Sprite White => white != null ? white : white = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height), new Vector2(.5f, .5f),
                Texture2D.whiteTexture.width);
        }
    }
}
