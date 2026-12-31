using System.Collections.Generic;
using Brototo.Gameplay;
using MonsterDigger.Creatures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static MonsterDigger.WorldMap.WorldMapUi;

namespace MonsterDigger.Exploration
{
    internal sealed class CompanionList
    {
        private const float RowHeight = 252f;
        private readonly GravediggerExploration exploration;
        private readonly TMP_FontAsset font;
        private readonly ArmySector sector;
        private readonly Sprite frame, sword, button, skull, adIcon;
        private readonly ScrollRect scroll;
        private readonly RectTransform content;
        private readonly TMP_Text empty;
        private readonly List<Row> rows = new();
        private Row recovery;
        private Button previous, next, revive;
        private TMP_Text caption;
        private Image videoIcon;
        private int selected;

        private sealed class Row
        {
            internal RectTransform root;
            internal RevivedMonster creature;
            internal Image portrait;
            internal TMP_Text name, health, force, speed;
        }

        internal CompanionList(RectTransform panel, GravediggerExploration exploration, TMP_FontAsset font,
            Sprite frame, ArmySector sector, TMP_Text total, Button pay, Button video, Sprite skull, Sprite adIcon)
        {
            this.exploration = exploration;
            this.font = font;
            this.frame = frame;
            this.sector = sector;
            sword = sector.forceSprite;
            button = pay.image.sprite;
            this.skull = skull;
            this.adIcon = adIcon;
            // The close bar extends 120 units below the stone panel.
            panel.anchorMin = new Vector2(.5f, .05f);
            panel.anchorMax = new Vector2(.5f, .95f);
            panel.sizeDelta = new Vector2(890, -120);
            panel.anchoredPosition = new Vector2(0, 60);
            total.rectTransform.anchorMin = total.rectTransform.anchorMax = new Vector2(.5f, 1);
            total.rectTransform.anchoredPosition = new Vector2(0, -174);
            total.rectTransform.sizeDelta = new Vector2(760, 82);
            total.alignment = TextAlignmentOptions.Center;
            total.enableAutoSizing = false;
            total.fontSize = 48;
            total.color = Gold;
            PowerIcon(total.transform, sword, 68, new Vector2(-152, 0));
            AnchorRecovery(pay, -146);
            AnchorRecovery(video, 146);

            var host = Box(panel, "Companions");
            Stretch(host, new Vector2(59, 157), new Vector2(-59, -230));
            scroll = host.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 55;
            var viewport = Box(host, "Viewport");
            Stretch(viewport, default, new Vector2(-42, 0));
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll.viewport = viewport;
            content = Box(viewport, "Creatures");
            content.anchorMin = Vector2.up;
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f, 1);
            scroll.content = content;
            empty = Label(viewport, font, "No creature",
                41, new Vector2(720, 90), default);

            var track = Picture(host, "Scrollbar", null, new Vector2(38, 0));
            track.rectTransform.anchorMin = Vector2.right;
            track.rectTransform.anchorMax = Vector2.one;
            track.rectTransform.anchoredPosition = new Vector2(-19, 0);
            track.color = new Color(.09f, .04f, .14f, .72f);
            track.raycastTarget = true;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            var thumb = Picture(track.transform, "Handle", null, default);
            Stretch(thumb.rectTransform);
            thumb.color = Gold;
            thumb.raycastTarget = true;
            bar.handleRect = thumb.rectTransform;
            bar.targetGraphic = thumb;
            bar.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        private static void AnchorRecovery(Button button, float x)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(x, 94);
        }

        internal void Refresh(bool reset)
        {
            int index = 0;
            for (int i = 0; i < exploration.Monsters.Count; i++)
            {
                var creature = exploration.Monsters[i];
                if (creature.Defeated) continue;
                if (index == rows.Count) rows.Add(CreateRow(index));
                Bind(rows[index], index, creature, reset);
                index++;
            }
            for (int i = index; i < rows.Count; i++) rows[i].root.gameObject.SetActive(false);
            int count = exploration.Fallen.Count;
            if (count > 0)
            {
                if (recovery == null) CreateRecovery(index);
                selected = reset ? 0 : Mathf.Min(selected, count - 1);
                recovery.root.anchoredPosition = Vector2.down * ((index + .5f) * RowHeight);
                ShowSelected(reset);
                index++;
            }
            else if (recovery != null)
                recovery.root.gameObject.SetActive(false);
            if (reset && sector.Laboratory?.CanShowRecoveryAd == true)
                exploration.Analytics?.Offer("creature_recovery", true);
            else if (reset && count > 0 && recovery.creature.SecondsToFree > 0 && exploration.Monsters.Count < exploration.ArmyLimit)
                exploration.Analytics?.Offer("creature_recovery", revive.interactable);
            empty.gameObject.SetActive(index == 0);
            content.sizeDelta = new Vector2(0, index * RowHeight);
            if (!reset) return;
            scroll.StopMovement();
            content.anchoredPosition = Vector2.zero;
        }

