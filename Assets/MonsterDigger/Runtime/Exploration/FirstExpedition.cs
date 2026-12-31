using System;
using Brototo.Gameplay;
using MonsterDigger.Creatures;
using UnityEngine;
using Stage = MonsterDigger.Exploration.ExcavationSite.Stage;

namespace MonsterDigger.Exploration
{
    public sealed partial class GravediggerExploration
    {
        private enum FirstJourney { Control, Protected, Guided, RareDig }
        [SerializeField] private FirstJourney firstJourney = FirstJourney.RareDig;
        [SerializeField, Range(0, 100)] private int controlPercent;
        private const string JourneyKey = "MonsterDigger.FirstJourney.v1";
        private const string RareFindId = "luma/first-expedition";
        private FirstJourney journey;
        private bool wonBattle;
        private long rareDay;
        private BodyPartDefinition rarePart;
        private ExcavationSite rareSite;
        private float nextRareCheck;
        internal string JourneyName => journey.ToString();
        internal bool Guided => journey >= FirstJourney.Guided;
        internal bool ShouldPreviewFirstBuild => Guided ? ReadyForFirstBuild : CompleteSet;
        internal bool ProtectFirstJourney => journey != FirstJourney.Control;
        internal bool FirstBattleWon => wonBattle;
        internal bool ProtectedStart => journey != FirstJourney.Control && (!wonBattle || ActiveSeconds < 300f);
        internal bool ReadyForFirstBuild
        {
            get
            {
                int mask = AvailableSlots();
                return (mask & (1 << (int)AnatomicalSlot.Torso)) != 0 && CountSlots(mask) >= 4;
            }
        }

        internal void RecordBattleWin()
        {
            if (wonBattle) return;
            wonBattle = true;
            Analytics?.Track("first_victory");
        }

        private void SelectJourney()
        {
            // Keep the experiment assignment across sessions, separately from gameplay resets.
            if (!PlayerPrefs.HasKey(JourneyKey))
                PlayerPrefs.SetInt(JourneyKey, (int)(controlPercent > 0 && UnityEngine.Random.Range(0,100) < controlPercent
                    ? FirstJourney.Control : firstJourney));
            journey = (FirstJourney)PlayerPrefs.GetInt(JourneyKey);
        }

        internal bool HasTorso => (AvailableSlots() & (1 << (int)AnatomicalSlot.Torso)) != 0;

        private Vector3? firstDigSite;
        internal Vector3? FirstDigTarget => starterProgress == 0 && !gateOpened ? firstDigSite : null;

        private Vector3? NearestStarterFind()
        {
            float best = float.PositiveInfinity;
            Vector3? target = null;
            foreach (var site in sites)
            {
                if (site.LootZone != 0 || !site.Accessible || site.State > Stage.Unearthed ||
                    site.Anatomy == null || !CanExcavateAt(site.Surface)) continue;
                float distance = DistanceSquared(PlayerPosition, site.Surface);
                if (distance >= best) continue;
                target = site.Surface;
                best = distance;
            }
            return target;
        }

        private BodyPartDefinition SelectRarePart()
        {
            // Pick from the remaining stock, excluding the draft being consumed by this craft.
            int mask = 0;
            foreach (var part in anatomyCatalog)
                if (part != null && inventory.Available(part) > 0) mask |= 1 << (int)part.Slot;
            foreach (var item in carried)
                if (item.Anatomy != null) mask |= 1 << (int)item.Anatomy.Slot;
            foreach (var slot in new[] { AnatomicalSlot.Torso, AnatomicalSlot.LeftArm,
                AnatomicalSlot.RightArm, AnatomicalSlot.Head, AnatomicalSlot.LeftLeg, AnatomicalSlot.RightLeg })
            {
                if (mask != 63 && (mask & (1 << (int)slot)) != 0) continue;
                var source = Array.Find(baseParts, p => p != null && p.Family == "Skeleton" &&
                    p.Slot == slot && p.Rarity == PartRarity.Common);
                if (source == null) continue;
                return WithQuality(source, PartRarity.Rare);
            }
            return null;
        }

        internal BodyPartDefinition PromisedPart => rarePart;
        internal ExcavationSite ExpeditionSite => rareSite;
        internal bool ExpeditionDue => rarePart != null && EconomyState.TodayUtc >= rareDay;

        private void CheckExpedition(long today)
        {
            if (rareSite != null || rarePart == null || today < rareDay || !CanReceiveParts ||
                !TryGetComponent<ArmySector>(out var sector) || !sector.IsSafe(PlayerPosition) ||
                sector.Laboratory == null || sector.Laboratory.InCombat) return;

            // Keep all original site IDs, holes and consumed sources intact. Use adjacent walkable soil.
            if (TryGetComponent<CemeteryTapMovement>(out var navigation))
            {
                // A background NavMesh bake on launch is temporary, not evidence that Luma is full.
                if (!navigation.EnsureNavigationReady()) return;
                foreach (var source in sites)
                {
                    if (source.LootZone != 0 || !source.Accessible || source.State < Stage.Carried) continue;
                    foreach (var side in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                    {
                        if (!navigation.TrySampleWalkable(source.Surface + side * 1.65f, .32f, out var spot) ||
                            !sector.IsSafe(spot) || !CanExcavateAt(spot) ||
                            !navigation.HasWalkableSegment(source.Surface, spot) ||
                            DistanceSquared(spot, LaboratoryEntrance) < 9f ||
                            activeSites.Exists(s => DistanceSquared(s.Surface, spot) < 1.44f)) continue;
                        rareSite = CreateEncounterFind(RareFindId, rarePart, spot, false, null);
                        rareSite.SetStage(Stage.Revealed, null, 0, false);
                        Analytics?.Track("expedition_ready", ("source", "dig"));
                        return;
                    }
                }
            }

            // The same receipt also covers saves without any suitable used plot.
            if (CreateCombatDrop(RareFindId, rarePart, sector.Laboratory.MapReturnPosition, false, 1))
            {
                rareSite = activeSites.Find(s => s.SiteId == RareFindId);
                Analytics?.Track("expedition_ready", ("source", "lab"));
            }
        }

        private bool CompleteExpedition()
        {
            // Stage and receipt must be durable before starting the presentation.
            rareSite.SetStage(Stage.Unearthed, null, 0, false);
            if (TrySaveArmy())
            {
                Analytics?.Track("expedition_dug", ("slot", rarePart.Slot));
                return true;
            }
            rareSite.SetStage(Stage.Revealed, null, 0, false);
            return false;
        }
    }
}
