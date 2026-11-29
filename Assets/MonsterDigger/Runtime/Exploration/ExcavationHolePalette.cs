using System;
using UnityEngine;

namespace MonsterDigger.Exploration
{
    [Serializable]
    public sealed class ExcavationHolePalette
    {
        [SerializeField] private Terrain terrain;
        [SerializeField] private TerrainLayer[] layers;
        [SerializeField] private Sprite[] holes;

        public ExcavationHolePalette(Terrain ground, TerrainLayer[] surfaces, Sprite[] sprites)
        {
            terrain = ground;
            layers = surfaces;
            holes = sprites;
        }

        internal Sprite At(Vector3 point)
        {
            TerrainData data = terrain.terrainData;
            Vector3 local = terrain.transform.InverseTransformPoint(point);
            int x = Mathf.Clamp(Mathf.RoundToInt(local.x / data.size.x * (data.alphamapWidth - 1)),
                0, data.alphamapWidth - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(local.z / data.size.z * (data.alphamapHeight - 1)),
                0, data.alphamapHeight - 1);
            float[,,] weights = data.GetAlphamaps(x, z, 1, 1);
            TerrainLayer[] paintedLayers = data.terrainLayers;
            Sprite sprite = holes[0];
            float strongest = -1f;
            for (int i = 0; i < paintedLayers.Length; i++)
            {
                int index = Array.IndexOf(layers, paintedLayers[i]);
                if (index < 0 || weights[0, 0, i] <= strongest)
                    continue;
                strongest = weights[0, 0, i];
                sprite = holes[index];
            }
            return sprite;
        }
    }
}
