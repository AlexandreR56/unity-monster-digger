using Brototo.Gameplay;
using Brototo.Movement;
using MonsterDigger.Creatures;
using MonsterDigger.WorldMap;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterDigger.Exploration
{
    [DefaultExecutionOrder(120)]
    public sealed class ExplorationHud : MonoBehaviour
    {
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private EconomyState economy;
        [SerializeField] private BackgroundPause pause;
        [SerializeField] private FloatingJoystick joystick;
        [SerializeField] private GameObject modal;
        [SerializeField] private GameObject[] pages;
        [SerializeField] private Button[] shortcuts;
        [SerializeField] private Button[] closers;
        [SerializeField] private RectTransform footer;
        [SerializeField] private TMP_Text gold, bag, bones, skulls, rareSkulls, questCarried, questStored;
        [SerializeField] private CoinRewardFeedback coinFeedback;
        private int displayedGold = -1;
        [SerializeField] private Slider sound, music;
        [SerializeField] private Image laboratoryDirection;

        [SerializeField] private ArmySector sector;
        [SerializeField] private TMP_Text armyNumber, armyPower, armyReady, armyHurt, armyRecovering;

        [SerializeField] private Button payRecovery, rewardedRecovery;
        [SerializeField] private Image nearbyDanger;

        [SerializeField] private WorldMapProgress worldMap;
        [SerializeField] private Button mapButton;
        private WorldMapView mapView;
        private bool mapGateKnown, mapGateState;

        private int displayedActive = -1, displayedPower = -1;
        private float refreshArmyAfter;
        private bool preferencesChanged;
        private float footerHeight;
        private float bottomInset = -1f;
        private int lastCarried;
        private ButtonPressBounce bagPulse;
        private Vector3 bagScale;
        [SerializeField] private Sprite inventoryCell, trash;
        [SerializeField] private Sprite bagCell;
        private BagView bagView;
        private CompanionList companions;
        private readonly System.Collections.Generic.List<TMP_Text> countdowns = new();
        private float bagHighlight;
        private Vector2 footerCanvasSize;

        private void Awake()
        {
            for (int i = 0; i < shortcuts.Length; i++)
            {
                int page = i;
                if (worldMap != null && shortcuts[i] == mapButton)
                    shortcuts[i].onClick.AddListener(OpenMap);
                else
                    shortcuts[i].onClick.AddListener(() => Open(page));
            }
            if (payRecovery != null)
                payRecovery.onClick.AddListener(() => sector.Laboratory?.BuyRecovery());
            if (rewardedRecovery != null)
                rewardedRecovery.onClick.AddListener(() => sector.Laboratory?.ShowRecoveryAd());
            foreach (Button close in closers)
                close.onClick.AddListener(Close);
            for (int i = 0; i < pages.Length; i++)
            {
                if (shortcuts[i] == mapButton) continue;
                var panel = (RectTransform)pages[i].transform;
                float scale = panel.localScale.y;
                WorldMapUi.CloseBar(panel, rewardedRecovery.image.sprite, gold.font, Close,
                    -66f / scale, 0, 108f / scale);
                panel.anchoredPosition += Vector2.up * 60f;
            }
            WorldMapUi.CloseOnBackdrop(modal.transform.Find("ScreenDim").GetComponent<Image>(), Close);
            foreach (var counter in new[] { armyPower, armyReady, armyHurt, armyRecovering })
            {
                counter.transform.parent.Find(counter.name + " Icon").gameObject.SetActive(false);
                counter.gameObject.SetActive(counter == armyPower);
            }
            BindVolume(sound, GameAudioMix.Channel.SoundEffects);
            BindVolume(music, GameAudioMix.Channel.Music);
            footerHeight = footer.sizeDelta.y;
            bagPulse = shortcuts[0].GetComponent<ButtonPressBounce>();
            bagScale = bag.rectTransform.localScale;
            bones.transform.parent.parent.gameObject.SetActive(false);
            skulls.transform.parent.parent.gameObject.SetActive(false);
            rareSkulls.transform.parent.parent.gameObject.SetActive(false);

            // The laboratory disables this HUD. Keep the network check on the persistent gameplay root.
            if (Application.isMobilePlatform)
            {
                pause.gameObject.AddComponent<ConnectionPopup>().Configure(pause, joystick,
                    pages[0].GetComponent<Image>().sprite, nearbyDanger.sprite, rewardedRecovery.image.sprite, gold.font);
            }
        }

        private void OnEnable()
        {
            economy.Changed += RefreshGold;
            exploration.InventoryChanged += RefreshInventory;
        }

        internal RectTransform Wallet => (RectTransform)gold.transform.parent.parent;

        private void Start()
        {
            bag.fontSize = armyNumber.fontSize;
            // The navigation cards and wallet have different parent scales.
            float counterHeight = bag.fontSize * bag.transform.lossyScale.y;
            foreach (var amount in new[] { gold, Wallet.Find("Status_Gem/Text_Value").GetComponent<TMP_Text>() })
            {
                amount.enableAutoSizing = false;
                amount.fontSize = counterHeight / amount.transform.lossyScale.y;
                amount.textWrappingMode = TextWrappingModes.NoWrap;
            }
            bag.color = armyNumber.color;
            bag.enableVertexGradient = false;
            bag.outlineColor = armyNumber.outlineColor = new Color32(0, 0, 0, 255);
            bag.outlineWidth = armyNumber.outlineWidth = .42f;
            RefreshGold();
            RefreshInventory();
        }

        private void Update()
        {
            ExtendFooterUnderSafeArea();
            if (worldMap != null && (!mapGateKnown ||
                (worldMap.CanOpen && mapGateState != worldMap.GateOpened)))
            {
                if (mapGateKnown && worldMap.GateOpened)
                    mapButton.GetComponent<ButtonPressBounce>()?.PlayGuidance();
                mapGateKnown = true;
                mapGateState = worldMap.GateOpened;
            }
            if (Time.unscaledTime >= refreshArmyAfter)
            {
                RefreshArmy();
                refreshArmyAfter = Time.unscaledTime + .2f;
            }
            if (modal.activeSelf && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Close();
        }

        private void LateUpdate()
        {
            UpdateCountdowns();
            if (coinFeedback != null) RefreshGold();
            if (bagHighlight > 0f)
            {
                bagHighlight = Mathf.Max(0f, bagHighlight - Time.deltaTime);
                float amount = Mathf.SmoothStep(0f, 1f, bagHighlight / .55f);
                bag.rectTransform.localScale = bagScale * (1f + .27f * amount);
            }
            if (laboratoryDirection == null)
                return;

            bool guide = (exploration.GuideFirstDelivery || exploration.GateGuide.HasValue) && !modal.activeSelf;
            laboratoryDirection.enabled = guide;
            if (!guide)
                return;

            var arrow = laboratoryDirection.rectTransform;
            var safe = (RectTransform)arrow.parent;
            var view = exploration.View;
            Vector3 entrance = exploration.GateGuide ?? exploration.LaboratoryEntrance;
            Vector3 target = view.WorldToScreenPoint(entrance + Vector3.up * 1.05f);
            Vector3 player = exploration.PlayerPosition;
            Vector3 heading = Vector3.ProjectOnPlane(entrance - player, Vector3.up);
            Vector2 origin = view.WorldToScreenPoint(player + Vector3.up * 1.05f);
            Vector2 forward = (Vector2)view.WorldToScreenPoint(player + Vector3.up * 1.05f + heading.normalized) - origin;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, target, null, out Vector2 position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, origin, null, out Vector2 localPlayer);

            Rect area = safe.rect;
            float left = area.xMin + 158f, right = area.xMax - 158f;
            float bottom = area.yMin + 300f, top = area.yMax - 365f;
            if (target.z <= 0f)
                position = localPlayer + forward.normalized * area.size.magnitude;
            position.x = Mathf.Clamp(position.x, left, right);
            position.y = Mathf.Clamp(position.y, bottom, top);
            float pulse = .5f + .5f * Mathf.Sin(Time.time * 5.2f);
            arrow.anchoredPosition = position;
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg);
            arrow.localScale = Vector3.one * Mathf.Lerp(.91f, 1.05f, pulse);
            laboratoryDirection.color = new Color(1f, 1f, 1f, Mathf.Lerp(.78f, 1f, pulse));
        }

        private void ExtendFooterUnderSafeArea()
        {
            if (Screen.height <= 0)
                return;
            float inset = Screen.safeArea.yMin / Screen.height;
            var canvasSize = ((RectTransform)footer.parent).rect.size;
            if (inset == bottomInset && canvasSize == footerCanvasSize)
                return;
            bottomInset = inset;
            footerCanvasSize = canvasSize;
            footer.sizeDelta = new Vector2(0f, footerHeight + inset * canvasSize.y);
        }

        private void UpdateCountdowns()
        {
            int shown = 0;
            var drops = exploration.Discarded;
            if (drops.Count == 0 && countdowns.Count == 0) return;
            var parent = (RectTransform)modal.transform.parent;
            for (int i = 0; i < drops.Count; i++)
            {
                var drop = drops[i];
                if (drop.SecondsLeft > 30f || drop.VisibleReward is not Vector3 point) continue;
                Vector3 screen = exploration.View.WorldToScreenPoint(point + Vector3.up * .55f);
                if (screen.z <= 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parent, screen, null, out Vector2 position) || !parent.rect.Contains(position)) continue;

                if (shown == countdowns.Count)
                {
                    var badge = WorldMapUi.Picture(parent, "Time left", payRecovery.image.sprite, new Vector2(118, 63));
                    badge.type = Image.Type.Sliced;
                    badge.preserveAspect = false;
                    badge.rectTransform.SetSiblingIndex(modal.transform.GetSiblingIndex());
                    countdowns.Add(WorldMapUi.Label(badge.transform, gold.font, "Seconds", 36, new Vector2(108, 60), default));
                }
                var text = countdowns[shown];
                var rect = (RectTransform)text.transform.parent;
                if (!rect.gameObject.activeSelf) rect.gameObject.SetActive(true);
                // Separate simultaneous drops without moving the objects on the ground.
                for (int j = 0; j < shown; j++)
                {
                    var other = ((RectTransform)countdowns[j].transform.parent).anchoredPosition;
                    if (Mathf.Abs(other.x - position.x) < 120 && Mathf.Abs(other.y - position.y) < 65)
                    {
                        position.y = other.y + 66;
                        j = -1;
                    }
                }
                rect.anchoredPosition = position;
                int seconds = Mathf.CeilToInt(drop.SecondsLeft);
                text.SetText("{0} s", seconds);
                text.color = seconds <= 5 ? new Color(1f, .52f, .38f) : Color.white;
                shown++;
            }
            for (int i = shown; i < countdowns.Count; i++)
            {
                var badge = countdowns[i].transform.parent.gameObject;
                if (!badge.activeSelf) break;
                badge.SetActive(false);
            }
        }

        private void OpenMap()
        {
            if (!worldMap.CanOpen || !pause.CanOpenMenu)
                return;
            if (mapView == null)
                mapView = WorldMapView.Create(transform, worldMap);
            if (mapView == null || !pause.TryOpenMenu(this))
                return;
            joystick.CancelInput();
            try
            {
                mapView.Open(() => pause.CloseMenu(this));
            }
            catch
            {
                mapView.gameObject.SetActive(false);
                Destroy(mapView.gameObject);
                mapView = null;
                pause.CloseMenu(this);
                throw;
            }
        }

        private void Open(int page)
        {
            if (!pause.TryOpenMenu(this))
                return;
            joystick.CancelInput();
            for (int i = 0; i < pages.Length; i++)
                pages[i].SetActive(i == page);
            if (page == 0)
            {
                bagView ??= new BagView(exploration, (RectTransform)pages[0].transform, bagCell,
                    payRecovery.image.sprite, trash, gold.font);
                bagView.Open();
            }
            else if (page == 1)
            {
                companions ??= new CompanionList((RectTransform)pages[1].transform, exploration, gold.font,
                    inventoryCell, armyPower, payRecovery, rewardedRecovery);
                RefreshArmy();
                companions.Refresh(true);
            }
            modal.SetActive(true);
        }

        private void Close()
        {
            if (!modal.activeSelf)
                return;
            modal.SetActive(false);
            SaveAudio();
            pause.CloseMenu(this);
        }

        private void RefreshArmy()
        {
            if (sector == null)
                return;
            bool canPay = sector.Laboratory?.CanBuyRecovery == true;
            bool canWatch = sector.Laboratory?.CanShowRecoveryAd == true;
            if (payRecovery != null)
                payRecovery.gameObject.SetActive(canPay);
            if (rewardedRecovery != null)
                rewardedRecovery.gameObject.SetActive(canWatch);
            int active = 0, power = 0;
            foreach (var creature in exploration.Monsters)
            {
                if (creature.Defeated) continue;
                active++;
                power += creature.power;
            }

            if (nearbyDanger != null)
            {
                bool nearGate = exploration.GateOpened && !exploration.Suspended &&
                    (exploration.PlayerPosition - sector.GatePosition).sqrMagnitude <= 25f;
                nearbyDanger.enabled = nearGate && !modal.activeSelf;
                nearbyDanger.color = power >= 45 ? new Color(.57f, 1f, .52f) :
                    power >= 22 ? new Color(1f, .74f, .37f) : new Color(1f, .50f, .50f);
            }

            if (active == displayedActive && power == displayedPower)
                return;
            if (modal.activeSelf && pages[1].activeSelf)
                companions?.Refresh(false);
            displayedActive = active;
            displayedPower = power;
            armyNumber.SetText("{0}", active);
            armyPower.SetText("Total Force {0}", power);
        }

        private void RefreshGold()
        {
            int amount = coinFeedback != null ? coinFeedback.DisplayBalance(economy.Coins) : economy.Coins;
            if (displayedGold == amount) return;
            displayedGold = amount;
            gold.text = amount.ToString("N0");
        }

        private void RefreshInventory()
        {
            bag.text = $"{exploration.CarriedCount}/{exploration.BagCapacity}";
            if (exploration.CarriedCount > lastCarried)
            {
                bagPulse?.PlayGuidance();
                if (exploration.BagFull)
                    bagHighlight = .55f;
            }
            lastCarried = exploration.CarriedCount;
            questCarried.text = bag.text;
            questStored.text = exploration.StoredCount.ToString();
        }

        private void BindVolume(Slider slider, GameAudioMix.Channel channel)
        {
            slider.SetValueWithoutNotify(GameAudioMix.Level(channel));
            slider.onValueChanged.AddListener(value =>
            {
                GameAudioMix.SetLevel(channel, Mathf.RoundToInt(value));
                preferencesChanged = true;
            });
        }

        private void SaveAudio()
        {
            if (!preferencesChanged)
                return;
            PlayerPrefs.Save();
            preferencesChanged = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveAudio();
        }

        private void OnDisable()
        {
            mapView?.HideImmediately();
            Close();
            bagHighlight = 0f;
            bag.rectTransform.localScale = bagScale;
            if (laboratoryDirection != null)
                laboratoryDirection.enabled = false;
            economy.Changed -= RefreshGold;
            exploration.InventoryChanged -= RefreshInventory;
        }
    }
}
