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
            void Slab(Vector2 center,Vector2 heading,float width,float depth)
            {
                var across = new Vector2(heading.y,-heading.x) * width * .5f;
                var along = heading * depth * .5f;
                int start = v.Count;
                foreach(var p in new[]{center-across-along,center-across+along,center+across+along,center+across-along})
                {
                    v.Add(new Vector3(p.x,.018f,p.y));
                    uv.Add(p/5);
                }
                f.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            Vector2[] trail = {new(0,1),new(0,9),new(7,17),new(7,21),new(-8,29),
                new(-8,35),new(1,43),new(1,47),new(-6,54),new(-4,61),new(0,69)};
            for (int i=1;i<trail.Length;i++)
            {
                Vector2 d = trail[i]-trail[i-1];
                int n = Mathf.CeilToInt(d.magnitude/1.6f);
                for (int j=0;j<n;j++)
                {
                    int k = v.Count/4;
                    if ((i+j)%7==0) continue;
                    Slab(trail[i-1]+d*((j+.5f)/n),d.normalized,2.55f+.31f*Mathf.Sin(k*73),
                        d.magnitude/n*(j==0||j==n-1?.48f:.91f));
                }
            }
            for (int i=0;i<36;i++)
            {
                float a=i*Mathf.PI/18;
                var dir = new Vector2(Mathf.Sin(a),Mathf.Cos(a));
                Slab(new Vector2(0,81)+dir*9.5f,dir,1.48f,1.35f);
                if (i%3==0) Slab(new Vector2(0,81)+dir*7.9f,dir,.64f,1.56f);
            }
            var mosaic = new GameObject("Processional road").transform;
            mosaic.SetParent(root,false);
            Render(mosaic,SaveMesh("Titanor inlays",v,f,uv,null,Base+"Art/"),
                AssetDatabase.LoadAssetAtPath<Material>(Base+"Art/Egypt/Glazed stone.mat"));
        }
    }
}
