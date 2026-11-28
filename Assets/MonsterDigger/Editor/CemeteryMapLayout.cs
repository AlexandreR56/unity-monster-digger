using System.Collections.Generic;
using UnityEngine;

namespace MonsterDigger.Editor
{
    internal sealed class CemeteryMapLayout
    {
        internal const float TerrainHalfSize = 115f;
        internal const float Radius = 90f;
        internal static readonly Vector2 Laboratory = new Vector2(-4.5f, 9.5f);
        internal static readonly Vector2 NecropolisCourt = new Vector2(61f, 7f);
        private static readonly Vector2 HubCenter = new Vector2(0f, 1f);
        private static readonly float[] DividerOpenings = { -53f, -28f, 0f, 28f, 54f };

        internal readonly List<BoundarySegment> Boundaries = new();
        internal readonly List<Route> Routes = new();

        internal CemeteryMapLayout()
        {
            AddOuterBoundary();
            AddHubBoundary();
            AddDivider();
            AddRoutes();
        }

        internal readonly struct BoundarySegment
        {
            internal readonly Vector2 From;
            internal readonly Vector2 To;
            // Sector 1 is the starter enclosure. A nonzero UnlockSector is an opening in that wall.
            internal readonly int WallSector;
            internal readonly int UnlockSector;

            internal BoundarySegment(Vector2 from, Vector2 to, int wallSector, int unlockSector)
            {
                From = from;
                To = to;
                WallSector = wallSector;
                UnlockSector = unlockSector;
            }

            internal Vector2 Center => (From + To) * .5f;
            internal float Length => Vector2.Distance(From, To);
        }

        internal readonly struct Route
        {
            internal readonly Vector2[] Points;
            internal readonly float DirtWidth;
            internal readonly float PavingWidth;

            internal Route(Vector2[] points, float dirtWidth, float pavingWidth)
            {
                Points = points;
                DirtWidth = dirtWidth;
                PavingWidth = pavingWidth;
            }
        }

        internal static float OuterRadius(float angle) => Radius + 2.5f * Mathf.Sin(3f * angle + .42f)
            + 1.6f * Mathf.Sin(5f * angle + 1.1f) + .75f * Mathf.Cos(8f * angle + .7f);

        internal static float DistanceFromOuterWall(Vector2 point) =>
            OuterRadius(Mathf.Atan2(point.y, point.x)) - point.magnitude;

        private static Vector2 OnOuterWall(float angle) =>
            new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * OuterRadius(angle);

        private static Vector2 HubWall(float angle)
        {
            float variation = 1f + .115f * Mathf.Sin(3f * angle + .4f) + .06f * Mathf.Cos(4f * angle + .6f);
            return HubCenter + new Vector2(16f * Mathf.Cos(angle), 17f * Mathf.Sin(angle)) * variation;
        }

        internal static float DividerX(float z) => 32f + 4.5f * Mathf.Sin((z + 6f) / 17f) + 2.3f * Mathf.Sin(z / 8.5f);
        private static Vector2 Divider(float z) => new Vector2(DividerX(z), z);

        private void AddOuterBoundary()
        {
            const int count = 128;
            for (int i = 0; i < count; i++)
                Boundaries.Add(new BoundarySegment(OnOuterWall(i * 2f * Mathf.PI / count),
                    OnOuterWall((i + 1) * 2f * Mathf.PI / count), 0, 0));
        }

        private void AddHubBoundary()
        {
            const float halfGap = .155f;
            const float turn = Mathf.PI * .5f;
            for (int side = 0; side < 4; side++)
            {
                float angle = side * turn;
                Boundaries.Add(new BoundarySegment(HubWall(angle - halfGap), HubWall(angle + halfGap), 1, 2));
                AddWall(HubWall, angle + halfGap, angle + turn - halfGap, 6, 1);
            }
        }

