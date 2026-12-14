using Brototo.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.Exploration
{
    internal sealed class BagView
    {
        private readonly GravediggerExploration exploration;
        private readonly Transform panel;
        private readonly Sprite frame, button, trash;
        private readonly TMP_Text hint;
        private readonly System.Collections.Generic.List<Slot> slots = new();

        private sealed class Slot
        {
            internal Image cell, picture;
            internal Button discard;
            internal ExcavationSite item;

            internal void Show(ExcavationSite site)
            {
                item = site;
                picture.enabled = site != null;
                picture.sprite = site?.Anatomy?.Icon;
                discard.gameObject.SetActive(site != null);
                cell.color = new Color(.78f, .69f, .86f, site == null ? .38f : 1f);
            }
        }

        internal BagView(GravediggerExploration exploration, Transform panel, Sprite frame,
            Sprite button, Sprite trash, TMP_FontAsset font)
        {
            this.exploration = exploration;
            this.panel = panel;
            this.frame = frame;
            this.button = button;
            this.trash = trash;
            hint = Rect("Discard hint", panel, 710, 72).gameObject.AddComponent<TextMeshProUGUI>();
            hint.rectTransform.anchoredPosition = new Vector2(0, -289);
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
            float pitch = Mathf.Min(227f, 706f / columns);
            while (slots.Count < capacity) slots.Add(CreateSlot());
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                slot.cell.gameObject.SetActive(i < capacity);
                if (i >= capacity) continue;
                slot.cell.rectTransform.anchoredPosition = new Vector2(
                    (i % columns - (columns - 1) * .5f) * pitch, 133 - i / columns * 236);
                float size = pitch - 15f;
                slot.cell.rectTransform.sizeDelta = Vector2.one * size;
                slot.picture.rectTransform.sizeDelta = Vector2.one * (size * .93f);
                slot.picture.rectTransform.anchoredPosition = new Vector2(0, 7);
                slot.discard.image.rectTransform.anchoredPosition = new Vector2(size * .31f, -size * .39f);
                slot.Show(i < exploration.CarriedCount ? exploration.Carried[i] : null);
            }
        }

        private Slot CreateSlot()
        {
            var slot = new Slot();
            slot.cell = Picture("Part", panel, frame, 205);
            slot.cell.type = Image.Type.Sliced;
            slot.picture = Picture("Illustration", slot.cell.transform, null, 194);
            slot.picture.preserveAspect = true;
            var face = Picture("Discard", slot.cell.transform, button, 88);
            face.type = Image.Type.Sliced;
            face.color = new Color(1f, .48f, .46f);
            face.raycastTarget = true;
            slot.discard = face.gameObject.AddComponent<Button>();
            slot.discard.targetGraphic = face;
            slot.discard.navigation = new Navigation { mode = Navigation.Mode.None };
            face.gameObject.AddComponent<ButtonPressBounce>();
            Picture("Trash", face.transform, trash, 80).preserveAspect = true;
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
