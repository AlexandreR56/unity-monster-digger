using System;
using System.Collections.Generic;
using System.Linq;
using Brototo.Gameplay;
using MonsterDigger.Exploration;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;
    using static CemeteryMapAuthoring;

    internal static partial class IgnisAuthoring
    {
        private static Material Stone(string label, Texture2D texture)
        {
            var material=MaterialAt(label,"Universal Render Pipeline/Simple Lit",Art);
            material.SetTexture("_BaseMap",texture);
            material.SetFloat("_Smoothness",.05f);
            material.enableInstancing=true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Terrain(InfernalLands area, Vector3 anchor)
        {
            var root=area.transform;
            var ground=MaterialAt("Highlands","Monster Digger/Ignis",Art);
            var basalt=ConfigureTexture(Art+"02_compact_basalt.png",TextureWrapMode.Mirror);
            ground.SetTexture("_Ash",ConfigureTexture(Art+"01_volcanic_ash.png",TextureWrapMode.Mirror));
            ground.SetTexture("_Rock",basalt);
            ground.SetTexture("_Temple",ConfigureTexture(Art+"03_infernal_paving.png",wrap:TextureWrapMode.Repeat));
            var cliff=Stone("Cliff",basalt);
            var lava=MaterialAt("Magma","Monster Digger/Ignis",Art);
            lava.SetTexture("_Ash",ConfigureTexture(Art+"04_lava.png",TextureWrapMode.Mirror));
            lava.EnableKeyword("_LAVA");
            lava.SetFloat("_Flow",1);
            LavaPools(area);
            var sea=Group(root,"Lava lake");
            Render(sea,SaveMesh("Lake",new(){new(-90,-2,anchor.z),new(-90,-2,anchor.z+199),
                new(90,-2,anchor.z+199),new(90,-2,anchor.z)},new(){0,1,2,0,2,3},null,null,Art),lava);
            var origin=new Vector2(anchor.x,anchor.z);
            var vertices=new List<Vector3>();
            var faces=new List<int>();
            var seed=new System.Random(636);
            area.details=new Transform[8];
            var decor=new Material[2];
            for(int i=0;i<2;i++)
            {
                var atlas=Texture(i==0?"01_ground_decals":"02_decor_transitions",true,Art);
                decor[i]=MaterialAt("Details"+i,"Universal Render Pipeline/Unlit",Art);
                decor[i].SetTexture("_BaseMap",atlas);
                decor[i].SetFloat("_AlphaClip",1);
                decor[i].SetFloat("_Cutoff",.42f);
                decor[i].EnableKeyword("_ALPHATEST_ON");
                decor[i].renderQueue=2450;
            }

            for(int n=0;n<8;n++)
            {
                var island=Group(root,Names[n]);
                var center=origin+Centers[n];
                var ports=Routes.Where(r=>r.from==n||r.to==n)
                    .Select(r=>(Centers[r.from==n?r.to:r.from]-Centers[n]).normalized).ToList();
                if(n==0) ports.Add(Vector2.down);
                if(n==7) ports.Add(Vector2.up);
                var edge=new List<Vector2>();
                var openings=new HashSet<int>();
                for(int s=0;s<4;s++)
                {
                    Vector2 dir=new[]{Vector2.down,Vector2.right,Vector2.up,Vector2.left}[s];
                    Vector2 right=new(-dir.y,dir.x);
                    bool port=ports.Contains(dir);
                    if(port) openings.Add(edge.Count);
                    float radius=port?18.08f:17.2f+(float)seed.NextDouble()*2.2f;
                    edge.Add(center+dir*radius-right*2.15f);
                    edge.Add(center+dir*radius+right*2.15f);
                    foreach(var (a,b) in new[]{(16,6),(15,10),(12,13),(8,15),(5,16)})
                    {
                        // Vary the cliff line between abutments without moving a bridge.
                        float angle=s*Mathf.PI*.5f+Mathf.Atan2(b,a);
                        float shelf=1.065f+.08f*Mathf.Sin(2.4f*n+angle*3)+.052f*Mathf.Cos(angle*5-n);
                        var point=center+dir*((a+(float)seed.NextDouble()*2-1)*shelf)
                            +right*((b+(float)seed.NextDouble()*1.7f-.8f)*shelf);
                        point.y=Mathf.Max(origin.y+.2f,point.y);
                        edge.Add(point);
                    }
                }
                var rim=edge.ToArray();
                var start=vertices.Count;
                vertices.Add(XZ(center));
                vertices.AddRange(edge.Select(XZ));
                for(int k=0;k<rim.Length;k++) Triangle(faces,start,start+1+(k+1)%rim.Length,start+1+k);
                Render(Group(island,"Volcanic soil"),MakeGround(rim,center,Blend,"Soil "+n,Art),ground);
                BuildShore(island,rim,center,"Rim "+n,-1,cliff,Art,openings);
                var detail=area.details[n]=Group(island,"Small details");
                detail.localPosition=XZ(center);
                for(int atlas=0;atlas<2;atlas++)
                {
                    var v=new List<Vector3>();
                    var t=new List<int>();
                    var uv=new List<Vector2>();
                    for(int i=0;i<42;i++)
                    {
                        float angle=(float)seed.NextDouble()*Mathf.PI*2;
                        Vector2 p=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*Mathf.Sqrt((float)seed.NextDouble())*14.8f;
                        if(Blend(center+p).g>.2f || Digs.Any(d=>d.island==n && (p-new Vector2(d.x,d.z)).sqrMagnitude<2)) continue;
                        int tile=atlas==0?new[]{0,1,2,3,8,9,12,13,14}[seed.Next(9)]:
                            (n==1 || n==6) && i%3==0?3:new[]{0,1,4,5,6,7,12,13}[seed.Next(8)];
                        float width=tile==3 && atlas==1?1.12f:.32f+(float)seed.NextDouble()*.48f;
                        int first=v.Count;
                        foreach(var corner in new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right})
                        {
                            v.Add(XZ(p+(corner*2-Vector2.one)*width)+Vector3.up*(.012f+atlas*.005f));
                            uv.Add((new Vector2(tile%4,3-tile/4)+corner*.95f+Vector2.one*.025f)/4);
                        }
                        Triangle(t,first,first+1,first+2);
                        Triangle(t,first,first+2,first+3);
                    }
                    Render(Group(detail,"Scattered stones"),SaveMesh($"Debris {n}-{atlas}",v,t,uv,null,Art),decor[atlas]);
                }
                if(n is 3 or 5 or 7)
                {
                    foreach(int side in new[]{-1,1})
                    {
                        Prop("Zone02/SkullBrazier",side*3.6f,n==7?-10:-7,1.65f);
                        Prop("Zone02/SkeletalWarriorStatue",side*9.5f,7,3.8f);
                    }
                    if(n!=7) Prop("Props/stone-gate-arch/stone-gate-arch",0,10,4f);
                }
                void Prop(string path,float x,float z,float height)
                {
                    var prop=Object.Instantiate(Asset<GameObject>("Assets/MonsterDigger/Art/Cemetery/"+path+".prefab"),island);
                    prop.transform.localPosition=XZ(center)+new Vector3(x,0,z);
                    var renderers=prop.GetComponentsInChildren<MeshRenderer>();
                    var box=renderers[0].bounds;
                    foreach(var r in renderers) box.Encapsulate(r.bounds);
                    float scale=height/box.size.y;
                    prop.transform.localScale*=scale;
                    prop.transform.position+=Vector3.up*((prop.transform.position.y-box.min.y)*scale-.04f);
                    if(prop.GetComponentInChildren<Collider>()==null && !path.Contains("arch"))
                    {
                        var obstacle=prop.AddComponent<CapsuleCollider>();
                        obstacle.radius=.45f/prop.transform.lossyScale.x;
                        obstacle.height=height/prop.transform.lossyScale.y;
                        obstacle.center=Vector3.up*obstacle.height*.5f;
                    }
                }
                for(int i=2;i<rim.Length;i+=2)
                {
                    Vector2 pos=Vector2.Lerp(rim[i],center,.075f);
                    if(ports.Any(dir=>Vector2.Dot(dir,(pos-center).normalized)>.946f)) continue;
                    bool ruin=(n==3||n==5||n==7)&&i%4==0;
                    var obj=Object.Instantiate(Asset<GameObject>(ruin?
                        "Assets/MonsterDigger/Art/Egypt/Lotus column.prefab":
                        "Assets/MonsterDigger/Art/Cemetery/Props/rock-large/rock-large.prefab"),island);
                    obj.transform.localPosition=XZ(pos);
                    obj.transform.localRotation=Quaternion.Euler(0,seed.Next(360),0);
                    var meshes=obj.GetComponentsInChildren<MeshRenderer>();
                    var bounds=meshes[0].bounds;
                    foreach(var r in meshes) {bounds.Encapsulate(r.bounds); if(!ruin) r.sharedMaterial=cliff;}
                    float factor=(ruin?3.4f:.78f+(float)seed.NextDouble()*(n==6?3f:1.7f))/bounds.size.y;
                    obj.transform.localScale*=factor;
                    obj.transform.position+=Vector3.up*((obj.transform.position.y-bounds.min.y)*factor-.1f);
                    if(obj.GetComponentInChildren<Collider>()==null)
                        obj.AddComponent<CapsuleCollider>().radius=.62f/factor;
                }
                Color Blend(Vector2 sample)
                {
                    Vector2 p=sample-center;
                    float path=100;
                    foreach(Vector2 dir in ports)
                    {
                        float along=Vector2.Dot(p,dir);
                        if(along>=0) path=Mathf.Min(path,Mathf.Abs(p.x*dir.y-p.y*dir.x+
                            (1.4f+.62f*Mathf.Sin(n+dir.y))*Mathf.Sin(along*Mathf.PI/9)));
                    }
                    foreach (var digSite in Digs)
                    {
                        if (digSite.island!=n) continue;
                        var goal=new Vector2(digSite.x,digSite.z);
                        float t=Mathf.Clamp01(Vector2.Dot(p,goal)/goal.sqrMagnitude);
                        var bend=new Vector2(-goal.y,goal.x).normalized*Mathf.Sin(t*Mathf.PI)*1.5f;
                        path=Mathf.Min(path,Vector2.Distance(p,goal*t+bend)+.88f);
                    }
                    float paving=n==7?10:n==5?6:n==3?4:0;
                    float dig=Digs.Where(d=>d.island==n).Select(d=>Vector2.Distance(p,new(d.x,d.z))).DefaultIfEmpty(9).Min();
                    float mix=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.4f,3.3f,dig));
                    float stone=n==2?.38f:n==4?.23f:0;
                    float ochre=n==1?.92f:n==6?.6f:0;
                    return new Color(Mathf.Lerp(stone,1,Mathf.InverseLerp(2.6f,.68f,path))*mix,
                        paving>0?Mathf.InverseLerp(paving+1,paving-.6f,p.magnitude)*mix:0,Mathf.InverseLerp(15,19,p.magnitude),ochre);
                }
            }
            area.gameObject.AddComponent<MeshCollider>().sharedMesh=SaveMesh("Eight plateaus",vertices,faces,null,null,Art);
        }

        internal static void LavaPools(InfernalLands area)
        {
            var points = new List<Vector3> { Vector3.zero };
            var faces = new List<int>();
            const int segments = 64;
            for (int i = 0; i < segments; i++)
            {
                float angle = 2 * Mathf.PI * i / segments;
                points.Add(new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * InfernalLands.PoolRadius(angle));
                Triangle(faces, 0, 1 + (i + 1) % segments, 1 + i);
            }
            var mesh = SaveMesh("Lava pool", points, faces, null, null, Art);
            var material = Asset<Material>(Art + "Magma.mat");
            area.flame = Asset<GameObject>("Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Fire/CFXR Flame Plain.prefab")
                .GetComponent<ParticleSystem>();
            var pools = new List<Transform>();
            foreach (var (island, x, z, angle) in new[] { (0, 3, 7, 25), (1, -3, 7, 72),
                (2, -2, 6, 8), (3, 5, 2, 130), (4, 3, -2, 55), (5, -2, -5, 110), (6, -2, 1, 15) })
            {
                var pool = Group(area.details[island].parent, "Lava pool");
                pool.position = area.details[island].position + new Vector3(x, .033f, z);
                pool.localRotation = Quaternion.Euler(0, angle, 0);
                pool.localScale = new Vector3(1.95f, 1, 1.22f);
                Render(pool, mesh, material);
                pools.Add(pool);
            }
            area.lavaPools = pools.ToArray();
        }

        internal static void BridgePresentation(InfernalBridge bridge)
        {
            for (int i = 0; i < 7; i++)
                bridge.transform.Find("Arch " + i).localPosition = Vector3.up * InfernalBridge.PavingLift;
            bridge.pad.localPosition = new Vector3(0, .04f, -4.95f);
            bridge.pad.localScale = Vector3.one * .72f;
            bridge.remaining.text = InfernalBridge.Price.ToString();
        }

        private static void Bridges(InfernalLands area, Vector3 anchor, CoinRewardFeedback feedback)
        {
            using var reward=new SerializedObject(feedback);
            var coin=area.coin=(GameObject)reward.FindProperty("coinPrefab").objectReferenceValue;
            var original=(AudioSource)reward.FindProperty("collectSound").objectReferenceValue;
            var sound=area.deposit=area.gameObject.AddComponent<AudioSource>();
            sound.clip=original.clip;
            sound.outputAudioMixerGroup=original.outputAudioMixerGroup;
            sound.volume=original.volume*.72f;
            sound.playOnAwake=false;
            var root=new GameObject("Stone bridge").AddComponent<InfernalBridge>();
            var material=Stone("Rose stone",ConfigureTexture(Art+"Bridge.png"));
            var model=Asset<GameObject>(Art+"Arch.fbx");
            var meshes=model.GetComponentsInChildren<MeshFilter>().OrderBy(f=>f.sharedMesh.bounds.center.z).ToArray();
            if(meshes.Length!=7) throw new InvalidOperationException("Re-export the seven arch segments.");
            var bounds=meshes[0].sharedMesh.bounds;
            foreach(var m in meshes) bounds.Encapsulate(m.sharedMesh.bounds);
            Debug.Log($"[Ignis] Arch bounds {bounds}");
            if(bounds.size.z<8 || bounds.size.z>9) throw new InvalidOperationException("Unexpected arch scale");
            root.blocks=new Transform[5];
            for(int i=0;i<7;i++)
            {
                var block=Group(root.transform,"Arch "+i);
                Render(block,meshes[i].sharedMesh,material);
                if(i==0||i==6) continue;
                root.blocks[i-1]=block;
                block.gameObject.SetActive(false);
            }
            var deck=SaveMesh("Flat crossing",new(){new(-2,0,-4.35f),new(-2,0,4.35f),new(2,0,4.35f),new(2,0,-4.35f)},
                new(){0,1,2,0,2,3},null,null,Art);
            root.deck=root.gameObject.AddComponent<MeshCollider>();
            root.deck.sharedMesh=deck;
            root.deck.enabled=false;
            foreach(int side in new[]{-1,1})
            {
                var rail=Group(root.transform,"Parapet");
                rail.localPosition=new Vector3(side*2.1f,.55f,0);
                rail.gameObject.AddComponent<BoxCollider>().size=new Vector3(.3f,1.2f,8.5f);
            }
            root.barrier=root.gameObject.AddComponent<BoxCollider>();
            root.barrier.center=Vector3.up*.5f;
            root.barrier.size=new Vector3(4.3f,1.4f,7.85f);
            root.gap=root.gameObject.AddComponent<NavMeshObstacle>();
            root.gap.shape=NavMeshObstacleShape.Box;
            root.gap.size=new Vector3(5,3,8);
            root.gap.carving=true;
            var pad=root.pad=Group(root.transform,"Pay here");
            var slab=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(slab.GetComponent<Collider>());
            slab.transform.SetParent(pad,false);
            slab.transform.localScale=new Vector3(2.25f,.09f,2.25f);
            slab.GetComponent<MeshRenderer>().sharedMaterial=Stone("Paving",Asset<Texture2D>(Art+"03_infernal_paving.png"));
            root.pile=Group(pad,"Deposits");
            root.pile.localPosition=new Vector3(.86f,.08f,.56f);
            for(int i=0;i<InfernalBridge.StackSize;i++)
            {
                var piece=Object.Instantiate(coin,root.pile);
                piece.transform.localPosition=Vector3.up*(.05f*i);
                piece.transform.localRotation=Quaternion.Euler(90,0,0);
                piece.SetActive(false);
            }
            var label=Group(pad,"Price");
            label.localPosition=new Vector3(0,1.52f,.99f);
            var icon=Group(label,"Gold").gameObject.AddComponent<SpriteRenderer>();
            icon.sprite=Asset<Sprite>(AssetDatabase.GUIDToAssetPath("aa04871d55ad4478a99ba540017e88c0"));
            icon.transform.localPosition=Vector3.left*.41f;
            icon.transform.localScale=Vector3.one*(.76f/icon.sprite.bounds.size.x);
            var text=new GameObject("Balance",typeof(RectTransform)).AddComponent<TextMeshPro>();
            text.transform.SetParent(label,false);
            text.transform.localPosition=Vector3.right*.39f;
            text.font=Asset<TMP_FontAsset>("Assets/Layer Lab/GUI-TheStone/ResourceData/Fonts/Changa-Bold_Underlay SDF.asset");
            text.fontSize=7.5f;
            text.alignment=TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta=new Vector2(1.7f,1.2f);
            root.remaining=text;
            BridgePresentation(root);
            var fx=root.dust=Group(root.transform,"Masonry dust").gameObject.AddComponent<ParticleSystem>();
            fx.GetComponent<ParticleSystemRenderer>().sharedMaterial=Asset<Material>("Assets/MonsterDigger/Art/Gravedigger/Feedback/Dirt and Sparks.mat");
            var main=fx.main;
            main.playOnAwake=false;
            main.loop=false;
            main.startSpeed=1.6f;
            main.startLifetime=.36f;
            main.startSize=.19f;
            main.startColor=new Color(.94f,.7f,.5f,.64f);
            var emission=fx.emission;
            emission.rateOverTime=0;
            emission.SetBursts(new[]{new ParticleSystem.Burst(0,24)});
            var shape=fx.shape;
            shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(3,.2f,4);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,Art+"StoneBridge.prefab");
            Object.DestroyImmediate(root.gameObject);
            area.bridges=new InfernalBridge[Routes.Length];
            for(int i=0;i<Routes.Length;i++)
            {
                var (a,b)=Routes[i];
                var bridge=area.bridges[i]=((GameObject)PrefabUtility.InstantiatePrefab(prefab,area.transform)).GetComponent<InfernalBridge>();
                bridge.paymentId=$"ignis/bridge-{i+1:00}";
                bridge.transform.SetPositionAndRotation(anchor+XZ((Centers[a]+Centers[b])*.5f),Quaternion.LookRotation(XZ(Centers[b]-Centers[a])));
                var caption=bridge.pad.Find("Price");
                caption.rotation=Quaternion.Euler(48,0,0);
                foreach(var obj in new Object[]{bridge,bridge.transform,caption})
                    PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            }
        }
    }
}
