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

        private Stage stage;
        private Vector3 moundScale;
        private Vector3 findScale;
        private float revealTime;
        private float flightTime;
        private Vector3 flightStart;
        private Vector3 carriedOffset;
        private const float FlightDuration = .38f;

        internal string SiteId => siteId;
        internal bool Accessible => sectorGates == null || !sectorGates.activeInHierarchy;
        internal bool Rare => rare;
        internal bool IsSkull => find.name == "skull";
        internal BodyPartDefinition Anatomy => anatomy;
        internal Stage State => stage;
        internal bool ReadyToCollect => stage == Stage.Unearthed && flightTime >= FlightDuration;
        internal Vector3 Surface => transform.position;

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
            hole.sprite = palette.At(Surface);
            hole.transform.localScale = Vector3.one * (1.24f / hole.sprite.bounds.size.x);
        }

        internal void Prepare()
        {
            moundScale = mound.transform.localScale;
            findScale = find.localScale;
            SetStage(Stage.Buried, null, 0, false);
        }

        internal void SetStage(Stage next, Transform bag, int slot, bool animate)
        {
            flightStart = find.position;
            stage = next;
            revealTime = 0;
            flightTime = animate ? 0 : FlightDuration;
            SetDigProgress(0f);

            if (next == Stage.Carried)
            {
                carriedOffset = new Vector3((slot % 2 == 0 ? -.05f : .05f), .045f * slot, -.027f * slot);
                find.SetParent(bag, false);
                find.localPosition = carriedOffset;
                find.localRotation = Quaternion.Euler(9f, slot * 47f, (slot % 2 == 0 ? -18 : 18));
                find.localScale = findScale * .63f;
                if (animate)
                    find.position = flightStart;
            }
            else
            {
                find.SetParent(transform, false);
                find.localScale = findScale;
                find.localPosition = Vector3.up * (animate && next == Stage.Unearthed ? -.1f : .22f);
                find.localRotation = Quaternion.identity;
            }
            RefreshVisibility();
        }

        internal void RefreshVisibility()
        {
            bool open = Accessible;
            SetActive(mound, stage == Stage.Revealed && open);
            hole.enabled = stage >= Stage.Unearthed && open;
            hint.enabled = stage == Stage.Revealed && open;
            if (findGlow != null)
                SetActive(findGlow, open && (stage == Stage.Revealed || stage == Stage.Unearthed));
            SetActive(find.gameObject, stage == Stage.Carried || (stage == Stage.Unearthed && open));
        }

        internal void SetDigProgress(float amount)
        {
            progress.enabled = amount > 0f && Accessible;
            if (progress.enabled)
                GroundTrace.Arc(progress, Vector3.up * .045f, .68f, amount, 36);
            mound.transform.localScale = Vector3.Scale(moundScale, new Vector3(1f + .12f * amount, 1f - .48f * amount, 1f + .12f * amount));
        }

        private void Update()
        {
            if (stage == Stage.Revealed && Accessible)
            {
                revealTime += Time.deltaTime;
                hint.transform.localScale = Vector3.one * (1f + .09f * Mathf.Sin(revealTime * 6.8f));
            }

            if (stage == Stage.Unearthed && Accessible)
            {
                flightTime = Mathf.Min(flightTime + Time.deltaTime, FlightDuration);
                float t = flightTime / FlightDuration;
                float hop = Mathf.Sin(t * Mathf.PI);
                find.localPosition = Vector3.up * (Mathf.Lerp(-.1f, .22f, t) + hop * (rare ? .86f : .72f)
                    + (t >= 1f ? .028f * Mathf.Sin(Time.time * 5f) : 0f))
                    + Vector3.right * (.32f * hop);
                find.localRotation = Quaternion.Euler(15f * hop, Time.time * 100f, 20f * hop);
            }
            else if (stage == Stage.Carried && flightTime < FlightDuration)
            {
                flightTime = Mathf.Min(flightTime + Time.deltaTime, FlightDuration);
                float t = Mathf.SmoothStep(0f, 1f, flightTime / FlightDuration);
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
