using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.WorldMap
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PortraitBackdrop : MaskableGraphic
    {
        private Image portrait, frame;
        private float portraitSize;

        internal static PortraitBackdrop Create(Image image, Sprite border, float size)
        {
            var rect = image.rectTransform;
            var root = WorldMapUi.Box(rect.parent, "Framed portrait", new Vector2(1.14f, 1.02f) * size,
                rect.anchoredPosition);
            root.SetSiblingIndex(rect.GetSiblingIndex());
            var backdrop = root.gameObject.AddComponent<PortraitBackdrop>();
            backdrop.raycastTarget = false;
            backdrop.portrait = image;
            backdrop.portraitSize = size;
            rect.SetParent(root, false);
            rect.anchoredPosition = Vector2.zero;
            image.preserveAspect = true;
            // The crest shifts the opening below the frame's centre.
            backdrop.frame = WorldMapUi.Picture(root, "Portrait frame", border, Vector2.one * (size * 1.52f),
                Vector2.up * (size * .07f));
            return backdrop;
        }

        internal void Show(WorldMapArt.TerritoryArt art, bool hasBoss)
        {
            enabled = frame.enabled = hasBoss;
            portrait.sprite = hasBoss ? art.portrait : art.illustration;
            portrait.rectTransform.sizeDelta = Vector2.one * (hasBoss ? portraitSize : 198f);
            color = art.portraitGlow;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            Color edge = Color.Lerp(new Color32(18, 9, 39, 255), color, .28f);
            // Shift the light towards the eyes and keep the corners under the frame fittings.
            mesh.AddVert(area.center + Vector2.up * (area.height * .12f), color, Vector2.zero);
            const int segments = 32;
            for (int ring = 0; ring < 2; ring++)
            {
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * (2f * Mathf.PI / segments);
                    Vector2 dir = new(Mathf.Cos(angle), Mathf.Sin(angle));
                    float x = Mathf.Abs(dir.x), y = Mathf.Abs(dir.y);
                    float radius = Mathf.Min(.5f / Mathf.Max(x, y), .9f / (x + y));
                    Vector2 uv = ring == 0 ? new Vector2(.5f, .56f) + dir * .39f :
                        Vector2.one * .5f + dir * radius;
                    mesh.AddVert(area.min + Vector2.Scale(area.size, uv),
                        ring == 0 ? Color.Lerp(color, edge, .23f) : edge, Vector2.zero);
                }
            }
            for (int i = 0; i < segments; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % segments;
                mesh.AddTriangle(0, b, a);
                mesh.AddTriangle(a, b, b + segments);
                mesh.AddTriangle(a, b + segments, a + segments);
            }
        }
    }
}
