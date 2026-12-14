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
        [SerializeField] private Transform stall, interaction, showcase;
        [SerializeField] private GameObject unlockedLanterns;
        [SerializeField] private Animator vendor;
        [SerializeField] private Light sideFill;
        [SerializeField, Min(.5f)] private float reach = 2.45f;
        [SerializeField, Min(1f)] private float greetRadius = 4.5f;
        [SerializeField, Range(0, 1)] private float greetChance = .30f;
        [SerializeField, Min(0f)] private float greetCooldown = 35f;
        [SerializeField] private Vector2 alternateIdleInterval = new(12f, 25f);
        [SerializeField] private Button access, close, buy;
        [SerializeField] private Button[] categories;
        [SerializeField] private Image[] categoryIcons;
        [SerializeField] private GameObject panel;
        [SerializeField] private Canvas panelCanvas;
        [SerializeField] private TMP_Text balance, currentLevel, rarity, comparison, status, buyLabel, previewLabel;
        [SerializeField] private Image accessIcon, accessLock, currentIcon, statusIcon, buyIcon, toast, detailIcon;
        [SerializeField] private Sprite inventoryCell;
        [SerializeField] private Sprite merchantIcon, chestIcon, goldIcon, lockIcon, checkIcon, warningIcon;
        [SerializeField] private Image[] purchaseCoins;
        [SerializeField] private Renderer detectorPreview, shovelPreview, bagPreview, bootsPreview;
        [SerializeField] private AudioSource sound;
        [SerializeField] private AudioClip purchaseSound, unlockSound;

        private enum Presence { Away, Pending, Nearby }
        private Presence presence;
        private float greetAfter, alternateIdle, sampleAt, toastUntil, openedAt, feedbackAt = -10f;
        private bool open, oldHudEnabled, oldHudInput, buying;
        private Camera view;
        private Transform vendorHead;
        private Vector3 previousPosition, targetPosition;
        private Quaternion previousRotation, targetRotation;
        private float previousFov;
        private float lastPurchaseAt = -10f;
        private int lastPurchasedCategory = -1;
        private int selected, displayedLevel;
        private Renderer visiblePreview;
        private Transform visibleHolder;
        private Quaternion previewRotation;
        private Material pendingPreviewMaterial;
        private Color detailColor;
        private (TMP_Text price, Image coin, Image padlock)[] cells;
        private TMP_Text buyCaption;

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
            detailColor = detailIcon.color;
            access.image.rectTransform.sizeDelta = new Vector2(280, 142);
            access.image.type = Image.Type.Sliced;
            accessIcon.rectTransform.anchoredPosition = new Vector2(-65, 5);
            accessLock.rectTransform.anchoredPosition = new Vector2(-35, -28);
            UI.Label(access.transform, buyLabel.font, "SHOP", 42, new Vector2(142, 70), new Vector2(44, 5));
            access.onClick.AddListener(Open);
            close.onClick.AddListener(Close);
            var catalogue = (RectTransform)buy.transform.parent;
            var backdrop = UI.Picture(panel.transform, "Outside shop", null, default);
            backdrop.color = Color.clear;
            backdrop.transform.SetAsFirstSibling();
            UI.Stretch(backdrop.rectTransform);
            UI.CloseOnBackdrop(backdrop, Close);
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
            HidePreviews();
            Refresh();
        }

        private void BuildInventory(RectTransform catalogue)
        {
            catalogue.sizeDelta = new Vector2(962, 840);
            cells = new (TMP_Text, Image, Image)[categories.Length];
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
                icon.rectTransform.sizeDelta = Vector2.one * 103;
                icon.rectTransform.anchoredPosition = new Vector2(0, 4);
                UI.Label(rect, buyLabel.font, offer.english, 30, new Vector2(190, 42), new Vector2(0, 72));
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
            previewLabel.rectTransform.anchoredPosition = new Vector2(-226, 103);
            detailIcon.rectTransform.anchoredPosition = new Vector2(0, 284);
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

        private void Update()
        {
            float now = Time.unscaledTime;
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
            access.gameObject.SetActive(available && Near(reach));
            TickVendor(available, now);
        }

        private void TickVendor(bool available, float now)
        {
            if (vendor == null || !upgrades.IsUnlocked) return;
            if (!Near(greetRadius + .8f)) presence = Presence.Away;
            if (presence == Presence.Away && Near(greetRadius)) presence = Presence.Pending;
            bool visible = available && presence != Presence.Away && VendorVisible();
            vendor.enabled = visible;
            if (!visible || vendor.GetCurrentAnimatorStateInfo(0).shortNameHash != Idle) return;

            if (presence == Presence.Pending)
            {
                presence = Presence.Nearby;
                alternateIdle = Time.time + Random.Range(alternateIdleInterval.x, alternateIdleInterval.y);
                if (!upgrades.Introduced || (now >= greetAfter && Random.value < greetChance))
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
            if (open || !Near(reach) || !laboratory.CanOpenMerchant || !pause.TryOpenMenu(this))
                return;
            open = true;
            openedAt = Time.realtimeSinceStartup;
            previousPosition = view.transform.position;
            previousRotation = view.transform.rotation;
            previousFov = view.fieldOfView;
            Vector3 aim = stall.TransformPoint(new Vector3(-.32f, .51f, 1.06f));
            targetPosition = aim + stall.forward * 6.5f + Vector3.up * 2.34f;
            targetRotation = Quaternion.LookRotation(aim - targetPosition);
            oldHudEnabled = worldHud.enabled;
            oldHudInput = worldHudInput.enabled;
            worldHud.enabled = false;
            worldHudInput.enabled = false;
            laboratory.ExplorationMotor.CancelRoute();
            exploration.DismissWorldOverlays();
            joystick.CancelInput();
            access.gameObject.SetActive(false);
            toast.gameObject.SetActive(false);
            panel.SetActive(true);
            panelCanvas.enabled = true;
            // Leave the upper half of the safe area clear for the equipment preview.
            var catalogue = (RectTransform)buy.transform.parent;
            var safe = ((RectTransform)panel.transform).rect;
            float scale = Mathf.Min(1f, Mathf.Min(safe.width / catalogue.rect.width, safe.height / 1920f));
            catalogue.localScale = Vector3.one * scale;
            catalogue.anchoredPosition = new Vector2(0, 150 * scale);
            Select(0);
        }

        private void LateUpdate()
        {
            if (!open) return;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.realtimeSinceStartup - openedAt) / .32f));
            view.transform.SetPositionAndRotation(Vector3.Lerp(previousPosition, targetPosition, t),
                Quaternion.Slerp(previousRotation, targetRotation, t));
            view.fieldOfView = Mathf.Lerp(previousFov, 47f, t);
            if (visiblePreview != null)
                visibleHolder.rotation = Quaternion.AngleAxis(Mathf.Sin(Time.unscaledTime * 1.35f) * 12f,
                    Vector3.up) * previewRotation;
        }

        private void Close()
        {
            if (!open) return;
            open = false;
            panelCanvas.enabled = false;
            panel.SetActive(false);
            HidePreviews();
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
            accessIcon.sprite = unlocked ? merchantIcon : chestIcon;
            accessLock.enabled = !unlocked;
            unlockedLanterns.SetActive(unlocked);
            sideFill.intensity = unlocked ? .9f : .45f;
            if (vendor != null && vendor.gameObject.activeSelf != unlocked)
                vendor.gameObject.SetActive(unlocked);
            if (!open) return;

            for (int i = 0; i < cells.Length; i++)
            {
                var item = upgrades.Offers[i];
                var tier = upgrades.Next(item);
                bool reserved = item.equipment == MerchantUpgrades.Equipment.Command;
                bool priced = tier != null && !reserved;
                var cell = cells[i];
                categories[i].image.color = i == selected ? Color.white : new Color(.78f, .69f, .86f);
                categoryIcons[i].color = i == selected ? Gold : Parchment;
                cell.padlock.enabled = !upgrades.IsAvailable(item);
                cell.coin.enabled = priced;
                cell.price.text = reserved ? "SOON" : priced ? tier.price.ToString() : "MAX";
                cell.price.rectTransform.anchoredPosition = new Vector2(priced ? 22 : 0, -64);
                cell.price.color = priced && upgrades.Coins < tier.price ? new Color(1f, .53f, .48f) : Gold;
            }

            MerchantUpgrades.Offer offer = upgrades.Offers[selected];
            displayedLevel = upgrades.Current(offer);
            MerchantUpgrades.Level current = upgrades.Tier(offer, displayedLevel);
            MerchantUpgrades.Level next = upgrades.Next(offer);
            bool available = upgrades.IsAvailable(offer);
            currentIcon.sprite = offer.icon;
            currentLevel.text = available ? LevelLabel(displayedLevel) : offer.english;
            currentLevel.rectTransform.sizeDelta = new Vector2(available ? 148 : 300, 72);
            currentLevel.rectTransform.anchoredPosition = new Vector2(available ? -64 : 30, -119);
            var equippedRarity = current.RarityAt(displayedLevel);
            rarity.text = available ? equippedRarity.ToString() : string.Empty;
            rarity.color = RarityColor(equippedRarity);
            balance.text = upgrades.Coins.ToString();
            string stat = upgrades.Stat(offer, current);
            comparison.text = !unlocked ? "Open the guarded chest in Ossia" :
                offer.equipment == MerchantUpgrades.Equipment.Command ? "Coming soon" :
                !available ? "Buy your first upgrade to unlock" :
                next == null ? stat : stat + "   →   " + upgrades.Stat(offer, next);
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
            ShowPreview(offer, next ?? current);
        }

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
            statusIcon.rectTransform.anchoredPosition = new Vector2(quantity == null ? 0f : -50f, -243f);
        }

        private void Buy()
        {
            if (!open || buying || (lastPurchasedCategory == selected && Time.unscaledTime - lastPurchaseAt < .24f))
                return;
            buying = true;
            MerchantUpgrades.Offer offer = upgrades.Offers[selected];
            Material former = upgrades.Tier(offer, displayedLevel).material;
            try
            {
                var result = upgrades.TryPurchase(offer, displayedLevel);
                if (result == MerchantUpgrades.Purchase.Success)
                {
                    lastPurchaseAt = Time.unscaledTime;
                    lastPurchasedCategory = selected;
                    int equippedLevel = upgrades.Current(offer);
                    var equipped = upgrades.Tier(offer, equippedLevel);
                    ShowPreview(offer, equipped);
                    SetPreviewLevel(true, equipped, equippedLevel);
                    pendingPreviewMaterial = equipped.material;
                    if (visiblePreview != null && former != null) visiblePreview.sharedMaterial = former;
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
            if (pendingPreviewMaterial != null && age >= .16f)
            {
                if (visiblePreview != null) visiblePreview.sharedMaterial = pendingPreviewMaterial;
                pendingPreviewMaterial = null;
            }

            if (feedbackAt >= 0f && age >= .62f)
            {
                feedbackAt = -10f;
                Refresh();
            }
            float t = Mathf.Clamp01(age / .62f);
            detailIcon.color = Color.Lerp(Gold, detailColor, t);
            balance.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * .18f);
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

        private void ShowPreview(MerchantUpgrades.Offer offer, MerchantUpgrades.Level tier)
        {
            HidePreviews();
            visiblePreview = offer.equipment switch
            {
                MerchantUpgrades.Equipment.Detector => detectorPreview,
                MerchantUpgrades.Equipment.Shovel => shovelPreview,
                MerchantUpgrades.Equipment.Bag => bagPreview,
                MerchantUpgrades.Equipment.Boots => bootsPreview,
                _ => null
            };
            detailIcon.sprite = offer.icon;
            detailIcon.enabled = visiblePreview == null;
            if (visiblePreview == null) return;
            visibleHolder = visiblePreview.transform;
            while (visibleHolder.parent != showcase) visibleHolder = visibleHolder.parent;
            visibleHolder.gameObject.SetActive(true);
            previewRotation = visibleHolder.rotation;
            if (tier.material != null) visiblePreview.sharedMaterial = tier.material;
        }

        private void HidePreviews()
        {
            if (visibleHolder != null)
            {
                visibleHolder.rotation = previewRotation;
                visibleHolder.gameObject.SetActive(false);
                visibleHolder = null;
            }
            pendingPreviewMaterial = null;
            visiblePreview = null;
        }
    }
}
