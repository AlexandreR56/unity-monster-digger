using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Brototo.Recording.Editor
{
    [CustomEditor(typeof(GameplayRecorder))]
    internal sealed class GameplayRecorderInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("1080 × 1920 MP4. Starts in Play Mode and saves when you stop or leave the scene. Audio capture includes game sound in the file, but Unity mutes live audio during the take.", MessageType.Info);
            var recorder = (GameplayRecorder)target;
            if (recorder.IsRecording)
            {
                EditorGUILayout.LabelField("Recording", recorder.OutputPath);
                if (GUILayout.Button("Stop and save recording")) recorder.StopRecording();
                Repaint();
            }
            if (GUILayout.Button("Open recordings folder")) GameplayRecorderTools.OpenFolder();
        }
    }

    public static class GameplayRecorderTools
    {
        [MenuItem("GameObject/Brototo/Gameplay Recorder", false, 10)]
        private static void AddRecorder()
        {
            var go = new GameObject("Gameplay Recorder");
            Undo.RegisterCreatedObjectUndo(go, "Add Gameplay Recorder");
            Undo.AddComponent<GameplayRecorder>(go);
            Selection.activeGameObject = go;
        }

        [MenuItem("Tools/Brototo/Gameplay Recorder/Open recordings folder")]
        public static void OpenFolder()
        {
            string last = GameplayRecorderEditor.LastOutputPath;
            string folder = !string.IsNullOrEmpty(last) && File.Exists(last) ? Path.GetDirectoryName(last) :
                Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Recordings");
            Directory.CreateDirectory(folder);
            EditorUtility.RevealInFinder(folder);
        }

        [MenuItem("Tools/Brototo/Gameplay Recorder/Stop and save")]
        private static void Stop() => GameplayRecorderEditor.Stop("Stopped from menu");

        [MenuItem("Tools/Brototo/Gameplay Recorder/Stop and save", true)]
        private static bool CanStop() => GameplayRecorderEditor.ActiveSession != null;

        [MenuItem("Tools/Brototo/Gameplay Recorder/Export Unity package")]
        public static void ExportPackage()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before exporting the recorder.");
            string root = null;
            foreach (string guid in AssetDatabase.FindAssets("GameplayRecorder t:MonoScript"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.LoadAssetAtPath<MonoScript>(path).GetClass() == typeof(GameplayRecorder))
                { root = Path.GetDirectoryName(Path.GetDirectoryName(path)).Replace('\\', '/'); break; }
            }
            if (root == null) throw new InvalidOperationException("Could not locate GameplayRecorder.cs.");
            const string output = "art-exports/packages/Brototo.GameplayRecorder.unitypackage";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            // Recurse only: exporting game dependencies would pull in unrelated scenes and SDKs.
            AssetDatabase.ExportPackage(root, output, ExportPackageOptions.Recurse);
            Debug.Log("[Gameplay Recorder] Exported standalone module: " + Path.GetFullPath(output));
        }
    }
}
