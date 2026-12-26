using Brototo.Gameplay;
using MonsterDigger.Creatures;
using TMPro;
using UnityEngine;
using UI = MonsterDigger.WorldMap.WorldMapUi;

namespace MonsterDigger.Exploration
{
    [DefaultExecutionOrder(150)]
    public sealed class LegendaryDigOffer : MonoBehaviour
    {
        private const float TapReach = .78f;
        private const float ApproachDistance = .55f;
        private const float StandToDigDelay = .45f;

        [SerializeField] private GravediggerExploration exploration;
        [SerializeField] private LaboratoryController laboratory;
        [SerializeField] private BackgroundPause pause;
        [SerializeField] private ExplorationHud hud;
        [SerializeField] private Sprite soil, discovery;

        private Transform ground;
        private RectTransform patch, panel;
        private TMP_Text prompt;
        private float timeInReach;

        private bool Available => ground != null && isActiveAndEnabled && !exploration.LegendaryDigClaimed &&
            pause.CanOpenMenu && laboratory.CanOpenWorldMap && !laboratory.InCombat && !exploration.IsDigging;

        private bool CanStart => Available && exploration.CanReceiveParts &&
            (!exploration.LegendaryDigReadyToClaim || laboratory.AdReady);

        private void Start()
        {
            var part = exploration.PrepareLegendaryDig(transform.position, laboratory);
            if (part == null) return;

            ground = new GameObject("Legendary ground marker").transform;
            ground.SetParent(transform, false);
            ground.localPosition = Vector3.up * .045f;
            var soilBoard = UI.Box(ground, "Dig patch", new Vector2(220, 180));
            soilBoard.localRotation = Quaternion.Euler(90f, 0f, 0f);
            soilBoard.localScale = Vector3.one * .006f;
            var canvas = soilBoard.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 4;

            patch = UI.Picture(soilBoard, "Disturbed soil", soil, soilBoard.sizeDelta).rectTransform;
            UI.Picture(soilBoard, "Gold dig marker", discovery, Vector2.one * 165).color = part.RarityColor;

            // Both the patch and the cage-style offer lie on the same picking plane.
            panel = UI.RewardedBoard(ground, "Dig for video", new Vector3(.22f, 0f, -1.09f), 90f, new Vector2(420, 218));
            var font = laboratory.Sector.forceFont;
            UI.Picture(panel, "Video", hud.AdIcon, Vector2.one * 80, new Vector2(-145, 39));
            UI.Label(panel, font, "LEGENDARY", 48, new Vector2(290, 92), new Vector2(46, 39)).color = UI.RewardedGold;
            prompt = UI.Label(panel, font, "STAND TO DIG", 43, new Vector2(350, 78), new Vector2(0, -51));
            Refresh();
        }

        private void Update()
        {
            Refresh();
            if (!Available || PlayerOffset.sqrMagnitude > TapReach * TapReach || !exploration.CanStartLegendaryDigOnFoot)
            {
                timeInReach = 0f;
                return;
            }
            timeInReach += Time.deltaTime;
            if (timeInReach >= StandToDigDelay)
            {
                timeInReach = 0f;
                exploration.StartLegendaryDig(watchAfterDig: false);
            }
        }

        private void OnDisable()
        {
            timeInReach = 0f;
            if (ground != null) ground.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            if (ground == null) return;
            bool visible = Available;
            if (ground.gameObject.activeSelf != visible) ground.gameObject.SetActive(visible);
            if (visible)
            {
                string text = "STAND TO DIG";
                if (!exploration.CanReceiveParts) text = "UNAVAILABLE";
                else if (exploration.LegendaryDigReadyToClaim) text = laboratory.AdReady ? "WATCH VIDEO" : "NO AD";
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
            Vector3 offset = PlayerOffset;
            if (offset.sqrMagnitude > TapReach * TapReach)
                destination = transform.position + offset.normalized * ApproachDistance;
            return true;
        }

        internal void DigAtArrival()
        {
            if (TryGetApproach(out var remaining) && !remaining.HasValue)
                exploration.StartLegendaryDig(watchAfterDig: true);
        }

        private Vector3 PlayerOffset => Vector3.ProjectOnPlane(exploration.PlayerPosition - transform.position, Vector3.up);
    }
}
