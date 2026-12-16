using System;
using System.Collections.Generic;
using MonsterDigger.Foundation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Territory = MonsterDigger.WorldMap.WorldMapCatalog.Territory;

namespace MonsterDigger.WorldMap
{
    internal sealed class WorldMapView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IDragHandler, IScrollHandler
    {
        private struct Contact
        {
            internal Vector2 Position, Start;
            internal bool Panned;
        }

        private readonly Dictionary<int, Contact> contacts = new(2);
        private readonly List<WorldTerritoryView> tiles = new();
        private readonly List<(WorldMapRouteGraphic Graphic, Territory From, Territory To)> routes = new();
        private RectTransform viewport, content;
        private CanvasGroup panel;
        private Image playerPin, transition, fill;
        private PortraitBackdrop portrait;
        private TextMeshProUGUI title, description, meter;
        private Button travelButton;
        private TextMeshProUGUI hint;
        private bool homeSelected;
        private WorldMapProgress progress;
        private WorldMapArt art;
        private Territory selected;
        private Action onClosed;
        private Vector2 boundsSize, boundsCenter;
        private Vector2 lastViewport;
        private float zoom, fit, fade, travelTime = -1f;
        private bool closing, multiTouch, travelSucceeded;
        internal bool IsShowing => panel != null && panel.gameObject.activeSelf;

        internal static WorldMapView Create(Transform parent, WorldMapProgress progress)
        {
            var art = Resources.Load<WorldMapArt>("MonsterDigger/WorldMap");
            if (art == null || art.territoryPrefab == null || art.closeButton == null || art.actionButton == null)
            {
                Debug.LogError("[Monster Digger] Check WorldMap artwork and its territory, close and action prefabs.", art);
                return null;
            }
            var shell = WorldMapUi.Box(parent, "World Map");
            try
            {
                WorldMapUi.Stretch(shell);
                var view = shell.gameObject.AddComponent<WorldMapView>();
                view.art = art;
                view.progress = progress;
                // TMP initializes its CanvasRenderer in Awake before we set the progress outlines.
                view.Build(shell);
                shell.gameObject.SetActive(false);
                return view;
            }
            catch
            {
                shell.gameObject.SetActive(false);
                Destroy(shell.gameObject);
                throw;
            }
        }

        private void Build(RectTransform shell)
        {
            panel = shell.gameObject.AddComponent<CanvasGroup>();
            var backdrop = WorldMapUi.Box(shell, "Night sky").gameObject.AddComponent<WorldMapSky>();
            WorldMapUi.Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;
            var safe = WorldMapUi.Box(shell, "Map Safe Area");
            WorldMapUi.Stretch(safe);
            safe.gameObject.AddComponent<FoundationSafeArea>();

            viewport = WorldMapUi.Box(safe, "Map Viewport");
            viewport.gameObject.AddComponent<RectMask2D>();
            WorldMapUi.Stretch(viewport, new Vector2(18, 412), new Vector2(-18, -134));
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            content = WorldMapUi.Box(viewport, "World coordinates");
            BuildLandscape();
            BuildHeader(safe);
            BuildDetails(safe);
            WorldMapUi.CloseBar(safe, art.actionButton.GetComponent<Image>().sprite, art.font, Close, 66, 34);
            transition = WorldMapUi.Picture(shell, "Travel veil", null, default);
            WorldMapUi.Stretch(transition.rectTransform);
            transition.color = new Color(.033f, .019f, .068f, 0f);
            transition.enabled = false;
        }

