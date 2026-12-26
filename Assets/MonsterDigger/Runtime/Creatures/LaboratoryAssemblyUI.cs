using System.Collections.Generic;
using Brototo.Gameplay;
using MonsterDigger.Exploration;
using TMPro;
using static MonsterDigger.WorldMap.WorldMapUi;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterDigger.Creatures
{
    public sealed class LaboratoryAssemblyUI : MonoBehaviour
    {
        [SerializeField] private LaboratoryController laboratory;
        [SerializeField] private LaboratoryTable table;
        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private EconomyState economy;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform worldMarkers;
        [SerializeField] private LaboratorySlotVisuals slotVisuals;
        [SerializeField] private Button back, previous, next, revive;
        [SerializeField] private Button[] tabs, slots;
        [SerializeField] private LaboratoryPartCard[] cards;
        [SerializeField] private Image dragIcon;
        [SerializeField] private TMP_Text coins;
        [SerializeField] private LaboratoryGauge power, speed, health;
        [SerializeField] private Image[] tabSelection;
        [SerializeField] private CanvasGroup reviveFace;
        [SerializeField, Range(.04f, .2f)] private float snapRadius = .125f;

        internal Sprite AdIcon => video;
        internal Sprite ReviveSprite => revive.image.sprite;
        internal Sprite PageArrow(bool forward) =>
            (forward ? next : previous).transform.Find("Icon").GetComponent<Image>().sprite;
        [SerializeField] private Sprite bagCell, closeIcon, hand, video;
        private RectTransform powerPlate;
        private float powerPunch;
        private TMP_Text forceText;
        private Image pointer, readyLight;
        private readonly List<BodyPartDefinition> choices = new();
        private sealed class SupplyCard
        {
            public Button button;
            public Image rim, icon, video;
            public TMP_Text label;
            public BodyPartDefinition offer, granted;
            public float revealUntil;
        }
        private readonly SupplyCard[] supplies = { new(), new() };
        private int lastSecond;
        private Vector3 readyScale;
        private bool firstBuild;
        private Transform buildTarget;
        private const float TabAnchorY = .91f;
        private const float TabSize = 170f;
        private const int CardColumns = 4;
        private const float CardSize = 188f;
        private const float RevivePulse = .095f;
        private float inventoryHeight;

        private void Layout()
        {
            var font = revive.GetComponentInChildren<TMP_Text>(true).font;
            var lower = (RectTransform)power.transform.parent;
            lower.anchorMin = Vector2.zero;
            lower.anchorMax = new Vector2(1f, .375f);
            lower.anchoredPosition = new Vector2(1.7150269f, -39.35022f);
            lower.sizeDelta = new Vector2(115.969894f, 78.69956f);

            foreach (var gauge in new[] { power, speed, health }) gauge.gameObject.SetActive(false);
            var plate = Picture(worldMarkers, "Assembly power", bagCell, new Vector2(260, 104));
            plate.type = Image.Type.Sliced;
            plate.preserveAspect = false;
            plate.color = new Color(0f, 0f, 0f, .5f);
            powerPlate = plate.rectTransform;
            powerPlate.pivot = new Vector2(.5f, 1f);
            var sword = power.transform.Find("Power icon").GetComponent<Image>().sprite;
            PowerIcon(powerPlate, sword, 94, new Vector2(-61, 0));
            forceText = Label(powerPlate, font, "0", 69, new Vector2(140, 90), new Vector2(46, 0));
            forceText.color = Gold;
            OutlineProgress(forceText);
            var exit = (RectTransform)back.transform;
            exit.anchorMin = exit.anchorMax = Vector2.one;
            exit.anchoredPosition = new Vector2(-102, -104);
            exit.sizeDelta = Vector2.one * 180f;
            var cross = exit.Find("Icon").GetComponent<Image>();
            cross.sprite = closeIcon;
            cross.rectTransform.sizeDelta = exit.sizeDelta * .58f;
            for (int i = 0; i < tabs.Length; i++)
            {
                var tabRect = (RectTransform)tabs[i].transform;
                tabRect.anchorMin = tabRect.anchorMax = new Vector2(.14f + .24f * i, TabAnchorY);
                // Mirror the two offsets from the Play Mode layout.
                float offset = i switch { 0 => 61f, 1 => -55f, 2 => 55f, _ => -61f };
                tabRect.anchoredPosition = new Vector2(offset, 0);
                tabRect.sizeDelta = Vector2.one * TabSize;
                ((RectTransform)tabRect.Find("Icon")).sizeDelta = Vector2.one * 133;
            }
            // Main stores one row. Clone it before Layout adds the runtime art to each card.
            if (cards.Length == CardColumns)
            {
                System.Array.Resize(ref cards, CardColumns * 2);
                for (int i = CardColumns; i < cards.Length; i++)
                {
                    cards[i] = Instantiate(cards[i - CardColumns], lower, false);
                    cards[i].name = $"Part {i + 1}";
                }
            }
            for (int i = 0; i < cards.Length; i++)
            {
                var card = (RectTransform)cards[i].transform;
                card.anchorMin = card.anchorMax = new Vector2(.2375f + .175f * (i % CardColumns), TabAnchorY);
                cards[i].Layout(bagCell, CardSize);
            }
            foreach (var button in new[] {previous,next})
            {
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(button == previous ? .105f : .895f, TabAnchorY);
                // Press feedback restores the scale captured in Awake when a page button hides.
                // Keep both touch targets full size regardless of activation order.
                rect.localScale = Vector3.one;
                rect.sizeDelta = Vector2.one * 114f;
                button.targetGraphic.color = new Color(1f,.77f,.38f);
                var icon = (RectTransform)rect.Find("Icon");
                icon.localScale = Vector3.one;
                icon.sizeDelta = Vector2.one * 84f;
            }
            var face = (RectTransform)revive.transform;
            face.sizeDelta = new Vector2(744, 174.8f);
            face.anchoredPosition = new Vector2(0, 112);
            face.localScale = Vector3.one;
            readyScale = face.localScale;
            PositionCards(face);
            var caption = revive.GetComponentInChildren<TMP_Text>(true);
            caption.rectTransform.SetParent(face,false);
            caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = Vector2.one*.5f;
            caption.rectTransform.pivot = Vector2.one*.5f;
            caption.rectTransform.localScale = Vector3.one;
            caption.rectTransform.anchoredPosition = new Vector2(2, -11);
            caption.rectTransform.sizeDelta = new Vector2(340,92);
            caption.margin = Vector4.zero;
            caption.fontSize = 63;
            caption.alignment = TextAlignmentOptions.Center;
            caption.fontMaterial.EnableKeyword("OUTLINE_ON");
            OutlineProgress(caption);
            var bolt = face.Find("Revive lightning").GetComponent<Image>();
            bolt.rectTransform.sizeDelta = Vector2.one * 71;
            bolt.rectTransform.anchoredPosition = new Vector2(-170, -16);
            Picture(face, "Revive lightning (1)", bolt.sprite, bolt.rectTransform.sizeDelta, new Vector2(181, -16));
            readyLight = Picture(face,"Charge",bagCell,new Vector2(583,83));
            readyLight.type = Image.Type.Sliced;
            readyLight.preserveAspect = false;
            readyLight.transform.SetSiblingIndex(1);

            for (int i = 0; i < supplies.Length; i++)
            {
                int index = i;
                var card = supplies[i];
                var tray = Picture(back.transform.parent,"Spare part",bagCell,new Vector2(166,230));
                tray.rectTransform.anchorMin = tray.rectTransform.anchorMax = new Vector2(0,.5f);
                tray.type = Image.Type.Sliced;
                tray.preserveAspect = false;
                tray.raycastTarget = true;
                tray.color = new Color(.17f,.09f,.23f,.95f);
                card.button = tray.gameObject.AddComponent<Button>();
                card.button.targetGraphic = tray;
                card.button.transition = Selectable.Transition.None;
                card.button.onClick.AddListener(() => Claim(index));
                tray.gameObject.AddComponent<ButtonPressBounce>();
                card.rim = Picture(tray.transform,"Reward slot",bagCell,Vector2.one*123,new Vector2(0,4));
                card.rim.type = Image.Type.Sliced;
                var inset = Picture(card.rim.transform,"Background",bagCell,Vector2.one*105);
                inset.type = Image.Type.Sliced;
                inset.color = new Color32(248,248,248,255);
                card.icon = Picture(card.rim.transform,"Supply",null,Vector2.one*105);
                OutlinePart(card.icon);
                var epic = Label(tray.transform,font,"EPIC",34,new Vector2(151,46),new Vector2(0,84));
                epic.color = Gold;
                OutlineProgress(epic);
                card.video = Picture(tray.transform,"Video",video,Vector2.one*52,new Vector2(0,-62));
                card.label = Label(tray.transform,font,"",32,new Vector2(145,48),new Vector2(0,-61));
                OutlineProgress(card.label);
                tray.gameObject.SetActive(false);
            }
            pointer = TutorialHand(transform, hand, 124f);
            pointer.gameObject.SetActive(false);
        }

        private void PositionCards(RectTransform face)
        {
            float height = ((RectTransform)face.parent).rect.height;
            if (height == inventoryHeight) return;
            inventoryHeight = height;

            // Keep both rows clear of the button even at the peak of its pulse.
            const float gap = 12f;
            float top = height * TabAnchorY - TabSize * .5f - gap;
            float buttonTop = height * face.anchorMax.y + face.anchoredPosition.y +
                face.rect.height * (1f - face.pivot.y) * (1f + RevivePulse);
            float size = Mathf.Clamp((top - buttonTop - 2f * gap) * .5f, 1f, CardSize);
            float firstRow = TabSize * .5f + gap + size * .5f;
            float stride = size + gap;
            for (int i = 0; i < cards.Length; i++)
            {
                var rect = (RectTransform)cards[i].transform;
                rect.anchoredPosition = Vector2.down * (firstRow + (i / CardColumns) * stride);
                rect.localScale = Vector3.one * (size / CardSize);
            }
            var arrowOffset = Vector2.down * (firstRow + stride * .5f);
            ((RectTransform)previous.transform).anchoredPosition = arrowOffset;
            ((RectTransform)next.transform).anchoredPosition = arrowOffset;
        }

        private void Claim(int index)
        {
            var card = supplies[index];
            if (!group.interactable || !card.button.interactable || card.offer == null) return;
            var offer = card.offer;
            laboratory.WatchForSupply(index, () => FinishSupply(index, offer));
            RefreshSupply();
        }

        private void FinishSupply(int index, BodyPartDefinition offer)
        {
            var part = exploration.ClaimSupply(index, offer);
            if (part == null || !isActiveAndEnabled) return;
            var card = supplies[index];
            card.granted = part;
            card.revealUntil = Time.unscaledTime + 2.4f;
            SelectTab(Category(part.Slot));
            RefreshSupply();
        }

        private bool supplyOffered;

        private void RefreshSupply()
        {
            exploration.SupplyOptions(choices);
            // Give the remaining missing slot to the card that can be used now.
            int first = exploration.SupplySeconds(0) <= exploration.SupplySeconds(1) ? 0 : 1;
            for (int n = 0; n < supplies.Length; n++)
            {
                int index = (first + n) % supplies.Length;
                var card = supplies[index];
                int seconds = exploration.SupplySeconds(index);
                bool showing = card.granted != null && Time.unscaledTime < card.revealUntil;
                card.offer = choices.Count > 0 ? choices[0] : null;
                if (card.offer != null) choices.RemoveAll(p => p.Slot == card.offer.Slot);
                var part = showing ? card.granted : card.offer;
                card.button.gameObject.SetActive(part != null);
                card.button.interactable = part != null && !showing && seconds == 0 && laboratory.AdReady && exploration.CanReceiveParts;
                if (part == null) continue;
                bool offer = !showing && seconds == 0;
                if (offer && !supplyOffered && group.interactable)
                {
                    supplyOffered = true;
                    exploration.Analytics?.Offer("laboratory_parts", card.button.interactable);
                }
                bool unavailable = offer && !card.button.interactable;
                card.video.enabled = offer;
                card.video.color = unavailable ? Color.gray : Gold;
                card.video.rectTransform.anchoredPosition = new Vector2(unavailable ? -43 : 0,-81);
                card.label.rectTransform.anchoredPosition = new Vector2(unavailable ? 24 : 0,-81);
                card.label.fontSize = unavailable ? 25 : 34;
                card.label.text = showing ? "+1" : seconds > 0 ? $"{seconds/60:00}:{seconds%60:00}" :
                    unavailable ? "NO AD" : "";
                card.rim.color = Gold;
                card.icon.sprite = part.Icon;
                card.icon.color = showing || card.button.interactable ? Color.white : new Color(1,1,1,.62f);
            }
            bool pair = supplies[0].button.gameObject.activeSelf && supplies[1].button.gameObject.activeSelf;
            for (int i = 0; i < supplies.Length; i++)
                ((RectTransform)supplies[i].button.transform).anchoredPosition = new Vector2(97, pair ? 123-i*246 : 0);
        }

        private int FirstBuildCategory()
        {
            var inventory = exploration.Anatomy;
            int stock = inventory.FreeSlots();
            int equipped = 0;
            int available = 0;
            for (int slot = 0; slot < BodyPartInventory.SlotCount; slot++)
            {
                int category = 1 << Category((AnatomicalSlot)slot);
                if (inventory.At(slot) != null)
                    equipped |= category;
                else if (inventory.Unlimited || (stock & (1 << slot)) != 0)
                    available |= category;
            }

            // Follow the tabs left to right, using one limb per category before suggesting a pair.
            int needed = available & ~equipped;
            if (needed == 0) needed = available;
            for (int i = 0; i < tabs.Length; i++)
                if ((needed & (1 << i)) != 0) return i;
            return -1;
        }

        private Transform FirstBuildTarget()
        {
            if (revive.interactable) return revive.transform;
            int category = FirstBuildCategory();
            if (category < 0) return null;
            if (category != tab) return tabs[category].transform;

            var inventory = exploration.Anatomy;
            foreach (var card in cards)
                if (card.gameObject.activeSelf && card.Available && inventory.At((int)card.Part.Slot) == null)
                    return card.transform;

            // The player can browse past the usable piece or restore a partially built monster.
            for (int i = 0; i < filtered.Count; i++)
            {
                var part = filtered[i];
                if (inventory.At((int)part.Slot) != null) continue;
                if (inventory.Unlimited || inventory.Available(part) > 0)
                    return i < page * cards.Length ? previous.transform : next.transform;
            }
            return null;
        }

        private void Guide()
        {
            if (!firstBuild || !group.interactable || dragged != null)
            {
                if (pointer.gameObject.activeSelf) pointer.gameObject.SetActive(false);
                return;
            }
            Transform target = buildTarget;
            if (!target)
                foreach (var card in supplies)
                    if (card.button.interactable && card.button.gameObject.activeSelf)
                    {
                        target = card.button.transform;
                        break;
                    }
            if (!target || !target.gameObject.activeInHierarchy)
            {
                pointer.gameObject.SetActive(false);
                return;
            }
            float t = Mathf.Repeat(Time.unscaledTime*.64f,1);
            // Keep the tap cue attached to the control as the button pulses or the safe area changes.
            if (pointer.transform.parent != target) pointer.transform.SetParent(target,false);
            float press = Mathf.Pow(Mathf.Max(0,Mathf.Sin(Time.unscaledTime*6)),3);
            pointer.rectTransform.anchoredPosition = new Vector2(revive.interactable ? 180 : 39, -48 + press*26);
            pointer.transform.localScale = Vector3.one * (1-.18f*Mathf.Sin(t*Mathf.PI));
            pointer.color = new Color(1,1,1,Mathf.Clamp01((1-t)*8));
            pointer.gameObject.SetActive(true);
        }

        private readonly List<BodyPartDefinition> filtered = new();
        private readonly Rect[] screenSlots = new Rect[BodyPartInventory.SlotCount];
        private readonly bool[] inView = new bool[BodyPartInventory.SlotCount];
        private Camera view;
        private Matrix4x4 lastCameraMatrix;
        private Vector2Int lastScreenSize;
        private int tab, page;
        private int dragPointer;
        private BodyPartDefinition dragged;
        private int snappedSlot = -1;
        private bool showingUnlimited;
        private TMP_Text revivalPower;
        private CanvasGroup revivalPowerGroup;
        private Canvas revivalPowerCanvas;
        private (int Power, int Speed, int Health, int Count) stats;
        internal bool Dragging => dragged != null;

        private void Awake()
        {
            Layout();
            back.onClick.AddListener(laboratory.Leave);
            if (revive != null)
                revive.onClick.AddListener(laboratory.Revive);
            previous.onClick.AddListener(() => SwitchPage(-1));
            next.onClick.AddListener(() => SwitchPage(1));
            for (int i = 0; i < tabs.Length; i++)
            {
                int category = i;
                tabs[i].onClick.AddListener(() => SelectTab(category));
            }
            for (int i = 0; i < slots.Length; i++)
            {
                int slot = i;
                slots[i].onClick.AddListener(() => Commit(slot, null));
            }
        }

        internal void Show(Camera renderingCamera)
        {
            supplyOffered = false;
            view = renderingCamera;
            lastScreenSize = default;
            gameObject.SetActive(true);
            Fade(0, false);
            firstBuild = exploration.Monsters.Count == 0 && exploration.Fallen.Count == 0;
            SelectTab(0);
            coins.transform.parent.parent.gameObject.SetActive(false);
            var exit = (RectTransform)back.transform;
            if (exit.parent.Find("Laboratory title") is RectTransform ribbon)
            {
                ribbon.anchoredPosition = new Vector2(0, -108);
                ribbon.localScale = Vector3.one;
                ribbon.sizeDelta = new Vector2(690,194);
                var title = ribbon.GetComponentInChildren<TMP_Text>(true);
                title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(.5f,.5f);
                title.rectTransform.pivot = new Vector2(.5f,.5f);
                title.rectTransform.anchoredPosition = new Vector2(0,-4);
                title.margin = Vector4.zero;
                title.rectTransform.localScale = Vector3.one;
                title.rectTransform.sizeDelta = new Vector2(457,88);
                title.enableAutoSizing = true;
                title.fontSizeMin = 29;
                title.fontSizeMax = 58;
                title.alignment = TextAlignmentOptions.Center;
            }
            exit.SetAsLastSibling();
            exit.localScale = Vector3.one;
        }

        internal void Fade(float opacity, bool interactable)
        {
            group.alpha = opacity;
            group.interactable = group.blocksRaycasts = interactable;
            slotVisuals.SetOpacity(opacity);
            if (!interactable && dragged != null)
                CancelDrag();
        }

        internal void PrepareRevivalPower(int value)
        {
            if (revivalPower == null)
            {
                var overlay = new GameObject("Revival overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                overlay.transform.SetParent(transform.parent, false);
                revivalPowerCanvas = overlay.GetComponent<Canvas>();
                revivalPowerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                revivalPowerCanvas.sortingOrder = GetComponent<Canvas>().sortingOrder + 1;
                var scaler = overlay.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = GetComponent<CanvasScaler>().referenceResolution;
                var root = new GameObject("Revived monster power", typeof(RectTransform), typeof(CanvasGroup));
                var rect = (RectTransform)root.transform;
                rect.SetParent(overlay.transform, false);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .32f);
                rect.sizeDelta = new Vector2(300f, 116f);
                var plate = root.AddComponent<Image>();
                plate.sprite = bagCell;
                plate.type = Image.Type.Sliced;
                plate.color = new Color(0,0,0,.84f);
                plate.raycastTarget = false;
                revivalPowerGroup = root.GetComponent<CanvasGroup>();
                revivalPowerGroup.ignoreParentGroups = true;
                revivalPowerGroup.blocksRaycasts = revivalPowerGroup.interactable = false;
                var sword = power.transform.Find("Power icon").GetComponent<Image>().sprite;
                PowerIcon(rect, sword, 108, new Vector2(-70, 0));
                var valueLabel = new GameObject("Power value", typeof(RectTransform), typeof(TextMeshProUGUI));
                var valueRect = (RectTransform)valueLabel.transform;
                valueRect.SetParent(rect, false);
                valueRect.anchoredPosition = new Vector2(53f, 0f);
                valueRect.sizeDelta = new Vector2(156f, 110f);
                revivalPower = valueLabel.GetComponent<TextMeshProUGUI>();
                var style = revive.GetComponentInChildren<TMP_Text>();
                revivalPower.font = style.font;
                revivalPower.fontSharedMaterial = style.fontSharedMaterial;
                revivalPower.fontSize = 103f;
                revivalPower.outlineWidth = .30f;
                revivalPower.alignment = TextAlignmentOptions.Center;
                revivalPower.color = new Color(1f, .85f, .46f);
                revivalPower.raycastTarget = false;
            }
            revivalPower.SetText("{0}", value);
            ShowRevivalPower(0f);
        }

        internal void ShowRevivalPower(float visibility)
        {
            if (revivalPowerGroup != null)
            {
                revivalPowerCanvas.enabled = visibility > .001f;
                revivalPowerGroup.alpha = visibility;
                revivalPowerGroup.transform.localScale = Vector3.one * (Mathf.Lerp(.68f, 1.18f, visibility) + .27f * Mathf.Sin(visibility * Mathf.PI));
            }
        }

        private void OnEnable() => exploration.InventoryChanged += Refresh;

        private void OnDisable()
        {
            exploration.InventoryChanged -= Refresh;
            powerPunch = 0f;
            powerPlate.localScale = Vector3.one;
            ShowRevivalPower(0f);
            CancelDrag();
        }

        private void OnDestroy()
        {
            if (revivalPowerCanvas != null)
                Destroy(revivalPowerCanvas.gameObject);
        }

        private void Update()
        {
            if (group.interactable && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                laboratory.Leave();
            bool lit = group.interactable && revive.interactable;
            float pulse = lit ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(Time.time*6)),3) : 0;
            PositionCards((RectTransform)revive.transform);
            if (powerPunch > 0f)
            {
                powerPunch = Mathf.Max(0f, powerPunch - Time.deltaTime / .24f);
                float bounce = Mathf.Sin((1f - powerPunch) * Mathf.PI * 2f) * powerPunch;
                powerPlate.localScale = Vector3.one * (1f + .24f * bounce);
            }
            revive.transform.localScale = readyScale * (1 + RevivePulse * pulse);
            readyLight.color = new Color(.76f,1,.38f, lit ? .08f + .18f*pulse : 0);
            if (group.interactable && lastSecond != (int)Time.unscaledTime)
            {
                lastSecond = (int)Time.unscaledTime;
                RefreshSupply();
            }
            Guide();
        }

        internal void ProjectSlots()
        {
            var size = new Vector2Int(view.pixelWidth, view.pixelHeight);
            Matrix4x4 cameraMatrix = view.projectionMatrix * view.worldToCameraMatrix;
            if (size == lastScreenSize && cameraMatrix == lastCameraMatrix)
                return;
            lastCameraMatrix = cameraMatrix;
            lastScreenSize = size;
            for (int i = 0; i < slots.Length; i++)
            {
                Rect bounds = slotVisuals.ScreenBounds(i, view);
                screenSlots[i] = bounds;
                var center = bounds.center;
                inView[i] = view.WorldToScreenPoint(table.Target(i).position).z > 0 &&
                    center.x > 0f && center.x < size.x && center.y > size.y * .354f && center.y < size.y * .90f;
                slots[i].gameObject.SetActive(inView[i]);
                if (inView[i])
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(worldMarkers, bounds.min, null, out Vector2 min);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(worldMarkers, bounds.max, null, out Vector2 max);
                    var hitArea = (RectTransform)slots[i].transform;
                    hitArea.anchoredPosition = (min + max) * .5f;
                    hitArea.sizeDelta = max - min;
                }
            }

            // Align the top edge of the plate with the feet, even before either leg is mounted.
            Rect left = screenSlots[(int)AnatomicalSlot.LeftLeg];
            Rect right = screenSlots[(int)AnatomicalSlot.RightLeg];
            var feet = new Vector2((left.center.x + right.center.x) * .5f, Mathf.Min(left.yMin, right.yMin));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(worldMarkers, feet, null, out Vector2 position);
            powerPlate.anchoredPosition = position;
        }

        private bool CanPlace(BodyPartDefinition part)
        {
            var inventory = exploration.Anatomy;
            return group.interactable && dragged == null && part != null && inventory.At((int)part.Slot) != part &&
                (inventory.Unlimited || inventory.Available(part) > 0);
        }

        internal void Tap(BodyPartDefinition part)
        {
            if (CanPlace(part))
                Commit((int)part.Slot, part);
        }

        internal void BeginDrag(BodyPartDefinition part, int pointer, Vector2 position)
        {
            if (!CanPlace(part)) return;
            dragged = part;
            dragPointer = pointer;
            dragIcon.sprite = part.Icon;
            dragIcon.gameObject.SetActive(true);
            MoveDrag(pointer, position);
        }

        internal void MoveDrag(int pointer, Vector2 position)
        {
            if (dragged == null || dragPointer != pointer)
                return;
            snappedSlot = TargetAt(position);
            Vector2 target = snappedSlot >= 0 ? Vector2.Lerp(position, screenSlots[snappedSlot].center, .76f) : position;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(worldMarkers, target, null, out Vector2 point);
            dragIcon.rectTransform.anchoredPosition = point;
            UpdateMarkers();
        }

        internal void EndDrag(int pointer, Vector2 position)
        {
            if (dragged == null || dragPointer != pointer)
                return;
            var part = dragged;
            int destination = TargetAt(position);
            CancelDrag();
            if (destination >= 0)
                Commit(destination, part);
        }

        private int TargetAt(Vector2 pointer)
        {
            int slot = (int)dragged.Slot;
            if (!inView[slot] || pointer.y < view.pixelHeight * .354f)
                return -1;
            Rect bounds = screenSlots[slot];
            var closest = new Vector2(Mathf.Clamp(pointer.x, bounds.xMin, bounds.xMax),
                Mathf.Clamp(pointer.y, bounds.yMin, bounds.yMax));
            float threshold = view.pixelWidth * snapRadius * .82f;
            return (closest - pointer).sqrMagnitude <= threshold * threshold ? slot : -1;
        }

        private void CancelDrag()
        {
            dragged = null;
            snappedSlot = -1;
            dragIcon.gameObject.SetActive(false);
            UpdateMarkers();
        }

        private void Commit(int slot, BodyPartDefinition part)
        {
            if (group.interactable && exploration.ChangeAnatomy(slot, part))
                table.PlayPlacementFeedback(slot);
        }

        private void SelectTab(int category)
        {
            CancelDrag();
            tab = category;
            page = 0;
            filtered.Clear();
            var inventory = exploration.Anatomy;
            if (!inventory.Unlimited)
                foreach (var part in exploration.AnatomyCatalog)
                    if (Category(part.Slot) == tab && inventory.Available(part) > 0)
                        filtered.Add(part);
            foreach (var part in exploration.AnatomyCatalog)
                if (Category(part.Slot) == tab && (inventory.Unlimited || inventory.Available(part) == 0))
                    filtered.Add(part);
            Refresh();
        }

        private void SwitchPage(int delta)
        {
            CancelDrag();
            page += delta;
            Refresh();
        }

        private void Refresh()
        {
            var inventory = exploration.Anatomy;
            if (showingUnlimited != inventory.Unlimited)
            {
                showingUnlimited = inventory.Unlimited;
                CancelDrag();
            }
            table.Refresh(inventory);
            int start = page * cards.Length;
            for (int i = 0; i < cards.Length; i++)
            {
                bool visible = start + i < filtered.Count;
                cards[i].gameObject.SetActive(visible);
                if (visible)
                {
                    var part = filtered[start + i];
                    cards[i].Present(part, inventory.Available(part), inventory.Unlimited);
                }
            }
            previous.gameObject.SetActive(page > 0);
            next.gameObject.SetActive(start + cards.Length < filtered.Count);
            for (int i = 0; i < tabs.Length; i++)
                tabSelection[i].enabled = i == tab;
            int previousPower = stats.Power;
            stats = inventory.Stats;
            if (group.interactable && stats.Power != previousPower)
                powerPunch = 1f;
            forceText.SetText("{0}",stats.Power);
            reviveFace.alpha = Ready ? 1f : .47f;
            revive.interactable = Ready;
            buildTarget = firstBuild ? FirstBuildTarget() : null;
            UpdateMarkers();
        }

        private void UpdateMarkers()
        {
            if (slotVisuals == null)
                return;
            for (int i = 0; i < slots.Length; i++)
            {
                bool filled = exploration.Anatomy.At(i) != null;
                bool compatible = dragged != null && (int)dragged.Slot == i;
                slotVisuals.SetState(i, StateFor(i, filled, compatible));
                // The transparent hit area remains for removal while the model is on the table.
                slots[i].targetGraphic.raycastTarget = filled && dragged == null;
                slots[i].interactable = filled && dragged == null;
            }
        }

        private LaboratorySlotVisuals.State StateFor(int slot, bool filled, bool compatible)
        {
            if (compatible)
            {
                if (slot == snappedSlot)
                    return filled ? LaboratorySlotVisuals.State.ReplaceValid : LaboratorySlotVisuals.State.Valid;
                return filled ? LaboratorySlotVisuals.State.Replace : LaboratorySlotVisuals.State.Compatible;
            }
            if (filled)
                return LaboratorySlotVisuals.State.Hidden;
            if (dragged != null)
                return LaboratorySlotVisuals.State.Dimmed;
            return Category((AnatomicalSlot)slot) == tab || (slot == (int)AnatomicalSlot.Torso && stats.Count >= 3)
                ? LaboratorySlotVisuals.State.Category : LaboratorySlotVisuals.State.Idle;
        }


        private bool Ready => exploration.CanBuild;
        private void OnApplicationPause(bool paused) { if (paused) CancelDrag(); }
        private void OnApplicationFocus(bool focused) { if (!focused) CancelDrag(); }

        private static int Category(AnatomicalSlot slot) => slot switch
        {
            AnatomicalSlot.Head => 0,
            AnatomicalSlot.Torso => 1,
            AnatomicalSlot.LeftArm or AnatomicalSlot.RightArm => 2,
            _ => 3
        };
    }
}
