using System;
using System.Collections.Generic;
using System.Linq;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Editor
{
    internal static class WorldTrailAuthoring
    {
        private const string Scenes = "Assets/MonsterDigger/Scenes/";
        private const string Art = "Assets/MonsterDigger/Art/";
        private const string Stone = Art + "Cemetery/Zone02Blockout/";
        private const string Shelf = "Outer rock shelf";
        // RegisterDigs uses the array index as a save key. Append only, never sort.
        private static readonly Vector2[][] Trails =
        {
            new Vector2[] { new(-1,39), new(2,49), new(-15,43), new(16,51), new(2,57), new(-11,33) },
            new Vector2[] { new(0,82), new(-5,98), new(5,94), new(-1,107), new(16,115), new(-8,112) },
            new Vector2[] { new(0,136), new(-4,144), new(-15,156), new(-11,162), new(8,149), new(13,159) },
            new Vector2[] { new(.5f,191), new(-1.5f,197), new(1,210), new(5,220), new(-16,213),
                new(-30,228), new(-24,252), new(-5,235), new(4,245), new(20,237), new(32,247),
                new(31,254), new(-4,260), new(0,269), new(-28,257), new(15,220) }
        };

        [MenuItem("Tools/Monster Digger/Bake trail finds and rocky shores")]
        public static void Bake()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save scene edits before baking.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                string[] paths = { "Main", "Zone02_AbandonedCemetery", "Zone03_PutridSwamp",
                    "Zone04_AncientNecropolis", "Zone05_WolfForest" };
                for (int i = 0; i < paths.Length; i++)
                {
                    var scene = EditorSceneManager.OpenScene(Scenes + paths[i] + ".unity");
                    var nodes = scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true)).ToArray();
                    if (i == 0) ConfigureSites(nodes);
                    if (i == 4)
                    {
                        var forest = UnityEngine.Object.FindFirstObjectByType<WolfForest>();
                        var areas = forest.excavationAreas.ToList();
                        foreach (var point in Trails[3])
                        {
                            var pocket = new Rect(point.x-2, point.y-2, 4, 4);
                            if (!areas.Contains(pocket)) areas.Add(pocket);
                        }
                        forest.excavationAreas = areas.ToArray();
                        EditorUtility.SetDirty(forest);
                    }
                    BakeShore(scene, nodes, i+1);
                    if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(scene.path);
                }
                AssetDatabase.SaveAssets();
            }
            finally { if (setup.Any(s=>s.isActive)) EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        private static void ConfigureSites(Transform[] nodes)
        {
            using var data = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<ArmySector>());
            string[] names = { "digs", "swampDigs", "desertDigs", "forestDigs" };
            for (int i=0; i<names.Length; i++)
            {
                var field = data.FindProperty(names[i]);
                int start = i == 0 ? 10 : 6;
                if (field.arraySize < start) throw new InvalidOperationException(names[i]);
                for (int j=0; j<Trails[i].Length; j++)
                {
                    var point = Trails[i][j];
                    bool append = field.arraySize == start+j;
                    if (append) field.arraySize++;
                    var dig = field.GetArrayElementAtIndex(start+j);
                    var position = dig.FindPropertyRelative("position");
                    var target = new Vector3(point.x,0,point.y);
                    if (!append && position.vector3Value != target)
                        throw new InvalidOperationException("Conflicting saved dig in " + names[i]);
                    position.vector3Value = target;
                    dig.FindPropertyRelative("part").objectReferenceValue =
                        field.GetArrayElementAtIndex(j%6).FindPropertyRelative("part").objectReferenceValue;
                    dig.FindPropertyRelative("alternative").objectReferenceValue = null;
                    dig.FindPropertyRelative("alternativeChance").floatValue = 0;
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            // The original eastward route no longer has a floor or functional locks.
            foreach (var (id, point) in new[] { ("old-cemetery-path",new Vector3(-3,0,5)),
                ("necropolis-path",new Vector3(2,0,11)) })
            {
                var node = nodes.Single(t=>t.name == id);
                node.position = point;
                using var site = new SerializedObject(node.GetComponent<ExcavationSite>());
                site.FindProperty("sectorGates").objectReferenceValue = null;
                site.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BakeShore(Scene scene, Transform[] nodes, int zone)
        {
            var random = new System.Random(974 + zone);
            float Roll(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            var rocks = zone == 5 ? Enumerable.Range(0,3).Select(i =>
                SwampAuthoring.Asset<Mesh>(Art+"Forest/Lichen outcrop "+i+".asset")).ToArray() : null;
            void Edge(Vector3 start, Vector3 end)
            {
                var origin = new Vector2(start.x,start.z);
                var edge = new Vector2(end.x,end.z)-origin;
                var along = edge.normalized;
                var outward = new Vector2(along.y,-along.x);
                float yaw = Mathf.Atan2(-along.y,along.x)*Mathf.Rad2Deg;
                // Overlap the outer face of the existing barrier, leaving the walk surface clear.
                for (float run=0; run<edge.magnitude;)
                {
                    float step = Mathf.Min(Roll(.85f,1.66f),edge.magnitude-run);
                    var p = origin + along*(run+step*.5f);
                    run += step;
                    if (zone==1 && p.y>16.3f && Mathf.Abs(p.x)<2.95f) continue;
                    float width = Mathf.Max(.83f,step*Roll(1.48f,1.83f));
                    float depth = Roll(1.24f,2.1f);
                    p += outward*(depth*.43f + Roll(.02f,.14f));
                    float height = Roll(.27f,.76f) + (random.Next(5)==0 ? Roll(.28f,.61f) : 0);
                    if (zone==1) height *= .7f;
                    float angle = yaw + Roll(-14,14);
                    if (rocks == null)
                    {
                        Zone02BlockoutAuthoring.AddRimStone(vertices,uv,p,new Vector2(width,depth),angle,height,random);
                        continue;
                    }
                    var rock = rocks[random.Next(rocks.Length)];
                    var size = rock.bounds.size;
                    var scale = new Vector3(width/size.x,(height+.35f)/size.y,depth/size.z);
                    var matrix = Matrix4x4.TRS(new Vector3(p.x,-.35f,p.y),Quaternion.Euler(0,angle,0),scale);
                    var foot = rock.bounds.center;
                    foot.y = rock.bounds.min.y;
                    int first = vertices.Count;
                    foreach (var v in rock.vertices) vertices.Add(matrix.MultiplyPoint3x4(v-foot));
                    uv.AddRange(rock.uv);
                    foreach (int index in rock.triangles) indices.Add(first+index);
                }
            }
            if (zone==1)
            {
                var cliff = nodes.Single(t=>t.name=="Safe cliff").GetComponent<MeshFilter>().sharedMesh.vertices;
                for (int i=0; i<cliff.Length; i+=4) Edge(cliff[i],cliff[i+1]);
            }
            else
            {
                // Both bridge gaps are already omitted by the bank collider authoring.
                foreach (var wall in nodes.Where(t=>t.name=="Protected bank" || t.name.StartsWith("Shore section ")))
                {
                    var extent = wall.forward * (wall.GetComponent<BoxCollider>().size.z*.5f);
                    Edge(wall.position-extent,wall.position+extent);
                }
            }
            if (vertices.Count == 0) throw new InvalidOperationException(scene.path);
            if (indices.Count == 0) indices.AddRange(Enumerable.Range(0,vertices.Count));
            var mesh = SwampAuthoring.SaveMesh(Shelf+" "+zone,vertices,indices,uv,null,Stone);
            var material = SwampAuthoring.Asset<Material>(zone==5 ? Art+"Forest/Forest volumes.mat" :
                zone==4 ? Art+"Egypt/Sandstone.mat" : Stone+"Safe Rim Stone.mat");
            var shelf = nodes.SingleOrDefault(t=>t.name==Shelf);
            if (shelf == null) SwampAuthoring.Render(new GameObject(Shelf).transform,mesh,material);
            else
            {
                shelf.GetComponent<MeshFilter>().sharedMesh=mesh;
                shelf.GetComponent<MeshRenderer>().sharedMaterial=material;
            }
            Debug.Log($"[Trail] {zone} {indices.Count/3} triangles, bounds {mesh.bounds}");
        }
    }
}
