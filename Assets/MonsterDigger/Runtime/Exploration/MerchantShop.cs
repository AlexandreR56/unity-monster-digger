using System.Collections.Generic;
using Brototo.Gameplay;
using Brototo.Movement;
using MonsterDigger.Creatures;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UI = MonsterDigger.WorldMap.WorldMapUi;

namespace MonsterDigger.Exploration
{
    [DefaultExecutionOrder(150)]
    public sealed class MerchantShop : MonoBehaviour
    {
        private static readonly int Greeting = Animator.StringToHash("Base Layer.Greeting");
        private static readonly int Dwarf = Animator.StringToHash("Base Layer.Dwarf");
        private static readonly int Idle = Animator.StringToHash("Idle");
        private static readonly Color Gold = new(1f, .82f, .43f);
        private static readonly Color Parchment = new(.93f, .87f, .96f);

        [SerializeField] private MerchantUpgrades upgrades;
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private LaboratoryController laboratory;
        [SerializeField] private BackgroundPause pause;
        [SerializeField] private CemeteryOcclusion occlusion;
        [SerializeField] private FloatingJoystick joystick;
        [SerializeField] private Canvas worldHud;
        [SerializeField] private GraphicRaycaster worldHudInput;
        [SerializeField] private Transform stall, interaction;
        [SerializeField] private GameObject unlockedLanterns;
        [SerializeField] private Animator vendor;
        [SerializeField] private Light sideFill;
        [SerializeField, Min(.5f)] private float reach = 1.15f;
        [SerializeField, Min(1f)] private float greetRadius = 4.5f;
        [SerializeField, Range(0, 1)] private float greetChance = .30f;
        [SerializeField, Min(0f)] private float greetCooldown = 35f;
        [SerializeField] private Vector2 alternateIdleInterval = new(12f, 25f);
        [SerializeField] private Button buy;
        [SerializeField] private Button[] categories;
        [SerializeField] private Image[] categoryIcons;
        [SerializeField] private GameObject panel;
        [SerializeField] private Canvas panelCanvas;
        [SerializeField] private TMP_Text currentLevel, rarity, comparison, status, buyLabel, previewLabel;
        [SerializeField] private Image currentIcon, statusIcon, buyIcon, toast;
        [SerializeField] private Sprite inventoryCell;
        [SerializeField] private Sprite goldIcon, lockIcon, checkIcon, warningIcon;
        [SerializeField] private Image[] purchaseCoins;
        [SerializeField] private AudioSource sound;
        [SerializeField] private AudioClip purchaseSound, unlockSound;

        private enum Presence { Away, Pending, Nearby }
        private Presence presence;
        private float greetAfter, alternateIdle, sampleAt, toastUntil, openedAt, feedbackAt = -10f;
        private bool open, oldHudEnabled, oldHudInput, buying;
        private Camera view;
        private Transform vendorHead;
        private Transform shopSign, labSign;
        private Transform legendaryOffer;
        private RectTransform legendaryRoot;
        private Image legendaryIcon;
        private Renderer labRoof;
        private Vector3 shopTop, labTop;
        private Vector3 previousPosition, targetPosition;
        private Quaternion previousRotation, targetRotation;
        private float previousFov;
        private float lastPurchaseAt = -10f;
        private int lastPurchasedCategory = -1;
        private int selected, displayedLevel;
        private const float ShopFov = 43f;
        private bool waitForExit;
        private RectTransform wallet;
        private Transform walletParent;
        private int walletIndex;
        private readonly List<Renderer> hiddenParty = new();
        private (TMP_Text price, Image coin, Image padlock)[] cells;
        private TMP_Text buyCaption;
        private TMP_Text[] titles;
        private BodyPartDefinition[] stock;
        private Button videoGold;
        private Sprite commandIcon;
        private TMP_Text extraAlly;
        private Image[] insets;
        private global::Outline[] vendorEdges;
        private Color[] edgeColors;
        private bool highlighted;
        private string quotedOrder;
        private static readonly AnatomicalSlot[] PartSlots =
        {
            AnatomicalSlot.Head, AnatomicalSlot.LeftArm, AnatomicalSlot.Torso,
            AnatomicalSlot.LeftLeg, AnatomicalSlot.RightLeg, AnatomicalSlot.RightArm
        };

        private string LevelLabel(int level) => "Lv. " + level;

        private static Color RarityColor(MerchantUpgrades.EquipmentRarity tier) => tier switch
        {
            MerchantUpgrades.EquipmentRarity.Rare => new Color32(104, 183, 255, 255),
            MerchantUpgrades.EquipmentRarity.Epic => new Color32(199, 134, 255, 255),
            MerchantUpgrades.EquipmentRarity.Legendary => new Color32(255, 167, 66, 255),
            _ => Color.white
        };

