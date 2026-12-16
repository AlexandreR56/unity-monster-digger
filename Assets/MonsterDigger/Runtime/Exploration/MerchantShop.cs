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
        private Renderer labRoof;
        private Vector3 shopTop, labTop;
        private Vector3 previousPosition, targetPosition;
        private Quaternion previousRotation, targetRotation;
        private float previousFov;
        private float lastPurchaseAt = -10f;
        private int lastPurchasedCategory = -1;
        private int selected, displayedLevel;
        private const float ShopFov = 36f;
        private bool waitForExit;
        private RectTransform wallet;
        private Transform walletParent;
        private int walletIndex;
        private readonly List<Renderer> hiddenParty = new();
        private (TMP_Text price, Image coin, Image padlock)[] cells;
        private TMP_Text buyCaption;
        private TMP_Text[] titles;
        private BodyPartDefinition[] stock;
        private Button epic, legendary;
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

        private void Start()
        {
            view = exploration.View;
            shopSign = stall.Find("Sign");
            labSign = Instantiate(shopSign, stall);
            labSign.name = "Lab sign";
            labRoof = laboratory.LaboratoryRoof;
            shopTop = RoofTop(stall.Find("Stall").GetComponentInChildren<MeshRenderer>());
            labTop = RoofTop(labRoof);
            BuildSign(shopSign, "SHOP");
            BuildSign(labSign, "LABO");
            wallet = worldHud.GetComponent<ExplorationHud>().Wallet;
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
            if (vendor != null)
            {
                vendorHead = vendor.GetBoneTransform(HumanBodyBones.Head);
                vendor.applyRootMotion = false;
                vendor.enabled = false;
            }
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

        private void BuildInventory(RectTransform catalogue)
        {
            catalogue.sizeDelta = new Vector2(962, 840);
            cells = new (TMP_Text, Image, Image)[categories.Length];
            titles = new TMP_Text[categories.Length];
            stock = new BodyPartDefinition[categories.Length];
            epic = PartButton(catalogue, PartRarity.Epic, -188, MerchantUpgrades.EpicPrice);
            legendary = PartButton(catalogue, PartRarity.Legendary, 188, MerchantUpgrades.LegendaryPrice);
            for (int i = 0; i < categories.Length; i++)
            {
                int index = i;
                var button = categories[i];
                var rect = (RectTransform)button.transform;
                rect.sizeDelta = Vector2.one * 212;
                rect.anchoredPosition = new Vector2((i % 3 - 1) * 239, 265 - i / 3 * 228);
                button.image.sprite = inventoryCell;
                button.image.type = Image.Type.Sliced;
                button.image.preserveAspect = false;
                button.onClick.AddListener(() => Select(index));

                var offer = upgrades.Offers[i];
                var icon = categoryIcons[i];
                icon.sprite = offer.icon;
                icon.preserveAspect = true;
                icon.rectTransform.sizeDelta = Vector2.one * 103;
                icon.rectTransform.anchoredPosition = new Vector2(0, 4);
                titles[i] = UI.Label(rect, buyLabel.font, offer.english, 30, new Vector2(190, 42), new Vector2(0, 72));
                cells[i].coin = UI.Picture(rect, "Gold", goldIcon, Vector2.one * 39, new Vector2(-41, -64));
                cells[i].price = UI.Label(rect, buyLabel.font, "Price", 39, new Vector2(120, 50), new Vector2(22, -64));
                cells[i].padlock = UI.Picture(rect, "Locked", lockIcon, Vector2.one * 46, new Vector2(72, -12));
            }

            currentIcon.rectTransform.anchoredPosition = new Vector2(-178, -119);
            rarity.rectTransform.anchoredPosition = new Vector2(147, -119);
            comparison.rectTransform.anchoredPosition = new Vector2(0, -184);
            comparison.fontSize = 41;
            status.rectTransform.anchoredPosition = new Vector2(35, -243);
            buy.image.rectTransform.anchoredPosition = new Vector2(0, -330);
            buyLabel.rectTransform.anchoredPosition = new Vector2(103, 0);
            buyCaption = UI.Label(buy.transform, buyLabel.font, "BUY", 46, new Vector2(140, 80), new Vector2(-93, 0));
            previewLabel.rectTransform.SetParent(catalogue, false);
            previewLabel.rectTransform.anchorMin = previewLabel.rectTransform.anchorMax = new Vector2(.5f, 1);
            previewLabel.rectTransform.anchoredPosition = new Vector2(-330, 49);
            previewLabel.rectTransform.sizeDelta = new Vector2(290, 72);
        }

        private Button PartButton(RectTransform parent, PartRarity quality, float x, int cost)
        {
            var face = UI.Picture(parent,quality.ToString(),buy.image.sprite,new Vector2(353,140),new Vector2(x,-315));
            face.type = Image.Type.Sliced;
            face.preserveAspect = false;
            face.raycastTarget = true;
            face.color = quality == PartRarity.Epic ? new Color(.73f,.37f,1) : new Color(1,.68f,.19f);
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.gameObject.AddComponent<ButtonPressBounce>();
            button.onClick.AddListener(() => BuyPart(quality));
            UI.Label(face.transform,buyLabel.font,quality.ToString().ToUpperInvariant(),39,new Vector2(316,55),new Vector2(0,30));
            UI.Picture(face.transform,"Gold",goldIcon,Vector2.one*56,new Vector2(-58,-26));
            UI.Label(face.transform,buyLabel.font,cost.ToString(),44,new Vector2(120,58),new Vector2(32,-26));
            return button;
        }

        private void RotatePart(int index)
        {
            var previous = stock[index];
            int count = 0;
            foreach (var part in exploration.AnatomyCatalog)
                if (part != null && part != previous && part.Rarity == PartRarity.Common &&
                    part.Slot == PartSlots[index] && Random.Range(0, ++count) == 0)
                    stock[index] = part;
        }

        private void BuyPart(PartRarity quality)
        {
            if (!open || buying || !epic.gameObject.activeSelf || Time.unscaledTime - lastPurchaseAt < .62f) return;
            buying = true;
            try
            {
                var result = upgrades.BuyPart(upgrades.Offers[selected], stock[selected], quality, quotedOrder);
                if (result != MerchantUpgrades.Purchase.Success)
                {
                    Refresh();
                    SetStatus(warningIcon);
                    return;
                }
                lastPurchaseAt = feedbackAt = Time.unscaledTime;
                lastPurchasedCategory = selected;
                epic.interactable = legendary.interactable = false;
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
            if (!isActiveAndEnabled || open || !pause.CanOpenMenu || !laboratory.CanOpenMerchant) return false;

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
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
                else
                {
                    if (Time.realtimeSinceStartup - openedAt >= .32f && now >= sampleAt)
                    {
                        sampleAt = now + .12f;
                        TickVendor(true, now);
                    }
                    UpdateFeedback(now);
                }
                return;
            }

            if (now < sampleAt) return;
            sampleAt = now + .12f;
            bool available = pause.CanOpenMenu && laboratory.CanOpenMerchant;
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
            if (!Near(greetRadius + .8f)) presence = Presence.Away;
            if (presence == Presence.Away && Near(greetRadius)) presence = Presence.Pending;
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
            upgrades.DeliverPaidPart();
            open = true;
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
            float lower = catalogue.TransformPoint(new Vector3(0, catalogue.rect.yMax, 0)).y / Screen.height;
            float upper = wallet.TransformPoint(new Vector3(0, wallet.rect.yMin, 0)).y / Screen.height;
            float tangent = Mathf.Tan(ShopFov * .5f * Mathf.Deg2Rad);
            float bottomAngle = Mathf.Atan((2f * lower - 1f) * tangent);
            float topAngle = Mathf.Atan((2f * Mathf.Max(upper, lower + .22f) - 1f) * tangent);
            const float halfHeight = 1.53f;
            float distance = halfHeight / Mathf.Tan((topAngle - bottomAngle) * .5f);
            targetPosition = vendor.transform.position + Vector3.up * halfHeight + stall.forward * distance;
            targetRotation = Quaternion.LookRotation(-stall.forward) *
                Quaternion.Euler((topAngle + bottomAngle) * .5f * Mathf.Rad2Deg, 0f, 0f);
        }

        private void LateUpdate()
        {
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
            shopSign.SetPositionAndRotation(shopTop + clearance, cameraTransform.rotation);
            bool showLab = !open && labRoof.enabled && labRoof.gameObject.activeInHierarchy;
            if (labSign.gameObject.activeSelf != showLab) labSign.gameObject.SetActive(showLab);
            if (showLab) labSign.SetPositionAndRotation(labTop + cameraTransform.up * .26f, cameraTransform.rotation);
        }

        private void Close()
        {
            if (!open) return;
            open = false;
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
        }

        private void Refresh()
        {
            bool unlocked = upgrades.IsUnlocked;
            unlockedLanterns.SetActive(unlocked);
            sideFill.intensity = unlocked ? .9f : .45f;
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
                titles[i].text = part ? "PART" : item.english;
                categoryIcons[i].sprite = part ? stock[i].Icon : item.icon;
                var cell = cells[i];
                categories[i].image.color = i == selected ? Color.white : new Color(.78f, .69f, .86f);
                categoryIcons[i].color = i == selected ? Gold : Parchment;
                if (part)
                {
                    categoryIcons[i].color = Color.white;
                    cell.padlock.enabled = false;
                    cell.coin.enabled = true;
                    cell.price.rectTransform.anchoredPosition = new Vector2(22,-64);
                    cell.price.text = "50+";
                    cell.price.color = Gold;
                    continue;
                }
                cell.padlock.enabled = !upgrades.IsAvailable(item);
                cell.coin.enabled = priced;
                cell.price.text = reserved ? wait + " min" : priced ? tier.price.ToString() : "MAX";
                cell.price.rectTransform.anchoredPosition = new Vector2(priced ? 22 : 0, -64);
                cell.price.color = priced && upgrades.Coins < tier.price ? new Color(1f, .53f, .48f) : Gold;
            }

            MerchantUpgrades.Offer offer = upgrades.Offers[selected];
            displayedLevel = upgrades.Current(offer);
            MerchantUpgrades.Level current = upgrades.Tier(offer, displayedLevel);
            MerchantUpgrades.Level next = upgrades.Next(offer);
            bool available = upgrades.IsAvailable(offer);
            bool parts = next == null && stock[selected] != null;
            buy.gameObject.SetActive(!parts);
            epic.gameObject.SetActive(parts);
            legendary.gameObject.SetActive(parts);
            currentLevel.gameObject.SetActive(!parts);
            rarity.gameObject.SetActive(!parts);
            comparison.color = Parchment;
            comparison.rectTransform.anchoredPosition = new Vector2(0,parts ? -127 : -184);
            if (parts)
            {
                var piece = stock[selected];
                quotedOrder = upgrades.LastOrder;
                currentIcon.sprite = piece.Icon;
                currentIcon.preserveAspect = true;
                currentIcon.rectTransform.anchoredPosition = new Vector2(-292,-126);
                comparison.text = piece.Family + "  " + piece.Slot.ToString().Replace("Left","L. ").Replace("Right","R. ");
                comparison.enableAutoSizing = true;
                comparison.fontSizeMax = 36;
                comparison.fontSizeMin = 22;
                previewLabel.text = string.Empty;
                bool canBuy = available && exploration.CanReceiveParts;
                epic.interactable = canBuy && upgrades.Coins >= MerchantUpgrades.EpicPrice;
                legendary.interactable = canBuy && upgrades.Coins >= MerchantUpgrades.LegendaryPrice;
                if (!buying)
                {
                    if (upgrades.Coins < MerchantUpgrades.EpicPrice)
                        SetStatus(goldIcon, "−" + (MerchantUpgrades.EpicPrice-upgrades.Coins));
                    else SetStatus(null);
                }
                return;
            }
            currentIcon.rectTransform.anchoredPosition = new Vector2(-178,-119);
            currentIcon.sprite = offer.icon;
            currentIcon.preserveAspect = true;
            currentLevel.text = available ? LevelLabel(displayedLevel) : offer.english;
            currentLevel.rectTransform.sizeDelta = new Vector2(available ? 148 : 300, 72);
            currentLevel.rectTransform.anchoredPosition = new Vector2(available ? -64 : 30, -119);
            var equippedRarity = current.RarityAt(displayedLevel);
            rarity.text = available ? equippedRarity.ToString() : string.Empty;
            rarity.color = RarityColor(equippedRarity);
            string stat = upgrades.Stat(offer, current);
            comparison.text = !unlocked ? "Open the guarded chest in Ossia" :
                upgrades.WaitMinutes(offer) > 0 ? $"Play {upgrades.WaitMinutes(offer)} min • +1 ally" :
                !available ? "Buy your first upgrade to unlock" :
                EffectName(offer.equipment) + "   " + (next == null ? stat : stat + "  →  " + upgrades.Stat(offer, next));
            comparison.enableAutoSizing = true;
            comparison.fontSizeMin = 22;
            comparison.fontSizeMax = 36;
            bool purchasable = available && next != null;
            buyCaption.enabled = purchasable;
            buyLabel.text = purchasable ? next.price.ToString() : string.Empty;
            buyIcon.sprite = !available ? lockIcon : next == null ? checkIcon : goldIcon;
            buyIcon.rectTransform.anchoredPosition = new Vector2(purchasable ? 13f : 0f, 0f);
            buy.interactable = purchasable && upgrades.Coins >= next.price;
            if (!buying)
            {
                if (purchasable && upgrades.Coins < next.price)
                    SetStatus(goldIcon, "−" + (next.price - upgrades.Coins));
                else
                    SetStatus(null);
            }

            SetPreviewLevel(available, next ?? current, next == null ? displayedLevel : displayedLevel + 1);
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
            float y = epic.gameObject.activeSelf ? -201 : -243;
            status.rectTransform.anchoredPosition = new Vector2(35,y);
            statusIcon.rectTransform.anchoredPosition = new Vector2(quantity == null ? 0f : -50f,y);
        }

        private void Buy()
        {
            if (!open || buying || !buy.gameObject.activeSelf || (lastPurchasedCategory == selected && Time.unscaledTime - lastPurchaseAt < .24f))
                return;
            buying = true;
            MerchantUpgrades.Offer offer = upgrades.Offers[selected];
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