        private void AddDivider()
        {
            const float halfGap = 2.7f;
            // Overlap the perimeter at both ends so the locked east wing has no bypass.
            float start = -99f;
            while (DistanceFromOuterWall(Divider(start)) < -2.7f)
                start += .25f;
            float end = 99f;
            while (DistanceFromOuterWall(Divider(end)) < -2.7f)
                end -= .25f;

            foreach (float z in DividerOpenings)
            {
                AddWall(Divider, start, z - halfGap, Mathf.CeilToInt((z - halfGap - start) / 4.2f), 2);
                Boundaries.Add(new BoundarySegment(Divider(z - halfGap), Divider(z + halfGap), 2, 3));
                start = z + halfGap;
            }
            AddWall(Divider, start, end, Mathf.CeilToInt((end - start) / 4.2f), 2);
        }

        private void AddWall(System.Func<float, Vector2> point, float from, float to, int steps, int sector)
        {
            Vector2 start = point(from);
            for (int i = 1; i <= steps; i++)
            {
                Vector2 end = point(Mathf.Lerp(from, to, i / (float)steps));
                Boundaries.Add(new BoundarySegment(start, end, sector, 0));
                start = end;
            }
        }

        private void AddRoutes()
        {
            Vector2 east = HubWall(0f);
            Vector2 north = HubWall(Mathf.PI * .5f);
            Vector2 west = HubWall(Mathf.PI);
            Vector2 south = HubWall(Mathf.PI * 1.5f);

            // Compact hub and short optional branches around the laboratory clearing.
            Road(2.0f, 0f, new Vector2(-1, -22), south, new Vector2(-1.3f, -7),
                new Vector2(0, 0), new Vector2(1.2f, 7), north, new Vector2(3, 31));
            Road(1.65f, 0f, new Vector2(-29, 2), west, new Vector2(-8, -2),
                new Vector2(0, 0), new Vector2(8, 2), east, Divider(0), new Vector2(46, 1));
            Road(1.3f, 0f, new Vector2(-8, -2), new Vector2(-9, 5), Laboratory,
                new Vector2(1, 9), new Vector2(7, 6), new Vector2(8, 2));
            Road(1.8f, 1.55f, new Vector2(-3, -23), south, new Vector2(-1.6f, -9));
            Road(1.7f, 1.4f, new Vector2(1, 7), north, new Vector2(2.8f, 20));
            Road(1.85f, 1.45f, new Vector2(11, 2), east, new Vector2(21, 2));

            // Old cemetery. Unequal loops weave around distinct grave and grove clearings.
            Road(2.05f, 0f, new Vector2(-90, -1), new Vector2(-75, -4), new Vector2(-59, 3),
                new Vector2(-45, 8), new Vector2(-29, 2));
            Road(1.85f, 0f, new Vector2(-76, -3), new Vector2(-73, 15), new Vector2(-60, 35),
                new Vector2(-41, 46), new Vector2(-20, 43), new Vector2(3, 31));
            Road(1.9f, 0f, new Vector2(-59, 3), new Vector2(-49, -14), new Vector2(-38, -24),
                new Vector2(-19, -26), new Vector2(-1, -22), new Vector2(14, -24), Divider(-28), new Vector2(46, -26));
            Road(1.45f, 0f, new Vector2(-49, -14), new Vector2(-62, -28), new Vector2(-60, -42),
                new Vector2(-45, -53), new Vector2(-28, -47), new Vector2(-19, -26));
            Road(1.8f, 0f, new Vector2(-45, -53), new Vector2(-27, -68), new Vector2(-9, -67),
                new Vector2(2, -82), new Vector2(1, -91));
            Road(1.95f, 0f, new Vector2(-1, -22), new Vector2(5, -35), new Vector2(-1, -49),
                new Vector2(-9, -67));
            Road(1.55f, 0f, new Vector2(-1, -49), new Vector2(13, -56), Divider(-53), new Vector2(48, -51));
            Road(1.9f, 0f, new Vector2(3, 31), new Vector2(15, 43), new Vector2(13, 58),
                new Vector2(3, 73), new Vector2(1, 90));
            Road(1.65f, 0f, new Vector2(-41, 46), new Vector2(-34, 64), new Vector2(-17, 71), new Vector2(3, 73));
            Road(1.75f, 0f, new Vector2(3, 31), new Vector2(18, 24), Divider(28), new Vector2(49, 29));
            Road(1.6f, 0f, new Vector2(13, 58), new Vector2(23, 53), Divider(54), new Vector2(51, 57));
            Road(1.42f, 0f, new Vector2(-45, 8), new Vector2(-36, 22), new Vector2(-20, 26), new Vector2(3, 31));
            Road(1.35f, 0f, new Vector2(-29, 2), new Vector2(-18, -12), new Vector2(-19, -26));
            Road(1.54f, 0f, new Vector2(-14, -63), new Vector2(1, -70), new Vector2(14, -64), Divider(-53));

            // Necropolis. Broad paved entries lead to a court, with narrower perimeter walks.
            Road(2.2f, 1.8f, new Vector2(46, 1), new Vector2(52, 5), NecropolisCourt,
                new Vector2(75, 7), new Vector2(87, 2), new Vector2(92, 0));
            Road(2.35f, 1.9f, new Vector2(46, -26), new Vector2(51, -15), new Vector2(58, -7),
                NecropolisCourt, new Vector2(57, 18), new Vector2(49, 29), new Vector2(46, 46),
                new Vector2(51, 57), new Vector2(52, 69));
            Road(1.65f, 0f, new Vector2(48, -51), new Vector2(55, -45), new Vector2(60, -31),
                new Vector2(69, -19), new Vector2(75, -6), new Vector2(75, 7),
                new Vector2(72, 23), new Vector2(63, 38), new Vector2(46, 46));
            Road(1.5f, 0f, new Vector2(46, -26), new Vector2(54, -27),
                new Vector2(60, -31), new Vector2(67, -35), new Vector2(78, -35));
            Road(1.35f, 0f, new Vector2(49, 29), new Vector2(57, 32), new Vector2(63, 38), new Vector2(67, 48));
            Road(2.2f, 1.65f, new Vector2(23, -25), Divider(-28), new Vector2(46, -26));
            Road(2.2f, 1.65f, new Vector2(19, 24), Divider(28), new Vector2(49, 29));
            Road(2.05f, 1.6f, new Vector2(22, 0), Divider(0), new Vector2(46, 1));
            Road(2.1f, 1.5f, new Vector2(20, -55), Divider(-53), new Vector2(48, -51));
            Road(2.1f, 1.5f, new Vector2(22, 54), Divider(54), new Vector2(51, 57));
        }