        // Exclude the footprint before the first navigation bake.
        private void Awake() => stall.gameObject.SetActive(false);

        private void Start()
        {
            view = exploration.View;
            shopSign = stall.Find("Sign");
            labSign = Instantiate(shopSign, stall.parent, true);
            labSign.name = "Lab sign";
            labRoof = laboratory.LaboratoryRoof;
            // Saves predating the fight marker can already have a king victory.
            if (!upgrades.IsUnlocked && CemeteryRoyalCrossing.Unlocked(exploration))
                exploration.LearnMapPoint(ArmyCombat.KingFight);
            labTop = RoofTop(labRoof);
            BuildSign(shopSign, "SHOP");
            BuildSign(labSign, "LABO");
            var hud = worldHud.GetComponent<ExplorationHud>();
            hud.Compass?.TrackShop(stall);
            wallet = hud.Wallet;
            commandIcon = hud.CommandIcon;
            inventoryCell = hud.BagFrame;
            BuildLegendaryOffer(hud.AdIcon);
            exploration.BindLegendaryLaboratory(laboratory);
            var legendaryPart = exploration.PrepareLegendaryDig(LegendaryDigPosition);
            if (legendaryPart != null) legendaryIcon.sprite = legendaryPart.Icon;
            vendorEdges = vendor.GetComponentsInChildren<global::Outline>(true);
            edgeColors = System.Array.ConvertAll(vendorEdges, edge => edge.OutlineColor);
            walletParent = wallet.parent;
            foreach (var coin in purchaseCoins)
                coin.rectTransform.SetParent(buy.transform, false);
            var catalogue = (RectTransform)buy.transform.parent;
            var backdrop = UI.Picture(panel.transform, "Outside shop", null, default);
            backdrop.color = Color.clear;
            backdrop.transform.SetAsFirstSibling();
            UI.Stretch(backdrop.rectTransform);
            UI.CloseOnBackdrop(backdrop, Close);
            upgrades.DeliverPaidPart();
            BuildInventory(catalogue);
            UI.CloseBar(catalogue, buy.image.sprite, buyLabel.font, Close, -62);
            buy.onClick.AddListener(Buy);
            upgrades.Changed += Refresh;
            upgrades.Unlocked += ShowUnlock;
            Refresh();
        }

        private static Vector3 RoofTop(Renderer roof)
        {
            var bounds = roof.bounds;
            return bounds.center + Vector3.up * bounds.extents.y;
        }

        private void BuildSign(Transform board, string title)
        {
            var label = new GameObject(title, typeof(RectTransform)).AddComponent<TextMeshPro>();
            var rect = label.rectTransform;
            rect.SetParent(board, false);
            rect.localPosition = Vector3.back * .6f;
            // Keep the letters proportional on the stretched wooden board.
            var size = board.localScale;
            rect.localScale = new Vector3(1f / size.x, 1f / size.y, 1f / size.z);
            rect.sizeDelta = new Vector2(size.x - .1f, size.y - .04f);
            label.font = buyLabel.font;
            label.text = title;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Gold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontSizeMin = 1f;
            label.fontSizeMax = 4f;
            label.enableAutoSizing = true;
        }

        private void BuildLegendaryOffer(Sprite adIcon)
        {
            var root = new GameObject("Legendary reward offer", typeof(RectTransform), typeof(Canvas));
            legendaryRoot = root.GetComponent<RectTransform>();
            legendaryRoot.SetParent(stall.parent, false);
            legendaryRoot.sizeDelta = new Vector2(360, 126);
            legendaryRoot.localScale = Vector3.one * .005f;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 4;
            var panel = UI.Picture(legendaryRoot, "Black and gold panel", inventoryCell, new Vector2(360, 126), default);
            panel.type = Image.Type.Sliced;
            panel.color = new Color(.025f, .018f, .03f, .96f);
            var title = UI.Label(legendaryRoot, buyLabel.font, "LEGENDARY", 44,
                new Vector2(255, 58), new Vector2(28, 27));
            title.color = new Color32(255, 197, 54, 255);
            var reward = UI.Label(legendaryRoot, buyLabel.font, "REWARD", 32,
                new Vector2(205, 43), new Vector2(22, -30));
            reward.color = Color.white;
            UI.Picture(legendaryRoot, "Rewarded video", adIcon, new Vector2(52, 52), new Vector2(136, -28));
            legendaryIcon = UI.Picture(legendaryRoot, "Legendary item", null, new Vector2(118, 118), new Vector2(-137, 8));
            legendaryIcon.preserveAspect = true;
            legendaryOffer = root.transform;
            legendaryOffer.gameObject.SetActive(false);
        }

