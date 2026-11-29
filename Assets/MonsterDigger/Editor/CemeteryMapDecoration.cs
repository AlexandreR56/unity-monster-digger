using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace MonsterDigger.Editor
{
    internal sealed class CemeteryMapDecoration
    {
        private static readonly string[] Graves = { CemeteryPropLibrary.ClassicTombstone, "rounded-tombstone", "broken-tombstone" };
        private static readonly string[] Rocks = { "rock-small", "rock-medium", "rock-large" };
        private static readonly Vector2[] OldBurialGrounds =
        {
            new(-22, 12), new(-36, -7), new(-49, 14), new(-63, -11), new(-66, 27),
            new(-47, 36), new(-22, 35), new(-6, 49), new(17, 36), new(-30, 60),
            new(-57, -34), new(-39, -32), new(-28, -54), new(-9, -38), new(11, -46),
            new(7, -64), new(-2, -78), new(-11, 76), new(20, 64), new(-76, 6),
            new(-76, -24), new(-43, 67)
        };
        private static readonly Vector2[] NecropolisBurials =
        {
            new(45, -41), new(55, -38), new(65, -28), new(80, -24),
            new(45, -12), new(66, -8), new(83, -3), new(48, 12), new(69, 13),
            new(81, 17), new(54, 35), new(66, 31), new(43, 50), new(55, 52)
        };
        private static readonly Vector2[] OldGroves =
        {
            new(-12, 22), new(-37, 30), new(-61, 45), new(-34, 72), new(-72, 16),
            new(-68, -31), new(-36, -45), new(-15, -65), new(11, -72), new(17, -18),
            new(9, 64), new(-15, 58), new(21, -42), new(-80, -11)
        };
        private static readonly Vector2[] NecropolisGroves =
        {
            new(44, 44), new(60, 51), new(71, 36), new(73, -36), new(47, -49), new(82, 10)
        };

        private readonly CemeteryMapLayout layout;
        private readonly CemeteryPropLibrary props;
        private readonly Random random = new(4617);
        private readonly List<(Vector2 Center, float Radius)> placed = new();

        internal CemeteryMapDecoration(CemeteryMapLayout layout, CemeteryPropLibrary props)
        {
            this.layout = layout;
            this.props = props;
        }

        internal void Populate(Transform map)
        {
            Transform starter = CemeteryMapAuthoring.Group(map, "Sector 1 - Entrance and Laboratory");
            Transform old = CemeteryMapAuthoring.Group(map, "Sector 2 - Old Cemetery");
            Transform necropolis = CemeteryMapAuthoring.Group(map, "Sector 3 - Necropolis");
            DressStarter(starter);
            foreach (Vector2 cluster in OldBurialGrounds)
                Bury(old, cluster, 6, false);
            foreach (Vector2 cluster in NecropolisBurials)
                Bury(necropolis, cluster, 6, true);
            foreach (Vector2 center in OldGroves)
                Grove(old, center, 2);
            foreach (Vector2 center in NecropolisGroves)
                Grove(necropolis, center, 2);
            DressOldCemetery(old);
            DressCourt(necropolis);
        }

        private void DressStarter(Transform starter)
        {
            props.Place("rounded-tombstone", starter, new Vector2(-2.8f, -3.1f), -14f, 1.04f);
            props.Place("broken-tombstone", starter, new Vector2(-3.6f, 3.15f), 27f, .91f);
            props.Place("rock-small", starter, new Vector2(-3.65f, -3.6f), 76f, .32f);
            props.Place("rock-medium", starter, new Vector2(4.12f, -1.44f), 52f, .58f);
            AddTrunk(props.Place("dead-tree-01", starter, new Vector2(4.5f, 4.33f), -10f, 2.24f));
            AddTrunk(props.Place("dead-tree-02", starter, new Vector2(-10.8f, -5.2f), 31f, 2.56f));
            props.Place("rounded-tombstone", starter, new Vector2(3.48f, -6.2f), 19f, 1.07f);
            props.Place(CemeteryPropLibrary.ClassicTombstone, starter, new Vector2(-4.94f, -6.6f), -10f, 1.02f);

            Vector2 lab = CemeteryMapLayout.Laboratory;
            Transform terrace = CemeteryMapAuthoring.Group(starter, "Laboratory Terrace");
            // Reserve the paved footprint for the final laboratory model.
            Transform anchor = CemeteryMapAuthoring.Group(terrace, "Laboratory Anchor");
            anchor.localPosition = new Vector3(lab.x, 0, lab.y);
            props.Place("stone-post", terrace, lab + new Vector2(-3.1f, 2.1f), 0f, 1.75f);
            props.Place("stone-post", terrace, lab + new Vector2(3.3f, 2.35f), 0f, 1.75f);
            props.Place("gothic-lamppost", terrace, lab + new Vector2(-3.6f, -2.6f), 15f, 1.85f);
            props.Place("gothic-lamppost", terrace, lab + new Vector2(3.64f, -2.35f), -15f, 1.85f);
            GameObject lantern = props.Place("hanging-lantern", terrace, lab + new Vector2(-2.89f, 1.96f), 15f, .56f);
            lantern.transform.localPosition += Vector3.up * 1.08f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(lantern.transform);
            WarmLight(terrace, lab + new Vector2(-3.6f, -2.6f), 1.55f);
            WarmLight(starter, new Vector2(4.2f, 2.65f), 1.5f);

            Bury(starter, new Vector2(-10, 3), 5, false);
            Bury(starter, new Vector2(10, -6), 5, false);
            CemeteryMapAuthoring.Group(starter, "Arena Site").localPosition = new Vector3(10.5f, 0f, 8f);
        }

        private void DressCourt(Transform necropolis)
        {
            Vector2 court = CemeteryMapLayout.NecropolisCourt;
            Transform courtObjects = CemeteryMapAuthoring.Group(necropolis, "Necropolis Court");
            PlaceCourtStonework(courtObjects, props);
            float[] sides = { -1f, 1f };
            foreach (float side in sides)
            {
                props.Place("gothic-lamppost", courtObjects, court + new Vector2(side * 6.4f, -3.8f), side * 12f, 1.88f);
                WarmLight(courtObjects, court + new Vector2(side * 6.4f, -3.8f), 1.6f);
            }
            props.Place("broken-tombstone", courtObjects, new Vector2(59.25f, 8.34f), -11f, 1.62f);
            props.Place("rock-medium", courtObjects, new Vector2(57.95f, 8.92f), 10f, .6f);
            props.Place("rock-small", courtObjects, new Vector2(60.66f, 9.42f), 42f, .37f);
            props.Place("rock-small", courtObjects, new Vector2(57.99f, 7.42f), -38f, .27f);
            props.Place("gothic-lamppost", courtObjects, new Vector2(62.4f, 10.35f), -11f, 1.97f);
            WarmLight(courtObjects, new Vector2(62.4f, 10.35f), 1.7f);
        }

        private void DressOldCemetery(Transform sector)
        {
            Transform clearing = CemeteryMapAuthoring.Group(sector, "The Mossy Ruin");
            AddTrunk(props.Place("dead-tree-01", clearing, new Vector2(-48.7f, 17.2f), 30f, 2.72f));
            PlaceRuinStonework(clearing, props);
            props.Place("rock-medium", clearing, new Vector2(-46.3f, 16.2f), 52f, .7f);
            props.Place("rock-small", clearing, new Vector2(-48.3f, 14.65f), -35f, .38f);
            props.Place("gothic-lamppost", clearing, new Vector2(-43.28f, 12.3f), 5f, 1.6f);
            WarmLight(clearing, new Vector2(-43.28f, 12.3f), 1.4f);
        }

        private static void PlaceCourtStonework(Transform courtObjects, CemeteryPropLibrary props)
        {
            Vector2 court = CemeteryMapLayout.NecropolisCourt;
            foreach (float side in new[] { -1f, 1f })
            {
                props.Place("stone-post", courtObjects, court + new Vector2(side * 6.55f, 4.13f), 0f, 2.07f);
                props.Fit("stone-wall", courtObjects, court + new Vector2(side * 8.36f, -1.57f),
                    90f + side * 9f, RefitWallSize(3.2f, .8f, .5f));
            }
            props.Fit("stone-wall", courtObjects, new Vector2(59.34f, 10.53f), -9f, RefitWallSize(2.6f, .66f, .48f));
        }

        private static void PlaceRuinStonework(Transform clearing, CemeteryPropLibrary props)
        {
            props.Fit("stone-wall", clearing, new Vector2(-43.81f, 15.71f), 15f, RefitWallSize(2.85f, .72f, .58f));
            props.Place("stone-post", clearing, new Vector2(-42.78f, 15.43f), -8f, .98f);
        }

        private static Vector3 RefitWallSize(float width, float height, float depth) =>
            new Vector3(width * CemeteryMapAuthoring.BoundaryWidthScale, height, depth * CemeteryMapAuthoring.StoneWallDepthScale);

        private void Bury(Transform sector, Vector2 center, int count, bool ordered)
        {
            Transform group = CemeteryMapAuthoring.Group(sector, ordered ? "Grave Court" : "Burial Clearing");
            float rotation = ordered ? Range(-15f, 20f) : Range(-48f, 48f);
            int graves = 0;
            for (int attempt = 0; attempt < count * 4 && graves < count; attempt++)
            {
                Vector2 offset = ordered
                    ? new Vector2((graves % 3 - 1) * 1.95f + Range(-.44f, .44f), (graves / 3 - .5f) * 2.75f)
                        + InsideDisc(Range(.15f, 2.4f))
                    : InsideDisc(Range(1f, 5.3f));
                Vector2 spot = center + Rotated(offset, rotation);
                if (!CanPlace(spot, .75f))
                    continue;
                string asset = Graves[(graves + random.Next(Graves.Length)) % Graves.Length];
                props.Place(asset, group, spot, rotation + Range(-16f, 16f), Range(.81f, 1.22f));
                if (graves % 2 == 0)
                    props.Place(Rocks[graves % Rocks.Length], group, spot + InsideDisc(.8f), Range(0f, 360f), Range(.21f, .45f));
                graves++;
            }
        }

        private void Grove(Transform sector, Vector2 center, int count)
        {
            Transform group = CemeteryMapAuthoring.Group(sector, "Dead Tree Grove");
            int trees = 0;
            for (int attempt = 0; attempt < count * 7 && trees < count; attempt++)
            {
                Vector2 point = center + InsideDisc(Range(1f, 4.4f));
                if (!CanPlace(point, 1.7f))
                    continue;
                string tree = trees % 2 == 0 ? "dead-tree-01" : "dead-tree-02";
                AddTrunk(props.Place(tree, group, point, Range(-48f, 48f), Range(1.9f, 2.95f)));
                for (int i = 0; i < 3; i++)
                {
                    Vector2 rock = point + InsideDisc(Range(.45f, 2.9f));
                    if (layout.ClearOfRoutes(rock, .15f))
                        props.Place(Rocks[i], group, rock, Range(0f, 360f), Range(.32f, .76f));
                }
                trees++;
            }
        }

        private bool CanPlace(Vector2 point, float radius)
        {
            if (CemeteryMapLayout.DistanceFromOuterWall(point) < radius + 1.5f ||
                !layout.ClearOfRoutes(point, radius * .7f))
                return false;
            foreach (CemeteryMapLayout.BoundarySegment segment in layout.Boundaries)
            {
                float margin = radius + 1.1f;
                if (CemeteryMapLayout.DistanceToSegmentSquared(point, segment.From, segment.To) < margin * margin)
                    return false;
            }
            foreach (var other in placed)
            {
                float margin = radius + other.Radius;
                if ((other.Center - point).sqrMagnitude < margin * margin)
                    return false;
            }
            placed.Add((point, radius));
            return true;
        }

        private static void AddTrunk(GameObject tree)
        {
            var collider = tree.AddComponent<BoxCollider>();
            float scale = tree.transform.localScale.x;
            collider.center = new Vector3(0f, .55f / scale, 0f);
            collider.size = new Vector3(.52f, 1.1f, .5f) / scale;
        }

        private static void WarmLight(Transform parent, Vector2 point, float height)
        {
            Transform node = CemeteryMapAuthoring.Group(parent, "Lantern Light");
            node.localPosition = new Vector3(point.x, height, point.y);
            var light = node.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .56f, .23f);
            light.range = 4.1f;
            light.intensity = 1.15f;
            light.shadows = LightShadows.None;
        }

        private float Range(float from, float to) => Mathf.Lerp(from, to, (float)random.NextDouble());
        private Vector2 InsideDisc(float radius) => Rotated(Vector2.right * radius, Range(0f, 360f));

        private static Vector2 Rotated(Vector2 point, float angle)
        {
            float sine = Mathf.Sin(angle * Mathf.Deg2Rad);
            float cosine = Mathf.Cos(angle * Mathf.Deg2Rad);
            return new Vector2(cosine * point.x - sine * point.y, sine * point.x + cosine * point.y);
        }
    }
}
