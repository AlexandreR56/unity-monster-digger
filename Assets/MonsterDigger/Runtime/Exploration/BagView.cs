using Brototo.Gameplay;
using MonsterDigger.Creatures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.Exploration
{
    internal sealed class BagView
    {
        private readonly GravediggerExploration exploration;
        private readonly RectTransform panel;
        private readonly Sprite frame, button, trash;
        private readonly TMP_Text hint;
        private readonly System.Collections.Generic.List<Slot> slots = new();
        private const float BorderThickness = 12f;
        private static readonly Color32 CommonBorder = new(145, 145, 145, 255);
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
                cell.color = site == null ? EmptyBorder : part?.Rarity switch
                {
                    PartRarity.Uncommon => new Color32(68, 153, 102, 255),
                    PartRarity.Rare => new Color32(61, 133, 216, 255),
                    PartRarity.Epic => new Color32(155, 83, 207, 255),
                    _ => CommonBorder
                };
            }
        }

        internal BagView(GravediggerExploration exploration, RectTransform panel, Sprite frame,
            Sprite button, Sprite trash, TMP_FontAsset font)
        {
            this.exploration = exploration;
            this.panel = panel;
            this.frame = frame;
            this.button = button;
            this.trash = trash;
            hint = Rect("Discard hint", panel, 710, 72).gameObject.AddComponent<TextMeshProUGUI>();
            hint.rectTransform.anchoredPosition = new Vector2(0, -323);
            hint.font = font;
            hint.fontSize = 32;
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 24;
            hint.fontSizeMax = 32;
            hint.alignment = TextAlignmentOptions.Center;
            hint.raycastTarget = false;
        }

        internal void Open()
        {
            hint.text = string.Empty;
            int capacity = Mathf.Max(exploration.BagCapacity, exploration.CarriedCount);
            int columns = (capacity + 1) / 2;
            const float gap = 12f;
            const float panelPadding = 54f;
            float previousCellSize = Mathf.Min(227f, 706f / columns) - 15f;
            float pictureSize = previousCellSize * .93f * 1.33f;
            float cellSize = pictureSize + 2f * BorderThickness + 4f;
            float gridWidth = columns * (cellSize + gap) - gap;
            float availableWidth = ((RectTransform)panel.parent).rect.width / panel.localScale.x - 24f;
            float fit = Mathf.Min(1f, (availableWidth - panelPadding) / gridWidth);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, gridWidth * fit + panelPadding);
            float pitch = (cellSize + gap) * fit;
            cellSize *= fit;
            pictureSize *= fit;
            while (slots.Count < capacity) slots.Add(CreateSlot());
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                slot.cell.gameObject.SetActive(i < capacity);
                if (i >= capacity) continue;
                slot.cell.rectTransform.anchoredPosition = new Vector2(
                    (i % columns - (columns - 1) * .5f) * pitch, 12f + (.5f - i / columns) * (pitch + 3f));
                slot.cell.rectTransform.sizeDelta = Vector2.one * cellSize;
                slot.picture.rectTransform.sizeDelta = Vector2.one * pictureSize;
                slot.discard.image.rectTransform.anchoredPosition = new Vector2(cellSize * .36f, -cellSize * .36f);
                slot.Show(i < exploration.CarriedCount ? exploration.Carried[i] : null);
            }
        }

        private Slot CreateSlot()
        {
            var slot = new Slot();
            slot.cell = Picture("Part", panel, frame, 205);
            slot.cell.type = Image.Type.Sliced;
            slot.background = Picture("Background", slot.cell.transform, frame, 0);
            slot.background.type = Image.Type.Sliced;
            slot.background.rectTransform.anchorMin = Vector2.zero;
            slot.background.rectTransform.anchorMax = Vector2.one;
            slot.background.rectTransform.offsetMin = Vector2.one * BorderThickness;
            slot.background.rectTransform.offsetMax = Vector2.one * -BorderThickness;
            slot.picture = Picture("Illustration", slot.cell.transform, null, 194);
            slot.picture.preserveAspect = true;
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
