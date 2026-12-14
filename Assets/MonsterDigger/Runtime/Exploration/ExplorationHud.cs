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

        private int displayedActive = -1, displayedPower = -1, displayedWounded = -1, displayedDefeated = -1;
        private float refreshArmyAfter;
        private bool preferencesChanged;
        private float footerHeight;
        private float bottomInset = -1f;
        private int lastCarried;
        private ButtonPressBounce bagPulse;
        private Vector3 bagScale;
        private Color bagColor;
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
            BindVolume(sound, GameAudioMix.Channel.SoundEffects);
            BindVolume(music, GameAudioMix.Channel.Music);
            footerHeight = footer.sizeDelta.y;
            bagPulse = shortcuts[0].GetComponent<ButtonPressBounce>();
            bagScale = bag.rectTransform.localScale;
            bagColor = bag.color;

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

        private void Start()
        {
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
            if (coinFeedback != null) RefreshGold();
            if (bagHighlight > 0f)
            {
                bagHighlight = Mathf.Max(0f, bagHighlight - Time.deltaTime);
                float amount = Mathf.SmoothStep(0f, 1f, bagHighlight / .55f);
                bag.rectTransform.localScale = bagScale * (1f + .27f * amount);
                bag.color = Color.Lerp(bagColor, new Color(1f, .84f, .45f), amount);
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

        private void OpenMap()
        {
            if (!worldMap.CanOpen || !pause.TryOpenMenu(this))
                return;
            joystick.CancelInput();
            mapView ??= WorldMapView.Create(transform, worldMap);
            if (mapView == null)
            {
                pause.CloseMenu(this);
                Debug.LogError("[Monster Digger] World map art is missing.", this);
                return;
            }
            mapView.Open(() => pause.CloseMenu(this));
        }

        private void Open(int page)
        {
            if (!pause.TryOpenMenu(this))
                return;
            joystick.CancelInput();
            for (int i = 0; i < pages.Length; i++)
                pages[i].SetActive(i == page);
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
            int active = 0, power = 0, wounded = 0, defeated = 0;
            foreach (var creature in exploration.Monsters)
            {
                if (creature.Defeated)
                    defeated++;
                else
                {
                    active++;
                    power += creature.power;
                    if (creature.damage > 0)
                        wounded++;
                }
            }

            if (nearbyDanger != null)
            {
                bool nearGate = exploration.GateOpened && !exploration.Suspended &&
                    (exploration.PlayerPosition - sector.GatePosition).sqrMagnitude <= 25f;
                nearbyDanger.enabled = nearGate && !modal.activeSelf;
                nearbyDanger.color = power >= 45 ? new Color(.57f, 1f, .52f) :
                    power >= 22 ? new Color(1f, .74f, .37f) : new Color(1f, .50f, .50f);
            }

            if (active == displayedActive && power == displayedPower && wounded == displayedWounded &&
                defeated == displayedDefeated)
                return;
            displayedActive = active;
            displayedPower = power;
            displayedWounded = wounded;
            displayedDefeated = defeated;
            armyNumber.SetText("{0}", active);
            armyPower.SetText("{0}", power);
            armyReady.SetText("{0}", active - wounded);
            armyHurt.SetText("{0}", wounded);
            armyRecovering.SetText("{0}", defeated);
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
            var findings = exploration.Inventory();
            bag.text = $"{exploration.CarriedCount}/{exploration.BagCapacity}";
            if (exploration.CarriedCount > lastCarried)
            {
                bagPulse?.PlayGuidance();
                if (exploration.BagFull)
                    bagHighlight = .55f;
            }
            lastCarried = exploration.CarriedCount;
            bones.text = findings.Bones.ToString();
            skulls.text = findings.Skulls.ToString();
            rareSkulls.text = findings.RareSkulls.ToString();
            questCarried.text = bag.text;
            questStored.text = findings.Stored.ToString();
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
            bag.color = bagColor;
            if (laboratoryDirection != null)
                laboratoryDirection.enabled = false;
            economy.Changed -= RefreshGold;
            exploration.InventoryChanged -= RefreshInventory;
        }
    }
}
