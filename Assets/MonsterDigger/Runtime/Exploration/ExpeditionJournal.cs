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
        private const int Daily = -1, Missions = -2, PerPage = 2;
        private readonly Sprite button, cell, accent, coin;
        private readonly Button[] tabs = new Button[3];
        private readonly RectTransform[] portraits = new RectTransform[PerPage];
        private RectTransform featured;
        private float openedAt;
        private static readonly Color Mint = new Color32(147, 244, 151, 255);
        private readonly BodyPartDefinition[] families;
        private readonly CoinRewardFeedback feedback;
        private RectTransform content;
        private int page = Daily;
        private long displayedDay;
        internal readonly RectTransform Panel, Shortcut;

        internal ExpeditionJournal(GravediggerExploration player, EconomyState wallet, TMP_FontAsset font,
            Sprite button, Sprite cell, Sprite background, Sprite close, Transform hud, Transform modal,
            UnityEngine.Events.UnityAction open, UnityEngine.Events.UnityAction exit, CoinRewardFeedback feedback, Sprite coin)
        {
            this.player = player;
            this.wallet = wallet;
            this.font = font;
            this.button = button;
            this.cell = cell;
            this.feedback = feedback;
            this.coin = coin;
            accent = close;
            families = player.BaseParts.Where(p => p != null && p.Slot == AnatomicalSlot.Head && p.Icon != null)
                .GroupBy(p => p.Family).Select(g => g.First()).OrderBy(p => p.Family).ToArray();
            Shortcut = Action(hud, "JOURNAL", 245, 92, 0, 0, open).image.rectTransform;
            Shortcut.anchorMin = Shortcut.anchorMax = Vector2.one;
            Shortcut.anchoredPosition = new Vector2(-155,-294);
            Shortcut.gameObject.SetActive(false);
            Panel = Picture(modal,"Journal",background,new Vector2(998,1340)).rectTransform;
            var frame = Panel.GetComponent<Image>();
            frame.type = Image.Type.Sliced;
            frame.preserveAspect = false;
            frame.raycastTarget = true;
            tabs[0] = Action(Panel,"DAILY",288,110,-304,554,()=>Show(Daily));
            tabs[1] = Action(Panel,"MISSIONS",288,110,0,554,()=>Show(Missions));
            tabs[2] = Action(Panel,"BESTIARY",288,110,304,554,()=>Show(0));
            CloseBar(Panel,close,font,exit,107,55);
            Panel.gameObject.SetActive(false);
        }

        private Button Action(Transform parent,string title,float width,float height,float x,float y,
            UnityEngine.Events.UnityAction click)
        {
            var b = MenuButton(parent, button, font, title, click, height);
            b.image.rectTransform.sizeDelta = new Vector2(width,height);
            b.image.rectTransform.anchoredPosition = new Vector2(x,y);
            var label = b.GetComponentInChildren<TMP_Text>(true);
            label.margin = new Vector4(12,0,12,0);
            label.enableAutoSizing = true;
            label.fontSizeMin = 29;
            label.fontSizeMax = Mathf.Min(height * .45f, 53);
            return b;
        }

        internal void Tick(bool visible)
        {
            Shortcut.gameObject.SetActive(visible && player.GateOpened && player.CanReceiveParts);
            if (Panel.gameObject.activeInHierarchy && displayedDay != EconomyState.TodayUtc) Show(page);
        }

        private TMP_Text Text(string line, float size, float y, float x = 0, float width = 864, Color? color = null)
        {
            var label = Label(content, font, line, size, new Vector2(width, size * 1.4f), new Vector2(x,y));
            label.color = color ?? Paper;
            label.enableAutoSizing = true;
            label.fontSizeMin = 28;
            label.fontSizeMax = size;
            return label;
        }

        private RectTransform Card(float x, float y, float width, float height, bool highlighted)
        {
            var image = Picture(content, "Card", highlighted ? cell : button, new Vector2(width,height), new Vector2(x,y));
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.pixelsPerUnitMultiplier = 1.7f;
            if (!highlighted) image.color = new Color(.8f,.8f,.8f);
            return image.rectTransform;
        }

        private void Reward(int coins)
        {
            if (coins > 0) feedback?.PlayDailyReward(player.PlayerPosition,coins);
            Show(page);
        }

        // Menus pause simulation. Keep all motion local to the current page.
        internal void Animate()
        {
            float t = Time.unscaledTime - openedAt;
            if (featured != null)
                featured.localScale = Vector3.one * (1f + .035f * Mathf.Sin(4.5f*t));
            for (int i=0; i<portraits.Length; i++)
            {
                if (portraits[i] == null) continue;
                float age = Mathf.Max(0, t-i*.075f);
                portraits[i].localScale = Vector3.one * (1f - .24f*Mathf.Exp(-9*age)*Mathf.Cos(19*age));
                portraits[i].localRotation = Quaternion.Euler(0,0,3*Mathf.Sin(2.4f*age+i));
            }
        }

        internal void Show(int tab = Daily)
        {
            if (content != null)
            {
                content.gameObject.SetActive(false);
                Object.Destroy(content.gameObject);
            }
            featured = null;
            System.Array.Clear(portraits,0,portraits.Length);
            openedAt = Time.unscaledTime;
            content = Box(Panel,"Entries",Panel.sizeDelta);
            page = tab;
            player.RefreshJournal();
            displayedDay = EconomyState.TodayUtc;
            int active = tab == Daily ? 0 : tab == Missions ? 1 : 2;
            for (int i=0; i<tabs.Length; i++)
                tabs[i].image.sprite = i == active ? accent : button;
            if (tab == Daily) Gifts();
            else if (tab == Missions) Quests();
            else Bestiary();
        }

        private void Gifts()
        {
            int claimed = wallet.DailyRewardsClaimed(displayedDay);
            bool ready = wallet.CanClaimDailyReward(displayedDay);
            Text("DAILY GIFTS",64,414,color:Gold);
            Text(ready ? "Claim one gift each day" : "Next gift at 00:00 UTC",40,337);
            for (int i=1;i<=7;i++)
            {
                float x = i <= 4 ? (i-2.5f)*218 : (i-6)*218;
                float y = i <= 4 ? 147 : -137;
                bool today = ready && i == claimed + 1;
                Card(x,y,205,256,today);
                Text(today ? "TODAY" : "DAY "+i,38,y+79,x,170,today ? Gold : Paper);
                var icon = Picture(content,"Coin",coin,Vector2.one*98,new Vector2(x,y));
                if (i <= claimed) icon.color = new Color(1,1,1,.48f);
                if (today) featured = icon.rectTransform;
                Text(i <= claimed ? "DONE" : "+"+wallet.DailyRewardCoins(i),48,y-78,x,170,i <= claimed ? Mint : Gold);
            }
            var claim = Action(content,ready ? "CLAIM GOLD" : "CLAIMED",660,123,0,-386,()=>
            {
                if (displayedDay == EconomyState.TodayUtc && wallet.TryClaimDailyReward(displayedDay,out int amount))
                    Reward(amount);
            });
            claim.interactable = ready;
            if (ready) claim.image.sprite = accent;
        }

        private void Quests()
        {
            Text("DAILY MISSIONS",60,418,color:Gold);
            Text("Resets at 00:00 UTC",38,348);
            string[] goals = {"Dig 5 times","Win 3 battles","Build a creature"};
            string[] prizes = {"+20 GOLD","+30 GOLD","RARE PART"};
            for (int i=0;i<3;i++)
            {
                int id = i;
                float y = 176-i*243;
                bool done = player.Claimed(i), ready = player.MissionReady(i);
                Card(0,y,880,218,ready);
                Text(goals[i],48,y+42,-150,510);
                int count = player.MissionCount(i), goal = GravediggerExploration.MissionGoal(i);
                Picture(content,"Track",null,new Vector2(336,30),new Vector2(-233,y-43)).color = new Color32(44,30,31,255);
                float width = 324f*Mathf.Clamp01((float)count/goal);
                Picture(content,"Progress",null,new Vector2(width,18),new Vector2(-395+width/2,y-43)).color = Mint;
                Text($"{count} / {goal}",39,y-43,21,140,Gold);
                if (done) Text("CLAIMED",39,y,259,280,Mint);
                else
                {
                    Text(prizes[i],41,ready ? y+54 : y,259,280,Gold);
                    if (ready)
                        Action(content,"CLAIM",268,91,259,y-39,()=>
                        {
                            if (player.ClaimMission(id)) Reward(id==0 ? 20 : id==1 ? 30 : 0);
                        });
                }
            }
        }

        private void Bestiary()
        {
            int known = families.Count(p=>player.KnowsFamily(p.Family));
            int pages = (families.Length + PerPage - 1) / PerPage;
            Text($"FAMILIES   {known} / {families.Length}",57,421,color:Gold);
            Text("Use mostly one family's parts in the lab.",38,349);
            for (int i=0;i<PerPage && page*PerPage+i<families.Length;i++)
            {
                var head = families[page*PerPage+i];
                string family = head.Family;
                bool found = player.KnowsFamily(family);
                bool paid = found && player.FamilyPaid(family);
                float y = 139-i*341;
                Card(0,y,880,316,found && !paid);
                var icon = Picture(content,"Head",head.Icon,Vector2.one*265,new Vector2(-257,y));
                OutlinePart(icon);
                if (found) portraits[i] = icon.rectTransform;
                else icon.color = new Color(.43f,.43f,.5f);
                string name = family switch
                {
                    "InfernalGuard" => "Infernal Guard",
                    "SkeletonPirate" => "Skeleton Pirate",
                    "VioletSkeletonWarrior" => "Violet Skeleton Warrior",
                    _ => family
                };
                Text(name,53,y+85,147,503);
                if (found && !paid)
                {
                    Text("DISCOVERED",34,y+19,147,480,Mint);
                    Action(content,"CLAIM  +15 GOLD",454,102,147,y-72,()=>
                    {
                        if (player.ClaimFamily(family)) Reward(15);
                    });
                }
                else
                {
                    Text(paid ? "GOLD CLAIMED" : "LOCKED",41,y-5,147,475,paid ? Mint : Gold);
                    Text(paid ? "Family collected" : "Build in the lab for +15 gold",36,y-84,147,497);
                }
            }
            Text($"{page+1} / {pages}",46,-431,0,255,Gold);
            if (page>0) Action(content,"PREV",264,103,-296,-431,()=>Show(page-1));
            if (page+1<pages) Action(content,"NEXT",264,103,296,-431,()=>Show(page+1));
        }
    }
}