        private void Step(int delta)
        {
            int count = exploration.Fallen.Count;
            if (count < 2) return;
            selected = (selected + delta + count) % count;
            ShowSelected(false);
        }

        private void ShowSelected(bool reset)
        {
            int count = exploration.Fallen.Count;
            var dead = exploration.Fallen[count - 1 - selected];
            Bind(recovery, 0, dead, reset);
            previous.gameObject.SetActive(count > 1);
            next.gameObject.SetActive(count > 1);
            recovery.health.SetText("DEAD {0}/{1}", selected + 1, count);
            bool full = exploration.Monsters.Count >= exploration.ArmyLimit;
            int wait = dead.SecondsToFree;
            bool available = exploration.CanRecover(dead) && (wait == 0 || sector.Laboratory?.AdReady == true);
            ShowRecovery(full, available, wait);
        }

        private void Bind(Row row, int index, RevivedMonster creature, bool reset)
        {
            row.root.gameObject.SetActive(true);
            if (!reset && row.creature == creature) return;
            bool dead = row == recovery;
            row.creature = creature;
            var part = exploration.Definition(creature.parts[(int)AnatomicalSlot.Head]) ??
                exploration.Definition(creature.parts[(int)AnatomicalSlot.Torso]);
            row.portrait.sprite = part?.Icon;
            row.portrait.enabled = row.portrait.sprite != null;
            row.portrait.color = dead ? new Color(.76f, .67f, .79f) : Color.white;
            row.name.enableAutoSizing = true;
            row.name.fontSizeMin = 23;
            row.name.fontSizeMax = 39;
            row.name.text = $"{creature.Name}  •  LV {creature.Level}";
            row.force.SetText("{0}", creature.power);
            if (dead) return;
            row.health.color = creature.damage > 0 ? new Color(1f, .57f, .45f) : new Color(.64f, 1f, .59f);
            row.health.text = $"HP  {creature.health - creature.damage}/{creature.health}";
            row.speed.enableAutoSizing = true;
            row.speed.fontSizeMin = 23;
            row.speed.fontSizeMax = 36;
            row.speed.text = $"Speed {creature.speed}   •   " + (creature.Level >= 5 ? "MAX" : $"{creature.wins%3}/3 wins");
        }

        private void ShowRecovery(bool full, bool available, int wait)
        {
            string message = full ? "army full, buy upgrade to shop" :
                wait == 0 ? "FREE REVIVE" : (available ? "REVIVE" : "NO AD") +
                    $"\n<size=60%>Free in {wait/60:00}:{wait%60:00}</size>";
            if (caption.text == message) return;
            revive.interactable = available;
            revive.image.sprite = full ? button : sector.Laboratory.AssemblyUI.ReviveSprite;
            revive.image.type = full ? Image.Type.Sliced : Image.Type.Simple;
            revive.image.color = full ? Gold : available ? new Color(.50f, 1f, .66f) : new Color(.55f, .92f, .62f);
            videoIcon.gameObject.SetActive(!full && wait > 0);
            caption.rectTransform.sizeDelta = new Vector2(full || wait == 0 ? 284 : 214, 104);
            caption.rectTransform.anchoredPosition = full || wait == 0 ? Vector2.zero : new Vector2(40, -4);
            caption.text = message;
        }

        private Button PageButton(string title, float x, int delta)
        {
            var face = Picture(recovery.root, title, button, Vector2.one * 90, new Vector2(x, 74));
            face.type = Image.Type.Sliced;
            face.preserveAspect = false;
            face.raycastTarget = true;
            face.color = Gold;
            var control = face.gameObject.AddComponent<Button>();
            control.targetGraphic = face;
            control.navigation = new Navigation { mode = Navigation.Mode.None };
            face.gameObject.AddComponent<ButtonPressBounce>();
            Picture(face.transform, "Arrow", sector.Laboratory.AssemblyUI.PageArrow(delta > 0), Vector2.one * 66);
            control.onClick.AddListener(() => Step(delta));
            return control;
        }

