using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.WorldMap
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WorldMapSky : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            Color32 midnight = new(16, 11, 34, 255);
            Color32 violet = new(44, 29, 86, 255);
            mesh.AddVert(new Vector2(area.xMin, area.yMin), midnight, Vector2.zero);
            mesh.AddVert(new Vector2(area.xMax, area.yMin), midnight, Vector2.zero);
            mesh.AddVert(new Vector2(area.xMax, area.yMax), violet, Vector2.zero);
            mesh.AddVert(new Vector2(area.xMin, area.yMax), violet, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);

            for (int i = 1; i < 75; i++)
            {
                float x = Mathf.Repeat(i * .618034f, 1f);
                float y = Mathf.Repeat(i * .7548777f, 1f);
                Vector2 point = area.min + Vector2.Scale(area.size, new Vector2(x, y));
                int vertex = mesh.currentVertCount;
                float size = i % 7 == 0 ? 3.9f : 1.75f;
                var tint = new Color32(214, 174, 241, (byte)(92 + i % 5 * 24));
                mesh.AddVert(point + Vector2.up * size, tint, Vector2.zero);
                mesh.AddVert(point + Vector2.right * size * .72f, tint, Vector2.zero);
                mesh.AddVert(point - Vector2.up * size, tint, Vector2.zero);
                mesh.AddVert(point - Vector2.right * size * .72f, tint, Vector2.zero);
                mesh.AddTriangle(vertex, vertex + 1, vertex + 2);
                mesh.AddTriangle(vertex, vertex + 2, vertex + 3);
            }
        }
    }
}
