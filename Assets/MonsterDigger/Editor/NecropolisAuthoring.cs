using System;
using System.Collections.Generic;
using System.Linq;
using Brototo.Lighting;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;
    using Arrival = ArmySector.Arrival;
    using Kind = WorldMapCatalog.LandmarkKind;
    using Objective = WorldMapCatalog.ObjectiveKind;

    internal static partial class NecropolisAuthoring
    {
        internal const string Art = "Assets/MonsterDigger/Art/Egypt/";
        internal const string Path = "Assets/MonsterDigger/Scenes/Zone04_AncientNecropolis.unity";
        private static readonly Vector2 Center = new(0,155);
        private static readonly Vector2[] Rim =
        {
            new(-2.01f,128.64f), new(2.01f,128.64f), new(7.2f,131), new(12.0f,131.6f), new(15.6f,134),
            new(22.8f,135), new(24.0f,139), new(27.6f,142), new(26.4f,146), new(28.8f,151), new(27.6f,156),
            new(28.8f,159), new(25.2f,164), new(26.4f,168), new(21.6f,172), new(15.6f,173), new(13.2f,177),
            new(8.4f,179), new(6.0f,181), new(2.3f,181.55f), new(-2.3f,181.55f), new(-8.4f,181),
            new(-10.8f,178), new(-16.8f,176), new(-18.0f,172), new(-22.8f,171), new(-26.4f,168), new(-25.2f,163),
            new(-28.8f,160), new(-27.6f,155), new(-30.0f,151), new(-26.4f,147), new(-26.4f,142), new(-22.8f,138),
            new(-16.8f,137), new(-13.2f,134), new(-7.2f,133)
        };
        private static readonly Vector2[][] Roads =
        {
            // Enter east of the low court. The last bend approaches the temple from the west.
            new Vector2[]{new(0,129),new(-.4f,134),new(.65f,136.72f),new(4.32f,139.26f),new(5.52f,142.48f),
                new(5.14f,146.48f),new(5.58f,149.31f),new(4.82f,151.67f),new(2.07f,153.81f),new(-1.36f,154.84f),new(-3.54f,156.06f),
                new(-4.33f,158.48f),new(-4.18f,162.33f),new(-1.3f,165.48f),new(0,168.45f),new(0,174)},
            new Vector2[]{new(.65f,136.72f),new(-3.03f,138.9f),new(-7.21f,139.16f),new(-10.6f,141.9f),
                new(-14.55f,143.63f),new(-17.18f,142.88f),new(-19.42f,144.98f),new(-20.4f,149),new(-19.1f,153.28f),
                new(-16.41f,157.58f),new(-13,160.19f),new(-8.1f,159),new(-4.33f,158.48f)},
            new Vector2[]{new(-10.6f,141.9f),new(-8.46f,145.25f),new(-9.24f,149.1f),new(-8.54f,151.52f),new(-5.65f,152.79f),new(-1.89f,151.81f),new(2.07f,153.81f)},
            new Vector2[]{new(5.52f,142.48f),new(8.61f,143.76f),new(12.51f,144.12f),new(11.57f,148.48f),
                new(11.62f,153.72f),new(11.1f,157.52f),new(13.78f,159.55f),new(17.25f,160.64f),new(16.51f,162.92f),new(12.71f,163.4f),
                new(9.92f,164.88f),new(5.15f,163.62f),new(2.62f,164.92f),new(.14f,168.18f)},
            new Vector2[]{new(2.07f,153.81f),new(5.18f,153.42f),new(8.53f,152.18f),new(10.98f,152.27f),new(11.62f,153.72f)},
            new Vector2[]{new(5.14f,146.48f),new(7,147),new(10.31f,145),new(12.51f,144.12f)},
            new Vector2[]{new(-13,160.19f),new(-11.12f,163.86f),new(-8.4f,165),new(-4.82f,164.31f),new(-1.3f,165.48f)}
        };
        private static readonly Vector2[] Finds =
        {
            new(-7.2f,139), new(-14.4f,143), new(-20.4f,149), new(7.2f,147), new(12.0f,154), new(-8.4f,165)
        };
        private static readonly Vector2[] Fires =
        {
            new(-2.35f,133),new(2.35f,133),new(-12.0f,147),new(-13.2f,158),new(4.5f,155),
            new(19.2f,162),new(-3.3f,169),new(3.3f,169),new(-3.6f,178),new(3.6f,178)
        };
        private static readonly SwampWater.Pool[] Pools =
        {
            new() {center=new(16.8f,145), radii=new(3.7f,2.4f), orientation=32, phase=1.5f}
        };
        private static Vector3 At(Vector2 point) => new(point.x,0,point.y);
        private static Transform Node(Transform root,string label) => CemeteryMapAuthoring.Group(root,label);
        private static float Glow(Vector2 p) => Fires.Max(f => Mathf.Clamp01(1f - (p-f).sqrMagnitude/14f));
        private static Color Blend(Vector2 p)
        {
            float noise = Mathf.PerlinNoise(p.x*.34f + 50,p.y*.31f);
            float sand = Mathf.PerlinNoise(p.x*.62f,p.y*.19f + 84);
            float trail = Mathf.SmoothStep(1,0,Mathf.InverseLerp(.58f,2.38f,
                DistanceToRoutes(p,Roads,1) + (noise-.5f)*1.32f + (sand-.5f)*.8f));
            float dig = Finds.Min(f => (f-p).magnitude);
            float earth = Mathf.InverseLerp(3.2f,.3f,dig+noise*1.35f);
            float oasis = Mathf.InverseLerp(5,2,(p-Pools[0].center).magnitude);
            return new Color(.95f*trail, Mathf.Max(.79f*earth,oasis),Mathf.Clamp01(noise-.3f*trail),Glow(p));
        }

        [MenuItem("Tools/Monster Digger/Install Khepra necropolis")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save edits before installing Khepra.");
            RequireScene("Assets/MonsterDigger/Scenes/Main.unity", OpenSceneMode.Single);
            RequireScene("Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity", OpenSceneMode.Additive);
            RequireScene(ScenePath, OpenSceneMode.Additive);
            var main = SceneManager.GetSceneByPath("Assets/MonsterDigger/Scenes/Main.unity");
            var cemetery = SceneManager.GetSceneByPath("Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity");
            Scene scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Path) != null
                ? RequireScene(Path, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            foreach (var old in scene.GetRootGameObjects().Where(o=>o.name=="Khepra")) Object.DestroyImmediate(old);
            var root = new GameObject("Khepra").transform;
            Zone02GameplayAuthoring.EntranceSign(root, 4, Rim[0].y);
            var ground = MakeGround(Rim,Center,Blend,"Khepra dunes",Art,2);
            var sand = MaterialAt("Sand","Monster Digger/Desert Ground",Art);
            sand.SetTexture("_Sand",Texture("01_sand",false,Art));
            sand.SetTexture("_Packed",Texture("02_compacted_sand_derived",false,Art));
            sand.SetTexture("_Soil",Texture("03_excavation_soil_derived",false,Art));
            EditorUtility.SetDirty(sand);
            Render(root,ground,sand);
            root.gameObject.AddComponent<MeshCollider>().sharedMesh = MakeFooting(Rim,Center,"Khepra footing",Art);
            BuildShore(root,Rim,Center,"Khepra cliffs",19,Stone(),Art);
            Crossing(cemetery,root,true);
            var tall = Node(root,"Temple and monuments");
            MakeWater(root,Pools,Glow,"Khepra",Art);
            var water = root.gameObject.AddComponent<SwampWater>();
            using (var src = new SerializedObject(Find<SwampWater>(SceneManager.GetSceneByPath(ScenePath))))
                water.Configure(Pools,tall,(ParticleSystem)src.FindProperty("ripples").objectReferenceValue,
                    (ParticleSystem)src.FindProperty("splashes").objectReferenceValue);
            Dress(root,tall);
            Gameplay(main,cemetery,root);
            SceneManager.SetActiveScene(main);
            if (!EditorSceneManager.SaveScene(scene,Path) || !EditorSceneManager.SaveScene(main))
                throw new InvalidOperationException("Could not save Khepra.");
            if (!EditorBuildSettings.scenes.Any(entry=>entry.path==Path && entry.enabled))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(entry=>entry.path!=Path)
                    .Append(new EditorBuildSettingsScene(Path,true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Khepra] {Zone02CompositionReview.Area(ground):F0} m², {ground.triangles.Length/3} triangles.");
        }

        private static T Find<T>(Scene scene) where T:Component =>
            scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<T>(true)).First();

        internal static void Crossing(Scene cemetery,Transform root,bool exit)
        {
            var crossing = Object.Instantiate(Find<CemeteryRoyalCrossing>(cemetery),root);
            crossing.name = exit ? "zone04-to-zone05" : "zone03-to-zone04";
            crossing.transform.position += Vector3.forward * (exit ? 108f : 50.8f);
            using var data = new SerializedObject(crossing);
            data.FindProperty("requirement").enumValueIndex = (int)(exit ? CemeteryRoyalCrossing.Lock.Pharaoh : CemeteryRoyalCrossing.Lock.Ruins);
            data.FindProperty("destinationScene").stringValue = exit ? ForestAuthoring.Path : Path;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static BodyPartDefinition RoyalPart(BodyPartDefinition original,ArmySector sector)
        {
            string path = Art+"Setek.asset";
            var head = AssetDatabase.LoadAssetAtPath<BodyPartDefinition>(path);
            if (head == null)
            {
                head = Object.Instantiate(original);
                AssetDatabase.CreateAsset(head,path);
            }
            using var data = new SerializedObject(head);
            data.FindProperty("definitionId").stringValue="mummy.setek.head";
            data.FindProperty("displayName").stringValue="Setek's Crown";
            data.FindProperty("rarity").enumValueIndex=(int)PartRarity.Epic;
            data.FindProperty("power").intValue=4;
            data.FindProperty("health").intValue=9;
            data.FindProperty("recycleValue").intValue=12;
            using var source = new SerializedObject(sector);
            data.FindProperty("rigidAccessory").objectReferenceValue=source.FindProperty("crown").objectReferenceValue;
            data.FindProperty("accessoryOffset").vector3Value=Vector3.up*.20f;
            data.ApplyModifiedPropertiesWithoutUndo();
            return head;
        }

        private static void Gameplay(Scene main,Scene cemetery,Transform root)
        {
            var sector=Find<ArmySector>(main);
            var mummy=Zone02GameplayAuthoring.Parts("Mummy");
            var setek=mummy.ToArray();
            setek[0]=RoyalPart(mummy[0],sector);
            Zone02GameplayAuthoring.ConfigureCatalog(Find<GravediggerExploration>(main),setek);
            var rare=Zone02GameplayAuthoring.Parts("VioletSkeletonWarrior");
            using var config=new SerializedObject(sector);
            var digs=config.FindProperty("desertDigs");
            digs.arraySize=Finds.Length;
            for(int i=0;i<Finds.Length;i++)
            {
                var dig=digs.GetArrayElementAtIndex(i);
                dig.FindPropertyRelative("position").vector3Value=At(Finds[i]);
                dig.FindPropertyRelative("part").objectReferenceValue=mummy[i];
                dig.FindPropertyRelative("alternative").objectReferenceValue=i<2?null:rare[i];
                dig.FindPropertyRelative("alternativeChance").floatValue=i<2?0:.18f;
            }
            config.ApplyModifiedPropertiesWithoutUndo();
            var area=root.gameObject.AddComponent<Necropolis>();
            area.excavationAreas=new[]{new Rect(-23,135,22,17),new Rect(-1,135,6,6),new Rect(5,142,5,9),
                new Rect(-22,152,17,15),new Rect(7,152,9,10)};
            area.encounters=new[]
            {
                Mummy("scout",0,137,125,6,Arrival.Buried,0,14),
                Mummy("digger",-11,147,135,7,Arrival.Resting,1,18),
                Mummy("sentry",1,153,145,7,Arrival.Patrol,3,22),
                Mummy("keeper",-12,156,160,8,Arrival.Dormant,2,24),
                Mummy("watch",10,159,150,8,Arrival.Buried,4,22),
                Mummy("warden",15,164,175,9,Arrival.Standing,5,28),
                Mummy("priest",-3,164,185,9,Arrival.Patrol,1,30),
                Mummy("setek",0,175,460,11,Arrival.Standing,0,72,true)
            };
            ArmySector.Encounter Mummy(string id,float x,float z,int hp,int damage,Arrival arrival,int reward,int gold,bool boss=false) =>
                new()
                {
                    id="khepra-"+id, position=new(x*1.2f,0,z), parts=boss?setek:mummy,
                    health=hp, damage=damage, speed=boss?2.15f:1.9f, awareness=boss?6.6f:5.3f,
                    leash=boss?7:8, attackInterval=boss?1.8f:1.45f, scale=boss?1.7f:1.05f,
                    reward=(AnatomicalSlot)reward, boss=boss, arrival=arrival, slowEmergence=arrival==Arrival.Buried,
                    patrolOffset=new Vector2(1.6f,1.3f), victoryGold=gold, attackWindup=boss?.68f:0,
                    arena=boss?new Rect(-5.4f,168,10.8f,12):default
                };

            var source=(Transform)config.FindProperty("tombLid").objectReferenceValue;
            var tomb=Object.Instantiate(source.parent,root);
            tomb.name="Embalmers' vault";
            tomb.position=new(-18,0,160);
            tomb.GetChild(source.GetSiblingIndex()).GetComponent<MeshRenderer>().sharedMaterial =
                Asset<Material>(Art + "Pharaoh Lid.mat");
            using var content=new SerializedObject(area);
            var vault=content.FindProperty("tomb");
            vault.FindPropertyRelative("id").stringValue="sector4/vault";
            vault.FindPropertyRelative("lid").objectReferenceValue=tomb.GetChild(source.GetSiblingIndex());
            vault.FindPropertyRelative("powerLabel").objectReferenceValue=tomb.GetComponentInChildren<TMPro.TMP_Text>(true);
            vault.FindPropertyRelative("power").intValue=36;
            vault.FindPropertyRelative("workerRadius").floatValue=1.26f;
            var rewards=vault.FindPropertyRelative("rewards");
            rewards.arraySize=1;
            rewards.GetArrayElementAtIndex(0).objectReferenceValue=rare[3];
            content.ApplyModifiedPropertiesWithoutUndo();
            var chest=Object.Instantiate(Find<GuardedCemeteryChest>(cemetery),root);
            chest.name="Tribute";
            chest.transform.position=new(18,0,162);
            using var treasure=new SerializedObject(chest);
            treasure.FindProperty("rewardId").stringValue="zone04/tribute";
            treasure.FindProperty("coins").intValue=105;
            treasure.FindProperty("anatomyReward").objectReferenceValue=null;
            var guards=treasure.FindProperty("guardDrops");
            guards.arraySize=2;
            guards.GetArrayElementAtIndex(0).stringValue="encounter/khepra-watch";
            guards.GetArrayElementAtIndex(1).stringValue="encounter/khepra-warden";
            treasure.ApplyModifiedPropertiesWithoutUndo();

            using var reveal=new SerializedObject(root.gameObject.AddComponent<CemeteryMausoleum>());
            var approach=Node(root,"Temple threshold");
            approach.position=new(0,0,166);
            var focus=Node(root,"Courtyard");
            focus.position=new(0,0,174);
            reveal.FindProperty("approach").objectReferenceValue=approach;
            reveal.FindProperty("focus").objectReferenceValue=focus;
            reveal.FindProperty("pharaoh").boolValue=true;
            using var existing=new SerializedObject(Find<CemeteryMausoleum>(cemetery));
            var text=Object.Instantiate((TMPro.TMP_Text)existing.FindProperty("powerRecommendation").objectReferenceValue,root);
            text.text="Setek  ·  48 Power";
            text.transform.position=new(0,1.6f,167);
            reveal.FindProperty("powerRecommendation").objectReferenceValue=text;
            reveal.ApplyModifiedPropertiesWithoutUndo();

            var map=Asset<WorldMapCatalog>("Assets/MonsterDigger/Art/UI/WorldMap/WorldMapCatalog.asset");
            var zone=map.territories.Single(t=>t.id=="ancient-necropolis");
            zone.access=WorldMapCatalog.Access.RuinedGate;
            zone.unlockHint="Defeat Frankenstein and reach the Ruined Gate";
            zone.worldBounds=new Rect(-30,129,60,53);
            zone.destinationId="khepra-landing";
            zone.anatomyFamilies=new[]{"Mummy"};
            zone.landmarks=new[]
            {
                Landmark(zone.destinationId,"Sun Gate",Kind.Waystone,Necropolis.Arrival),
                Landmark("khepra-setek","Setek",Kind.Boss,new Vector3(0,0,175)),
                Landmark("khepra-vault","Embalmers' Vault",Kind.Tomb,tomb.position),
                Landmark("zone04/tribute","Tribute",Kind.Chest,chest.transform.position),
                Landmark("khepra-oasis","Oasis",Kind.Waystone,At(Pools[0].center))
            };
            const string icons = "Assets/Layer Lab/GUI-TheStone/ResourceData/Sprites/Demo/Demo_Icon/";
            zone.landmarks[2].icon=Asset<Sprite>(icons+"Icon_ImageIcon_Key.Png");
            zone.landmarks[3].icon=Asset<Sprite>(icons+"Icon_MenuIcon_Chest.Png");
            zone.landmarks[1].discoveryEncounter=Necropolis.Victory;
            zone.landmarks[2].discoveryEncounter="sector4/vault";
            zone.objectives=new[]
            {
                new WorldMapCatalog.Objective{kind=Objective.Landmark,id=zone.destinationId},
                new WorldMapCatalog.Objective{kind=Objective.AnatomicalSlots,id="sector4/dig-",count=6},
                new WorldMapCatalog.Objective{kind=Objective.Encounter,id=Necropolis.Victory},
                new WorldMapCatalog.Objective{kind=Objective.Encounter,id="sector4/vault"},
                new WorldMapCatalog.Objective{kind=Objective.CoinReward,id="zone04/tribute"},
                new WorldMapCatalog.Objective{kind=Objective.Landmark,id="khepra-oasis"}
            };
            zone.reward=rare[1];
            EditorUtility.SetDirty(map);
        }
    }
}