        private Vector3 LegendaryDigPosition => stall.position - stall.right * 2.45f + stall.forward * .1f;

        private bool TryTapLegendary(Ray ray, out Vector3? destination)
        {
            destination = null;
            if (legendaryOffer == null || !legendaryOffer.gameObject.activeInHierarchy) return false;
            var localRay = new Ray(legendaryOffer.InverseTransformPoint(ray.origin),
                legendaryOffer.InverseTransformDirection(ray.direction));
            if (!new Bounds(new Vector3(0, 15, 0), new Vector3(400, 280, 30)).IntersectRay(localRay)) return false;
            waitForExit = false;
            Vector3 point = LegendaryDigPosition;
            if (WithinReach(point, .78f)) exploration.StartLegendaryDig();
            else
            {
                Vector3 approach = point - exploration.PlayerPosition;
                approach.y = 0;
                destination = point - approach.normalized * .62f;
            }
            return true;
        }

        private void BuildInventory(RectTransform catalogue)
        {
            catalogue.sizeDelta = new Vector2(962, 1020);
            cells = new (TMP_Text, Image, Image)[categories.Length];
            titles = new TMP_Text[categories.Length];
            stock = new BodyPartDefinition[categories.Length];
            insets = new Image[categories.Length];
            BuildGoldReward(catalogue);
            for (int i = 0; i < categories.Length; i++)
            {
                int index = i;
                var button = categories[i];
                var rect = (RectTransform)button.transform;
                rect.sizeDelta = Vector2.one * 254.4f;
                rect.anchoredPosition = new Vector2((i % 3 - 1) * 282, 346 - i / 3 * 272);
                button.image.sprite = inventoryCell;
                button.image.type = Image.Type.Sliced;
                button.image.preserveAspect = false;
                button.onClick.AddListener(() => Select(index));

                var offer = upgrades.Offers[i];
                var icon = categoryIcons[i];
                insets[i] = UI.Picture(rect, "Card", inventoryCell, Vector2.one * 230);
                insets[i].type = Image.Type.Sliced;
                insets[i].preserveAspect = false;
                insets[i].transform.SetAsFirstSibling();
                icon.preserveAspect = true;
                UI.OutlinePart(icon);
                titles[i] = UI.Label(rect, buyLabel.font, "", 31, new Vector2(214, 44), new Vector2(0, 83));
                if (offer.equipment == MerchantUpgrades.Equipment.Command)
                    extraAlly = UI.Label(rect, buyLabel.font, "+1", 50, new Vector2(84, 69), new Vector2(65, 53));
                cells[i].coin = UI.Picture(rect, "Gold", goldIcon, Vector2.one * 44, new Vector2(-51, -79));
                cells[i].price = UI.Label(rect, buyLabel.font, "Price", 42, new Vector2(149, 54), new Vector2(24, -79));
                cells[i].padlock = UI.Picture(rect, "Locked", lockIcon, Vector2.one * 46, new Vector2(72, -12));
            }

            currentIcon.rectTransform.anchoredPosition = new Vector2(-178, -137);
            rarity.rectTransform.anchoredPosition = new Vector2(147, -137);
            comparison.rectTransform.anchoredPosition = new Vector2(0, -222);
            comparison.rectTransform.sizeDelta = new Vector2(870, 84);
            comparison.enableAutoSizing = true;
            comparison.fontSizeMin = 29;
            comparison.fontSizeMax = 48;
            buy.image.rectTransform.anchoredPosition = new Vector2(-152, -407);
            buy.image.rectTransform.sizeDelta = new Vector2(536, 121);
            buyLabel.rectTransform.anchoredPosition = new Vector2(103, 0);
            buyCaption = UI.Label(buy.transform, buyLabel.font, "BUY", 46, new Vector2(140, 80), new Vector2(-93, 0));
            previewLabel.rectTransform.SetParent(catalogue, false);
            previewLabel.rectTransform.anchorMin = previewLabel.rectTransform.anchorMax = new Vector2(.5f, 1);
            previewLabel.rectTransform.anchoredPosition = new Vector2(-330, 49);
            previewLabel.rectTransform.sizeDelta = new Vector2(290, 72);
        }

        private void BuildGoldReward(RectTransform parent)
        {
            var face = UI.Picture(parent,"Video gold",buy.image.sprite,new Vector2(280,121),new Vector2(283,-407));
            face.type = Image.Type.Sliced;
            face.preserveAspect = false;
            face.raycastTarget = true;
            face.color = new Color(.56f,1,.65f);
            videoGold = face.gameObject.AddComponent<Button>();
            videoGold.targetGraphic = face;
            videoGold.navigation = new Navigation { mode = Navigation.Mode.None };
            face.gameObject.AddComponent<ButtonPressBounce>();
            videoGold.onClick.AddListener(WatchForGold);
            UI.Picture(face.transform,"Video",worldHud.GetComponent<ExplorationHud>().AdIcon,Vector2.one*65,new Vector2(-78,0));
            UI.Label(face.transform,buyLabel.font,"+" + MerchantUpgrades.VideoGold,44,new Vector2(106,68),new Vector2(6,0));
            UI.Picture(face.transform,"Gold",goldIcon,Vector2.one*54,new Vector2(81,0));
        }

