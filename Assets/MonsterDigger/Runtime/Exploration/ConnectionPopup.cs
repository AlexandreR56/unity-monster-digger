using Brototo.Gameplay;
using Brototo.Movement;
using MonsterDigger.Foundation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MonsterDigger.Exploration
{
    internal sealed class ConnectionPopup : MonoBehaviour
    {
        private const string CheckUrl = "https://brototo.fr/";
        private BackgroundPause pause;
        private GravediggerExploration game;
        private float blockedAt;
        private FloatingJoystick joystick;
        private Sprite frame, warning, action;
        private TMP_FontAsset font;
        private GameObject overlay;
        private Button retry;
        private TMP_Text caption, message;
        private UnityWebRequest request;
        private NetworkReachability network;
        private float nextPoll, nextCheck;
        private int failures;
        private bool Visible => overlay != null && overlay.activeSelf;

        internal void Configure(GravediggerExploration exploration, BackgroundPause owner, FloatingJoystick input, Sprite panel, Sprite icon,
            Sprite button, TMP_FontAsset typeface)
        {
            game = exploration;
            pause = owner;
            joystick = input;
            frame = panel;
            warning = icon;
            action = button;
            font = typeface;
        }

        private void Update()
        {
            if (!pause.IsApplicationActive) return;
            float now = Time.unscaledTime;
            if (request != null)
            {
                if (!request.isDone) return;
                // Even an HTTP error proves the HTTPS endpoint answered.
                bool online = request.responseCode > 0;
                EndRequest();
                Apply(online);
                return;
            }

            if (!Visible && now >= nextPoll)
            {
                nextPoll = now + 1f;
                var current = Application.internetReachability;
                if (current != network) nextCheck = now;
                network = current;
            }
            if (now < nextCheck) return;
            if (Application.internetReachability == NetworkReachability.NotReachable)
            {
                Apply(false);
                return;
            }

            request = UnityWebRequest.Head(CheckUrl);
            request.timeout = 3;
            request.redirectLimit = 0;
            request.SendWebRequest();
            if (Visible)
            {
                retry.interactable = false;
                caption.text = "Checking…";
            }
        }

        private void Apply(bool online)
        {
            if (online)
            {
                failures = 0;
                nextCheck = Time.unscaledTime + 30f;
                if (Visible)
                {
                    game.Analytics?.Track("connection_restored", ("elapsed_s", (int)(Time.unscaledTime - blockedAt)));
                    Hide();
                }
                return;
            }
            if (!Visible && ++failures < 2)
            {
                nextCheck = Time.unscaledTime + 1f;
                return;
            }

            nextCheck = float.PositiveInfinity;
            if (Visible)
            {
                message.text = "Still offline. Try again.";
                return;
            }
            blockedAt = Time.unscaledTime;
            game.Analytics?.Track("connection_blocked", ("network", Application.internetReachability));
            pause.SetConnectionPaused(true);
            joystick.CancelInput();
            EventSystem.current?.SetSelectedGameObject(null);
            if (overlay == null) Build();
            message.text = "Reconnect to continue.";
            overlay.SetActive(true);
        }

        private void Hide()
        {
            overlay.SetActive(false);
            pause.SetConnectionPaused(false);
        }

        private void EndRequest()
        {
            if (request == null) return;
            if (!request.isDone) request.Abort();
            request.Dispose();
            request = null;
            if (retry == null) return;
            retry.interactable = true;
            caption.text = "Try again";
        }

        private void Suspend()
        {
            EndRequest();
            failures = 0;
            nextPoll = nextCheck = 0f;
        }

        private void OnApplicationPause(bool paused) { if (paused) Suspend(); }
        private void OnApplicationFocus(bool focused) { if (!focused) Suspend(); }

        private void OnDisable()
        {
            Suspend();
            if (Visible && pause != null) Hide();
        }

        private void Build()
        {
            overlay = Rect("Offline", transform, 0, 0, 0).gameObject;
            var canvas = overlay.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 130;
            var scaler = overlay.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            overlay.AddComponent<GraphicRaycaster>();
            var dim = overlay.AddComponent<Image>();
            dim.color = new Color(.05f, .02f, .09f, .72f);

            var safe = Rect("Safe area", overlay.transform, 0, 0, 0);
            safe.gameObject.AddComponent<FoundationSafeArea>();
            var card = Rect("Connection", safe, 820, 560, 0);
            var background = card.gameObject.AddComponent<Image>();
            background.sprite = frame;
            background.type = Image.Type.Sliced;
            var icon = Rect("Warning", card, 128, 128, 158).gameObject.AddComponent<Image>();
            icon.sprite = warning;
            icon.preserveAspect = true;
            var title = Label(card, "Connection lost", 48, 57);
            title.color = new Color32(255, 209, 110, 255);
            message = Label(card, "", -38, 39);

            var face = Rect("Retry", card, 420, 126, -159).gameObject.AddComponent<Image>();
            face.sprite = action;
            face.type = Image.Type.Sliced;
            retry = face.gameObject.AddComponent<Button>();
            retry.targetGraphic = face;
            retry.navigation = new Navigation { mode = Navigation.Mode.None };
            retry.onClick.AddListener(() => nextCheck = Time.unscaledTime);
            face.gameObject.AddComponent<ButtonPressBounce>();
            caption = Label(face.transform, "Try again", 3, 43);
            caption.rectTransform.sizeDelta = new Vector2(390, 82);
        }

        private TMP_Text Label(Transform parent, string text, float y, int size)
        {
            var label = Rect("Label", parent, 730, 90, y).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 28;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Rect(string name, Transform parent, float width, float height, float y)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(0, y);
            return rect;
        }
    }
}
