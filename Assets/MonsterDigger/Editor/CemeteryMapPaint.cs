using UnityEditor;
using UnityEngine;

namespace MonsterDigger.Editor
{
    internal static class CemeteryMapPaint
    {
        private const int Resolution = 1024;
        private const float HalfSize = CemeteryMapLayout.TerrainHalfSize;
        private const float FieldBorder = 1.8f;
        internal static readonly Vector3 Origin = new Vector3(-HalfSize, 0f, -HalfSize);
        private static readonly Vector2[] DampClearings =
        {
            new Vector2(-44, 28), new Vector2(-54, -37), new Vector2(-26, -55),
            new Vector2(-32, 55), new Vector2(4, -57), new Vector2(-61, 15),
            new Vector2(67, -42), new Vector2(66, 38), new Vector2(81, -11)
        };

        internal static void Paint(TerrainData data, TerrainData starter, Vector3 starterOrigin, CemeteryMapLayout layout)
        {
            float[,] dirtField = new float[Resolution, Resolution];
            float[,] stoneField = new float[Resolution, Resolution];
            float[,] dampField = new float[Resolution, Resolution];
            foreach (CemeteryMapLayout.Route route in layout.Routes)
            {
                for (int i = 1; i < route.Points.Length; i++)
                {
                    StampLine(dirtField, route.Points[i - 1], route.Points[i], route.DirtWidth);
                    if (route.PavingWidth > 0)
                        StampLine(stoneField, route.Points[i - 1], route.Points[i], route.PavingWidth);
                }
            }

            StampOval(stoneField, CemeteryMapLayout.Laboratory, new Vector2(4.4f, 3.25f));
            StampOval(stoneField, CemeteryMapLayout.NecropolisCourt, new Vector2(8.5f, 6.1f));
            StampOval(dirtField, new Vector2(-49, 13), new Vector2(5.8f, 3.5f));
            StampOval(dirtField, new Vector2(-40, -24), new Vector2(5.7f, 3.2f));
            StampOval(dirtField, new Vector2(-18, 45), new Vector2(4.1f, 3.2f));
            StampOval(dirtField, new Vector2(31, -60), new Vector2(4.2f, 3.25f));
            foreach (Vector2 point in DampClearings)
                StampOval(dampField, point, new Vector2(5.2f, 3.2f));

            float[,,] oldPaint = starter.GetAlphamaps(0, 0, starter.alphamapWidth, starter.alphamapHeight);
            var weights = new float[Resolution, Resolution, data.alphamapLayers];
            for (int row = 0; row < Resolution; row++)
            {
                float z = Position(row);
                for (int column = 0; column < Resolution; column++)
                {
                    float x = Position(column);
                    var point = new Vector2(x, z);
                    float broad = Noise(x, z, .16f);
                    float edge = Noise(x, z, .62f) * 1.15f + Noise(x, z, 2.2f) * .48f;
                    float innerDistance = CemeteryMapLayout.DistanceFromOuterWall(point);
                    float end = innerDistance - .55f + broad * .4f;
                    float path = Mathf.Min(end, dirtField[row, column] - FieldBorder + edge + broad * .67f);
                    float soil = Smooth(-.21f, .55f, path);
                    float grass = 1f - Smooth(-1.1f, -.4f, path);
                    float stone = Smooth(-.21f, .55f, Mathf.Min(end, stoneField[row, column] - FieldBorder + edge * .63f));
                    float plantedCourt = Oval(point, new Vector2(59.35f, 8.3f), new Vector2(2.5f, 2.1f), edge);
                    stone *= 1f - plantedCourt;
                    float clearing = Smooth(-.35f, .85f, dampField[row, column] - FieldBorder + broad * 1.5f + edge);
                    float outskirts = 1f - Smooth(-5f, 2.5f, innerDistance + broad * 1.5f);
                    float worn = Smooth(.075f, .34f, Noise(x, z, .083f) * .8f + Noise(x, z, .26f) * .57f);
                    grass *= 1f - .72f * worn;
                    float groveSoil = .25f * Smooth(.19f, .43f, Noise(x, z, .13f) * .8f + broad * .65f);
                    float dampSoil = Mathf.Max(Mathf.Max(.55f * clearing, .73f * outskirts), groveSoil) * (1f - soil * .74f);
                    grass = Mathf.Lerp(grass, .86f, plantedCourt);
                    soil *= 1f - plantedCourt;
                    float surround = (1f - stone) * (1f - dampSoil);
                    weights[row, column, 0] = grass * surround;
                    weights[row, column, 1] = soil * surround;
                    weights[row, column, 2] = (1f - grass - soil) * surround;
                    weights[row, column, 3] = stone;
                    weights[row, column, 4] = (1f - stone) * dampSoil;

                    float keep = 1f - Smooth(6f, 10.5f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
                    if (keep <= 0)
                        continue;

                    // Keep the handoff from the first scene's approved composition around the player.
                    float sourceX = Mathf.Clamp01((x - starterOrigin.x) / starter.size.x) * (starter.alphamapWidth - 1);
                    float sourceZ = Mathf.Clamp01((z - starterOrigin.z) / starter.size.z) * (starter.alphamapHeight - 1);
                    int left = (int)sourceX;
                    int bottom = (int)sourceZ;
                    int right = Mathf.Min(left + 1, starter.alphamapWidth - 1);
                    int top = Mathf.Min(bottom + 1, starter.alphamapHeight - 1);
                    for (int layer = 0; layer < data.alphamapLayers; layer++)
                    {
                        float lower = Mathf.Lerp(oldPaint[bottom, left, layer], oldPaint[bottom, right, layer], sourceX - left);
                        float upper = Mathf.Lerp(oldPaint[top, left, layer], oldPaint[top, right, layer], sourceX - left);
                        float original = Mathf.Lerp(lower, upper, sourceZ - bottom);
                        weights[row, column, layer] = Mathf.Lerp(weights[row, column, layer], original, keep);
                    }
                }
            }
            data.SetAlphamaps(0, 0, weights);
            EditorUtility.SetDirty(data);
            foreach (Texture2D texture in data.alphamapTextures)
                EditorUtility.SetDirty(texture);
        }

        internal static TerrainData Create(Terrain template) => new TerrainData
        {
            heightmapResolution = 33,
            alphamapResolution = Resolution,
            baseMapResolution = 1024,
            size = new Vector3(HalfSize * 2f, 1f, HalfSize * 2f),
            terrainLayers = template.terrainData.terrainLayers
        };

        private static float Position(int index) => HalfSize * (2f * index / (Resolution - 1) - 1f);
        private static int Index(float position) =>
            Mathf.Clamp(Mathf.RoundToInt((position + HalfSize) * (Resolution - 1) / (2f * HalfSize)), 0, Resolution - 1);

        private static void StampLine(float[,] field, Vector2 start, Vector2 end, float width)
        {
            float reach = width + FieldBorder;
            int startX = Index(Mathf.Min(start.x, end.x) - reach);
            int endX = Index(Mathf.Max(start.x, end.x) + reach);
            int startZ = Index(Mathf.Min(start.y, end.y) - reach);
            int endZ = Index(Mathf.Max(start.y, end.y) + reach);
            for (int z = startZ; z <= endZ; z++)
            {
                for (int x = startX; x <= endX; x++)
                {
                    float distance = Mathf.Sqrt(CemeteryMapLayout.DistanceToSegmentSquared(
                        new Vector2(Position(x), Position(z)), start, end));
                    field[z, x] = Mathf.Max(field[z, x], reach - distance);
                }
            }
        }

        private static void StampOval(float[,] field, Vector2 center, Vector2 radius)
        {
            int startX = Index(center.x - radius.x - FieldBorder);
            int endX = Index(center.x + radius.x + FieldBorder);
            int startZ = Index(center.y - radius.y - FieldBorder);
            int endZ = Index(center.y + radius.y + FieldBorder);
            float minRadius = Mathf.Min(radius.x, radius.y);
            for (int z = startZ; z <= endZ; z++)
            {
                float dz = (Position(z) - center.y) / radius.y;
                for (int x = startX; x <= endX; x++)
                {
                    float dx = (Position(x) - center.x) / radius.x;
                    float distance = Mathf.Sqrt(dx * dx + dz * dz);
                    field[z, x] = Mathf.Max(field[z, x], FieldBorder + minRadius * (1f - distance));
                }
            }
        }

        private static float Noise(float x, float z, float scale) =>
            Mathf.PerlinNoise(233.7f + x * scale, 119.3f + z * scale) - .5f;

        private static float Oval(Vector2 point, Vector2 center, Vector2 radius, float edge)
        {
            Vector2 delta = point - center;
            float distance = new Vector2(delta.x / radius.x, delta.y / radius.y).magnitude;
            return 1f - Smooth(.81f, 1.12f, distance + edge * .16f);
        }

        private static float Smooth(float from, float to, float value) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
    }
}
