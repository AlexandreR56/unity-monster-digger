using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;

    internal static partial class ForestAuthoring
    {
        private static void Dress(Transform root,Transform tall,Vector3 anchor,Vector2[] rim)
        {
            var wood=new Woodland();
            var amber=MaterialAt("Lantern amber","Universal Render Pipeline/Unlit",Art);
            amber.shader=Shader.Find("Universal Render Pipeline/Unlit");
            amber.SetColor("_BaseColor",new Color(1.5f,.91f,.40f));
            EditorUtility.SetDirty(amber);
            var dark=Tint("Deep shadow",new(.055f,.042f,.08f));
            Buildings(tall,anchor,amber,dark);
            var rng=new System.Random(53491);
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            var stems=new List<Vector2>();
            var cover=new List<Vector2>();

            Transform Prop(string name,Vector2 p,Mesh mesh,Vector3 size,float yaw)
            {
                var node=CemeteryMapAuthoring.Group(tall,name);
                node.SetPositionAndRotation(At(p,anchor),Quaternion.Euler(0,yaw,0));
                node.localScale=size;
                wood.Put(node,mesh);
                return node;
            }
            void Tree(Vector2 p,int kind,float size)
            {
                bool oak=kind>=3;
                var node=Prop(oak?"Oak":"Fir",p,wood.trees[kind],Vector3.one*size,Range(0,360));
                var trunk=node.gameObject.AddComponent<CapsuleCollider>();
                trunk.radius=oak?.48f:.23f;
                trunk.height=1.76f;trunk.center=Vector3.up*.83f;
                stems.Add(p);
                cover.Add(p);
            }
            Transform Rock(Vector2 p,float width,float height,bool solid=true)
            {
                var node=Prop("Mossy outcrop",p,wood.rocks[rng.Next(3)],new(width,height,width),Range(0,360));
                if(solid)Solid(node,new(0,.37f,0),new(1.43f,.85f,1.31f));
                cover.Add(p);
                return node;
            }
            // The portraits see only about five metres across at ground level.
            Tree(new(3.13f,24.7f),3,1.12f);
            Tree(new(-2,6),0,.87f); Tree(new(2.94f,7.3f),1,1.06f);
            Tree(new(-5.3f,13.4f),1,.86f);Tree(new(1.28f,15.92f),2,.93f);
            Tree(new(-4.3f,20.8f),0,.82f);
            Tree(new(-34.67f,45.2f),1,1.07f);Tree(new(-28.5f,41.8f),2,.74f);
            Tree(new(30.33f,31),1,.98f);Tree(new(24.4f,33.2f),0,.81f);
            Tree(new(33.8f,46.6f),2,.87f);Tree(new(30.2f,48.2f),0,1.03f);
            Tree(new(-5.9f,92),4,.87f);Tree(new(9.4f,95.3f),3,.94f);
            var groups=new Vector2[]{new(-22,20),new(22,21),new(-43,46),new(21,54),new(-30,86),
                new(32,79),new(-15,93),new(12,68),new(15,42),new(-12,50),new(-8,33),new(42,43),new(-13,65)};
            var reserved=new Vector2[]{new(-39,66),new(-19,43),new(-6,82),new(-24,34),new(1,62),new(-23,61)};
            bool Space(Vector2 p,float separation)
            {
                return p.y>5 && Inside(Bake(p,anchor),rim) && OpenDistance(p)>0 && DistanceToRoutes(p,Tracks)>2.38f
                    && Digs.All(d=>(d-p).sqrMagnitude>5) && stems.All(d=>(d-p).sqrMagnitude>separation*separation)
                    && reserved.All(d=>(d-p).sqrMagnitude>9) && !(p.y>98 && Mathf.Abs(p.x)<5);
            }
            for(int i=0;i<1300 && stems.Count<330;i++)
            {
                bool group=i%3!=0;
                var p=group?groups[i%groups.Length]+new Vector2(Range(-8,8),Range(-8,8)):new(Range(-49,49),Range(5,102));
                if(Space(p,group?1.95f:3.26f)) Tree(p,i%10==0?3+i%2:rng.Next(3),Range(.65f,1.18f));
            }
            // Broken stands on the shoulders of the trail, not parallel rows.
            foreach(var route in Tracks)
            for(int i=1;i<route.Length;i++)
            {
                Vector2 a=route[i-1],b=route[i],side=new Vector2(b.y-a.y,a.x-b.x).normalized;
                for(int n=0;n<3;n++)
                {
                    Vector2 p=Vector2.Lerp(a,b,Range(.05f,.95f))+side*Range(2.43f,4.12f)*(n%2==0?1:-1);
                    if(Space(p,2.1f))Tree(p,rng.Next(3),Range(.59f,.99f));
                }
            }
            for(int i=1;i<rim.Length;i++)
            {
                if(i==19)continue;
                Vector2 a=OutlineLocal(i),b=OutlineLocal((i+1)%rim.Length);
                Vector2 inward=new Vector2(a.y-b.y,b.x-a.x).normalized;
                for(float step=Range(.6f,1.4f);step<(b-a).magnitude;step+=Range(.91f,2.86f))
                {
                    Vector2 p=Vector2.MoveTowards(a,b,step)+inward*Range(.04f,.51f);
                    if(Mathf.Abs(p.x)<3.1f||stems.Any(t=>(t-p).sqrMagnitude<1f))continue;
                    float r=Range(.42f,1.34f);
                    Rock(p,r,r*Range(.51f,1.45f),r>.64f);
                }
            }
            Vector2 OutlineLocal(int i)=>rim[i]-new Vector2(anchor.x,anchor.z);

            foreach(var (x,z,scale) in new[]{(-39,68,1.31f),(-26,65,1.57f),(2,12,.69f),(-4,25,.77f),(24,30,.68f),(30,49,.97f)})
            {
                var stump=Prop("Split stump",new(x,z),wood.stump,Vector3.one*scale,Range(0,360));
                Solid(stump,new(0,.43f,0),new(.88f,.86f,.88f));
                wood.Cut(stump,new(0,.984f,0),Vector3.up,.32f);
            }
            foreach(var (x,z,yaw) in new[]{(-34.7f,44f,72),(-37f,67.8f,14),(25f,40f,12),(37f,63f,82),(-1f,18f,46),(12f,59f,6)})
            {
                var log=Prop("Windfall",new(x,z),wood.log,Vector3.one,yaw);
                Solid(log,new(0,.3f,0),new(2.66f,.6f,.49f));
                wood.Cut(log,new(-1.369f,.3f,0),new(-1,-.018f,0),.38f);
                wood.Cut(log,new(1.429f,.35f,0),new(1,.018f,0),.224f);
            }
            // A recessed, shadowed throat between two stacks of boulders.
            foreach(float side in new[]{-1f,1f})
            {
                Rock(new(35+side*1.77f,68.2f),1.25f,2.49f);
                Rock(new(35+side*2.83f,67.5f),.97f,1.44f);
                Rock(new(35+side*2.41f,69.6f),1.64f,2.7f);
            }
            var crown=Rock(new(35,68.93f),2.02f,1.62f,false);
            crown.position+=Vector3.up*1.68f;
            Block(tall,"Burrow",At(new(35,69),anchor)-tall.position+Vector3.up*1.04f,new(2.83f,2.13f,1.74f),dark,true);
            var sigil=CemeteryMapAuthoring.Group(tall,"Den carving");
            sigil.position=At(new(35,66.97f),anchor)+Vector3.up*2.45f;
            sigil.localScale=Vector3.one*2.25f;sigil.rotation=Quaternion.Euler(-64,0,0);
            Render(sigil,Emblem(Mark.Pack),amber);
            var slate=Tint("Carved basalt",new Color(.30f,.29f,.42f));
            Medallion(sigil,slate);

            for(int i=0;i<15;i++)
            {
                float a=i*.243f-.13f;
                Vector2 p=new(2+8.8f*Mathf.Cos(a),91+8.3f*Mathf.Sin(a));
                if(Mathf.Abs(p.x)<2.7f)continue;
                Rock(p,Range(.85f,1.6f),Range(1.04f,2.56f));
            }
            foreach(int side in new[]{-1,1})
            {
                Rock(new(side*3.5f,104.7f),1.67f,2.8f);
                Rock(new(side*4.74f,103.3f),1.36f,1.64f);
            }
            Rock(new(2,95),1.54f,3.2f);
            var moon=CemeteryMapAuthoring.Group(tall,"Lunar stone");
            moon.position=At(new(2,93.51f),anchor)+Vector3.up*2.11f;
            moon.localScale=Vector3.one*3.4f;moon.rotation=Quaternion.Euler(-53,0,0);
            Render(moon,Emblem(Mark.Moon),amber);
            Medallion(moon,slate);
            for(int i=0;i<groups.Length;i++)
            {
                Vector2 p=groups[i];
                if(Space(p,1.4f)) Rock(p,1.37f,1.75f);
            }
            Lamps(tall,anchor,amber,dark);
            Shadows(root,tall,rim);
            ComposeGround(root,anchor,rim,cover,rng);
        }

        private static void Medallion(Transform symbol,Material backing)
        {
            var plaque=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plaque.name="Basalt seal";
            Object.DestroyImmediate(plaque.GetComponent<Collider>());
            plaque.transform.SetParent(symbol,false);
            plaque.transform.localPosition=Vector3.down*.102f;
            plaque.transform.localScale=new(.604f,.088f,.604f);
            var renderer=plaque.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=backing;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Transform Block(Transform root,string label,Vector3 local,Vector3 size,Material mat,bool collider=false)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name=label;
            obj.transform.SetParent(root,false);
            obj.transform.localPosition=local;
            obj.transform.localScale=size;
            var renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(!collider) Object.DestroyImmediate(obj.GetComponent<BoxCollider>());
            return obj.transform;
        }

        private static Material Tint(string label,Color color)
        {
            var mat=MaterialAt(label,"Universal Render Pipeline/Lit",Art);
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",.13f);
            mat.enableInstancing=true;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