        private void BuildLandscape()
        {
            var byId = new Dictionary<string, Territory>();
            Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
            foreach (var territory in progress.Catalog.territories)
            {
                byId.Add(territory.id, territory);
                min = Vector2.Min(min, territory.position - territory.size * .53f);
                max = Vector2.Max(max, territory.position + territory.size * .53f);
            }
            boundsCenter = (min + max) * .5f;
            boundsSize = max - min + new Vector2(48, 48);
            foreach (var territory in progress.Catalog.territories)
            {
                var mist = WorldMapUi.Picture(content, "Distant haze", art.fog,
                    new Vector2(520, 262), territory.position + new Vector2(0, -89));
                mist.color = new Color(.42f, .29f, .84f, .29f);
            }
            foreach (var route in progress.Catalog.routes)
            {
                if (!byId.TryGetValue(route.from, out var from) || !byId.TryGetValue(route.to, out var to))
                    continue;
                var graphic = WorldMapUi.Box(content, "Passage " + from.id + " · " + to.id, boundsSize)
                    .gameObject.AddComponent<WorldMapRouteGraphic>();
                graphic.raycastTarget = false;
                graphic.From = from.position + from.pathAnchor;
                graphic.To = to.position + to.pathAnchor;
                graphic.Bend = (graphic.From + graphic.To) * .5f + route.bend;
                graphic.Bridge = route.bridge;
                routes.Add((graphic, from, to));
            }
            foreach (var territory in progress.Catalog.territories)
            {
                var tile = Instantiate(art.territoryPrefab, content);
                tile.Bind(territory, art);
                tiles.Add(tile);
            }
            playerPin = WorldMapUi.Picture(content, "Gravedigger", art.player, new Vector2(108, 108));
        }

        private void BuildHeader(RectTransform safe)
        {
            var header = WorldMapUi.Box(safe, "Map Header");
            header.anchorMin = new Vector2(0, 1);
            header.anchorMax = Vector2.one;
            header.pivot = new Vector2(.5f, 1);
            header.sizeDelta = new Vector2(0, 132f);
            var heading = WorldMapUi.Label(header, art.font, "WORLD MAP", 51f, new Vector2(650, 90), new Vector2(0, 4));
            heading.color = WorldMapUi.Gold;

            var close = WorldMapUi.StoneButton(header, art.closeButton, "Close map",
                new Vector2(90, 90), Vector2.zero);
            var closeRect = (RectTransform)close.transform;
            closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, .5f);
            closeRect.anchoredPosition = new Vector2(-72f, 0f);
            close.onClick.AddListener(Close);
        }

        private void BuildDetails(RectTransform safe)
        {
            var details = WorldMapUi.Box(safe, "Territory Details");
            details.anchorMin = Vector2.zero;
            details.anchorMax = Vector2.right;
            details.pivot = new Vector2(.5f, 0f);
            details.anchoredPosition = new Vector2(0f, 130f);
            details.sizeDelta = new Vector2(-68f, 264f);

            var shade = WorldMapUi.Picture(details, "Territory panel", null, default);
            WorldMapUi.Stretch(shade.rectTransform);
            shade.color = new Color(.095f, .063f, .176f, .99f);
            var rule = WorldMapUi.Picture(details, "Gold rule", null, default);
            WorldMapUi.Stretch(rule.rectTransform, new Vector2(0, 0), new Vector2(0, -258));
            rule.color = new Color(.64f, .40f, .24f);

            var image = WorldMapUi.Picture(details, "Territory portrait", null, default, new Vector2(-361, -11));
            portrait = PortraitBackdrop.Create(image, art.portraitFrame, 158f);
            const float columnWidth = 480f;
            const float columnX = 19f;
            title = WorldMapUi.Label(details, art.font, "Territory", 86f, new Vector2(columnWidth, 106), new Vector2(columnX, 70));
            title.color = WorldMapUi.Gold;
            title.alignment = TextAlignmentOptions.Left;
            description = WorldMapUi.Label(details, art.font, "State", 29f, new Vector2(columnWidth, 36), new Vector2(columnX, -1));
            description.alignment = TextAlignmentOptions.Left;
            description.enableAutoSizing = true;
            description.fontSizeMin = 21f;
            description.fontSizeMax = 29f;
            meter = WorldMapUi.Label(details, art.font, "Progress", 56f, new Vector2(194, 80), new Vector2(365, -5));
            WorldMapUi.OutlineProgress(meter);
            var track = WorldMapUi.Picture(details, "Progress track", null, new Vector2(columnWidth, 11), new Vector2(columnX, -27));
            track.color = new Color(.24f, .15f, .37f);
            fill = WorldMapUi.Picture(track.transform, "Progress fill", null, default);
            WorldMapUi.Stretch(fill.rectTransform);
            fill.color = new Color(.86f, .57f, .31f);
            travelButton = WorldMapUi.StoneButton(details, art.actionButton, "TRAVEL", new Vector2(505, 103), new Vector2(97,-90));
            var text = travelButton.GetComponentInChildren<TMP_Text>(true);
            text.text = "TRAVEL";
            text.fontSize = 39;
            travelButton.onClick.AddListener(Travel);
            hint = WorldMapUi.Label(details,art.font,"Rescue",42,new Vector2(440,80),default);
            hint.color = WorldMapUi.Gold;
            hint.outlineWidth = .38f;
            hint.gameObject.SetActive(false);
        }

