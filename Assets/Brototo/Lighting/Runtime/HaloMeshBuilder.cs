using System.Collections.Generic;
using UnityEngine;

namespace Brototo.Lighting
{
    public sealed class HaloMeshBuilder
    {
        private readonly List<Vector3> positions = new();
        private readonly List<Vector2> uv = new();
        private readonly List<Vector4> shape = new();
        private readonly List<Color32> colors = new();
        private readonly List<int> indices = new();
        private Bounds bounds;

        private static readonly Vector2[] Corners =
        {
            new(-1f, -1f), new(1f, -1f), new(1f, 1f), new(-1f, 1f)
        };

        public void Add(Vector3 center, float radius, Color color, float intensity, bool billboard = false,
            float flicker = 0f, float phase = 0f)
        {
            int start = positions.Count;
            Color32 tint = new Color(color.r, color.g, color.b, intensity).linear;
            // Unity's linear conversion also preserves the alpha used for intensity.
            foreach (Vector2 corner in Corners)
            {
                Vector2 extent = corner * radius;
                positions.Add(billboard ? center : center + new Vector3(extent.x, 0f, extent.y));
                uv.Add(corner * .5f + Vector2.one * .5f);
                shape.Add(billboard
                    ? new Vector4(extent.x, extent.y, flicker, phase)
                    : new Vector4(0f, 0f, flicker, phase));
                colors.Add(tint);
            }
            indices.Add(start);
            indices.Add(start + 2);
            indices.Add(start + 1);
            indices.Add(start);
            indices.Add(start + 3);
            indices.Add(start + 2);
            var extentBounds = new Bounds(center,
                billboard ? Vector3.one * (3f * radius) : new Vector3(2f * radius, .04f, 2f * radius));
            if (start == 0)
                bounds = extentBounds;
            else
                bounds.Encapsulate(extentBounds);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(positions);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, shape);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = bounds;
            return mesh;
        }
    }
}
