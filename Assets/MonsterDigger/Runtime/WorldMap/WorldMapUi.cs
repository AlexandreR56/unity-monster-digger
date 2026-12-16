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

        internal static Image TutorialHand(Transform parent, Sprite sprite, float size)
        {
            var hand = Picture(parent, "Touch guide", sprite, Vector2.one * size);
            var outline = hand.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(4f, -4f);
            return hand;
        }

        internal static void Point(ref Image hand, Transform target, Sprite sprite, float scale = 1)
        {
            if (hand == null) hand = TutorialHand(target, sprite, 130f);
            if (hand.transform.parent != target) hand.transform.SetParent(target,false);
            hand.gameObject.SetActive(true);
            float press = Mathf.Pow(Mathf.Max(0,Mathf.Sin(Time.unscaledTime*6)),3);
            hand.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(87,-66),new Vector2(39,-32),press)*scale;
            hand.rectTransform.localScale = Vector3.one * (1-.18f*press)*scale;
        }

        internal static void CloseOnBackdrop(Image backdrop, UnityEngine.Events.UnityAction close)
        {
            backdrop.raycastTarget = true;
            var button = backdrop.GetComponent<Button>() ?? backdrop.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(close);
        }

        internal static void OutlineProgress(TMP_Text label)
        {
            label.outlineColor = new Color32(0, 0, 0, 255);
            label.outlineWidth = .42f;
        }

        internal static void CloseBar(Transform parent, Sprite sprite, TMP_FontAsset font,
            UnityEngine.Events.UnityAction close, float y, float margin = 0f, float height = 108f)
        {
            var face = Picture(parent, "Close menu", sprite, new Vector2(-margin * 2f, height));
            face.type = Image.Type.Sliced;
            face.preserveAspect = false;
            face.raycastTarget = true;
            var rect = face.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.right;
            rect.anchoredPosition = new Vector2(0, y);
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(close);
            face.gameObject.AddComponent<Brototo.Gameplay.ButtonPressBounce>();
            var label = Label(rect, font, "CLOSE", height * .42f, default, default);
            Stretch(label.rectTransform);
        }

        internal static Button StoneButton(Transform parent, GameObject prefab, string name,
            Vector2 size, Vector2 position)
        {
            var control = Object.Instantiate(prefab, parent);
            control.name = name;
            var rect = (RectTransform)control.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.localScale = Vector3.one;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return control.GetComponent<Button>();
        }
    }
}
