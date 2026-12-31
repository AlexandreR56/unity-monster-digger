using System;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using UnityEngine;
using Territory = MonsterDigger.WorldMap.WorldMapCatalog.Territory;
using Landmark = MonsterDigger.WorldMap.WorldMapCatalog.Landmark;

namespace MonsterDigger.WorldMap
{
    public sealed class WorldMapProgress : MonoBehaviour
    {
        [SerializeField] private WorldMapCatalog catalog;
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private ArmySector sector;
        [SerializeField] private LaboratoryController laboratory;
        [SerializeField] private GameObject waystone;
        private float nextSample;

        internal WorldMapCatalog Catalog => catalog;
        internal Vector3 PlayerPosition => exploration.PlayerPosition;
        internal bool CanOpen => laboratory.CanOpenWorldMap;
        internal bool GateOpened => exploration.CanPassFirstGate;

        internal Territory Current
        {
            get
            {
                var wanted = laboratory.PlayerInTitanor ? WorldMapCatalog.Access.DevilGate :
                    laboratory.PlayerInIgnis ? WorldMapCatalog.Access.AlphaGate :
                    laboratory.PlayerInForest ? WorldMapCatalog.Access.PharaohGate :
                    laboratory.PlayerInNecropolis ? WorldMapCatalog.Access.RuinedGate :
                    laboratory.PlayerInSwamp ? WorldMapCatalog.Access.RoyalGate :
                    !laboratory.PlayerInAbandonedCemetery || !GateOpened
                    ? WorldMapCatalog.Access.StartingTerritory : WorldMapCatalog.Access.NorthGate;
                foreach (var territory in catalog.territories)
                    if (territory.access == wanted) return territory;
                return null;
            }
        }

        internal bool IsAccessible(Territory territory) =>
            (exploration.TestingGates && territory.access != WorldMapCatalog.Access.Planned) ||
            territory.access == WorldMapCatalog.Access.StartingTerritory ||
            (territory.access == WorldMapCatalog.Access.NorthGate && GateOpened) ||
            ((territory.access == WorldMapCatalog.Access.PharaohGate ||
                (territory.access == WorldMapCatalog.Access.AlphaGate ||
                 territory.access == WorldMapCatalog.Access.DevilGate && exploration.HasCombatDrop(InfernalLands.Victory)) &&
                 exploration.HasCombatDrop(WolfForest.Victory)) && GateOpened && exploration.KnowsMapPoint(Necropolis.Ruins) &&
                exploration.HasCombatDrop(Necropolis.Victory)) ||
            (GateOpened && (territory.access == WorldMapCatalog.Access.RoyalGate ||
                territory.access == WorldMapCatalog.Access.RuinedGate && exploration.KnowsMapPoint(Necropolis.Ruins)) &&
                CemeteryRoyalCrossing.Unlocked(exploration));

        internal bool RouteUnlocked(Territory from, Territory to) =>
            (IsAccessible(from) && IsAccessible(to)) ||
            (from.access == WorldMapCatalog.Access.NorthGate && to.id == CemeteryRoyalCrossing.DestinationId &&
                CemeteryRoyalCrossing.Unlocked(exploration));

        internal bool IsKnown(Territory territory)
        {
            if (territory.access is WorldMapCatalog.Access.StartingTerritory or WorldMapCatalog.Access.NorthGate ||
                IsAccessible(territory))
                return true;
            foreach (string adjacent in territory.neighbours)
            {
                Territory other = Array.Find(catalog.territories, item => item.id == adjacent);
                if (other != null && IsAccessible(other))
                    return true;
            }
            return false;
        }

        internal bool IsDiscovered(Territory territory, Landmark point) => IsAccessible(territory) &&
            (point.kind == WorldMapCatalog.LandmarkKind.Bridge || exploration.KnowsMapPoint(point.id) ||
            point.kind == WorldMapCatalog.LandmarkKind.Laboratory ||
            (point.kind == WorldMapCatalog.LandmarkKind.Gate && GateOpened) ||
            (!string.IsNullOrEmpty(point.discoveryEncounter) && exploration.HasCombatDrop(point.discoveryEncounter)));

        internal bool Resolved(Landmark point) => point.kind == WorldMapCatalog.LandmarkKind.Bridge
            ? InfernalBridge.Paid(sector.economy, point.id) == InfernalBridge.Price
            : point.kind == WorldMapCatalog.LandmarkKind.Chest
            ? sector.economy.HasClaimedCoinReward(point.id)
            : !string.IsNullOrEmpty(point.discoveryEncounter) && exploration.HasCombatDrop(point.discoveryEncounter);

