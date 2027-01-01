using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.WorldMap
{
    // Keep the authored anchors and scale, including stretched full-screen maps.
    internal readonly struct MenuZoom
    {
        private const float FoldedScale = .08f;
        private readonly RectTransform panel;
        private readonly Vector2 rest, offset;
        private readonly Vector3 scale;

        internal MenuZoom(RectTransform panel, RectTransform button)
        {
            this.panel = panel;
            rest = panel.anchoredPosition;
            scale = panel.localScale;
            Vector3 source = button.TransformPoint(button.rect.center);
            Vector3 center = panel.TransformPoint(panel.rect.center * FoldedScale);
            offset = panel.parent.InverseTransformVector(source - center);
        }

        internal void Apply(float progress)
        {
            float remaining = 1f - Mathf.SmoothStep(0f, 1f, progress);
            panel.anchoredPosition = rest + offset * remaining;
            panel.localScale = scale * Mathf.Lerp(1f, FoldedScale, remaining);
        }
    }

    internal static class WorldMapUi
    {
        internal static readonly Color Gold = new(1f, .79f, .43f);
        internal static readonly Color Paper = new(1f, .94f, .81f);
        internal static readonly Color RewardedGold = new Color32(255, 199, 66, 255);

        internal static RectTransform Box(Transform parent, string name, Vector2 size = default, Vector2 position = default)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (parent != null)
                rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        internal static RectTransform RewardedBoard(Transform parent, string name, Vector3 position, float angle, Vector2 size)
        {
            var board = Box(parent, name, size);
            var canvas = board.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            board.SetLocalPositionAndRotation(position, Quaternion.Euler(angle, 0f, 0f));
            board.localScale = Vector3.one * .005f;
            Picture(board, "Trim", null, size).color = RewardedGold;
            Picture(board, "Enamel", null, size - Vector2.one * 16).color = new Color32(53, 26, 71, 255);
            return board;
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
            => OutlinedIcon(parent, "Touch guide", sprite, size, Vector2.zero, 4f);

        internal static Image PowerIcon(Transform parent, Sprite sprite, float size, Vector2 offset)
            => OutlinedIcon(parent, "Power sword", sprite, size, offset, size * .032f);

        private static Image OutlinedIcon(Transform parent, string name, Sprite sprite, float size, Vector2 offset, float width)
        {
            var icon = Picture(parent, name, sprite, Vector2.one * size, offset);
            var outline = icon.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(width, -width);
            return icon;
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

        internal static void OutlinePart(Image part)
        {
            var edge = part.gameObject.AddComponent<UnityEngine.UI.Outline>();
            edge.effectColor = Color.black;
            edge.effectDistance = new Vector2(2.6f, -2.6f);
        }

        internal static void OutlineProgress(TMP_Text label)
        {
            label.outlineColor = new Color32(0, 0, 0, 255);
            label.outlineWidth = .42f;
        }

        internal const float CloseHeight = 135f;
        internal const float CraftHeight = 216f;

        internal static void LayoutCraftActions(Button close, Button craft, float centerY,
            float scale = 1f, float inset = 0f)
        {
            // The skull shifts the center of the green surface below the frame midpoint.
            float labelY = centerY - 14f;
            Place(close, 0f, .5f, CloseHeight, labelY);
            Place(craft, .5f, 1f, CraftHeight, centerY);

            void Place(Button action, float left, float right, float height, float y)
            {
                var rect = (RectTransform)action.transform;
                rect.anchorMin = new Vector2(left, 0f);
                rect.anchorMax = new Vector2(right, 0f);
                rect.pivot = Vector2.one * .5f;
                rect.sizeDelta = new Vector2((-inset - 14f) / scale, height / scale);
                float offset = (inset - 14f) * .5f;
                rect.anchoredPosition = new Vector2(left == 0 ? offset : -offset, y) / scale;

                var caption = action.GetComponentInChildren<TMP_Text>(true);
                caption.rectTransform.SetParent(rect, false);
                caption.rectTransform.localScale = Vector3.one;
                caption.rectTransform.pivot = Vector2.one * .5f;
                Stretch(caption.rectTransform);
                caption.rectTransform.anchoredPosition = Vector2.up * ((labelY - y) / scale);
                caption.margin = Vector4.zero;
                caption.alignment = TextAlignmentOptions.Center;
                caption.enableAutoSizing = false;
                caption.fontSize = 68f / scale;
                caption.fontMaterial.EnableKeyword("OUTLINE_ON");
                OutlineProgress(caption);
            }
        }

        internal static void CloseBar(Transform parent, Sprite sprite, TMP_FontAsset font,
            UnityEngine.Events.UnityAction close, float y, float margin = 0f, float height = 108f)
        {
            var rect = MenuButton(parent, sprite, font, "CLOSE", close, height).image.rectTransform;
            rect.name = "Close menu";
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.right;
            rect.sizeDelta = new Vector2(-margin * 2f, height);
            rect.anchoredPosition = new Vector2(0, y);
        }

        internal static Button MenuButton(Transform parent, Sprite sprite, TMP_FontAsset font,
            string title, UnityEngine.Events.UnityAction action, float height)
        {
            var face = Picture(parent, title, sprite, new Vector2(0, height));
            face.type = Image.Type.Sliced;
            face.preserveAspect = false;
            face.raycastTarget = true;
            var rect = face.rectTransform;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (action != null) button.onClick.AddListener(action);
            face.gameObject.AddComponent<Brototo.Gameplay.ButtonPressBounce>();
            var label = Label(rect, font, title, height * .42f, default, default);
            Stretch(label.rectTransform);
            return button;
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
