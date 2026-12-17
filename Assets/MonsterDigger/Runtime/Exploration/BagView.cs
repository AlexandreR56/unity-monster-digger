using Brototo.Gameplay;
using MonsterDigger.Creatures;
using TMPro;
using static MonsterDigger.WorldMap.WorldMapUi;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.Exploration
{
    internal sealed class BagView
    {
        private readonly GravediggerExploration exploration;
        private readonly RectTransform panel;
        private readonly ScrollRect grid;
        private readonly float panelScale;
        private readonly Sprite frame, button, trash;
        private readonly TMP_Text hint, deadLabel, action;
        private readonly Image portrait, body, strip;
        private readonly Button watch, left, right;
        private readonly ArmySector sector;
        private RevivedMonster chosen;
        private int index;

        private void Step(int delta)
        {
            int n = exploration.Fallen.Count;
            if (n == 0) return;
            index = (index + n + delta) % n;
            chosen = null;
            RefreshDead();
        }

        internal void RefreshDead()
        {
            int n = exploration.Fallen.Count;
            if (strip.gameObject.activeSelf != (n > 0)) { Open(); return; }
            if (n == 0) return;
            index = Mathf.Min(index, n - 1);
            var dead = exploration.Fallen[n - 1 - index];
            if (chosen != dead)
            {
                chosen = dead;
                exploration.Analytics?.Offer("creature_recovery", exploration.CanRecover(chosen) && sector.Laboratory.AdReady);
                var head = exploration.Definition(dead.parts[0]);
                body.sprite = exploration.Definition(dead.parts[1])?.Icon;
                portrait.enabled = head != null;
                portrait.sprite = head?.Icon;
                deadLabel.text = $"DEAD  {index+1}/{n}";
                left.gameObject.SetActive(n > 1);
                right.gameObject.SetActive(n > 1);
            }
            bool full = exploration.Monsters.Count >= exploration.ArmyLimit;
            bool ready = exploration.CanRecover(chosen) && sector.Laboratory.AdReady;
            watch.interactable = ready;
            watch.image.color = ready ? new Color(.32f,.92f,.46f) : new Color(.48f,.44f,.56f);
            action.text = full ? "ARMY FULL" : ready ? "REVIVE" : "REVIVE\n<size=70%>NO AD</size>";
        }
        private readonly System.Collections.Generic.List<Slot> slots = new();
        private const float BorderThickness = 12f;

        private static readonly Color32 EmptyBorder = new(180, 180, 180, 160);
        private static readonly Color32 FilledBackground = new(248, 248, 248, 255);
        private static readonly Color32 EmptyBackground = new(229, 229, 229, 210);

        private sealed class Slot
        {
            internal Image cell, background, picture;
            internal Button discard;
            internal ExcavationSite item;

            internal void Show(ExcavationSite site)
            {
                item = site;
                picture.enabled = site != null;
                var part = site?.Anatomy;
                picture.sprite = part?.Icon;
                discard.gameObject.SetActive(site != null);
                background.color = site == null ? EmptyBackground : FilledBackground;
                cell.color = site == null ? EmptyBorder : site.FindColor;
            }
        }

        internal BagView(GravediggerExploration exploration, RectTransform panel, Sprite frame,
            Sprite button, Sprite trash, TMP_FontAsset font, ArmySector sector, Sprite skull, Sprite video)
        {
            this.exploration = exploration;
            this.panel = panel;
            panelScale = panel.localScale.x;
            var viewport = Rect("Bag viewport", panel, 0, 0);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            grid = viewport.gameObject.AddComponent<ScrollRect>();
            grid.horizontal = false;
            grid.movementType = ScrollRect.MovementType.Clamped;
            grid.scrollSensitivity = 55;
            grid.viewport = viewport;
            grid.content = Rect("Bag rows", viewport, 0, 0);
            grid.content.anchorMin = Vector2.up;
            grid.content.anchorMax = Vector2.one;
            grid.content.pivot = new Vector2(.5f, 1f);
            this.frame = frame;
            this.button = button;
            this.trash = trash;
            hint = Rect("Discard hint", panel, 710, 72).gameObject.AddComponent<TextMeshProUGUI>();
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(.5f, 0);
            hint.rectTransform.anchoredPosition = new Vector2(0, 46);
            hint.font = font;
            hint.fontSize = 32;
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 24;
            hint.fontSizeMax = 32;
            hint.alignment = TextAlignmentOptions.Center;
            hint.raycastTarget = false;
            this.sector = sector;
            strip = Picture("Fallen",panel,frame,0);
            strip.type = Image.Type.Sliced;
            strip.rectTransform.sizeDelta = new Vector2(780,144);
            strip.rectTransform.anchorMin = strip.rectTransform.anchorMax = new Vector2(.5f, 0);
            strip.rectTransform.anchoredPosition = new Vector2(0, 151);
            strip.color = new Color(.17f,.09f,.23f);
            body = Picture("Body",strip.transform,null,88);
            portrait = Picture("Head",strip.transform,null,80);
            var back = Picture("Portrait",strip.transform,frame,113);
            back.color = new Color(.55f,.39f,.66f);
            back.rectTransform.anchoredPosition = new Vector2(-240,0);
            back.transform.SetAsFirstSibling();
            body.rectTransform.anchoredPosition = new Vector2(-240,-21);
            portrait.rectTransform.anchoredPosition = new Vector2(-240,29);
            portrait.preserveAspect = body.preserveAspect = true;
            var mark = Picture("Fallen mark",strip.transform,skull,60);
            mark.rectTransform.anchoredPosition = new Vector2(-182,0);
            mark.color = new Color(1,.38f,.34f);
            deadLabel = Label(strip.transform,font,"Dead",34,new Vector2(206,65),new Vector2(-55,0));
            deadLabel.color = mark.color;
            Button Control(string caption,float x,float width)
            {
                var face = Picture(caption,strip.transform,button,0);
                face.rectTransform.sizeDelta = new Vector2(width,110);
                face.rectTransform.anchoredPosition = new Vector2(x,0);
                face.type = Image.Type.Sliced;
                face.raycastTarget = true;
                var b = face.gameObject.AddComponent<Button>();
                b.targetGraphic = face;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.gameObject.AddComponent<ButtonPressBounce>();
                if (width < 140) Label(face.transform,font,caption,52,new Vector2(98,86),Vector2.zero);
                return b;
            }
            left = Control("<",-330,100);
            right = Control(">",330,100);
            left.onClick.AddListener(() => Step(-1));
            right.onClick.AddListener(() => Step(1));
            watch = Control("Watch",160,225);
            Picture("Video",watch.transform,video,55).rectTransform.anchoredPosition = new Vector2(-73,0);
            action = Label(watch.transform,font,"REVIVE",33,new Vector2(150,72),new Vector2(29,0));
            action.enableAutoSizing = true;
            action.fontSizeMax = 33;
            action.fontSizeMin = 21;
            OutlineProgress(action);
            watch.onClick.AddListener(() => sector.Laboratory.WatchFor(chosen));
            strip.gameObject.SetActive(false);
        }

        internal void Open()
        {
            hint.text = string.Empty;
            bool hasDead = exploration.Fallen.Count != 0;
            strip.gameObject.SetActive(hasDead);
            chosen = null;
            if (hasDead) RefreshDead();
            int capacity = Mathf.Max(exploration.BagCapacity, exploration.CarriedCount);
            const int columns = 4;
            int rows = Mathf.CeilToInt(capacity / (float)columns);
            Vector2 available = ((RectTransform)panel.parent).rect.size / panelScale;
            float pitch = Mathf.Min((available.x - 106f) / columns, 236f);
            float cellSize = pitch - 12f;
            float pictureSize = cellSize - 2f * BorderThickness;
            float bottom = hasDead ? 236f : 82f;
            const float top = 120f;
            float height = Mathf.Min(rows * pitch + top + bottom, available.y - 330f);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, columns * pitch + 58f);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            Stretch(grid.viewport, new Vector2(22, bottom), new Vector2(-22, -top));
            grid.StopMovement();
            grid.content.sizeDelta = new Vector2(0, rows * pitch);
            grid.content.anchoredPosition = Vector2.zero;
            grid.vertical = rows * pitch > height - top - bottom + .1f;
            while (slots.Count < capacity) slots.Add(CreateSlot());
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                slot.cell.gameObject.SetActive(i < capacity);
                if (i >= capacity) continue;
                slot.cell.rectTransform.anchoredPosition = new Vector2(
                    (i % columns - (columns - 1) * .5f) * pitch, -(i / columns + .5f) * pitch);
                slot.cell.rectTransform.sizeDelta = Vector2.one * cellSize;
                slot.picture.rectTransform.sizeDelta = Vector2.one * pictureSize;
                slot.discard.image.rectTransform.anchoredPosition = new Vector2(cellSize * .36f, -cellSize * .36f);
                slot.Show(i < exploration.CarriedCount ? exploration.Carried[i] : null);
            }
        }

        private Slot CreateSlot()
        {
            var slot = new Slot();
            slot.cell = Picture("Part", grid.content, frame, 205);
            slot.cell.rectTransform.anchorMin = slot.cell.rectTransform.anchorMax = new Vector2(.5f, 1);
            slot.cell.type = Image.Type.Sliced;
            slot.background = Picture("Background", slot.cell.transform, frame, 0);
            slot.background.type = Image.Type.Sliced;
            slot.background.rectTransform.anchorMin = Vector2.zero;
            slot.background.rectTransform.anchorMax = Vector2.one;
            slot.background.rectTransform.offsetMin = Vector2.one * BorderThickness;
            slot.background.rectTransform.offsetMax = Vector2.one * -BorderThickness;
            slot.picture = Picture("Illustration", slot.cell.transform, null, 194);
            slot.picture.preserveAspect = true;
            OutlinePart(slot.picture);
            var face = Picture("Discard", slot.cell.transform, button, 64);
            face.type = Image.Type.Sliced;
            face.color = new Color(1f, .48f, .46f);
            face.raycastTarget = true;
            slot.discard = face.gameObject.AddComponent<Button>();
            slot.discard.targetGraphic = face;
            slot.discard.navigation = new Navigation { mode = Navigation.Mode.None };
            face.gameObject.AddComponent<ButtonPressBounce>();
            Picture("Trash", face.transform, trash, 56).preserveAspect = true;
            slot.discard.onClick.AddListener(() =>
            {
                if (slot.item == null) return;
                if (!exploration.Discard(slot.item))
                {
                    hint.text = "Could not drop this part.";
                    return;
                }
                // Leave a gap until reopening so a second tap cannot discard the next item.
                slot.Show(null);
                hint.text = string.Empty;
            });
            return slot;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, float size)
        {
            var image = Rect(name, parent, size, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform Rect(string name, Transform parent, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
