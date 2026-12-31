using System;
using Brototo.Gameplay;
using MonsterDigger.Creatures;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed partial class GravediggerExploration
    {
        [Serializable]
        private sealed class DailyProgress
        {
            public long day;
            public int digs, battles, crafts;
            public bool partClaimed;
        }

        private DailyProgress daily = new();
        private EconomyState journalWallet;
        private const string FamilyKey = "family/";

        internal void RefreshJournal()
        {
            long today = EconomyState.TodayUtc;
            if (today > daily.day) daily = new DailyProgress { day = today };
        }

        internal int MissionCount(int index) => index switch
        {
            0 => daily.digs, 1 => daily.battles, _ => daily.crafts
        };
        internal static int MissionGoal(int index) => index switch { 0 => 5, 1 => 3, _ => 1 };
        private string MissionId(int index) => $"mission/{daily.day}/{index}";
        internal bool Claimed(int index) => index == 2 ? daily.partClaimed : journalWallet.HasClaimedCoinReward(MissionId(index));
        internal bool MissionReady(int index) => CanReceiveParts && EconomyState.TodayUtc == daily.day &&
            MissionCount(index) >= MissionGoal(index) && !Claimed(index);

        internal bool ClaimMission(int index)
        {
            RefreshJournal();
            if (index < 0 || index > 2 || !MissionReady(index)) return false;
            if (index < 2)
            {
                if (!journalWallet.TryClaimCoinReward(MissionId(index), index == 0 ? 20 : 30)) return false;
            }
            else
            {
                var candidate = SelectRarePart();
                if (candidate == null || (BagFull && !CanExpandBag)) return false;
                bool expanded = BagFull;
                if (expanded) rewardedBagSlots++;
                var site = CreateRewardPart(candidate, PlayerPosition);
                site.SetStage(ExcavationSite.Stage.Carried, bag, carried.Count, false);
                carried.Add(site);
                daily.partClaimed = true;
                if (!TrySaveArmy())
                {
                    daily.partClaimed = false;
                    carried.Remove(site);
                    activeSites.Remove(site);
                    Destroy(site.gameObject);
                    if (expanded) rewardedBagSlots--;
                    return false;
                }
                RefreshCarriedDisplay();
                RefreshSearchPresentation();
                InventoryChanged?.Invoke();
            }
            Analytics?.Track("mission_claimed", ("mission",index));
            return true;
        }

        internal bool KnowsFamily(string family) => KnowsMapPoint(FamilyKey + family);
        internal bool FamilyPaid(string family) => journalWallet.HasClaimedCoinReward("collection/" + family);
        internal bool ClaimFamily(string family)
        {
            if (!KnowsFamily(family) || !journalWallet.TryClaimCoinReward("collection/" + family, 15)) return false;
            Analytics?.Track("family_claimed", ("family", family));
            return true;
        }

        internal string Family(RevivedMonster monster) =>
            BodyPartInventory.Dominant(slot => Definition(monster.parts[(int)slot]), out _);

        private void RegisterVeterans()
        {
            foreach (var member in monsters) LearnMapPoint(FamilyKey + Family(member));
            foreach (var member in fallen) LearnMapPoint(FamilyKey + Family(member));
        }

        private bool SaveVictory()
        {
            RefreshJournal();
            int priorBattles = daily.battles;
            var promoted = new System.Collections.Generic.List<RevivedMonster>();
            daily.battles = Mathf.Min(3, daily.battles + 1);
            foreach (var member in monsters)
            {
                if (member.Defeated || member.wins >= 12) continue;
                promoted.Add(member);
                member.wins++;
                if (member.wins % 3 != 0) continue;
                member.power++;
                member.health += 3;
            }
            if (TrySaveArmy())
            {
                foreach (var member in promoted)
                    if (member.wins % 3 == 0) Analytics?.Track("companion_level", ("level", member.Level));
                return true;
            }
            daily.battles = priorBattles;
            foreach (var member in promoted)
            {
                if (member.wins % 3 == 0)
                {
                    member.power--;
                    member.health -= 3;
                }
                member.wins--;
            }
            return false;
        }
    }
}
