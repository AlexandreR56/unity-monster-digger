using System;
using System.Collections.Generic;
using System.IO;
using Brototo.Gameplay;
using Brototo.Movement;
using MonsterDigger.Creatures;
using UnityEngine;
using Stage = MonsterDigger.Exploration.ExcavationSite.Stage;

namespace MonsterDigger.Exploration
{
    public sealed partial class GravediggerExploration : MonoBehaviour
    {
        [SerializeField] private PlayerMovement player;
        [SerializeField] private GravediggerToolPose tools;
        [SerializeField] private ExplorationEffects effects;
        [SerializeField] private Transform bag;
        [SerializeField] private Transform laboratory;
        [SerializeField] private ExcavationSite[] sites;
        [SerializeField] private BodyPartDefinition[] anatomyCatalog = Array.Empty<BodyPartDefinition>();
        [SerializeField] private ExcavationHolePalette holePalette;
        public const float DefaultRadarRange = 5.8f / 3f;
        private const float PickupRangeSquared = 1.17f * 1.17f;
        internal const float CombatPickupRange = 1.5f;
        [SerializeField, Min(.5f)] private float radarRange = DefaultRadarRange;
        [SerializeField, Min(.1f)] private float waveDuration = .53f;
        [SerializeField, Min(.1f)] private float slowPulse = 1.75f;
        [SerializeField, Min(.1f)] private float fastPulse = .65f;
        [SerializeField, Min(.2f)] private float digReach = .88f;
        [SerializeField, Min(.2f)] private float digDuration = 3f;
        [SerializeField, Min(1)] private int capacity = 10;
        [SerializeField] private bool persist = true;
        [Header("Assembly Testing")]
        [SerializeField, Tooltip("Makes every assembly part available in a temporary draft. Saved parts and reservations are kept.")]
        private bool unlimitedAssemblyParts;
#if UNITY_EDITOR
        [Header("World Testing")]
        [SerializeField, Tooltip("Open all playable gates and travel destinations in Play Mode. Disabling takes effect back in the Safe Zone. Does not grant boss victories.")]
        private bool unlockAllGates;

        internal bool TestingGates { get; private set; }
        internal event Action GateTestChanged;

        internal bool ApplyGateTest(ArmySector sector)
        {
            if (unlockAllGates == TestingGates) return false;
            // Do not trap a tester behind a gate that the save has never opened.
            if (!unlockAllGates && !sector.IsSafe(PlayerPosition)) return false;
            TestingGates = unlockAllGates;
            GateTestChanged?.Invoke();
            return true;
        }
#else
        internal bool TestingGates => false;
#endif

        private readonly List<ExcavationSite> pulseTargets = new();
        private readonly List<ExcavationSite> carried = new();
        private readonly List<ExcavationSite> discarded = new();
        private readonly List<ExcavationSite> blockedPickups = new();
        internal IReadOnlyList<ExcavationSite> BlockedPickups => blockedPickups;
        private const float DiscardLifetime = 120f;
        internal IReadOnlyList<ExcavationSite> Discarded => discarded;
        internal IReadOnlyList<ExcavationSite> Carried => carried;
        private ExcavationSite nearby, requestedDig;
        private ExcavationSite digging, revealedReward;
        private readonly Queue<ExcavationSite> pendingRewards = new();
        private float digTime;
        private bool shovelReservedForCombat;
        private CharacterController digMotor;
        private Vector3 digStance;
        private float stillTime;
        private float sampleTime;
        private float pulseTimer;
        private float waveAge;
        private float proximity;
        private bool waveActive;
        private bool revealedOnWave;
        private bool searchVisible = true;
        private Vector3 waveCenter;
        private long sequence;
        private bool dirty;
        private bool canWrite = true;
        private bool preservePrimary;
        private string savePath;
        private static string DefaultSavePath =>
            Path.Combine(Application.persistentDataPath, "Brototo", "cemetery-finds.json");
        private const int Schema = 7;
        private readonly HashSet<string> mapDiscoveries = new(StringComparer.Ordinal);
        // A fallen recipe owns no inventory slots. Its sources may already have respawned.
        private const int FallenLimit = 10;
        private readonly List<RevivedMonster> fallen = new();
        private readonly List<StoredFind> labStock = new();
        internal IReadOnlyList<RevivedMonster> Fallen => fallen;
        internal bool CanRecover(RevivedMonster dead) => canWrite && dead != null && monsters.Count < ArmyLimit && fallen.Contains(dead);
        [SerializeField, Min(1)] private int supplyMinutes = 10;
        private readonly long[] supplyDeadlines = new long[2];
        internal int SupplySeconds(int index) => Mathf.Max(0, (int)Math.Ceiling((supplyDeadlines[index] - DateTime.UtcNow.Ticks) / (double)TimeSpan.TicksPerSecond));

        private readonly List<RevivedMonster> monsters = new();
        private bool suspended;
        private CemeteryTerritoryStreaming territoryStreaming;
        private bool gateOpened, firstRecoveryUsed, abandonedCemetery, inSwamp, inNecropolis, inForest, inIgnis, inTitanor;
        private readonly List<ExcavationSite> activeSites = new();
        private ExcavationSite encounterTemplate;
        private const string LegendaryDigId = "legendary/offer";
        private ExcavationSite legendaryDig;
        private BodyPartDefinition restoredLegendaryPart;
        private LaboratoryController legendaryLaboratory;
        private bool legendaryDigClaimed, leftSafeSinceLegendaryClaim, legendaryAdPending;
        private bool watchAfterLegendaryDig;
        internal GameplayAnalytics Analytics { get; private set; }
        internal int ZoneNumber => inTitanor ? 7 : inIgnis ? 6 : inForest ? 5 : inNecropolis ? 4 : inSwamp ? 3 : abandonedCemetery ? 2 : 1;
        internal event Action ProgressReset;
        internal event Action<string> CombatDropSaved;
        internal bool GateOpened => gateOpened;
        internal bool CanPassFirstGate => gateOpened || TestingGates;
        internal bool ResumeAbandonedCemetery => abandonedCemetery;
        internal bool ResumeSwamp => inSwamp && CemeteryRoyalCrossing.Unlocked(this);

        internal bool ResumeNecropolis => inNecropolis && ResumeSwamp && KnowsMapPoint(Necropolis.Ruins);
        internal bool ResumeForest => inForest && ResumeNecropolis && HasCombatDrop(Necropolis.Victory);
        internal bool ResumeTitanor => inTitanor && ResumeIgnis && HasCombatDrop(InfernalLands.Victory);
        internal bool ResumeIgnis => inIgnis && ResumeForest && HasCombatDrop(WolfForest.Victory);
        internal void RememberTerritory(bool abandoned, bool swamp, bool necropolis, bool forest, bool ignis, bool titanor)
        {
            if (TestingGates) return;
            if (abandonedCemetery == abandoned && inSwamp == swamp && inNecropolis == necropolis && inForest == forest && inIgnis == ignis && inTitanor == titanor) return;
            int previousZone = ZoneNumber;
            abandonedCemetery = abandoned;
            inSwamp = swamp;
            inNecropolis = necropolis;
            inForest = forest;
            inIgnis = ignis;
            inTitanor = titanor;
            if (previousZone != ZoneNumber) Analytics?.Track("zone_enter", ("from_zone", previousZone));
            MarkArmyDirty();
        }
        internal bool NeedsRescue => monsters.Count == 0 && KnowsMapPoint("tutorial/army-lost") &&
            !KnowsMapPoint("tutorial/home");
        internal void PlayMapReveal() => effects.MapReveal();
        internal bool KnowsMapPoint(string id) => mapDiscoveries.Contains(id);

        internal void LearnMapPoint(string id)
        {
            if (mapDiscoveries.Add(id))
                MarkArmyDirty();
        }

        internal int DiscoveredAnatomicalSlots(string sectorPrefix, bool excludePrefix)
        {
            int mask = 0;
            foreach (var site in activeSites)
            {
                bool matches = site.SiteId.StartsWith(sectorPrefix ?? string.Empty, StringComparison.Ordinal);
                if (site == rareSite || site.IsCombatDrop || site.State < Stage.Unearthed || site.Anatomy == null ||
                    (excludePrefix && (site.SiteId.StartsWith("sector3/dig-", StringComparison.Ordinal) ||
                        site.SiteId.StartsWith("sector4/dig-", StringComparison.Ordinal) ||
                        site.SiteId.StartsWith("sector5/dig-", StringComparison.Ordinal) ||
                        site.SiteId.StartsWith("sector7/dig-", StringComparison.Ordinal) ||
                        site.SiteId.StartsWith("sector6/dig-", StringComparison.Ordinal))) ||
                    matches == excludePrefix)
                    continue;
                mask |= 1 << (int)site.Anatomy.Slot;
            }

            return CountSlots(mask);
        }

        private static int CountSlots(int mask)
        {
            int count = 0;
            for (; mask != 0; mask &= mask - 1)
                count++;
            return count;
        }
        internal Vector3? GateGuide { get; set; }
        internal float? LabGuideStartedAt { get; set; }
        private readonly List<BodyPartDefinition> promoted = new();
        private BodyPartDefinition[] baseParts;
        private const int StarterGuarantee = 6;
        private int starterProgress;

        internal void ConfigureStarterSites(ArmySector sector)
        {
            baseParts = anatomyCatalog;
            foreach (var site in sites)
                site.LootZone = sector.IsSafe(site.Surface) ? 0 : 1;
        }

