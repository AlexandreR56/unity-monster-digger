using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.Creatures
{
    public sealed class LaboratoryGauge : MonoBehaviour
    {
        [SerializeField] private Image[] segments;
        [SerializeField] private TMP_Text number;
        [SerializeField, Min(1f)] private float scale = 32f;
        private float displayed, target;
        private float highlight;
        private Color segmentColor;

        private void Awake() => segmentColor = segments[0].color;

        internal void Present(int value, bool immediate = false)
        {
            number.text = value.ToString();
            // Keep the display monotonic while reserving its last segments for stronger families.
            float fraction = value <= scale ? .78f * value / scale : 1f - .22f * scale / value;
            float steps = Mathf.Clamp01(fraction) * segments.Length;
            if (!immediate && steps > target)
                highlight = 1f;
            target = steps;
            if (immediate)
            {
                displayed = target;
                Paint();
            }
        }

        private void Update()
        {
            if (displayed == target && highlight <= 0f)
                return;
            displayed = Mathf.MoveTowards(displayed, target, segments.Length * 3.15f * Time.deltaTime);
            highlight = Mathf.MoveTowards(highlight, 0f, Time.deltaTime * 3.6f);
            Paint();
        }

        private void Paint()
        {
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i].fillAmount = Mathf.Clamp01(displayed - i);
                segments[i].color = Color.Lerp(segmentColor, Color.white, highlight * .38f);
            }
        }
    }
}
