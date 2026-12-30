using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.WorldMap
{
    public sealed class WorldTerritoryView : MonoBehaviour
    {
        [SerializeField] private Image island, fog, boss, lockFrame, lockSkull, crown, selection;
        [SerializeField] private RectTransform markers;
        [SerializeField] private TextMeshProUGUI progressText;
        private WorldMapCatalog.Territory territory;
        private WorldMapArt art;
        private WorldMapArt.TerritoryArt pictures;
        private PortraitBackdrop bossPortrait;
        private readonly List<(WorldMapCatalog.Landmark landmark, Image image)> points = new();
        private bool reveal, celebrate;
        private float revealTime, crownTime;
        private Color fogTint, islandTint;

        internal WorldMapCatalog.Territory Territory => territory;
        internal RectTransform Rect => (RectTransform)transform;

        public static WorldTerritoryView CreateTemplate(TMP_FontAsset font)
        {
            var root = WorldMapUi.Box(null, "World Territory");
            var view = root.gameObject.AddComponent<WorldTerritoryView>();
            view.selection = WorldMapUi.Picture(root, "Selection aura", null, default);
            view.island = WorldMapUi.Picture(root, "Biome illustration", null, default);
            view.fog = WorldMapUi.Picture(root, "Unknown violet fog", null, default);
            view.boss = WorldMapUi.Picture(root, "Boss silhouette", null, default);
            view.lockFrame = WorldMapUi.Picture(root, "Padlock", null, new Vector2(70, 70));
            view.lockSkull = WorldMapUi.Picture(view.lockFrame.transform, "Skull", null, new Vector2(33, 33), new Vector2(0, -9));
            view.crown = WorldMapUi.Picture(root, "Completion crown", null, new Vector2(66, 66));
            view.markers = WorldMapUi.Box(root, "Discovered landmarks");
            view.progressText = WorldMapUi.Label(root, font, "Progress", 62f, new Vector2(240, 90), default);
            view.progressText.fontStyle = FontStyles.Bold;
            return view;
        }

        internal void Bind(WorldMapCatalog.Territory data, WorldMapArt artwork)
        {
            territory = data;
            art = artwork;
            pictures = art.For(territory.id);
            name = territory.title;
            Rect.sizeDelta = territory.size;
            Rect.anchoredPosition = territory.position;
            SetSprite(island, pictures.illustration);
            SetSprite(selection, art.fog);
            SetSprite(fog, art.fog);
            SetSprite(lockFrame, art.lockFrame);
            SetSprite(lockSkull, art.skull);
            SetSprite(crown, art.crown);
            lockFrame.color = new Color(.93f, .69f, .41f);
            lockSkull.color = new Color(.80f, .64f, .67f);

            selection.rectTransform.sizeDelta = territory.size * 1.16f;
            selection.rectTransform.anchoredPosition = Vector2.down * (territory.size.y * .12f);
            selection.color = new Color(.90f, .62f, 1f, .50f);
            island.rectTransform.sizeDelta = territory.size;
            fog.rectTransform.sizeDelta = territory.size * 1.16f;
            fog.rectTransform.anchoredPosition = Vector2.down * 18f;
            boss.rectTransform.anchoredPosition = new Vector2(territory.size.x * .22f, territory.size.y * .17f);
            bossPortrait = PortraitBackdrop.Create(boss, art.portraitFrame, territory.size.y * .39f);
            bossPortrait.Show(pictures, true);
            lockFrame.rectTransform.anchoredPosition = Vector2.down * (territory.size.y * .17f);
            crown.rectTransform.anchoredPosition = new Vector2(-territory.size.x * .28f, -territory.size.y * .24f);
            WorldMapUi.OutlineProgress(progressText);
            progressText.rectTransform.anchoredPosition = Vector2.down * (territory.size.y * .37f);
            foreach (var point in territory.landmarks)
            {
                Sprite icon = point.icon != null ? point.icon : point.kind switch
                {
                    WorldMapCatalog.LandmarkKind.Laboratory => art.laboratory,
                    WorldMapCatalog.LandmarkKind.Gate or WorldMapCatalog.LandmarkKind.Bridge => art.gate,
                    WorldMapCatalog.LandmarkKind.Tomb or WorldMapCatalog.LandmarkKind.Chest => null,
                    WorldMapCatalog.LandmarkKind.Waystone => art.waystone,
                    _ => art.crown
                };
                if (icon == null) continue;
                var image = WorldMapUi.Picture(markers, point.title, icon, Vector2.one * (point.kind == WorldMapCatalog.LandmarkKind.Bridge ? 30f : 78f),
                    territory.Project(point.world) - territory.position);
                points.Add((point, image));
            }
        }

        private static void SetSprite(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.preserveAspect = true;
        }

        internal void Refresh(WorldMapProgress state, bool selected)
        {
            bool open = state.IsAccessible(territory);
            bool known = state.IsKnown(territory);
            bool pending = state.RevealPending(territory);
            if (pending && !reveal)
                revealTime = 0f;
            reveal = pending;
            float clear = open && !pending ? 1f : 0f;
            selection.enabled = selected;
            fogTint = known ? new Color(.81f, .62f, 1f, .66f) : new Color(.61f, .39f, .89f, .94f);
            islandTint = known ? new Color(.61f, .54f, .75f) : new Color(.39f, .33f, .61f);
            ApplyVeil(clear);

            bossPortrait.gameObject.SetActive(!open && pictures.portrait != null);
            int progress = state.Percent(territory);
            bool completed = open && progress >= 100;
            crown.enabled = completed;
            bool pendingCelebration = completed && state.CelebrationPending(territory);
            if (pendingCelebration && !celebrate)
                crownTime = 0f;
            celebrate = pendingCelebration;
            progressText.enabled = open;
            if (open)
                progressText.SetText("{0}%", progress);
            RefreshMarkers(state);
        }

        internal void Animate(WorldMapProgress state, float dt)
        {
            if (celebrate)
            {
                crownTime += dt;
                float t = Mathf.Clamp01(crownTime / .68f);
                crown.rectTransform.localScale = Vector3.one * Mathf.Lerp(.55f, 1f, t) *
                    (1f + .46f * Mathf.Sin(Mathf.PI * t));
                if (t >= 1f)
                {
                    celebrate = false;
                    state.CompleteCelebration(territory);
                }
            }

            if (!reveal)
                return;
            revealTime += dt;
            float clear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, 1.45f, revealTime));
            ApplyVeil(clear);
            lockFrame.rectTransform.localRotation = Quaternion.Euler(0, 0,
                Mathf.Sin(revealTime * 49f) * 10f * (1f - clear));
            if (clear < 1f)
                return;
            reveal = false;
            lockFrame.rectTransform.localRotation = Quaternion.identity;
            state.CompleteReveal(territory);
            RefreshMarkers(state);
        }

        private void RefreshMarkers(WorldMapProgress state)
        {
            foreach (var (landmark, image) in points)
            {
                image.enabled = !reveal && state.IsDiscovered(territory, landmark);
                if (landmark.kind == WorldMapCatalog.LandmarkKind.Bridge)
                    image.color = state.Resolved(landmark) ? new Color(.56f, 1, .61f) : new Color(1, .38f, .16f);
                if (territory.access == WorldMapCatalog.Access.RuinedGate && image.enabled)
                    image.color = state.Resolved(landmark) ? new Color(.67f, .74f, .71f, .6f) : Color.white;
            }
        }

        private void ApplyVeil(float clear)
        {
            island.color = Color.Lerp(islandTint, Color.white, clear);
            fog.color = new Color(fogTint.r, fogTint.g, fogTint.b, fogTint.a * (1f - clear));
            fog.rectTransform.localScale = Vector3.one * (1f + clear * .25f);
            fog.enabled = clear < 1f;
            lockFrame.enabled = lockSkull.enabled = clear < .55f;
            lockFrame.rectTransform.localScale = Vector3.one * (1f + .12f * Mathf.Sin(clear * Mathf.PI));
        }
    }
}