        internal BodyPartDefinition Definition(string id)
        {
            var known = Array.Find(anatomyCatalog, part => part != null && part.DefinitionId == id);
            if (known != null || string.IsNullOrEmpty(id)) return known;
            // Legacy IDs remain valid. A field find can also carry its world after the rarity.
            BodyPartDefinition variant;
            int origin = id.LastIndexOf('@');
            if (origin > 0)
            {
                if (id.IndexOf('@') != origin || !int.TryParse(id.Substring(origin + 1), out int world) ||
                    world < 3 || world > 7) return null;
                var source = Definition(id.Substring(0, origin));
                if (source == null) return null;
                variant = source.FromWorld(world);
            }
            else
            {
                int separator = id.LastIndexOf('#');
                if (separator <= 0 || !Enum.TryParse(id.Substring(separator + 1), out PartRarity tier) ||
                    tier < PartRarity.Uncommon || tier > PartRarity.Legendary) return null;
                string key = id.Substring(0, separator);
                var source = Array.Find(baseParts, part => part != null && part.DefinitionId == key);
                if (source == null || source.Rarity >= tier) return null;
                variant = source.Promote(tier);
            }
            promoted.Add(variant);
            Array.Resize(ref anatomyCatalog, anatomyCatalog.Length + 1);
            anatomyCatalog[^1] = variant;
            return variant;
        }

        private void OnDestroy()
        {
            Analytics?.Dispose();
            foreach (var variant in promoted) Destroy(variant);
        }

        internal BodyPartDefinition WithQuality(BodyPartDefinition part, PartRarity quality)
        {
            if (part == null || part.Rarity >= quality) return part;
            // The sixth dig may already have rolled a promoted Uncommon. Keep one suffix per save ID.
            string key = part.DefinitionId;
            int suffix = key.IndexOf('#');
            if (suffix > 0) key = key.Substring(0, suffix);
            return Definition(key + "#" + quality);
        }

        private BodyPartDefinition WorldPart(BodyPartDefinition part, int world, PartRarity quality)
        {
            if (part == null) return null;
            if (part.OriginWorld > 0)
            {
                string key = part.DefinitionId;
                part = Definition(key.Substring(0, key.LastIndexOf('@')));
            }
            var variant = WithQuality(part, quality);
            return world < 3 || variant == null ? variant : Definition(variant.DefinitionId + "@" + world);
        }

        private void RollFind(ExcavationSite site)
        {
            if (baseParts == null || site.LootZone < 0 || site.Anatomy == null) return;
            var quality = ExcavationLoot.Quality(site.LootZone, rareWeight, UnityEngine.Random.value);
            var part = ExcavationLoot.Draw(baseParts, site.Anatomy, site.LootZone, quality);
            site.RestoreAnatomy(WorldPart(part, site.LootZone, quality));
        }

        // A single radar wave can reveal several sites. Count only finished safe-area digs.
        private bool RecordStarterDig(ExcavationSite site)
        {
            if (site.LootZone != 0 || site.Anatomy == null || starterProgress >= StarterGuarantee)
                return false;
            if (site.Anatomy.Rarity >= PartRarity.Rare)
            {
                starterProgress = StarterGuarantee;
                return false;
            }
            return ++starterProgress == StarterGuarantee;
        }

        private float armySaveAt;
        internal bool TrySaveArmy() => SaveSnapshot(inventory.Draft);
        private const long InterstitialBreakTicks = 30 * TimeSpan.TicksPerMinute;
        private long interstitialCooldownUtc, lastInterstitialActivityUtc, savedInterstitialActivityUtc;
        private float nextInterstitialActivitySample;
        internal bool CanShowInterstitial => !ProtectedStart && InterstitialElapsedTicks(DateTime.UtcNow.Ticks) > TimeSpan.TicksPerMinute;

        internal void OfferActionInterstitial(string location)
        {
            if (InterstitialElapsedTicks(DateTime.UtcNow.Ticks) >= 3 * TimeSpan.TicksPerMinute &&
                TryGetComponent<LaboratoryController>(out var controller))
                controller.OfferInterstitial(location);
        }

        private long InterstitialElapsedTicks(long now)
        {
            RecordInterstitialActivity(now);
            return now - interstitialCooldownUtc;
        }

        private void RecordInterstitialActivity(long now)
        {
            bool restartCooldown = lastInterstitialActivityUtc == 0 || now < lastInterstitialActivityUtc ||
                now - lastInterstitialActivityUtc > InterstitialBreakTicks ||
                interstitialCooldownUtc == 0 || interstitialCooldownUtc > now;
            if (restartCooldown) interstitialCooldownUtc = now;
            lastInterstitialActivityUtc = now;
            if (persist && canWrite && (restartCooldown || now - savedInterstitialActivityUtc >= 30 * TimeSpan.TicksPerSecond))
                MarkArmyDirty();
        }

        internal void FullscreenAdClosed()
        {
            long now = DateTime.UtcNow.Ticks;
            RecordInterstitialActivity(now);
            interstitialCooldownUtc = now;
            Commit();
        }

        internal void SaveArmy() => Commit();
        internal void MarkArmyDirty()
        {
            if (armySaveAt <= 0f)
                armySaveAt = Time.unscaledTime + .85f;
            dirty = true;
        }
        internal void MarkGateOpened()
        {
#if UNITY_EDITOR
            if (!gateOpened) LogMilestone(1);
#endif
            gateOpened = true;
            Commit();
        }

        private void RememberFallen(RevivedMonster monster)
        {
            if (fallen.Count == FallenLimit) fallen.RemoveAt(0);
            fallen.Add(monster);
        }

        internal void LoseMonster(RevivedMonster monster, Vector3 position)
        {
            monster.damage = Mathf.Max(1, monster.health);
            if (!monsters.Remove(monster)) return;
            monster.freeAt = DateTime.UtcNow.AddMinutes(15).Ticks;
            RememberFallen(monster);
            Analytics?.Track("monster_lost", ("power", monster.power));
            // Keep combat receipts, even when their part was consumed. Only introductory soil can refill.
            var salvage = new List<BodyPartDefinition>(6);
            for (int i = 0; i < monster.parts.Length; i++)
            {
                if (string.IsNullOrEmpty(monster.parts[i])) continue;
                var part = Definition(monster.parts[i]);
                if (part != null) salvage.Add(part);
                string source = monster.sources[i];
                inventory.ConsumeSource(source);
                labStock.RemoveAll(item => item.id == source);
                var site = activeSites.Find(s => s.SiteId == source);
                if (site != null) site.SetStage(Stage.Expired, null, 0, false);
            }
            if (monsters.Count == 0)
            {
                if (gateOpened) LearnMapPoint("tutorial/army-lost");
                foreach (var site in sites)
                    if (site.State == Stage.Expired) site.SetStage(Stage.Buried, null, 0, false);
            }
            float roll = UnityEngine.Random.value;
            int count = Mathf.Min(salvage.Count, roll < .25f ? 2 : roll < .75f ? 1 : 0);
            var navigation = count > 0 ? GetComponent<CemeteryTapMovement>() : null;
            for (int i = 0; i < count; i++)
            {
                int index = UnityEngine.Random.Range(0, salvage.Count);
                var point = position + Vector3.right * (count == 1 ? 0f : i == 0 ? -.42f : .42f);
                // A cage can block a spot even when there is diggable ground under it.
                if (navigation != null && navigation.TrySampleWalkable(point, CombatPickupRange, out var floor))
                    point = floor;
                else if (!CanExcavateAt(point))
                    point = position;
                var drop = CreateEncounterFind($"salvage/{monster.id}/{i}", salvage[index], point, true, null);
                drop.SetStage(Stage.Unearthed, null, 0, false);
                salvage.RemoveAt(index);
            }
            // One snapshot includes the death, the spent sources and all salvage.
            Commit();
            InventoryChanged?.Invoke();
        }

        internal void TreasureGlint(Bounds lid) => effects.TreasureGlint(lid);

        internal void ShowDanger() => effects.React(ExplorationEffects.Reaction.Surprise, .6f);
        internal void SandStep(Vector3 position, bool leader) => effects.SandStep(position, leader);
        internal void ReserveShovelForCombat(bool reserve)
        {
            if (shovelReservedForCombat == reserve) return;
            shovelReservedForCombat = reserve;
            if (reserve) CancelDig();
        }

        internal void SwingShovel(Transform enemy) => tools.Swing(enemy);
        internal bool SwingingShovel => tools.Swinging;
        internal bool ShovelWindingUp => tools.WindingUp;
        internal void ShovelHit(Vector3 point) => effects.ShovelHit(point);
        internal void SandEruption(Vector3 point) => effects.SandEruption(point);
        internal void DisturbGrave(Vector3 position, bool erupting) => effects.DisturbGrave(position, erupting);
        internal void ShowDefeat() => effects.React(ExplorationEffects.Reaction.Surprise, 1.1f);

        internal bool HasCombatDrop(string id) => CombatDrop(id) != null;

        internal ExcavationSite CombatDrop(string id)
        {
            foreach (var site in activeSites)
                if (site.SiteId == id) return site;
            return null;
        }

        // Reuse the original victory receipt even after its anatomy has been crafted or sold.
        internal bool SaveRematch(ExcavationSite receipt, long deadline)
        {
            long prior = receipt.ReturnAfterUtc;
            receipt.ReturnAfterUtc = deadline;
            receipt.RematchWins++;
            if (SaveVictory()) return true;
            receipt.RematchWins--;
            receipt.ReturnAfterUtc = prior;
            return false;
        }

        internal bool CreateCombatDrop(string id, BodyPartDefinition part, Vector3 position, bool present = true,
            int world = 0, long returnAfterUtc = 0)
        {
            if (part == null || HasCombatDrop(id))
                return false;
            if (world == 0 && TryGetComponent<LaboratoryController>(out var controller))
                world = controller.CurrentWorld;
            if (world >= 3 && part.OriginWorld == 0)
            {
                part = WorldPart(part, world, part.Rarity);
                if (part == null) return false;
            }
            var drop = CreateEncounterFind(id, part, position, true, null);
            drop.ReturnAfterUtc = returnAfterUtc;
            // Persist the drop before it can take ownership of the presentation.
            drop.SetStage(Stage.Unearthed, null, 0, false, queued: present);
            bool saved = id.StartsWith("encounter/", StringComparison.Ordinal) ? SaveVictory() : TrySaveArmy();
            if (!saved)
            {
                activeSites.Remove(drop);
                Destroy(drop.gameObject);
                return false;
            }
#if UNITY_EDITOR
            switch (id)
            {
                case "encounter/skeleton-king": LogMilestone(2); break;
                case "encounter/murka-frankenstein": LogMilestone(3); break;
                case Necropolis.Victory: LogMilestone(4); break;
                case InfernalLands.Victory: LogMilestone(6); break;
                case WolfForest.Victory: LogMilestone(5); break;
            }
#endif
            CombatDropSaved?.Invoke(id);
            if (present)
                PresentReward(drop);
            return true;
        }

