using System.Collections.Generic;
using System.Linq;
using Brototo.Lighting;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;

    internal static partial class NecropolisAuthoring
    {
        private static Material Stone()
        {
            var stone = MaterialAt("Sandstone","Universal Render Pipeline/Lit",Art);
            stone.SetTexture("_BaseMap",Texture("02_compacted_sand_derived",false,Art));
            stone.SetFloat("_Smoothness",.05f);
            stone.color = new Color(1.3f,1.1f,1.09f);
            stone.enableInstancing = true;
            EditorUtility.SetDirty(stone);
            return stone;
        }

        // A shared painted atlas keeps these volumes compatible with the standard occlusion shader.
        private static Material Glaze()
        {
            var map=Texture("Temple surfaces",false,Art);
            var material=MaterialAt("Glazed stone","Universal Render Pipeline/Lit",Art);
            material.SetTexture("_BaseMap",map);
            material.SetFloat("_Smoothness",.1f);
            material.enableInstancing=true;
            material.color=new Color(.97f,.92f,.94f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // The same faceted course is used for tapered shafts, plinths and broken masonry.
        private sealed class Masonry
        {
            private readonly List<Vector3> vertices=new();
            private readonly List<Vector2> uv=new();
            private readonly List<int> faces=new();

            internal void Course(float bottom,float top,float width,float cap,int color,
                int sides=4,float depth=1,float x=0,float z=0,float yaw=0,float lean=0)
            {
                var rotation=Quaternion.Euler(0,yaw,0);
                Vector3 Point(int i,bool upper)
                {
                    float angle=(i+.5f)*2*Mathf.PI/sides;
                    float r=(upper?cap:width)*.5f/Mathf.Cos(Mathf.PI/sides);
                    return new Vector3(x+(upper?lean:0),upper?top:bottom,z)+
                        rotation*new Vector3(Mathf.Sin(angle)*r,0,Mathf.Cos(angle)*depth*r);
                }
                for(int i=0;i<sides;i++)
                {
                    Quad(Point(i,false),Point(i+1,false),Point(i+1,true),Point(i,true),color);
                    if(i==0||i==sides-1)continue;
                    int first=vertices.Count;
                    Top(0); Top(i); Top(i+1);
                    void Top(int corner)
                    {
                        float angle=(corner+.5f)*2*Mathf.PI/sides;
                        float r=.49f/Mathf.Cos(Mathf.PI/sides);
                        Add(Point(corner,true),color,.5f+Mathf.Sin(angle)*r,.5f+Mathf.Cos(angle)*r);
                    }
                    Triangle(faces,first,first+1,first+2);
                }
            }

            private void Add(Vector3 position,int color,float u,float v)
            {
                vertices.Add(position);
                // Inset each face to keep neighbouring materials out of the mip footprint.
                float left=(color%3+.065f)/3, bottom=(3-color/3+.08f)/4;
                uv.Add(new Vector2(left+u*.87f/3,bottom+v*.84f/4));
            }

            internal void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color)
            {
                int i=vertices.Count;
                Add(a,color,0,0); Add(b,color,1,0); Add(c,color,1,1); Add(d,color,0,1);
                Triangle(faces,i,i+1,i+2);
                Triangle(faces,i,i+2,i+3);
            }

            // Sample one continuous vein from the stem to the tip, even over the curved segments.
            internal void Leaf(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tile,float start,float end,float left,float right)
            {
                int i=vertices.Count;
                Add(a,tile,left,start); Add(b,tile,left,end);
                Add(c,tile,right,end); Add(d,tile,right,start);
                Triangle(faces,i,i+1,i+2);
                Triangle(faces,i,i+2,i+3);
            }

            // Uneven bevels and partially buried corners avoid a regular grid of flat squares.
            internal void Slab(Vector2 center,float yaw,float height,System.Random rng)
            {
                float chip=.09f+.25f*(float)rng.NextDouble();
                var corners=new Vector2[]{new(.92f,1),new(1,.92f),new(1,chip*.6f),new(1-chip,0),
                    new(.08f,0),new(0,.1f),new(0,.9f),new(.12f,1)};
                var rotation=Quaternion.Euler(0,yaw,0);
                int paint=rng.Next(5)==0?1:0;
                Vector3 Point(Vector2 t,float scale,float y)=>At(center)+
                    rotation*new Vector3((t.x-.5f)*scale,y,(t.y-.5f)*scale*.81f);
                for(int j=0;j<corners.Length;j++)
                {
                    Vector2 a=corners[j],b=corners[(j+1)%corners.Length];
                    Vector3 u=Point(a,.92f,height),v=Point(b,.92f,height);
                    int index=vertices.Count;
                    Add(At(center)+Vector3.up*height,paint,.5f,.5f);
                    Add(u,paint,a.x,a.y);
                    Add(v,paint,b.x,b.y);
                    Triangle(faces,index,index+1,index+2);
                    Quad(Point(a,1.05f,-.015f),Point(b,1.05f,-.015f),v,u,2);
                }
            }

            // Revolve the profile up the outside, over the lip and down into the hollow neck.
            internal void Vessel(int style, float height, float radius)
            {
                const int sides = 10;
                float y = 0, r = radius * .53f;
                void Ring(float level, float width, int tile)
                {
                    float top = height * level, next = radius * width;
                    Vector3 Point(int i, float h, float extent)
                    {
                        float a = (i + .5f) * (2 * Mathf.PI / sides);
                        return new Vector3(Mathf.Sin(a) * extent, h, Mathf.Cos(a) * extent);
                    }
                    for (int i = 0; i < sides; i++)
                    {
                        int first = vertices.Count;
                        float u = i % 5 * .2f;
                        Add(Point(i, y, r), tile, u, 0);
                        Add(Point(i + 1, y, r), tile, u + .2f, 0);
                        Add(Point(i + 1, top, next), tile, u + .2f, 1);
                        Add(Point(i, top, next), tile, u, 1);
                        Triangle(faces, first, first + 1, first + 2);
                        Triangle(faces, first, first + 2, first + 3);
                    }
                    y = top;
                    r = next;
                }
                Ring(.07f,.64f,2);
                Ring(.11f,.64f,5);
                Ring(.35f,.92f,1);
                Ring(.58f,1,style == 12 ? 4 : 3);
                Ring(.64f,.97f,5);
                if (style == 10)
                {
                    Ring(.7f,.91f,5);
                    Course(.68f,.84f,.37f,.29f,6,8);
                    Course(.7f,.78f,.21f,.14f,6,6,1.53f,0,-.17f);
                    foreach (int side in new[]{-1,1})
                    {
                        Course(.8f,1.02f,.13f,.012f,6,5,.75f,.093f*side,.02f,0,.045f*side);
                        Course(.782f,.813f,.054f,.04f,5,4,.72f,.082f*side,-.127f);
                    }
                    return;
                }
                Ring(.77f,.54f,1);
                Ring(.89f,.49f,2);
                Ring(.93f,.68f,5);
                Ring(1,.68f,1);
                Ring(1,.48f,5);
                Ring(.70f,.39f,6);
                Ring(.67f,0,6);
                if (style != 11) return;
                foreach (int side in new[]{-1,1})
                {
                    Vector3 Point(float x,float h,float z) => new(side*x*radius,h*height,z);
                    for(int i=0;i<6;i++)
                    {
                        Vector3 Handle(int step,int corner)
                        {
                            float a = step * Mathf.PI / 6;
                            float w = corner is 0 or 3 ? -.13f : .13f;
                            return Point(.55f+(.59f+w)*Mathf.Sin(a),.73f+(.16f+w*.19f)*Mathf.Cos(a),corner<2?-.028f:.028f);
                        }
                        for(int j=0;j<4;j++)
                        {
                            int k=(j+1)%4;
                            int a=side>0?i+1:i,b=side>0?i:i+1;
                            Quad(Handle(a,j),Handle(b,j),Handle(b,k),Handle(a,k),5);
                        }
                    }
                }
            }

            internal Mesh Mesh(string name)=>SaveMesh("Khepra "+name,vertices,faces,uv,null,Art);

            internal GameObject Save(string name,Material material,Vector3 size)
            {
                var obj=new GameObject(name);
                Render(obj.transform,Mesh(name),material);
                var collider=obj.AddComponent<BoxCollider>();
                collider.center=Vector3.up*size.y*.5f;
                collider.size=size;
                var outline=obj.AddComponent<Outline>();
                outline.OutlineMode=Outline.Mode.OutlineVisible;
                outline.OutlineWidth=1.5f;
                outline.OutlineColor=new Color32(46,24,49,255);
                var prefab=PrefabUtility.SaveAsPrefabAsset(obj,Art+name+".prefab");
                Object.DestroyImmediate(obj);
                return prefab;
            }
        }

        private static GameObject Column(Material mat,bool broken)
        {
            var m=new Masonry();
            m.Course(0,.19f,1.58f,1.49f,2);
            m.Course(.19f,.32f,1.44f,1.36f,0,10);
            m.Course(.32f,.58f,1.22f,1.22f,3,10);
            m.Course(.58f,.67f,1.24f,1.24f,5,10);
            m.Course(.67f,1.41f,1.13f,1.06f,0,10);
            if(broken)
            {
                m.Course(1.41f,1.6f,1.02f,.56f,1,7,1,.04f,0,12,.1f);
                return m.Save("Broken column",mat,new(1.28f,1.48f,1.28f));
            }
            m.Course(1.41f,1.47f,1.05f,1.04f,1,10);
            m.Course(1.47f,2.52f,1.04f,.99f,1,10);
            m.Course(2.52f,2.66f,1.02f,1.09f,5,10);
            m.Course(2.66f,3.04f,1.09f,1.51f,3,10);
            m.Course(3.04f,3.15f,1.51f,1.59f,4,10);
            m.Course(3.15f,3.28f,1.62f,1.62f,5,10);
            m.Course(3.28f,3.47f,1.67f,1.63f,11);
            return m.Save("Lotus column",mat,new(1.29f,3.4f,1.29f));
        }

        private static GameObject Needle(Material mat)
        {
            var m=new Masonry();
            m.Course(0,.23f,1.8f,1.7f,2);
            m.Course(.23f,.57f,1.57f,1.55f,3);
            m.Course(.57f,.69f,1.64f,1.61f,5);
            m.Course(.69f,3.82f,1.31f,.76f,11);
            m.Course(3.82f,3.93f,.77f,.76f,4);
            m.Course(3.93f,4.59f,.76f,.015f,5);
            return m.Save("Sun needle",mat,new(1.48f,4,1.48f));
        }

        private static GameObject Guardian(Material mat)
        {
            var m=new Masonry();
            m.Course(0,.27f,1.75f,1.66f,2,4,1.34f);
            m.Course(.27f,.44f,1.66f,1.66f,5,4,1.34f);
            m.Course(.44f,1.57f,1.23f,.86f,6,8,1.19f,0,.24f);
            m.Course(1.57f,1.75f,1.13f,1.21f,5,8,1,0,-.04f);
            m.Course(1.75f,2.27f,1.24f,.91f,3,8,1,0,-.04f);
            m.Course(2.05f,2.57f,.86f,.72f,6,8,1,0,-.35f);
            m.Course(2.04f,2.32f,.6f,.39f,6,6,1.45f,0,-.83f);
            for(int side=-1;side<=1;side+=2)
            {
                m.Course(.44f,.67f,.42f,.36f,6,6,2,side*.42f,-.57f);
                m.Course(.67f,.78f,.36f,.33f,5,6,1,side*.42f,-.38f);
                m.Course(.78f,1.61f,.31f,.41f,7,6,1,side*.42f,-.35f);
                m.Course(2.49f,3.16f,.32f,.035f,6,5,.82f,side*.25f,-.34f,0,side*.12f);
                m.Course(2.33f,2.43f,.15f,.12f,5,4,.64f,side*.245f,-.71f);
            }
            return m.Save("Jackal sentinel",mat,new(1.53f,2.55f,2.03f));
        }

        private static GameObject Palm(Material mat)
        {
            var m=new Masonry();
            for(int n=0;n<9;n++)
                m.Course(n*.32f,(n+1)*.32f,.38f,.51f,n%2==0?10:2,7,1,n*.065f,0,13*n,.065f);
            Vector3 center=new(.58f,2.82f,0);
            for(int i=0;i<13;i++)
            {
                var q=Quaternion.Euler(0,i*137f,0);
                float size=i<7?1f:.69f;
                Vector3 V(float f,float side)
                {
                    float span=.39f*Mathf.Sin(f*3.1f)+.008f;
                    return center+q*new Vector3(side*span,Mathf.Sin(f*3.4f)*.7f+
                        (i<7?-.37f:.68f)*f-.14f*Mathf.Abs(side),size*f*2.15f);
                }
                for(int j=0;j<5;j++)
                {
                    float t=j*.2f,u=t+.2f;
                    m.Leaf(V(t,-1),V(u,-1),V(u,0),V(t,0),i%2+8,t,u,0,.5f);
                    m.Leaf(V(t,0),V(u,0),V(u,1),V(t,1),i%2+8,t,u,.5f,1);
                    m.Leaf(V(t,1),V(u,1),V(u,-1),V(t,-1),8,t,u,1,0);
                }
            }
            return m.Save("Date palm",mat,new(.65f,2.4f,.55f));
        }

        private static void PlaceRuin(CemeteryPropLibrary props,Material rock,Transform tall,string name,Vector2 point,float angle,Vector3 size)
        {
            var obj=props.Fit(name,tall,point,angle,size);
            var mesh=obj.GetComponentInChildren<MeshRenderer>();
            mesh.sharedMaterial=rock;
            PrefabUtility.RecordPrefabInstancePropertyModifications(mesh);
            if(obj.GetComponentInChildren<Collider>()==null)
            {
                var collider=mesh.gameObject.AddComponent<BoxCollider>();
                var bounds=mesh.GetComponent<MeshFilter>().sharedMesh.bounds;
                collider.center=bounds.center;
                collider.size=bounds.size*(name=="stone-wall"?.89f:.66f);
            }
        }

        private static void DressRim(Transform tall, CemeteryPropLibrary props, Material rock)
        {
            var border = Node(tall, "Sandstone outcrops");
            var rng = new System.Random(704);
            float Range(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
            // The original boulders mark vertices. Fill the intervening shelves, leaving both bridges clear.
            for (int i=1;i<Rim.Length;i++)
            {
                if(i==19)continue;
                var start=Rim[i];
                var edge=Rim[(i+1)%Rim.Length]-start;
                var along=edge.normalized;
                var inward=new Vector2(-along.y,along.x);
                float yaw=-Mathf.Atan2(along.y,along.x)*Mathf.Rad2Deg;
                for(float step=Range(.82f,1.54f);step<edge.magnitude-.38f;)
                {
                    bool masonry=(i is 5 or 12 or 16 or 24 or 30 or 34) && step<1.6f;
                    float width=masonry?2.45f:Range(1.05f,2.25f);
                    var point=start+along*step+inward*Range(.03f,.42f);
                    step+=width*Range(.77f,1.17f);
                    if(Mathf.Abs(point.x)<3.45f || DistanceToRoutes(point,Roads)<2.1f ||
                        Finds.Any(f=>Vector2.Distance(f,point)<2.6f))continue;
                    float height=masonry?1.13f:width*Range(.48f,1.04f);
                    string model=masonry?"stone-wall":width>1.62f?"rock-large":"rock-medium";
                    PlaceRuin(props,rock,border,model,point,yaw+Range(-13,13),
                        new Vector3(width,height,masonry?.74f:width*Range(.72f,.94f)));
                    if(rng.Next(3)==0)continue;
                    var chip=point+along*width*.46f+inward*Range(.48f,.84f);
                    float size=Range(.48f,.89f);
                    PlaceRuin(props,rock,border,"rock-small",chip,Range(0,360),new Vector3(size,size*.66f,size*.82f));
                }
            }
        }

        private static void Dress(Transform root,Transform tall)
        {
            var mat=Glaze();
            var needle=Needle(mat);
            var column=Column(mat,false);
            var stump=Column(mat,true);
            var jackal=Guardian(mat);
            var palm=Palm(mat);
            var facade=new Masonry();
            facade.Course(0,.35f,3.8f,3.65f,2,4,.57f);
            facade.Course(.35f,4.52f,3.65f,3.11f,11,4,.57f);
            facade.Course(4.52f,4.75f,3.28f,3.48f,3,4,.57f);
            facade.Course(4.75f,4.95f,3.48f,3.63f,4,4,.57f);
            facade.Course(4.95f,5.17f,3.77f,3.77f,5,4,.57f);
            for(int i=-1;i<=1;i+=2)
            {
                facade.Course(.42f,4.51f,.54f,.54f,3,4,.28f,i*.91f,-.97f);
                facade.Course(2,2.52f,.09f,.76f,5,4,.28f,i*.91f,-1.08f);
                facade.Course(2.52f,3.04f,.76f,.09f,5,4,.28f,i*.91f,-1.08f);
            }
            var pylon=facade.Save("Pylon",mat,new(3.55f,4.8f,2));
            void Place(GameObject prefab,float x,float z,float yaw=0,float scale=1)
            {
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,tall);
                obj.transform.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));
                obj.transform.localScale=Vector3.one*scale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
            }
            foreach(int s in new[]{-1,1})
            {
                Place(column,s*3.4f,131.94f,0,.92f);
                Place(jackal,s*4.55f,135.3f,s*18,.88f);
                Place(needle,s*3.6f,149+s*.75f,8*s,s<0?1:.87f);
                Place(column,s*5.7f,168.8f,0,1.26f);
                Place(jackal,s*4.8f,166.4f,10*s,1.03f);
                Place(column,s*6.9f,173,0,1.1f);
                Place(column,s*6.9f,177,0,1.1f);
                Place(pylon,s*4.35f,179.1f);
                Place(jackal,s*3.85f,176.6f,12*s,1.07f);
            }
            Place(needle,6.1f,159,-9,.82f);
            Place(needle,-10,161,10,.73f);
            Place(stump,-6,145,13);
            Place(stump,-1.6f,157,-15,.83f);
            Place(stump,-11,140,-26,.77f);
            Place(stump,8,142,5);
            Place(stump,14.4f,165,-5);
            Place(stump,-19.8f,162.6f,-11);
            Place(column,21,164,9,.84f);
            Place(column,-21,156,-12,.82f);
            Place(palm,13.3f,147.2f,15,.93f);
            Place(palm,14.9f,148.4f,71,1.25f);
            Place(palm,20.8f,144,167,1.17f);
            Place(palm,19.5f,142.1f,8,.78f);
            Place(palm,9.3f,138,25,.89f);
            Place(palm,-22,146,64,.77f);
            Place(palm,-23,163,37,1.06f);
            Place(palm,-24.4f,162.5f,75,.72f);

            var props=new CemeteryPropLibrary();
            var rock=Stone();
            void Ruin(string name,Vector2 point,float angle,Vector3 size) =>
                PlaceRuin(props,rock,tall,name,point,angle,size);
            DressRim(tall,props,rock);
            for(int i=2;i<Rim.Length;i++)
            {
                if(i==19||i==20||i%6==4)continue;
                var point=Vector2.MoveTowards(Rim[i],Center,.34f+.72f*Mathf.Abs(Mathf.Cos(i*2.7f)));
                if(i%4==1 || i%6==3)
                {
                    var next=Vector2.Lerp(Rim[i],Rim[(i+1)%Rim.Length],.34f);
                    Ruin("rock-small",Vector2.MoveTowards(next,Center,.52f),i*52,new Vector3(1.28f,.72f,.98f));
                }
                float size=1.04f+Mathf.Abs(Mathf.Sin(i*2.35f))*1.36f;
                Ruin(i%3==0?"rock-large":"rock-medium",point,114*i,new Vector3(size,size*.64f,size*.87f));
            }
            foreach(var wall in new (float x,float z,float angle,float length)[]{
                (-9,136,18,3),(-17,146,74,3.6f),(-6,150,55,2.9f),(-21,159,92,3),
                (-17,163,7,4),(-14,163,-6,1.6f),(-7,155,-14,3.2f),(11,140,-30,3.3f),
                (20.6f,161,89,3.4f),(18,165,4,4),(14,157,-21,2.6f),
                (-7,171,90,3),(7,171,90,3),(-7,175,90,2.8f),(7,175,90,2.8f)})
                Ruin("stone-wall",new Vector2(wall.x,wall.z),wall.angle,new Vector3(wall.length,.91f,.64f));
            var lights=Node(root,"Watch fires");
            var lighting=Asset<Brototo.Lighting.LightingSettings>("Assets/MonsterDigger/Art/Lighting/CemeteryNight.asset");
            var brazier=Asset<GameObject>("Assets/MonsterDigger/Art/Cemetery/Zone02/SkullBrazier.prefab");
            var amber=MaterialAt("Amber","Monster Digger/Cemetery Flame",Art);
            amber.SetFloat("_Amber",1);
            EditorUtility.SetDirty(amber);
            foreach(var fire in Fires)
            {
                var obj=Zone02Iteration02Authoring.Place(brazier,lights,At(fire),new Vector3(.81f,1.13f,.81f),12);
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
                var foot=Node(lights,"Brazier base");
                foot.position=At(fire)+Vector3.up*.48f;
                foot.gameObject.AddComponent<BoxCollider>().size=new Vector3(.57f,.96f,.57f);
                CemeteryBrazierAuthoring.PlaceFlame(lights,At(fire)+Vector3.up*.94f,.71f);
                var flame=lights.GetChild(lights.childCount-1).GetComponent<MeshRenderer>();
                flame.sharedMaterial=amber;
                PrefabUtility.RecordPrefabInstancePropertyModifications(flame);
                var halo=Node(lights,"Amber glow");
                halo.position=At(fire)+Vector3.up*.035f;
                halo.gameObject.AddComponent<FakeLightSource>().Configure(lighting,new Color(1,.52f,.1f),1.25f,.31f);
            }
            TintGround(root.GetComponent<MeshFilter>().sharedMesh,tall.GetComponentsInChildren<Collider>());
            Mist(root);
            Details(root,mat);
        }

        internal static void TintGround(Mesh floor,IEnumerable<Collider> surfaces)
        {
            // Bake shallow ambient contact into the existing terrain blend, with no projected lights.

            var tint=floor.colors;
            var points=floor.vertices;
            foreach(var surface in surfaces)
            {
                var bounds=surface.bounds;
                for(int i=0;i<points.Length;i++)
                {
                    var sample=points[i];
                    sample.y=bounds.center.y;
                    float contact=Mathf.Clamp01(1-bounds.SqrDistance(sample)/2.8f);
                    tint[i].b*=1-.88f*contact;
                    tint[i].g=Mathf.Max(tint[i].g,contact*.58f);
                }
            }
            floor.colors=tint;
            EditorUtility.SetDirty(floor);
        }

        private static void Mist(Transform root)
        {
            var layer=Node(root,"Dust over the chasm");
            layer.position=new Vector3(0,0,155);
            var mist=Node(layer,"Low dust");
            var clouds=Node(layer,"Ochre clouds");
            var fog=Asset<Sprite>("Assets/MonsterDigger/Art/UI/WorldMap/effects/purple_fog.png");
            for(int i=0;i<8;i++)
            {
                float angle=i*Mathf.PI*.25f;
                var parent=i%2==0?mist:clouds;
                Zone02ArtAuthoring.Cloud(parent,fog,new Vector3(26*Mathf.Sin(angle),-5-i%2*4,
                    24*Mathf.Cos(angle)),i%2==0?36:50,.43f,i*47);
                var cloud=parent.GetChild(parent.childCount-1);
                cloud.name="Desert haze";
                cloud.GetComponent<SpriteRenderer>().color=new Color(.84f,.85f,.68f,.19f);
            }
            using var data=new SerializedObject(layer.gameObject.AddComponent<MonsterDigger.Exploration.CemeteryVoidParallax>());
            data.FindProperty("mist").objectReferenceValue=mist;
            data.FindProperty("clouds").objectReferenceValue=clouds;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Details(Transform root,Material glaze)
        {
            var material=MaterialAt("Offering fragments","Monster Digger/Cemetery Ground Details",Art);
            material.SetTexture("_BaseMap",Texture("Details",true,Art));
            material.renderQueue=2980;
            EditorUtility.SetDirty(material);
            var random=new System.Random(481);
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            var slabs=new Masonry();
            var pottery=Node(root,"Temple offerings");
            var pots=new Mesh[4];
            for(int i=0;i<pots.Length;i++)
            {
                var vessel=new Masonry();
                vessel.Vessel(10+i,new[]{1f,.72f,.43f,.39f}[i],new[]{.23f,.186f,.206f,.149f}[i]);
                pots[i]=vessel.Mesh("Offering jar "+i);
            }
            void Jar(Vector2 p,int style)
            {
                var jar=Node(pottery,"Offering jar");
                // Use the old card's random sample for yaw to keep the surrounding scatter stable.
                jar.SetPositionAndRotation(At(p),Quaternion.Euler(0,Range(-32,32),0));
                Render(jar,pots[style-10],glaze);
                var outline=jar.gameObject.AddComponent<Outline>();
                outline.OutlineMode=Outline.Mode.OutlineVisible;
                outline.OutlineWidth=1.5f;
                outline.OutlineColor=new Color32(46,24,49,255);
            }
            var v=new List<Vector3>();
            var uv=new List<Vector2>();
            var colors=new List<Color>();
            var faces=new List<int>();
            void Card(Vector2 p,int tile,float size)
            {
                bool upright=tile is >=4 and <=7 or 20;
                Vector3 up=(upright?new Vector3(0,.89f,.45f):Vector3.forward)*size;
                Vector3 right=Vector3.right*.5f*size;
                Vector3 start=At(p)+Vector3.up*Range(.022f,.04f)-up*(upright?.16f:.5f);
                int i=v.Count;
                v.Add(start-right);v.Add(start+right);v.Add(start-right+up);v.Add(start+right+up);
                for(int j=0;j<4;j++)
                {
                    uv.Add(new Vector2((tile%5*204+5+j%2*194)/1024f,1-(tile/5*204+199-j/2*194)/1024f));
                    colors.Add(new Color(.65f,.7f,.85f,1));
                }
                Triangle(faces,i,i+2,i+1);Triangle(faces,i+1,i+2,i+3);
            }
            for(int k=0;k<6;k++)
            {
                float z0=129+9*k;
                for(int j=0;j<124;j++)
                {
                    Vector2 p=new(Range(-29,29),Range(z0,z0+9));
                    if(!Inside(p,Rim)||Pools[0].Covers(p)||Finds.Any(f=>(p-f).sqrMagnitude<1.6f))continue;
                    float trail=DistanceToRoutes(p,Roads);
                    if(trail<1.12f||Mathf.PerlinNoise(p.x*.22f+12,p.y*.24f)<.46f)continue;
                    int tile=random.Next(0,5) switch {0=>3,1=>9,2=>8,3=>4,_=>16+j%4};
                    Card(p,tile,Range(.45f,1.35f));
                    if(j%2==0)Card(p+new Vector2(.44f,-.21f),j%3==0?20:9,Range(.37f,.8f));
                }
                foreach(Vector2 p in Finds.Where(p=>p.y>=z0&&p.y<z0+9))
                {
                    Card(p+new Vector2(-1.22f,.83f),21,1.54f);
                    Card(p+new Vector2(-.45f,.86f),22,1.02f);
                    Card(p+new Vector2(1.35f,-.24f),14,.84f);
                    Jar(p+new Vector2(1.59f,.24f),12);
                }
                foreach(var p in new Vector2[]{new(-2,138),new(2,134),new(-2,131),new(1,145),new(-8,142),
                    new(-13,151),new(9,161),new(15,159),new(-16,156),new(2,163),new(5,150),new(-9,153)})
                    if(p.y>=z0&&p.y<z0+9)
                    {
                        Card(p,2,1.65f);
                        Card(p+new Vector2(.79f,-.12f),3,1.38f);
                        Card(p+new Vector2(1.05f,.28f),9,.81f);
                    }
                for(int j=0;j<28;j++)
                {
                    var plant=Pools[0].Point(j*.2244f,Range(1.04f,1.26f));
                    if(plant.y>=z0&&plant.y<z0+9)Card(plant,4+j%4,Range(.65f,1.55f));
                }
                foreach(var p in new Vector2[]{new(-19.5f,161),new(-15,161.7f),new(16,163),new(19.6f,163.7f),new(-4,177),new(4,177),new(-4,137),new(3.5f,137)})
                    if(p.y>=z0&&p.y<z0+9)
                    {
                        Jar(p,10);Jar(p+new Vector2(.55f,-.2f),11);
                        Jar(p+new Vector2(.96f,-.24f),13);
                    }
                string label="Khepra details "+k;
                Render(Node(root,label),SaveMesh(label,v,faces,uv,colors,Art),material);
                v.Clear();faces.Clear();uv.Clear();colors.Clear();
            }
            foreach(var group in new Vector2[]{new(0,132),new(-2,148),new(1.8f,154),new(13,160),new(-13,160),new(0,168),new(0,174),new(0,178)})
            {
                int width=group.y>=174?4:2;
                for(int row=-2;row<=(group.y==174?1:2);row++)
                    for(int col=-width;col<=width;col++)
                    {
                        if(Range(0,1)<.31f+.10f*Mathf.Abs(col))continue;
                        float x=group.x+col*1.12f+row%2*.47f,z=group.y+row*.88f;
                        slabs.Slab(new Vector2(x+Range(-.03f,.03f),z),Range(-9,9),Range(.028f,.068f),random);
                    }
            }
            Render(Node(root,"Buried courses"),slabs.Mesh("Paving"),glaze);
        }
    }
}
