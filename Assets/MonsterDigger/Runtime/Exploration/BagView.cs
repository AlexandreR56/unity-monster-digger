using Brototo.Gameplay;
using TMPro;
using MonsterDigger.Creatures;
using static MonsterDigger.WorldMap.WorldMapUi;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.Exploration
{
    internal sealed class BagView
    {
        private readonly GravediggerExploration exploration;
        private readonly RectTransform panel;
        private readonly ScrollRect grid;
        private readonly float panelScale;
        private readonly Sprite frame, button, trash;
        private readonly TMP_Text hint;
        private readonly Button craft;
        private readonly LaboratoryController laboratory;
        private readonly Button expand;
        private readonly TMP_Text videoNotice, slotTitle;
        private const float ActionGap = 12f;
        private bool canGuide;
        private readonly System.Collections.Generic.List<Slot> slots = new();
        private const float BorderThickness = 12f;

        private static readonly Color32 EmptyBorder = new(180, 180, 180, 160);
        private static readonly Color32 FilledBackground = new(248, 248, 248, 255);
        private static readonly Color32 EmptyBackground = new(229, 229, 229, 210);

        private sealed class Slot
        {
            internal Image cell, background, picture;
            internal Button discard;
            internal ExcavationSite item;

            internal void Show(ExcavationSite site)
            {
                item = site;
                picture.enabled = site != null;
                var part = site?.Anatomy;
                picture.sprite = part?.Icon;
                discard.gameObject.SetActive(site != null);
                background.color = site == null ? EmptyBackground : FilledBackground;
                cell.color = site == null ? EmptyBorder : site.FindColor;
            }
        }

        internal BagView(GravediggerExploration exploration, RectTransform panel, Sprite frame,
            Sprite button, Sprite trash, TMP_FontAsset font, Sprite closeSprite, Sprite craftSprite,
            Sprite video, LaboratoryController laboratory,
            UnityEngine.Events.UnityAction close, UnityEngine.Events.UnityAction showLab)
        {
            this.exploration = exploration;
            this.panel = panel;
            panelScale = panel.localScale.x;
            var viewport = Rect("Bag viewport", panel, 0, 0);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            grid = viewport.gameObject.AddComponent<ScrollRect>();
            grid.horizontal = false;
            grid.movementType = ScrollRect.MovementType.Clamped;
            grid.scrollSensitivity = 55;
            grid.viewport = viewport;
            grid.content = Rect("Bag rows", viewport, 0, 0);
            grid.content.anchorMin = Vector2.up;
            grid.content.anchorMax = Vector2.one;
            grid.content.pivot = new Vector2(.5f, 1f);
            this.frame = frame;
            this.button = button;
            this.trash = trash;
            this.laboratory = laboratory;
            var offer = CreateCell("Rewarded bag slot", out var fill);
            offer.color = RewardedGold;
            offer.raycastTarget = true;
            fill.color = EmptyBackground;
            expand = offer.gameObject.AddComponent<Button>();
            expand.targetGraphic = offer;
            expand.navigation = new Navigation { mode = Navigation.Mode.None };
            expand.onClick.AddListener(WatchForSlot);
            offer.gameObject.AddComponent<ButtonPressBounce>();
            slotTitle = Label(offer.transform, font, "FREE\nSLOT", 45, default, default);
            slotTitle.color = new Color32(42, 27, 49, 255);
            slotTitle.enableAutoSizing = true;
            slotTitle.fontSizeMin = 14f;
            slotTitle.fontSizeMax = 45f;
            SetOfferBounds(slotTitle.rectTransform, .1f, .49f, .9f);
            var camera = Picture("Video", offer.transform, video, 0);
            camera.color = slotTitle.color;
            camera.preserveAspect = true;
            SetOfferBounds(camera.rectTransform, .06f, .09f, .48f);
            videoNotice = Label(offer.transform, font, "NO AD", 27, default, default);
            videoNotice.enableAutoSizing = true;
            videoNotice.fontSizeMin = 12f;
            videoNotice.fontSizeMax = 27f;
            OutlineProgress(videoNotice);
            SetOfferBounds(videoNotice.rectTransform, .06f, .77f, .94f);

            static void SetOfferBounds(RectTransform rect, float inset, float bottom, float top)
            {
                rect.anchorMin = new Vector2(inset, bottom);
                rect.anchorMax = new Vector2(1f - inset, top);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }

            float center = ActionGap + CraftHeight * .5f;
            panel.anchoredPosition += Vector2.up * center;
            var dismiss = MenuButton(panel, closeSprite, font, "CLOSE", close, CloseHeight / panelScale);
            craft = MenuButton(panel, craftSprite, font, "CRAFT", showLab, CraftHeight / panelScale);
            LayoutCraftActions(dismiss, craft, -center, panelScale);
            // The skull and side mounts belong to the painted laboratory button.
            craft.image.type = Image.Type.Simple;
            craft.image.preserveAspect = false;
            hint = Rect("Assembly progress", panel, 710, 72).gameObject.AddComponent<TextMeshProUGUI>();
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(.5f, 0);
            hint.rectTransform.anchoredPosition = new Vector2(0, 48);
            hint.font = font;
            hint.fontSize = 32;
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 24;
            hint.fontSizeMax = 32;
            hint.alignment = TextAlignmentOptions.Center;
            hint.raycastTarget = false;
            OutlineProgress(hint);
        }

        private void RefreshProgress()
        {
            int count = exploration.DistinctPartCount;
            craft.interactable = canGuide && count > 0;
            const int total = Creatures.BodyPartInventory.SlotCount;
            hint.text = $"{count}/{total} PARTS";
            bool first = exploration.Guided && exploration.Monsters.Count == 0;
            if (first)
                hint.text = exploration.ReadyForFirstBuild ? "READY TO CRAFT" :
                    !exploration.HasTorso && count >= 3 ? "FIND A TORSO" : $"{count}/4 PARTS • TORSO REQUIRED";
            if (!canGuide && count > 0) hint.text += "  -  RETURN TO SAFE ZONE";
            hint.color = (first ? exploration.ReadyForFirstBuild : count == total) ? Gold : Paper;
        }

        internal void Open(bool canShowLab)
        {
            canGuide = canShowLab;
            RefreshProgress();
            LayoutSlots(true);
            RefreshSlotOffer();
            exploration.Analytics?.Offer("bag_slot", expand.interactable);
        }

        internal void RefreshSlotOffer()
        {
            bool ready = laboratory != null && laboratory.AdReady && exploration.CanExpandBag;
            expand.interactable = ready;
            bool includesLegendary = ready && exploration.BagSlotAlsoClaimsLegendary;
            string notice = includesLegendary ? "LEGENDARY" : "NO AD";
            if (videoNotice.text != notice) videoNotice.text = notice;
            bool showNotice = !ready || includesLegendary;
            videoNotice.gameObject.SetActive(showNotice);
            slotTitle.rectTransform.anchorMax = new Vector2(.9f, showNotice ? .77f : .91f);
        }

        private void WatchForSlot()
        {
            if (!expand.interactable || laboratory == null) return;
            expand.interactable = false;
            if (!laboratory.WatchForBagSlot(SlotVideoClosed)) RefreshSlotOffer();
        }

        private void SlotVideoClosed(bool earned)
        {
            if (panel == null || !panel.gameObject.activeInHierarchy) return;
            if (earned)
            {
                LayoutSlots(false);
                expand.GetComponent<ButtonPressBounce>()?.PlayGuidance();
            }
            RefreshSlotOffer();
        }

        private void LayoutSlots(bool opening)
        {
            int capacity = Mathf.Max(exploration.BagCapacity, exploration.CarriedCount);
            const int columns = 4;
            int rows = capacity / columns + 1; // One extra cell for the video, outside the usable capacity.
            Vector2 available = ((RectTransform)panel.parent).rect.size / panelScale;
            float pitch = Mathf.Min((available.x - 106f) / columns, 236f);
            float cellSize = pitch - 12f;
            float pictureSize = cellSize - 2f * BorderThickness;
            const float bottom = 82f;
            const float top = 120f;
            float maxHeight = available.y - (ActionGap + CraftHeight + 102f) / panelScale;
            float height = Mathf.Min(rows * pitch + top + bottom, maxHeight);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, columns * pitch + 58f);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            Stretch(grid.viewport, new Vector2(22, bottom), new Vector2(-22, -top));
            grid.StopMovement();
            grid.content.sizeDelta = new Vector2(0, rows * pitch);
            float overflow = Mathf.Max(0f, rows * pitch + top + bottom - height);
            grid.content.anchoredPosition = opening && !exploration.BagFull ? Vector2.zero : Vector2.up * overflow;
            grid.vertical = overflow > .1f;
            PlaceCell(expand.image.rectTransform, capacity);
            int previous = slots.Count;
            while (slots.Count < capacity) slots.Add(CreateSlot());
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                slot.cell.gameObject.SetActive(i < capacity);
                if (i >= capacity) continue;
                PlaceCell(slot.cell.rectTransform, i);
                slot.picture.rectTransform.sizeDelta = Vector2.one * pictureSize;
                slot.discard.image.rectTransform.anchoredPosition = new Vector2(cellSize * .36f, -cellSize * .36f);
                // Preserve discard gaps until the player reopens the bag.
                if (opening || i >= previous) slot.Show(i < exploration.CarriedCount ? exploration.Carried[i] : null);
            }

            void PlaceCell(RectTransform cell, int index)
            {
                cell.anchoredPosition = new Vector2(
                    (index % columns - (columns - 1) * .5f) * pitch, -(index / columns + .5f) * pitch);
                cell.sizeDelta = Vector2.one * cellSize;
            }
        }

        private Image CreateCell(string name, out Image background)
        {
            var cell = Picture(name, grid.content, frame, 205);
            cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = new Vector2(.5f, 1);
            cell.type = Image.Type.Sliced;
            background = Picture("Background", cell.transform, frame, 0);
            background.type = Image.Type.Sliced;
            Stretch(background.rectTransform, Vector2.one * BorderThickness, Vector2.one * -BorderThickness);
            return cell;
        }

        private Slot CreateSlot()
        {
            var slot = new Slot();
            slot.cell = CreateCell("Part", out slot.background);
            slot.picture = Picture("Illustration", slot.cell.transform, null, 194);
            slot.picture.preserveAspect = true;
            OutlinePart(slot.picture);
            var face = Picture("Discard", slot.cell.transform, button, 64);
            face.type = Image.Type.Sliced;
            face.color = new Color(1f, .48f, .46f);
            face.raycastTarget = true;
            slot.discard = face.gameObject.AddComponent<Button>();
            slot.discard.targetGraphic = face;
            slot.discard.navigation = new Navigation { mode = Navigation.Mode.None };
            face.gameObject.AddComponent<ButtonPressBounce>();
            Picture("Trash", face.transform, trash, 56).preserveAspect = true;
            slot.discard.onClick.AddListener(() =>
            {
                if (slot.item == null) return;
                if (!exploration.Discard(slot.item))
                {
                    hint.text = "Could not drop this part.";
                    return;
                }
                // Leave a gap until reopening so a second tap cannot discard the next item.
                slot.Show(null);
                RefreshProgress();
            });
            return slot;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, float size)
        {
            var image = Rect(name, parent, size, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform Rect(string name, Transform parent, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