        internal ExcavationSite CreateEncounterFind(string id, BodyPartDefinition part, Vector3 position,
            bool isDrop, GameObject gate)
        {
            var site = Instantiate(encounterTemplate, position, encounterTemplate.transform.rotation, encounterTemplate.transform.parent);
            site.gameObject.SetActive(true);
            site.name = id;
            site.ConfigureEncounterFind(id, part, isDrop, gate);
            if (id == RareFindId) site.GroundUnclaimedReward = true;
            site.Prepare(effects.View);
            site.PaintHole(holePalette);
            activeSites.Add(site);
            return site;
        }

        internal bool LegendaryDigClaimed => legendaryDigClaimed;
        internal bool LegendaryDigRevealed => legendaryDig != null && legendaryDig.State == Stage.Revealed;
        internal bool LegendaryDigReadyToClaim => legendaryDig != null && legendaryDig.ReadyToCollect;
        internal bool CanStartLegendaryDigOnFoot => legendaryDig != null && legendaryDig.State < Stage.Unearthed &&
            requestedDig != legendaryDig && CanReceiveParts && CanOpenLegendaryDig();

        internal BodyPartDefinition PrepareLegendaryDig(Vector3 position, LaboratoryController controller)
        {
            legendaryLaboratory = controller;
            if (baseParts == null) baseParts = anatomyCatalog;
            if (legendaryDig == null)
            {
                var part = restoredLegendaryPart ?? DrawLegendaryPart();
                if (part == null) return null;
                legendaryDig = CreateEncounterFind(LegendaryDigId, part, position, false, null);
                legendaryDig.LootZone = -1;
                legendaryDig.GroundUnclaimedReward = true;
                if (restoredLegendaryPart != null)
                {
                    legendaryDig.SetStage(Stage.Unearthed, null, 0, false);
                    restoredLegendaryPart = null;
                }
            }
            return legendaryDig.Anatomy;
        }

        private BodyPartDefinition DrawLegendaryPart()
        {
            BodyPartDefinition choice = null;
            int candidates = 0;
            foreach (var part in baseParts)
                if (part != null && UnityEngine.Random.Range(0, ++candidates) == 0)
                    choice = part;
            return choice != null ? WithQuality(choice, PartRarity.Legendary) : null;
        }

        internal void StartLegendaryDig(bool watchAfterDig)
        {
            if (legendaryDig == null || legendaryDigClaimed || suspended || !CanReceiveParts) return;
            if (LegendaryDigReadyToClaim)
            {
                if (watchAfterDig) WatchForLegendaryDig(legendaryDig);
                return;
            }
            if (requestedDig == legendaryDig)
            {
                watchAfterLegendaryDig |= watchAfterDig;
                return;
            }
            if (digging != null || legendaryDig.State >= Stage.Unearthed || !CanOpenLegendaryDig()) return;
            watchAfterLegendaryDig = watchAfterDig;
            RevealLegendaryDig();
            nearby = legendaryDig;
            requestedDig = legendaryDig;
            stillTime = .2f;
        }

        internal void RevealLegendaryDig()
        {
            if (legendaryDig == null || legendaryDig.State != Stage.Buried || legendaryDigClaimed || !CanReceiveParts)
                return;
            legendaryDig.SetStage(Stage.Revealed, null, 0, false);
            effects.Reveal(legendaryDig, true);
        }

        private bool CanOpenLegendaryDig() => !suspended && !shovelReservedForCombat && !tools.Swinging &&
            PlayerStopped && CanExcavateAt(player.transform.position);

        internal void RearmLegendaryDig()
        {
            if (!legendaryDigClaimed) return;
            legendaryDigClaimed = false;
            leftSafeSinceLegendaryClaim = false;
            if (legendaryDig != null)
            {
                legendaryDig.RestoreAnatomy(DrawLegendaryPart());
                legendaryDig.SetStage(Stage.Buried, null, 0, false);
            }
            Commit();
        }

        private bool ClaimLegendaryDig(ExcavationSite site)
        {
            if (site == null || site != legendaryDig || legendaryDigClaimed || !CanReceiveParts ||
                !site.ReadyToCollect || site.Anatomy?.Rarity != PartRarity.Legendary)
                return false;
            Carry(CreateRewardPart(site.Anatomy, site.Surface));
            legendaryDigClaimed = true;
            site.SetStage(Stage.Expired, null, 0, false);
            // A confirmed video stays credited while a failed save is retried.
            MarkArmyDirty();
            Commit();
            if (revealedReward == site) revealedReward = null;
            RefreshSearchPresentation();
            effects.DismissReaction();
            effects.DismissRewardPresentation();
            effects.Pickup(BagFull);
            InventoryChanged?.Invoke();
            Analytics?.Track("legendary_dig_claimed", ("slot", site.Anatomy.Slot));
            return true;
        }

