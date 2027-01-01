using System.Collections.Generic;
using System.Linq;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEngine;

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;

    internal static partial class ForestAuthoring
    {
        private static readonly Vector2[] Lights={new(1.86f,4.7f),new(-2,24.3f),new(-16,29),new(-27,38),new(-29,43),new(26,31),new(33,67),new(-2,103),new(2,103)};
        private static void Lamps(Transform tall,Vector3 anchor,Material glow,Material dark)
        {
            var metal=Tint("Aged bronze",new Color(.49f,.31f,.16f));
            foreach(var p in Lights)
            {
                var node=CemeteryMapAuthoring.Group(tall,"Copper guide light");
                node.position=At(p,anchor);
                Block(node,"Stake",new(0,.41f,0),new(.14f,.82f,.14f),metal);
                Block(node,"Sill",new(0,.81f,0),new(.36f,.09f,.36f),dark);
                Block(node,"Lantern",new(0,1.03f,0),new(.255f,.39f,.255f),glow);
                Block(node,"Shade",new(0,1.26f,0),new(.42f,.11f,.42f),metal);
                Block(node,"Finial",new(0,1.37f,0),new(.23f,.14f,.23f),metal);
            }
        }

        private static void Shadows(Transform root,Transform tall,Vector2[] rim)
        {
            var mat=MaterialAt("Woodland shade","Monster Digger/Cemetery Ground Details",Art);
            var vertices=new List<Vector3>();var colors=new List<Color>();var faces=new List<int>();
            var uv=new List<Vector2>();
            foreach(Transform node in tall)
            {
                if(!node.TryGetComponent<Collider>(out var collider)) continue;
                var bounds=collider.bounds;
                var p=bounds.center;
                p.y=.012f;
                bool plant=node.name is "Fir" or "Oak";
                float r=plant?1.46f*node.localScale.x:.55f;
                var size=bounds.extents+new Vector3(r,0,r);
                int start=vertices.Count;
                vertices.Add(p);uv.Add(Vector2.zero);
                colors.Add(new Color(.022f,.016f,.038f,plant?.62f:.48f));
                for(int j=0;j<12;j++)
                {
                    float a=j*Mathf.PI/6;
                    var q=p+new Vector3(Mathf.Cos(a)*size.x,0,Mathf.Sin(a)*size.z);
                    if(!Inside(new Vector2(q.x,q.z),rim))q=p;
                    vertices.Add(q);uv.Add(Vector2.zero);colors.Add(new Color(.022f,.016f,.038f,0));
                    Triangle(faces,start,start+1+(j+1)%12,start+1+j);
                }
            }
            Render(CemeteryMapAuthoring.Group(root,"Soft contact shadows"),
                SaveMesh("Woodland shade",vertices,faces,uv,colors,Art),mat);
        }

        private static Mesh PaintFloor(Vector3 anchor,Vector2[] rim,List<Vector2> cover)
        {
            Color Blend(Vector2 pos)
            {
                Vector2 p=pos-new Vector2(anchor.x,anchor.z);
                float flecks=Mathf.PerlinNoise(p.x*.31f+12,p.y*.31f+7);
                float patch=Mathf.PerlinNoise(p.x*.091f+13,p.y*.081f+8);
                float width=.68f+.95f*Mathf.PerlinNoise(p.x*.074f,p.y*.069f);
                float track=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(width,width+1.16f,
                    DistanceToRoutes(p,Tracks,1)+(flecks-.5f)*1.43f));
                track*=Mathf.Lerp(.77f,1,flecks);
                track=Mathf.Max(track,.91f*Mathf.Clamp01(1-Digs.Min(d=>(d-p).sqrMagnitude)/8));
                float nearest=float.MaxValue;
                foreach(var tree in cover) nearest=Mathf.Min(nearest,(tree-p).sqrMagnitude);
                float shade=1-Mathf.Clamp01(nearest/9f);
                // Let the tree roots reclaim the tread along the outside of bends.
                track*=Mathf.SmoothStep(.05f,1f,Mathf.InverseLerp(.12f,2.52f,nearest));
                float moss=Mathf.Clamp01(patch*.54f+shade*.73f)*(1-track);
                float warm=1-Mathf.Clamp01(Lights.Min(t=>(t-p).sqrMagnitude)/9);
                return new Color(track,moss,shade,warm);
            }
            return MakeGround(rim,Bake(new(0,56),anchor),Blend,"Sylva ground",Art,3);
        }

        private static void ComposeGround(Transform root,Vector3 anchor,Vector2[] rim,List<Vector2> cover,System.Random random)
        {
            var mat=MaterialAt("Sylva moss and tracks","Monster Digger/Sylva Ground",Art);
            mat.SetTexture("_Meadow",Texture("meadow",false,Art));
            mat.SetTexture("_Track",Texture("trail",false,Art));
            mat.SetTexture("_Thicket",Texture("understory",false,Art));
            EditorUtility.SetDirty(mat);
            var ground=PaintFloor(anchor,rim,cover);
            Render(root.Find("Walkable forest"),ground,mat);
            var layer=CemeteryMapAuthoring.Group(root,"Blue hour");
            layer.position=At(new(0,54),anchor);
            var mist=CemeteryMapAuthoring.Group(layer,"Mist");
            var clouds=CemeteryMapAuthoring.Group(layer,"Clouds");
            var fog=Asset<Sprite>("Assets/MonsterDigger/Art/UI/WorldMap/effects/purple_fog.png");
            for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.PI/8;
                var parent=i%2==0?mist:clouds;
                Zone02ArtAuthoring.Cloud(parent,fog,new Vector3(40*Mathf.Sin(angle),-5-i%2*4,
                    40*Mathf.Cos(angle)),i%2==0?44:62,.43f,i*47);
                parent.GetChild(parent.childCount-1).GetComponent<SpriteRenderer>().color=new(.31f,.77f,.81f,.23f);
            }
            using var data=new SerializedObject(layer.gameObject.AddComponent<CemeteryVoidParallax>());
            data.FindProperty("mist").objectReferenceValue=mist;
            data.FindProperty("clouds").objectReferenceValue=clouds;
            data.ApplyModifiedPropertiesWithoutUndo();
            Understory(root,anchor,rim,cover,random);
        }

        private static void Understory(Transform root,Vector3 anchor,Vector2[] rim,List<Vector2> cover,System.Random rng)
        {
            // Top-left source pixels, including only a single silhouette in each inset rectangle.
            RectInt[] cells={new(19,674,161,120),new(194,674,145,112),new(352,677,129,109),new(496,677,130,109),
                new(637,677,135,108),new(1081,662,136,127),new(22,806,134,95),new(176,808,95,91),
                new(725,793,92,107),new(947,810,81,89),new(16,923,141,85),new(179,940,83,60),
                new(281,929,115,69),new(504,950,94,47),new(951,950,70,44),new(408,951,67,48),
                new(367,1016,178,98),new(712,1019,153,75),new(890,1029,71,61)};
            var mat=MaterialAt("Forest atlas","Universal Render Pipeline/Unlit",Art);
            mat.SetTexture("_BaseMap",Texture("decorations",true,Art));
            mat.SetColor("_BaseColor",new Color(.83f,.84f,.83f));
            mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.46f);mat.SetFloat("_Cull",0);
            mat.EnableKeyword("_ALPHATEST_ON");mat.renderQueue=2450;
            EditorUtility.SetDirty(mat);
            var details=CemeteryMapAuthoring.Group(root,"Forest floor");
            var v=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            for(int zone=0;zone<16;zone++)
            {
                bool Here(Vector2 p)=>Mathf.Clamp((int)((p.x+54)/27),0,3)+4*Mathf.Clamp((int)(p.y/27),0,3)==zone;
                foreach(var p in cover)
                {
                    if(!Here(p))continue;
                    if(rng.Next(3)==0)Add(p+Vector2.down*.39f,16,1.34f);
                    int n=rng.Next(2,6);
                    for(int i=0;i<n;i++)
                    {
                        float a=(float)rng.NextDouble()*6.28f;
                        Vector2 d=p+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(.49f+.24f*i);
                        if(DistanceToRoutes(d,Tracks)>.92f && Digs.All(k=>(k-d).sqrMagnitude>1.3f))
                            Add(d,i==0?rng.Next(10):rng.Next(10,16),.49f+(float)rng.NextDouble()*.54f);
                    }
                }
                foreach(var route in Tracks)
                for(int i=1;i<route.Length;i++)
                {
                    var delta=route[i]-route[i-1];
                    var side=new Vector2(delta.y,-delta.x).normalized;
                    for(int j=0;j<6;j++)
                    {
                        var p=route[i-1]+delta*(j/6f)+side*((j%2==0?1:-1)*(1.65f+Mathf.Sin(i+j*4)*.65f));
                        if(Here(p))Add(p,j==1?rng.Next(10):rng.Next(10,16),.38f+.11f*(i%4));
                    }
                }
                for(int i=0;i<17;i++)
                {
                    Vector2 p=new(36.8f-.135f*i+(i%2)*.34f,57+i*.57f);
                    if(Here(p))Add(p,18,.34f,.23f);
                }
                foreach(var p in new Vector2[]{new(33,66),new(36.4f,66.8f),new(38.1f,63)})
                    if(Here(p))Add(p,17,.92f);
                if(v.Count==0)continue;
                Render(CemeteryMapAuthoring.Group(details,"Understory "+zone),SaveMesh("Forest decorations "+zone,v,faces,uv,null,Art),mat);
                faces.Clear();uv.Clear();v.Clear();
            }
            void Add(Vector2 p,int id,float size,float yaw=0)
            {
                var cell=cells[id];var world=Bake(p,anchor);
                float w=size*.5f,h=w*cell.height/cell.width;
                if(!Inside(world,rim)||!Inside(world+Vector2.one*w,rim)||!Inside(world-Vector2.one*w,rim))return;
                int k=v.Count;
                Vector3 c=new(world.x,.023f+.001f*(k%13),world.y);
                var x=new Vector3(Mathf.Cos(yaw),0,Mathf.Sin(yaw))*w;
                var z=new Vector3(-Mathf.Sin(yaw),0,Mathf.Cos(yaw))*h;
                var rise=Vector3.up*(id<16?h*1.1f:0);
                v.Add(c-x-z);v.Add(c-x+z+rise);v.Add(c+x+z+rise);v.Add(c+x-z);
                uv.Add(new Vector2(cell.xMin,1254-cell.yMax)/1254);uv.Add(new Vector2(cell.xMin,1254-cell.yMin)/1254);
                uv.Add(new Vector2(cell.xMax,1254-cell.yMin)/1254);uv.Add(new Vector2(cell.xMax,1254-cell.yMax)/1254);
                Triangle(faces,k,k+1,k+2);Triangle(faces,k,k+2,k+3);
            }
        }
    }
}
