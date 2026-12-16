using TMPro;
using UnityEngine;

namespace MonsterDigger.Creatures
{
    internal sealed class GroundPower
    {
        internal readonly Transform Root;
        private readonly TextMeshPro label;
        private int last = -1;
        private readonly int target;
        internal GroundPower(ArmySector sector, Transform parent, Vector3 position, int required, bool workers = false)
        {
            target = required;
            Root = new GameObject("Power • party / goal").transform;
            Root.SetPositionAndRotation(position + Vector3.up * .075f, Quaternion.Euler(90, 0, 0));
            Root.SetParent(parent, true);
            void Sprite(string name, Sprite art, Vector2 size, float x, float depth, Color color)
            {
                if (art == null) return;
                var r = new GameObject(name).AddComponent<SpriteRenderer>();
                r.sprite = art;
                // Transparent sprites otherwise sort by distance to their individual centres.
                r.sortingOrder = depth < 0 ? 2 : depth == 0 ? 1 : 0;
                r.color = color;
                r.transform.SetParent(Root, false);
                r.transform.localPosition = new Vector3(x, 0, depth);
                r.transform.localScale = new Vector3(size.x / art.bounds.size.x, size.y / art.bounds.size.y, 1);
            }
            Sprite("Trim", ArmyCombat.SpriteUtility.White, new Vector2(2.44f, .85f), 0, .016f, new Color(.86f,.57f,.24f,.94f));
            Sprite("Inlay", ArmyCombat.SpriteUtility.White, new Vector2(2.38f, .78f), 0, 0, new Color(.12f,.09f,.18f,.98f));
            Sprite("Goal", workers ? sector.dangerIcon : sector.forceSprite, Vector2.one * .59f, -.83f, -.02f, Color.white);
            label = new GameObject("Your power / required power").AddComponent<TextMeshPro>();
            label.transform.SetParent(Root, false);
            label.transform.localPosition = new Vector3(.31f, 0, -.025f);
            label.rectTransform.sizeDelta = new Vector2(1.70f,.75f);
            if (sector.forceFont != null) label.font = sector.forceFont;
            label.sortingOrder = 3;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 2.4f;
            label.fontSizeMax = 5.2f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Root.gameObject.SetActive(false);
        }

        internal void Show(bool visible, int power)
        {
            if (Root.gameObject.activeSelf != visible) Root.gameObject.SetActive(visible);
            if (!visible || last == power) return;
            last = power;
            label.text = $"<color=#{(power >= target ? "84FF99" : "FF8976")}>{power}</color> / {target}";
        }
    }
}