        private void WatchForLegendaryDig(ExcavationSite site)
        {
            if (legendaryAdPending || legendaryDigClaimed || !site.ReadyToCollect || !CanReceiveParts ||
                legendaryLaboratory?.AdReady != true) return;
            if (BagFull)
            {
                if (BagSlotAlsoClaimsLegendary) legendaryLaboratory.WatchForBagSlot(null);
                return;
            }
            legendaryAdPending = true;
            if (!legendaryLaboratory.WatchForLegendaryDig(
                    () => ClaimLegendaryDig(site), earned =>
                    {
                        legendaryAdPending = false;
                        if (!earned && !legendaryDigClaimed && site != null)
                        {
                            site.SetStage(Stage.Unearthed, null, 0, false);
                            if (revealedReward == site) revealedReward = null;
                            effects.DismissReaction();
                            effects.DismissRewardPresentation();
                            RefreshSearchPresentation();
                        }
                    }))
                legendaryAdPending = false;
        }
        private readonly BodyPartInventory inventory = new();
        private bool AllowUnlimitedAssembly
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return unlimitedAssemblyParts;
#else
                return false;
#endif
            }
        }

        [Serializable] private sealed class StoredFind
        {
            public string id;
            public int stage;
            public string definition;
            public bool combatDrop;
            public long returnAfterUtc;
            public int rematchWins;
            public Vector3 dropPosition, discardPosition;
            public float secondsLeft;
            public bool leftPickupRange;
        }

        [Serializable] private sealed class Snapshot : VersionedSnapshot
        {
            public int rewardedBagSlots;
            public StoredFind[] finds;
            public int starterProgress;
            public DailyProgress journal;
            public long rareDay;
            public string rareDefinition;
            public bool legendaryDigClaimed;
            public string[] draft;
            public RevivedMonster[] monsters, fallen;
            public long supplyUtc; // Legacy shared cooldown.
            public long[] supplyDeadlines;
            public string deliveredOrder;
            public bool gateOpened, firstRecoveryUsed, abandonedCemetery, inSwamp, inNecropolis, inForest, inIgnis, inTitanor;
            public string[] mapDiscoveries;
            public long lastInterstitialUtc; // Keep the existing key for the cooldown's start time.
            public long lastInterstitialActivityUtc;
            public float activeSeconds;
        }

        public void Configure(PlayerMovement motor, GravediggerToolPose heldTools, ExplorationEffects feedback,
            Transform backpack, Transform dropOff, ExcavationSite[] excavationSites)
        {
            player = motor;
            tools = heldTools;
            effects = feedback;
            bag = backpack;
            laboratory = dropOff;
            sites = excavationSites;
        }

        public void ConfigureHoles(ExcavationHolePalette palette) => holePalette = palette;

        internal event Action InventoryChanged;
        internal float BaseRadarRange => radarRange;
        internal float BaseDigDuration => digDuration;
        internal int BaseBagCapacity => capacity;
        internal int BagCapacity => BagCapacityAtTier(bagUpgrade);
        internal int BagCapacityAtTier(int extraSlots) => capacity + extraSlots + rewardedBagSlots;
        private int rewardedBagSlots;

        internal bool CanExpandBag => canWrite && BagCapacity < int.MaxValue;
        internal bool BagSlotAlsoClaimsLegendary => BagFull && CanReceiveParts && LegendaryDigReadyToClaim &&
            DistanceSquared(PlayerPosition, legendaryDig.Surface) <= PickupRadiusSquared(legendaryDig);

        internal void GrantBagSlot(bool alsoClaimsLegendary)
        {
            if (!CanExpandBag) return;
            // The video has already paid. Commit keeps the change dirty if storage is temporarily unavailable.
            rewardedBagSlots++;
            if (!alsoClaimsLegendary || !ClaimLegendaryDig(legendaryDig))
            {
                Commit();
                InventoryChanged?.Invoke();
            }
            Analytics?.Track("bag_slot_claimed", ("capacity", BagCapacity), ("rewarded_slots", rewardedBagSlots));
        }
        private float radarMultiplier = 1f, digMultiplier = 1f, rareWeight = 1f;
        private int bagUpgrade;
        [SerializeField] private Renderer equipmentRenderer;
        private Material appliedBag, appliedBoots;

        internal void ApplyEquipment(float radar, float duration, int extraCapacity, float speed, float rarity,
            Material detector, Material shovel, Material bagMaterial, Material bootsMaterial)
        {
            bool capacityChanged = extraCapacity != bagUpgrade;
            radarMultiplier = radar;
            digMultiplier = duration;
            rareWeight = rarity;
            player.SpeedMultiplier = speed;
            bagUpgrade = extraCapacity;
            tools.ApplyMaterials(detector, shovel);
            if (equipmentRenderer != null && bagMaterial != null && bootsMaterial != null &&
                (bagMaterial != appliedBag || bootsMaterial != appliedBoots))
            {
                // Slots 1 and 2 use the original player UVs. Keep QuickOutline's appended materials.
                Material[] materials = equipmentRenderer.sharedMaterials;
                materials[1] = appliedBag = bagMaterial;
                materials[2] = appliedBoots = bootsMaterial;
                equipmentRenderer.sharedMaterials = materials;
            }
            if (capacityChanged)
                InventoryChanged?.Invoke();
        }
        internal int CarriedCount => carried.Count;
        internal bool BagFull => carried.Count >= BagCapacity;
        internal int ArmyLimit { get; set; } = 3;
        internal bool CanBuild => inventory.CanRevive && (inventory.Unlimited || monsters.Count < ArmyLimit);
        private ExcavationSite lastCombatPickup;
        private float pickupUntil;
        internal ExcavationSite PresentedPart => revealedReward != null && revealedReward.ShowingAnatomy
            ? revealedReward : Time.time < pickupUntil ? lastCombatPickup : null;
        internal bool GuideFirstDelivery => !suspended && monsters.Count == 0 && (BagFull || ShouldPreviewFirstBuild);
        internal int DistinctPartCount => CountSlots(AvailableSlots());
        internal bool CompleteSet => AvailableSlots() == 63;
        private int AvailableSlots()
        {
            int mask = inventory.FreeSlots();
            foreach (var site in carried)
                if (site.Anatomy != null) mask |= 1 << (int)site.Anatomy.Slot;
            return mask;
        }

        private void FavorMissingPart(ExcavationSite site)
        {
            if (site.Anatomy == null || site.LootZone < 0 || site.IsCombatDrop) return;
            var part = site.Anatomy;
            int mask = AvailableSlots();
            bool starter = monsters.Count == 0 && !gateOpened;
            if (Guided && starter && site.LootZone == 0 && CountSlots(mask) < 4)
            {
                var desired = new[] { AnatomicalSlot.Torso, AnatomicalSlot.LeftArm, AnatomicalSlot.LeftLeg, AnatomicalSlot.Head };
                foreach (var slot in desired)
                {
                    if ((mask & (1 << (int)slot)) != 0) continue;
                    var source = Array.Find(baseParts, candidate => candidate != null && candidate.Family == part.Family &&
                        candidate.Slot == slot && candidate.Rarity == PartRarity.Common);
                    if (source == null) continue;
                    site.RestoreAnatomy(WithQuality(source, mask == 0 && starterProgress == 0 && part.Rarity < PartRarity.Rare ? PartRarity.Rare : part.Rarity));
                    return;
                }
            }
            if (mask == 63 || (mask & (1 << (int)part.Slot)) == 0) return;
            if (!starter && monsters.Count > 0 && UnityEngine.Random.value >= .72f) return;
            BodyPartDefinition choice = null;
            int candidates = 0;
            foreach (var item in baseParts)
            {
                if (item == null || item.Family != part.Family || (mask & (1 << (int)item.Slot)) != 0 ||
                    item.Rarity >= PartRarity.Epic) continue;
                if (UnityEngine.Random.Range(0, ++candidates) == 0) choice = item;
            }
            if (choice == null) return;
            site.RestoreAnatomy(WorldPart(choice, part.OriginWorld, part.Rarity));
        }
        internal Vector3 LaboratoryEntrance => laboratory.position;
        internal bool PlayerStopped => !player.IsMoveRequested && !player.HasRoute && player.Speed <= .09f;
        internal Vector3 PlayerPosition => player.transform.position;
        internal Camera View => effects.View;
        internal BodyPartInventory Anatomy => inventory;
        internal IReadOnlyList<BodyPartDefinition> AnatomyCatalog => anatomyCatalog;
        internal IReadOnlyList<BodyPartDefinition> BaseParts => baseParts ?? anatomyCatalog;
        internal IReadOnlyList<RevivedMonster> Monsters => monsters;
        internal bool IsDigging => digging != null;
        internal bool Suspended => suspended;
        internal Vector3? DigSurface => digging != null ? digging.Surface :
            revealedReward != null && revealedReward.State == Stage.Unearthed && !revealedReward.ReadyToCollect
                ? revealedReward.Surface : null;

        internal Vector3? VisibleReward => (digging != null ? digging : revealedReward)?.VisibleReward;

        internal void SuspendForLaboratory(bool value)
        {
            suspended = value;
            if (value)
            {
                shovelReservedForCombat = false;
                CancelDig();
                tools.Search();
                effects.DismissReaction();
            }
            RefreshSearchPresentation();
        }

        internal void DismissWorldOverlays()
        {
            effects.DismissReaction();
            effects.DismissRewardPresentation();
        }

        internal void DepositAtLaboratory()
        {
            if (carried.Count > 0)
                DropOff();
        }

        internal void ReturnUnusedParts()
        {
            int before = carried.Count;
            foreach (var site in activeSites)
            {
                if (BagFull) break;
                // Only physical finds can travel back. Equipped and reserved sources stay in the lab.
                if (site.State != Stage.Stored || !inventory.TakeUnusedSource(site.SiteId)) continue;
                site.SetStage(Stage.Carried, bag, carried.Count, false);
                carried.Add(site);
            }
            if (carried.Count == before) return;
            RefreshCarriedDisplay();
            RefreshSearchPresentation();
            Commit();
            InventoryChanged?.Invoke();
        }

        internal bool ChangeAnatomy(int slot, BodyPartDefinition part)
        {
            if (!inventory.ChangeDraft(slot, part, SaveSnapshot))
                return false;
            Analytics?.Track("assembly_changed", ("slot", slot), ("filled", inventory.Stats.Count),
                ("rarity", part != null ? part.Rarity.ToString() : "removed"));
            InventoryChanged?.Invoke();
            return true;
        }

        // Stock received directly in the lab has no buried site or world object.
        private string Stock(BodyPartDefinition part)
        {
            string id = "lab/" + Guid.NewGuid().ToString("N");
            labStock.Add(new StoredFind { id = id, definition = part.DefinitionId, stage = (int)Stage.Stored });
            inventory.Deposit(id, part);
            return id;
        }

        private void RollbackStock(int count)
        {
            while (labStock.Count > count)
            {
                inventory.ConsumeSource(labStock[^1].id);
                labStock.RemoveAt(labStock.Count - 1);
            }
        }

        internal string DeliveredOrder { get; private set; }
        internal bool CanReceiveParts => canWrite && !inventory.Unlimited;

        internal bool DeliverOrder(string order, string product)
        {
            if (string.IsNullOrEmpty(order) || order == DeliveredOrder) return true;
            if (!canWrite) return false;
            var part = Definition(product);
            if (part == null) return false;
            string previous = DeliveredOrder;
            int before = labStock.Count;
            Stock(part);
            DeliveredOrder = order;
            if (!TrySaveArmy())
            {
                DeliveredOrder = previous;
                RollbackStock(before);
                return false;
            }
            InventoryChanged?.Invoke();
            return true;
        }

        internal RevivedMonster RecoverFallen(RevivedMonster dead)
        {
            if (!CanRecover(dead)) return null;
            var recovered = new RevivedMonster
            {
                id = Guid.NewGuid().ToString("N"), parts = dead.parts, sources = new string[BodyPartInventory.SlotCount],
                speed = dead.speed, power = dead.power, health = dead.health, nickname = dead.Name, wins = dead.wins
            };
            int before = labStock.Count;
            for (int i = 0; i < dead.parts.Length; i++)
            {
                if (string.IsNullOrEmpty(dead.parts[i])) continue;
                var part = Definition(dead.parts[i]);
                if (part == null)
                {
                    RollbackStock(before);
                    return null;
                }
                recovered.sources[i] = Stock(part);
            }
            fallen.Remove(dead);
            // The ad has already paid. As for death, keep the change dirty on
            // transient storage failure instead of asking the player to watch it twice.
            inventory.RestoreMonster(recovered);
            monsters.Add(recovered);
            MarkArmyDirty();
            Commit();
            InventoryChanged?.Invoke();
            Analytics?.Track("monster_recovered", ("source", "army"));
            return recovered;
        }

        internal BodyPartDefinition[] CaptiveBody(string family)
        {
            var body = new BodyPartDefinition[BodyPartInventory.SlotCount];
            foreach (var source in baseParts)
                if (source != null && source.Rarity == PartRarity.Common && source.Family == family)
                    body[(int)source.Slot] = Definition(source.DefinitionId + "#Epic");
            return System.Array.Exists(body, part => part == null) ? null : body;
        }

        internal RevivedMonster ClaimCaptive(string receipt, BodyPartDefinition[] parts)
        {
            if (!CanReceiveParts || monsters.Count >= ArmyLimit || KnowsMapPoint(receipt) ||
                parts == null || parts.Length != BodyPartInventory.SlotCount) return null;
            var monster = new RevivedMonster
            {
                id = Guid.NewGuid().ToString("N"), parts = new string[parts.Length], sources = new string[parts.Length]
            };
            for (int i = 0; i < parts.Length; i++)
            {
                var part = parts[i];
                if (part == null || (int)part.Slot != i || part.Rarity != PartRarity.Epic) return null;
                monster.parts[i] = part.DefinitionId;
                monster.power += part.Power;
                monster.speed += part.Speed;
                monster.health += part.Health;
            }
            // Stock, consumed sources and receipt belong to the same snapshot.
            for (int i = 0; i < parts.Length; i++) monster.sources[i] = Stock(parts[i]);
            inventory.RestoreMonster(monster);
            monsters.Add(monster);
            LearnMapPoint(FamilyKey + Family(monster));
            LearnMapPoint(receipt);
            MarkArmyDirty();
            Commit();
            InventoryChanged?.Invoke();
            Analytics?.Track("captive_released", ("placement", receipt), ("power", monster.power));
            return monster;
        }

        internal void SupplyOptions(List<BodyPartDefinition> options)
        {
            options.Clear();
            if (inventory.Unlimited || baseParts == null) return;
            string family = inventory.DominantFamily;
            int missing = 63 & ~inventory.FreeSlots();
            int best = 0;
            // If all slots are covered, complete the draft's family or the nearest pure set.
            if (family == null)
                foreach (var candidate in baseParts)
                {
                    if (candidate == null || candidate.Rarity != PartRarity.Common) continue;
                    int score = inventory.Coverage(candidate.Family);
                    if (score > best) { best = score; family = candidate.Family; }
                }
            foreach (var part in baseParts)
            {
                if (part == null || part.Rarity != PartRarity.Common) continue;
                if (missing != 0 ? (missing & (1 << (int)part.Slot)) != 0 :
                    part.Family == family && !inventory.HasSlot(part.Slot, family)) options.Add(part);
            }
            if (missing != 0 && family != null && options.Exists(p => p.Family == family))
                options.RemoveAll(p => p.Family != family);
        }

        // A unique physical source lets a reward travel between the bag and the assembly table.
        private ExcavationSite CreateRewardPart(BodyPartDefinition part, Vector3 position) =>
            CreateEncounterFind("reward/" + Guid.NewGuid().ToString("N"), part, position, true, null);

        internal bool SupplyIncludesBagSlot
        {
            get
            {
                // Entering the lab temporarily empties the bag onto the table.
                int occupied = carried.Count;
                foreach (var site in activeSites)
                    if (site.State == Stage.Stored && inventory.IsUnusedSource(site.SiteId))
                        occupied++;
                return occupied >= BagCapacity && CanExpandBag;
            }
        }

        internal BodyPartDefinition ClaimSupply(int index, BodyPartDefinition source)
        {
            if (source == null || SupplySeconds(index) > 0) return null;
            var part = Definition(source.DefinitionId + "#Epic");
            if (part == null) return null;
            if (SupplyIncludesBagSlot) rewardedBagSlots++;
            var reward = CreateRewardPart(part, PlayerPosition);
            reward.SetStage(Stage.Stored, null, 0, false);
            inventory.Deposit(reward.SiteId, part);
            supplyDeadlines[index] = DateTime.UtcNow.AddMinutes(supplyMinutes).Ticks;
            // Keep the confirmed reward in memory if the snapshot needs a retry.
            MarkArmyDirty();
            Commit();
            InventoryChanged?.Invoke();
            Analytics?.Track("supply_claimed", ("slot", part.Slot));
            return part;
        }

        internal bool TryRevive(out RevivedMonster monster)
        {
            monster = CanBuild ? inventory.CreateRevival() : null;
            if (monster == null)
                return false;
            if (!inventory.Unlimited)
            {
                bool promise = journey == FirstJourney.RareDig && rarePart == null &&
                    !gateOpened && monsters.Count == 0 && fallen.Count == 0;
                if (promise)
                {
                    rarePart = SelectRarePart();
                    rareDay = EconomyState.TodayUtc + 1;
                }
                RefreshJournal();
                int priorCrafts = daily.crafts;
                daily.crafts = 1;
                string familyId = FamilyKey + inventory.DominantFamily;
                bool discovered = mapDiscoveries.Add(familyId);
                if (!WriteSnapshot(new string[BodyPartInventory.SlotCount], monster))
                {
                    daily.crafts = priorCrafts;
                    if (discovered) mapDiscoveries.Remove(familyId);
                    if (promise) { rareDay = 0; rarePart = null; }
                    return false;
                }
                monsters.Add(monster);
            }
            int count = 0;
            var highest = PartRarity.Common;
            for (int i = 0; i < BodyPartInventory.SlotCount; i++)
            {
                var part = inventory.At(i);
                if (part == null) continue;
                count++;
                if (part.Rarity > highest) highest = part.Rarity;
            }
            inventory.FinishRevival(monster);
            Analytics?.Created(monster.power, count, highest.ToString());
            return true;
        }

        internal int StoredCount
        {
            get
            {
                int count = 0;
                foreach (var site in activeSites)
                    if (site.State == Stage.Stored) count++;
                return count;
            }
        }

        internal void InitializeSites()
        {
            if (activeSites.Count != 0)
                return;
            activeSites.AddRange(sites);
            var template = Array.Find(sites, site => site.Anatomy != null);
            if (template != null)
            {
                encounterTemplate = Instantiate(template, template.transform.parent);
                encounterTemplate.name = "Encounter find template";
                encounterTemplate.gameObject.SetActive(false);
            }
        }

