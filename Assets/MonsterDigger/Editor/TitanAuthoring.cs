using System;
using System.Collections.Generic;
using System.Linq;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static MonsterDigger.Editor.SwampAuthoring;
using Kind = MonsterDigger.WorldMap.WorldMapCatalog.LandmarkKind;
using Goal = MonsterDigger.WorldMap.WorldMapCatalog.ObjectiveKind;

namespace MonsterDigger.Editor
{
    internal static class TitanAuthoring
    {
        private const string Base = "Assets/MonsterDigger/";

        [MenuItem("Tools/Monster Digger/Install Titanor")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save open scenes first.");
            var main = EditorSceneManager.OpenScene(Base+"Scenes/Main.unity");
            var ignis = EditorSceneManager.OpenScene(InfernalLands.ScenePath,OpenSceneMode.Additive);
            var exit = Object.FindFirstObjectByType<InfernalLands>().exit;
            using var connector = new SerializedObject(exit);
            var origin = ((Transform)connector.FindProperty("arrivalAnchor").objectReferenceValue).position;
            connector.FindProperty("destinationScene").stringValue = TitanRuins.ScenePath;
            connector.ApplyModifiedPropertiesWithoutUndo();
            var chest = ignis.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GuardedCemeteryChest>(true)).First();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var area = new GameObject("Titanor").AddComponent<TitanRuins>();
            area.transform.position = origin;
            Landscape(area.transform);
            var original = ignis.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<EntrancePlaque>(true)).First();
            var sign = Object.Instantiate(original,area.transform);
            sign.caption = Object.Instantiate(original.caption,area.transform);
            sign.portrait = Object.Instantiate(original.portrait,area.transform);
            Vector3 offset = origin + new Vector3(0,3.48f,.35f) - original.transform.position;
            sign.transform.position = original.transform.position + offset;
            sign.caption.transform.position = original.caption.transform.position + offset;
            sign.portrait.transform.position = original.portrait.transform.position + offset;
            sign.caption.text = "ZONE 7";
            sign.caption.name = "Zone 07 sign";
            sign.portrait.name = "Zone 07 emblem";
            sign.portrait.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
                Base+"Art/UI/WorldMap/boss_portraits/06_stone_titan.png");
            Vector3 At(float x,float z) => origin + new Vector3(x,0,z);
            var stone = Zone02GameplayAuthoring.Parts("Golem");
            var demon = Zone02GameplayAuthoring.Parts("Demon");
            var koro = stone.ToArray();
            koro[(int)AnatomicalSlot.LeftArm] = demon[(int)AnatomicalSlot.LeftArm];
            koro[(int)AnatomicalSlot.RightArm] = demon[(int)AnatomicalSlot.RightArm];
            var digs = new[]{At(2,7),At(-10,12),At(11,16),At(6,24),At(-8,27),At(-14,38),
                At(4,42),At(12,48),At(-9,55),At(6,63),At(-12,70),At(13,77)};
            using var sector = new SerializedObject(Object.FindFirstObjectByType<ArmySector>());
            var sites = sector.FindProperty("titanDigs");
            sites.arraySize = digs.Length;
            for (int i=0;i<digs.Length;i++)
            {
                var site = sites.GetArrayElementAtIndex(i);
                site.FindPropertyRelative("position").vector3Value = digs[i];
                site.FindPropertyRelative("part").objectReferenceValue = (i<6 ? stone : demon)[i%6];
            }
            sector.ApplyModifiedPropertiesWithoutUndo();
            ArmySector.Encounter Foe(string id,int x,int z,int slot,bool heavy=false,bool boss=false) => new()
            {
                id="titan-"+id, parts=boss?koro:heavy?stone:demon, position=At(x,z),
                health=boss?1500:heavy?590:430, damage=boss?19:heavy?16:13, speed=heavy?2:2.6f,
                awareness=boss?8:5, leash=boss?10:7, attackInterval=boss?1.7f:heavy?1.8f:1.32f,
                scale=boss?1.94f:heavy?1.2f:1.05f, reward=(AnatomicalSlot)slot, boss=boss,
                arrival=heavy?ArmySector.Arrival.Standing:ArmySector.Arrival.Patrol,
                patrolOffset=new Vector2(1.6f,1.3f), victoryGold=boss?120:heavy?32:24,
                attackWindup=boss?.8f:heavy?.33f:0, arena=boss?new Rect(origin.x-10,origin.z+70,20,20):default
            };
            area.encounters = new[]{Foe("scout",2,12,1),Foe("pass",-11,16,2,true),Foe("fang",10,24,3),
                Foe("east",13,32,4,true),Foe("mine",-9,36,5),Foe("ridge",2,46,3,true),
                Foe("west",-11,51,2,true),Foe("watch",10,58,4),Foe("keeper",-3,64,5,true),
                Foe("koro",0,81,0,true,true)};
            var map = AssetDatabase.LoadAssetAtPath<WorldMapCatalog>(Base+"Art/UI/WorldMap/WorldMapCatalog.asset");
            var land = map.territories.Single(t=>t.id=="titan-ruins");
            land.access = WorldMapCatalog.Access.DevilGate;
            land.unlockHint = "Defeat Azrak in Ignis";
            land.worldBounds = new Rect(origin.x-22,origin.z,44,96);
            land.destinationId = "titan-landing";
            land.anatomyFamilies = new[]{"Golem","Demon"};
            var marks = new List<WorldMapCatalog.Landmark>{
                Landmark(land.destinationId,"Titan Pass",Kind.Waystone,At(0,3)+Vector3.up*.02f),
                Landmark("titan-koro","Koro",Kind.Boss,At(0,81))};
            marks[1].discoveryEncounter = TitanRuins.Victory;
            marks[1].icon = sign.portrait.sprite;
            var goals = new List<WorldMapCatalog.Objective>{
                new(){kind=Goal.Encounter,id=TitanRuins.Victory},
                new(){kind=Goal.AnatomicalSlots,id="sector7/dig-",count=6}};
            foreach (var (guard,x,z) in new[]{("pass",-14,15),("east",16,33),("west",-15,52)})
            {
                var cache = Object.Instantiate(chest,area.transform);
                cache.name = "Relic of the "+guard;
                cache.transform.position = At(x,z)+Vector3.up*chest.transform.position.y;
                using var cfg = new SerializedObject(cache);
                string id = "zone07/cache-"+guard;
                cfg.FindProperty("rewardId").stringValue = id;
                cfg.FindProperty("coins").intValue = 65;
                cfg.FindProperty("unguarded").boolValue = false;
                cfg.FindProperty("anatomyReward").objectReferenceValue = null;
                var guards = cfg.FindProperty("guardDrops");
                guards.arraySize = 1;
                guards.GetArrayElementAtIndex(0).stringValue = "encounter/titan-"+guard;
                cfg.ApplyModifiedPropertiesWithoutUndo();
                marks.Add(Landmark(id,cache.name,Kind.Chest,cache.transform.position));
                goals.Add(new(){kind=Goal.CoinReward,id=id});
            }
            land.landmarks = marks.ToArray();
            land.objectives = goals.ToArray();
            land.reward = stone[0];
            EditorUtility.SetDirty(map);
            Physics.SyncTransforms();
            for (int i=-1;i<=1;i++)
                if (!area.GetComponent<MeshCollider>().Raycast(new Ray(At(i*1.35f,0)+Vector3.up,Vector3.down),out _,2))
                    throw new InvalidOperationException("Missing landing");
            if (!EditorSceneManager.SaveScene(scene,TitanRuins.ScenePath) ||
                !EditorSceneManager.SaveScene(ignis) || !EditorSceneManager.SaveScene(main))
                throw new InvalidOperationException("Could not save Titanor");
            EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(s=>s.path!=TitanRuins.ScenePath)
                .Append(new EditorBuildSettingsScene(TitanRuins.ScenePath,true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Titanor] Landing "+origin);
        }

        private static void Landscape(Transform root)
        {
            var props = new CemeteryPropLibrary();
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            var uv = new List<Vector2>();
            void Ridge(Vector2 a,Vector2 b,float height)
            {
                Vector2 delta=b-a;
                float yaw=Mathf.Atan2(-delta.y,delta.x)*Mathf.Rad2Deg;
                var wall = new GameObject("Ridge").transform;
                wall.SetParent(root,false);
                wall.SetLocalPositionAndRotation(new Vector3((a.x+b.x)/2,.5f,(a.y+b.y)/2),Quaternion.Euler(0,yaw,0));
                wall.gameObject.AddComponent<BoxCollider>().size=new Vector3(delta.magnitude+.3f,1.4f,1.6f);
                int count=Mathf.CeilToInt(delta.magnitude/3.5f);
                for(int i=0;i<count;i++)
                    props.Fit(i%2==0?"rock-large":"rock-medium",root,Vector2.Lerp(a,b,(i+.5f)/count),yaw,
                        new Vector3(delta.magnitude/count+.4f,height*(.8f+.2f*Mathf.Cos(i*4+a.y)),2.3f));
            }
            var banks = new (float z,float width)[]{(-.01f,3.8f),(8,19),(24,21),(40,20),(54,21),(68,17),(80,20),(94,16)};
            for (int i=0;i<banks.Length;i++)
            {
                var (z,w)=banks[i];
                foreach(int side in new[]{-1,1})
                {
                    vertices.Add(new Vector3(side*w,0,z));
                    uv.Add(new Vector2(side*w,z)/6);
                    if (i>0) Ridge(new(side*banks[i-1].width,banks[i-1].z),new(side*w,z),3.7f);
                }
                int n=i*2;
                if (i>0) faces.AddRange(new[]{n-2,n,n-1,n-1,n,n+1});
            }
            var floor = SaveMesh("Titanor plateau",vertices,faces,uv,null,Base+"Art/");
            root.gameObject.AddComponent<MeshCollider>().sharedMesh = floor;
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = floor;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Ignis/Cliff.mat");
            Causeway(root);
            Ridge(new(-16,94),new(16,94),4.4f);
            Ridge(new(-18,20),new(3,19),1.9f);
            Ridge(new(-4,31),new(9,35),2.1f);
            Ridge(new(-14,46),new(-3,43),1.8f);
            Ridge(new(-2,56),new(15,53),1.7f);
            Ridge(new(-13,62),new(-7,66),2.3f);
            foreach (var p in new Vector2[]{new(3,19),new(-4,31),new(9,35),new(-3,43),new(-2,56),
                new(-7,66),new(-11,87),new(11,87)})
                props.Fit("stone-post",root,p,0,new Vector3(1.4f,3.6f,1.4f));
            foreach (int side in new[]{-1,1})
            {
                foreach (int z in new[]{72,78,84,90})
                {
                    var p = new Vector2(side*12,z);
                    props.Fit("stone-post",root,p,0,new Vector3(2.4f,5.5f,2.4f));
                    var stop = new GameObject("Pillar").transform;
                    stop.SetParent(root,false);
                    stop.localPosition = new Vector3(p.x,1,z);
                    stop.gameObject.AddComponent<BoxCollider>().size = new Vector3(2,2.4f,2);
                    props.Fit("gothic-lamppost",root,p+Vector2.left*side,0,new Vector3(.9f,3.4f,.9f));
                }
            }
            props.Fit("stone-gate-arch",root,new Vector2(0,93),0,new Vector3(10,8,2));
        }

        // All the inlaid road stones use one mesh and stay clear of the walking surface.
        private static void Causeway(Transform root)
        {
            var v = new List<Vector3>();
            var f = new List<int>();
            var uv = new List<Vector2>();
            void Slab(Vector2 from,Vector2 to,Vector2 baseEdge,Vector2 endEdge,int tile,
                float left=-.5f,float right=.5f)
            {
                int start = v.Count;
                // Keep one atlas tile per stone, even where the causeway changes direction.
                float chip=.1f+.18f*Mathf.PerlinNoise(from.x+31,from.y);
                void Corner(float x,float y)
                {
                    var p=Vector2.Lerp(from,to,y)+Vector2.Lerp(baseEdge,endEdge,y)*Mathf.Lerp(left,right,x);
                    v.Add(new Vector3(p.x,.018f,p.y));
                    uv.Add(new Vector2((tile%3+.055f+x*.89f)/3,(3-tile/3+.07f+y*.86f)/4));
                }
                Corner(0,chip); Corner(.04f,.93f); Corner(.15f,1); Corner(1-chip,1);
                Corner(1,.92f); Corner(.96f,.06f); Corner(.81f,0); Corner(.12f,.03f);
                for(int i=1;i<7;i++) Triangle(f,start,start+i,start+i+1);
            }
            // The broad processional road winds through the ridge openings. Smaller broken
            // flagstones lead off to the three relics and the eastern dig terraces.
            void Walk(float width, params Vector2[] trail)
            {
                // Adjacent rows share a bisector so the inside edges never cross on bends.
                Vector2 Cross(int index)
                {
                    var before=trail[index]-trail[Mathf.Max(0,index-1)];
                    var after=trail[Mathf.Min(index+1,trail.Length-1)]-trail[index];
                    var dir=(before.normalized+after.normalized).normalized;
                    return new Vector2(dir.y,-dir.x);
                }
                float distance=0;
                for (int i=1;i<trail.Length;i++)
                {
                    Vector2 d = trail[i]-trail[i-1];
                    int n = Mathf.CeilToInt(d.magnitude/1.53f);
                    Vector2 side = Cross(i-1), next = Cross(i);
                    for (int j=0;j<n;j++)
                    {
                        distance+=d.magnitude/n;
                        float wear=Mathf.PerlinNoise(distance*.67f,trail[0].y+.42f);
                        if (wear < (width<2 ? .23f : .14f)) continue;
                        float u=(j+.06f)/n, w=(j+.94f)/n;
                        float size=width*(.72f+.47f*wear);
                        var a=Vector2.Lerp(side,next,u);
                        var b=Vector2.Lerp(side,next,w);
                        var from=trail[i-1]+d*u+a*((wear-.5f)*.38f);
                        var to=trail[i-1]+d*w+b*((wear-.5f)*.38f);
                        if(width>2 && wear<.55f)
                        {
                            float crack=.75f*(wear-.4f);
                            Slab(from,to,a*size,b*size,6,-.5f,crack-.023f);
                            Slab(from,to,a*size,b*size,6,crack+.023f,.5f);
                        }
                        else Slab(from,to,a*size,b*size,width<2 ? 1 : wear>.67f ? 3 : 6);
                    }
                }
            }
            Walk(2.58f,new(0,1),new(-.62f,6),new(.84f,9.5f),new(5.62f,14.4f),new(7,18.22f),
                new(6.3f,21.3f),new(2.18f,24.53f),new(-4.37f,26.35f),new(-7.65f,29.24f),new(-8,34.41f),
                new(-4.72f,38),new(.62f,41.28f),new(1.81f,44.7f),new(1,47.36f),new(-5.21f,52.92f),
                new(-6.34f,56.5f),new(-4.7f,61.83f),new(-.6f,66.4f),new(0,70));
            Walk(1.52f,new(-2,10),new(-6,10.43f),new(-9.85f,12.67f),new(-13.25f,14.21f));
            Walk(1.42f,new(7.92f,16.76f),new(10.73f,16),new(13.38f,19.5f),new(12.54f,26),new(15.62f,31.9f));
            Walk(1.4f,new(-9.61f,35.81f),new(-13.46f,38.04f));
            Walk(1.64f,new(3.43f,42.1f),new(6.74f,42.67f),new(9,46),new(11.9f,48));
            Walk(1.56f,new(-6.7f,51.61f),new(-9.35f,50.5f),new(-14.11f,51.86f));
            Walk(1.44f,new(-2.51f,61.53f),new(2.63f,60.9f),new(6,63));
            for (int i=0;i<36;i++)
            {
                float a=i*Mathf.PI/18;
                var dir = new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                var side = new Vector2(dir.y,-dir.x);
                var center = new Vector2(0,81);
                Slab(center+dir*8.83f,center+dir*10.17f,side*1.41f,side*1.58f,3);
                if (i%3==0) Slab(center+dir*7.12f,center+dir*8.68f,side*.54f,side*.71f,5);
            }
            var mosaic = new GameObject("Processional road").transform;
            mosaic.SetParent(root,false);
            Render(mosaic,SaveMesh("Titanor inlays",v,f,uv,null,Base+"Art/"),
                AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Egypt/Glazed stone.mat"));
        }
    }
}
