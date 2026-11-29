using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Editor
{
    public static class SectorGateAuthoring
    {
        internal const string Leaf = "sector-gate-leaf";
        internal const string Padlock = "sector-gate-padlock";

        [MenuItem("Tools/Monster Digger/Install locked gate visuals")]
        public static void Install()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != CemeteryGroundAuthoring.ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open saved Main in Edit Mode.");
            Transform map = scene.GetRootGameObjects().Single(root => root.name == "Cemetery Layout").transform;
            var props = new CemeteryPropLibrary();
            int count = 0;
            foreach (var (groupName, sector) in new[]
                { (CemeteryMapAuthoring.Sector2Gates, 2), (CemeteryMapAuthoring.Sector3Gates, 3) })
            {
                foreach (Transform gate in map.Find(groupName))
                {
                    if (gate.Find("Locked Gate") != null)
                        continue;
                    Transform blocker = gate.Find("Gate Collision");
                    Transform legacy = gate.Find("iron-gate");
                    float width = blocker.GetComponent<BoxCollider>().size.x - .25f;
                    var visual = Dress(gate, blocker, props, width, sector);
                    Undo.RegisterCreatedObjectUndo(visual.gameObject, "Install locked gate");
                    if (legacy != null)
                        Undo.DestroyObjectImmediate(legacy.gameObject);
                    count++;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the locked gates.");
            Debug.Log($"Locked gate art installed on {count} sector portals, with two hinge pivots per portal.");
        }

        internal static Transform Dress(Transform gate, Transform blocker, CemeteryPropLibrary props, float width, int sector)
        {
            Transform visual = CemeteryMapAuthoring.Group(gate, "Locked Gate");
            visual.SetPositionAndRotation(blocker.position, blocker.rotation);
            MeshRenderer source = props.RendererFor(Leaf);
            Mesh mesh = source.GetComponent<MeshFilter>().sharedMesh;
            float crown = source.bounds.max.y - source.bounds.size.y * .09f;
            float tallSide = mesh.vertices.Select(p => source.transform.TransformPoint(p))
                .Where(p => p.y >= crown).Average(p => p.x);
            float sourceSign = tallSide >= source.bounds.center.x ? 1f : -1f;

            PlaceLeaf(props, visual, width, -1, sourceSign);
            PlaceLeaf(props, visual, width, 1, -sourceSign);

            Vector3 approach = sector == 2 ? -blocker.position : Vector3.left;
            float side = Vector3.Dot(approach, blocker.forward) >= 0f ? 1f : -1f;
            var padlock = props.Fit(Padlock, visual, new Vector2(0f, side * .18f), side > 0f ? 0f : 180f,
                new Vector3(.80f, .60f, .19f)).transform;
            padlock.name = "Padlock";
            padlock.localPosition += Vector3.up * .80f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(padlock);
            PrefabUtility.RecordPrefabInstancePropertyModifications(padlock.gameObject);
            return visual;
        }

        private static void PlaceLeaf(CemeteryPropLibrary props, Transform visual, float width, int side, float mirror)
        {
            Transform hinge = CemeteryMapAuthoring.Group(visual, side < 0 ? "Left Hinge" : "Right Hinge");
            hinge.localPosition = Vector3.right * (side * width * .5f);
            var leaf = props.Fit(Leaf, hinge, new Vector2(-side * width * .25f, 0f), 0f,
                new Vector3(width * .5f - .017f, 2.15f, .21f)).transform;
            Vector3 scale = leaf.localScale;
            scale.x *= mirror;
            leaf.localScale = scale;
            PrefabUtility.RecordPrefabInstancePropertyModifications(leaf);
        }
    }
}
