using System;
using UnityEngine;

namespace Brototo.Recording
{
    /// <summary>Scene-owned entry point. The encoder and pointer live entirely in the Editor folder.</summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(32000)]
    [AddComponentMenu("Brototo/Gameplay Recorder")]
    public sealed class GameplayRecorder : MonoBehaviour
    {
        [SerializeField] private bool recordOnPlay = true;
        [SerializeField] private GameplayRecordingSettings settings = new GameplayRecordingSettings();

        public bool RecordOnPlay => recordOnPlay;
        public GameplayRecordingSettings Settings => settings;
        public bool IsRecording { get; private set; }
        public string OutputPath { get; private set; }

#if UNITY_EDITOR
        public static event Action<GameplayRecorder> StartRequested;
        public static event Action<GameplayRecorder> StopRequested;
        public event Action LateFrame;
        private bool requested;

        private void Start()
        {
            if (recordOnPlay) StartRecording();
        }

        private void OnDisable() => StopRecording();
        private void OnDestroy() => StopRecording();
        private void LateUpdate() => LateFrame?.Invoke();

        /// <summary>Attach to the owner's scene so disabling it or unloading its scene closes the file.</summary>
        public static GameplayRecorder Begin(Component owner, GameplayRecordingSettings options = null)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            var recorder = owner.GetComponent<GameplayRecorder>();
            if (recorder == null) recorder = owner.gameObject.AddComponent<GameplayRecorder>();
            if (!recorder.requested)
            {
                recorder.recordOnPlay = false;
                recorder.settings = options ?? new GameplayRecordingSettings();
                recorder.StartRecording();
            }
            return recorder;
        }

        public void StartRecording()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || requested) return;
            requested = true;
            if (StartRequested != null) StartRequested(this);
            else
            {
                requested = false;
                Debug.LogError("[Gameplay Recorder] Import the module's Editor folder to enable recording.", this);
            }
        }

        public void StopRecording()
        {
            if (!requested) return;
            requested = false;
            StopRequested?.Invoke(this);
        }

        // Called by the Editor backend; no Editor assembly is referenced by this component.
        public void ReportStarted(string outputPath)
        {
            OutputPath = outputPath;
            IsRecording = true;
        }

        public void ReportStopped()
        {
            requested = false;
            IsRecording = false;
        }
#endif
    }
}
