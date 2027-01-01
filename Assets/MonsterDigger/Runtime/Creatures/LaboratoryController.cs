using Brototo.Gameplay;
using Brototo.Monetization;
using Brototo.Recording;
using Brototo.Movement;
using MonsterDigger.Exploration;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    public sealed partial class LaboratoryController : MonoBehaviour
    {
        private enum Mode { Exploration, Preview, Settling, Entering, Assembly, Revival, Exiting }

        [SerializeField] private PlayerMovement player;
        [SerializeField] private PlayerCameraFollow follow;
        [SerializeField] private Camera view;
        [SerializeField] private Camera assemblyView;
        [SerializeField] private Transform entrance;
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private ExplorationEffects explorationEffects;
        [SerializeField] private BackgroundPause pause;
        [SerializeField] private LaboratoryCanopy canopy;
        [SerializeField] private GameObject explorationHud;
        [SerializeField] private LaboratoryAssemblyUI assemblyUI;
        [SerializeField] private LaboratoryTable table;
        [SerializeField] private LaboratoryRevival revival;
        [SerializeField] private Light playerKey;
        [SerializeField] private ArmySector sector;
        [SerializeField] private CemeteryTerritoryStreaming territoryStreaming;
        [SerializeField, Min(.25f)] private float entryRadius = 1.05f;
        [SerializeField, Min(.05f)] private float cameraDuration = .85f;

        private Mode mode;
        private bool armed = true;
        private float rebuildDelay = -1f;
        private float elapsed;
        private ArmyCombat.Enemy introducing;
        private float revealTime;
        private Vector3 bossScale;
        internal string BossName => introducing?.Setup.id switch
        {
            "skeleton-king" => "OSSOR",
            "murka-frankenstein" => "FRANKENSTEIN",
            "khepra-setek" => "SETEK",
            "sylva-varko" => "VARKO",
            "ignis-azrak" => "AZRAK",
            "titan-koro" => "KORO",
            _ => null
        };
        internal float IntroTime => revealTime;
        internal float BossHealth => CanOpenWorldMap && combat?.ArenaBoss is { Defeated: false } boss && boss.Root != null
            ? (float)boss.HealthPoints / boss.MaxHealth : -1f;

        private bool RevealBoss(float dt)
        {
            if (introducing == null)
            {
                if (combat == null) return false;
                bool available = CanOpenWorldMap && !exploration.IsDigging && follow.enabled && pause.CanOpenMenu;
                var rematch = combat.TickBossPad(dt, available);
                if (!available) return false;
                introducing = rematch ?? combat.ArenaAt(player.transform.position);
                if (introducing == null) return false;
                introducing.Gauge.Hide();
                bossScale = introducing.Root.localScale;
                if (rematch != null)
                {
                    introducing.Root.localScale = bossScale * .001f;
                    combat.Play(sector.gateBurst, introducing.Position + Vector3.up * .32f, sector.gateClip);
                }
                revealTime = 0;
                follow.FrameOverview();
                overhead = (view.transform.position, view.transform.rotation, view.fieldOfView);
                player.SetInputSuppressed(true);
                exploration.SuspendForLaboratory(true);
                follow.enabled = false;
                exploration.PlayMapReveal();
            }
            revealTime += dt;
            const float length = 3.15f;
            float t = Mathf.SmoothStep(0,1,Mathf.Min(revealTime,length-revealTime)/.9f);
            if (introducing.Root != null)
            {
                Vector3 center = introducing.Position + Vector3.up * 1.15f;
                Vector3 focus = center - view.transform.forward * Vector3.Distance(overhead.Position,player.transform.position);
                view.transform.position = Vector3.Lerp(overhead.Position,focus,t);
                view.fieldOfView = overhead.Fov * (1f-.1f*t);
                if (introducing.PreviousVictory != null)
                {
                    float appear = Mathf.SmoothStep(.001f, 1f, (revealTime - .38f) / .86f);
                    introducing.Root.localScale = bossScale * appear;
                }
                introducing.Motion.StandGuard(player.transform.position,dt,true);
                if (revealTime < length) return true;
                exploration.LearnMapPoint(introducing.Intro);
            }
            FinishBossReveal();
            return true;
        }

        private void FinishBossReveal()
        {
            if (introducing?.Root != null) introducing.Root.localScale = bossScale;
            introducing = null;
            view.fieldOfView = overhead.Fov;
            follow.enabled = true;
            follow.SnapToTarget();
            exploration.SuspendForLaboratory(false);
            player.SetInputSuppressed(false);
        }

        private (Vector3 Position, Quaternion Rotation, float Fov) overhead;
        private Vector3 arrivalPosition, sidePosition;
        private bool restored, revivalExit;
        private float keyIntensity, revivalExitFov;
        private readonly CreatureArmy army = new();
        private RevivedMonster arriving;
        private SectorGate gate, revealingGate;
        private ArmyCombat combat;
        private ActorShadows shadows;
        private MonumentalTomb tomb, massiveTomb;
        private readonly System.Collections.Generic.List<MonumentalTomb> sideTombs = new();

        internal MonumentalTomb AddTomb(ArmySector.CollectiveTomb contents)
        {
            var extra = new MonumentalTomb(sector,exploration,combat,contents);
            sideTombs.Add(extra);
            return extra;
        }

        internal void RemoveTomb(MonumentalTomb extra) => sideTombs.Remove(extra);

        internal void BindTreasures(GameObject root)
        {
            var wallet = sector.economy;
            var coins = wallet.GetComponent<CoinRewardFeedback>();
            root.GetComponentInChildren<EntrancePlaque>(true)?.Bind(exploration);
            foreach (var chest in root.GetComponentsInChildren<GuardedCemeteryChest>(true))
            {
                chest.Bind(exploration,wallet,coins);
                chest.PostGuards(combat);
            }
            foreach (var extra in root.GetComponentsInChildren<SideTomb>(true)) extra.Bind(this);
        }
        private FullscreenAds recoveryAds;
        private float gateDelay = -1f;
        private Vector3 startPosition;
        private Quaternion startRotation;
        internal Vector3? EscortPosition => revival?.EscortPosition ?? army.FirstPosition;
        internal bool CombatTerritoryResident => territoryStreaming == null || territoryStreaming.TerritorySurface != null;
        internal bool PlayerInAbandonedCemetery =>
            territoryStreaming != null ? territoryStreaming.PlayerOnDestination : !sector.IsSafe(player.transform.position);
        internal System.Collections.Generic.IReadOnlyList<CreatureArmy.Member> Companions => army.Members;
        internal bool PlayerInNecropolis => territoryStreaming != null && territoryStreaming.PlayerInNecropolis;
        private MonumentalTomb desertTomb, forestTomb;
        internal void BindSwamp(bool loaded)
        {
            if (loaded) combat.Spawn(sector.swampEncounters, 3);
            else combat.RemoveTerritoryParty("murka-");
        }

        internal void BindNecropolis(Necropolis area)
        {
            desertTomb = area == null ? null : new MonumentalTomb(sector, exploration, combat, area.tomb);
            if (area != null) combat.Spawn(area.encounters, 4);
            else combat.RemoveTerritoryParty("khepra-");
        }
        internal bool PlayerInTitanor => territoryStreaming != null && territoryStreaming.PlayerInTitanor;
        internal void BindTitanor(TitanRuins area)
        {
            if (area != null) combat.Spawn(area.encounters, 7);
            else combat.RemoveTerritoryParty("titan-");
        }
        internal bool PlayerInIgnis => territoryStreaming != null && territoryStreaming.PlayerInIgnis;
        internal void BindIgnis(InfernalLands area)
        {
            combat.Ignis = area;
            if (area != null) combat.Spawn(area.encounters, 6);
            else combat.RemoveTerritoryParty("ignis-");
        }
        internal bool PlayerInForest => territoryStreaming != null && territoryStreaming.PlayerInForest;
        internal void BindForest(WolfForest area)
        {
            forestTomb = area == null ? null : new MonumentalTomb(sector, exploration, combat, area.tomb);
            if (area != null) combat.Spawn(area.encounters, 5);
            else combat.RemoveTerritoryParty("sylva-");
        }
        internal bool WadingInSwamp => PlayerInSwamp && !PlayerInNecropolis &&
            territoryStreaming.Water != null && territoryStreaming.Water.Contains(player.transform.position);
        internal int CurrentWorld => PlayerInTitanor ? 7 : PlayerInIgnis ? 6 : PlayerInForest ? 5 : PlayerInNecropolis ? 4 :
            PlayerInSwamp ? 3 : PlayerInAbandonedCemetery ? 2 : 1;
        internal bool PlayerInSwamp => territoryStreaming != null && territoryStreaming.PlayerInSwamp;
        internal Renderer LaboratoryRoof => canopy.Roof;
        internal ArmySector Sector => sector;
        internal LaboratoryAssemblyUI AssemblyUI => assemblyUI;
        internal ExplorationHud Hud => explorationHud.GetComponent<ExplorationHud>();
        internal PlayerMovement ExplorationMotor => player;
        internal PlayerCameraFollow ExplorationFollow => follow;

        private void Awake()
        {
            if (assemblyView != null && table != null)
            {
                Transform lab = assemblyView.transform.parent;
                var feet = (table.Target(4).position + table.Target(5).position) * .5f;
                var center = Vector3.Lerp(feet, table.Target(0).position, .48f) + lab.right * .15f;
                var eye = center - lab.forward * 2.85f + Vector3.up * 3.34f;
                assemblyView.transform.SetPositionAndRotation(eye,
                    Quaternion.LookRotation(center - eye) * Quaternion.Euler(6.6f, 0, 0));
                assemblyView.fieldOfView = 45;
            }
            if (playerKey != null)
                keyIntensity = playerKey.intensity;
            startPosition = player.transform.position;
            startRotation = player.transform.rotation;
            if (sector != null)
            {
                sector.Laboratory = this;
                if (sector.contactShade != null)
                    shadows = new ActorShadows(sector.transform, sector.contactShade);
                gate = new SectorGate(sector.firstGate, entrance.position);
                combat = new ArmyCombat(sector, army, player, exploration, revival, sector.rigTemplate, ReturnToLaboratory);
            }
        }

        private void Update() => recoveryAds?.Tick();

        internal void CelebrateFind()
        {
            if (InCombat || !CanOpenWorldMap) return;
            bool audible = true;
            foreach (var member in army.Members)
            {
                if (member.Record.Defeated || member.Target != null) continue;
                member.Motion.BeginEscort(true);
                combat.Play(sector.soulBurst,member.Position+Vector3.up*.6f,audible ? sector.gateClip : null);
                audible = false;
            }
        }

        internal void WatchForGold(System.Action earned)
        {
            if (AdReady) recoveryAds.TryShowRewarded("merchant_gold", earned, null);
        }

        internal bool WatchForLegendaryDig(System.Action earned, System.Action<bool> closed)
        {
            if (!AdReady || recoveryAds == null || !exploration.CanReceiveParts) return false;
            exploration.Analytics?.Offer("legendary_dig", true);
            return recoveryAds.TryShowRewarded("legendary_dig", earned, closed);
        }

        internal void OfferInterstitial(string location)
        {
            if (!exploration.CanShowInterstitial || recoveryAds == null)
            {
                exploration.Analytics?.Ad(recoveryAds == null ? "unavailable" : "cooldown", location, false, null);
                return;
            }
            recoveryAds.TryShowInterstitial(location, null);
        }

        private void ReportAd(string stage, string placement, bool rewarded, MaxSdk.AdInfo info)
        {
            // A rewarded video can close without earning its reward and still counts as an ad.
            if (stage == "closed") exploration.FullscreenAdClosed();
            exploration.Analytics.Ad(stage, placement, rewarded, info);
        }

        internal bool AdReady => recoveryAds?.RewardedReady == true;

        internal bool WatchForBagSlot(System.Action<bool> closed)
        {
            if (!AdReady || !exploration.CanExpandBag) return false;
            bool alsoClaimsLegendary = exploration.BagSlotAlsoClaimsLegendary;
            return recoveryAds.TryShowRewarded("bag_slot", () => exploration.GrantBagSlot(alsoClaimsLegendary), closed);
        }

        internal void WatchForSupply(int index, System.Action earned)
        {
            if (mode == Mode.Assembly && AdReady && exploration.CanReceiveParts && exploration.SupplySeconds(index) == 0)
                recoveryAds.TryShowRewarded("laboratory_parts", earned, null);
        }

        internal void WatchFor(RevivedMonster dead)
        {
            if (!exploration.CanRecover(dead)) return;
            if (dead.SecondsToFree == 0) { FinishRecovery(dead); return; }
            if (!AdReady) return;
            recoveryAds.TryShowRewarded("creature_recovery", () => FinishRecovery(dead), null);
        }

        private void FinishRecovery(RevivedMonster dead)
        {
            var record = exploration.RecoverFallen(dead);
            if (record == null) return;
            army.Restore(table.Rig, revival, new[] { record }, exploration.AnatomyCatalog);
            var actor = army.Members[army.Members.Count - 1];
            var point = player.transform.position - player.transform.forward;
            var nav = sector.GetComponent<CemeteryTapMovement>();
            actor.Motion.creature.position = nav != null && nav.TrySampleWalkable(point, 1f, out var floor)
                ? floor : player.transform.position;
            combat.Play(sector.soulBurst, actor.Position + Vector3.up, sector.defeatClip);
        }

        internal bool CanBuyRecovery => combat?.CanBuyRecovery == true;
        internal bool CanShowRecoveryAd => sector != null && sector.RecoveryInReach && recoveryAds?.RewardedReady == true &&
            combat?.GetRecoveryCandidate() != null;
        internal void BuyRecovery() => combat?.BuyRecovery();
        internal void ShowRecoveryAd()
        {
            if (!CanShowRecoveryAd)
                return;
            var candidate = combat.GetRecoveryCandidate();
            recoveryAds.TryShowRewarded("creature_recovery", () => combat.RecoverRewarded(candidate), null);
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f)
                return;
            TickWorld(Time.deltaTime);
            combat?.TickPlayerHealth(Time.deltaTime, mode == Mode.Exploration && !exploration.Suspended);
            if (mode == Mode.Exploration && shadows != null)
                shadows.Draw(player.transform.position, army.Members, combat.Enemies);
            else
                shadows?.Hide();
        }

        private void TickWorld(float dt)
        {
            if (!restored)
            {
                restored = true;
                if (revival != null)
                    army.Restore(table.Rig, revival, exploration.Monsters, exploration.AnatomyCatalog);
                if (gate != null)
                {
                    if (sector.offerRewardedRecovery)
                        recoveryAds = new FullscreenAds(GetComponent<GameplayRecorder>(), pause, null, ReportAd);
                    BindTreasures(sector.gameObject);
                    combat.ReconcileRecoveryPayments();
                    bool open = exploration.GateOpened || exploration.Monsters.Count > 0;
                    gate.Restore(open);
                    if (open && !exploration.GateOpened)
                        exploration.MarkGateOpened();
                    territoryStreaming?.ResumeSavedTerritory();
                    combat.Spawn();
                    if (sector.tombLid != null && sector.tombReward != null)
                        tomb = new MonumentalTomb(sector, exploration, combat);
                    if (sector.massiveTomb?.lid != null && sector.massiveTomb.rewards?.Length > 0)
                        massiveTomb = new MonumentalTomb(sector, exploration, combat, sector.massiveTomb);
                    exploration.ProgressReset += ResetArmy;
                }
            }

#if UNITY_EDITOR
            if (gate != null && revealingGate == null && exploration.ApplyGateTest(sector))
            {
                gate.Restore(exploration.CanPassFirstGate);
                territoryStreaming?.InvalidateNavigation();
            }
#endif
            if (mode == Mode.Preview)
            {
                elapsed += dt;
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.Min(elapsed, 2.85f - elapsed) / .95f);
                view.transform.SetPositionAndRotation(Vector3.Lerp(overhead.Position, assemblyView.transform.position, blend),
                    Quaternion.Slerp(overhead.Rotation, assemblyView.transform.rotation, blend));
                view.fieldOfView = Mathf.Lerp(overhead.Fov, assemblyView.fieldOfView, blend);
                table.SetLighting(blend);
                if (elapsed >= 2.85f)
                {
                    if (exploration.ShouldPreviewFirstBuild)
                        exploration.LearnMapPoint("tutorial/complete-set");
                    ResumeExploration();
                    exploration.LabGuideStartedAt = Time.time;
                    armed = true;
                }
                return;
            }
            if (revealingGate != null)
            {
                bool blocked = revealingGate.Blocker.activeSelf;
                bool finished = revealingGate.Tick(follow, dt, GateImpact);
                if (blocked != revealingGate.Blocker.activeSelf)
                    territoryStreaming?.InvalidateNavigation();
                if (finished)
                {
                    if (revealingGate == gate) exploration.GateGuide = gate.Position;
                    ReleaseGateCamera();
                }
                return;
            }

            if (combat?.TickPlayerDefeat(dt) == true)
                return;
            revival?.WalkOut(dt);
            ReceiveArrival();
            if (mode == Mode.Exploration)
            {
                if (RevealBoss(dt)) return;
                combat?.Tick(dt, !exploration.Suspended);
                if (combat?.PlayerFalling == true)
                    return;
                TickEntrance(dt);
                tomb?.Tick(army, player.transform.position, dt);
                massiveTomb?.Tick(army, player.transform.position, dt);
                forestTomb?.Tick(army, player.transform.position, dt);
                desertTomb?.Tick(army, player.transform.position, dt);
                MonumentalTomb local = PlayerInForest ? forestTomb : PlayerInNecropolis ? desertTomb : massiveTomb;
                foreach (var extra in sideTombs)
                {
                    extra.Tick(army,player.transform.position,dt);
                    if (extra.Pushing) local = extra;
                }
                army.Tick(player, exploration.IsDigging, dt, combat, tomb, local);
                SwampWater water = territoryStreaming != null ? territoryStreaming.Water : null;
                if (water != null && water.SampleParty())
                {
                    water.Step(player.transform, true);
                    foreach (var member in army.Members)
                        if (!member.Record.Defeated)
                            water.Step(member.Motion.creature, false);
                }
                if (gate != null && TickGateDelay(dt))
                    return;
                if ((exploration.GateGuide.HasValue || exploration.LabGuideStartedAt.HasValue) &&
                    !sector.IsSafe(player.transform.position))
                {
                    exploration.GateGuide = null;
                    exploration.LabGuideStartedAt = null;
                }
            }

            switch (mode)
            {
                case Mode.Exploration:
                    if (!exploration.GateOpened && !exploration.Suspended && !exploration.IsDigging &&
                        exploration.ShouldPreviewFirstBuild && !exploration.KnowsMapPoint("tutorial/complete-set") &&
                        pause.CanOpenMenu && CanPreviewLab)
                    {
                        PreviewLab("tutorial");
                        break;
                    }
                    Vector3 offset = player.transform.position - entrance.position;
                    offset.y = 0;
                    if (offset.sqrMagnitude > (entryRadius + .48f) * (entryRadius + .48f))
                        armed = true;
                    if (rebuildDelay >= 0f)
                    {
                        if (offset.sqrMagnitude > entryRadius * entryRadius) rebuildDelay = -1f;
                        else if (arriving == null && pause.CanOpenMenu)
                        {
                            rebuildDelay -= dt;
                            if (rebuildDelay <= 0f && gateDelay < 0f) armed = true;
                            else rebuildDelay = Mathf.Max(0f, rebuildDelay);
                        }
                    }
                    if (offset.sqrMagnitude < 3.24f)
                        combat?.RecoverAtLaboratory();
                    if (armed && offset.sqrMagnitude <= entryRadius * entryRadius && pause.CanOpenMenu && !exploration.IsDigging)
                    {
                        player.SetInputSuppressed(true);
                        exploration.SuspendForLaboratory(true);
                        exploration.LabGuideStartedAt = null;
                        exploration.DepositAtLaboratory();
                        mode = Mode.Settling;
                    }
                    break;
                case Mode.Settling:
                    if (player.Speed <= .06f)
                        BeginApproach();
                    break;
                case Mode.Entering:
                    MoveCamera(dt, isEntering: true);
                    break;
                case Mode.Assembly:
                    combat?.RecoverAtLaboratory();
                    revival?.Ready(exploration.CanBuild);
                    assemblyUI.ProjectSlots();
                    if (revival != null && !assemblyUI.Dragging && revival.Pressed(view))
                        Revive();
                    break;
                case Mode.Revival:
                    revival.Tick(dt);
                    UpdateRevivalView();
                    break;
                case Mode.Exiting:
                    MoveCamera(dt, isEntering: false);
                    break;
            }
        }

        private void ReceiveArrival()
        {
            if (arriving == null)
                return;
            var actor = revival.TakeArrival();
            if (actor == null)
                return;
            army.Add(arriving, actor);
            if (exploration.GateOpened || !exploration.ProtectFirstJourney)
                OfferInterstitial("laboratory_revive");
            if (gate != null && exploration.Monsters.Count == 1 && !exploration.GateOpened)
                gateDelay = 2.45f;
            arriving = null;
        }

        private bool TickGateDelay(float dt)
        {
            if (gateDelay < 0f || !pause.CanOpenMenu)
                return false;
            gateDelay = Mathf.Max(0f, gateDelay - dt);
            if (gateDelay > 0f)
                return false;
            gateDelay = -1f;
            exploration.MarkGateOpened();
            if (exploration.TestingGates) return false;
            BeginGateReveal(gate);
            return true;
        }

        internal bool TryRevealGate(SectorGate next)
        {
            if (!isActiveAndEnabled || !CanOpenWorldMap || exploration.IsDigging ||
                !follow.enabled || !pause.CanOpenMenu) return false;
            BeginGateReveal(next);
            return true;
        }

        private void BeginGateReveal(SectorGate next)
        {
            revealingGate = next;
            player.SetInputSuppressed(true);
            exploration.SuspendForLaboratory(true);
            next.Begin(follow, exploration);
        }

        internal void CancelGateReveal(SectorGate target)
        {
            if (revealingGate == null || revealingGate != target) return;
            revealingGate.Finish(follow);
            ReleaseGateCamera();
        }

        private void ReleaseGateCamera()
        {
            revealingGate = null;
            exploration.SuspendForLaboratory(false);
            player.SetInputSuppressed(false);
        }

        private void GateImpact(Vector3 position) => combat.Play(sector.gateBurst, position, sector.gateClip);

        internal bool CanOpenWorldMap => mode == Mode.Exploration && !exploration.Suspended &&
            revealingGate == null && combat?.PlayerFalling != true;
        internal System.Collections.Generic.IReadOnlyList<ArmyCombat.Enemy> Opponents => combat?.Enemies;
        internal bool InCombat => combat?.IsEngaged == true;
        internal bool CanOpenMerchant => CanOpenWorldMap && !exploration.IsDigging &&
            !InCombat && !PlayerInAbandonedCemetery;

        internal bool CanTravelFromMap => CanOpenWorldMap && !exploration.IsDigging &&
            exploration.CanPassFirstGate && gate?.Blocker.activeSelf == false && !InCombat;

        internal Vector3 MapReturnPosition
        {
            get
            {
                Vector3 position = entrance.position + (startPosition - entrance.position).normalized * 2.05f;
                position.y = startPosition.y;
                return position;
            }
        }

        internal bool CanRescue => exploration.NeedsRescue && CanOpenWorldMap && !exploration.IsDigging;

        internal bool TryWorldMapTravel(Vector3 destination, bool rescue = false)
        {
            if ((!CanTravelFromMap && !(rescue && CanRescue && sector.IsSafe(destination))) || (territoryStreaming != null && !territoryStreaming.ReadyForTravel(destination)))
                return false;
            territoryStreaming?.Water?.ForgetParty();
            player.RestorePose(destination, player.transform.rotation);
            territoryStreaming?.RememberTravelDestination();
            army.Regroup(destination, player.transform.rotation);
            follow.SnapToTarget();
            return true;
        }

        internal void HidePartyForMerchant(System.Collections.Generic.List<Renderer> hidden)
        {
            Hide(player.transform);
            foreach (var member in army.Members)
                Hide(member.Motion.creature);

            void Hide(Transform root)
            {
                if (root == null) return;
                foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                {
                    if (renderer.forceRenderingOff) continue;
                    renderer.forceRenderingOff = true;
                    hidden.Add(renderer);
                }
            }
        }

        internal bool HasCompanionBeyond(float north)
        {
            foreach (var member in army.Members)
                if (!member.Record.Defeated && member.Position.z >= north)
                    return true;
            return false;
        }

        private void ReturnToLaboratory()
        {
            Vector3 position = MapReturnPosition;
            player.RestorePose(position, startRotation);
            army.Regroup(position, startRotation);
            follow.SnapToTarget();
            exploration.SuspendForLaboratory(false);
            player.SetInputSuppressed(false);
            combat.RecoverAtLaboratory();
        }

        private int entranceZone;
        private EpicCage leftCell, rightCell;

        private void TickEntrance(float dt)
        {
            if (territoryStreaming == null || revival == null || recoveryAds == null) return;
            int zone = territoryStreaming.NearbyEntrance(out float shore);
            Vector3 position = player.transform.position;
            if (position.z - shore > (zone == entranceZone ? 23f : 17f)) zone = 0;
            if (zone != entranceZone)
            {
                ClearEntrance();
                if (zone == 0) return;
                entranceZone = zone;
                var families = zone switch
                {
                    2 => ("Skeleton", "Golem"),
                    3 => ("Frankenstein", "Skeleton"),
                    4 => ("Mummy", "Demon"),
                    6 => ("Ashborn", "InfernalGuard"),
                    _ => ("Werewolf", "Frankenstein")
                };
                leftCell = Build(-1, families.Item1);
                rightCell = Build(1, families.Item2);
                territoryStreaming.InvalidateNavigation();
            }
            if (leftCell == null && rightCell == null) return;
            bool idle = !exploration.Suspended && !exploration.IsDigging && pause.CanOpenMenu &&
                !player.IsMoveRequested && player.Speed < .1f;
            leftCell?.Tick(position,idle,recoveryAds,dt);
            rightCell?.Tick(position,idle,recoveryAds,dt);

            EpicCage Build(int side, string family)
            {
                string receipt = "captive/" + zone + (side < 0 ? "/left" : "/right");
                if (exploration.KnowsMapPoint(receipt)) return null;
                var parts = exploration.CaptiveBody(family);
                if (parts == null) return null;
                // Keep the pads clear of the waystone, swamp lanterns, sentinels and firs.
                float depth = zone switch
                {
                    2 => 7.77f,
                    3 => 7.1f,
                    4 => 6.7f,
                    _ => 8.97f
                };
                Vector3 center = new(side * 1.94f, 0, shore + depth);
                return new EpicCage(receipt,center,parts,assemblyUI.AdIcon,exploration,revival,army,combat,sector,table.Rig);
            }
        }

        private void ClearEntrance()
        {
            if (entranceZone == 0) return;
            leftCell?.Dispose();
            rightCell?.Dispose();
            leftCell = rightCell = null;
            entranceZone = 0;
            if (territoryStreaming != null) territoryStreaming.InvalidateNavigation();
        }

        private void ResetArmy()
        {
            ClearEntrance();
            territoryStreaming?.Water?.ForgetParty();
            army.Dispose();
            combat.Dispose();
            gateDelay = -1f;
            CancelGateReveal(revealingGate);
            gate.Restore(exploration.CanPassFirstGate);
            tomb?.Reset();
            massiveTomb?.Reset();
            foreach (var extra in sideTombs) extra.Reset();
            desertTomb?.Reset();
            forestTomb?.Reset();
            combat.Spawn();
            if (territoryStreaming?.SwampSurface != null) BindSwamp(true);
        }

        internal bool CanPreviewLab => CanOpenWorldMap && follow.enabled && !InCombat &&
            sector.IsSafe(player.transform.position);

        internal void PreviewLab(string source)
        {
            exploration.Analytics?.Track("lab_preview", ("source", source), ("parts", exploration.DistinctPartCount));
            player.SetInputSuppressed(true);
            exploration.SuspendForLaboratory(true);
            FocusLaboratory();
            mode = Mode.Preview;
            elapsed = 0;
        }

        private void FocusLaboratory()
        {
            follow.FrameOverview();
            overhead = (view.transform.position, view.transform.rotation, view.fieldOfView);
            arrivalPosition = player.transform.position;
            follow.enabled = false;
            explorationEffects.enabled = false;
            canopy.SetAssemblyOpen(true);
            explorationHud.SetActive(false);
            table.gameObject.SetActive(true);
        }

        private void BeginApproach()
        {
            FocusLaboratory();
            Vector3 right = assemblyView.transform.parent.right;
            float side = Vector3.Dot(arrivalPosition - table.transform.position, right) < 0 ? -1f : 1f;
            sidePosition = arrivalPosition + right * (side * 1.66f);
            exploration.Analytics?.Screen("laboratory");
            assemblyUI.Show(view);
            elapsed = 0f;
            mode = Mode.Entering;
        }

        private void MoveCamera(float dt, bool isEntering)
        {
            elapsed += dt;
            float progress = Mathf.Clamp01(elapsed / cameraDuration);
            float blend = Mathf.SmoothStep(0f, 1f, isEntering ? progress : 1f - progress);
            player.transform.position = Vector3.Lerp(arrivalPosition, sidePosition, blend);
            if (revivalExit && progress > .67f)
                canopy.SetAssemblyOpen(false);
            table.SetLighting(blend);
            revival?.Present(blend);
            if (playerKey != null)
                playerKey.intensity = keyIntensity * (1f - blend);
            view.transform.SetPositionAndRotation(Vector3.Lerp(overhead.Position, assemblyView.transform.position, blend),
                Quaternion.Slerp(overhead.Rotation, assemblyView.transform.rotation, blend));
            view.fieldOfView = Mathf.Lerp(overhead.Fov, revivalExit ? revivalExitFov : assemblyView.fieldOfView, blend);
            assemblyUI.Fade(revivalExit ? 0f : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.28f, .95f, blend)),
                isEntering && progress >= 1);
            assemblyUI.ProjectSlots();
            if (progress < 1)
                return;
            if (isEntering)
                mode = Mode.Assembly;
            else
                ResumeExploration();
        }

        public void Leave()
        {
            if (mode != Mode.Assembly)
                return;
            revival?.Ready(false);
            assemblyUI.Fade(1f, false);
            elapsed = 0;
            mode = Mode.Exiting;
        }

        public void Revive()
        {
            if (mode != Mode.Assembly || revival == null)
                return;
            int power = exploration.Anatomy.Stats.Power;
            if (!exploration.TryRevive(out arriving))
                return;
            mode = Mode.Revival;
            assemblyUI.Fade(1, false);
            assemblyUI.PrepareRevivalPower(power);
            revival.Ready(false);
            revival.StartSequence(table);
        }

        private void UpdateRevivalView()
        {
            float focus = revival.CameraFocus;
            view.fieldOfView = assemblyView.fieldOfView - 2.6f * focus + .55f * revival.CameraImpulse;
            assemblyUI.Fade(revival.InventoryVisibility, false);
            assemblyUI.ShowRevivalPower(revival.ShowcaseVisibility);
            if (!revival.Departing)
                return;
            revivalExitFov = view.fieldOfView;
            table.OpenNextDraft();
            revivalExit = true;
            elapsed = 0f;
            mode = Mode.Exiting;
        }

        private void ResumeExploration()
        {
            bool visitedTable = mode != Mode.Preview;
            if (mode != Mode.Settling)
            {
                player.RestorePose(arrivalPosition, player.transform.rotation);
                table.SetLighting(0);
                revival?.Present(0f);
                if (playerKey != null)
                    playerKey.intensity = keyIntensity;
                view.transform.SetPositionAndRotation(overhead.Position, overhead.Rotation);
                view.fieldOfView = overhead.Fov;
                assemblyUI.ShowRevivalPower(0f);
                follow.enabled = true;
                explorationEffects.enabled = true;
                canopy.SetAssemblyOpen(false);
                explorationHud.SetActive(true);
                assemblyUI.gameObject.SetActive(false);
                table.gameObject.SetActive(false);
            }
            exploration.Analytics?.Screen("world");
            rebuildDelay = revivalExit && exploration.ReadyForFirstBuild ? 2f : -1f;
            armed = false;
            revivalExit = false;
            mode = Mode.Exploration;
            exploration.SuspendForLaboratory(false);
            if (visitedTable) exploration.ReturnUnusedParts();
            player.SetInputSuppressed(false);
        }

        private void OnDestroy()
        {
            if (exploration != null)
                exploration.ProgressReset -= ResetArmy;
            shadows?.Dispose();
            recoveryAds?.Dispose();
            combat?.Dispose();
            army.Dispose();
        }

        private void OnDisable()
        {
            shadows?.Hide();
            ClearEntrance();
            if (introducing != null && view != null && follow != null && player != null && exploration != null)
                FinishBossReveal();
            CancelGateReveal(revealingGate);
            if (Application.isPlaying && mode != Mode.Exploration && view != null && follow != null &&
                exploration != null && explorationEffects != null && player != null && canopy != null &&
                table != null && assemblyUI != null && explorationHud != null)
            {
                if (revival != null && (mode == Mode.Revival || revivalExit))
                {
                    revival.RecoverInterruptedRevival();
                    if (mode == Mode.Revival)
                        table.OpenNextDraft();
                }
                ResumeExploration();
            }
        }
    }
}