        internal Sprite Hand;
        private Image pointer;
        private void GuideHome()
        {
            if (!progress.Rescue)
            {
                if (pointer != null) pointer.gameObject.SetActive(false);
                return;
            }
            bool travel = homeSelected && selected.access == WorldMapCatalog.Access.StartingTerritory;
            var target = travel ? (RectTransform)travelButton.transform :
                tiles.Find(t => t.Territory.access == WorldMapCatalog.Access.StartingTerritory).Rect;
            float bounce = Mathf.Pow(Mathf.Max(0,Mathf.Sin(Time.unscaledTime*6)),3);
            WorldMapUi.Point(ref pointer,target,Hand,travel ? 1 : Mathf.Clamp(1/zoom,1,2.4f));
            hint.gameObject.SetActive(!travel);
            travelButton.transform.localScale = Vector3.one * (travel ? 1+.08f*bounce : 1);
            if (travel) return;
            if (hint.rectTransform.parent != target)
            {
                hint.rectTransform.SetParent(target,false);
                hint.rectTransform.SetAsLastSibling();
                hint.text = "SAFE ZONE";
            }
            hint.rectTransform.anchoredPosition = Vector2.up*(164+16*bounce);
            float scale = Mathf.Clamp(1/zoom,1,2.4f);
            hint.rectTransform.localScale = Vector3.one*(scale*(1+.15f*bounce));
        }

        internal void Open(Action closed)
        {
            onClosed = closed;
            closing = false;
            travelTime = -1f;
            travelSucceeded = false;
            fade = 0f;
            panel.alpha = 0f;
            panel.interactable = panel.blocksRaycasts = true;
            transition.enabled = false;
            gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            lastViewport = viewport.rect.size;
            FitMap();
            Territory current = progress.Current;
            hint.gameObject.SetActive(false);
            travelButton.transform.localScale = Vector3.one;
            Select(current);
            homeSelected = false;
            if (progress.Rescue)
            {
                var home = tiles.Find(t => t.Territory.access == WorldMapCatalog.Access.StartingTerritory);
                SetCanvas(fit*1.72f,-home.Territory.position*fit*1.72f);
            }
            playerPin.rectTransform.anchoredPosition = current.Project(progress.PlayerPosition);
        }

        private void Select(Territory territory)
        {
            if (territory == null)
                return;
            selected = territory;
            homeSelected = territory.access == WorldMapCatalog.Access.StartingTerritory;
            if (progress.IsAccessible(territory) && !progress.RewardClaimed(territory)) progress.TryClaim(territory);
            foreach (var tile in tiles)
                tile.Refresh(progress, tile.Territory == selected);
            foreach (var route in routes)
                route.Graphic.Show(progress.RouteUnlocked(route.From, route.To));
            RefreshDetails();
        }

