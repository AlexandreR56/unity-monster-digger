using MonsterDigger.Creatures;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed class ExcavationSite : MonoBehaviour
    {
        internal enum Stage { Buried, Revealed, Unearthed, Carried, Stored }

        [SerializeField] private string siteId;
        [SerializeField] private GameObject sectorGates;
        [SerializeField] private GameObject mound;
        [SerializeField] private GameObject findGlow;
        [SerializeField] private SpriteRenderer hole;
        [SerializeField] private LineRenderer hint;
        [SerializeField] private LineRenderer progress;
        [SerializeField] private Transform find;
        [SerializeField] private bool rare;
        [SerializeField] private BodyPartDefinition anatomy;
        [SerializeField] private SpriteRenderer discoveryMarker;
        [SerializeField] private SpriteRenderer soil;
        [SerializeField] private SpriteRenderer spoil;
        [SerializeField] private Sprite[] impacts;
        [SerializeField] private MeshFilter anatomyMesh;
        [SerializeField] private MeshRenderer anatomyRenderer;
        [SerializeField, Min(.38f)] private float revealDuration = .58f;
        [SerializeField, Min(0f)] private float confirmationDuration = .30f;

        private Stage stage;
        private Vector3 moundScale;
        private Vector3 findScale;
        private float revealTime;
        private float flightTime;
        private Vector3 flightStart;
        private Vector3 carriedOffset;
        private int depth;
        private bool excavating;
        private float soilKick;
        private Vector3 soilSize, markerSize;
        private Vector3 spoilSize, airDirection;
        private float showcaseSide = 1f;
        private Quaternion airRotation;
        private Camera view;
        private MaterialPropertyBlock anatomyLight;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private const float PickupFlight = .30f;

        internal string SiteId => siteId;
        internal bool Accessible => sectorGates == null || !sectorGates.activeInHierarchy;
        internal bool Rare => rare;
        internal bool ShowcaseRare => rare || (anatomy != null && anatomy.Rarity >= PartRarity.Rare);
        internal bool IsSkull => find.name == "skull";
        internal BodyPartDefinition Anatomy => anatomy;
        internal Stage State => stage;
        internal bool ReadyToCollect => stage == Stage.Unearthed && flightTime >= RevealTime * .84f;
        private float RevealTime => revealDuration + (ShowcaseRare ? .14f : 0f);
        internal bool Confirmed => discoveryMarker == null || revealTime >= confirmationDuration;
        internal Vector3 Surface => transform.position;
        internal Color SoilTint { get; private set; } = Color.white;

        public void Configure(string id, GameObject lockGroup, GameObject earth, SpriteRenderer finishedHole,
            LineRenderer indicator, LineRenderer fill, Transform item, bool isRare)
        {
            siteId = id;
            sectorGates = lockGroup;
            mound = earth;
            ConfigureHole(finishedHole);
            hint = indicator;
            progress = fill;
            find = item;
            rare = isRare;
        }

        public void ConfigureHole(SpriteRenderer finishedHole) => hole = finishedHole;

        internal void PaintHole(ExcavationHolePalette palette)
        {
            hole.sprite = palette.At(Surface, out Color soilTint);
            SoilTint = soilTint;
            hole.transform.localScale = Vector3.one * (1.24f / hole.sprite.bounds.size.x);
            if (spoil != null)
                spoil.color = SoilTint;
        }

        internal void Prepare(Camera presentationView)
        {
            view = presentationView;
            moundScale = mound.transform.localScale;
            findScale = find.localScale;
            if (discoveryMarker != null)
                markerSize = discoveryMarker.transform.localScale;
            if (soil != null)
                soilSize = soil.transform.localScale;
            if (spoil != null)
                spoilSize = spoil.transform.localScale;
            if (anatomy != null && anatomyMesh != null)
                PrepareAnatomy();
            SetStage(Stage.Buried, null, 0, false);
        }

        private void PrepareAnatomy()
        {
            var mesh = anatomy.Mesh;
            Bounds bounds = mesh.bounds;
            var visual = anatomyMesh.transform;
            visual.localRotation = Quaternion.Euler(-90, 0, 0);
            float size = .54f / Mathf.Max(.01f, Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)));
            // The existing pickup transform carries the mesh and keeps the saved site identity.
            visual.localScale = Vector3.one * size / findScale.x;
            visual.localPosition = -(visual.localRotation * (bounds.center * visual.localScale.x));
            anatomyMesh.sharedMesh = mesh;
            anatomyRenderer.sharedMaterial = anatomy.Materials[0];
        }

        internal void SetStage(Stage next, Transform bag, int slot, bool animate)
        {
            flightStart = find.position;
            stage = next;
            excavating = false;
            revealTime = 0;
            flightTime = animate ? 0 : RevealTime;
            SetDigProgress(0f);

            if (next == Stage.Carried)
            {
                carriedOffset = new Vector3((slot % 2 == 0 ? -.05f : .05f), .045f * slot, -.027f * slot);
                find.SetParent(bag, false);
                find.localPosition = carriedOffset;
                find.localRotation = Quaternion.Euler(9f, slot * 47f, (slot % 2 == 0 ? -18 : 18));
                find.localScale = findScale * .51f;
                if (animate)
                    find.position = flightStart;
            }
            else
            {
                find.SetParent(transform, false);
                find.localScale = findScale;
                find.localPosition = Vector3.up * (animate && next == Stage.Unearthed ? .015f : .24f);
                find.localRotation = Quaternion.identity;
                if (next == Stage.Unearthed && view != null)
                {
                    airDirection = Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized * showcaseSide;
                    Vector3 bearing = Vector3.ProjectOnPlane(view.transform.position - Surface, Vector3.up);
                    airRotation = Quaternion.LookRotation(bearing.sqrMagnitude > .01f ? bearing : Vector3.forward);
                }
            }
            RefreshVisibility();
            if (anatomyRenderer != null && (next is Stage.Carried or Stage.Unearthed))
            {
                anatomyLight ??= new MaterialPropertyBlock();
                anatomyRenderer.GetPropertyBlock(anatomyLight, 0);
                anatomyLight.SetColor(Emission, next == Stage.Unearthed ?
                    new Color(.72f, .58f, .39f) : new Color(.14f, .11f, .13f));
                anatomyRenderer.SetPropertyBlock(anatomyLight, 0);
            }
        }

        internal void RefreshVisibility()
        {
            bool open = Accessible;
            bool marked = stage == Stage.Revealed && open && !excavating;
            SetActive(mound, discoveryMarker == null && marked);
            hole.enabled = open && (stage >= Stage.Unearthed || (stage == Stage.Revealed && depth >= 2));
            hint.enabled = marked;
            if (discoveryMarker != null)
            {
                discoveryMarker.enabled = marked;
                soil.enabled = stage == Stage.Revealed && open && depth > 0;
            }
            if (findGlow != null)
                SetActive(findGlow, marked || (open && stage == Stage.Unearthed));
            if (spoil != null)
                spoil.enabled = open && (depth > 0 || stage == Stage.Unearthed);
            SetActive(find.gameObject, stage == Stage.Carried || (open && (stage == Stage.Unearthed ||
                (stage == Stage.Revealed && depth >= 3 && anatomyMesh != null))));
        }

        internal void SetDigProgress(float amount)
        {
            if (discoveryMarker != null)
            {
                progress.enabled = false;
                if (amount <= 0 && depth != 0)
                {
                    depth = 0;
                    RefreshVisibility();
                }
                return;
            }
            progress.enabled = amount > 0f && Accessible;
            if (progress.enabled)
                GroundTrace.Arc(progress, Vector3.up * .045f, .68f, amount, 36);
            mound.transform.localScale = Vector3.Scale(moundScale, new Vector3(1f + .12f * amount, 1f - .48f * amount, 1f + .12f * amount));
        }

        internal void BeginDig(Vector3 playerPosition)
        {
            excavating = true;
            if (view != null)
                showcaseSide = Vector3.Dot(playerPosition - Surface, view.transform.right) > 0f ? -1f : 1f;
            if (soil == null)
                return;
            discoveryMarker.enabled = false;
            hint.enabled = false;
            if (findGlow != null)
                SetActive(findGlow, false);
            if (spoil != null)
            {
                Vector3 heading = Vector3.ProjectOnPlane(Surface - playerPosition, Vector3.up).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, heading);
                spoil.transform.position = Surface + Vector3.up * .047f + side * .63f + heading * .17f;
            }
        }

        internal void ResetDig()
        {
            excavating = false;
            SetDigProgress(0f);
            RefreshVisibility();
        }

        internal void ShowImpact(int stroke)
        {
            if (soil == null)
                return;
            depth = stroke;
            soil.sprite = impacts[Mathf.Min(impacts.Length - 1, stroke - 1)];
            soilKick = 1f;
            if (spoil != null)
                spoil.transform.localScale = spoilSize * Mathf.Lerp(.48f, 1.04f, (stroke - 1) * .5f);
            hole.color = new Color(1, 1, 1, stroke == 2 ? .72f : 1f);
            if (stroke == 3)
            {
                find.localPosition = Vector3.up * .018f;
                find.localScale = findScale * .72f;
                find.localRotation = Quaternion.Euler(8f, 32f, -14f);
            }
            RefreshVisibility();
        }

        private void Update()
        {
            if (stage == Stage.Revealed && Accessible)
            {
                revealTime += Time.deltaTime;
                if (discoveryMarker != null && discoveryMarker.enabled)
                {
                    discoveryMarker.transform.localScale = markerSize * (1f + .065f * Mathf.Sin(revealTime * 5.6f));
                    hint.transform.localScale = Vector3.one * (1f + .045f * Mathf.Sin(revealTime * 5.6f));
                }
                else if (hint.enabled)
                    hint.transform.localScale = Vector3.one * (1f + .09f * Mathf.Sin(revealTime * 6.8f));
                if (soil != null && soil.enabled && soilKick > 0)
                {
                    soilKick = Mathf.MoveTowards(soilKick, 0f, Time.deltaTime * 5f);
                    soil.transform.localScale = soilSize * (1f + .13f * soilKick);
                }
            }

            if (stage == Stage.Unearthed && Accessible)
            {
                flightTime = Mathf.Min(flightTime + Time.deltaTime, RevealTime);
                float t = flightTime / RevealTime;
                float hop = Mathf.Sin(t * Mathf.PI);
                find.localPosition = Vector3.up * (Mathf.Lerp(.015f, .37f, t) + hop * (ShowcaseRare ? 1.18f : .91f)
                    + (t >= 1f ? .038f * Mathf.Sin(Time.time * 5f) : 0f))
                    + airDirection * (.43f * hop);
                find.localScale = findScale * (1f + .40f * hop);
                find.rotation = airRotation * Quaternion.Euler(-17f, Mathf.Lerp(-48f, 24f, t), -17f * hop);
            }
            else if (stage == Stage.Carried && flightTime < PickupFlight)
            {
                flightTime = Mathf.Min(flightTime + Time.deltaTime, PickupFlight);
                float t = Mathf.SmoothStep(0f, 1f, flightTime / PickupFlight);
                Vector3 end = find.parent.TransformPoint(carriedOffset);
                find.position = Vector3.Lerp(flightStart, end, t) + Vector3.up * (.22f * Mathf.Sin(t * Mathf.PI));
            }
        }

        private static void SetActive(GameObject item, bool active)
        {
            if (item.activeSelf != active)
                item.SetActive(active);
        }
    }

    internal static class GroundTrace
    {
        internal static void Arc(LineRenderer line, Vector3 center, float radius, float fraction, int steps)
        {
            int count = Mathf.Max(2, Mathf.CeilToInt(steps * fraction) + 1);
            line.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                float angle = 2f * Mathf.PI * fraction * i / (count - 1);
                line.SetPosition(i, center + new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius));
            }
        }
    }
}
