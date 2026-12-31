using System.Collections.Generic;
using MonsterDigger.Exploration;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterDigger.WorldMap
{
    // North is always +Z. Rasterize the loaded walk surface once, spreading sampling across frames.
    internal sealed class FieldMap
    {
        private const int Size = 112, Cells = 15;
        private readonly WorldMapProgress progress;
        private readonly GravediggerExploration exploration;
        private readonly CemeteryTapMovement navigation;
        private readonly WorldMapArt art;
        private readonly RectTransform root, player;
        private readonly TMPro.TextMeshProUGUI shopLabel;
        private Transform shop;
        private readonly Texture2D terrain, rim;
        // Keep the frame smooth even when expanded, without increasing NavMesh sample count.
        private static Texture2D MakeRim()
        {
            const int size = 768;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,true) { wrapMode = TextureWrapMode.Clamp };
            var data = new Color32[size*size];
            Color32 dark = new(45,28,44,255), brass = new(230,176,91,255);
            for (int y=0;y<size;y++)
                for (int x=0;x<size;x++)
                {
                    float d = size*.5f - new Vector2(x+.5f-size*.5f,y+.5f-size*.5f).magnitude;
                    if (d < 0 || d > 30) continue;
                    Color32 c = Color32.Lerp(dark,brass,Mathf.Clamp01(Mathf.Min(d-6,21-d)));
                    c.a = (byte)(255*Mathf.Clamp01(Mathf.Min(d,30-d)));
                    data[y*size+x] = c;
                }
            texture.SetPixels32(data);
            texture.Apply(true,true);
            return texture;
        }
        private readonly Color32[] pixels = new Color32[Size*Size];
        private readonly bool[] ground = new bool[Size*Size], visited = new bool[Cells*Cells];
        private readonly byte[] light = new byte[Size*Size];
        private readonly List<Image> markers = new();
        private readonly List<TMPro.TextMeshProUGUI> unknown = new();
        private WorldMapCatalog.Territory area;
        private float span, nextSample;
        private int row, lastCell = -1;
        private bool expanded;

        internal FieldMap(RectTransform parent, WorldMapProgress state, GravediggerExploration owner, CemeteryTapMovement nav, TMPro.TMP_FontAsset font)
        {
            progress = state;
            exploration = owner;
            navigation = nav;
            art = Resources.Load<WorldMapArt>("MonsterDigger/WorldMap");
            root = WorldMapUi.Box(parent,"Compass",Vector2.one*320);
            root.anchorMin = root.anchorMax = new Vector2(0,1);
            root.pivot = new Vector2(0,1);
            root.anchoredPosition = new Vector2(16,-52);
            root.SetAsLastSibling();
            terrain = new Texture2D(Size,Size,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            var map = root.gameObject.AddComponent<RawImage>();
            map.texture = terrain;
            var frame = WorldMapUi.Box(root,"Brass rim",Vector2.one*320).gameObject.AddComponent<RawImage>();
            frame.texture = rim = MakeRim();
            frame.raycastTarget = false;
            var button = root.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => expanded = !expanded);
            var n = WorldMapUi.Label(root,font,"North",44,new Vector2(70,54),new Vector2(0,178));
            n.text = "N";
            n.color = Color.white;
            n.outlineColor = Color.black;
            n.outlineWidth = .4f;
            var needle = WorldMapUi.Picture(root,"North star",null,new Vector2(12,12),new Vector2(0,145));
            needle.color = WorldMapUi.Gold;
            needle.transform.localRotation = Quaternion.Euler(0,0,45);
            shopLabel = WorldMapUi.Label(root, font, "SHOP", 30, new Vector2(106, 44), default);
            shopLabel.color = WorldMapUi.Gold;
            shopLabel.outlineColor = Color.black;
            shopLabel.outlineWidth = .50f;
            shopLabel.gameObject.SetActive(false);
            player = WorldMapUi.Picture(root,"Here",art.player,Vector2.one*67.5f).rectTransform;
        }

        internal void TrackShop(Transform stall) => shop = stall;

        internal void Dispose() { Object.Destroy(terrain); Object.Destroy(rim); }

        private Vector2 Offset(Vector3 world) =>
            (new Vector2(world.x,world.z)-area.worldBounds.center)/span;

        private int Cell(Vector2 p)
        {
            int x = Mathf.Clamp((int)((p.x+.5f)*Cells),0,Cells-1);
            int y = Mathf.Clamp((int)((p.y+.5f)*Cells),0,Cells-1);
            return x+Cells*y;
        }

        private string Key(int i) => $"field/{area.id}/{i}";

        internal void Tick(bool visible)
        {
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible || Time.timeScale <= 0) return;
            Vector2 size = ((RectTransform)root.parent).rect.size;
            float diameter = expanded ? Mathf.Min(size.x*.84f,size.y*.69f) : Mathf.Min(size.x,size.y)*.30f;
            root.localScale = Vector3.one*Mathf.Lerp(root.localScale.x,diameter/320,1-Mathf.Exp(-16*Time.deltaTime));
            if (Time.time < nextSample) return;
            var current = progress.Current;
            if (current == null) return;
            if (area != current)
            {
                area = current;
                span = Mathf.Max(area.worldBounds.width,area.worldBounds.height)*1.44f;
                row = 0;
                lastCell = -1;
                System.Array.Clear(ground,0,ground.Length);
                System.Array.Clear(light,0,light.Length);
                for (int i=0;i<visited.Length;i++)
                {
                    visited[i] = exploration.KnowsMapPoint(Key(i));
                    if (visited[i]) Reveal(i);
                }
                while (markers.Count < area.landmarks.Length)
                {
                    markers.Add(WorldMapUi.Picture(root,"Landmark",art.waystone,Vector2.one*46.5f));
                    var label = WorldMapUi.Label(root,art.font,"Unexplored",40,new Vector2(45,51.25f),default);
                    label.text = "?";
                    label.outlineWidth = .4f;
                    label.color = WorldMapUi.Gold;
                    unknown.Add(label);
                }
                foreach (var m in markers) m.gameObject.SetActive(false);
                foreach (var m in unknown) m.gameObject.SetActive(false);
                player.SetAsLastSibling();
            }
            nextSample = Time.time + (row < Size ? .025f : .12f);
            bool showShop = area.access == WorldMapCatalog.Access.StartingTerritory &&
                shop != null && shop.gameObject.activeInHierarchy;
            if (shopLabel.gameObject.activeSelf != showShop) shopLabel.gameObject.SetActive(showShop);
            if (showShop)
            {
                // Leave the north gate and the chest just south of the stall visible.
                float scale = expanded ? .64f : 1f;
                shopLabel.rectTransform.anchoredPosition = Offset(shop.position) * 320 + new Vector2(22, 21) * scale;
                shopLabel.rectTransform.localScale = Vector3.one * scale;
            }
            Vector2 pos = Offset(progress.PlayerPosition);
            player.anchoredPosition = Vector2.ClampMagnitude(pos,.44f)*320;
            int cell = Cell(pos);
            bool dirty = cell != lastCell;
            if (dirty)
            {
                lastCell = cell;
                if (!visited[cell])
                {
                    visited[cell] = true;
                    Reveal(cell);
                    exploration.LearnMapPoint(Key(cell));
                }
            }
            if (row < Size && navigation != null && navigation.EnsureNavigationReady())
            {
                int limit = Mathf.Min(row+4,Size);
                for (;row<limit;row++)
                    for (int x=0;x<Size;x++)
                    {
                        Vector2 uv = new Vector2(x+.5f,row+.5f)/Size-Vector2.one*.5f;
                        Vector2 q = area.worldBounds.center+uv*span;
                        if (area.worldBounds.Contains(q))
                            ground[row*Size+x] = navigation.TrySampleWalkable(new Vector3(q.x,0,q.y),.24f,out _);
                    }
                dirty = row == Size || row%16 == 0 || dirty;
            }
            if (dirty) Paint();
            for (int i=0;i<area.landmarks.Length;i++)
            {
                var point = area.landmarks[i];
                var icon = markers[i];
                bool known = progress.IsDiscovered(area,point);
                var mark = unknown[i];
                if (icon.gameObject.activeSelf != known) icon.gameObject.SetActive(known);
                if (mark.gameObject.activeSelf == known) mark.gameObject.SetActive(!known);
                var rect = known ? icon.rectTransform : mark.rectTransform;
                rect.anchoredPosition = Vector2.ClampMagnitude(Offset(point.world),.42f)*320;
                rect.localScale = Vector3.one*(expanded ? .64f : 1);
                if (!known) continue;
                icon.sprite = point.icon != null ? point.icon : point.kind switch
                {
                    WorldMapCatalog.LandmarkKind.Boss => art.crown,
                    WorldMapCatalog.LandmarkKind.Laboratory => art.laboratory,
                    WorldMapCatalog.LandmarkKind.Gate or WorldMapCatalog.LandmarkKind.Bridge => art.gate,
                    _ => art.waystone
                };
                bool bridge = point.kind == WorldMapCatalog.LandmarkKind.Bridge;
                if (bridge) rect.localScale *= .46f;
                var tint = progress.Resolved(point) ? new Color(.56f,1,.61f) : bridge ? new Color(1,.38f,.16f) : Color.white;
                if (bridge && icon.color != tint) row = 0;
                icon.color = tint;
            }
        }

        private void Reveal(int cell)
        {
            float spacing = (float)Size / Cells;
            Vector2 center = new Vector2(cell%Cells+.5f,cell/Cells+.5f)*spacing;
            int radius = Mathf.CeilToInt(2.1f*spacing);
            for (int y=Mathf.Max(0,(int)center.y-radius);y<Mathf.Min(Size,center.y+radius);y++)
                for (int x=Mathf.Max(0,(int)center.x-radius);x<Mathf.Min(Size,center.x+radius);x++)
                {
                    float d = Vector2.Distance(center,new Vector2(x+.5f,y+.5f))/spacing;
                    int i = y*Size+x;
                    byte amount = (byte)(255*Mathf.SmoothStep(1,0,Mathf.InverseLerp(.85f,2.1f,d)));
                    if (amount > light[i]) light[i] = amount;
                }
        }

        private void Paint()
        {
            Color32 land = area.access switch
            {
                WorldMapCatalog.Access.RoyalGate => new Color32(75,172,140,128),
                WorldMapCatalog.Access.RuinedGate => new Color32(233,169,96,128),
                WorldMapCatalog.Access.DevilGate => new Color32(97,168,201,160),
                WorldMapCatalog.Access.AlphaGate => new Color32(218,124,82,160),
                WorldMapCatalog.Access.PharaohGate => new Color32(138,186,95,128),
                _ => new Color32(181,149,201,128)
            };
            for (int i=0;i<pixels.Length;i++)
            {
                var uv = new Vector2(i%Size+.5f,i/Size+.5f)/Size-Vector2.one*.5f;
                float r = uv.magnitude;
                pixels[i] = r>.48f ? default :
                    !ground[i] ? new Color32(13,11,28,128) : Color32.Lerp(new Color32(77,75,105,128),land,light[i]/255f);
            }
            terrain.SetPixels32(pixels);
            terrain.Apply(false);
        }
    }
}
