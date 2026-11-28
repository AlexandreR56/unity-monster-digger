using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Brototo.Gameplay
{
    /// <summary>Portrait audio controls assembled from the FantasyRPG settings screen.</summary>
    public sealed class AudioSettingsPanel : MonoBehaviour
    {
        private static readonly Vector2 WindowSize = new Vector2(820f, 630f);

        [SerializeField] private BackgroundPause pause;
        [SerializeField] private GameObject settingsTemplate;
        [SerializeField] private Sprite gearIcon;
        [SerializeField] private AudioClip previewClip;

        private RectTransform safeArea, window;
        private GameObject modal;
        private Button shortcut;
        private AudioSource preview;
        private Rect lastSafeArea;
        private float nextPreview;
        private bool open, preferencesChanged;

        private bool CanOpen => pause != null && pause.CanOpenMenu;

        private void Awake()
        {
            var settings = settingsTemplate != null ? settingsTemplate.transform.Find("Settings") : null;
            if (pause == null || settings == null || gearIcon == null)
            {
                Debug.LogError("[Brototo] Assign the FantasyRPG settings panel and gear icon.", this);
                enabled = false;
                return;
            }
            var root = new GameObject("Audio Settings", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.layer = gameObject.layer;
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = .5f;

            safeArea = MakeRect("Safe Area", root.transform);
            Stretch(safeArea);
            BuildShortcut();
            BuildWindow(settings);
            preview = root.AddComponent<AudioSource>();
            preview.playOnAwake = false;
            preview.volume = .25f;
            preview.outputAudioMixerGroup = GameAudioMix.SoundEffectsOutput;
        }

        private void Start() => GameAudioMix.ApplySavedLevels();

        private void Update()
        {
            Resize();
            bool shortcutVisible = !open && CanOpen;
            if (shortcut.gameObject.activeSelf != shortcutVisible) shortcut.gameObject.SetActive(shortcutVisible);
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (open && keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        private void BuildShortcut()
        {
            var hit = MakeRect("Settings Shortcut", safeArea);
            hit.anchorMin = hit.anchorMax = Vector2.one;
            hit.pivot = Vector2.one * .5f;
            // Match the wallet coin's row and keep equal top and right margins.
            hit.anchoredPosition = Vector2.one * -105f;
            hit.sizeDelta = Vector2.one * 102f;
            hit.gameObject.AddComponent<Image>().color = Color.clear;
            var gear = MakeRect("Gear", hit).gameObject.AddComponent<Image>();
            Pin(gear.rectTransform, Vector2.zero, Vector2.one * 72f);
            gear.sprite = gearIcon;
            gear.preserveAspect = true;
            gear.raycastTarget = false;
            var outline = gear.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(.19f, .12f, .22f, .9f);
            outline.effectDistance = new Vector2(3f, -3f);
            shortcut = hit.gameObject.AddComponent<Button>();
            shortcut.targetGraphic = gear;
            shortcut.navigation = new Navigation { mode = Navigation.Mode.None };
            shortcut.onClick.AddListener(Open);
            hit.gameObject.AddComponent<ButtonPressBounce>();
        }

        private void BuildWindow(Transform settings)
        {
            var background = Instantiate(settings.Find("Background").GetComponent<Image>(), safeArea.parent, false);
            Stretch(background.rectTransform);
            modal = background.gameObject;
            modal.name = "Audio Settings Window";
            background.raycastTarget = true;

            var modalSafeArea = MakeRect("Safe Content", background.transform);
            Stretch(modalSafeArea);
            window = MakeRect("Audio Controls", modalSafeArea);
            Pin(window, Vector2.zero, WindowSize);
            var list = settings.Find("List");
            BuildVolumeRow((RectTransform)list.GetChild(1), GameAudioMix.Channel.SoundEffects, 185f);
            BuildVolumeRow((RectTransform)list.GetChild(2), GameAudioMix.Channel.Music, -25f);

            var close = Instantiate(settings.Find("Button_Connected").GetComponent<Button>(), window, false);
            close.name = "Close Settings";
            close.transform.Find("Icon").gameObject.SetActive(false);
            close.transform.Find("Text_Connected").GetComponent<TMP_Text>().text = "CLOSE";
            Pin((RectTransform)close.transform, new Vector2(0f, -241f), new Vector2(396f, 112f));
            close.interactable = true;
            close.navigation = new Navigation { mode = Navigation.Mode.None };
            close.onClick.AddListener(Close);
            close.gameObject.AddComponent<ButtonPressBounce>();
            modal.SetActive(false);
        }

        private void BuildVolumeRow(RectTransform template, GameAudioMix.Channel channel, float y)
        {
            var row = Instantiate(template, window, false);
            row.name = channel == GameAudioMix.Channel.Music ? "Music" : "Sound FX";
            Pin(row, new Vector2(0f, y), new Vector2(760f, 184f));
            var iconOn = (RectTransform)row.Find("IconOn");
            var iconOff = (RectTransform)row.Find("IconOff");
            Pin(iconOn, new Vector2(-334f, 48f), Vector2.one * 60f);
            Pin(iconOff, iconOn.anchoredPosition, iconOn.sizeDelta);
            var label = row.Find("Text (TMP)").GetComponent<TMP_Text>();
            Pin(label.rectTransform, new Vector2(-96f, 48f), new Vector2(380f, 65f));
            label.fontSize = 44f;
            label.alignment = TextAlignmentOptions.Left;
            label.text = row.name;
            Pin((RectTransform)row.Find("ListLine"), new Vector2(0f, -87f), new Vector2(760f, 6f));

            var slider = row.Find("Slider").GetComponent<Slider>();
            Pin((RectTransform)slider.transform, new Vector2(0f, -37f), new Vector2(576f, 36f));
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.minValue = 0f;
            slider.maxValue = GameAudioMix.Maximum;
            slider.wholeNumbers = true;
            var touch = MakeRect("Touch Area", slider.transform).gameObject.AddComponent<Image>();
            Pin(touch.rectTransform, Vector2.zero, new Vector2(576f, 92f));
            touch.color = Color.clear;
            var centerMark = MakeRect("Midpoint", row).gameObject.AddComponent<Image>();
            Pin(centerMark.rectTransform, new Vector2(0f, -69f), new Vector2(4f, 15f));
            centerMark.color = new Color(.82f, .72f, .60f, .85f);
            centerMark.raycastTarget = false;

            var values = slider.GetComponentsInChildren<TMP_Text>(true);
            var current = values[0].rectTransform.anchoredPosition.x < values[1].rectTransform.anchoredPosition.x ? values[0] : values[1];
            var maximum = current == values[0] ? values[1] : values[0];
            Pin(current.rectTransform, new Vector2(-342f, 0f), new Vector2(76f, 62f));
            Pin(maximum.rectTransform, new Vector2(342f, 0f), current.rectTransform.sizeDelta);
            current.alignment = maximum.alignment = TextAlignmentOptions.Center;
            maximum.text = GameAudioMix.Maximum.ToString();

            void ShowLevel(int level)
            {
                current.SetText("{0}", level);
                iconOn.gameObject.SetActive(level != 0);
                iconOff.gameObject.SetActive(level == 0);
            }

            int initial = GameAudioMix.Level(channel);
            slider.SetValueWithoutNotify(initial);
            ShowLevel(initial);
            slider.onValueChanged.AddListener(value =>
            {
                int level = Mathf.RoundToInt(value);
                ShowLevel(level);
                GameAudioMix.SetLevel(channel, level);
                preferencesChanged = true;
                if (channel == GameAudioMix.Channel.SoundEffects && level > 0 && previewClip != null && Time.unscaledTime >= nextPreview)
                {
                    nextPreview = Time.unscaledTime + .12f;
                    preview.PlayOneShot(previewClip);
                }
            });
        }

        private void Resize()
        {
            Rect safe = Screen.safeArea;
            if (safe == lastSafeArea || Screen.width <= 0 || Screen.height <= 0) return;
            lastSafeArea = safe;
            Vector2 min = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            Vector2 max = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            safeArea.anchorMin = min;
            safeArea.anchorMax = max;
            var modalSafeArea = (RectTransform)window.parent;
            modalSafeArea.anchorMin = min;
            modalSafeArea.anchorMax = max;
            var bounds = safeArea.rect.size - new Vector2(56f, 60f);
            float fit = Mathf.Clamp(Mathf.Min(bounds.x / WindowSize.x, bounds.y / WindowSize.y), .1f, 1.15f);
            window.localScale = Vector3.one * fit;
        }

        private void Open()
        {
            if (open || !CanOpen || !pause.TryOpenMenu(this)) return;
            open = true;
            shortcut.gameObject.SetActive(false);
            modal.SetActive(true);
        }

        private void Close()
        {
            if (!open) return;
            open = false;
            modal.SetActive(false);
            SavePreferences();
            if (pause != null) pause.CloseMenu(this);
        }

        private void SavePreferences()
        {
            if (!preferencesChanged) return;
            PlayerPrefs.Save();
            preferencesChanged = false;
        }

        private void OnApplicationPause(bool paused) { if (paused) SavePreferences(); }
        private void OnApplicationQuit() => SavePreferences();
        private void OnDisable()
        {
            Close();
            if (shortcut != null) shortcut.gameObject.SetActive(false);
        }

        private static RectTransform MakeRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Pin(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
