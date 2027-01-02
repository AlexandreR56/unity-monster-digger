using MonsterDigger.Creatures;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    public sealed class ExcavationSite : MonoBehaviour
    {
        internal enum Stage { Buried, Revealed, Unearthed, Carried, Stored, Dropped, Expired }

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
        [SerializeField, Range(1.3f, 1.8f)] private float presentationScale = 1.55f;
        [SerializeField] private Vector3 presentationAngles;
        [SerializeField, Min(0f)] private float confirmationDuration = .30f;

        private Stage stage;
        internal int LootZone { get; set; } = -1;
        internal bool GroundUnclaimedReward { get; set; }
        private bool RewardRestsOnGround => GroundUnclaimedReward && !presentingAnatomy;
        internal Color FindColor => anatomy != null ? anatomy.RarityColor : Color.white;
        internal bool Golden => anatomy != null && anatomy.Rarity == PartRarity.Legendary;
        private Outline silhouette;

        internal bool IsCombatDrop { get; private set; }
        internal long ReturnAfterUtc;
        internal ExcavationSite[] TombLoot;
        internal int RematchWins;
        private Vector3 moundScale;
        private Vector3 findScale;
        private float revealTime;
        private float flightTime;
        private Quaternion authoredHoleRotation;
        private Vector3 flightStart;
        private Vector3 carriedOffset;
        private Vector3 pickupScale, heapTarget;
        private Quaternion pickupRotation, bagRotation;
        private int depth, carrySlot = -1;
        private bool excavating;
        private bool searchVisible = true, carryVisible;
        private float soilKick;
        private Vector3 soilSize, markerSize, holeSize;
        private Vector3 spoilSize, soilRest;
        private bool presentingAnatomy, waitingForPresentation;
        private float showcaseSide = 1f;
        private Quaternion airRotation;
        private Camera view;
        private MaterialPropertyBlock anatomyLight;
        private float? fullFeedbackStart;
        private const float FullNudgeDuration = .18f;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        internal const int VisibleCarryLimit = 3;
        internal const float RewardViewportHeight = .74f, RewardViewportX = .5f;
        private const float CarryScale = .41f;
        private const float PickupFlight = .30f;
        private const float ExtractionFlight = .18f;
        private const float AnatomyHoldDuration = 2f;

        internal string SiteId => siteId;
        internal bool Accessible => sectorGates == null || !sectorGates.activeInHierarchy;
        internal bool Rare => rare;
        internal bool ShowcaseRare => rare || (anatomy != null && anatomy.Rarity >= PartRarity.Rare);
        internal bool IsSkull => find.name == "skull";
        internal BodyPartDefinition Anatomy => anatomy;
        internal Stage State => stage;
        internal Vector3 DiscardPosition { get; private set; }
        internal float SecondsLeft { get; set; }
        internal bool LeftPickupRange { get; set; }

        internal bool TryStartFullFeedback()
        {
            if (fullFeedbackStart.HasValue) return false;
            fullFeedbackStart = Time.time;
            return true;
        }

        internal void ClearFullFeedback() => fullFeedbackStart = null;

        internal void PlaceDiscard(Vector3 position, float remaining, bool leftRange)
        {
            DiscardPosition = position;
            SecondsLeft = remaining;
            LeftPickupRange = leftRange;
            SetStage(Stage.Dropped, null, 0, false);
            find.position = position + Vector3.up * .65f;
            find.localScale = findScale * 1.4f;
        }

        internal bool ReadyToCollect => stage == Stage.Unearthed && !waitingForPresentation && flightTime >= RevealTime;
        private float RevealTime => ExtractionFlight + (presentingAnatomy ? AnatomyHoldDuration :
            revealDuration + (ShowcaseRare ? .12f : 0f));
        internal bool HasAnatomyPresentation => stage == Stage.Unearthed && presentingAnatomy;
        internal bool ShowingAnatomy => HasAnatomyPresentation && !ReadyToCollect;
        internal float ExtractionProgress => Mathf.Clamp01(flightTime / ExtractionFlight);
        internal Bounds AnatomyBounds => anatomyRenderer.bounds;
        internal bool TryHitUnearthedReward(Ray ray, out float distance)
        {
            distance = 0f;
            if (!ReadyToCollect || !Accessible || anatomyRenderer == null ||
                !anatomyRenderer.enabled || !anatomyRenderer.gameObject.activeInHierarchy) return false;
            var bounds = AnatomyBounds;
            bounds.Expand(.2f);
            return bounds.IntersectRay(ray, out distance);
        }
        internal bool Confirmed => discoveryMarker == null || revealTime >= confirmationDuration;
        internal Vector3 Surface => transform.position;
        internal Vector3 RewardCenter { get; private set; }
        internal Vector3? VisibleReward => find.gameObject.activeInHierarchy ? find.position : null;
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

        internal void ConfigureEncounterFind(string id, BodyPartDefinition definition, bool isDrop, GameObject gate)
        {
            siteId = id;
            anatomy = definition;
            rare = definition.Rarity >= PartRarity.Rare;
            find.name = definition.Slot == AnatomicalSlot.Head ? "skull" : "bone";
            IsCombatDrop = isDrop;
            sectorGates = gate;
        }

        internal void RestoreAnatomy(BodyPartDefinition definition)
        {
            if (definition == null) return;
            anatomy = definition;
            rare = definition.Rarity >= PartRarity.Rare;
            find.name = definition.Slot == AnatomicalSlot.Head ? "skull" : "bone";
            if (anatomyMesh != null) PrepareAnatomy();
        }

        public void ConfigureHole(SpriteRenderer finishedHole) => hole = finishedHole;

        internal void PaintHole(ExcavationHolePalette palette)
        {
            hole.sprite = palette.At(Surface, out Color soilTint, SiteId?.StartsWith("sector6/dig-", System.StringComparison.Ordinal) == true);
            SoilTint = soilTint;
            float scale = 1.24f / hole.sprite.bounds.size.x;
            float variation = Mathf.Repeat(Surface.x * .31f + Surface.z * .57f, 1f);
            holeSize = new Vector3(scale * Mathf.Lerp(.92f, 1.06f, variation),
                scale * Mathf.Lerp(1.09f, .90f, variation), scale);
            hole.transform.localScale = holeSize;
            hole.transform.localRotation = Quaternion.AngleAxis(Mathf.Lerp(-26f, 26f, variation), Vector3.up) * authoredHoleRotation;
            hole.color = new Color(.90f, .85f, .80f);
            if (spoil != null)
                spoil.color = Color.Lerp(Color.white, SoilTint, .78f);
        }

        internal void Prepare(Camera presentationView)
        {
            view = presentationView;
            authoredHoleRotation = hole.transform.localRotation;
            moundScale = mound.transform.localScale;
            findScale = find.localScale;
            if (discoveryMarker != null)
                markerSize = discoveryMarker.transform.localScale * 1.22f;
            hint.widthMultiplier = Mathf.Max(.065f, hint.widthMultiplier);
            if (soil != null)
            {
                soilSize = soil.transform.localScale;
                soilRest = soil.transform.localPosition;
            }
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
            float presentationSize = anatomy.Slot is AnatomicalSlot.LeftArm or AnatomicalSlot.RightArm ? .58f : .54f;
            float size = presentationSize / Mathf.Max(.01f, Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)));
            // The existing pickup transform carries the mesh and keeps the saved site identity.
            visual.localScale = Vector3.one * size / findScale.x;
            visual.localPosition = -(visual.localRotation * (bounds.center * visual.localScale.x));
            if (silhouette != null) silhouette.enabled = false;
            anatomyMesh.sharedMesh = mesh;
            anatomyRenderer.sharedMaterial = anatomy.Materials[0];
            ShowPartOutline();
        }

        internal void SetStage(Stage next, Transform bag, int slot, bool animate, bool queued = false)
        {
            ClearFullFeedback();
            flightStart = find.position;
            pickupRotation = find.rotation;
            pickupScale = find.localScale;
            stage = next;
            waitingForPresentation = queued;
            if (next == Stage.Buried && soil != null && impacts.Length > 0)
            {
                soil.sprite = impacts[0];
                soil.transform.localPosition = soilRest;
                soil.transform.localScale = soilSize;
            }
            if (next == Stage.Revealed)
            {
                hint.startColor = hint.endColor = FindColor;
                if (discoveryMarker != null) discoveryMarker.color = FindColor;
            }
            presentingAnatomy = next == Stage.Unearthed && animate && anatomy != null && anatomyMesh != null && anatomyRenderer != null;
            excavating = false;
            revealTime = 0;
            flightTime = animate ? 0 : RevealTime;
            SetDigProgress(0f);
            if (next == Stage.Unearthed)
            {
                hole.transform.localScale = holeSize;
                hole.color = new Color(.90f, .85f, .80f);
            }
            if (next == Stage.Unearthed && spoil != null)
            {
                heapTarget = spoilSize * 1.15f;
                if (!animate)
                    spoil.transform.localScale = heapTarget;
            }

            if (next == Stage.Carried)
            {
                carryVisible = slot < VisibleCarryLimit;
                SetCarryPose(Mathf.Min(slot, VisibleCarryLimit - 1));
                find.SetParent(bag, false);
                find.localPosition = carriedOffset;
                find.localRotation = bagRotation;
                find.localScale = findScale * CarryScale;
                if (animate)
                {
                    find.position = flightStart;
                    find.rotation = pickupRotation;
                    find.localScale = pickupScale;
                }
            }
            else
            {
                find.SetParent(transform, false);
                find.localScale = findScale;
                find.localPosition = Vector3.up * (animate && next == Stage.Unearthed ? .015f : .24f);
                find.localRotation = Quaternion.identity;
                if (next == Stage.Unearthed)
                    FrameReward();
            }
            RefreshVisibility();
            if (anatomyRenderer != null && (next is Stage.Carried or Stage.Unearthed))
            {
                anatomyLight ??= new MaterialPropertyBlock();
                anatomyRenderer.GetPropertyBlock(anatomyLight, 0);
                anatomyLight.SetColor(Emission, next == Stage.Unearthed ?
                    (ShowcaseRare ? new Color(.54f, .47f, .68f) : new Color(.62f, .55f, .44f)) :
                    new Color(.14f, .11f, .13f));
                anatomyRenderer.SetPropertyBlock(anatomyLight, 0);
            }
        }

        private void ShowPartOutline()
        {
            if (anatomyRenderer == null || anatomy == null) return;
            if (silhouette == null)
            {
                silhouette = find.GetComponent<Outline>() ?? anatomyRenderer.gameObject.AddComponent<Outline>();
                silhouette.OutlineMode = Outline.Mode.OutlineVisible;
                silhouette.OutlineWidth = 1.5f;
            }
            silhouette.OutlineColor = FindColor;
            silhouette.enabled = true;
        }

        private void FrameReward()
        {
            if (RewardRestsOnGround)
            {
                find.position = Surface;
                float bottom = anatomyRenderer != null ? anatomyRenderer.bounds.min.y : Surface.y;
                RewardCenter = Surface + Vector3.up * (Surface.y - bottom + .025f);
                find.position = RewardCenter;
                return;
            }

            float height = ShowcaseRare ? 1.005f : .855f;
            RewardCenter = Surface + Vector3.up * (height + (presentingAnatomy ? .85f : 0f));
            airRotation = Quaternion.identity;
            if (view == null)
                return;

            if (presentingAnatomy)
            {
                // At eye level the lifted piece can be above or behind the lens.
                float viewDepth = Mathf.Max(view.nearClipPlane + .65f, view.WorldToViewportPoint(RewardCenter).z);
                RewardCenter = view.ViewportToWorldPoint(new Vector3(RewardViewportX, RewardViewportHeight, viewDepth));
            }
            else if (!IsCombatDrop)
            {
                Vector3 side = Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized;
                RewardCenter += side * (.40f * showcaseSide);
            }

            Vector3 bearing = view.transform.position - RewardCenter;
            Vector3 angles = anatomy == null ? Vector3.zero : anatomy.Slot switch
            {
                AnatomicalSlot.LeftArm => new Vector3(0f, -25f, -21f),
                AnatomicalSlot.RightArm => new Vector3(0f, 25f, 21f),
                AnatomicalSlot.LeftLeg => new Vector3(-8f, -15f, -9f),
                AnatomicalSlot.RightLeg => new Vector3(-8f, 15f, 9f),
                _ => new Vector3(-8f, 0f, 0f)
            };
            airRotation = Quaternion.LookRotation(bearing, view.transform.up) * Quaternion.Euler(angles + presentationAngles);
        }

        private void SetCarryPose(int slot)
        {
            if (carrySlot == slot)
                return;
            carrySlot = slot;
            carriedOffset = slot switch
            {
                0 => new Vector3(-.070f, .018f, -.024f),
                1 => new Vector3(.075f, .038f, -.028f),
                _ => new Vector3(.012f, .104f, -.055f)
            };
            bagRotation = Quaternion.Euler(12f, slot * 36f, slot == 0 ? -15f : 15f);
        }

        internal void ShowCarried(int slot, bool visible)
        {
            if (visible)
                SetCarryPose(slot);
            if (carryVisible == visible)
                return;
            carryVisible = visible;
            RefreshVisibility();
        }

        internal void SetSearchVisible(bool show)
        {
            searchVisible = show;
            RefreshVisibility();
        }

        internal void RefreshVisibility()
        {
            bool open = Accessible;
            bool marked = searchVisible && stage == Stage.Revealed && open && !excavating;
            SetActive(mound, discoveryMarker == null && marked);
            hole.enabled = !IsCombatDrop && open && (stage >= Stage.Unearthed || (stage == Stage.Revealed && depth > 0));
            hint.enabled = marked || (excavating && open && stage == Stage.Revealed);
            if (discoveryMarker != null)
            {
                discoveryMarker.enabled = marked;
                // A small patch of disturbed earth leads to the find without revealing its rarity.
                bool trace = stage == Stage.Buried && LootZone >= 2 && !IsCombatDrop && searchVisible;
                soil.enabled = open && (trace || (stage == Stage.Revealed && depth > 0));
            }
            bool visibleReward = open && stage == Stage.Unearthed && !waitingForPresentation;
            if (findGlow != null)
                SetActive(findGlow, marked || visibleReward);
            if (spoil != null)
                spoil.enabled = !IsCombatDrop && open && (depth > 0 || stage == Stage.Unearthed);
            SetActive(find.gameObject, stage == Stage.Dropped || (stage == Stage.Carried && carryVisible) ||
                visibleReward || (open && stage == Stage.Revealed && depth >= 3 && anatomyMesh != null));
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
            hint.enabled = true;
            if (findGlow != null)
                SetActive(findGlow, false);
            if (spoil != null)
            {
                Vector3 heading = Vector3.ProjectOnPlane(Surface - playerPosition, Vector3.up).normalized;
                Vector3 side = view == null ? Vector3.Cross(Vector3.up, heading) :
                    Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized * showcaseSide;
                spoil.transform.position = Surface + Vector3.up * .047f + side * .63f + heading * .17f;
                spoil.transform.localScale = Vector3.zero;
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
            Vector3 rim = view != null ? Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized : transform.right;
            soil.transform.localPosition = soilRest + transform.InverseTransformVector(rim * (showcaseSide * .20f));
            if (spoil != null)
                heapTarget = spoilSize * Mathf.Lerp(.52f, 1.15f, (stroke - 1) * .5f);
            hole.transform.localScale = holeSize * (stroke == 1 ? .69f : stroke == 2 ? .86f : 1f);
            hole.color = stroke == 1 ? new Color(.91f, .85f, .79f, .85f) : new Color(.90f, .85f, .80f);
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
                    float confirm = Mathf.Sin(Mathf.PI * Mathf.Clamp01(revealTime / .25f));
                    discoveryMarker.transform.localScale = markerSize *
                        (1f + .22f * confirm + .045f * Mathf.Sin(revealTime * 5.6f));
                    discoveryMarker.color = Color.Lerp(FindColor, Color.white, Golden ? .42f * Mathf.Pow(Mathf.Sin(revealTime * 5f), 8f) : .15f * confirm);
                    hint.transform.localScale = Vector3.one * (1.18f + .11f * confirm + .045f * Mathf.Sin(revealTime * 5.6f));
                }
                else if (hint.enabled)
                    hint.transform.localScale = Vector3.one * (1f + .09f * Mathf.Sin(revealTime * 6.8f));
                if (soil != null && soil.enabled && soilKick > 0)
                {
                    soilKick = Mathf.MoveTowards(soilKick, 0f, Time.deltaTime * 5f);
                    soil.transform.localScale = soilSize * (1f + .13f * soilKick);
                }
            }

            if (spoil != null && spoil.enabled)
            {
                float growth = 1f - Mathf.Exp(-Time.deltaTime * 19f);
                spoil.transform.localScale = Vector3.Lerp(spoil.transform.localScale, heapTarget, growth);
            }
            if (stage == Stage.Unearthed && !waitingForPresentation && Accessible && RewardRestsOnGround)
                find.position = RewardCenter;
            else if (stage == Stage.Unearthed && !waitingForPresentation && Accessible)
            {
                flightTime = Mathf.Min(flightTime + Time.deltaTime, RevealTime);
                if (ShowingAnatomy) FrameReward();
                float rise = ExtractionProgress;
                float emerge = 1f - (1f - rise) * (1f - rise);
                float hold = Mathf.Max(0f, flightTime - ExtractionFlight);
                Vector3 opening = transform.TransformPoint(Vector3.up * .015f);
                find.position = Vector3.Lerp(opening, RewardCenter, emerge) + Vector3.up * (.045f * Mathf.Sin(hold * 8f));
                float scale = Mathf.Clamp(presentationScale + (ShowcaseRare ? .13f : 0f), 1.3f, 1.8f);
                if (presentingAnatomy && view != null)
                {
                    float depth = view.WorldToViewportPoint(RewardCenter).z;
                    float height = 2f * depth * Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad);
                    float extent = anatomy.Slot is AnatomicalSlot.LeftArm or AnatomicalSlot.RightArm ? .58f : .54f;
                    // Reserve the right quarter for the anatomical key, even on narrow phones.
                    scale = height * Mathf.Min(.23f, view.aspect * .44f) / extent;
                    scale *= 1f + .065f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(hold / .24f));
                }
                find.localScale = findScale * Mathf.Lerp(.72f, scale, emerge);
                find.rotation = airRotation * Quaternion.Euler(0f, 22f * (1f - emerge) + 5f * Mathf.Sin(hold * 5f), 0f);
            }
            else if (stage == Stage.Dropped)
            {
                find.position = DiscardPosition + Vector3.up * (.65f + .06f * Mathf.Sin(Time.time * 4f));
                find.rotation = Quaternion.Euler(0, Time.time * 50f, 0);
            }
            // A second reveal hides the bag. Finish the pickup so it cannot replay from the old camera position.
            else if (stage == Stage.Carried && (carryVisible || flightTime < PickupFlight))
            {
                if (flightTime < PickupFlight)
                {
                    flightTime = Mathf.Min(flightTime + Time.deltaTime, PickupFlight);
                    float t = Mathf.SmoothStep(0f, 1f, flightTime / PickupFlight);
                    Vector3 end = find.parent.TransformPoint(carriedOffset);
                    find.position = Vector3.Lerp(flightStart, end, t) + Vector3.up * (.22f * Mathf.Sin(t * Mathf.PI));
                    find.localScale = Vector3.Lerp(pickupScale, findScale * CarryScale, t);
                    find.rotation = Quaternion.Slerp(pickupRotation, find.parent.rotation * bagRotation, t);
                }
                else
                {
                    float blend = 1f - Mathf.Exp(-Time.deltaTime * 18f);
                    if ((find.localPosition - carriedOffset).sqrMagnitude > .000001f)
                    {
                        find.localPosition = Vector3.Lerp(find.localPosition, carriedOffset, blend);
                        find.localRotation = Quaternion.Slerp(find.localRotation, bagRotation, blend);
                    }
                    else
                    {
                        find.SetLocalPositionAndRotation(carriedOffset, bagRotation);
                    }
                }
            }

            if (fullFeedbackStart is float start && view != null)
            {
                float phase = (Time.time - start) / FullNudgeDuration;
                if (phase < 1f)
                    find.position += view.transform.right * (.035f * Mathf.Sin(Mathf.PI * phase));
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
