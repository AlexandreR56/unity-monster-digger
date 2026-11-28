using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MonsterDigger.Foundation
{
    internal static class FootPoseAudit
    {
        [MenuItem("Tools/Monster Digger/Inspect feet")]
        public static void Inspect()
        {
            const string animations = "Assets/MonsterDigger/Art/ReferenceHumanoid/Animations/";
            var summary = new StringBuilder();
            foreach (var modelPath in new[]
            {
                "Assets/MonsterDigger/Art/Gravedigger/Gravedigger.fbx",
                "Assets/MonsterDigger/Art/ReferenceHumanoid/Models/PlayerWizard.fbx"
            })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                foreach (string name in new[] { "DwarfWalk", "Running", "Idle01" })
                {
                    var go = Object.Instantiate(prefab);
                    try
                    {
                        go.hideFlags = HideFlags.HideAndDontSave;
                        var animator = go.GetComponentInChildren<Animator>();
                        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                        animator.applyRootMotion = false;
                        var clip = AssetDatabase.LoadAllAssetsAtPath(animations + name + ".fbx")
                            .OfType<AnimationClip>().First(item => !item.name.StartsWith("__preview__"));
                        var graph = PlayableGraph.Create("Foot pose audit");
                        try
                        {
                            var playable = AnimationClipPlayable.Create(graph, clip);
                            var output = AnimationPlayableOutput.Create(graph, "Humanoid", animator);
                            output.SetSourcePlayable(playable);
                            graph.Play();
                            summary.AppendLine(modelPath + " " + name);
                            for (int i = 0; i < 12; i++)
                            {
                                playable.SetTime(clip.length * i / 12.0);
                                graph.Evaluate(0f);
                                summary.AppendLine($"{i}: {Angle(go.transform, animator, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes):F2}, {Angle(go.transform, animator, HumanBodyBones.RightFoot, HumanBodyBones.RightToes):F2}");
                            }
                        }
                        finally { graph.Destroy(); }
                    }
                    finally { Object.DestroyImmediate(go); }
                }
            }
            File.WriteAllText("Logs/gravedigger-foot/animation-angles.txt", summary.ToString());
        }

        private static float Angle(Transform root, Animator animator, HumanBodyBones foot, HumanBodyBones toe)
        {
            var a = animator.GetBoneTransform(foot);
            var b = animator.GetBoneTransform(toe) ?? a.Find(foot == HumanBodyBones.LeftFoot ? "toes_01.l" : "toes_01.r");
            var direction = root.InverseTransformDirection(b.position - a.position);
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }
    }
}
