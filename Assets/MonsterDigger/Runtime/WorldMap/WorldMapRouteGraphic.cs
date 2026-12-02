using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.WorldMap
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WorldMapRouteGraphic : MaskableGraphic
    {
        internal Vector2 From, To, Bend;
        internal bool Bridge;
        private bool known;

        internal void Show(bool value)
        {
            if (known == value)
                return;
            known = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 last = From, lastSide = Side(0f);
            Color32 border = known ? new Color32(49, 31, 69, 255) : new Color32(30, 21, 65, 255);
            Color32 surface = known ? new Color32(194, 139, 90, 255) : new Color32(104, 76, 134, 255);
            const int segments = 22;
            for (int i = 1; i <= segments; i++)
            {
                float t = (float)i / segments;
                Vector2 next = Point(t), side = Side(t);
                float variation = Bridge ? 0f : Mathf.Sin(t * 15f) * 2.3f;
                Color32 shade = Color.Lerp(surface, border, .045f + .085f * Mathf.Abs(Mathf.Sin(i * 2.21f)));
                Quad(mesh, last, next, lastSide, side, Bridge ? 25 : 21 + variation, border);
                Quad(mesh, last, next, lastSide, side, Bridge ? 18 : 15 + variation, shade);
                if (Bridge && i % 2 == 0)
                    Quad(mesh, next - (next - last).normalized * 2f, next, side, side, 18f, border);
                last = next;
                lastSide = side;
            }
        }

        private Vector2 Point(float t) =>
            Vector2.Lerp(Vector2.Lerp(From, Bend, t), Vector2.Lerp(Bend, To, t), t);

        private Vector2 Side(float t) =>
            Vector2.Perpendicular(Vector2.Lerp(Bend - From, To - Bend, t).normalized);

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 left,
            Vector2 right, float width, Color32 color)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(a + left * width, color, Vector2.zero);
            mesh.AddVert(a - left * width, color, Vector2.zero);
            mesh.AddVert(b - right * width, color, Vector2.zero);
            mesh.AddVert(b + right * width, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}
