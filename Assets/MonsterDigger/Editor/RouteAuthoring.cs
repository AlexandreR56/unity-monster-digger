using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MonsterDigger.Editor
{
    // World-space X/Z polylines from the approved circulation plans. One solid per span,
    // independent of the irregular visual mesh, keeps the tap route and the motor in agreement.
    internal static class RouteAuthoring
    {
        private const string GroupName = "Expedition routes";
        private static readonly string[] Scenes = { "Zone02_AbandonedCemetery", "Zone03_PutridSwamp",
            "Zone04_AncientNecropolis", "Zone05_WolfForest" };

        [MenuItem("Tools/Monster Digger/Rebuild routes 02-05")]
        public static void Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save open scenes first.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var props = new CemeteryPropLibrary();
            try
            {
                for (int i=0;i<Scenes.Length;i++)
                {
                    var scene = EditorSceneManager.OpenScene("Assets/MonsterDigger/Scenes/"+Scenes[i]+".unity");
                    var floor = scene.GetRootGameObjects().First(g=>g.GetComponent<MeshCollider>() != null);
                    Build(floor.transform, i+2, props);
                    if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(scene.path);
                }
            }
            finally
            {
                if (setup.Length > 0 && setup.All(s=>!string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static void Build(Transform floor, int world, CemeteryPropLibrary props)
        {
            var old = floor.Find(GroupName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(GroupName).transform;
            root.position = Vector3.up * floor.GetComponent<MeshCollider>().bounds.max.y;
            root.SetParent(floor,true);
            var fir = world == 5 ? floor.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Fir") : null;
            var sandstone = AssetDatabase.LoadAssetAtPath<Material>("Assets/MonsterDigger/Art/Egypt/Sandstone.mat");
            void Chain(string name, params Vector2[] points)
            {
                var group = new GameObject(name).transform;
                group.SetParent(root,false);
                int index = 0;
                for (int i=1;i<points.Length;i++)
                {
                    var a = points[i-1];
                    var b = points[i];
                    var delta = b-a;
                    var middle = (b+a)*.5f;
                    float yaw = Mathf.Atan2(-delta.y,delta.x)*Mathf.Rad2Deg;
                    var solid = new GameObject("Solid span").transform;
                    solid.SetParent(group,false);
                    solid.SetLocalPositionAndRotation(new Vector3(middle.x,.49f,middle.y),Quaternion.Euler(0,yaw,0));
                    bool masonry = world==4 || (world==2 && name=="B");
                    float depth = masonry ? .7f : world==5 ? 1.28f : 1f;
                    solid.gameObject.AddComponent<BoxCollider>().size=new Vector3(delta.magnitude+.38f,1.3f,depth);
                    int n = Mathf.Max(1,Mathf.RoundToInt(delta.magnitude/(masonry ? 2.45f : 1.44f)));
                    for(int j=0;j<n;j++,index++)
                    {
                        Vector2 p = Vector2.Lerp(a,b,(j+.5f)/n);
                        float h = .74f + .38f*Mathf.Abs(Mathf.Cos(index*7.1f));
                        var rock = props.Fit(masonry ? "stone-wall" : index%2==0 ? "rock-large" : "rock-medium",
                            group,p,yaw,new Vector3(delta.magnitude/n+.19f,h,depth+.19f));
                        var renderer=rock.GetComponentInChildren<MeshRenderer>();
                        if (world==4)
                        {
                            renderer.sharedMaterial=sandstone;
                            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                        }
                        if (world==5 && index%2==0)
                        {
                            var tree=Object.Instantiate(fir,group);
                            tree.name="Fir";
                            tree.SetLocalPositionAndRotation(new Vector3(p.x,0,p.y),Quaternion.Euler(0,index*83,0));
                            tree.localScale=Vector3.one*(3.25f/tree.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size.y);
                            foreach(var c in tree.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                        }
                        if ((world==2 || world==3) && name!="B" && index%3==1)
                            props.Place(world==2 && name=="C"?"broken-tombstone":"dead-tree-01",
                                group,p,index*137,world==2 && name=="C"?1.5f:2.86f);
                        if (world==4 && j==0)
                        {
                            var column=(GameObject)PrefabUtility.InstantiatePrefab(
                                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MonsterDigger/Art/Egypt/Broken column.prefab"),group);
                            column.transform.localPosition=new Vector3(a.x,0,a.y);
                            column.transform.localScale=Vector3.one*.81f;
                            PrefabUtility.RecordPrefabInstancePropertyModifications(column.transform);
                        }
                    }
                }
            }
            switch (world)
            {
                case 2:
                    Chain("A", new(-5.7f,36.5f), new(-3.9f,37.3f), new(-0.4f,36.6f), new(2.1f,35.65f));
                    Chain("B", new(-0.7f,45.6f), new(3.4f,45.2f), new(5.3f,44.2f), new(8.2f,43.8f));
                    Chain("C", new(-6.3f,52.2f), new(-3.4f,52.7f), new(-1f,53.4f), new(0.65f,53.3f));
                    break;
                case 3:
                    Chain("A", new(0.4f,91.9f), new(2f,93.4f), new(2.5f,95.3f));
                    Chain("B", new(-5.65f,99.95f), new(-2.65f,100.9f), new(0.3f,101.95f), new(3.1f,101.35f));
                    Chain("C", new(-1.85f,102f), new(-1.2f,103.85f), new(0.35f,105.15f));
                    break;
                case 4:
                    Chain("A", new(-5.65f,142.6f), new(-5.5f,141.5f), new(-0.65f,141.5f), new(3.2f,141.5f), new(3.2f,145.5f));
                    Chain("B", new(-2.65f,148.4f), new(0.4f,148.4f), new(2.55f,148.4f));
                    Chain("C", new(-1.5f,158.4f), new(-1.5f,161.25f), new(3.7f,161.25f), new(6.1f,161.25f), new(6.1f,160.25f));
                    break;
                case 5:
                    Chain("A", new(-6f,215.8f), new(-2.1f,217f), new(1f,218.7f), new(1.8f,221.75f), new(0.4f,225.7f), new(-2f,228.6f));
                    Chain("B", new(3.5f,232.5f), new(7f,233.3f), new(10.5f,232f), new(13f,229.5f), new(16f,226.6f));
                    Chain("C", new(-11f,249f), new(-6.3f,247.8f), new(-1f,249.35f), new(1f,253.4f), new(4.9f,256.6f), new(9.2f,257.9f), new(12.5f,257.2f));
                    break;
            }
            Debug.Log($"[Routes] {world} {root.position} / {root.GetComponentsInChildren<BoxCollider>().Length} solids");
        }
    }
}