        private void WatchForGold()
        {
            if (!open || !upgrades.CanEarnGold) return;
            laboratory.WatchForGold(() =>
            {
                if (!upgrades.EarnGold()) { SetStatus(warningIcon); return; }
                exploration.Analytics?.Track("merchant_gold_claimed", ("amount", MerchantUpgrades.VideoGold));
                sound.PlayOneShot(purchaseSound);
                feedbackAt = Time.unscaledTime;
                SetStatus(checkIcon);
            });
        }

        private bool HasAffordableOffer()
        {
            if (!upgrades.IsUnlocked) return false;
            foreach (var offer in upgrades.Offers)
            {
                if (!upgrades.IsAvailable(offer)) continue;
                var next = upgrades.Next(offer);
                if (next != null ? upgrades.Coins >= next.price :
                    exploration.CanReceiveParts && upgrades.Coins >= MerchantUpgrades.PartPrice(offer)) return true;
            }
            return false;
        }

        private void Highlight(bool value)
        {
            if (highlighted == value) return;
            highlighted = value;
            for (int i = 0; i < vendorEdges.Length; i++)
                if (vendorEdges[i] != null) vendorEdges[i].OutlineColor = value ? new Color(1f, .72f, .04f) : edgeColors[i];
        }

        private void RotatePart(int index)
        {
            var previous = stock[index];
            BodyPartDefinition pick = null;
            int count = 0;
            foreach (var part in exploration.AnatomyCatalog)
                if (part != null && (previous == null || part.Family != previous.Family) && part.Rarity == PartRarity.Common &&
                    part.Slot == PartSlots[index] && Random.Range(0, ++count) == 0)
                    pick = part;
            if (pick != null) stock[index] = exploration.Definition(pick.DefinitionId + "#" + MerchantUpgrades.PartQuality(upgrades.Offers[index]));
        }

        private void BuyPart()
        {
            if (!open || buying || stock[selected] == null || Time.unscaledTime - lastPurchaseAt < .62f) return;
            buying = true;
            try
            {
                var quality = stock[selected].Rarity;
                var result = upgrades.BuyPart(upgrades.Offers[selected], stock[selected], quotedOrder);
                if (result != MerchantUpgrades.Purchase.Success)
                {
                    Refresh();
                    SetStatus(warningIcon);
                    return;
                }
                lastPurchaseAt = feedbackAt = Time.unscaledTime;
                lastPurchasedCategory = selected;
                buy.interactable = false;
                comparison.text = quality.ToString().ToUpperInvariant() + "  +1";
                comparison.color = quality == PartRarity.Epic ? new Color(.83f,.57f,1) : Gold;
                SetStatus(checkIcon);
                sound.PlayOneShot(purchaseSound);
                RotatePart(selected);
            }
            finally { buying = false; }
        }

        private void OnDestroy()
        {
            if (upgrades != null)
            {
                upgrades.Changed -= Refresh;
                upgrades.Unlocked -= ShowUnlock;
            }
        }

        private void OnDisable()
        {
            Close();
            Highlight(false);
            if (vendor != null) vendor.enabled = false;
            if (sideFill != null) sideFill.enabled = false;
            presence = Presence.Away;
        }

        private bool Near(float radius)
        {
            return WithinReach(interaction.position, radius) ||
                (vendor != null && WithinReach(vendor.transform.position, radius));
        }

        private bool WithinReach(Vector3 point, float radius)
        {
            Vector3 offset = exploration.PlayerPosition - point;
            offset.y = 0;
            return offset.sqrMagnitude <= radius * radius;
        }

        internal bool TryHandleTap(Ray ray, out Vector3? destination)
        {
            destination = null;
            if (!isActiveAndEnabled || !stall.gameObject.activeInHierarchy || open || !pause.CanOpenMenu || !laboratory.CanOpenMerchant) return false;
            if (TryTapLegendary(ray, out destination)) return true;

            // Local picking volumes include the roof and hat without adding obstacles to the NavMesh.
            var local = new Ray(stall.InverseTransformPoint(ray.origin), stall.InverseTransformDirection(ray.direction));
            var building = new Bounds(Vector3.up * 1.55f, new Vector3(3.9f, 3.1f, 2.7f));
            var goblin = new Bounds(vendor.transform.position + Vector3.up * .52f, new Vector3(.9f, 1.16f, .9f));
            var signRay = new Ray(shopSign.InverseTransformPoint(ray.origin), shopSign.InverseTransformDirection(ray.direction));
            if (!building.IntersectRay(local) && !goblin.IntersectRay(ray) &&
                !new Bounds(Vector3.zero, Vector3.one).IntersectRay(signRay)) return false;

            waitForExit = false;
            if (WithinReach(vendor.transform.position, reach + .25f)) Open();
            else destination = interaction.position;
            return true;
        }

