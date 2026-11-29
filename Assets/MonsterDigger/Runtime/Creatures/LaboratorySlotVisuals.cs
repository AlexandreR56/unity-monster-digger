using UnityEngine;

namespace MonsterDigger.Creatures
{
    public sealed class LaboratorySlotVisuals : MonoBehaviour
    {
        internal enum State { Hidden, Idle, Dimmed, Category, Compatible, Valid, Replace, ReplaceValid }

        [SerializeField] private MeshRenderer[] silhouettes;
        [SerializeField] private Rect[] masks;
        private readonly State[] states = new State[BodyPartInventory.SlotCount];
        private MaterialPropertyBlock properties;
        private float opacity;

        private static readonly int Mask = Shader.PropertyToID("_MaskRect");
        private static readonly int Fill = Shader.PropertyToID("_Fill");
        private static readonly int Line = Shader.PropertyToID("_Line");
        private static readonly int Effect = Shader.PropertyToID("_Effect");

        internal Rect ScreenBounds(int slot, Camera view)
        {
            Transform surface = silhouettes[slot].transform;
            Vector2 min = new(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new(float.NegativeInfinity, float.NegativeInfinity);
            // The remaining margin in the atlas tile is reserved for the glow.
            const float edge = .43f;
            for (int corner = 0; corner < 4; corner++)
            {
                float x = (corner & 1) == 0 ? -edge : edge;
                float y = (corner & 2) == 0 ? -edge : edge;
                Vector2 screen = view.WorldToScreenPoint(surface.TransformPoint(x, y, 0f));
                min = Vector2.Min(min, screen);
                max = Vector2.Max(max, screen);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        internal void SetOpacity(float value)
        {
            if (Mathf.Approximately(opacity, value))
                return;
            opacity = value;
            for (int i = 0; i < silhouettes.Length; i++)
                Apply(i);
        }

        internal void SetState(int slot, State state)
        {
            if (states[slot] == state)
                return;
            states[slot] = state;
            Apply(slot);
        }

        private void Apply(int slot)
        {
            var renderer = silhouettes[slot];
            State state = states[slot];
            renderer.enabled = opacity > .001f && state != State.Hidden;
            if (!renderer.enabled)
                return;

            bool replacing = state is State.Replace or State.ReplaceValid;
            bool valid = state is State.Valid or State.ReplaceValid;
            bool focus = state is State.Compatible or State.Replace || valid;
            bool category = state == State.Category;
            float contrast = state == State.Dimmed ? .26f : state == State.Idle ? .58f : 1f;
            var edgeColor = valid ? new Color(.43f, 1f, .58f) :
                focus ? new Color(.94f, .79f, 1f) :
                category ? new Color(.85f, .62f, 1f) : new Color(.73f, .46f, 1f);
            edgeColor.a = opacity * contrast * (focus ? .98f : .78f);
            var fillColor = new Color(.15f, .053f, .28f,
                replacing ? 0f : opacity * (state == State.Dimmed ? .18f : .65f));
            Rect mask = masks[slot];
            properties ??= new MaterialPropertyBlock();
            properties.SetVector(Mask, new Vector4(mask.x, mask.y, mask.width, mask.height));
            properties.SetColor(Fill, fillColor);
            properties.SetColor(Line, edgeColor);
            properties.SetVector(Effect, new Vector4(focus ? .29f : .19f, category ? .17f : 0f, replacing ? .13f : 0f, slot));
            renderer.SetPropertyBlock(properties);
        }
    }
}
