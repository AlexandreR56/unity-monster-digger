using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;

    internal static partial class ForestAuthoring
    {
        // Bake one opaque mesh per independent landmark. Each face has a separate atlas projection.
        private sealed class Joinery
        {
            readonly List<Vector3> vertices=new();
            readonly List<int> indices=new();
            readonly List<Vector2> uv=new();

            public void Box(Vector3 center,Vector3 size,int tile=0,float angle=0)
            {
                var rotation=Quaternion.Euler(0,0,angle);
                Vector3 x=rotation*Vector3.right*size.x*.5f,y=rotation*Vector3.up*size.y*.5f,z=Vector3.forward*size.z*.5f;
                Face(center-z,x,y); Face(center+z,-x,y);
                Face(center-x,-z,y); Face(center+x,z,y);
                if(tile is 1 or 3) Face(center+y,angle>0?-z:z,angle>0?x:-x);
                else Face(center+y,x,z);
                Face(center-y,x,-z);
                void Face(Vector3 o,Vector3 u,Vector3 v)
                {
                    int i=vertices.Count;
                    vertices.Add(o-u-v);vertices.Add(o-u+v);vertices.Add(o+u+v);vertices.Add(o+u-v);
                    var a=new Vector2((tile%2)*.5f+.012f,tile<2?.512f:.012f);
                    float h=tile==0?Mathf.Clamp(.90f*v.magnitude/Mathf.Max(.1f,u.magnitude),.072f,.476f):.476f;
                    uv.Add(a);uv.Add(a+Vector2.up*h);uv.Add(a+new Vector2(.476f,h));uv.Add(a+Vector2.right*.476f);
                    Triangle(indices,i,i+1,i+2);Triangle(indices,i,i+2,i+3);
                }
            }

            // Cut the gable to the underside of the roof, with no stepped timber protruding through the slates.
            public void Gable(float width,float depth,float eaves,float peak,int tile)
            {
                foreach(int side in new[]{-1,1})
                {
                    int k=vertices.Count;
                    vertices.Add(new(-side*width,eaves,side*depth));
                    vertices.Add(new(side*width,eaves,side*depth));
                    vertices.Add(new(0,peak,side*depth));
                    float left=tile%2*.5f+.012f,y=tile<2?.512f:.012f;
                    uv.Add(new(left,y));uv.Add(new(left+.476f,y));uv.Add(new(left+.238f,y+.463f));
                    Triangle(indices,k,k+1,k+2);
                }
            }

            public void Finish(Transform node,string label,Material kit)
            {
                Render(node,SaveMesh(label,vertices,indices,uv,null,Art),kit);
                vertices.Clear();indices.Clear();uv.Clear();
            }
        }

        private static void Buildings(Transform tall,Vector3 anchor,Material glow,Material dark)
        {
            var kit=Tint("Highland joinery",Color.white);
            var paint=Texture("woodland-kit",false,Art);
            kit.SetTexture("_BaseMap",paint);
            kit.SetTexture("_EmissionMap",paint);
            kit.SetColor("_EmissionColor",new Color(.31f,.29f,.30f));
            kit.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            kit.EnableKeyword("_EMISSION");
            var boards=new Joinery();
            Transform Place(string name,Vector2 p,float yaw)
            {
                var node=CemeteryMapAuthoring.Group(tall,name);
                node.SetPositionAndRotation(At(p,anchor),Quaternion.Euler(0,yaw,0));
                return node;
            }
            var home=Place("Forester's lodge",new(-31,46),-12);
            boards.Box(new(0,.27f,0),new(4.7f,.56f,3.8f),2);
            boards.Box(new(0,1.29f,0),new(4.46f,1.74f,3.66f));
            boards.Gable(2.23f,1.81f,2.14f,3.51f,0);
            foreach(int side in new[]{-1,1})
            {
                boards.Box(new(1.22f*side,2.87f,0),new(3.04f,.24f,4.7f),1,-side*31);
                boards.Box(new(1.22f*side,2.81f,-2.36f),new(3.15f,.23f,.22f),0,-side*31);
                boards.Box(new(2.4f*side,2.04f,0),new(.25f,.28f,4.93f));
                boards.Box(new(2.08f*side,1.26f,-1.85f),new(.24f,2.06f,.24f));
                float x=1.36f*side;
                Block(home,"Hearth light",new(x,1.35f,-1.858f),new(.86f,.84f,.07f),glow);
                for(int i=-1;i<=1;i++)
                {
                    boards.Box(new(x+i*.43f,1.35f,-1.94f),new(i==0?.066f:.11f,.88f,.1f));
                    boards.Box(new(x,1.35f+i*.42f,-1.95f),new(1.08f,i==0?.07f:.13f,.13f));
                }
                boards.Box(new(side*.55f,1,-1.95f),new(.14f,1.95f,.19f));
            }
            boards.Box(new(0,3.64f,0),new(.30f,.24f,4.96f));
            boards.Box(new(1.24f,3.3f,.67f),new(.65f,1.76f,.71f),2);
            boards.Box(new(1.24f,4.19f,.67f),new(.83f,.2f,.86f),2);
            Block(home,"Flue",new(1.24f,4.294f,.67f),new(.51f,.02f,.55f),dark);
            boards.Box(new(0,1,-1.86f),new(1.68f,1,.12f),0,90);
            boards.Box(new(0,1.94f,-1.99f),new(1.32f,.22f,.28f));
            boards.Box(new(0,.18f,-2.22f),new(2.21f,.32f,.81f));
            boards.Box(new(0,.09f,-2.78f),new(2.4f,.18f,.34f),2);
            Block(home,"Latch",new(.32f,.97f,-1.99f),new(.12f,.12f,.13f),glow);
            Block(home,"Gable light",new(0,2.61f,-1.84f),new(.5f,.5f,.11f),glow).localRotation=Quaternion.Euler(0,0,45);
            boards.Finish(home,"Forester lodge",kit);
            OutlineProp(home);
            Solid(home,new(0,1,0),new(4.6f,2,3.8f));
            var camp=Place("Rangers' camp",new(28,33),-23);
            foreach(int side in new[]{-1,1})
            {
                boards.Box(new(.71f*side,.97f,0),new(2.56f,.09f,3.28f),3,-side*54);
                boards.Box(new(.72f*side,1.01f,-1.66f),new(2.98f,.12f,.12f),0,-side*54);
            }
            boards.Box(new(0,1.99f,0),new(.14f,.14f,3.85f));
            boards.Gable(1.4f,1.49f,.02f,1.93f,3);
            var flap=CemeteryMapAuthoring.Group(camp,"Open tent flap");
            Render(flap,SaveMesh("Canvas opening",new(){new(-.8f,0,-1.51f),new(0,1.52f,-1.51f),new(.74f,0,-1.51f)},
                new(){0,1,2},null,null,Art),dark);
            boards.Box(new(1.93f,.36f,-.5f),new(.82f,.72f,.81f));
            boards.Box(new(1.93f,.36f,-.94f),new(.99f,.13f,.09f),0,40);
            for(int i=0;i<9;i++){
                float a=i*2*Mathf.PI/9;
                boards.Box(new(-1.85f+.56f*Mathf.Cos(a),.11f,-2.14f+.56f*Mathf.Sin(a)),new(.36f,.23f,.36f),2,Mathf.Sin(a)*18);
            }
            boards.Box(new(-1.85f,.19f,-2.14f),new(.85f,.15f,.21f),0,8);
            boards.Box(new(-1.85f,.23f,-2.14f),new(.15f,.15f,.78f),0,-9);
            Block(camp,"Coals",new(-1.85f,.12f,-2.14f),new(.58f,.14f,.58f),glow);
            boards.Finish(camp,"Ranger shelter",kit);
            OutlineProp(camp);
            Solid(camp,new(0,.8f,0),new(2.65f,1.6f,3.1f));
            Solid(camp,new(1.93f,.36f,-.5f),new(.82f,.72f,.81f));

            var fence=Place("Split rails",new(-27,44),-18);
            for(int i=-1;i<=1;i++)boards.Box(new(i*1.35f,.48f,0),new(.22f,.98f,.23f),0,i*6);
            boards.Box(new(0,.32f,-.06f),new(3,.16f,.16f),0,-3);
            boards.Box(new(0,.69f,-.07f),new(3,.2f,.15f),0,2);
            boards.Finish(fence,"Split rails",kit);
            Solid(fence,new(0,.45f,0),new(2.95f,.9f,.24f));
            foreach(var (x,z,angle) in new[]{(30,36,21),(-16,28,-33),(12,32,-15),(-37,69,28),(39,40,65)})
                Object.Instantiate(fence,At(new(x,z),anchor),Quaternion.Euler(0,angle,0),tall);

            TrailSigns(tall,anchor,boards,kit,glow);
        }

        private static void OutlineProp(Transform node)
        {
            var outline=node.gameObject.AddComponent<Outline>();
            outline.OutlineWidth=1.5f;
            outline.OutlineMode=Outline.Mode.OutlineVisible;
            outline.OutlineColor=new Color32(39,26,48,255);
        }

        private static void Solid(Transform node,Vector3 center,Vector3 size)
        {
            var box=node.gameObject.AddComponent<BoxCollider>();
            box.center=center;box.size=size;
        }
    }
}
