using System;
using System.Collections.Generic;
using MonsterDigger.Exploration;
using UnityEngine;
using UI = MonsterDigger.WorldMap.WorldMapUi;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace MonsterDigger.Creatures
{
    internal sealed partial class ArmyCombat
    {
        private sealed class ReturnSite
        {
            internal ArmySector.Encounter Setup;
            internal int World;
            internal ExcavationSite Receipt;
            internal RectTransform Pad, Fill;
            internal float Charge;
        }

        private readonly List<ReturnSite> waiting = new();
        private readonly Plane[] cameraPlanes = new Plane[6];
        private float nextReturnCheck;
        private int lastWorld;

        // A formation only sends back its leader. Guards never rebuild the entire encounter.
        private static bool CanReturn(ArmySector.Encounter setup) =>
            !setup.boss && setup.arena.width <= 0f && !setup.id.Contains("-escort-");

        private long ReturnDeadline(ArmySector.Encounter setup)
        {
            if (!CanReturn(setup)) return 0;
            float earliest = Mathf.Max(1f, sector.earliestReturnMinutes);
            return DateTime.UtcNow.AddMinutes(Random.Range(earliest, Mathf.Max(earliest, sector.latestReturnMinutes))).Ticks;
        }

        private void QueueReturn(ArmySector.Encounter setup, int world, ExcavationSite receipt)
        {
            if (!setup.boss && !CanReturn(setup)) return;
            var site = new ReturnSite { Setup = setup, World = world, Receipt = receipt };
            waiting.Add(site);
            if (!setup.boss) return;

            // Reuse the recommendation's footprint once the boss has fallen.
            var point = new Vector3(setup.position.x, .078f, setup.arena.yMin - .65f);
            var parent = sector.transform;
            site.Pad = UI.RewardedBoard(parent, "Respawn Boss", parent.InverseTransformPoint(point),
                90f, new Vector2(460, 248));
            site.Fill = UI.Picture(site.Pad, "Charge", null, new Vector2(440, 228)).rectTransform;
            site.Fill.GetComponent<UnityEngine.UI.Image>().color = new Color32(165, 88, 11, 255);
            site.Fill.pivot = new Vector2(0, .5f);
            site.Fill.anchoredPosition = Vector2.left * 220f;
            site.Fill.localScale = new Vector3(0, 1, 1);
            UI.Label(site.Pad, sector.forceFont, "Respawn\nBoss", 79f, site.Pad.sizeDelta, default).color = UI.RewardedGold;
            site.Pad.gameObject.SetActive(false);
        }

        private void ClearReturns(string prefix = null)
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var site = waiting[i];
                if (prefix != null && !site.Setup.id.StartsWith(prefix, StringComparison.Ordinal)) continue;
                if (site.Pad != null) Object.Destroy(site.Pad.gameObject);
                waiting.RemoveAt(i);
            }
            if (prefix == null) lastWorld = 0;
        }

        internal Enemy TickBossPad(float dt, bool available)
        {
            for (int i = 0; i < waiting.Count; i++)
            {
                var site = waiting[i];
                if (site.Pad == null) continue;
                Vector3 delta = player.transform.position - site.Pad.position;
                bool nearby = site.World == sector.Laboratory.CurrentWorld && delta.sqrMagnitude < 225f;
                if (site.Pad.gameObject.activeSelf != nearby) site.Pad.gameObject.SetActive(nearby);
                bool inside = nearby && Mathf.Abs(delta.x) <= 1.15f && Mathf.Abs(delta.z) <= .62f;
                bool hold = inside && available && !player.IsMoveRequested && !player.HasRoute &&
                    player.Speed < .09f && !IsEngaged;
                float charge = hold ? Mathf.Min(1f, site.Charge + dt / 1.5f) : 0f;
                if (site.Charge == charge) continue;
                site.Charge = charge;
                site.Fill.localScale = new Vector3(charge, 1f, 1f);
                if (charge >= 1f) return ReturnEnemy(site, site.Setup.position);
            }
            return null;
        }

        private void TickReturns(Vector3 playerPosition)
        {
            int world = sector.Laboratory.CurrentWorld;
            if (world < 2 || !sector.Laboratory.CombatTerritoryResident) return;
            if (lastWorld == world && Time.time < nextReturnCheck) return;
            lastWorld = world;
            nextReturnCheck = Time.time + 3f;

            int alive = 0, cleared = 0;
            foreach (var enemy in enemies)
                if (enemy.World == world && !enemy.Defeated && !enemy.Setup.boss && enemy.PreviousVictory != null)
                    alive++;
            long now = DateTime.UtcNow.Ticks;
            int eligible = 0;
            ReturnSite chosen = null;
            foreach (var site in waiting)
            {
                if (site.World != world || site.Setup.boss) continue;
                cleared++;
                if (site.Receipt.ReturnAfterUtc > now) continue;
                // Reservoir sampling avoids a fixed patrol order after a long break.
                if (Random.Range(0, ++eligible) == 0) chosen = site;
            }
            int cap = Mathf.Max(1, Mathf.RoundToInt((cleared + alive) * sector.returningFraction));
            if (chosen == null || alive >= cap || navigation == null || !navigation.EnsureNavigationReady()) return;
            GeometryUtility.CalculateFrustumPlanes(exploration.View, cameraPlanes);
            if (!navigation.TrySampleWalkable(chosen.Setup.position, 1.1f, out var home)) return;
            for (int attempt = 0; attempt < 5; attempt++)
            {
                Vector2 shift = Random.insideUnitCircle * 2.6f;
                Vector3 spot = home + new Vector3(shift.x, 0f, shift.y);
                if (!navigation.TrySampleWalkable(spot, .65f, out spot) || !navigation.HasWalkableSegment(home, spot) ||
                    !sector.CanFightAt(spot) || !exploration.CanExcavateAt(spot) ||
                    (Ignis != null && Ignis.OnLava(spot)) || !Unseen(spot, playerPosition, chosen.Setup)) continue;
                ReturnEnemy(chosen, spot);
                nextReturnCheck = Time.time + Random.Range(14f, 32f);
                break;
            }
        }

        private bool Unseen(Vector3 spot, Vector3 position, ArmySector.Encounter setup)
        {
            Vector3 delta = CreatureArmy.Horizontal(spot - position);
            float distance = delta.magnitude;
            if (distance < Mathf.Max(setup.awareness + 2f, sector.minimumReturnDistance) ||
                (distance < 16f && Vector3.Dot(delta.normalized, player.transform.forward) > .5f)) return false;
            var body = new Bounds(spot + Vector3.up * setup.scale, new Vector3(3f, 3.8f, 3f) * setup.scale);
            if (GeometryUtility.TestPlanesAABB(cameraPlanes, body)) return false;
            foreach (var ally in army.Members)
                if (!ally.Record.Defeated && Distance(spot, ally.Position) < 6f) return false;
            foreach (var enemy in enemies)
                if (!enemy.Defeated && Distance(spot, enemy.Position) < 3.5f) return false;
            return !InBossArena(spot);
        }

        private bool InBossArena(Vector3 spot)
        {
            foreach (var enemy in enemies)
                if (enemy.Setup.boss && enemy.Setup.arena.width > 0f && enemy.Setup.InArena(spot)) return true;
            foreach (var site in waiting)
                if (site.Setup.boss && site.Setup.arena.width > 0f && site.Setup.InArena(spot)) return true;
            return false;
        }

        private Enemy ReturnEnemy(ReturnSite site, Vector3 position)
        {
            waiting.Remove(site);
            if (site.Pad != null)
            {
                site.Pad.gameObject.SetActive(false);
                Object.Destroy(site.Pad.gameObject);
            }
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var previous = enemies[i];
                if (!previous.Defeated || previous.Setup != site.Setup) continue;
                RemoveEnemyAt(i);
                break;
            }
            var actor = SpawnActor(site.Setup, site.World, position, site.Receipt);
            if (!site.Setup.boss && !actor.Patrol && Random.value < .55f)
                actor.PatrolOffset = Random.insideUnitCircle.normalized * Random.Range(1.4f, 2.4f);
            actor.Dormant = false;
            actor.Root.gameObject.SetActive(true);
            return actor;
        }
    }
}
