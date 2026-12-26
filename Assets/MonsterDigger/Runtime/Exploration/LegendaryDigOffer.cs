using Brototo.Gameplay;
using MonsterDigger.Creatures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UI = MonsterDigger.WorldMap.WorldMapUi;

namespace MonsterDigger.Exploration
{
    [DefaultExecutionOrder(150)]
    public sealed class LegendaryDigOffer : MonoBehaviour
    {
        private const float TapReach = .78f;
        private const float ApproachDistance = .55f;

        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private LaboratoryController laboratory;
        [SerializeField] private BackgroundPause pause;
        [SerializeField] private ExplorationHud hud;
        [SerializeField] private Sprite soil, discovery;

        private RectTransform ground, patch, panel;
        private TMP_Text prompt;

        private bool Available => ground != null && isActiveAndEnabled && !exploration.LegendaryDigClaimed &&
            pause.CanOpenMenu && laboratory.CanOpenWorldMap && !laboratory.InCombat && !exploration.IsDigging;

        private bool CanStart => Available && exploration.CanReceiveParts && laboratory.AdReady;

        private void Start()
        {
            var part = exploration.PrepareLegendaryDig(transform.position, laboratory);
            if (part == null) return;

            ground = UI.Box(transform, "Legendary ground marker", new Vector2(406, 440));
            ground.SetLocalPositionAndRotation(Vector3.up * .045f, Quaternion.Euler(90f, 0f, 0f));
            ground.localScale = Vector3.one * .006f;
            var canvas = ground.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 4;

            patch = UI.Picture(ground, "Disturbed soil", soil, new Vector2(220, 180)).rectTransform;
            UI.Picture(ground, "Gold dig marker", discovery, Vector2.one * 165).color = part.RarityColor;

            var plaque = UI.Picture(ground, "Black panel", hud.BagFrame, new Vector2(406, 132), new Vector2(0, -154));
            plaque.type = Image.Type.Sliced;
            plaque.color = Color.black;
            panel = plaque.rectTransform;
            var title = UI.Label(panel, hud.LabelFont, "LEGENDARY", 44,
                new Vector2(262, 56), new Vector2(30, 26));
            title.color = part.RarityColor;
            prompt = UI.Label(panel, hud.LabelFont, "DIG FOR REWARD", 23,
                new Vector2(245, 42), new Vector2(15, -29));
            UI.Picture(panel, "Rewarded video", hud.AdIcon, Vector2.one * 45, new Vector2(164, -29));
            UI.Picture(panel, "Legendary item", part.Icon, Vector2.one * 94, new Vector2(-146, 0));
            Refresh();
        }

        private void Update() => Refresh();

        private void OnDisable()
        {
            if (ground != null) ground.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if (ground == null) return;
            bool visible = Available;
            if (ground.gameObject.activeSelf != visible) ground.gameObject.SetActive(visible);
            if (visible)
            {
                string text = !exploration.CanReceiveParts ? "UNAVAILABLE" :
                    !laboratory.AdReady ? "VIDEO UNAVAILABLE" :
                    exploration.LegendaryDigReadyToClaim ? "WATCH VIDEO" : "DIG FOR REWARD";
                if (prompt.text != text) prompt.text = text;
            }
        }

        internal bool Contains(Ray ray)
        {
            if (!Available) return false;
            var plane = new Plane(Vector3.up, ground.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            Vector3 point = ray.GetPoint(distance);
            return patch.rect.Contains(patch.InverseTransformPoint(point)) || panel.rect.Contains(panel.InverseTransformPoint(point));
        }

        internal bool TryGetApproach(out Vector3? destination)
        {
            destination = null;
            if (!CanStart) return false;
            Vector3 offset = exploration.PlayerPosition - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > TapReach * TapReach)
                destination = transform.position + offset.normalized * ApproachDistance;
            return true;
        }

        internal void DigAtArrival()
        {
            if (TryGetApproach(out var remaining) && !remaining.HasValue)
                exploration.StartLegendaryDig();
        }
    }
}
