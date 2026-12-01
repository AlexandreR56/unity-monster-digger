using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Brototo.Recording.Editor
{
    internal sealed class GameplayRecorderPointer : System.IDisposable
    {
        internal const string DefaultHandGuid = "a285ddae67bc47cfa7a90c1c5ba15925";
        private RectTransform hand;
        private Image ripple;
        private Sprite ringSprite;
        private Texture2D ringTexture;
        private GameplayRecordingSettings settings;
        private EditorWindow gameView;
        private float tapAt = -10f;
        private readonly GameObject root;

        internal GameplayRecorderPointer(GameObject root) => this.root = root;

        internal Vector2 Position { get; private set; }

        internal void Initialize(GameplayRecordingSettings options, EditorWindow view)
        {
            settings = options;
            gameView = view;
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            ringTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = "Recording tap ring" };
            var pixels = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                pixels[y * 64 + x] = new Color32(255, 222, 80, (byte)(radius > 25f && radius < 29f ? 255 : 0));
            }
            ringTexture.SetPixels32(pixels);
            ringTexture.Apply();
            ringSprite = Sprite.Create(ringTexture, new Rect(0, 0, 64, 64), Vector2.one * .5f);
            ripple = CreateImage("Tap", ringSprite);
            var image = CreateImage("Hand", options.handSprite != null ? options.handSprite :
                AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(DefaultHandGuid)));
            if (image.sprite == null) throw new System.InvalidOperationException("Gameplay Recorder: missing hand sprite. Assign one in Recording Settings.");
            image.preserveAspect = true;
            hand = image.rectTransform;
            hand.pivot = options.handHotspot;
            hand.sizeDelta = Vector2.one * Mathf.Clamp(options.handSize, 80f, 400f);
            var outline = image.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(3f, -3f);
            Tick();
        }

        private Image CreateImage(string label, Sprite sprite)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(root.transform, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        internal void Tick()
        {
            if (hand == null) return;
            bool available = ReadPointer(out Vector2 position, out bool down, out bool held);
            bool visible = available && position.x >= 0f && position.y >= 0f && position.x <= Screen.width && position.y <= Screen.height &&
                (gameView == null || gameView.hasFocus || EditorWindow.mouseOverWindow == gameView);
            hand.gameObject.SetActive(visible);
            ripple.gameObject.SetActive(visible);
            if (!visible) return;
            Position = position;
            if (down) tapAt = Time.unscaledTime;
            float pulse = Mathf.Clamp01((Time.unscaledTime - tapAt) / .35f);
            hand.anchoredPosition = position - new Vector2(Screen.width, Screen.height) * .5f;
            hand.localScale = Vector3.one * (held ? .86f : 1f + Mathf.Sin(pulse * Mathf.PI) * .07f);
            ripple.rectTransform.anchoredPosition = hand.anchoredPosition;
            ripple.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(settings.handSize * .25f, settings.handSize * .55f, pulse);
            ripple.color = new Color(1f, .86f, .3f, 1f - pulse);
        }

        private static bool ReadPointer(out Vector2 position, out bool down, out bool held)
        {
#if ENABLE_INPUT_SYSTEM
            var touch = Touchscreen.current?.primaryTouch;
            if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame))
            {
                position = touch.position.ReadValue();
                down = touch.press.wasPressedThisFrame;
                held = touch.press.isPressed;
                return true;
            }
            var mouse = Mouse.current;
            if (mouse == null) { position = default; down = held = false; return false; }
            position = mouse.position.ReadValue();
            down = mouse.leftButton.wasPressedThisFrame;
            held = mouse.leftButton.isPressed;
            return true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            position = Input.mousePosition;
            down = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0);
            return Input.mousePresent;
#else
            position = default; down = held = false; return false;
#endif
        }

        public void Dispose()
        {
            if (root != null) Object.DestroyImmediate(root);
            if (ringSprite != null) Object.DestroyImmediate(ringSprite);
            if (ringTexture != null) Object.DestroyImmediate(ringTexture);
        }
    }
}
