using System;
using TMPro;
using UnityEngine;

namespace MonsterDigger.WorldMap
{
    public sealed class WorldMapArt : ScriptableObject
    {
        [Serializable]
        public sealed class TerritoryArt
        {
            public string id;
            public Sprite illustration, silhouette, portrait;
            public Color portraitGlow = new Color32(81, 132, 216, 255);
        }

        public WorldTerritoryView territoryPrefab;
        public TerritoryArt[] territories;
        public Sprite player, laboratory, waystone, gate, skull, lockFrame, crown, fog, portraitFrame;
        public TMP_FontAsset font;
        public GameObject closeButton, actionButton, teleportButton;

        internal TerritoryArt For(string id) => Array.Find(territories, territory => territory.id == id);
    }
}
