using System.Collections.Generic;
using Brototo.Gameplay;
using MonsterDigger.Exploration;
using TMPro;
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
            view = renderingCamera;
            lastScreenSize = default;
            gameObject.SetActive(true);
            SelectTab(0);
            coins.transform.parent.parent.gameObject.SetActive(false);
            var exit = (RectTransform)back.transform;
            if (exit.parent.Find("Laboratory title") is RectTransform ribbon)
            {
                ribbon.anchoredPosition = new Vector2(0, -89);
                ribbon.localScale = Vector3.one * 1.12f;
            }
            exit.SetAsLastSibling();
            exit.anchoredPosition = new Vector2(94, -104);
            exit.localScale = Vector3.one * (138f / Mathf.Max(exit.rect.width, 1f));
            power.Present(stats.Power, true);
            speed.Present(stats.Speed, true);
            health.Present(stats.Health, true);
            Fade(0, false);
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
                revivalPowerGroup = root.GetComponent<CanvasGroup>();
                revivalPowerGroup.ignoreParentGroups = true;
                revivalPowerGroup.blocksRaycasts = revivalPowerGroup.interactable = false;
                var sword = new GameObject("Power sword", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                sword.rectTransform.SetParent(rect, false);
                sword.rectTransform.anchoredPosition = new Vector2(-70f, 0f);
                sword.rectTransform.sizeDelta = new Vector2(108f, 108f);
                sword.sprite = power.transform.Find("Power icon").GetComponent<Image>().sprite;
                sword.preserveAspect = true;
                sword.raycastTarget = false;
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
            if (Ready)
                reviveFace.alpha = .91f + .09f * Mathf.Sin(Time.time * 3.6f);
        }

        internal void ProjectSlots()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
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
        }

        internal void BeginDrag(BodyPartDefinition part, int pointer, Vector2 position)
        {
            var inventory = exploration.Anatomy;
            if (!group.interactable || dragged != null || part == null || inventory.At((int)part.Slot) == part ||
                (!inventory.Unlimited && inventory.Available(part) == 0))
                return;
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
            if (!inView[slot] || pointer.y < Screen.height * .354f)
                return -1;
            Rect bounds = screenSlots[slot];
            var closest = new Vector2(Mathf.Clamp(pointer.x, bounds.xMin, bounds.xMax),
                Mathf.Clamp(pointer.y, bounds.yMin, bounds.yMax));
            float threshold = Screen.width * snapRadius * .6f;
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
            stats = inventory.Stats;
            power.Present(stats.Power);
            speed.Present(stats.Speed);
            health.Present(stats.Health);
            reviveFace.alpha = Ready ? 1f : .47f;
            if (revive != null)
                revive.interactable = Ready;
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