        private void CreateRecovery(int index)
        {
            recovery = CreateRow(index, true);
            recovery.speed.gameObject.SetActive(false);
            recovery.name.alignment = TextAlignmentOptions.Center;
            recovery.name.rectTransform.sizeDelta = new Vector2(288, 62);
            recovery.name.rectTransform.anchoredPosition = new Vector2(115, 74);
            recovery.name.enableAutoSizing = true;
            recovery.name.fontSizeMin = 24;
            recovery.name.fontSizeMax = 39;
            // Straddle the portrait's top edge while keeping the badge inside the scroll mask.
            var ribbon = Picture(recovery.root, "Dead counter", button, new Vector2(222, 52), new Vector2(-252, 97));
            ribbon.type = Image.Type.Sliced;
            ribbon.preserveAspect = false;
            ribbon.color = new Color(.84f, .13f, .17f);
            recovery.health.rectTransform.SetParent(ribbon.transform, false);
            Stretch(recovery.health.rectTransform, new Vector2(6, 0), new Vector2(-6, 0));
            recovery.health.alignment = TextAlignmentOptions.Center;
            recovery.health.color = Color.white;
            recovery.health.enableAutoSizing = true;
            recovery.health.fontSizeMin = 32;
            recovery.health.fontSizeMax = 39;
            OutlineProgress(recovery.health);
            recovery.force.alignment = TextAlignmentOptions.Center;
            recovery.force.rectTransform.sizeDelta = new Vector2(138, 64);
            recovery.force.rectTransform.anchoredPosition = new Vector2(-56, -87);
            recovery.force.fontSize = 60;
            previous = PageButton("Previous fallen", -78, -1);
            next = PageButton("Next fallen", 308, 1);
            var badge = Picture(recovery.root, "Fallen", skull, Vector2.one * 64, new Vector2(-175, -74));
            badge.color = new Color(1f, .24f, .20f);
            var face = Picture(recovery.root, "Revive", button, new Vector2(332, 136), new Vector2(186, -43));
            face.preserveAspect = false;
            face.raycastTarget = true;
            revive = face.gameObject.AddComponent<Button>();
            revive.targetGraphic = face;
            revive.transition = Selectable.Transition.None;
            revive.navigation = new Navigation { mode = Navigation.Mode.None };
            face.gameObject.AddComponent<ButtonPressBounce>();
            videoIcon = Picture(face.transform, "Video", adIcon, Vector2.one * 54, new Vector2(-88, -4));
            caption = Label(face.transform, font, "Recovery", 38, default, default);
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 22;
            caption.fontSizeMax = 38;
            caption.textWrappingMode = TextWrappingModes.Normal;
            OutlineProgress(caption);
            revive.onClick.AddListener(() => sector.Laboratory.WatchFor(recovery.creature));
        }

        private Row CreateRow(int index, bool fallen = false)
        {
            var root = Box(content, "Companion", new Vector2(726, RowHeight - 8));
            root.anchorMin = root.anchorMax = new Vector2(.5f, 1);
            root.anchoredPosition = Vector2.down * ((index + .5f) * RowHeight);
            if (fallen)
                PowerIcon(root, sword, 82, new Vector2(-56, -14));
            else
                PowerIcon(root, sword, 54, new Vector2(-94, -29));
            var border = Picture(root, "Portrait frame", frame, Vector2.one * 214.5f, new Vector2(-252, 0));
            border.type = Image.Type.Sliced;
            border.preserveAspect = false;
            border.color = new Color(.78f, .69f, .86f);
            var row = new Row
            {
                root = root,
                portrait = Picture(border.transform, "Portrait", null, Vector2.one * 196.3f),
                name = Label(root, font, "Name", 39, new Vector2(480, 56), new Vector2(118, 90)),
                health = Label(root, font, "Health", 47.6f, new Vector2(480, 62), new Vector2(118, 30)),
                force = Label(root, font, "Power", 43.4f, new Vector2(416, 56), new Vector2(150, -29)),
                speed = Label(root, font, "Speed", 43.4f, new Vector2(480, 56), new Vector2(118, -85))
            };
            row.portrait.preserveAspect = true;
            row.name.color = Gold;
            row.name.alignment = row.health.alignment = row.force.alignment = row.speed.alignment = TextAlignmentOptions.Left;
            Picture(root, "Divider", null, new Vector2(710, 2), new Vector2(0, 2 - RowHeight / 2)).color = new Color(1,.8f,.55f,.34f);
            return row;
        }
    }
}