        private bool VendorVisible()
        {
            float scale = vendor.transform.lossyScale.x;
            Vector3 face = vendorHead.position + (Vector3.up * .10f + stall.forward * .20f) * scale;
            Vector3 point = view.WorldToViewportPoint(face);
            if (point.z <= 0f || point.x is <= .04f or >= .96f || point.y is <= .08f or >= .92f)
                return false;
            Vector3 origin = view.transform.position;
            return !occlusion.IsObstructed(origin, face) ||
                !occlusion.IsObstructed(origin, face - Vector3.up * (.19f * scale));
        }

        private int lastMinutes = -1;
        private void Update()
        {
            float now = Time.unscaledTime;
            if (open && lastMinutes != upgrades.WaitMinutes(upgrades.Offers[(int)MerchantUpgrades.Equipment.Command]))
                Refresh();
            if (toast.gameObject.activeSelf && now >= toastUntil)
                toast.gameObject.SetActive(false);

            if (open)
            {
                if (legendaryOffer.gameObject.activeSelf) legendaryOffer.gameObject.SetActive(false);
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
                else
                {
                    if (Time.realtimeSinceStartup - openedAt >= .32f && now >= sampleAt)
                    {
                        sampleAt = now + .12f;
                        videoGold.interactable = laboratory.AdReady && upgrades.CanEarnGold;
                        TickVendor(true, now);
                    }
                    UpdateFeedback(now);
                }
                return;
            }

            if (now < sampleAt) return;
            sampleAt = now + .12f;
            bool available = pause.CanOpenMenu && laboratory.CanOpenMerchant;
            if (!stall.gameObject.activeSelf)
            {
                if (legendaryOffer.gameObject.activeSelf) legendaryOffer.gameObject.SetActive(false);
                if (available && upgrades.AwaitingKingReturn && laboratory.Sector.IsSafe(exploration.PlayerPosition))
                    Open();
                return;
            }
            bool showLegendary = available && upgrades.IsUnlocked && !exploration.LegendaryDigClaimed;
            if (legendaryOffer.gameObject.activeSelf != showLegendary)
                legendaryOffer.gameObject.SetActive(showLegendary);
            sideFill.enabled = Near(greetRadius + 1f);
            TickVendor(available, now);
            if (waitForExit)
            {
                if (!WithinReach(vendor.transform.position, reach + .25f)) waitForExit = false;
                return;
            }
            if (available && WithinReach(vendor.transform.position, reach)) Open();
        }

        private void TickVendor(bool available, float now)
        {
            if (vendor == null) return;
            Highlight(HasAffordableOffer());
            if (!open && !Near(greetRadius + .8f)) presence = Presence.Away;
            if (presence == Presence.Away && (open || Near(greetRadius))) presence = Presence.Pending;
            bool visible = available && presence != Presence.Away && VendorVisible();
            vendor.enabled = visible;
            if (!visible || vendor.GetCurrentAnimatorStateInfo(0).shortNameHash != Idle) return;

            if (presence == Presence.Pending)
            {
                presence = Presence.Nearby;
                alternateIdle = Time.time + Random.Range(alternateIdleInterval.x, alternateIdleInterval.y);
                if (upgrades.IsUnlocked && (!upgrades.Introduced || (now >= greetAfter && Random.value < greetChance)))
                {
                    if (vendor.HasState(0, Greeting))
                    {
                        vendor.CrossFadeInFixedTime(Greeting, .13f);
                        if (!upgrades.Introduced) upgrades.MarkIntroduced();
                        greetAfter = now + greetCooldown;
                    }
                    return;
                }
            }

            if (Time.time >= alternateIdle && vendor.HasState(0, Dwarf))
            {
                vendor.CrossFadeInFixedTime(Dwarf, .16f);
                alternateIdle = Time.time + Random.Range(alternateIdleInterval.x, alternateIdleInterval.y);
            }
        }

        private void ShowUnlock()
        {
            toast.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + 3.2f;
            sound.PlayOneShot(unlockSound);
        }

