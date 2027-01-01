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

namespace MonsterDigger.Editor
{
    using static SwampAuthoring;
    using Kind = WorldMapCatalog.LandmarkKind;
    using Objective = WorldMapCatalog.ObjectiveKind;

    internal static partial class ForestAuthoring
    {
        internal const string Path = WolfForest.ScenePath;
        private const string Art = "Assets/MonsterDigger/Art/Forest/";
        private const string Main = "Assets/MonsterDigger/Scenes/Main.unity";
        private const string Cemetery = "Assets/MonsterDigger/Scenes/Zone02_AbandonedCemetery.unity";
        // Both meshes are fans about (0,56). Keep successive shore rays in winding order.
        private static readonly Vector2[] ShorePoints = {
            new(-2.01f,-.08f),new(2.01f,-.08f),new(9,4),new(14,10),new(27,8),new(35,12),
            new(39,20),new(37,26),new(45,28),new(48,39),new(43,48),new(46,57),
            new(49,67),new(46,77),new(37,80),new(35,89),new(23,96),new(13,95),new(8,103),
            new(2.3f,106),new(-2.3f,106),new(-8,105),new(-17,99),new(-26,103),new(-35,97),
            new(-39,86),new(-37,79),new(-46,74),new(-49,61),new(-44,53),new(-48,43),
            new(-45,34),new(-37,30),new(-36,21),new(-29,13),new(-19,12),new(-12,7)
        };
        private static Vector2[] Shoreline(Vector3 anchor) =>
            ShorePoints.Select((p,i)=>Bake(new Vector2(i is 0 or 1 or 19 or 20 ? p.x : p.x*1.132f,p.y),anchor)).ToArray();

        private static readonly Vector2[][] Tracks = {
            // Follow the clearing east of the first stand, then curl behind the western end of the ridge.
            new Vector2[]{new(0,0),new(.6f,6),new(-2,12),new(-3.37f,17.42f),new(-3.23f,19.51f),new(-.2f,21.1f),new(1,24),
                new(2,29.3f),new(4.6f,32.7f),new(5.17f,35.87f),new(3.15f,39.46f),new(.22f,43.92f),
                new(-.07f,46.94f),new(1.71f,51.58f),new(0,56),new(-4.63f,58.19f),new(-9.45f,58.82f),
                new(-12.04f,60.61f),new(-13.32f,62.88f),new(-11.7f,65.35f),new(-10.25f,67.64f),
                new(-7,69.65f),new(-4,69),new(-3,75),new(2,81),new(2,90),new(-.9f,93.1f),new(-1,98),new(0,105.16f)},
            new Vector2[]{new(1,24),new(-4.3f,23.28f),new(-7,23),new(-15,26),new(-18.64f,27.28f),new(-18,32),new(-26,36),new(-30.8f,41.25f),new(-33.41f,40.46f),new(-36.53f,42.24f),new(-36.13f,46),new(-35,51),new(-31,56),new(-25,62),new(-27.89f,64.22f),new(-28,69),new(-25,76),new(-20,78),new(-11,73),new(-4,69)},
            new Vector2[]{new(5.17f,35.87f),new(13,36),new(21,31),new(23.47f,31.61f),new(26,30),new(29.79f,29.52f),new(31.87f,31.26f),new(33,34),new(36,39),new(32,47),new(34,50),new(37,58),new(34,64),new(30,68),new(29,73),new(22,76),new(13,74),new(9,76),new(2,81)},
            new Vector2[]{new(0,56),new(7,58),new(14,55),new(20,50),new(25,49),new(29.5f,50.83f),new(34,50)},
            new Vector2[]{new(-25,62),new(-20,57),new(-14,56),new(-9.45f,58.82f)},
            new Vector2[]{new(-26,36),new(-18,42),new(-9,42),new(-4,46),new(-.07f,46.94f)},
            new Vector2[]{new(34,64),new(26,62),new(19,65),new(15.27f,63.36f),new(14,55)},
            new Vector2[]{new(-28,69),new(-35,66),new(-39,66)},
            new Vector2[]{new(-7,23),new(-8.13f,21.52f),new(-8,19)},
            new Vector2[]{new(23.47f,31.61f),new(23.43f,34.06f),new(25,36)},
            new Vector2[]{new(34,64),new(31,64),new(30,68)}
        };
        private static readonly (Vector2 at, float radius)[] OpenSpaces = {
            (new(0,13),7),(new(1,24),7),(new(-31,45),11),(new(-26,69),8),(new(26,35),10),
            (new(7,58),10),(new(34,64),11),(new(2,89),13)
        };
        private static readonly Vector2[] Digs = {new(-8,19),new(-23,33),new(-34,55),new(12,56),new(25,36),new(22,77)};
        private static Vector2 Bake(Vector2 p, Vector3 anchor) => new(p.x + anchor.x, p.y + anchor.z);
        private static Vector3 At(Vector2 p, Vector3 anchor) => new(p.x + anchor.x, anchor.y, p.y + anchor.z);
        private static float OpenDistance(Vector2 local) => OpenSpaces.Min(o => Vector2.Distance(o.at,local)-o.radius);
        private static T Find<T>(Scene scene) where T:Component =>
            scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<T>(true)).First();