        private void RefreshDetails()
        {
            bool open = progress.IsAccessible(selected);
            bool known = progress.IsKnown(selected);
            int percent = progress.Percent(selected);
            bool claimed = progress.RewardClaimed(selected);
            title.text = selected.title;
            var pictures = art.For(selected.id);
            bool hasBoss = !string.IsNullOrEmpty(selected.boss) && pictures.portrait != null;
            portrait.Show(pictures, hasBoss);
            portrait.rectTransform.anchoredPosition = new Vector2(-361, hasBoss ? -11 : 9);
            description.text = open
                ? (claimed ? "Reward near the lab" :
                    percent == 100 ? "Territory complete" :
                    selected.access == WorldMapCatalog.Access.StartingTerritory ? "Safe Zone" : string.Empty)
                : known ? progress.UnlockHint(selected) : "Unknown territory";
            description.enabled = !string.IsNullOrEmpty(description.text);
            title.rectTransform.anchoredPosition = new Vector2(title.rectTransform.anchoredPosition.x,
                description.enabled ? 70f : 49f);
            fill.rectTransform.parent.gameObject.SetActive(open);
            fill.rectTransform.anchorMax = new Vector2(percent / 100f, 1f);
            meter.enabled = open;
            meter.SetText("{0}%", percent);
            bool destination = progress.Destination(selected) != null;
            travelButton.gameObject.SetActive(destination);
            travelButton.interactable = destination && progress.CanTravel;
            if (destination)
                travelButton.GetComponentInChildren<TMP_Text>().text = progress.CanTravel ? "TRAVEL" : "UNAVAILABLE";
            if (progress.Rescue && selected.access != WorldMapCatalog.Access.StartingTerritory)
                travelButton.interactable = false;
        }

        private void Travel()
        {
            if (!progress.CanTravel || progress.Destination(selected) == null)
                return;
            travelTime = 0f;
            travelSucceeded = false;
            panel.interactable = false;
            transition.enabled = true;
        }

        internal void Close()
        {
            if (!IsShowing || travelTime >= 0f)
                return;
            closing = true;
            panel.interactable = false;
            contacts.Clear();
        }