#if UNITY_EDITOR
        private double milestoneStart;

        // Measure uninterrupted runs in game time. Pauses and previous sessions are excluded.
        private void LogMilestone(int zone)
        {
            double now = Time.timeAsDouble;
            Debug.Log($"[Progression] Zone {zone} completed in {(now - milestoneStart) / 60d:F2} min since the previous milestone or session start. Companions: {monsters.Count}.");
            milestoneStart = now;
        }
#endif

        private void Start()
        {
            territoryStreaming = GetComponent<CemeteryTerritoryStreaming>();
            savePath ??= DefaultSavePath;
            InitializeSites();
            foreach (ExcavationSite site in activeSites)
            {
                site.Prepare(effects.View);
                site.PaintHole(holePalette);
            }
            journalWallet = GetComponent<EconomyState>();
            SelectJourney();
            Restore();
            RefreshJournal();
            RegisterVeterans();
            if (journalWallet != null) journalWallet.SetDailyRewardsEnabled(true);
            RecordInterstitialActivity(DateTime.UtcNow.Ticks);
            Analytics = new GameplayAnalytics(this, GetComponent<EconomyState>());
#if UNITY_EDITOR
            milestoneStart = Time.timeAsDouble;
#endif
            inventory.SetUnlimited(AllowUnlimitedAssembly);
            RevealFirstSite();
            RefreshSearchPresentation();
            RefreshCarriedDisplay();
            InventoryChanged?.Invoke();
            pulseTimer = .2f;
        }

        internal float ActiveSeconds { get; private set; }
        private float timeCheckpoint, idleTime;
        private void Update()
        {
            Analytics.Tick(player.IsMoveRequested && player.Speed > .1f);
            if (player.IsMoveRequested || IsDigging || UnityEngine.InputSystem.Pointer.current?.press.isPressed == true)
            {
                idleTime = 0f;
                if (Application.isFocused && Time.unscaledTime >= nextInterstitialActivitySample)
                {
                    nextInterstitialActivitySample = Time.unscaledTime + 1f;
                    RecordInterstitialActivity(DateTime.UtcNow.Ticks);
                }
            }
            else idleTime += Time.deltaTime;
            if (Application.isFocused && Time.timeScale > 0 && idleTime < 45f && ActiveSeconds < 10800f)
            {
                ActiveSeconds += Mathf.Min(Time.unscaledDeltaTime, .25f);
                if (ActiveSeconds - timeCheckpoint >= 30f)
                {
                    timeCheckpoint = ActiveSeconds;
                    MarkArmyDirty();
                }
            }
            if (armySaveAt > 0f && Time.unscaledTime >= armySaveAt)
            {
                armySaveAt = 0f;
                SaveIfDirty();
            }
            if (legendaryDigClaimed && legendaryLaboratory != null)
            {
                if (!legendaryLaboratory.Sector.IsSafe(PlayerPosition))
                    leftSafeSinceLegendaryClaim = true;
                else if (leftSafeSinceLegendaryClaim)
                    RearmLegendaryDig();
            }
            if (inventory.SetUnlimited(AllowUnlimitedAssembly))
                InventoryChanged?.Invoke();
            float dt = Time.deltaTime;
            if (dt > 0f && discarded.Count > 0)
                TickDiscards(dt);
            if (dt <= 0f || suspended)
                return;
            if (rareSite == null && rarePart != null && Time.unscaledTime >= nextRareCheck)
            {
                nextRareCheck = Time.unscaledTime + 1f;
                CheckExpedition(EconomyState.TodayUtc);
            }
            if (revealedReward != null && (revealedReward.ReadyToCollect || !revealedReward.Accessible ||
                (player.IsMoveRequested && revealedReward.HasAnatomyPresentation)))
                FinishPresentation(revealedReward);
            if (revealedReward == null && pendingRewards.Count > 0)
            {
                var waiting = pendingRewards.Dequeue();
                if (player.IsMoveRequested || !waiting.Accessible)
                    waiting.SetStage(Stage.Unearthed, null, 0, false);
                else
                    PresentReward(waiting);
            }
            if ((sampleTime -= dt) <= 0f)
            {
                sampleTime = .10f;
                SampleNearby();
            }
            RefreshSearchPresentation();
            if (searchVisible)
            {
                AdvanceWave(dt);
                if (!tools.Swinging && (pulseTimer -= dt) <= 0)
                    StartWave();
            }
            if (!BagFull || (legendaryDig != null && (digging == legendaryDig || requestedDig == legendaryDig)) ||
                (rareSite != null && (digging == rareSite || nearby == rareSite)))
                AdvanceDig(dt);
            else
                CancelDig();
            RefreshCarriedDisplay();
        }

        internal bool FirstPersonView { get; set; }

        private void RefreshCarriedDisplay()
        {
            bool interaction = FirstPersonView || DigSurface.HasValue;
            int first = Mathf.Max(0, carried.Count - ExcavationSite.VisibleCarryLimit);
            for (int i = 0; i < carried.Count; i++)
                carried[i].ShowCarried(i - first, !interaction && i >= first);
        }

        private void RefreshSearchPresentation()
        {
            bool show = !suspended && !BagFull && digging == null &&
                (revealedReward == null || revealedReward.ReadyToCollect);
            if (show == searchVisible)
                return;
            searchVisible = show;
            foreach (var site in activeSites)
                site.SetSearchVisible(show || (site == rareSite && !suspended && digging == null));
            if (show)
                pulseTimer = .28f;
            else
            {
                waveActive = false;
                tools.QuietRadar();
                effects.Radar(Vector3.zero, 0f, 1f, 0f);
            }
        }

        internal bool TryTargetCombatDrop(Ray ray, out Vector3 target)
        {
            target = default;
            float closest = float.PositiveInfinity;
            foreach (var site in activeSites)
            {
                if (!site.IsCombatDrop || !site.TryHitUnearthedReward(ray, out float distance) || distance >= closest) continue;
                closest = distance;
                target = site.Surface;
            }
            return closest < float.PositiveInfinity;
        }

        internal bool HitsLegendaryReward(Ray ray) => legendaryDig != null && legendaryDig.TryHitUnearthedReward(ray, out _);

        private void SampleNearby()
        {
            blockedPickups.Clear();
            Vector3 position = player.transform.position;
            nearby = null;
            float nearest = digReach * digReach;
            float range = radarRange * radarMultiplier;
            Vector3 scan = tools.ScanOrigin;

            foreach (ExcavationSite site in activeSites)
            {
                site.RefreshVisibility();
                if (site == legendaryDig)
                {
                    // Report FULL without letting the standard pickup bypass the video.
                    if (BagFull && site.ReadyToCollect && DistanceSquared(position, site.Surface) <= PickupRadiusSquared(site))
                        ShowFullPickup(site);
                    else
                        site.ClearFullFeedback();
                    continue;
                }
                if (site.State == Stage.Dropped)
                {
                    float distanceToDrop = DistanceSquared(position, site.DiscardPosition);
                    if (distanceToDrop > PickupRangeSquared)
                    {
                        site.LeftPickupRange = true;
                        site.ClearFullFeedback();
                    }
                    else if (site.LeftPickupRange && (!BagFull || distanceToDrop <= .72f * .72f))
                        Collect(site);
                    else
                        site.ClearFullFeedback();
                    continue;
                }
                if (!site.Accessible)
                    continue;
                // Crossing the entire scan disc can take less than one idle radar period.
                if (site.State == Stage.Buried && searchVisible && !waveActive && pulseTimer > 0f &&
                    DistanceSquared(scan, site.Surface) <= range * range && CanExcavateAt(site.Surface))
                    pulseTimer = 0f;
                float distance = DistanceSquared(position, site.Surface);
                if (site.State == Stage.Revealed && distance <= nearest)
                {
                    nearby = site;
                    nearest = distance;
                }
                else if (site.ReadyToCollect)
                {
                    if (distance <= PickupRadiusSquared(site))
                        Collect(site);
                    else
                        site.ClearFullFeedback();
                }
            }
        }

        private void RevealFirstSite()
        {
            firstDigSite = null;
            if (!Guided || TestingGates || gateOpened || monsters.Count != 0 || starterProgress != 0 ||
                DistinctPartCount != 0 || !CanReceiveParts) return;
            var target = firstDigSite = NearestStarterFind();
            if (!target.HasValue) return;
            var site = Array.Find(sites, item => item.Surface == target.Value);
            if (site == null || site.State != Stage.Buried) return;
            RollFind(site);
            site.SetStage(Stage.Revealed, null, 0, false);
            effects.Reveal(site, true);
        }

        private void StartWave()
        {
            waveCenter = tools.ScanOrigin;
            waveCenter.y = .041f;
            pulseTargets.Clear();
            float range = radarRange * radarMultiplier;
            float nearest = range;
            foreach (ExcavationSite site in activeSites)
            {
                if (site == legendaryDig || site.State >= Stage.Unearthed || !site.Accessible)
                    continue;
                float distance = Mathf.Sqrt(DistanceSquared(waveCenter, site.Surface));
                if (distance > range || !CanExcavateAt(site.Surface))
                    continue;
                if (site.State == Stage.Buried)
                    pulseTargets.Add(site);
                nearest = Mathf.Min(nearest, distance);
            }
            float nextProximity = Mathf.SmoothStep(0f, 1f, 1f - nearest / range);
            proximity = Mathf.Lerp(proximity, nextProximity, .76f);
            pulseTimer = Mathf.Max(waveDuration + .06f, Mathf.Lerp(slowPulse, fastPulse, proximity));
            waveAge = 0;
            waveActive = true;
            revealedOnWave = false;
            effects.Ping(proximity);
            tools.RadarFlash(proximity);
        }

        private void AdvanceWave(float dt)
        {
            if (!waveActive)
                return;
            waveAge += dt;
            float amount = Mathf.Clamp01(waveAge / waveDuration);
            float radius = radarRange * radarMultiplier * (1f - (1f - amount) * (1f - amount));
            for (int i = pulseTargets.Count - 1; i >= 0; i--)
            {
                ExcavationSite site = pulseTargets[i];
                if (!site.Accessible || site.State != Stage.Buried)
                {
                    pulseTargets.RemoveAt(i);
                    continue;
                }
                if (DistanceSquared(waveCenter, site.Surface) > radius * radius)
                    continue;
                if (!CanExcavateAt(site.Surface))
                {
                    pulseTargets.RemoveAt(i);
                    continue;
                }

                RollFind(site);
                site.SetStage(Stage.Revealed, null, 0, false);
                effects.Reveal(site, !revealedOnWave && digging == null);
                revealedOnWave = true;
                pulseTargets.RemoveAt(i);
            }
            effects.Radar(waveCenter, radius, amount, proximity);
            if (amount >= 1)
                waveActive = false;
        }

        private void AdvanceDig(float dt)
        {
            if (shovelReservedForCombat || tools.Swinging || player.IsMoveRequested || player.Speed > .09f)
            {
                CancelDig();
                return;
            }
            if (digging == null)
            {
                stillTime += dt;
                var target = requestedDig != null ? requestedDig : nearby;
                if (target == null || stillTime < .15f || !CanDig(target))
                    return;
                digging = target;
                requestedDig = null;
                FavorMissingPart(digging);
                digTime = 0;
                digMotor ??= player.GetComponent<CharacterController>();
                digStance = FindDigStance(digging.Surface);
                digging.BeginDig(digStance);
                RefreshSearchPresentation();
                effects.EquipShovel();
                effects.Focus(true);
            }
            if (!CanDig(digging))
            {
                CancelDig();
                return;
            }

            if (digTime < .26f && digMotor.enabled)
                digMotor.Move(Vector3.ClampMagnitude(digStance - player.transform.position, dt * 1.9f));
            Vector3 direction = digging.Surface - player.transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > .025f)
                player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation,
                    Quaternion.LookRotation(direction), 810f * dt);

            float duration = digDuration * digMultiplier;
            if (Guided && !gateOpened && digging.LootZone == 0) duration = Mathf.Min(duration,1.65f);
            float before = digTime / duration;
            digTime += dt;
            float progress = Mathf.Clamp01(digTime / duration);
            tools.Dig(digging.Surface, progress);
            digging.SetDigProgress(progress);
            float previousStroke = before * GravediggerToolPose.StrokeCount;
            float currentStroke = progress * GravediggerToolPose.StrokeCount;
            for (int stroke = Mathf.FloorToInt(previousStroke); stroke < GravediggerToolPose.StrokeCount && stroke <= currentStroke; stroke++)
            {
                float impact = stroke + GravediggerToolPose.ImpactPhase;
                float release = stroke + GravediggerToolPose.ThrowPhase;
                bool last = stroke == GravediggerToolPose.StrokeCount - 1;
                if (previousStroke < impact && currentStroke >= impact)
                {
                    Vector3 contact = tools.ShovelImpactPoint();
                    contact.y = digging.Surface.y;
                    effects.Hit(contact, last, digging.SoilTint);
                    digging.ShowImpact(stroke + 1);
                }
                if (previousStroke < release && currentStroke >= release)
                    effects.ThrowDirt(tools.ShovelThrowPoint(), player.transform.forward, last, digging.SoilTint);
            }
            if (progress >= 1f)
            {
                var completed = digging;
                CancelDig();
                if (RecordStarterDig(completed))
                    completed.RestoreAnatomy(WithQuality(completed.Anatomy, PartRarity.Rare));
                RefreshJournal();
                int priorDigs = daily.digs;
                if (completed != legendaryDig) daily.digs = Mathf.Min(5, daily.digs + 1);
                if (completed == rareSite && !CompleteExpedition()) { daily.digs = priorDigs; return; }
                PresentReward(completed);
                if (completed != rareSite) Commit();
                Analytics?.Track("dig_complete");
                // Never compete with a rewarded dig, even while MAX is loading.
                if (completed != legendaryDig && completed != rareSite)
                    OfferActionInterstitial("dig_complete");
            }
        }

        private Vector3 FindDigStance(Vector3 surface)
        {
            Vector3 feet = player.transform.position;
            surface.y = feet.y;
            Vector3 offset = feet - surface;
            Vector3 side = Vector3.ProjectOnPlane(effects.View.transform.right, Vector3.up).normalized;
            Vector3 near = -Vector3.ProjectOnPlane(effects.View.transform.forward, Vector3.up).normalized;
            if (offset.sqrMagnitude < .025f)
                offset = side;
            float lateral = Vector3.Dot(offset.normalized, side);
            Vector3 heading = offset.normalized;
            if (Vector3.Dot(heading, near) > .72f)
                heading = (heading + side * (lateral < 0f ? -.72f : .72f)).normalized;
            Vector3 desired = surface + heading * Mathf.Min(.67f, digReach * .90f);
            return feet + Vector3.ClampMagnitude(desired - feet, .46f);
        }

        private bool CanDig(ExcavationSite site) => site.State == Stage.Revealed && site.Accessible && site.Confirmed &&
            DistanceSquared(player.transform.position, site.Surface) <= digReach * digReach &&
            CanExcavateAt(site.Surface) && CanExcavateAt(player.transform.position);

        internal bool CanExcavateAt(Vector3 position) =>
            territoryStreaming == null || territoryStreaming.CanExcavateAt(position);

        private void CancelDig()
        {
            stillTime = 0f;
            requestedDig = null;
            if (digging == null)
                return;
            digging.ResetDig();
            digging = null;
            effects.DismissReaction();
            effects.Focus(false);
            tools.Search();
        }

        private void PresentReward(ExcavationSite site)
        {
            if ((site == legendaryDig || site == rareSite) && BagFull)
            {
                watchAfterLegendaryDig = false;
                site.SetStage(Stage.Unearthed, null, 0, false);
                effects.Unearth(site, dug: true);
                return;
            }
            if (revealedReward != null)
            {
                site.SetStage(Stage.Unearthed, null, 0, false, queued: true);
                pendingRewards.Enqueue(site);
                return;
            }

            revealedReward = site;
            site.SetStage(Stage.Unearthed, null, 0, true);
            effects.Unearth(site, dug: !site.IsCombatDrop);
        }

        private void FinishPresentation(ExcavationSite site)
        {
            if (!site.ReadyToCollect)
            {
                effects.DismissReaction();
                effects.DismissRewardPresentation();
            }
            if (site == legendaryDig)
            {
                bool ready = site.ReadyToCollect;
                revealedReward = null;
                site.SetStage(Stage.Unearthed, null, 0, false);
                if (ready && watchAfterLegendaryDig)
                    WatchForLegendaryDig(site);
                watchAfterLegendaryDig = false;
                return;
            }
            if (!BagFull && site.Accessible && DistanceSquared(player.transform.position, site.Surface) <= PickupRadiusSquared(site))
            {
                Collect(site);
                return;
            }

            site.SetStage(Stage.Unearthed, null, 0, false);
            revealedReward = null;
        }

        internal bool Discard(ExcavationSite site)
        {
            int index = carried.IndexOf(site);
            if (index < 0 || site.State != Stage.Carried) return false;

            // Keep the original dig site and combat receipt. Only the find moves.
            Vector3 position = player.transform.position;
            int adjacent = 0;
            foreach (var other in discarded)
                if (DistanceSquared(other.DiscardPosition, position) < 1f) adjacent++;
            float angle = adjacent * 2.4f;
            position += new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * .48f;
            site.PlaceDiscard(position, DiscardLifetime, false);
            if (!SaveSnapshot(inventory.Draft))
            {
                site.SetStage(Stage.Carried, bag, index, false);
                RefreshCarriedDisplay();
                return false;
            }
            carried.RemoveAt(index);
            discarded.Add(site);
            RefreshCarriedDisplay();
            RefreshSearchPresentation();
            effects.Discard();
            InventoryChanged?.Invoke();
            return true;
        }

        private void TickDiscards(float dt)
        {
            dirty = true;
            bool expired = false;
            for (int i = discarded.Count - 1; i >= 0; i--)
            {
                var site = discarded[i];
                site.SecondsLeft -= dt;
                if (site.SecondsLeft > 0f) continue;
                discarded.RemoveAt(i);
                site.SetStage(Stage.Expired, null, 0, false);
                expired = true;
            }
            if (expired) Commit();
        }

        private static float PickupRadiusSquared(ExcavationSite site) =>
            site.IsCombatDrop ? CombatPickupRange * CombatPickupRange : PickupRangeSquared;

        private void ShowFullPickup(ExcavationSite site)
        {
            blockedPickups.Add(site);
            if (site.TryStartFullFeedback()) effects.Pickup(true);
        }

        private void Carry(ExcavationSite site)
        {
            site.SetStage(Stage.Carried, bag, carried.Count, true);
            carried.Add(site);
        }

        private void Collect(ExcavationSite site)
        {
            if (BagFull)
            {
                ShowFullPickup(site);
                return;
            }
            bool expeditionPickup = site == rareSite && site.State == Stage.Unearthed;
            if (site.State == Stage.Dropped) discarded.Remove(site);
            if (site.IsCombatDrop)
            {
                lastCombatPickup = site;
                pickupUntil = Time.time + 1.65f;
            }
            Carry(site);
            // Save the cooldown with the last pickup, even if the player quits on this frame.
            if (site.TombLoot != null) MonumentalTomb.StartCooldown(site.TombLoot);
            if (revealedReward == site)
                revealedReward = null;
            Commit();
            if (expeditionPickup) Analytics?.Track("expedition_collected", ("slot", site.Anatomy.Slot));
            if (site.Anatomy != null)
                Analytics?.Track("part_collected", ("slot", site.Anatomy.Slot), ("rarity", site.Anatomy.Rarity),
                    ("combat", site.IsCombatDrop ? 1 : 0));
            if (site.Anatomy != null && site.Anatomy.Rarity >= PartRarity.Rare &&
                TryGetComponent<LaboratoryController>(out var lab)) lab.CelebrateFind();
            effects.Pickup(BagFull);
            RefreshSearchPresentation();
            InventoryChanged?.Invoke();
        }

        private void DropOff()
        {
            foreach (ExcavationSite site in carried)
            {
                site.SetStage(Stage.Stored, null, 0, false);
                inventory.Deposit(site.SiteId, site.Anatomy);
            }
            carried.Clear();
            RefreshSearchPresentation();
            Commit();
            effects.Deposit(laboratory.position);
            InventoryChanged?.Invoke();
        }

        private static float DistanceSquared(Vector3 left, Vector3 right)
        {
            float x = left.x - right.x;
            float z = left.z - right.z;
            return x * x + z * z;
        }

        private void Restore()
        {
            if (!persist)
                return;
            SessionFileStore<Snapshot>.Loaded load = SessionFileStore<Snapshot>.Load(savePath, Schema, ValidSnapshot);
            canWrite = load.CanWrite;
            preservePrimary = load.PreservePrimary;
            if (!string.IsNullOrEmpty(load.Message))
                Debug.LogWarning($"[Monster Digger] {load.Message}", this);
            if (load.Data == null)
                return;
            ActiveSeconds = timeCheckpoint = Mathf.Clamp(load.Data.activeSeconds, 0f, 10800f);
            sequence = load.Data.sequence;
            daily = load.Data.journal ?? new DailyProgress();
            rareDay = load.Data.rareDay;
            rarePart = string.IsNullOrEmpty(load.Data.rareDefinition) ? null : Definition(load.Data.rareDefinition);
            rewardedBagSlots = load.Data.rewardedBagSlots;
            starterProgress = Mathf.Clamp(load.Data.starterProgress, 0, StarterGuarantee);
            legendaryDigClaimed = load.Data.legendaryDigClaimed;
            gateOpened = load.Data.gateOpened;
            abandonedCemetery = gateOpened && load.Data.abandonedCemetery;
            inSwamp = abandonedCemetery && load.Data.inSwamp;
            inNecropolis = inSwamp && load.Data.inNecropolis;
            inForest = inNecropolis && load.Data.inForest;
            inIgnis = inForest && load.Data.inIgnis;
            inTitanor = inIgnis && load.Data.inTitanor;
            firstRecoveryUsed = load.Data.firstRecoveryUsed;
            interstitialCooldownUtc = load.Data.lastInterstitialUtc;
            lastInterstitialActivityUtc = savedInterstitialActivityUtc = load.Data.lastInterstitialActivityUtc;
            if (load.Data.mapDiscoveries != null)
                mapDiscoveries.UnionWith(load.Data.mapDiscoveries);
            var byId = new Dictionary<string, ExcavationSite>();
            foreach (ExcavationSite site in activeSites)
                byId.Add(site.SiteId, site);
            foreach (StoredFind find in load.Data.finds)
            {
                var definition = Definition(find.definition);
                if (find.id == LegendaryDigId)
                {
                    if (!legendaryDigClaimed && find.stage == (int)Stage.Unearthed && definition?.Rarity == PartRarity.Legendary)
                        restoredLegendaryPart = definition;
                    continue;
                }
                if (find.id.StartsWith("lab/", StringComparison.Ordinal))
                {
                    if (definition == null) canWrite = false;
                    labStock.Add(find);
                    inventory.Deposit(find.id, definition);
                    continue;
                }
                if (!byId.TryGetValue(find.id, out ExcavationSite site))
                {
                    if (!find.combatDrop && find.id != RareFindId)
                        continue;
                    if (definition == null)
                    {
                        canWrite = false;
                        continue;
                    }
                    site = CreateEncounterFind(find.id, definition, find.dropPosition, find.combatDrop, null);
                }
                else if (definition != null)
                    site.RestoreAnatomy(definition);
                else if (!string.IsNullOrEmpty(find.definition))
                {
                    canWrite = false;
                    Debug.LogWarning($"[Monster Digger] Missing anatomy definition {find.definition}. Save kept.", this);
                }
                site.ReturnAfterUtc = find.returnAfterUtc;
                site.RematchWins = find.rematchWins;
                if (find.id == RareFindId) rareSite = site;
                if (find.id.StartsWith("encounter/", StringComparison.Ordinal) &&
                    find.id != "encounter/skeleton-king" && find.id != "encounter/murka-frankenstein" &&
                    find.id != Necropolis.Victory && find.id != WolfForest.Victory && find.id != InfernalLands.Victory &&
                    find.id != TitanRuins.Victory)
                    wonBattle = true;
                Stage stage = (Stage)find.stage;
                // Older saves have no counter. Reconstruct progress without changing past rewards.
                if (load.Data.starterProgress == 0)
                    RecordStarterDig(site);
                site.PaintHole(holePalette);
                if (stage == Stage.Dropped)
                {
                    site.PlaceDiscard(find.discardPosition, find.secondsLeft, find.leftPickupRange);
                    discarded.Add(site);
                    continue;
                }
                site.SetStage(stage, bag, carried.Count, false);
                if (stage == Stage.Carried)
                    carried.Add(site);
                if (stage == Stage.Stored)
                    inventory.Deposit(site.SiteId, string.IsNullOrEmpty(find.definition) ? site.Anatomy : definition);
            }
            for (int i = 0; i < supplyDeadlines.Length; i++)
                supplyDeadlines[i] = load.Data.supplyDeadlines is { Length: 2 } deadlines
                    ? deadlines[i] : load.Data.supplyUtc;
            DeliveredOrder = load.Data.deliveredOrder;
            if (load.Data.fallen != null)
                foreach (var dead in load.Data.fallen)
                    RememberFallen(dead);
            if (load.Data.monsters != null)
                foreach (var monster in load.Data.monsters)
                {
                    monsters.Add(monster);
                    inventory.RestoreMonster(monster);
                }
            inventory.RestoreDraft(load.Data.draft);
            // Older saves and interruptions can leave unused finds deposited at the lab.
            if (canWrite) ReturnUnusedParts();
        }

        private static bool ValidSnapshot(Snapshot snapshot)
        {
            if ((snapshot.schemaVersion < 1 || snapshot.schemaVersion > Schema) ||
                snapshot.sequence < 0 || snapshot.finds == null || snapshot.rewardedBagSlots < 0 ||
                (snapshot.schemaVersion >= 2 && snapshot.draft?.Length != BodyPartInventory.SlotCount) ||
                (snapshot.schemaVersion >= 3 && snapshot.monsters == null))
                return false;
            if (snapshot.mapDiscoveries != null)
            {
                var discoveries = new HashSet<string>();
                foreach (string id in snapshot.mapDiscoveries)
                    if (string.IsNullOrWhiteSpace(id) || !discoveries.Add(id))
                        return false;
            }
            var ids = new HashSet<string>();
            var stored = new Dictionary<string, string>();
            foreach (StoredFind find in snapshot.finds)
            {
                if (find == null || string.IsNullOrEmpty(find.id) || !ids.Add(find.id) ||
                    find.returnAfterUtc < 0 || find.returnAfterUtc > DateTime.MaxValue.Ticks || find.rematchWins < 0 ||
                    find.stage < (int)Stage.Unearthed || find.stage > (int)Stage.Expired ||
                    (find.stage > (int)Stage.Stored && snapshot.schemaVersion < 7) ||
                    (find.stage == (int)Stage.Dropped && (!(find.secondsLeft > 0f && find.secondsLeft <= DiscardLifetime) ||
                        !float.IsFinite(find.discardPosition.sqrMagnitude))))
                    return false;
                if (find.stage == (int)Stage.Stored)
                    stored.Add(find.id, find.definition);
            }
            if (snapshot.monsters != null)
            {
                var collection = new HashSet<string>();
                if (snapshot.supplyUtc < 0 || snapshot.supplyUtc > DateTime.MaxValue.Ticks) return false;
                if (snapshot.supplyDeadlines is { Length: > 0 } deadlines)
                {
                    if (deadlines.Length != 2) return false;
                    foreach (long deadline in deadlines)
                        if (deadline < 0 || deadline > DateTime.MaxValue.Ticks) return false;
                }
                if (snapshot.fallen != null)
                    foreach (var dead in snapshot.fallen)
                        if (dead == null || string.IsNullOrEmpty(dead.id) || !collection.Add(dead.id) ||
                            !dead.Defeated || dead.parts?.Length != BodyPartInventory.SlotCount ||
                            string.IsNullOrEmpty(dead.parts[(int)AnatomicalSlot.Torso])) return false;
                var consumed = new HashSet<string>();
                foreach (var monster in snapshot.monsters)
                {
                    if (monster == null || string.IsNullOrEmpty(monster.id) || !collection.Add(monster.id) ||
                        monster.parts?.Length != BodyPartInventory.SlotCount || monster.sources?.Length != BodyPartInventory.SlotCount ||
                        string.IsNullOrEmpty(monster.parts[(int)AnatomicalSlot.Torso]) || monster.power < 0 ||
                        monster.speed < 0 || monster.health < 0 || monster.damage < 0 ||
                        monster.recoveryUtcTicks < 0 || monster.recoveryUtcTicks > DateTime.MaxValue.Ticks || monster.recoveryCost < 0)
                        return false;
                    int count = 0;
                    for (int i = 0; i < monster.parts.Length; i++)
                    {
                        if (string.IsNullOrEmpty(monster.parts[i]))
                        {
                            if (!string.IsNullOrEmpty(monster.sources[i]))
                                return false;
                            continue;
                        }
                        string source = monster.sources[i];
                        if (string.IsNullOrEmpty(source) || !stored.TryGetValue(source, out string definition) ||
                            definition != monster.parts[i] || !consumed.Add(source))
                            return false;
                        count++;
                    }
                    if (count < 4)
                        return false;
                }
            }
            return true;
        }

        private void Commit()
        {
            dirty = true;
            SaveIfDirty();
        }

        [ContextMenu("Effacer la progression")]
        private void EraseProgress()
        {
            try
            {
                if (TryGetComponent<EconomyState>(out var economy)) economy.EraseProgress();
                if (persist) SessionFileStore<Snapshot>.Delete(savePath ?? DefaultSavePath);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogError($"[Monster Digger] Impossible d’effacer la progression : {error.Message}", this);
                return;
            }

            GameplayAnalytics.Reset();
            if (Application.isPlaying)
            {
#if UNITY_EDITOR
                // Discard pending world events and additive scenes along with the session.
                // OnDisable would otherwise save the old snapshot during shutdown.
                persist = false;
                UnityEditor.EditorApplication.ExitPlaymode();
#endif
                if (savePath != null) ResetLiveProgress();
            }
            Debug.Log("[Monster Digger] Progression et économie effacées.", this);
        }

        private void ResetLiveProgress()
        {
            CancelDig();
            lastCombatPickup = nearby = revealedReward = null;
            pendingRewards.Clear();
            carried.Clear();
            discarded.Clear();
            blockedPickups.Clear();
            rewardedBagSlots = 0;
            inventory.Reset();
#if UNITY_EDITOR
            milestoneStart = Time.timeAsDouble;
#endif
            monsters.Clear();
            fallen.Clear();
            labStock.Clear();
            Array.Clear(supplyDeadlines, 0, supplyDeadlines.Length);
            DeliveredOrder = null;
            interstitialCooldownUtc = lastInterstitialActivityUtc = savedInterstitialActivityUtc = 0;
            mapDiscoveries.Clear();
            gateOpened = firstRecoveryUsed = abandonedCemetery = inSwamp = inNecropolis = inForest = inIgnis = inTitanor = false;
            GateGuide = null;
            LabGuideStartedAt = null;
            for (int i = activeSites.Count - 1; i >= 0; i--)
            {
                if (!activeSites[i].IsCombatDrop && activeSites[i] != rareSite)
                    continue;
                Destroy(activeSites[i].gameObject);
                activeSites.RemoveAt(i);
            }
            daily = new DailyProgress();
            rareSite = null; rarePart = null; rareDay = 0; wonBattle = false;
            ProgressReset?.Invoke();
            pulseTargets.Clear();
            waveActive = false;
            pulseTimer = .2f;
            ActiveSeconds = timeCheckpoint = 0f;
            starterProgress = 0;
            sequence = 0;
            armySaveAt = 0f;
            dirty = preservePrimary = false;
            canWrite = true;
            foreach (ExcavationSite site in activeSites)
                site.SetStage(Stage.Buried, null, 0, false);
            effects.Radar(Vector3.zero, 0, 1, 0);
            RevealFirstSite();
            RefreshSearchPresentation();
            InventoryChanged?.Invoke();
        }

        private void SaveIfDirty()
        {
            if (!dirty)
                return;
            SaveSnapshot(inventory.Draft);
        }

        private bool SaveSnapshot(string[] draft) => WriteSnapshot(draft, null);

        private bool WriteSnapshot(string[] draft, RevivedMonster revived)
        {
            if (!persist)
            {
                dirty = false;
                return true;
            }
            if (!canWrite)
                return false;
            var finds = new List<StoredFind>(labStock);
            foreach (ExcavationSite site in activeSites)
                if (site.State >= Stage.Unearthed && (site != legendaryDig || !legendaryDigClaimed))
                    finds.Add(new StoredFind { id = site.SiteId, stage = (int)site.State,
                        combatDrop = site.IsCombatDrop, returnAfterUtc = site.ReturnAfterUtc, rematchWins = site.RematchWins,
                        discardPosition = site.DiscardPosition,
                        secondsLeft = site.State == Stage.Dropped ? site.SecondsLeft : 0f,
                        leftPickupRange = site.LeftPickupRange,
                        dropPosition = site.IsCombatDrop || site == rareSite ? site.Surface : default,
                        definition = site.State == Stage.Stored ? inventory.DefinitionAtSite(site.SiteId)?.DefinitionId :
                            site.Anatomy?.DefinitionId });
            try
            {
                var collection = monsters.ToArray();
                if (revived != null)
                {
                    Array.Resize(ref collection, collection.Length + 1);
                    collection[collection.Length - 1] = revived;
                }
                var discoveries = new string[mapDiscoveries.Count];
                mapDiscoveries.CopyTo(discoveries);
                Array.Sort(discoveries, StringComparer.Ordinal);
                var snapshot = new Snapshot
                {
                    schemaVersion = Schema, sequence = sequence + 1, finds = finds.ToArray(),
                    rewardedBagSlots = rewardedBagSlots,
                    journal = daily, rareDay = rareDay, rareDefinition = rarePart?.DefinitionId,
                    starterProgress = starterProgress,
                    legendaryDigClaimed = legendaryDigClaimed,
                    deliveredOrder = DeliveredOrder,
                    draft = draft, monsters = collection, fallen = fallen.ToArray(), supplyDeadlines = supplyDeadlines, gateOpened = gateOpened, firstRecoveryUsed = firstRecoveryUsed,
                    abandonedCemetery = abandonedCemetery, inSwamp = inSwamp, inNecropolis = inNecropolis, inForest = inForest, inIgnis = inIgnis, inTitanor = inTitanor,
                    activeSeconds = ActiveSeconds, mapDiscoveries = discoveries, lastInterstitialUtc = interstitialCooldownUtc,
                    lastInterstitialActivityUtc = lastInterstitialActivityUtc
                };
                SessionFileStore<Snapshot>.Write(savePath, snapshot, preservePrimary);
                sequence = snapshot.sequence;
                savedInterstitialActivityUtc = lastInterstitialActivityUtc;
                preservePrimary = dirty = false;
                return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[Monster Digger] Could not save cemetery finds: {error.Message}", this);
                return false;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            Analytics?.Pause(paused);
            if (paused)
            {
                CancelDig();
                dirty |= lastInterstitialActivityUtc != savedInterstitialActivityUtc;
                SaveIfDirty();
            }
        }

        private void OnDisable()
        {
            CancelDig();
            waveActive = false;
            if (effects != null)
                effects.Radar(Vector3.zero, 0f, 1f, 0f);
            dirty |= lastInterstitialActivityUtc != savedInterstitialActivityUtc;
            SaveIfDirty();
        }
    }
}
