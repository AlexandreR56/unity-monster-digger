using System.Collections.Generic;
using UnityEngine;

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;

    internal static partial class ForestAuthoring
    {
        // Closed, tapered rings. The same opaque atlas serves bark, needles, oak crowns and mossy stone.
        private sealed class Woodland
        {
            readonly List<Vector3> v=new();
            readonly List<Vector2> uv=new();
            readonly List<int> faces=new();
            readonly Material paint;
            readonly Material grain;
            readonly Mesh cut;
            public readonly Mesh[] trees=new Mesh[5], rocks=new Mesh[3];
            public readonly Mesh stump, log;

            public Woodland()
            {
                paint=MaterialAt("Forest volumes","Monster Digger/Sylva Canopy",Art);
                paint.SetTexture("_BaseMap",Texture("woodland-volume",false,Art));
                paint.SetColor("_BaseColor",Color.white);
                paint.enableInstancing=true;
                UnityEditor.EditorUtility.SetDirty(paint);
                grain=MaterialAt("End grain","Universal Render Pipeline/Lit",Art);
                grain.SetTexture("_BaseMap",Texture("decorations",true,Art));
                grain.SetFloat("_Smoothness",.08f);
                UnityEditor.EditorUtility.SetDirty(grain);
                // Only the sawn wood in the source stump. A radial cap keeps the rings concentric.
                v.Add(Vector3.zero);uv.Add(new Vector2(917,1254-371)/1254f);
                for(int j=0;j<12;j++)
                {
                    float a=j*Mathf.PI/6;
                    v.Add(new(Mathf.Cos(a),0,Mathf.Sin(a)));
                    uv.Add(new Vector2(917+43*Mathf.Cos(a),1254-371+12*Mathf.Sin(a))/1254f);
                    Triangle(faces,0,1+(j+1)%12,1+j);
                }
                cut=Save("Sawn timber");
                for(int n=0;n<3;n++)
                {
                    float height=4.4f+n*.45f;
                    Trunk(new(0,height*.85f,0),.235f);
                    for(int i=0;i<4+n;i++)
                    {
                        float t=i/(3f+n),radius=(1.42f-n*.13f)*(1-.59f*t);
                        float y=1.05f+t*(height-2.37f);
                        var origin=new Vector3(.11f*Mathf.Sin(3*t+n),y,0);
                        Rings(origin,Quaternion.identity,new(radius,1.48f,radius),1,n*5+i,24,
                            new(.025f,-.04f),new(.56f,-.02f),new(1,.02f),new(.83f,.19f),new(.52f,.39f),new(.24f,.68f),new(.012f,1));
                    }
                    trees[n]=Save("Silver fir "+n);
                }
                for(int n=0;n<2;n++)
                {
                    Trunk(new(.36f,2.38f,0),.52f);
                    for(int i=0;i<6;i++)
                    {
                        float a=i*2.4f+n;
                        var offset=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        Vector3 fork=new(.25f,1.19f+.18f*i,0), elbow=fork+offset*.87f+Vector3.up*.39f;
                        Vector3 tip=elbow+offset*.43f+Vector3.up*.93f;
                        Limb(fork,elbow,.26f,.19f);Limb(elbow,tip,.20f,.1f);
                        Crown(tip,new(1.42f,.96f,1.32f),n*3+i);
                    }
                    Crown(new(.35f,3.98f,0),new(1.78f,1.34f,1.55f),n);
                    trees[3+n]=Save("Hollow oak "+n);
                }
                for(int n=0;n<3;n++)
                {
                    Rings(Vector3.zero,Quaternion.identity,new(1,1,.86f),3,n*3,12,new(.02f,-.14f),new(.88f,-.09f),
                          new(1,.29f),new(.83f,.69f),new(.51f,.94f),new(.03f,1.02f));
                    rocks[n]=Save("Lichen outcrop "+n);
                }
                Trunk(Vector3.up*.98f,.54f);
                Limb(new(.32f,.41f,0),new(.73f,.78f,.23f),.21f,.13f);
                stump=Save("Old stump");
                Limb(new(-1.36f,.3f,0),new(1.42f,.35f,0),.38f,.26f);
                Limb(new(.34f,.34f,0),new(.6f,.68f,.18f),.16f,.08f);
                log=Save("Fallen limb");
            }

            // The ring, ash bed and split kindling share the same opaque draw.
            public void Hearth(Transform hearth)
            {
                for(int i=0;i<10;i++)
                {
                    float a=i*Mathf.PI/5;
                    Rings(new(.55f*Mathf.Cos(a),0,.55f*Mathf.Sin(a)),Quaternion.identity,
                        new(.19f,.15f+.04f*Mathf.Sin(3*a),.18f),3,i,8,
                        new(.83f,-.08f),new(1,.48f),new(.69f,.95f),new(.16f,1));
                }
                Rings(Vector3.zero,Quaternion.identity,new(.5f,.06f,.5f),3,2,14,
                    new(1,0),new(.9f,.71f),new(.1f,.86f));
                for(int i=-1;i<=1;i++)
                    Limb(new(-.39f,.11f,.19f*i),new(.38f,.135f,.16f*i+.05f),.084f,.067f);
                Limb(new(-.15f,.23f,-.38f),new(.11f,.25f,.37f),.08f,.095f);
                Put(hearth,Save("Watch fire"));
            }

            Mesh seal;
            public void Seal(Transform symbol)
            {
                if(seal==null)
                {
                    // Bevel a chipped rim around a planar face so the inset never clips.
                    const int sides=18;
                    foreach(var row in new Vector2[]{new(.27f,-.18f),new(.34f,-.085f),new(.32f,-.036f),new(.284f,-.012f)})
                    {
                        int start=v.Count;
                        for(int j=0;j<sides;j++)
                        {
                            float a=j*Mathf.PI*2/sides;
                            float radius=row.x*(1+.045f*Mathf.Sin(5*a)+.026f*Mathf.Cos(7*a));
                            var pos=new Vector3(radius*Mathf.Cos(a),row.y,radius*Mathf.Sin(a));
                            v.Add(pos);
                            uv.Add(new(.75f+.62f*pos.x,.25f+.62f*pos.z));
                            if(start==0)continue;
                            int k=start+j,n=start+(j+1)%sides;
                            Triangle(faces,k-sides,k,n);
                            Triangle(faces,k-sides,n,n-sides);
                        }
                    }
                    int center=v.Count;
                    v.Add(new(0,-.012f,0));uv.Add(new(.75f,.25f));
                    for(int i=0;i<sides;i++)
                        Triangle(faces,center,center-sides+(i+1)%sides,center-sides+i);
                    seal=Save("Carved moonstone");
                }
                Put(CemeteryMapAuthoring.Group(symbol,"Stone inlay"),seal);
            }

            public void Cut(Transform parent,Vector3 center,Vector3 normal,float radius)
            {
                var node=CemeteryMapAuthoring.Group(parent,"Growth rings");
                node.localPosition=center;node.localScale=Vector3.one*radius;
                node.localRotation=Quaternion.FromToRotation(Vector3.up,normal);
                Render(node,cut,grain);
            }
            public void Put(Transform node,Mesh mesh) => Render(node,mesh,paint);
            Mesh Save(string label)
            {
                var result=SaveMesh(label,v,faces,uv,null,Art);
                v.Clear();faces.Clear();uv.Clear();
                return result;
            }
            void Crown(Vector3 p,Vector3 scale,int seed) =>
                Rings(p,Quaternion.identity,scale,2,seed,14,new(.03f,-.85f),new(.7f,-.57f),
                    new(1,-.12f),new(.91f,.38f),new(.63f,.78f),new(.04f,1));
            void Trunk(Vector3 top,float radius)
            {
                Limb(Vector3.down*.11f,top,radius,radius*.65f);
                for(int j=0;j<5;j++)
                {
                    float a=1.257f*j+.21f*Mathf.Cos(j*2.1f);
                    Limb(Vector3.up*radius*1.6f,new Vector3(Mathf.Sin(a),.04f,Mathf.Cos(a))*radius*(1.71f+.33f*Mathf.Sin(j*1.41f)),radius*.67f,.026f);
                }
            }
            void Limb(Vector3 from,Vector3 to,float start,float end) =>
                Rings(from,Quaternion.FromToRotation(Vector3.up,to-from),new(start,(to-from).magnitude,start),0,0,9,
                    new(1.2f,0),new(.96f,.32f),new(end/start,1));
            void Rings(Vector3 p,Quaternion rotation,Vector3 size,int tile,int seed,int sides,params Vector2[] rows)
            {
                int first=v.Count;
                for(int i=0;i<rows.Length;i++)
                for(int j=0;j<=sides;j++)
                {
                    float u=j/(float)sides, a=u*Mathf.PI*2+seed*1.45f;
                    float r=rows[i].x*(1+.09f*Mathf.Sin(3*a+seed)+.06f*Mathf.Cos(5*a+i));
                    float y=rows[i].y;
                    if(tile==1)
                    {
                        float tooth=Mathf.Cos(a*6-seed)*.5f+.5f;
                        r*=.84f+.23f*tooth;
                        y-=rows[i].x*(tooth*.19f+.07f*Mathf.Sin(3*a));
                    }
                    else if(tile!=0)y+=.095f*rows[i].x*Mathf.Sin(4*a+seed);
                    v.Add(p+rotation*Vector3.Scale(size,new(r*Mathf.Cos(a),y,r*Mathf.Sin(a))));
                    float tx=tile==0?u:1-Mathf.Abs(2*u-1);
                    uv.Add(new Vector2(.012f+(tile%2)*.5f+.476f*tx,.012f+(tile<2?.5f:0)+.476f*i/(rows.Length-1)));
                    if(i==0||j==0)continue;
                    int k=v.Count-1;
                    Triangle(faces,k-sides-2,k-1,k);
                    Triangle(faces,k-sides-2,k,k-sides-1);
                }
                for(int j=1;j<sides-1;j++){
                    int last=first+(rows.Length-1)*(sides+1);
                    Triangle(faces,first,first+j,first+j+1);
                    Triangle(faces,last,last+j+1,last+j);
                }
            }
        }
    }
}