        private void Open()
        {
            if (!pause.TryOpenMenu(this))
                return;
            // Reserve the modal before consuming the visit. Travel and defeat can
            // both return the player while another screen still owns the pause.
            if (!upgrades.IsUnlocked)
            {
                if (upgrades.AwaitingKingReturn && laboratory.Sector.IsSafe(exploration.PlayerPosition))
                    upgrades.MarkKingReturn();
                if (!upgrades.IsUnlocked)
                {
                    pause.CloseMenu(this);
                    return;
                }
            }
            upgrades.DeliverPaidPart();
            open = true;
            exploration.Analytics?.Screen("merchant");
            sideFill.enabled = true;
            exploration.Analytics?.Offer("merchant_gold", laboratory.AdReady && upgrades.CanEarnGold);
            videoGold.interactable = laboratory.AdReady && upgrades.CanEarnGold;
            openedAt = Time.realtimeSinceStartup;
            previousPosition = view.transform.position;
            previousRotation = view.transform.rotation;
            previousFov = view.fieldOfView;
            walletIndex = wallet.GetSiblingIndex();
            // Both overlay canvases use the same safe area and reference resolution.
            wallet.SetParent(panel.transform.parent, false);
            laboratory.HidePartyForMerchant(hiddenParty);
            oldHudEnabled = worldHud.enabled;
            oldHudInput = worldHudInput.enabled;
            worldHud.enabled = false;
            worldHudInput.enabled = false;
            laboratory.ExplorationMotor.CancelRoute();
            exploration.DismissWorldOverlays();
            joystick.CancelInput();
            toast.gameObject.SetActive(false);
            panel.SetActive(true);
            panelCanvas.enabled = true;
            FrameVendor();
            Select(0);
        }