        internal void HideImmediately()
        {
            if (!IsShowing)
                return;
            contacts.Clear();
            multiTouch = false;
            gameObject.SetActive(false);
            var closed = onClosed;
            onClosed = null;
            closed?.Invoke();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                Close();
            if (closing)
            {
                fade = Mathf.MoveTowards(fade, 0f, dt * 5.5f);
                panel.alpha = fade;
                if (fade <= 0f)
                    HideImmediately();
                return;
            }
            fade = Mathf.MoveTowards(fade, 1f, dt * 4.4f);
            panel.alpha = Mathf.SmoothStep(0f, 1f, fade);
            if (travelTime >= 0f)
            {
                travelTime += dt;
                if (travelTime < .24f)
                {
                    transition.color = new Color(.033f, .019f, .068f, travelTime / .24f);
                    return;
                }
                if (!travelSucceeded)
                {
                    travelSucceeded = progress.Travel(selected);
                    if (!travelSucceeded)
                    {
                        // From Luma, the existing loader must bring in Ossia before it can request Murka.
                        if ((selected.access is WorldMapCatalog.Access.RoyalGate or WorldMapCatalog.Access.RuinedGate or WorldMapCatalog.Access.PharaohGate) && progress.CanTravel && travelTime < 5f)
                            return;
                        transition.enabled = false;
                        travelTime = -1f;
                        panel.interactable = true;
                        RefreshDetails();
                        return;
                    }
                    transition.color = new Color(.033f, .019f, .068f, 1f);
                    return;
                }
                travelTime = -1f;
                Close();
                return;
            }

            if (lastViewport != viewport.rect.size)
            {
                lastViewport = viewport.rect.size;
                FitMap();
            }
            foreach (var tile in tiles)
                tile.Animate(progress, dt);
            GuideHome();
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4.5f) * .07f;
            playerPin.rectTransform.localScale = Vector3.one * pulse;
        }

        private void FitMap()
        {
            fit = Mathf.Min(viewport.rect.width / boundsSize.x, viewport.rect.height / boundsSize.y);
            fit = Mathf.Max(.12f, fit);
            SetCanvas(fit, -boundsCenter * fit);
        }

        private void SetCanvas(float scale, Vector2 position)
        {
            zoom = scale;
            content.localScale = new Vector3(scale, scale, 1);
            Vector2 overflow = Vector2.Max(Vector2.zero, (boundsSize * scale - viewport.rect.size) * .5f);
            // At overview scale the islands stay framed. At exploration scale players can center a coastal position.
            overflow += viewport.rect.size * (.5f * Mathf.InverseLerp(fit, fit * 1.65f, scale));
            Vector2 origin = -boundsCenter * scale;
            content.anchoredPosition = new Vector2(
                Mathf.Clamp(position.x, origin.x - overflow.x, origin.x + overflow.x),
                Mathf.Clamp(position.y, origin.y - overflow.y, origin.y + overflow.y));
        }

        private void ZoomAt(float factor, Vector2 oldCenter, Vector2 newCenter)
        {
            float scale = Mathf.Clamp(zoom * factor, fit, fit * 3.2f);
            Vector2 relative = (oldCenter - content.anchoredPosition) / zoom;
            SetCanvas(scale, newCenter - relative * scale);
        }

        private bool ViewportPoint(PointerEventData pointer, out Vector2 position) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, pointer.position, pointer.pressEventCamera, out position);

        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (closing || travelTime >= 0f || contacts.Count >= 2 ||
                !ViewportPoint(eventData, out Vector2 point) || !viewport.rect.Contains(point))
                return;
            contacts[eventData.pointerId] = new Contact { Position = point, Start = point };
            if (contacts.Count == 2)
                multiTouch = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!contacts.TryGetValue(eventData.pointerId, out var contact) ||
                !ViewportPoint(eventData, out Vector2 point))
                return;
            if (contacts.Count == 2)
            {
                foreach (var other in contacts)
                {
                    if (other.Key == eventData.pointerId)
                        continue;
                    Vector2 anchor = other.Value.Position;
                    float previous = Mathf.Max(1f, Vector2.Distance(contact.Position, anchor));
                    ZoomAt(Vector2.Distance(point, anchor) / previous,
                        (contact.Position + anchor) * .5f, (point + anchor) * .5f);
                    break;
                }
            }
            else
                SetCanvas(zoom, content.anchoredPosition + point - contact.Position);
            contact.Panned |= (point - contact.Start).sqrMagnitude > 144f;
            contact.Position = point;
            contacts[eventData.pointerId] = contact;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!contacts.Remove(eventData.pointerId, out var contact))
                return;
            if (!multiTouch && !contact.Panned && ViewportPoint(eventData, out Vector2 viewPoint))
            {
                Vector2 point = (viewPoint - content.anchoredPosition) / zoom;
                for (int i = tiles.Count - 1; i >= 0; i--)
                {
                    Territory territory = tiles[i].Territory;
                    Vector2 offset = point - territory.position;
                    Vector2 local = new(offset.x / (territory.size.x * .47f), offset.y / (territory.size.y * .47f));
                    if (local.sqrMagnitude > 1f)
                        continue;
                    Select(territory);
                    break;
                }
            }
            if (contacts.Count == 0)
                multiTouch = false;
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (!closing && travelTime < 0f && ViewportPoint(eventData, out Vector2 point) && viewport.rect.Contains(point))
                ZoomAt(Mathf.Pow(1.13f, eventData.scrollDelta.y), point, point);
        }
    }
}