        private void Update()
        {
            if (Time.deltaTime <= 0f || exploration.Suspended || Time.time < nextSample)
                return;
            nextSample = Time.time + .25f;
            if (waystone != null && waystone.activeSelf != GateOpened)
                waystone.SetActive(GateOpened);
            if (exploration.TestingGates) return;
            Territory territory = Current;
            if (territory == null || !IsAccessible(territory))
                return;
            Vector3 position = PlayerPosition;
            foreach (Landmark point in territory.landmarks)
                // Previously discovered ruins remain open on pre-Frankenstein saves.
                if ((point.id != Necropolis.Ruins || exploration.HasCombatDrop("encounter/murka-frankenstein")) &&
                    !IsDiscovered(territory, point) && (position - point.world).sqrMagnitude <= point.radius * point.radius)
                    exploration.LearnMapPoint(point.id);
        }

        internal int Percent(Territory territory)
        {
            if (!IsAccessible(territory) || territory.objectives.Length == 0)
                return 0;
            int complete = 0, total = 0;
            foreach (var objective in territory.objectives)
            {
                total += objective.count;
                int value = objective.kind switch
                {
                    WorldMapCatalog.ObjectiveKind.AnatomicalSlots =>
                        exploration.DiscoveredAnatomicalSlots(objective.id, objective.excludePrefix),
                    WorldMapCatalog.ObjectiveKind.Encounter => exploration.HasCombatDrop(objective.id) ? 1 : 0,
                    WorldMapCatalog.ObjectiveKind.Bridge => InfernalBridge.Paid(sector.economy, objective.id) == InfernalBridge.Price ? 1 : 0,
                    WorldMapCatalog.ObjectiveKind.CoinReward => sector.economy.HasClaimedCoinReward(objective.id) ? 1 : 0,
                    _ => KnownLandmark(territory, objective.id) ? 1 : 0
                };
                complete += Mathf.Min(value, objective.count);
            }
            return total == 0 ? 0 : complete * 100 / total;
        }

        private bool KnownLandmark(Territory territory, string id)
        {
            Landmark point = Array.Find(territory.landmarks, candidate => candidate.id == id);
            return point != null && IsDiscovered(territory, point);
        }

        internal bool RevealPending(Territory territory) => !exploration.TestingGates &&
            (territory.access is WorldMapCatalog.Access.NorthGate or WorldMapCatalog.Access.RoyalGate or WorldMapCatalog.Access.RuinedGate or WorldMapCatalog.Access.PharaohGate or WorldMapCatalog.Access.AlphaGate or WorldMapCatalog.Access.DevilGate) &&
            IsAccessible(territory) && !exploration.KnowsMapPoint("reveal/" + territory.id);

        internal void CompleteReveal(Territory territory)
        {
            exploration.LearnMapPoint("reveal/" + territory.id);
            exploration.PlayMapReveal();
        }

        internal bool CelebrationPending(Territory territory) => !exploration.TestingGates && !exploration.KnowsMapPoint("completed/" + territory.id);
        internal void CompleteCelebration(Territory territory)
        {
            exploration.LearnMapPoint("completed/" + territory.id);
            exploration.PlayMapReveal();
        }

        internal bool RewardClaimed(Territory territory) =>
            exploration.HasCombatDrop("map-completion/" + territory.id);

        internal bool TryClaim(Territory territory) => !exploration.TestingGates && territory.reward != null && Percent(territory) == 100 &&
            exploration.CreateCombatDrop("map-completion/" + territory.id, territory.reward,
                laboratory.MapReturnPosition + Vector3.right * (territory.access == WorldMapCatalog.Access.StartingTerritory
                    ? -.52f : .52f), present: false, world: territory.access switch
                    {
                        WorldMapCatalog.Access.RoyalGate => 3,
                        WorldMapCatalog.Access.RuinedGate => 4,
                        WorldMapCatalog.Access.PharaohGate => 5,
                        WorldMapCatalog.Access.AlphaGate => 6,
                        WorldMapCatalog.Access.DevilGate => 7,
                        _ => 1
                    });

        internal Landmark Destination(Territory territory)
        {
            if (!GateOpened || !IsAccessible(territory) || string.IsNullOrEmpty(territory.destinationId))
                return null;
            Landmark point = Array.Find(territory.landmarks, candidate => candidate.id == territory.destinationId);
            return point != null && (exploration.TestingGates || IsDiscovered(territory, point)) ? point : null;
        }

        internal bool Rescue => exploration.NeedsRescue;
        internal bool TravelBlockedByCombat => laboratory.InCombat && !laboratory.CanRescue;
        internal bool CanTravel => laboratory.CanTravelFromMap || laboratory.CanRescue;
        internal bool Travel(Territory territory)
        {
            Landmark point = Destination(territory);
            bool home = territory.access == WorldMapCatalog.Access.StartingTerritory;
            if (point == null || !laboratory.TryWorldMapTravel(point.world,home)) return false;
            if (home && Rescue) exploration.LearnMapPoint("tutorial/home");
            return true;
        }
    }
}