        private void Road(float dirt, float paving, params Vector2[] points)
        {
            var sampled = new List<Vector2> { points[0] };
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[Mathf.Max(0, i - 1)];
                Vector2 b = points[i];
                Vector2 c = points[i + 1];
                Vector2 d = points[Mathf.Min(points.Length - 1, i + 2)];
                int steps = Mathf.CeilToInt(Vector2.Distance(b, c));
                for (int step = 1; step <= steps; step++)
                {
                    float t = step / (float)steps;
                    float t2 = t * t;
                    sampled.Add(.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2
                        + (-a + 3f * b - 3f * c + d) * (t2 * t)));
                }
            }
            Routes.Add(new Route(sampled.ToArray(), dirt, paving));
        }

        internal static float DistanceToSegmentSquared(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 span = to - from;
            float t = Mathf.Clamp01(Vector2.Dot(point - from, span) / span.sqrMagnitude);
            return (point - from - t * span).sqrMagnitude;
        }

        internal bool ClearOfRoutes(Vector2 point, float buffer)
        {
            foreach (Route route in Routes)
            {
                float width = route.DirtWidth + buffer;
                for (int i = 1; i < route.Points.Length; i++)
                    if (DistanceToSegmentSquared(point, route.Points[i - 1], route.Points[i]) < width * width)
                        return false;
            }
            return true;
        }
    }
}
