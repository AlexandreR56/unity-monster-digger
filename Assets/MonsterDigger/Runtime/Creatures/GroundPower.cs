using TMPro;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal sealed class GroundPower
    {
        internal enum Purpose { Boss, TombPower, TombWorkers }

        internal readonly Transform Root;
        private readonly TextMeshPro label;
        private int last = -1;
        private int target;
        internal int Target => target;
        private readonly bool recommendation;

        internal GroundPower(ArmySector sector, Transform parent, Vector3 position, int target, Purpose purpose)
        {
            this.target = target;
            recommendation = purpose == Purpose.Boss;
            Root = new GameObject("Power • party / goal").transform;
            Root.SetPositionAndRotation(position + Vector3.up * .075f, Quaternion.Euler(90, 0, 0));
            Root.SetParent(parent, true);
            void Sprite(string name, Sprite art, Vector2 size, float x, float depth, Color color, float y = 0f, int order = 2)
            {
                if (art == null) return;
                var r = new GameObject(name).AddComponent<SpriteRenderer>();
                r.sprite = art;
                // Transparent sprites otherwise sort by distance to their individual centres.
                r.sortingOrder = depth < 0 ? order : depth == 0 ? 1 : 0;
                r.color = color;
                r.transform.SetParent(Root, false);
                r.transform.localPosition = new Vector3(x, y, depth);
                r.transform.localScale = new Vector3(size.x / art.bounds.size.x, size.y / art.bounds.size.y, 1);
            }
            var panel = new Vector2(2.44f, recommendation ? 1.36f : .85f);
            Sprite("Trim", ArmyCombat.SpriteUtility.White, panel, 0, .016f, new Color(.86f,.57f,.24f,.94f));
            Sprite("Inlay", ArmyCombat.SpriteUtility.White, panel - new Vector2(.06f,.07f), 0, 0, new Color(.12f,.09f,.18f,.98f));
            var icon = purpose == Purpose.TombWorkers ? sector.dangerIcon : sector.forceSprite;
            var size = Vector2.one * .62f;
            const float iconX = -.83f;
            const float edge = .022f;
            for (int i = 0; i < 4; i++)
                Sprite("Icon outline", icon, size, iconX + ((i & 1) == 0 ? -edge : edge),
                    -.01f, Color.black, (i & 2) == 0 ? -edge : edge);
            Sprite("Goal", icon, size, iconX, -.02f, Color.white, order: 3);
            label = new GameObject(recommendation ? "Recommended power" : "Tomb requirement").AddComponent<TextMeshPro>();
            label.transform.SetParent(Root, false);
            label.transform.localPosition = new Vector3(.31f, 0, -.025f);
            label.rectTransform.sizeDelta = new Vector2(1.70f, recommendation ? 1.20f : .75f);
            if (sector.forceFont != null) label.font = sector.forceFont;
            label.sortingOrder = 3;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 2.4f;
            label.fontSizeMax = 5.2f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Root.gameObject.SetActive(false);
        }

        internal void SetTarget(int value)
        {
            target = value;
            last = -1;
        }

        internal void Countdown(int seconds)
        {
            if (!Root.gameObject.activeSelf) Root.gameObject.SetActive(true);
            if (last == -seconds - 1) return;
            last = -seconds - 1;
            label.text = $"<color=#FFD473>{seconds / 60}:{seconds % 60:00}</color>\n<size=75%>{target}</size>";
        }

        internal void Show(bool visible, int power)
        {
            if (Root.gameObject.activeSelf != visible) Root.gameObject.SetActive(visible);
            if (!visible || last == power) return;
            last = power;
            string color = power >= target ? "84FF99" : "FF8976";
            string score = $"<color=#{color}>{power}</color> / {target}";
            label.text = recommendation ? $"{score}\n<size=75%>{Difficulty(power)}</size>" : score;
        }

        private string Difficulty(int power)
        {
            float ratio = (float)power / target;
            return ratio switch
            {
                >= 1.25f => "EASY",
                >= 1f => "NORMAL",
                >= .75f => "HARD",
                _ => "VERY HARD"
            };
        }
    }
}
