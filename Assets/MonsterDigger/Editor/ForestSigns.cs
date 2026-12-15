using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;
    internal static partial class ForestAuthoring
    {
        private enum Mark { Lodge, Fire, Pack, Oak, Return, Moon }

        private static readonly (float x,float z,Mark mark,int trail,int step,int delta)[] Directions =
        {
            (-1.3f,4,Mark.Oak,0,0,1),
            (-.68f,24.95f,Mark.Lodge,1,0,1),
            (1.95f,21.6f,Mark.Return,0,4,-1),
            (7.7f,33.75f,Mark.Fire,2,0,1),
            (-29.5f,41.6f,Mark.Oak,1,5,-1),
            (-5.3f,44.6f,Mark.Lodge,5,3,-1),
            (1.65f,55,Mark.Pack,3,0,1),
            (33.6f,48.65f,Mark.Pack,2,7,1),
            (32.7f,63.4f,Mark.Moon,2,9,1),
            (-2.2f,69,Mark.Moon,0,11,1),
            (3.55f,79.7f,Mark.Moon,0,13,1),
            (-26.8f,63,Mark.Lodge,1,9,-1),
        };

        private static Mesh Emblem(Mark mark)
        {
            var v=new List<Vector3>();var faces=new List<int>();
            void Fan(Vector2 center,params Vector2[] edge)
            {
                int k=v.Count;
                v.Add(new(center.x,0,center.y));
                foreach(var p in edge)v.Add(new(p.x,0,p.y));
                for(int i=0;i<edge.Length;i++)
                {
                    int a=k+1+i,b=k+1+(i+1)%edge.Length;
                    if(Vector3.Cross(v[a]-v[k],v[b]-v[k]).y>0) Triangle(faces,k,a,b);
                    else Triangle(faces,k,b,a);
                }
            }
            void Oval(float x,float y,float w,float h)
            {
                var ring=new Vector2[12];
                for(int i=0;i<12;i++)ring[i]=new Vector2(x+w*Mathf.Cos(i*Mathf.PI/6),y+h*Mathf.Sin(i*Mathf.PI/6));
                Fan(new(x,y),ring);
            }
            void Bar(float x,float y,float w,float h)=>Fan(new(x,y),new(x-w,y-h),new(x-w,y+h),new(x+w,y+h),new(x+w,y-h));
            switch(mark)
            {
                case Mark.Pack:
                    Oval(0,-.09f,.154f,.109f);
                    for(int i=0;i<4;i++)Oval((i-1.5f)*.115f,i is 0 or 3?.045f:.15f,.046f,.064f);
                    break;
                case Mark.Lodge:
                    Fan(new(0,.1f),new(-.26f,.025f),new(0,.245f),new(.26f,.025f));
                    Bar(-.115f,-.09f,.061f,.09f);Bar(.115f,-.09f,.061f,.09f);Bar(0,-.008f,.16f,.034f);
                    break;
                case Mark.Return:
                    Bar(0,-.02f,.25f,.046f);
                    foreach(float x in new[]{-.16f,.16f}) Bar(x,0,.035f,.19f);
                    Bar(0,.10f,.18f,.023f);
                    break;
                case Mark.Oak:
                    Bar(0,-.13f,.043f,.10f); Oval(0,.105f,.125f,.13f);
                    Oval(-.11f,.04f,.106f,.107f);Oval(.11f,.04f,.106f,.107f);
                    break;
                case Mark.Fire:
                    Bar(0,-.195f,.19f,.032f);
                    Fan(new(0,-.02f),new(-.11f,-.12f),new(-.17f,-.02f),new(-.13f,.14f),new(-.08f,.055f),
                        new(.025f,.26f),new(.10f,.04f),new(.16f,.1f),new(.17f,-.015f),new(.105f,-.12f));
                    break;
                case Mark.Moon:
                    for(int i=0;i<16;i++)
                    {
                        Vector2 Arc(int n,float r)
                        {
                            float t=Mathf.PI*n/16;
                            return new(.105f-r*Mathf.Sin(t),.223f*Mathf.Cos(t));
                        }
                        var a=Arc(i,.29f);var b=Arc(i+1,.29f);var c=Arc(i+1,.135f);var d=Arc(i,.135f);
                        Fan((a+b+c+d)*.25f,a,b,c,d);
                    }
                    break;
            }
            return SaveMesh("Trail emblem "+mark,v,faces,null,null,Art);
        }

        private static void TrailSigns(Transform tall,Vector3 anchor,Joinery boards,Material kit,Material gold)
        {
            var source=new GameObject("Wayfinder").transform;
            boards.Box(new(0,.64f,0),new(.18f,1.28f,.18f),0,3);
            boards.Finish(source,"Hazel post",kit);
            var arrow=CemeteryMapAuthoring.Group(source,"Bearing");
            arrow.localPosition=Vector3.up*1.28f;
            // Arrow outline with two shoulders. No mirrored axes or overlapping coplanar caps.
            Vector2[] outline={new(-.74f,-.35f),new(.25f,-.35f),new(.25f,-.51f),new(.91f,0),
                new(.25f,.51f),new(.25f,.35f),new(-.74f,.35f)};
            var v=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            for(int i=0;i<outline.Length;i++)
            {
                var a=outline[i];var b=outline[(i+1)%outline.Length];int k=v.Count;
                void Vertex(Vector2 q,float y)
                {
                    v.Add(new(q.x,y,q.y));uv.Add(new(.23f+.269f*q.x,.757f+.23f*q.y));
                }
                Vertex(new(.24f,0),.075f);Vertex(a,.075f);Vertex(b,.075f);
                Vertex(a,-.075f);Vertex(b,-.075f);Vertex(new(.24f,0),-.075f);
                Triangle(faces,k,k+2,k+1);Triangle(faces,k+5,k+3,k+4);
                Triangle(faces,k+1,k+2,k+4);Triangle(faces,k+1,k+4,k+3);
            }
            Render(arrow,SaveMesh("Trail board",v,faces,uv,null,Art),kit);
            var emblems=new Dictionary<Mark,Mesh>();
            foreach(Mark m in System.Enum.GetValues(typeof(Mark)))emblems[m]=Emblem(m);
            Render(CemeteryMapAuthoring.Group(source,"Inlay"),emblems[Mark.Oak],gold);
            source.Find("Inlay").localPosition=new(-.21f,1.365f,0);
            source.Find("Inlay").localScale=Vector3.one*1.22f;
            var prefab=PrefabUtility.SaveAsPrefabAsset(source.gameObject,Art+"Wayfinder.prefab");
            Object.DestroyImmediate(source.gameObject);
            void Sign(float x,float z,Mark mark,int trail,int step,int delta)
            {
                var sign=((GameObject)PrefabUtility.InstantiatePrefab(prefab,tall)).transform;
                sign.name="Trail to "+mark;sign.position=At(new(x,z),anchor);
                Vector2 dir=(Tracks[trail][step+delta]-Tracks[trail][step]).normalized;
                sign.Find("Bearing").localRotation=Quaternion.Euler(0,-Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg,0);
                var symbol=sign.Find("Inlay");
                symbol.localPosition=new(-dir.x*.21f,1.365f,-dir.y*.21f);
                symbol.GetComponent<MeshFilter>().sharedMesh=emblems[mark];
                foreach(var target in new Object[]{sign,sign.Find("Bearing"),symbol,symbol.GetComponent<MeshFilter>()})
                    PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }
            foreach(var (x,z,mark,trail,step,delta) in Directions)
                Sign(x,z,mark,trail,step,delta);
        }
    }
}
