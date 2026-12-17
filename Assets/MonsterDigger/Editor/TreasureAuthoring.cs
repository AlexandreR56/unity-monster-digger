using System.Linq;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using MonsterDigger.WorldMap;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Kind = MonsterDigger.WorldMap.WorldMapCatalog.LandmarkKind;

namespace MonsterDigger.Editor
{
    internal static class TreasureAuthoring
    {
        private const string Scenes = "Assets/MonsterDigger/Scenes/";
        private const string Icons = "Assets/Layer Lab/GUI-TheStone/ResourceData/Sprites/Components/Icon_ItemIcons_(x2)/ItemIcon_128/";
        private static T Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<T>(true)).First();

        public static void Bake()
        {
            var main = EditorSceneManager.OpenScene(Scenes+"Main.unity");
            var cemetery = EditorSceneManager.OpenScene(Scenes+"Zone02_AbandonedCemetery.unity",OpenSceneMode.Additive);
            var source = cemetery.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GuardedCemeteryChest>(true))
                .Single(c=>new SerializedObject(c).FindProperty("rewardId").stringValue==MerchantUpgrades.UnlockReceipt);
            var sector = Find<ArmySector>(main);
            var lid = (Transform)new SerializedObject(sector).FindProperty("tombLid").objectReferenceValue;
            var catalog = AssetDatabase.LoadAssetAtPath<WorldMapCatalog>("Assets/MonsterDigger/Art/UI/WorldMap/WorldMapCatalog.asset");
            var chestIcon = AssetDatabase.LoadAssetAtPath<Sprite>(Icons+"Icon_ItemIcon_Treasure.Png");
            var tombIcon = AssetDatabase.LoadAssetAtPath<Sprite>(Icons+"Icon_ItemIcon_Skull.Png");
            for (int zone=1;zone<=5;zone++)
            {
                var scene = zone==1 ? main : zone==2 ? cemetery :
                    EditorSceneManager.OpenScene(System.IO.Directory.GetFiles(Scenes,$"Zone{zone:00}_*.unity").Single(),OpenSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var root = zone==1 ? sector.transform : scene.GetRootGameObjects().Single(r=>r.GetComponent<MeshCollider>()!=null).transform;
                var previous = root.Find("Side trails");
                if (previous) Object.DestroyImmediate(previous.gameObject);
                var parent = new GameObject("Side trails").transform;
                parent.SetParent(root,false);
                var territory = catalog.territories.Single(t=>t.title==new[]{"","Luma","Ossia","Murka","Khepra","Sylva"}[zone]);
                var points = territory.landmarks.Where(l=>!l.id.StartsWith("trails/")).ToList();
                void Mark(string id, Kind kind, Vector3 position)
                {
                    points.Add(new WorldMapCatalog.Landmark { id=id, kind=kind, title=kind==Kind.Chest?"Chest":"Tomb",
                        world=position, radius=4.4f, discoveryEncounter=kind==Kind.Tomb?id:"" });
                }
                void Chest(string key,float x,float z,int gold,string guard=null)
                {
                    string id = $"trails/{zone}/{key}";
                    var copy = Object.Instantiate(source,parent);
                    copy.name = key;
                    copy.transform.Rotate(Vector3.up,90f,Space.World);
                    copy.transform.position = new Vector3(x,source.transform.position.y,z);
                    using var data = new SerializedObject(copy);
                    data.FindProperty("rewardId").stringValue=id;
                    data.FindProperty("coins").intValue=gold;
                    data.FindProperty("unguarded").boolValue=guard==null;
                    var guards = data.FindProperty("guardDrops");
                    guards.arraySize=guard==null?0:1;
                    if (guard!=null) guards.GetArrayElementAtIndex(0).stringValue="encounter/"+guard;
                    data.ApplyModifiedPropertiesWithoutUndo();
                    Mark(id,Kind.Chest,new Vector3(x,0,z));
                }
                void Tomb(string key,float x,float z,int power,int slot)
                {
                    var copy = Object.Instantiate(lid.parent,parent);
                    copy.name=key;
                    copy.position=new Vector3(x,0,z);
                    var top = copy.GetChild(lid.GetSiblingIndex());
                    if (zone==5) ForestAuthoring.TimberTomb(copy);
                    if (zone==4) top.GetComponent<MeshRenderer>().sharedMaterial =
                        AssetDatabase.LoadAssetAtPath<Material>("Assets/MonsterDigger/Art/Egypt/Pharaoh Lid.mat");
                    using var data = new SerializedObject(copy.gameObject.AddComponent<SideTomb>());
                    var tomb = data.FindProperty("contents");
                    string id=$"trails/{zone}/{key}";
                    tomb.FindPropertyRelative("id").stringValue=id;
                    tomb.FindPropertyRelative("lid").objectReferenceValue=top;
                    tomb.FindPropertyRelative("powerLabel").objectReferenceValue=copy.GetComponentInChildren<TMP_Text>(true);
                    tomb.FindPropertyRelative("power").intValue=power;
                    tomb.FindPropertyRelative("workerRadius").floatValue=1.35f;
                    var rewards = tomb.FindPropertyRelative("rewards");
                    rewards.arraySize=1;
                    rewards.GetArrayElementAtIndex(0).objectReferenceValue=Zone02GameplayAuthoring.Parts("VioletSkeletonWarrior")[slot];
                    data.ApplyModifiedPropertiesWithoutUndo();
                    Mark(id,Kind.Tomb,copy.position);
                }
                switch (zone)
                {
                    case 1:
                        Chest("Hollow", -8.4f,-5.7f,8);
                        Chest("Cairn", 10,-6,10);
                        Chest("Old fence", 8,9,12);
                        Tomb("Apprentice", -9,5.75f,8,2);
                        break;
                    case 2:
                        Chest("West aisle",-14,39,23,"corrupted-frankenstein");
                        Tomb("Lost pilgrim",-10,47,19,4);
                        break;
                    case 3:
                        Chest("Rushes",13,86,24);
                        Chest("Reed bank",-12,100,31,"murka-bank");
                        Chest("Cracked wall",14,115,34);
                        Tomb("Marsh light",-13.3f,104.7f,25,3);
                        Tomb("East shore",18.65f,103.7f,28,5);
                        break;
                    case 4:
                        Chest("Hidden tribute",-15,145,38,"khepra-digger");
                        Chest("Dry well",9,142,36);
                        Tomb("Lost scribe",10,154,32,1);
                        break;
                    case 5:
                        Chest("Camp stores",23,223,52,"sylva-camp");
                        Tomb("Fallen oak",-18,232,36,0);
                        Tomb("Moon watch",8,267,45,2);
                        break;
                }
                foreach (var point in points)
                {
                    if (point.kind==Kind.Chest) point.icon=chestIcon;
                    if (point.kind==Kind.Tomb) point.icon=tombIcon;
                }
                territory.landmarks=points.ToArray();
                var count=root.GetComponentsInChildren<GuardedCemeteryChest>(true).Length;
                Debug.Log($"[Arena] {scene.name} chests {count}, side tombs {parent.GetComponentsInChildren<SideTomb>().Length}");
                if(count<3) throw new System.InvalidOperationException("Missing chests");
                EditorSceneManager.SaveScene(scene);
                if(zone>2) EditorSceneManager.CloseScene(scene,true);
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }
    }
}
