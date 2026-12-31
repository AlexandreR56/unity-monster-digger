using System;
using MonsterDigger.Creatures;
using UnityEngine;

namespace MonsterDigger.WorldMap
{
    public sealed class WorldMapCatalog : ScriptableObject
    {
        public enum Access { StartingTerritory, NorthGate, Planned, RoyalGate, RuinedGate, PharaohGate, AlphaGate, DevilGate }
        public enum LandmarkKind { Laboratory, Gate, Boss, Tomb, Chest, Merchant, Waystone, Bridge }
        public enum ObjectiveKind { AnatomicalSlots, Landmark, Encounter, CoinReward, Bridge }

        [Serializable]
        public sealed class Landmark
        {
            public string id, title, discoveryEncounter;
            public LandmarkKind kind;
            public Sprite icon;
            public Vector3 world;
            public float radius = 3f;
        }

        [Serializable]
        public sealed class Objective
        {
            public ObjectiveKind kind;
            public string id;
            public bool excludePrefix;
            [Min(1)] public int count = 1;
        }

        [Serializable]
        public sealed class Territory
        {
            public string id, title, biome, boss, unlockHint;
            public string[] neighbours, anatomyFamilies;
            public Access access;
            public Vector2 position, size, pathAnchor;
            public Rect worldBounds;
            public Landmark[] landmarks;
            public Objective[] objectives;
            public BodyPartDefinition reward;
            public string destinationId;

            internal Vector2 Project(Vector3 point)
            {
                float x = Mathf.InverseLerp(worldBounds.xMin, worldBounds.xMax, point.x) - .5f;
                float z = Mathf.InverseLerp(worldBounds.yMin, worldBounds.yMax, point.z) - .5f;
                return position + new Vector2(x * size.x * .58f, z * size.y * .32f - size.y * .10f);
            }
        }

        [Serializable]
        public sealed class Route
        {
            public string from, to;
            public Vector2 bend;
            public bool bridge;
        }

        public Territory[] territories;
        public Route[] routes;
    }
}
