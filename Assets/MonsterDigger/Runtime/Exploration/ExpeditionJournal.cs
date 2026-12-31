using System.Linq;
using Brototo.Gameplay;
using MonsterDigger.Creatures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static MonsterDigger.WorldMap.WorldMapUi;

namespace MonsterDigger.Exploration
{
    internal sealed class ExpeditionJournal
    {
        private readonly GravediggerExploration player;
        private readonly EconomyState wallet;
        private readonly TMP_FontAsset font;
        private readonly Sprite button, cell;
        private readonly BodyPartDefinition[] families;
        private readonly CoinRewardFeedback feedback;
        private RectTransform content;
        private int page = -1;
        private long displayedDay;
        internal readonly RectTransform Panel, Shortcut;

        internal ExpeditionJournal(GravediggerExploration player, EconomyState wallet, TMP_FontAsset font,
            Sprite button, Sprite cell, Sprite background, Sprite close, Transform hud, Transform modal,
            UnityEngine.Events.UnityAction open, UnityEngine.Events.UnityAction exit, CoinRewardFeedback feedback)
        {
            this.player = player;
            this.wallet = wallet;
            this.font = font;
            this.button = button;
            this.cell = cell;
            this.feedback = feedback;
            families = player.BaseParts.Where(p => p != null && p.Slot == AnatomicalSlot.Head && p.Icon != null)
                .GroupBy(p => p.Family).Select(g => g.First()).OrderBy(p => p.Family).ToArray();
            Shortcut = Action(hud, "JOURNAL", 245, 92, 0, 0, open).image.rectTransform;
            Shortcut.anchorMin = Shortcut.anchorMax = Vector2.one;
            Shortcut.anchoredPosition = new Vector2(-155,-294);
            Shortcut.gameObject.SetActive(false);
            Panel = Picture(modal,"Journal",background,new Vector2(908,1190)).rectTransform;
            var frame = Panel.GetComponent<Image>();
            frame.type = Image.Type.Sliced;
            frame.preserveAspect = false;
            frame.raycastTarget = true;
            Action(Panel,"DAILY",390,100,-202,490,()=>Show(-1));
            Action(Panel,"BESTIARY",390,100,202,490,()=>Show(0));
            CloseBar(Panel,close,font,exit,91,55);
            Panel.gameObject.SetActive(false);
        }

        private Button Action(Transform parent,string title,float width,float height,float x,float y,
            UnityEngine.Events.UnityAction click)
        {
            var b = MenuButton(parent, button, font, title, click, height);
            b.image.rectTransform.sizeDelta = new Vector2(width,height);
            b.image.rectTransform.anchoredPosition = new Vector2(x,y);
            return b;
        }

        internal void Tick(bool visible)
        {
            Shortcut.gameObject.SetActive(visible && player.GateOpened && player.CanReceiveParts);
            if (Panel.gameObject.activeInHierarchy && displayedDay != EconomyState.TodayUtc) Show(page);
        }

        private void Text(string line, float size, float x, float y, bool gold=false)
        {
            var label = Label(content,font,line,size,new Vector2(800,68),new Vector2(x,y));
            if (gold) label.color = Gold;
        }

        private void Reward(int coins)
        {
            if (coins > 0) feedback?.PlayDailyReward(player.PlayerPosition,coins);
            Show(page);
        }

        internal void Show(int tab = -1)
        {
            if (content != null)
            {
                content.gameObject.SetActive(false);
                Object.Destroy(content.gameObject);
            }
            content = Box(Panel,"Entries",Panel.sizeDelta);
            page = tab;
            player.RefreshJournal();
            displayedDay = EconomyState.TodayUtc;
            if (tab >= 0) { Bestiary(); return; }

            Text("DAILY GIFTS",49,0,380,true);
            int claimed = wallet.DailyRewardsClaimed(displayedDay);
            for (int i=1;i<=7;i++)
            {
                float x = (i-4)*112;
                var gift = Picture(content,"Gift",cell,new Vector2(106,122),new Vector2(x,276));
                gift.preserveAspect = false;
                gift.type = Image.Type.Sliced;
                gift.pixelsPerUnitMultiplier = 2f;
                Text("DAY "+i,25,x,296);
                Text(i<=claimed ? "DONE" : "+"+wallet.DailyRewardCoins(i),i<=claimed ? 24 : 31,x,260,true);
            }
            bool ready = wallet.CanClaimDailyReward(displayedDay);
            Action(content,ready ? "CLAIM GOLD" : "CLAIMED",470,92,0,148,()=>
            {
                if (displayedDay == EconomyState.TodayUtc && wallet.TryClaimDailyReward(displayedDay,out int amount))
                    Reward(amount);
            }).interactable = ready;
            Text("MISSIONS   •   RESET AT 00:00 UTC",34,0,49,true);
            string[] goals = {"Dig 5 times","Win 3 battles","Craft a creature"};
            string[] prizes = {"+20 GOLD","+30 GOLD","RARE PART"};
            for (int i=0;i<3;i++)
            {
                int id = i;
                float y = -50-i*123;
                Text(goals[i],39,-204,y);
                Text(player.MissionCount(i)+"/"+GravediggerExploration.MissionGoal(i),38,43,y,true);
                Action(content,player.Claimed(i) ? "DONE" : prizes[i],289,85,247,y,()=>
                {
                    if (player.ClaimMission(id)) Reward(id==0 ? 20 : id==1 ? 30 : 0);
                }).interactable = player.MissionReady(i);
            }
            Text("Your Rare part goes straight into your bag.",30,0,-391);
        }

        private void Bestiary()
        {
            const int perPage = 9;
            int known = families.Count(p=>player.KnowsFamily(p.Family));
            Text($"BESTIARY   {known}/{families.Length}",47,0,381,true);
            Text("Build a creature of each family to earn gold.",33,0,316);
            for (int i=0;i<perPage && page*perPage+i<families.Length;i++)
            {
                var head = families[page*perPage+i];
                string family = head.Family;
                bool found = player.KnowsFamily(family);
                float x = (i%3-1)*265, y = 215-(i/3)*213;
                Picture(content,"Portrait",cell,new Vector2(121,121),new Vector2(x,y));
                var icon = Picture(content,"Head",head.Icon,new Vector2(110,110),new Vector2(x,y));
                if (!found) icon.color = Color.black;
                Text(found ? family : "???",27,x,y-73);
                if (found && !player.FamilyPaid(family))
                    Action(content,"+15 GOLD",202,57,x,y-122,()=>{ if (player.ClaimFamily(family)) Reward(15); });
            }
            if (page>0) Action(content,"PREV",185,70,-255,-402,()=>Show(page-1));
            if ((page+1)*perPage<families.Length) Action(content,"NEXT",185,70,255,-402,()=>Show(page+1));
        }
    }
}
