using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.WorldMap
{
    internal static class WorldMapUi
    {
        internal static readonly Color Gold = new(1f, .79f, .43f);
        internal static readonly Color Paper = new(1f, .94f, .81f);

        internal static RectTransform Box(Transform parent, string name, Vector2 size = default, Vector2 position = default)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (parent != null)
                rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        internal static void Stretch(RectTransform rect, Vector2 min = default, Vector2 max = default)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min;
            rect.offsetMax = max;
        }

        internal static Image Picture(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 position = default)
        {
            var image = Box(parent, name, size, position).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.raycastTarget = false;
            return image;
        }

        internal static TextMeshProUGUI Label(Transform parent, TMP_FontAsset font, string title,
            float fontSize, Vector2 size, Vector2 position)
        {
            var text = Box(parent, title, size, position).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = title;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Paper;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        internal static Button StoneButton(Transform parent, GameObject prefab, string name,
            Vector2 size, Vector2 position, Sprite icon = null)
        {
            var control = Object.Instantiate(prefab, parent);
            control.name = name;
            var rect = (RectTransform)control.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.localScale = Vector3.one;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var button = control.GetComponent<Button>();
            var graphic = control.transform.Find("Icon")?.GetComponent<Image>();
            if (graphic != null && icon != null)
            {
                graphic.sprite = icon;
                graphic.rectTransform.sizeDelta = size * .63f;
                graphic.preserveAspect = true;
                graphic.color = Gold;
            }
            return button;
        }
    }
}