        private void FrameVendor()
        {
            var catalogue = (RectTransform)buy.transform.parent;
            var safe = (RectTransform)panel.transform;
            Canvas.ForceUpdateCanvases();
            float scale = Mathf.Min(.96f * safe.rect.width / catalogue.rect.width, safe.rect.height / 1830f);
            catalogue.localScale = Vector3.one * scale;
            catalogue.anchoredPosition = new Vector2(0, 150 * scale);

            // Frame the stall above the catalogue, with the vendor standing at its upper edge.
            var canvas = panelCanvas.rootCanvas;
            float Height(Vector3 world) => canvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? world.y / Screen.height : canvas.worldCamera.WorldToViewportPoint(world).y;
            float lower = Height(catalogue.TransformPoint(new Vector3(0, catalogue.rect.yMax, 0)));
            float upper = Height(wallet.TransformPoint(new Vector3(0, wallet.rect.yMin, 0)));
            float tangent = Mathf.Tan(ShopFov * .5f * Mathf.Deg2Rad);
            float bottomAngle = Mathf.Atan((2f * lower - 1f) * tangent);
            float topAngle = Mathf.Atan((2f * Mathf.Max(upper, lower + .22f) - 1f) * tangent);
            const float halfHeight = .91f;
            float distance = halfHeight / Mathf.Tan((topAngle - bottomAngle) * .5f);
            targetPosition = vendor.transform.position + Vector3.up * halfHeight + stall.forward * distance;
            targetRotation = Quaternion.LookRotation(-stall.forward) *
                Quaternion.Euler((topAngle + bottomAngle) * .5f * Mathf.Rad2Deg, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (legendaryOffer != null && legendaryOffer.gameObject.activeSelf)
            {
                legendaryOffer.SetPositionAndRotation(LegendaryDigPosition + Vector3.up * .72f, view.transform.rotation);
            }
            if (open)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.realtimeSinceStartup - openedAt) / .32f));
                view.transform.SetPositionAndRotation(Vector3.Lerp(previousPosition, targetPosition, t),
                    Quaternion.Slerp(previousRotation, targetRotation, t));
                view.fieldOfView = Mathf.Lerp(previousFov, ShopFov, t);
            }

            // Offset in the camera plane so the clearance stays legible from above.
            var cameraTransform = view.transform;
            Vector3 clearance = cameraTransform.up * .5f;
            if (stall.gameObject.activeSelf) shopSign.SetPositionAndRotation(shopTop + clearance, cameraTransform.rotation);
            bool showLab = !open && labRoof.enabled && labRoof.gameObject.activeInHierarchy;
            if (labSign.gameObject.activeSelf != showLab) labSign.gameObject.SetActive(showLab);
            if (showLab) labSign.SetPositionAndRotation(labTop + cameraTransform.up * .26f, cameraTransform.rotation);
        }

        private void Close()
        {
            if (!open) return;
            open = false;
            exploration.Analytics?.Screen("world");
            waitForExit = true;
            if (walletParent != null && wallet != null)
            {
                wallet.SetParent(walletParent, false);
                wallet.SetSiblingIndex(walletIndex);
            }
            foreach (var renderer in hiddenParty)
                if (renderer != null) renderer.forceRenderingOff = false;
            hiddenParty.Clear();
            panelCanvas.enabled = false;
            panel.SetActive(false);
            view.transform.SetPositionAndRotation(previousPosition, previousRotation);
            view.fieldOfView = previousFov;
            worldHud.enabled = oldHudEnabled;
            worldHudInput.enabled = oldHudInput;
            joystick.CancelInput();
            pause.CloseMenu(this);
        }

        private void Select(int index)
        {
            selected = index;
            SetStatus(null);
            feedbackAt = -10f;
            Refresh();
            var offer = upgrades.Offers[selected];
            var next = upgrades.Next(offer);
            int price = next?.price ?? MerchantUpgrades.PartPrice(offer);
            if (open && upgrades.IsAvailable(offer) && (next != null || stock[selected] != null))
                exploration.Analytics?.Track("merchant_offer", ("item", offer.id), ("price", price),
                    ("affordable", upgrades.Coins >= price ? 1 : 0));
        }

        private void Refresh()
        {
            bool unlocked = upgrades.IsUnlocked;
            if (stall.gameObject.activeSelf != unlocked)
            {
                stall.gameObject.SetActive(unlocked);
                exploration.GetComponent<CemeteryTerritoryStreaming>()?.InvalidateNavigation();
                if (unlocked)
                {
                    shopTop = RoofTop(stall.Find("Stall").GetComponentInChildren<MeshRenderer>());
                    vendorHead = vendor.GetBoneTransform(HumanBodyBones.Head);
                    vendor.applyRootMotion = false;
                    vendor.enabled = false;
                    unlockedLanterns.SetActive(true);
                    sideFill.intensity = .9f;
                }
            }
            if (!open) return;

            for (int i = 0; i < cells.Length; i++)
            {
                var item = upgrades.Offers[i];
                var tier = upgrades.Next(item);
                int wait = upgrades.WaitMinutes(item);
                if (item.equipment == MerchantUpgrades.Equipment.Command) lastMinutes = wait;
                bool reserved = wait > 0;
                bool priced = tier != null && !reserved;
                if (tier == null && stock[i] == null) RotatePart(i);
                bool part = tier == null && stock[i] != null;
                bool command = item.equipment == MerchantUpgrades.Equipment.Command;
                int cost = part ? MerchantUpgrades.PartPrice(item) : tier?.price ?? 0;
                priced |= part;
                var cell = cells[i];
                Color ink = new Color32(46,27,51,255);
                var icon = categoryIcons[i];
                icon.sprite = part ? stock[i].Icon : command ? commandIcon : item.icon;
                icon.rectTransform.sizeDelta = Vector2.one * (part ? 122 : 148);
                icon.rectTransform.anchoredPosition = new Vector2(command && !part ? -19 : 0, part ? 1 : 22);
                icon.color = Color.white;
                if (command) { extraAlly.enabled = !part; extraAlly.color = ink; }
                titles[i].text = part ? stock[i].Rarity.ToString().ToUpperInvariant() : "";
                titles[i].color = part && stock[i].Rarity == PartRarity.Legendary ? new Color(.58f,.26f,.01f) : new Color(.4f,.08f,.52f);
                categories[i].image.color = part ? stock[i].RarityColor : i == selected ? Gold : Parchment;
                insets[i].color = i == selected ? Color.white : new Color(.78f, .73f, .86f);
                cell.padlock.enabled = !upgrades.IsAvailable(item);
                cell.coin.enabled = priced;
                cell.price.text = reserved ? wait + " min" : priced ? cost.ToString() : "MAX";
                cell.price.rectTransform.anchoredPosition = new Vector2(priced ? 24 : 0, -79);
                cell.price.color = priced && upgrades.Coins < cost ? new Color(.72f, .05f, .12f) : ink;
            }

            var offer = upgrades.Offers[selected];
            displayedLevel = upgrades.Current(offer);
            var current = upgrades.Tier(offer, displayedLevel);
            var next = upgrades.Next(offer);
            bool available = upgrades.IsAvailable(offer);
            var piece = stock[selected];
            bool parts = next == null && piece != null;
            int price = parts ? MerchantUpgrades.PartPrice(offer) : next?.price ?? 0;
            currentLevel.gameObject.SetActive(!parts);
            rarity.gameObject.SetActive(!parts);
            currentIcon.sprite = categoryIcons[selected].sprite;
            currentIcon.preserveAspect = true;
            comparison.color = Parchment;
            if (parts)
            {
                quotedOrder = upgrades.LastOrder;
                currentIcon.rectTransform.anchoredPosition = new Vector2(0,-137);
                comparison.text = piece.Family + "  " + piece.Slot.ToString().Replace("Left","L. ").Replace("Right","R. ");
                previewLabel.text = string.Empty;
            }
            else
            {
                currentIcon.rectTransform.anchoredPosition = new Vector2(-178,-137);
                currentLevel.text = LevelLabel(displayedLevel);
                currentLevel.rectTransform.anchoredPosition = new Vector2(-64,-137);
                var equippedRarity = current.RarityAt(displayedLevel);
                rarity.text = equippedRarity.ToString();
                rarity.color = RarityColor(equippedRarity);
                string stat = upgrades.Stat(offer, current);
                comparison.text = !unlocked ? string.Empty :
                    upgrades.WaitMinutes(offer) > 0 ? $"Play {upgrades.WaitMinutes(offer)} min • +1 ally" :
                    !available ? "Buy your first upgrade to unlock" :
                    EffectName(offer.equipment) + "   " + (next == null ? stat : stat + "  →  " + upgrades.Stat(offer, next));
                SetPreviewLevel(available, next ?? current, next == null ? displayedLevel : displayedLevel + 1);
            }
            bool purchasable = available && (parts ? exploration.CanReceiveParts : next != null);
            buyCaption.enabled = purchasable;
            buyLabel.text = purchasable ? price.ToString() : string.Empty;
            buyIcon.sprite = purchasable ? goldIcon : lockIcon;
            buyIcon.rectTransform.anchoredPosition = new Vector2(purchasable ? 13f : 0f, 0f);
            buy.interactable = purchasable && upgrades.Coins >= price;
            if (!buying)
            {
                if (purchasable && upgrades.Coins < price) SetStatus(goldIcon, "−" + (price - upgrades.Coins));
                else SetStatus(null);
            }
        }

        private static string EffectName(MerchantUpgrades.Equipment item) => item switch
        {
            MerchantUpgrades.Equipment.Detector => "Range",
            MerchantUpgrades.Equipment.Shovel => "Dig time",
            MerchantUpgrades.Equipment.Bag => "Slots",
            MerchantUpgrades.Equipment.Boots => "Speed",
            MerchantUpgrades.Equipment.RareFinds => "Rare loot",
            _ => "Allies"
        };

        private void SetPreviewLevel(bool visible, MerchantUpgrades.Level tier, int level)
        {
            var quality = tier.RarityAt(level);
            previewLabel.text = visible ? LevelLabel(level) + "  ·  " + quality : string.Empty;
            previewLabel.color = RarityColor(quality);
        }

        private void SetStatus(Sprite icon, string quantity = null)
        {
            status.text = quantity ?? string.Empty;
            statusIcon.sprite = icon;
            statusIcon.enabled = icon != null;
            const float y = -301;
            status.rectTransform.anchoredPosition = new Vector2(35,y);
            statusIcon.rectTransform.anchoredPosition = new Vector2(quantity == null ? 0f : -50f,y);
        }

        private void Buy()
        {
            if (!open || buying || !buy.gameObject.activeSelf || (lastPurchasedCategory == selected && Time.unscaledTime - lastPurchaseAt < .24f))
                return;
            MerchantUpgrades.Offer offer = upgrades.Offers[selected];
            if (upgrades.Next(offer) == null) { BuyPart(); return; }
            buying = true;
            try
            {
                var result = upgrades.TryPurchase(offer, displayedLevel);
                if (result == MerchantUpgrades.Purchase.Success)
                {
                    lastPurchaseAt = Time.unscaledTime;
                    lastPurchasedCategory = selected;
                    int equippedLevel = upgrades.Current(offer);
                    var equipped = upgrades.Tier(offer, equippedLevel);
                    if (upgrades.Next(offer) != null) SetPreviewLevel(true, equipped, equippedLevel);
                    SetStatus(checkIcon);
                    feedbackAt = Time.unscaledTime;
                    sound.PlayOneShot(purchaseSound);
                }
                else
                {
                    Refresh();
                    if (result == MerchantUpgrades.Purchase.SaveFailed)
                        SetStatus(warningIcon);
                }
            }
            finally
            {
                buying = false;
            }
        }

        private void UpdateFeedback(float now)
        {
            float age = now - feedbackAt;
            if (feedbackAt >= 0f && age >= .62f)
            {
                feedbackAt = -10f;
                Refresh();
            }
            float t = Mathf.Clamp01(age / .62f);
            for (int i = 0; i < purchaseCoins.Length; i++)
            {
                var coin = purchaseCoins[i];
                coin.enabled = t < 1f;
                if (!coin.enabled) continue;
                coin.rectTransform.anchoredPosition = new Vector2((i - 1.5f) * 29f * t, 80f * t);
                coin.color = new Color(1f, .91f, .62f, 1f - t);
                coin.rectTransform.localScale = Vector3.one * Mathf.Lerp(.65f, 1.12f, t);
            }
        }
    }
}
