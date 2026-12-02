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
        }

        public WorldTerritoryView territoryPrefab;
        public TerritoryArt[] territories;
        public Sprite player, laboratory, waystone, gate, tomb, chest, skull, lockFrame, crown, target, fog;
        public TMP_FontAsset font;
        public GameObject closeButton, iconButton, actionButton;

        internal TerritoryArt For(string id) => Array.Find(territories, territory => territory.id == id);
    }
}
