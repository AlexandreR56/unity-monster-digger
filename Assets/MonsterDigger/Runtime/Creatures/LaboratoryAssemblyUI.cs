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
        [SerializeField] private Button back, previous, next;
        [SerializeField] private Button[] tabs, slots;
        [SerializeField] private LaboratoryPartCard[] cards;
        [SerializeField] private Image dragIcon;
        [SerializeField] private TMP_Text status, coins;
        [SerializeField] private Slider power, speed, health;
        [SerializeField] private TMP_Text powerValue, speedValue, healthValue;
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
        private (int Power, int Speed, int Health, int Count) stats;

        private void Awake()
        {
            back.onClick.AddListener(laboratory.Leave);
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
            RefreshWallet();
            power.value = stats.Power;
            speed.value = stats.Speed;
            health.value = stats.Health;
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

        private void OnEnable() => exploration.InventoryChanged += Refresh;

        private void OnDisable()
        {
            exploration.InventoryChanged -= Refresh;
            CancelDrag();
        }

        private void Update()
        {
            if (group.interactable && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                laboratory.Leave();
            float blend = 1f - Mathf.Exp(-13f * Time.deltaTime);
            power.value = Mathf.Lerp(power.value, stats.Power, blend);
            speed.value = Mathf.Lerp(speed.value, stats.Speed, blend);
            health.value = Mathf.Lerp(health.value, stats.Health, blend);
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
            foreach (var part in exploration.AnatomyCatalog)
                if (Category(part.Slot) == tab)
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
                ((Image)tabs[i].targetGraphic).color = i == tab ? Color.white : new Color(.72f, .65f, .77f);
            stats = inventory.Stats;
            powerValue.text = stats.Power.ToString();
            speedValue.text = stats.Speed.ToString();
            healthValue.text = stats.Health.ToString();
            bool hasTorso = inventory.At((int)AnatomicalSlot.Torso) != null;
            status.text = stats.Count >= 4 && hasTorso ? "ASSEMBLY READY" :
                hasTorso ? $"{stats.Count}/4 PIECES" : $"{stats.Count}/4  •  TORSO REQUIRED";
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
            return Category((AnatomicalSlot)slot) == tab
                ? LaboratorySlotVisuals.State.Category : LaboratorySlotVisuals.State.Idle;
        }

        private void RefreshWallet() => coins.text = economy.Coins.ToString("N0");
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
