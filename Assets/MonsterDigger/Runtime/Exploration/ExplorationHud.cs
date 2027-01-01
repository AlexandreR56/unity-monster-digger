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
        [SerializeField] private TMP_Text gold, bag, bones, skulls, rareSkulls;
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
        private CanvasGroup menuGroup;
        private MenuZoom menuZoom;
        private ExpeditionJournal journal;
        private float menuProgress;
        private bool closingMenu;
        private bool mapGateKnown, mapGateState;

        private int displayedActive = -1, displayedPower = -1, displayedLimit = -1;
        private float refreshArmyAfter;
        private bool preferencesChanged;
        private const string FirstPersonKey = "MonsterDigger.Camera.FirstPerson";
        private const string DistanceKey = "MonsterDigger.Camera.Distance";
        private PlayerCameraFollow cameraFollow;
        private float footerHeight;
        private float bottomInset = -1f;
        private int lastCarried;
        private ButtonPressBounce bagPulse;
        private Vector3 bagScale;
        [SerializeField] private Sprite inventoryCell, trash;
        [SerializeField] private Sprite bagCell, craftSprite;
        [SerializeField] private Sprite hand, video, skull;
        private Image mapHand;
        private BagView bagView;
        private CompanionList companions;
        private readonly System.Collections.Generic.List<(Button button, TMP_Text text)> pickupLabels = new();
        private float bagHighlight;
        private Vector2 footerCanvasSize;

        private FieldMap compass;
        private RectTransform bossTitle, bossBar, bossLife;

        private void UpdateBossBar(Transform parent, float fraction)
        {
            if (fraction < 0f)
            {
                if (bossBar != null && bossBar.gameObject.activeSelf) bossBar.gameObject.SetActive(false);
                return;
            }
            if (bossBar == null)
            {
                bossBar = WorldMapUi.Box(parent, "Boss health", new Vector2(816, 78));
                bossBar.anchorMin = bossBar.anchorMax = new Vector2(.5f, 1f);
                bossBar.anchoredPosition = new Vector2(16, -90);
                var frame = WorldMapUi.Picture(bossBar, "Brass", inventoryCell, bossBar.sizeDelta);
                frame.type = Image.Type.Sliced;
                frame.preserveAspect = false;
                frame.color = WorldMapUi.Gold;
                var inset = WorldMapUi.Picture(bossBar, "Inset", null, new Vector2(786, 50));
                inset.color = new Color(.13f,.04f,.14f);
                var life = WorldMapUi.Picture(inset.transform, "Life", null, default);
                life.color = new Color(.94f,.09f,.26f);
                bossLife = life.rectTransform;
                WorldMapUi.Stretch(bossLife);
                var shine = WorldMapUi.Picture(bossLife, "Reflection", null, default);
                WorldMapUi.Stretch(shine.rectTransform);
                shine.rectTransform.anchorMin = new Vector2(0, .74f);
                shine.color = new Color(1,1,1,.34f);
                for (int i = 1; i < 4; i++)
                    WorldMapUi.Picture(inset.transform, "Quarter", null, new Vector2(5, 50),
                        new Vector2((i - 2) * 196.5f, 0)).color = inset.color;
                WorldMapUi.Picture(bossBar, "Crown", sector.bossIcon, Vector2.one * 115, new Vector2(-408, 0));
            }
            if (!bossBar.gameObject.activeSelf) bossBar.gameObject.SetActive(true);
            bossLife.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        }

        private TextMeshProUGUI titleText, mapHint;
        private float guidanceAt;
        private string currentBoss;

        private SpriteRenderer groundArrow;

        private void OnDestroy()
        {
            compass?.Dispose();
            if (groundArrow != null) Destroy(groundArrow.gameObject);
        }

        private void ShowRoute()
        {
            if (worldMap == null || sector.Laboratory == null) return;
            var parent = (RectTransform)shortcuts[4].transform.parent.parent;
            string name = sector.Laboratory.BossName;
            bool menuVisible = modal.activeSelf || mapView?.IsShowing == true;
            bool free = !menuVisible && pause.CanOpenMenu;
            float health = sector.Laboratory.BossHealth;
            UpdateBossBar(parent, menuVisible ? -1f : health);
            bool standard = name == null && health < 0f;
            compass?.Tick(free && standard);
            if (Wallet.gameObject.activeSelf != standard) Wallet.gameObject.SetActive(standard);
            if (currentBoss != name)
            {
                currentBoss = name;
                if (name != null)
                {
                    if (bossTitle == null)
                    {
                        bossTitle = WorldMapUi.Box(parent,"Boss entrance",new Vector2(844,212));
                        bossTitle.anchorMin = bossTitle.anchorMax = new Vector2(.5f,1);
                        bossTitle.anchoredPosition = new Vector2(0,-137);
                        var plaque = WorldMapUi.Picture(bossTitle,"Gilt frame",inventoryCell,bossTitle.sizeDelta);
                        plaque.type = Image.Type.Sliced;
                        plaque.preserveAspect = false;
                        plaque.color = new Color(.56f,.29f,.42f,.95f);
                        titleText = WorldMapUi.Label(bossTitle,gold.font,"BOSS",51,new Vector2(796,216),default);
                        titleText.outlineWidth = .31f;
                    }
                    titleText.text = $"<color=#FFCC63>BOSS  ·  {worldMap.Current.title.ToUpperInvariant()}</color>\n<size=118%>{name}</size>";
                }
                if (bossTitle != null) bossTitle.gameObject.SetActive(name != null);
            }
            if (name != null)
            {
                float t = sector.Laboratory.IntroTime;
                bossTitle.localScale = Vector3.one*(Mathf.SmoothStep(0,1,Mathf.Min(t,3.15f-t)/.32f)
                    + .12f*Mathf.Sin(13*t)*Mathf.Exp(-2*t));
            }
            bool guide = free && worldMap.Rescue && worldMap.CanOpen;
            if (guide && mapHint == null)
            {
                mapHint = WorldMapUi.Label(mapButton.transform,gold.font,"Return home",34,new Vector2(280,68),new Vector2(0,105));
                mapHint.text = "MAP";
                mapHint.color = WorldMapUi.Gold;
                mapHint.outlineWidth = .42f;
            }
            if (mapHint != null) mapHint.gameObject.SetActive(guide);
            if (guide) WorldMapUi.Point(ref mapHand, mapButton.transform, hand);
            else if (mapHand != null) mapHand.gameObject.SetActive(false);
            if (guide && Time.unscaledTime >= guidanceAt)
            {
                mapButton.GetComponent<ButtonPressBounce>()?.PlayGuidance();
                guidanceAt = Time.unscaledTime + 1.15f;
            }
        }

        private void Awake()
        {
            if (laboratoryDirection != null) laboratoryDirection.enabled = false;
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
                if (i == 0 || shortcuts[i] == mapButton) continue;
                var panel = (RectTransform)pages[i].transform;
                float scale = panel.localScale.y;
                WorldMapUi.CloseBar(panel, rewardedRecovery.image.sprite, gold.font, Close,
                    -66f / scale, 0, 108f / scale);
                panel.anchoredPosition += Vector2.up * 60f;
            }
            if (!modal.TryGetComponent(out menuGroup))
                menuGroup = modal.AddComponent<CanvasGroup>();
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
                pause.gameObject.AddComponent<ConnectionPopup>().Configure(exploration, pause, joystick,
                    pages[0].GetComponent<Image>().sprite, nearbyDanger.sprite, rewardedRecovery.image.sprite, gold.font);
            }
        }

        private void OnEnable()
        {
            economy.Changed += RefreshGold;
            exploration.InventoryChanged += RefreshInventory;
        }

        internal Sprite CommandIcon => shortcuts[1].transform.Find("ItemIcon").GetComponent<Image>().sprite;
        internal FieldMap Compass => compass;
        internal Sprite AdIcon => video;
        internal Sprite BagFrame => bagCell;
        internal Sprite CloseSprite => rewardedRecovery.image.sprite;
        internal RectTransform Wallet => (RectTransform)gold.transform.parent.parent;

        private void Start()
        {
            journal = new ExpeditionJournal(exploration, economy, gold.font, payRecovery.image.sprite,
                inventoryCell, pages[0].GetComponent<Image>().sprite, rewardedRecovery.image.sprite,
                shortcuts[3].transform.parent.parent, modal.transform, () => Open(pages.Length), Close, coinFeedback,
                gold.transform.parent.Find("Icon_Coin").GetComponent<Image>().sprite);
            cameraFollow = sector.Laboratory.ExplorationFollow;
            BuildCameraSettings((RectTransform)pages[4].transform);
            var settings = (RectTransform)shortcuts[4].transform;
            var skills = (RectTransform)shortcuts[3].transform;
            if (worldMap != null)
                compass = new FieldMap((RectTransform)settings.parent,worldMap,exploration,sector.GetComponent<CemeteryTapMovement>(),bag.font);
            settings.SetParent(skills.parent,false);
            settings.anchorMin = skills.anchorMin;
            settings.anchorMax = skills.anchorMax;
            settings.pivot = skills.pivot;
            settings.sizeDelta = skills.sizeDelta;
            settings.localScale = skills.localScale;
            settings.anchoredPosition = skills.anchoredPosition;
            skills.gameObject.SetActive(false);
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
            cameraFollow.FocusPoint = exploration.DigSurface;
            ShowRoute();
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
                journal.Tick(!modal.activeSelf && mapView?.IsShowing != true && pause.CanOpenMenu &&
                    !exploration.Suspended && worldMap != null && worldMap.CanOpen);
                RefreshArmy();
                if (bagView != null && modal.activeSelf && pages[0].activeSelf)
                    bagView.RefreshSlotOffer();
                refreshArmyAfter = Time.unscaledTime + .2f;
            }
            if (modal.activeSelf)
            {
                if (journal.Panel.gameObject.activeSelf) journal.Animate();
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
                if (closingMenu || menuProgress < 1f)
                {
                    float speed = closingMenu ? -5.5f : 4.4f;
                    SetMenuProgress(Mathf.Clamp01(menuProgress + Time.unscaledDeltaTime * speed));
                    if (closingMenu && menuProgress <= 0f) HideMenu();
                }
            }
        }

        [SerializeField] private Texture2D anatomyMask;
        private RectTransform discovery;
        private TMP_Text quality;
        private readonly RawImage[] diagram = new RawImage[6];
        private ExcavationSite shown;
        private float revealAge;

        private void ShowDiscovery()
        {
            var site = exploration.PresentedPart;
            if (site == null || site.Anatomy == null || modal.activeSelf || anatomyMask == null)
            {
                if (shown != null)
                {
                    discovery.gameObject.SetActive(false);
                    quality.gameObject.SetActive(false);
                }
                shown = null;
                return;
            }
            if (discovery == null)
            {
                discovery = WorldMapUi.Box(laboratoryDirection.transform.parent, "Part location", new Vector2(230, 300));
                discovery.anchorMin = discovery.anchorMax = new Vector2(1f, ExcavationSite.RewardViewportHeight);
                discovery.anchoredPosition = new Vector2(-151f, -12f);
                var card = WorldMapUi.Picture(discovery, "Inset", inventoryCell, new Vector2(215, 255));
                card.type = Image.Type.Sliced;
                card.preserveAspect = false;
                card.color = new Color(.29f,.22f,.37f,.94f);
                const float raritySize = 165f;
                quality = WorldMapUi.Label(discovery.parent, gold.font, "Quality", raritySize, new Vector2(0, 236), Vector2.zero);
                const float labelHeight = ExcavationSite.RewardViewportHeight - .121f;
                quality.rectTransform.anchorMin = new Vector2(.03f, labelHeight);
                quality.rectTransform.anchorMax = new Vector2(.97f, labelHeight);
                quality.fontMaterial.EnableKeyword("OUTLINE_ON");
                quality.outlineColor = Color.black;
                // TMP scales the outline with the glyphs. Halve its ratio to keep the same stroke.
                quality.outlineWidth = .08f;
                quality.enableAutoSizing = true;
                quality.fontSizeMin = 107.5f;
                quality.fontSizeMax = raritySize;
                for (int i = 0; i < diagram.Length; i++)
                {
                    Vector2 center = i switch
                    {
                        0 => new Vector2(0, 94), 1 => new Vector2(0, 32),
                        2 => new Vector2(-59, 29), 3 => new Vector2(59, 29),
                        4 => new Vector2(-23, -38), _ => new Vector2(23, -38)
                    };
                    center.y -= 24;
                    var part = WorldMapUi.Box(discovery, ((AnatomicalSlot)i).ToString(),
                        new Vector2(i == 1 ? 76 : 54, i == 0 ? 59 : 79), center).gameObject.AddComponent<RawImage>();
                    part.raycastTarget = false;
                    part.texture = anatomyMask;
                    part.uvRect = new Rect(i % 4 * .25f, i / 4 * .5f, .25f, .5f);
                    diagram[i] = part;
                }
            }
            if (shown != site)
            {
                shown = site;
                discovery.gameObject.SetActive(true);
                revealAge = 0f;
                quality.gameObject.SetActive(true);
                quality.text = site.Anatomy.Rarity.ToString().ToUpperInvariant();
                quality.color = site.FindColor;
                foreach (var part in diagram)
                {
                    part.color = new Color(.61f, .61f, .69f, .46f);
                    part.transform.localScale = Vector3.one;
                }
            }
            revealAge += Time.deltaTime;
            float pop = Mathf.Clamp01(revealAge / .29f);
            float reveal = Mathf.SmoothStep(.6f, 1f, pop) + .21f * Mathf.Sin(Mathf.PI * pop);
            discovery.localScale = Vector3.one * (1.15f * reveal);
            quality.rectTransform.localScale = Vector3.one * reveal;
            var selected = diagram[(int)site.Anatomy.Slot];
            selected.color = site.FindColor;
            selected.transform.localScale = Vector3.one * (1.055f + .055f * Mathf.Sin(revealAge * 9f));
        }

        private void LateUpdate()
        {
            ShowDiscovery();
            UpdatePickupLabels();
            if (coinFeedback != null) RefreshGold();
            if (exploration.BagFull && bagHighlight <= 0f)
                bagHighlight = .9f;
            if (bagHighlight > 0f)
            {
                bagHighlight = Mathf.Max(0f, bagHighlight - Time.deltaTime);
                float amount = Mathf.Sin(Mathf.PI * Mathf.Clamp01(bagHighlight / .48f));
                bag.rectTransform.localScale = bagScale * (1f + .42f * amount);
            }
            UpdateGroundGuide();
        }

        private RectTransform objective;
        private TextMeshProUGUI objectiveLabel;
        private Image objectiveIcon;
        private float nextObjective, previewSeconds;
        private Vector3? objectiveTarget;
        private bool previewing;

        private string NextObjective(out Vector3? target, out Sprite icon)
        {
            icon = null;
            target = null;
            var lab = sector.Laboratory;
            bool home = sector.IsSafe(exploration.PlayerPosition);
            bool empty = exploration.Monsters.Count == 0;
            if (worldMap.Rescue && !home) return null; // Existing map hand leads the rescue.
            if (empty && !home && exploration.GateOpened) return "Return to Luma to rebuild";
            if (exploration.BagFull)
            {
                if (home) target = exploration.LaboratoryEntrance;
                return home ? "Bag full • Visit the lab" : "Bag full • Return to Luma";
            }
            if (empty && home)
            {
                if (exploration.ReadyForFirstBuild)
                {
                    target = exploration.LaboratoryEntrance;
                    return "Build a creature at the lab";
                }
                target = exploration.FirstDigTarget;
                if (!target.HasValue && exploration.DistinctPartCount == 0) return null;
                if (!exploration.HasTorso && exploration.DistinctPartCount >= 3) return "Keep digging for a torso";
                return exploration.DistinctPartCount == 0 ? "Stand still on a dig site" :
                    $"Collect different parts   {exploration.DistinctPartCount} / 4";
            }
            var part = exploration.PromisedPart;
            var site = exploration.ExpeditionSite;
            if (part != null && (site == null || site.State <= ExcavationSite.Stage.Unearthed))
            {
                string limb = part.Slot switch
                {
                    AnatomicalSlot.Head => "head", AnatomicalSlot.Torso => "torso",
                    AnatomicalSlot.LeftArm => "left arm", AnatomicalSlot.RightArm => "right arm",
                    AnatomicalSlot.LeftLeg => "left leg", _ => "right leg"
                };
                if (site != null || exploration.ExpeditionDue)
                {
                    icon = part.Icon;
                    if (!home) return $"Rare {limb} ready in Luma";
                    if (site == null) return null;
                    target = site.Surface;
                    return site.State == ExcavationSite.Stage.Unearthed ?
                        $"Pick up your rare {limb}" : $"Dig up your rare {limb}";
                }
                if (!exploration.KnowsMapPoint("tutorial/rare-preview"))
                {
                    icon = part.Icon;
                    previewing = true;
                    if (previewSeconds == 0) exploration.Analytics?.Track("expedition_preview", ("slot", part.Slot));
                    return $"Tomorrow in Luma • Rare {limb}";
                }
            }
            if (empty || !exploration.GateOpened || lab.Opponents == null) return null;
            if (!exploration.FirstBattleWon && !lab.PlayerInSwamp)
            {
                foreach (var foe in lab.Opponents)
                    if (!foe.Defeated && foe.Setup.id == "first-skeleton")
                    {
                        target = home ? sector.GatePosition : foe.Position;
                        return home ? "Head to Ossia" : "Defeat the first skeleton";
                    }
            }
            foreach (var boss in lab.Opponents)
            {
                if (boss.Defeated || boss.Recommendation == null || boss.World != lab.CurrentWorld ||
                    (boss.Recommendation.Root.position - exploration.PlayerPosition).sqrMagnitude > 25f) continue;
                int goal = boss.Recommendation.Target;
                if (displayedPower >= 0 && displayedPower < goal)
                    return $"Power {displayedPower} / {goal} • Dig for stronger parts";
            }
            return null;
        }

        private void UpdateObjective(bool visible)
        {
            if (!visible || !exploration.Guided || exploration.TestingGates)
            {
                if (objective != null) objective.gameObject.SetActive(false);
                objectiveTarget = null;
                previewing = false;
                nextObjective = 0;
                return;
            }
            if (previewing)
            {
                previewSeconds += Time.deltaTime;
                if (previewSeconds >= 6f) exploration.LearnMapPoint("tutorial/rare-preview");
            }
            if (Time.time < nextObjective) return;
            nextObjective = Time.time + .2f;
            previewing = false;
            string message = NextObjective(out objectiveTarget, out var icon);
            if (message == null)
            {
                if (objective != null) objective.gameObject.SetActive(false);
                return;
            }
            if (objective == null)
            {
                objective = WorldMapUi.Box(shortcuts[4].transform.parent.parent,"Expedition",new Vector2(586,84));
                objective.anchorMin = objective.anchorMax = new Vector2(.5f,1);
                objective.anchoredPosition = new Vector2(0,-428);
                var plate = WorldMapUi.Picture(objective,"Frame",inventoryCell,objective.sizeDelta);
                plate.type = Image.Type.Sliced;
                plate.preserveAspect = false;
                plate.color = new Color32(54,34,64,235);
                objectiveLabel = WorldMapUi.Label(objective,gold.font,"Objective",38,new Vector2(548,72),default);
                objectiveLabel.enableAutoSizing = true;
                objectiveLabel.fontSizeMin = 23;
                objectiveLabel.fontSizeMax = 38;
                objectiveLabel.outlineWidth = .3f;
                objectiveIcon = WorldMapUi.Picture(objective,"Part",null,Vector2.one*65,Vector2.left*246);
            }
            objective.gameObject.SetActive(true);
            objectiveIcon.gameObject.SetActive(icon != null);
            objectiveIcon.sprite = icon;
            objectiveIcon.color = previewing ? Color.black : Color.white;
            objectiveLabel.rectTransform.anchoredPosition = icon != null ? Vector2.right*35 : Vector2.zero;
            objectiveLabel.rectTransform.sizeDelta = new Vector2(icon != null ? 475 : 548,72);
            objectiveLabel.color = icon == null ? WorldMapUi.Gold : new Color32(126,211,255,255);
            objectiveLabel.text = message;
        }

        private void UpdateGroundGuide()
        {
            var lab = sector?.Laboratory;
            bool visible = lab != null && worldMap != null && lab.CanOpenWorldMap && !lab.InCombat &&
                !modal.activeSelf && mapView?.IsShowing != true && pause.CanOpenMenu &&
                exploration.Analytics?.InAd != true && !exploration.IsDigging &&
                exploration.PresentedPart == null && lab.BossName == null && lab.BossHealth < 0 && Time.timeScale > 0;
            UpdateObjective(visible);
            float? labGuide = exploration.LabGuideStartedAt;
            bool guide = visible && (exploration.Guided ? objectiveTarget.HasValue :
                labGuide.HasValue || exploration.GuideFirstDelivery || exploration.GateGuide.HasValue);
            if (!guide)
            {
                if (groundArrow != null) groundArrow.enabled = false;
                return;
            }

            if (groundArrow == null)
            {
                if (laboratoryDirection == null || laboratoryDirection.sprite == null) return;
                groundArrow = new GameObject("Ground direction").AddComponent<SpriteRenderer>();
                groundArrow.transform.SetParent(exploration.transform, false);
                groundArrow.sprite = laboratoryDirection.sprite;
                groundArrow.color = new Color(1f, 1f, 1f, .7f);
                groundArrow.sortingOrder = 4;
            }

            Vector3 feet = exploration.PlayerPosition;
            Vector3 target = objectiveTarget ?? (labGuide.HasValue ? exploration.LaboratoryEntrance :
                exploration.GateGuide ?? exploration.LaboratoryEntrance);
            Vector3 delta = target - feet;
            delta.y = 0;
            float distance = delta.magnitude;
            const float clearance = 1.18f;
            groundArrow.enabled = distance > clearance + .25f;
            if (!groundArrow.enabled) return;

            // Keep the tail clear of the player. Only the tip advances as the arrow pulses.
            Vector3 direction = delta / distance;
            float pulse = Mathf.Pow(.5f + .5f * Mathf.Sin(Time.time * 5.2f), 4f);
            float length = .80f + .18f * pulse;
            if (labGuide.HasValue && Time.time - labGuide.Value < .48f)
            {
                float t = Mathf.Clamp01((Time.time - labGuide.Value) / .48f);
                length += .54f * Mathf.Sin(3f * Mathf.PI * t) * (1f - t) * (1f - t);
            }
            length = Mathf.Min(distance - clearance, length);
            Vector3 center = feet + Vector3.up * .055f + direction * (clearance + length * .5f);
            var arrow = groundArrow.transform;
            arrow.SetPositionAndRotation(center, Quaternion.LookRotation(-Vector3.up, Vector3.Cross(direction, Vector3.up)));
            arrow.localScale = Vector3.one * (length / groundArrow.sprite.bounds.size.x);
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

        private void UpdatePickupLabels()
        {
            int shown = 0;
            var parent = (RectTransform)modal.transform.parent;
            var blocked = exploration.BlockedPickups;
            if (exploration.BagFull && pause.CanOpenMenu && !exploration.Suspended)
            {
                for (int i = 0; i < blocked.Count; i++)
                    if (blocked[i] != null && blocked[i].VisibleReward is Vector3 center)
                        PlacePickupLabel(parent, center, null, ref shown);
            }

            var drops = exploration.Discarded;
            for (int i = 0; i < drops.Count; i++)
            {
                var drop = drops[i];
                if (drop.SecondsLeft > 30f || drop.VisibleReward is not Vector3 point) continue;
                PlacePickupLabel(parent, point + Vector3.up * .55f, Mathf.CeilToInt(drop.SecondsLeft), ref shown);
            }
            for (int i = shown; i < pickupLabels.Count; i++)
            {
                var badge = pickupLabels[i].button.gameObject;
                if (!badge.activeSelf) break;
                badge.SetActive(false);
            }
        }

        private void PlacePickupLabel(RectTransform parent, Vector3 point, int? seconds, ref int shown)
        {
            Vector3 screen = exploration.View.WorldToScreenPoint(point);
            if (screen.z <= 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent, screen, null, out Vector2 position) || !parent.rect.Contains(position)) return;

            if (shown == pickupLabels.Count)
            {
                var action = WorldMapUi.MenuButton(parent, null, gold.font, "FULL", () => Open(0), 84);
                action.transform.SetSiblingIndex(modal.transform.GetSiblingIndex());
                pickupLabels.Add((action, action.GetComponentInChildren<TMP_Text>()));
            }
            var (button, text) = pickupLabels[shown];
            var rect = (RectTransform)button.transform;
            bool full = !seconds.HasValue;
            if (!button.gameObject.activeSelf) button.gameObject.SetActive(true);
            button.image.raycastTarget = full;
            button.image.sprite = full ? null : payRecovery.image.sprite;
            button.image.color = full ? new Color(0, 0, 0, .54f) : Color.white;
            rect.sizeDelta = full ? new Vector2(148, 84) : new Vector2(118, 63);
            text.color = seconds <= 5 ? new Color(1f, .52f, .38f) : Color.white;
            if (full) text.SetText("FULL");
            else text.SetText("{0} s", seconds.Value);

            // Keep each tap target reachable when several pieces lie together.
            for (int j = 0; j < shown; j++)
            {
                var other = (RectTransform)pickupLabels[j].button.transform;
                Vector2 spacing = (rect.sizeDelta + other.sizeDelta) * .5f + Vector2.one * 3f;
                Vector2 delta = position - other.anchoredPosition;
                if (Mathf.Abs(delta.x) >= spacing.x || Mathf.Abs(delta.y) >= spacing.y) continue;
                position.y = other.anchoredPosition.y + spacing.y + 1f;
                j = -1;
            }
            rect.anchoredPosition = position;
            shown++;
        }

        private void OpenMap()
        {
            if (!isActiveAndEnabled || !worldMap.CanOpen || !pause.CanOpenMenu)
                return;
            if (mapView == null)
                mapView = WorldMapView.Create(transform, worldMap);
            if (mapView != null) mapView.Hand = hand;
            if (mapView == null || !pause.TryOpenMenu(this))
                return;
            joystick.CancelInput();
            try
            {
                mapView.Open((RectTransform)mapButton.transform, () =>
                {
                    exploration.Analytics?.Screen("world");
                    pause.CloseMenu(this);
                });
                exploration.Analytics?.Screen("map");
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
            if (!isActiveAndEnabled || exploration.Suspended || !pause.TryOpenMenu(this))
                return;
            joystick.CancelInput();
            for (int i = 0; i < pages.Length; i++)
                pages[i].SetActive(i == page);
            // TMP needs its CanvasRenderer initialized before we apply the action button outline.
            modal.SetActive(true);
            bool book = page == pages.Length;
            journal.Panel.gameObject.SetActive(book);
            if (book) journal.Show();
            exploration.Analytics?.Screen(book ? "journal" : page == 0 ? "bag" : page == 1 ? "army" : "settings");
            if (page == 0)
            {
                bagView ??= new BagView(exploration, (RectTransform)pages[0].transform, bagCell,
                    payRecovery.image.sprite, trash, gold.font, CloseSprite, craftSprite, video, sector?.Laboratory,
                    Close, ShowLab);
                bagView.Open(sector != null && sector.Laboratory != null && sector.Laboratory.CanPreviewLab);
            }
            else if (page == 1)
            {
                companions ??= new CompanionList((RectTransform)pages[1].transform, exploration, gold.font,
                    inventoryCell, sector, armyPower, payRecovery, rewardedRecovery, skull, video);
                RefreshArmy(true);
            }
            closingMenu = false;
            menuZoom = book ? new MenuZoom(journal.Panel, journal.Shortcut) : new MenuZoom((RectTransform)pages[page].transform, (RectTransform)shortcuts[page].transform);
            SetMenuProgress(0f);
        }

        private void ShowLab()
        {
            var lab = sector.Laboratory;
            if (closingMenu || lab == null || !lab.CanPreviewLab || exploration.DistinctPartCount == 0) return;
            HideMenu();
            lab.PreviewLab("bag");
        }

        private void SetMenuProgress(float progress)
        {
            menuProgress = progress;
            menuZoom.Apply(progress);
            menuGroup.alpha = Mathf.Clamp01(progress * 2f);
            menuGroup.interactable = !closingMenu && progress >= 1f;
        }

        private void Close()
        {
            if (!modal.activeSelf || closingMenu) return;
            closingMenu = true;
            menuGroup.interactable = false;
        }

        private void HideMenu()
        {
            if (!modal.activeSelf) return;
            modal.SetActive(false);
            menuZoom.Apply(1f);
            exploration.Analytics?.Screen("world");
            SavePreferences();
            pause.CloseMenu(this);
        }

        private void RefreshArmy(bool opening = false)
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

            if (modal.activeSelf && pages[1].activeSelf)
                companions?.Refresh(opening);
            if (active == displayedActive && power == displayedPower && displayedLimit == exploration.ArmyLimit)
                return;
            displayedActive = active;
            displayedPower = power;
            displayedLimit = exploration.ArmyLimit;
            armyNumber.SetText("{0}/{1}", active, exploration.ArmyLimit);
            armyPower.SetText("Total  {0}", power);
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
            bag.color = exploration.BagFull ? new Color(1f, .19f, .14f) : armyNumber.color;
            bag.text = $"{exploration.CarriedCount}/{exploration.BagCapacity}";
            if (exploration.CarriedCount > lastCarried)
            {
                bagPulse?.PlayGuidance();
                if (exploration.BagFull)
                    bagHighlight = .55f;
            }
            lastCarried = exploration.CarriedCount;
        }

        private void BuildCameraSettings(RectTransform panel)
        {
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 1160f);
            var audioGroup = (RectTransform)sound.transform.parent.parent;
            audioGroup.anchoredPosition = Vector2.up * 244f;

            bool fps = PlayerPrefs.GetInt(FirstPersonKey, 0) != 0;
            float distance = Mathf.Clamp01(PlayerPrefs.GetFloat(DistanceKey, 1f));
            WorldMapUi.Label(panel, gold.font, "CAMERA", 54, new Vector2(700, 68), new Vector2(0, 47));
            Button Mode(string title, float x)
            {
                var button = WorldMapUi.MenuButton(panel, payRecovery.image.sprite, gold.font, title,
                    null, 114f);
                button.image.rectTransform.sizeDelta = new Vector2(344f, 114f);
                button.image.rectTransform.anchoredPosition = new Vector2(x, -66f);
                return button;
            }
            var third = Mode("TPS", -188f);
            var first = Mode("FPS", 188f);
            var thirdLabel = third.GetComponentInChildren<TMP_Text>(true);
            var firstLabel = first.GetComponentInChildren<TMP_Text>(true);
            var controls = WorldMapUi.Box(panel, "TPS distance", new Vector2(900, 174), new Vector2(0, -235));
            WorldMapUi.Label(controls, gold.font, "DISTANCE", 42, new Vector2(550, 56), Vector2.up * 47f);
            WorldMapUi.Label(controls, gold.font, "NEAR", 36, new Vector2(160, 62), new Vector2(-380, -30));
            WorldMapUi.Label(controls, gold.font, "FAR", 36, new Vector2(160, 62), new Vector2(380, -30));
            var slider = Instantiate(music, controls, false);
            slider.name = "Camera distance";
            var bar = (RectTransform)slider.transform;
            bar.localScale = Vector3.one;
            bar.anchoredPosition = Vector2.down * 30f;
            bar.sizeDelta = new Vector2(534, 35);
            var touch = WorldMapUi.Picture(bar, "Touch", null, new Vector2(550, 104));
            touch.color = Color.clear;
            touch.raycastTarget = true;
            slider.onValueChanged = new Slider.SliderEvent();
            slider.wholeNumbers = false;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(distance);
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            var hint = WorldMapUi.Label(panel, gold.font, "", 36, new Vector2(1040, 108), new Vector2(0, -402));
            third.onClick.AddListener(() => SelectMode(false));
            first.onClick.AddListener(() => SelectMode(true));
            slider.onValueChanged.AddListener(value =>
            {
                distance = value;
                PlayerPrefs.SetFloat(DistanceKey, value);
                preferencesChanged = true;
                Apply();
            });
            Apply();

            void SelectMode(bool selected)
            {
                if (fps == selected) return;
                fps = selected;
                PlayerPrefs.SetInt(FirstPersonKey, fps ? 1 : 0);
                preferencesChanged = true;
                Apply();
            }

            void Apply()
            {
                third.image.color = fps ? Color.gray : Color.white;
                first.image.color = fps ? Color.white : Color.gray;
                thirdLabel.text = fps ? "TPS" : "• TPS •";
                firstLabel.text = fps ? "• FPS •" : "FPS";
                controls.gameObject.SetActive(!fps);
                hint.rectTransform.anchoredPosition = Vector2.down * (fps ? 252f : 400f);
                hint.text = fps || distance < 1f
                    ? "Move on the left • Swipe on the right to look"
                    : "Move anywhere • Tap the ground to walk";
                exploration.FirstPersonView = fps;
                cameraFollow.SetPerspective(joystick, fps, distance);
            }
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

        private void SavePreferences()
        {
            if (!preferencesChanged)
                return;
            PlayerPrefs.Save();
            preferencesChanged = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SavePreferences();
        }

        private void OnDisable()
        {
            if (objective != null) objective.gameObject.SetActive(false);
            mapView?.HideImmediately();
            HideMenu();
            bagHighlight = 0f;
            bag.rectTransform.localScale = bagScale;
            if (groundArrow != null) groundArrow.enabled = false;
            economy.Changed -= RefreshGold;
            exploration.InventoryChanged -= RefreshInventory;
        }
    }
}
