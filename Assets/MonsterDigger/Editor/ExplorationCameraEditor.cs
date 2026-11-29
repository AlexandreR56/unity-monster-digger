using System;
using Brototo.Movement;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterDigger.Editor
{
    [InitializeOnLoad, CustomEditor(typeof(PlayerCameraFollow)), CanEditMultipleObjects]
    internal sealed class ExplorationCameraEditor : UnityEditor.Editor
    {
        private const string PendingFraming = "MonsterDigger.ExplorationCamera.PendingFraming";
        private const string MainCameraName = "Main Camera";

        [Serializable]
        private sealed class Framing
        {
            public Vector3 offset;
            public Quaternion rotation;
            public float fieldOfView;
            public float orthographicSize;
            public bool orthographic;
        }

        static ExplorationCameraEditor()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var follow = (PlayerCameraFollow)target;
            if (targets.Length != 1 ||
                follow.gameObject.scene.path != CemeteryGroundAuthoring.ScenePath || follow.name != MainCameraName)
                return;

            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
            {
                if (GUILayout.Button("Keep framing after Play"))
                    QueueFraming(follow);
            }

            if (!EditorApplication.isPlaying)
                EditorGUILayout.HelpBox("Enter Play Mode to keep a framing tested in the Game view. Changes made here in Edit Mode are saved with the scene.", MessageType.Info);
            else if (!string.IsNullOrEmpty(SessionState.GetString(PendingFraming, string.Empty)))
                EditorGUILayout.HelpBox("This framing will be applied when Play Mode ends. Save Main to keep it.", MessageType.Info);
        }

        private static void QueueFraming(PlayerCameraFollow follow)
        {
            var camera = follow.GetComponent<Camera>();
            var framing = new Framing
            {
                rotation = camera.transform.localRotation,
                fieldOfView = camera.fieldOfView,
                orthographic = camera.orthographic,
                orthographicSize = camera.orthographicSize
            };
            using (var followData = new SerializedObject(follow))
                framing.offset = followData.FindProperty("offset").vector3Value;

            foreach (GameObject root in follow.gameObject.scene.GetRootGameObjects())
            {
                if (root.TryGetComponent(out ExplorationEffects effects) &&
                    effects.TryGetBaseFieldOfView(camera, out float baseFov))
                {
                    framing.fieldOfView = baseFov;
                    break;
                }
            }

            SessionState.SetString(PendingFraming, JsonUtility.ToJson(framing));
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredEditMode)
                return;

            string pending = SessionState.GetString(PendingFraming, string.Empty);
            if (string.IsNullOrEmpty(pending))
                return;
            SessionState.EraseString(PendingFraming);

            Scene scene = SceneManager.GetSceneByPath(CemeteryGroundAuthoring.ScenePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == MainCameraName && root.TryGetComponent(out PlayerCameraFollow follow))
                    {
                        ApplyFraming(follow, JsonUtility.FromJson<Framing>(pending));
                        return;
                    }
                }
            }
            Debug.LogWarning("Could not apply the Play Mode framing because Main Camera was unavailable.");
        }

        private static void ApplyFraming(PlayerCameraFollow follow, Framing framing)
        {
            var camera = follow.GetComponent<Camera>();
            Undo.RecordObjects(new UnityEngine.Object[] { follow, camera, camera.transform }, "Keep exploration camera framing");
            using var followData = new SerializedObject(follow);
            followData.FindProperty("offset").vector3Value = framing.offset;
            followData.ApplyModifiedPropertiesWithoutUndo();
            camera.transform.localRotation = framing.rotation;
            camera.orthographic = framing.orthographic;
            camera.orthographicSize = framing.orthographicSize;
            camera.fieldOfView = framing.fieldOfView;
            follow.SnapToTarget();
            EditorSceneManager.MarkSceneDirty(follow.gameObject.scene);
        }
    }
}
