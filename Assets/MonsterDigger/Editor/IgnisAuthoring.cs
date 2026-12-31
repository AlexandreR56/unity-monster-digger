using System;
using System.Collections.Generic;
using System.Linq;
using Brototo.Gameplay;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;
    using static CemeteryMapAuthoring;
    using Kind = WorldMapCatalog.LandmarkKind;
    using Goal = WorldMapCatalog.ObjectiveKind;

    internal static partial class IgnisAuthoring
    {
        private const string Art = "Assets/MonsterDigger/Art/Ignis/";
        private const string Path = InfernalLands.ScenePath;
        private const string Main = "Assets/MonsterDigger/Scenes/Main.unity";
        private static readonly Vector2[] Centers = {
            new(0,18),new(-44,18),new(0,62),new(44,62),new(-44,62),new(0,106),new(44,106),new(0,150)
        };
        private static readonly string[] Names = { "Ash Verge", "Sulfur Quarry", "Basalt Plain", "Fallen Arches",
            "Cinder Vale", "Infernal Shrine", "Crater Overlook", "Devil's Court" };
        private static readonly (int from, int to)[] Routes = { (0,1),(0,2),(1,4),(2,3),(2,5),(3,6),(5,7) };
        private static readonly (int island,int x,int z)[] Digs = {
            (0,-5,-9),(0,8,4),(1,-7,-5),(2,7,-6),(4,-6,5),(2,-9,4),
            (3,6,7),(3,-6,-6),(4,7,-5),(5,8,5),(6,7,5),(6,-7,-5)
        };
        private static T Find<T>(Scene scene) where T:Component =>
            scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).First();
        private static Vector3 XZ(Vector2 p) => new(p.x,0,p.y);

        [MenuItem("Tools/Monster Digger/Install Ignis")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save edits before installing Ignis.");
            foreach (string family in new[]{"Ashborn","InfernalGuard","Azrak"})
                ConfigureTexture("Assets/MonsterDigger/Art/Creatures/"+family+"BaseColor.png");
            ModularCreatureAuthoring.InstallInfernalSkins();
            var main = RequireScene(Main,OpenSceneMode.Single);
            var forest = RequireScene(WolfForest.ScenePath,OpenSceneMode.Additive);
            var gate = Find<CemeteryRoyalCrossing>(forest);
            using var connector = new SerializedObject(gate);
            var anchor = ((Transform)connector.FindProperty("arrivalAnchor").objectReferenceValue).position;
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Path) != null ? RequireScene(Path,OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            foreach (var old in scene.GetRootGameObjects().Where(o=>o.name=="Ignis")) Object.DestroyImmediate(old);
            var area = new GameObject("Ignis").AddComponent<InfernalLands>();
            area.transform.position = Vector3.up*anchor.y;
            Terrain(area,anchor);
            var plaque = Find<EntrancePlaque>(forest);
            var board = Object.Instantiate(plaque,area.transform);
            board.caption = Object.Instantiate(plaque.caption,area.transform);
            board.portrait = Object.Instantiate(plaque.portrait,area.transform);
            Vector3 offset = anchor+Vector3.up*3.48f+Vector3.forward*.35f-plaque.transform.position;
            board.transform.position = plaque.transform.position+offset;
            board.caption.transform.position = plaque.caption.transform.position+offset;
            board.portrait.transform.position = plaque.portrait.transform.position+offset;
            board.caption.text="ZONE 6";
            board.caption.name="Zone 06 sign";
            board.portrait.name="Zone 06 emblem";
            board.portrait.sprite=Asset<Sprite>("Assets/MonsterDigger/Art/UI/WorldMap/boss_portraits/05_demon_lord.png");
            area.exit = Object.Instantiate(gate,area.transform);
            area.exit.name="zone06-to-zone07";
            // The inherited portal root is offset from the actual bank by the original crossing.
            var pivot = ((Transform)connector.FindProperty("royalGate").objectReferenceValue).Find("Gate Collision");
            area.exit.transform.position = gate.transform.position+Vector3.forward*(anchor.z+168-pivot.position.z);
            using var end = new SerializedObject(area.exit);
            end.FindProperty("requirement").enumValueIndex=(int)CemeteryRoyalCrossing.Lock.Devil;
            end.FindProperty("destinationScene").stringValue=TitanRuins.ScenePath;
            end.ApplyModifiedPropertiesWithoutUndo();
            ((GameObject)end.FindProperty("provisionalStop").objectReferenceValue).SetActive(true);
            Physics.SyncTransforms();
            var exitSurface=(MeshCollider)end.FindProperty("bridgeSurface").objectReferenceValue;
            var floor=area.GetComponent<MeshCollider>();
            for(int i=-1;i<=1;i++)
            {
                var ray=new Ray(anchor+new Vector3(i*1.35f,1,168),Vector3.down);
                if (!exitSurface.Raycast(ray,out _,2) || !floor.Raycast(ray,out _,2))
                    throw new InvalidOperationException("Unsupported exit at "+ray.origin);
            }
            Bridges(area,anchor,Find<CoinRewardFeedback>(main));
            Content(main,forest,area,anchor);
            connector.FindProperty("destinationScene").stringValue=Path;
            connector.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene,Path) || !EditorSceneManager.SaveScene(forest) ||
                !EditorSceneManager.SaveScene(main)) throw new InvalidOperationException("Ignis save failed.");
            EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(s=>s.path!=Path)
                .Append(new EditorBuildSettingsScene(Path,true)).ToArray();
            AssetDatabase.SaveAssets();
            SceneManager.SetActiveScene(main);
            Debug.Log($"[Ignis] Installed at {anchor}, exit {area.exit.transform.position}");
        }

        private static Texture2D ConfigureTexture(string path, TextureWrapMode wrap = TextureWrapMode.Clamp, bool sprite = false)
        {
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.maxTextureSize=1024;
            imp.wrapMode=wrap;
            if (sprite)
            {
                imp.textureType=TextureImporterType.Sprite;
                imp.spriteImportMode=SpriteImportMode.Single;
                imp.alphaIsTransparency=true;
            }
            if (EditorUtility.IsDirty(imp)) imp.SaveAndReimport();
            return Asset<Texture2D>(path);
        }

        private static void Content(Scene main,Scene forest,InfernalLands area,Vector3 anchor)
        {
            var ash=Zone02GameplayAuthoring.Parts("Ashborn");
            var heavy=Zone02GameplayAuthoring.Parts("InfernalGuard");
            var devil=Zone02GameplayAuthoring.Parts("Azrak");
            var player=Find<GravediggerExploration>(main);
            var parts=ash.Concat(heavy).ToArray();
            Zone02GameplayAuthoring.ConfigureCatalog(player,parts);
            ConfigureTexture(Art+"AshHole.png",sprite:true);
            using var exploration=new SerializedObject(player);
            exploration.FindProperty("holePalette.ashHole").objectReferenceValue=Asset<Sprite>(Art+"AshHole.png");
            exploration.ApplyModifiedPropertiesWithoutUndo();
            using var data=new SerializedObject(Find<ArmySector>(main));
            var sites=data.FindProperty("ignisDigs");
            sites.arraySize=Digs.Length;
            area.pockets=new Vector3[Digs.Length];
            Vector3 At(int n,int x=0,int z=0) => anchor+XZ(Centers[n])+new Vector3(x,0,z);
            for (int i=0;i<Digs.Length;i++)
            {
                var (n,x,z)=Digs[i];
                var dig=sites.GetArrayElementAtIndex(i);
                dig.FindPropertyRelative("position").vector3Value=area.pockets[i]=At(n,x,z);
                dig.FindPropertyRelative("part").objectReferenceValue=parts[i];
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            area.encounters=new[]{
                Foe(0,"scout",3,-2,0), Foe(1,"miner",-4,3,1), Foe(1,"outcast",6,-6,3),
                Foe(2,"runner",-3,-3,2), Foe(2,"watch",5,6,5), Foe(3,"arch",4,-2,0,true),
                Foe(4,"keeper",-3,2,4), Foe(5,"sentinel",-3,3,1,true), Foe(5,"priest",3,-4,2,true),
                Foe(6,"warden",3,2,3,true), Foe(6,"brute",-5,4,4,true),
                Foe(7,"azrak",0,1,0,true,true)
            };
            var map=Asset<WorldMapCatalog>("Assets/MonsterDigger/Art/UI/WorldMap/WorldMapCatalog.asset");
            var land=map.territories.Single(t=>t.id=="infernal-lands");
            land.access=WorldMapCatalog.Access.AlphaGate;
            land.unlockHint="Defeat Varko in Sylva";
            land.worldBounds=new Rect(anchor.x-66,anchor.z,132,174);
            land.destinationId="ignis-landing";
            land.anatomyFamilies=new[]{"Ashborn","InfernalGuard"};
            var marks=new List<WorldMapCatalog.Landmark>{
                Landmark(land.destinationId,"Ash Gate",Kind.Waystone,anchor+new Vector3(0,.02f,3)),
                Landmark("ignis-azrak","Azrak",Kind.Boss,At(7,0,1))
            };
            marks[1].discoveryEncounter=InfernalLands.Victory;
            var goals=new List<WorldMapCatalog.Objective>{
                new(){kind=Goal.Encounter,id=InfernalLands.Victory},
                new(){kind=Goal.AnatomicalSlots,id="sector6/dig-",count=6}
            };
            foreach (var bridge in area.bridges)
            {
                marks.Add(Landmark(bridge.paymentId,"Stone Bridge",Kind.Bridge,bridge.transform.position));
                if (bridge.paymentId == InfernalBridge.BossBridge)
                    goals.Add(new(){kind=Goal.Bridge,id=bridge.paymentId});
            }
            var chest=Find<GuardedCemeteryChest>(forest);
            foreach (var (n,x,z,gold,guard) in new[]{(0,-7,4,20,""),(1,7,2,30,"miner"),(2,5,-2,20,"runner"),
                (4,-5,1,75,"keeper"),(5,-5,3,35,"sentinel"),(6,5,2,100,"warden")})
            {
                var cache=Object.Instantiate(chest,area.transform);
                cache.name=Names[n]+" cache";
                cache.transform.position=At(n,x,z)+Vector3.up*chest.transform.position.y;
                using var cfg=new SerializedObject(cache);
                string id="zone06/cache-"+(char)('a'+n);
                cfg.FindProperty("rewardId").stringValue=id;
                cfg.FindProperty("coins").intValue=gold;
                cfg.FindProperty("unguarded").boolValue=guard=="";
                cfg.FindProperty("anatomyReward").objectReferenceValue=null;
                var guards=cfg.FindProperty("guardDrops");
                guards.arraySize=guard==""?0:1;
                if (guards.arraySize>0) guards.GetArrayElementAtIndex(0).stringValue="encounter/ignis-"+guard;
                cfg.ApplyModifiedPropertiesWithoutUndo();
                marks.Add(Landmark(id,Names[n],Kind.Chest,cache.transform.position));
                goals.Add(new(){kind=Goal.CoinReward,id=id});
            }
            land.landmarks=marks.ToArray();
            land.objectives=goals.ToArray();
            EditorUtility.SetDirty(map);

            ArmySector.Encounter Foe(int n,string id,int x,int z,int slot,bool guard=false,bool boss=false)=>new()
            {
                id="ignis-"+id, parts=boss?devil:guard?heavy:ash, position=At(n,x,z),
                health=boss?1050:guard?420:290, damage=boss?17:guard?15:10, speed=guard?2f:2.55f,
                awareness=boss?7:5, leash=boss?9:7, attackInterval=boss?1.75f:guard?1.8f:1.28f,
                scale=boss?1.78f:guard?1.17f:1.02f, reward=(AnatomicalSlot)slot, boss=boss,
                rewardOverride=boss?heavy[0]:null, arrival=guard?ArmySector.Arrival.Standing:ArmySector.Arrival.Patrol,
                patrolOffset=new Vector2(1.7f,1.35f), victoryGold=boss?92:guard?26:20,
                attackWindup=boss?.74f:guard?.26f:0, arena=boss?new Rect(anchor.x-10,anchor.z+140,20,20):default
            };
        }
    }
}
