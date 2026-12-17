using System.Collections.Generic;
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
        private readonly Sprite frame, sword;
        private readonly ScrollRect scroll;
        private readonly RectTransform content;
        private readonly TMP_Text empty;
        private readonly List<Row> rows = new();

        private sealed class Row
        {
            internal RectTransform root;
            internal Image portrait;
            internal TMP_Text name, health, force, speed;
        }

        internal CompanionList(RectTransform panel, GravediggerExploration exploration, TMP_FontAsset font,
            Sprite frame, Sprite sword, TMP_Text total, Button pay, Button video)
        {
            this.exploration = exploration;
            this.font = font;
            this.frame = frame;
            this.sword = sword;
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
                RevivedMonster creature = exploration.Monsters[i];
                if (creature.Defeated) continue;
                if (index == rows.Count) rows.Add(CreateRow(index));
                Row row = rows[index++];
                row.root.gameObject.SetActive(true);
                var part = exploration.Definition(creature.parts[(int)AnatomicalSlot.Head]) ??
                    exploration.Definition(creature.parts[(int)AnatomicalSlot.Torso]);
                row.portrait.sprite = part?.Icon;
                row.portrait.enabled = row.portrait.sprite != null;
                row.name.text = $"#{i + 1}  {part?.Family}";
                row.health.text = $"HP  {creature.health - creature.damage}/{creature.health}";
                row.health.color = creature.damage > 0 ? new Color(1f, .57f, .45f) : new Color(.64f, 1f, .59f);
                row.force.SetText("{0}", creature.power);
                row.speed.text = $"Speed  {creature.speed}";
            }
            for (int i = index; i < rows.Count; i++) rows[i].root.gameObject.SetActive(false);
            empty.gameObject.SetActive(index == 0);
            content.sizeDelta = new Vector2(0, index * RowHeight);
            if (!reset) return;
            scroll.StopMovement();
            content.anchoredPosition = Vector2.zero;
        }

        private Row CreateRow(int index)
        {
            var root = Box(content, "Companion", new Vector2(726, RowHeight - 8));
            root.anchorMin = root.anchorMax = new Vector2(.5f, 1);
            root.anchoredPosition = Vector2.down * ((index + .5f) * RowHeight);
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
