using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Brototo.Gameplay
{
    /// <summary>Uses the FantasyRPG RewardWeek panel with live claim and calendar states.</summary>
    [DefaultExecutionOrder(120)]
    public sealed class DailyRewardPanel : MonoBehaviour
    {
        private const float HintCycleSeconds = 2.4f;
        private const float HintContactSeconds = .68f;
        private const float CalendarSparkCycle = 2.6f;
        private static readonly Vector2[] CalendarSparkAnchors =
        {
            new Vector2(.81f, .76f), new Vector2(.16f, .59f), new Vector2(.73f, .26f),
            new Vector2(.27f, .84f), new Vector2(.11f, .24f), new Vector2(.91f, .48f)
        };
        [SerializeField] private EconomyState economy;
        [SerializeField] private BackgroundPause pause;
        [SerializeField] private Transform rewardOrigin;
        [SerializeField] private CoinRewardFeedback rewardCoins;
        [SerializeField] private GameObject rewardWeekPrefab;
        [SerializeField] private Sprite giftButtonFrame, giftIcon;
        [SerializeField] private Sprite hintHandSprite, giftGlowSprite, giftSparkSprite;
        [SerializeField] private Font claimFont;

        private readonly Tile[] days = new Tile[EconomyState.DailyRewardDays];
        private RectTransform safeArea, modalSafeArea, calendar;
        private RectTransform shortcutRect, giftGraphic;
        private Button shortcut, claim;
        private ButtonPressBounce shortcutBounce;
        private Image hintHand, giftGlow, giftSpark;
        private TMP_Text title;
        private Text claimCaption;
        private GameObject panel;
        private Sprite futureFrame, todayFrame, claimedFrame;
        private Rect lastSafeArea;
        private bool modalOpen;
        private long today;
        private int revision = -1;
        private float nextClockRead;
        private float hintElapsed;
        private float calendarSparkElapsed;

        private struct Tile
        {
            public Image frame;
            public Button button;
            public TMP_Text day;
            public GameObject check;
            public RectTransform focus;
            public Image[] sparks;
            public Image glow;
        }

        private void Awake()
        {
            if (economy == null || pause == null || rewardWeekPrefab == null || claimFont == null)
            {
                Debug.LogError("[Brototo] Daily Reward requires an economy, pause control, calendar and font.", this);
                enabled = false;
                return;
            }
            var root = new GameObject("Daily Rewards Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = .5f;

            safeArea = Rect("Safe Area", root.transform);
            Stretch(safeArea);
            shortcut = MakeShortcut();
            shortcut.gameObject.SetActive(false);
        }

        private Button MakeShortcut()
        {
            RectTransform button = Rect("Daily Gift", safeArea);
            shortcutRect = button;
            button.anchorMin = button.anchorMax = Vector2.one;
            button.pivot = Vector2.one * .5f;
            button.anchoredPosition = new Vector2(-105f, -228f);
            button.sizeDelta = new Vector2(104, 100);
            var hit = button.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            giftGlow = MakeImage("Gift Glow", button, giftGlowSprite);
            giftGlow.color = Color.clear;
            var frame = MakeImage("Gold Face", button, giftButtonFrame);
            Stretch(frame.rectTransform);
            frame.type = Image.Type.Sliced;
            frame.preserveAspect = false;
            frame.pixelsPerUnitMultiplier = 2;
            var control = button.gameObject.AddComponent<Button>();
            control.targetGraphic = frame;
            control.navigation = new Navigation { mode = Navigation.Mode.None };
            control.onClick.AddListener(OpenFromShortcut);
            shortcutBounce = button.gameObject.AddComponent<ButtonPressBounce>();

            giftGraphic = MakeImage("Gift", frame.transform, giftIcon).rectTransform;
            giftSpark = MakeImage("Gift Spark", frame.transform, giftSparkSprite);
            giftSpark.color = Color.clear;
            giftGraphic.sizeDelta = Vector2.one * 70f;
            giftGlow.rectTransform.sizeDelta = new Vector2(162f, 150f);
            giftSpark.rectTransform.sizeDelta = Vector2.one * 28f;
            giftSpark.rectTransform.anchoredPosition = new Vector2(32f, 31f);
            hintHand = MakeImage("Daily Gift Hint", button, hintHandSprite);
            hintHand.rectTransform.sizeDelta = Vector2.one * 102f;
            var border = hintHand.gameObject.AddComponent<UnityEngine.UI.Outline>();
            border.effectColor = new Color32(35, 20, 39, 255);
            border.effectDistance = new Vector2(3f, -3f);
            hintHand.gameObject.SetActive(false);
            return control;
        }

        private static Image MakeImage(string name, Transform parent, Sprite sprite)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.one * .5f;
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private bool Available => economy.DailyRewardsEnabled && pause.CanOpenMenu;

        private void Update()
        {
            if (Time.unscaledTime >= nextClockRead)
            {
                nextClockRead = Time.unscaledTime + 1f;
                long utcDay = EconomyState.TodayUtc;
                if (utcDay != today) { today = utcDay; revision = -1; }
            }
            Resize();
            bool available = !modalOpen && Available;
            if (shortcut.gameObject.activeSelf != available) shortcut.gameObject.SetActive(available);
            if (!available) hintElapsed = 0f;
            if (!modalOpen) return;
            Refresh();
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Close();
        }

        private void LateUpdate()
        {
            if (modalOpen && pause.IsApplicationActive) AnimateCalendar();
            if (!shortcut.gameObject.activeInHierarchy) return;
            AnimateGift(economy.CanClaimDailyReward(today));
        }

        private void AnimateGift(bool canClaim)
        {
            if (!canClaim)
            {
                hintElapsed = 0f;
                hintHand.gameObject.SetActive(false);
                giftGlow.color = giftSpark.color = Color.clear;
                return;
            }

            float previous = hintElapsed;
            hintElapsed = Mathf.Repeat(hintElapsed + Mathf.Min(Time.unscaledDeltaTime, .1f), HintCycleSeconds);
            if (previous < HintContactSeconds && hintElapsed >= HintContactSeconds && hintHand.sprite != null)
                shortcutBounce.PlayGuidance();

            float phase = hintElapsed / HintCycleSeconds;
            float glow = .5f - .5f * Mathf.Cos(phase * 2f * Mathf.PI);
            giftGlow.color = new Color(1f, .69f, .21f, .20f + .47f * glow);
            float sparkle = Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01((hintElapsed - HintContactSeconds) / .35f)));
            giftSpark.color = new Color(1f, .94f, .69f, sparkle);
            giftSpark.rectTransform.localScale = Vector3.one * (.65f + .55f * sparkle);

            bool pointing = hintElapsed < 1.18f && hintHand.sprite != null;
            hintHand.gameObject.SetActive(pointing);
            if (!pointing) return;
            float approach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, HintContactSeconds, hintElapsed));
            float withdraw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.76f, 1.16f, hintElapsed));
            float press = approach * (1f - withdraw);
            hintHand.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, .89f, press);
            hintHand.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(93f, -78f), new Vector2(28f, -29f), press);
            float fade = Mathf.InverseLerp(0f, .16f, hintElapsed) * (1f - Mathf.InverseLerp(.91f, 1.18f, hintElapsed));
            hintHand.color = new Color(1f, 1f, 1f, fade);
        }

        private void OpenFromShortcut()
        {
            if (!Available || modalOpen) return;
            if (panel == null) BuildCalendar();
            if (!pause.TryOpenMenu(this)) return;
            revision = -1;
            calendarSparkElapsed = 0f;
            modalOpen = true;
            shortcut.gameObject.SetActive(false);
            panel.SetActive(true);
            ResizeCalendar();
            Refresh();
        }

        private void Claim() => Claim(null);

        private void Claim(int? dayIndex)
        {
            if (!modalOpen || !pause.IsApplicationActive) return;
            long day = EconomyState.TodayUtc;
            if (dayIndex.HasValue && dayIndex.Value != economy.DailyRewardsClaimed(day)) return;
            if (!economy.TryClaimDailyReward(day, out int amount)) return;
            today = day;
            Close();
            if (rewardCoins != null && rewardOrigin != null)
                rewardCoins.PlayDailyReward(rewardOrigin.position, amount);
        }

        private void Close()
        {
            if (!modalOpen) return;
            modalOpen = false;
            panel.SetActive(false);
            if (pause != null) pause.CloseMenu(this);
        }

        private void OnDisable()
        {
            Close();
            if (shortcut != null) shortcut.gameObject.SetActive(false);
        }

        private void OnApplicationFocus(bool focused) { if (focused) nextClockRead = 0f; }
        private void OnApplicationPause(bool paused) { if (!paused) nextClockRead = 0f; }

        private void BuildCalendar()
        {
            panel = Instantiate(rewardWeekPrefab, safeArea.parent);
            var panelRect = (RectTransform)panel.transform;
            Stretch(panelRect);
            panel.transform.SetAsLastSibling();
            panel.transform.Find("Background").GetComponent<Image>().raycastTarget = true;
            modalSafeArea = Rect("Safe Area", panelRect);
            Stretch(modalSafeArea);
            modalSafeArea.anchorMin = safeArea.anchorMin;
            modalSafeArea.anchorMax = safeArea.anchorMax;

            calendar = (RectTransform)panel.transform.Find("Contents");
            var heading = panel.transform.Find("TopTitle");
            var close = heading.Find("Button_Close").GetComponent<Button>();
            close.onClick.AddListener(Close);
            title = heading.Find("Text_Title").GetComponent<TMP_Text>();
            claim = panel.transform.Find("Button_Claim").GetComponent<Button>();
            claim.onClick.AddListener(Claim);
            calendar.SetParent(modalSafeArea, false);
            heading.SetParent(modalSafeArea, false);
            claim.transform.SetParent(modalSafeArea, false);

            // RewardWeek authors the children in day order, with its gift tile last.
            Transform checkTemplate = calendar.GetChild(0).Find("Check");
            Transform focusTemplate = calendar.GetChild(2).Find("Focus");
            claimedFrame = calendar.GetChild(0).GetComponent<Image>().sprite;
            todayFrame = calendar.GetChild(2).GetComponent<Image>().sprite;
            futureFrame = calendar.GetChild(3).GetComponent<Image>().sprite;
            Sprite coins = calendar.GetChild(0).Find("ItemIcon").GetComponent<Image>().sprite;
            StyleClaimButton(coins);
            for (int i = 0; i < days.Length; i++)
            {
                Transform tile = calendar.GetChild(i);
                var frame = tile.GetComponent<Image>();
                frame.raycastTarget = true;
                var button = tile.GetComponent<Button>();
                if (button == null) button = tile.gameObject.AddComponent<Button>();
                button.targetGraphic = frame;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.transition = Selectable.Transition.None;
                int dayIndex = i;
                button.onClick.AddListener(() => Claim(dayIndex));
                Transform mark = tile.Find("Check");
                if (mark == null) mark = Instantiate(checkTemplate, tile, false);
                mark.SetAsLastSibling();
                Transform focus = tile.Find("Focus");
                if (focus == null) focus = Instantiate(focusTemplate, tile, false);
                focus.SetAsFirstSibling();
                focus.GetComponent<Image>().raycastTarget = false;
                bool isGift = i == days.Length - 1;
                var icon = tile.Find("ItemIcon").GetComponent<Image>();
                if (!isGift)
                {
                    foreach (var label in tile.GetComponentsInChildren<TMP_Text>(true))
                        if (label.name.StartsWith("Text_Value", System.StringComparison.Ordinal))
                        {
                            label.text = economy.DailyRewardCoins(i + 1).ToString();
                            break;
                        }
                    icon.sprite = coins;
                    icon.preserveAspect = true;
                }
                Image glow = null;
                if (isGift && giftGlowSprite != null)
                {
                    glow = MakeImage("Gift Radiance", tile, giftGlowSprite);
                    glow.transform.SetSiblingIndex(icon.transform.GetSiblingIndex());
                    glow.color = Color.clear;
                }
                days[i] = new Tile
                {
                    frame = frame, button = button, day = tile.Find("Text_Day").GetComponent<TMP_Text>(),
                    check = mark.gameObject, focus = (RectTransform)focus,
                    sparks = MakeCalendarSparks(icon.rectTransform, isGift), glow = glow
                };
            }
            LayoutPortraitTiles();
        }

        private Image[] MakeCalendarSparks(RectTransform icon, bool isGift)
        {
            if (giftSparkSprite == null) return System.Array.Empty<Image>();
            var sparks = new Image[isGift ? CalendarSparkAnchors.Length : 3];
            for (int i = 0; i < sparks.Length; i++)
            {
                var spark = MakeImage("Reward Spark", icon, giftSparkSprite);
                var rect = spark.rectTransform;
                rect.anchorMin = rect.anchorMax = CalendarSparkAnchors[i];
                rect.sizeDelta = Vector2.one * ((isGift ? 34f : 23f) - i % 3 * 4f);
                spark.color = Color.clear;
                sparks[i] = spark;
            }
            return sparks;
        }

        private void AnimateCalendar()
        {
            calendarSparkElapsed = Mathf.Repeat(calendarSparkElapsed + Time.unscaledDeltaTime, CalendarSparkCycle);
            float breath = .5f - .5f * Mathf.Cos(calendarSparkElapsed * 2f * Mathf.PI / CalendarSparkCycle);
            for (int day = 0; day < days.Length; day++)
            {
                var tile = days[day];
                if (tile.focus.gameObject.activeSelf) tile.focus.localScale = Vector3.one * (1f + .045f * breath);
                bool isGift = day == days.Length - 1;
                float intensity = tile.check.activeSelf ? .38f : isGift ? 1f : .78f;
                for (int i = 0; i < tile.sparks.Length; i++)
                {
                    float age = Mathf.Repeat(calendarSparkElapsed + day * .37f + i * (isGift ? .43f : .86f), CalendarSparkCycle);
                    float progress = Mathf.Clamp01(age / (isGift ? 1f : .72f));
                    float shine = Mathf.Max(0f, Mathf.Sin(progress * Mathf.PI));
                    var spark = tile.sparks[i];
                    spark.color = new Color(1f, .92f, .58f, intensity * shine);
                    spark.rectTransform.localScale = Vector3.one * (.55f + .65f * shine);
                    spark.rectTransform.anchoredPosition = Vector2.up * (progress * (isGift ? 13f : 8f));
                }
                if (tile.glow != null)
                    tile.glow.color = new Color(1f, .68f, .21f, (.14f + .19f * breath) * intensity);
            }
        }

        private void StyleClaimButton(Sprite coin)
        {
            var root = (RectTransform)claim.transform;
            root.sizeDelta = new Vector2(354f, 120f);
            var hit = claim.GetComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            root.Find("Text_Claim").gameObject.SetActive(false);

            var shadow = MakeImage("Button Base", root, giftButtonFrame);
            Stretch(shadow.rectTransform);
            shadow.rectTransform.anchoredPosition = Vector2.down * 8f;
            shadow.type = Image.Type.Sliced;
            shadow.color = new Color(.24f, .12f, .14f, .94f);
            var face = MakeImage("Gold Face", root, giftButtonFrame);
            Stretch(face.rectTransform);
            face.type = Image.Type.Sliced;
            claim.targetGraphic = face;
            claim.navigation = new Navigation { mode = Navigation.Mode.None };
            claim.gameObject.AddComponent<ButtonPressBounce>();

            var icon = MakeImage("Coin", face.transform, coin).rectTransform;
            icon.sizeDelta = Vector2.one * 64f;
            icon.anchoredPosition = new Vector2(-111f, 3f);
            var label = Rect("CLAIM", face.transform);
            Stretch(label);
            label.offsetMin = new Vector2(80f, 0f);
            label.offsetMax = new Vector2(-28f, 0f);
            claimCaption = label.gameObject.AddComponent<Text>();
            claimCaption.font = claimFont;
            claimCaption.color = Color.white;
            claimCaption.fontSize = 58;
            claimCaption.resizeTextForBestFit = true;
            claimCaption.resizeTextMinSize = 34;
            claimCaption.resizeTextMaxSize = 58;
            claimCaption.alignment = TextAnchor.MiddleCenter;
            claimCaption.raycastTarget = false;
            var outline = label.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(.19f, .09f, .14f, 1f);
            outline.effectDistance = new Vector2(3f, -3f);
        }

        private void LayoutPortraitTiles()
        {
            Vector2 daySize = days[0].frame.rectTransform.sizeDelta;
            const float columnGap = 28f, rowGap = 22f, giftHeight = 254f;
            float width = daySize.x * 2 + columnGap;
            float dayRowsHeight = daySize.y * 3 + rowGap * 2;
            calendar.sizeDelta = new Vector2(width, dayRowsHeight + rowGap + giftHeight);
            for (int i = 0; i < days.Length - 1; i++)
            {
                days[i].frame.rectTransform.anchoredPosition = new Vector2(
                    daySize.x * .5f + i % 2 * (daySize.x + columnGap),
                    -daySize.y * .5f - i / 2 * (daySize.y + rowGap));
            }

            var gift = days[days.Length - 1];
            gift.frame.rectTransform.sizeDelta = new Vector2(width, giftHeight);
            gift.frame.rectTransform.anchoredPosition = new Vector2(width * .5f, -dayRowsHeight - rowGap - giftHeight * .5f);
            gift.day.rectTransform.anchoredPosition = new Vector2(0, 89f);
            var illustration = (RectTransform)gift.frame.transform.Find("ItemIcon");
            illustration.sizeDelta = new Vector2(174f, 160f);
            illustration.anchoredPosition = new Vector2(0, -27f);
            if (gift.glow != null)
            {
                gift.glow.rectTransform.sizeDelta = new Vector2(235f, 200f);
                gift.glow.rectTransform.anchoredPosition = illustration.anchoredPosition;
            }
            ((RectTransform)gift.check.transform).anchoredPosition = new Vector2(67f, -63f);
            gift.focus.sizeDelta = new Vector2(width + 16f, giftHeight + 9f);
        }

        private void Refresh()
        {
            if (revision == economy.Revision) return;
            revision = economy.Revision;
            int collected = economy.DailyRewardsClaimed(today);
            bool canClaim = economy.CanClaimDailyReward(today);
            title.text = $"Daily Login Rewards  <color=#f6e19c>{collected}</color> / {days.Length}";
            for (int i = 0; i < days.Length; i++)
            {
                bool isClaimed = i < collected;
                bool isToday = i == collected && canClaim;
                var tile = days[i];
                tile.button.interactable = isToday;
                if (i < days.Length - 1)
                    tile.frame.sprite = isClaimed ? claimedFrame : isToday ? todayFrame : futureFrame;
                tile.day.text = isToday ? "TODAY" : $"DAY {i + 1}";
                tile.check.SetActive(isClaimed);
                tile.focus.localScale = Vector3.one;
                tile.focus.gameObject.SetActive(isToday);
            }
            claim.interactable = canClaim;
            claimCaption.text = economy.HasUnclaimedDailyReward(today) ? "CLAIM" : "TOMORROW";
        }

        private void Resize()
        {
            Rect safe = Screen.safeArea;
            if (safe == lastSafeArea || Screen.width <= 0 || Screen.height <= 0) return;
            lastSafeArea = safe;
            safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            if (modalSafeArea != null)
            {
                modalSafeArea.anchorMin = safeArea.anchorMin;
                modalSafeArea.anchorMax = safeArea.anchorMax;
            }
            ResizeCalendar();
        }

        private void ResizeCalendar()
        {
            if (calendar == null) return;
            Vector2 size = calendar.sizeDelta;
            Rect bounds = modalSafeArea.rect;
            float fit = Mathf.Max(.10f, Mathf.Min(1.22f, (bounds.width - 72f) / size.x,
                (bounds.height - 310f) / size.y));
            const float verticalOffset = -10f;
            calendar.localScale = Vector3.one * fit;
            calendar.anchoredPosition = new Vector2(0, verticalOffset);
            var claimRect = (RectTransform)claim.transform;
            float buttonScale = Mathf.Clamp(fit, .72f, 1f);
            float claimCenter = verticalOffset - size.y * fit * .5f - 25f - claimRect.sizeDelta.y * buttonScale * .5f;
            claimRect.anchoredPosition = new Vector2(0, claimCenter);
            claimRect.localScale = Vector3.one * buttonScale;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