        [MenuItem("Tools/Monster Digger/Install Sylva wolf forest")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save edits before installing Sylva.");
            // Check source art before replacing the current scene or writing any meshes.
            foreach (var name in new[] { "woodland-volume", "woodland-kit", "decorations", "meadow", "trail", "understory" })
                Asset<Texture2D>(Art + name + ".png");
            var main = RequireScene(Main,OpenSceneMode.Single);
            var cemetery = RequireScene(Cemetery,OpenSceneMode.Additive);
            var egypt = RequireScene(NecropolisAuthoring.Path,OpenSceneMode.Additive);
            var crossing = Find<CemeteryRoyalCrossing>(egypt);
            using var connector = new SerializedObject(crossing);
            var anchor = ((Transform)connector.FindProperty("arrivalAnchor").objectReferenceValue).position;
            var parts = Zone02GameplayAuthoring.Parts("Werewolf");
            if (parts.Length != Digs.Length || parts.Any(part=>part==null)) throw new InvalidOperationException("Missing Werewolf anatomy.");
            var map=Asset<WorldMapCatalog>("Assets/MonsterDigger/Art/UI/WorldMap/WorldMapCatalog.asset");
            var territory=map.territories.Single(t=>t.id=="haunted-forest");
            Scene scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Path) != null
                ? RequireScene(Path,OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            foreach (var old in scene.GetRootGameObjects().Where(o=>o.name=="Sylva")) Object.DestroyImmediate(old);
            var root=new GameObject("Sylva").transform;
            Zone02GameplayAuthoring.EntranceSign(root, 5, anchor.z);
            var rim=Shoreline(anchor);
            var center=Bake(new Vector2(0,56),anchor);
            var footing=MakeFooting(rim,center,"Sylva footing",Art);
            var terrainRoot=CemeteryMapAuthoring.Group(root,"Walkable forest");
            terrainRoot.position=Vector3.up*anchor.y;
            root.position=Vector3.up*anchor.y;
            terrainRoot.localPosition=Vector3.zero;
            root.gameObject.AddComponent<MeshCollider>().sharedMesh=footing;
            BuildShore(root,rim,center,"Sylva cliffs",19,folder:Art);
            var area=root.gameObject.AddComponent<WolfForest>();
            area.tallScenery=CemeteryMapAuthoring.Group(root,"Trees and landmarks");
            var pond=new[]{new SwampWater.Pool{center=Bake(new(-23,61),anchor),radii=new(5.2f,2.4f),orientation=32,phase=1}};
            MakeWater(root,pond,_=>.12f,"Sylva",Art);
            using var water=new SerializedObject(Find<SwampWater>(egypt));
            root.gameObject.AddComponent<SwampWater>().Configure(pond,area.tallScenery,
                (ParticleSystem)water.FindProperty("ripples").objectReferenceValue,
                (ParticleSystem)water.FindProperty("splashes").objectReferenceValue);
            Dress(root,area.tallScenery,anchor,rim);
            var ground=terrainRoot.GetComponent<MeshFilter>().sharedMesh;
            var exit=Object.Instantiate(crossing,root);
            exit.name="zone05-to-zone06";
            exit.transform.position+=Vector3.forward*(anchor.z+106f-181.55f);
            using var gate=new SerializedObject(exit);
            gate.FindProperty("requirement").enumValueIndex=(int)CemeteryRoyalCrossing.Lock.Alpha;
            gate.FindProperty("destinationScene").stringValue=AssetDatabase.LoadAssetAtPath<SceneAsset>(InfernalLands.ScenePath) ? InfernalLands.ScenePath : "";
            gate.ApplyModifiedPropertiesWithoutUndo();
            ((GameObject)gate.FindProperty("provisionalStop").objectReferenceValue).SetActive(true);
            SetupContent(main,cemetery,root,area,anchor,parts,map,territory);

            connector.FindProperty("destinationScene").stringValue=Path;
            connector.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene,Path) || (egypt.isDirty && !EditorSceneManager.SaveScene(egypt)) || (main.isDirty && !EditorSceneManager.SaveScene(main)))
                throw new InvalidOperationException("Could not save Sylva and its connections.");
            // A new scene has no GUID until its first save.
            var entry = new EditorBuildSettingsScene(Path, true);
            if (!EditorBuildSettings.scenes.Any(s=>s.path==Path && s.enabled && s.guid==entry.guid))
                EditorBuildSettings.scenes=EditorBuildSettings.scenes.Where(s=>s.path!=Path).Append(entry).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Sylva] Installed: {Zone02CompositionReview.Area(ground):F1} m², {ground.triangles.Length/3} triangles, {area.encounters.Length} encounters.");
            SceneManager.SetActiveScene(main);

        }

        internal static void TimberTomb(Transform tomb)
        {
            // Keep the lid independent and sample only the timber quadrant of the lodge atlas.
            var wood = MaterialAt("Reliquary oak", "Universal Render Pipeline/Lit", Art);
            wood.SetTexture("_BaseMap", Asset<Texture2D>(Art + "woodland-kit.png"));
            wood.SetTextureScale("_BaseMap", new Vector2(.476f, .476f));
            wood.SetTextureOffset("_BaseMap", new Vector2(.012f, .512f));
            wood.SetFloat("_Smoothness", .12f);
            EditorUtility.SetDirty(wood);
            foreach (string part in new[] { "Base", "Lid" })
                tomb.Find(part).GetComponent<MeshRenderer>().sharedMaterial = wood;
        }

        private static void SetupContent(Scene main,Scene cemetery,Transform root,WolfForest area,Vector3 anchor,
            BodyPartDefinition[] parts, WorldMapCatalog map, WorldMapCatalog.Territory territory)
        {
            var sector=Find<ArmySector>(main);
            Zone02GameplayAuthoring.ConfigureCatalog(Find<GravediggerExploration>(main),parts);
            using var cfg=new SerializedObject(sector);
            var digs=cfg.FindProperty("forestDigs");
            digs.arraySize=Digs.Length;
            for(int i=0;i<Digs.Length;i++)
            {
                var dig=digs.GetArrayElementAtIndex(i);
                dig.FindPropertyRelative("position").vector3Value=At(Digs[i],anchor);
                dig.FindPropertyRelative("part").objectReferenceValue=parts[i];
                dig.FindPropertyRelative("alternative").objectReferenceValue=null;
                dig.FindPropertyRelative("alternativeChance").floatValue=0;
            }
            cfg.ApplyModifiedPropertiesWithoutUndo();
            area.encounters=new[] {
                Wolf("scout",new(-2,13),190,8,0,ArmySector.Arrival.Patrol),
                Wolf("cabin",new(-24,34),210,9,1,ArmySector.Arrival.Resting),
                Wolf("ford",new(-25,68),225,9,2,ArmySector.Arrival.Patrol),
                Wolf("camp",new(24,38),215,9,3,ArmySector.Arrival.Dormant),
                Wolf("trail",new(9,60),240,10,4,ArmySector.Arrival.Patrol),
                Wolf("warden",new(30,61),265,11,5,ArmySector.Arrival.Patrol),
                Wolf("lookout",new(-6,82),280,12,1,ArmySector.Arrival.Standing),
                Wolf("ridge",new(33,65),230,10,2,ArmySector.Arrival.Standing),
                Wolf("ravine",new(-19,43),205,9,3,ArmySector.Arrival.Patrol),
                Wolf("varko",new(2,91),700,14,0,ArmySector.Arrival.Standing,true)
            };
            // Combat also checks the soil at patrol endpoints and companion attack slots.
            area.excavationAreas=Digs.Select(p=>new Rect(anchor.x+p.x-3,anchor.z+p.y-3,6,6))
                .Concat(area.encounters.Select(e=>new Rect(e.position.x-e.leash-2,e.position.z-e.leash-2,
                    2*e.leash+4,2*e.leash+4))).ToArray();
            using var recommendation=new SerializedObject(root.gameObject.AddComponent<CemeteryMausoleum>());
            using var original=new SerializedObject(Find<CemeteryMausoleum>(cemetery));
            var text=Object.Instantiate((TMPro.TMP_Text)original.FindProperty("powerRecommendation").objectReferenceValue,root);
            text.text="Varko  ·  52 Power";
            text.transform.position=At(new(2,83),anchor)+Vector3.up*1.6f;
            recommendation.FindProperty("approach").objectReferenceValue=text.transform;
            recommendation.FindProperty("encounterOverride").stringValue=WolfForest.Victory;
            recommendation.FindProperty("powerRecommendation").objectReferenceValue=text;
            recommendation.ApplyModifiedPropertiesWithoutUndo();
            var lid=(Transform)cfg.FindProperty("tombLid").objectReferenceValue;
            var tomb=Object.Instantiate(lid.parent,root);
            tomb.name="Hunters' reliquary";
            TimberTomb(tomb);
            tomb.position=At(new(-33,42),anchor);
            using var content=new SerializedObject(area);
            var vault=content.FindProperty("tomb");
            vault.FindPropertyRelative("id").stringValue="sector5/reliquary";
            vault.FindPropertyRelative("lid").objectReferenceValue=tomb.GetChild(lid.GetSiblingIndex());
            vault.FindPropertyRelative("powerLabel").objectReferenceValue=tomb.GetComponentInChildren<TMPro.TMP_Text>(true);
            vault.FindPropertyRelative("power").intValue=40;
            vault.FindPropertyRelative("workerRadius").floatValue=1.26f;
            var rewards=vault.FindPropertyRelative("rewards");
            rewards.arraySize=1;
            rewards.GetArrayElementAtIndex(0).objectReferenceValue=Zone02GameplayAuthoring.Parts("VioletSkeletonWarrior")[4];
            content.ApplyModifiedPropertiesWithoutUndo();
            var template=cemetery.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GuardedCemeteryChest>(true))
                .Single(c=>new SerializedObject(c).FindProperty("rewardId").stringValue==MerchantUpgrades.UnlockReceipt);
            var chest=Object.Instantiate(template,root);
            var pivotHeight=Vector3.up*template.transform.position.y;
            chest.name="The pack's cache";
            chest.transform.position=At(new Vector2(31,64),anchor)+pivotHeight;
            using var treasure=new SerializedObject(chest);
            treasure.FindProperty("rewardId").stringValue="zone05/pack-cache";
            treasure.FindProperty("coins").intValue=115;
            treasure.FindProperty("anatomyReward").objectReferenceValue=null;
            var guards=treasure.FindProperty("guardDrops");
            guards.arraySize=2;
            guards.GetArrayElementAtIndex(0).stringValue="encounter/sylva-warden";
            guards.GetArrayElementAtIndex(1).stringValue="encounter/sylva-ridge";
            treasure.ApplyModifiedPropertiesWithoutUndo();
            var cache=Object.Instantiate(chest,root);
            cache.name="Hollow log cache";
            cache.transform.position=At(new(-39,66),anchor)+pivotHeight;
            using var secret=new SerializedObject(cache);
            secret.FindProperty("rewardId").stringValue="zone05/hollow";
            secret.FindProperty("coins").intValue=35;
            var sentry=secret.FindProperty("guardDrops");
            sentry.arraySize=1;
            sentry.GetArrayElementAtIndex(0).stringValue="encounter/sylva-ford";
            secret.ApplyModifiedPropertiesWithoutUndo();
            territory.access=WorldMapCatalog.Access.PharaohGate;
            territory.unlockHint="Defeat Setek in Khepra";
            territory.worldBounds=new Rect(anchor.x-56f,anchor.z,112f,111f);
            territory.destinationId="sylva-landing";
            territory.anatomyFamilies=new[]{"Werewolf"};
            territory.landmarks=new[]{
                Landmark(territory.destinationId,"Forest Gate",Kind.Waystone,At(new Vector2(0,3),anchor)),
                Landmark("sylva-cabin","Woodcutter's Cabin",Kind.Waystone,At(new Vector2(-30,43),anchor)),
                Landmark("sylva-camp","Hunters' Camp",Kind.Waystone,At(new Vector2(26,36),anchor)),
                Landmark("sylva-lookout","Moon Clearing",Kind.Waystone,At(new Vector2(2,90),anchor)),
                Landmark("sylva-varko","Varko",Kind.Boss,At(new Vector2(2,91),anchor)),
                Landmark("zone05/pack-cache","Pack's Cache",Kind.Chest,chest.transform.position),
                Landmark("sylva-oak","Old Oak",Kind.Waystone,At(new(2,23),anchor)),
                Landmark("sylva-den","Wolf Den",Kind.Waystone,At(new(35,66),anchor)),
                Landmark("sylva-vault","Hunters’ Reliquary",Kind.Tomb,tomb.position),
                Landmark("zone05/hollow","Hollow Log",Kind.Chest,cache.transform.position),
                Landmark("sylva-exit","Moon Gate",Kind.Waystone,At(new(0,104),anchor))
            };
            territory.landmarks[4].discoveryEncounter=WolfForest.Victory;
            territory.landmarks[8].discoveryEncounter="sector5/reliquary";
            territory.landmarks[10].discoveryEncounter=WolfForest.Victory;
            territory.objectives=new[]{
                new WorldMapCatalog.Objective{kind=Objective.Landmark,id=territory.destinationId},
                new WorldMapCatalog.Objective{kind=Objective.Landmark,id="sylva-cabin"},
                new WorldMapCatalog.Objective{kind=Objective.Landmark,id="sylva-camp"},
                new WorldMapCatalog.Objective{kind=Objective.Landmark,id="sylva-lookout"},
                new WorldMapCatalog.Objective{kind=Objective.AnatomicalSlots,id="sector5/dig-",count=6},
                new WorldMapCatalog.Objective{kind=Objective.Encounter,id=WolfForest.Victory},
                new WorldMapCatalog.Objective{kind=Objective.Encounter,id="sector5/reliquary"},
                new WorldMapCatalog.Objective{kind=Objective.CoinReward,id="zone05/hollow"},
                new WorldMapCatalog.Objective{kind=Objective.CoinReward,id="zone05/pack-cache"}
            };
            EditorUtility.SetDirty(map);

            ArmySector.Encounter Wolf(string id,Vector2 point,int hp,int damage,int slot,ArmySector.Arrival arrival,bool boss=false)=>new()
            {
                id="sylva-"+id, parts=parts, position=At(point,anchor), health=hp, damage=damage,
                speed=boss?2.45f:2.2f, awareness=boss?6.7f:5.4f, leash=boss?8f:7f, attackInterval=boss?1.65f:1.45f,
                scale=boss?1.68f:1.05f, reward=(AnatomicalSlot)slot, boss=boss, arrival=arrival,
                patrolOffset=new Vector2(1.7f,1.35f), victoryGold=boss?82:22, attackWindup=boss?.72f:0f,
                arena=boss?new Rect(anchor.x-6,anchor.z+83,16,16):default
            };
        }
    }
}
