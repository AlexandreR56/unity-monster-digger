using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Threading;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Brototo.Recording.Editor
{
    [InitializeOnLoad]
    internal static class GameplayRecorderEditor
    {
        internal static RecordingSession ActiveSession { get; private set; }
        internal static string LastOutputPath => SessionState.GetString("Brototo.Recording.LastOutput", "");

        static GameplayRecorderEditor()
        {
            GameplayRecorder.StartRequested += Start;
            GameplayRecorder.StopRequested += owner =>
            {
                if (ActiveSession != null && ActiveSession.Owner == owner) Stop("Recorder disabled or scene exited");
            };
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingPlayMode) Stop("Play Mode stopped");
            };
            AssemblyReloadEvents.beforeAssemblyReload += () => Stop("Script reload");
            EditorApplication.quitting += () => Stop("Editor closed");
            SceneManager.sceneUnloaded += scene =>
            {
                if (ActiveSession != null && scene == ActiveSession.RecordedScene) Stop("Scene unloaded");
            };
        }

        private static void Start(GameplayRecorder owner)
        {
            if (ActiveSession != null)
            {
                owner.ReportStopped();
                Debug.LogWarning("[Gameplay Recorder] A recording is already running. Only one recorder can own the Game view.", owner);
                return;
            }
            var session = new RecordingSession(owner);
            ActiveSession = session;
            try { session.Begin(); }
            catch (Exception error) { Stop("Could not start", error); }
        }

        internal static void Stop(string reason, Exception error = null)
        {
            var session = ActiveSession;
            if (session == null) return;
            ActiveSession = null;
            session.Finish(reason, error);
        }

        internal static void RememberOutput(string path) => SessionState.SetString("Brototo.Recording.LastOutput", path);
    }

    internal sealed class RecordingSession
    {
        internal GameplayRecorder Owner { get; }
        internal Scene RecordedScene { get; }
        internal int FrameCount { get; private set; }
        internal string OutputPath { get; private set; }
        internal Texture2D LastFrame => texture;
        internal GameplayRecorderPointer Pointer => pointer;

        private readonly GameplayRecordingSettings options;
        private readonly int fps;
        private readonly float oldCaptureDelta;
        private readonly int oldTargetFrameRate, oldVsync;
        private readonly bool oldBackground, oldCursor;
        private readonly CursorLockMode oldLock;
        private readonly uint oldWidth, oldHeight;
        private readonly double startedAt;
        private EditorWindow gameView;
        private PropertyInfo sizeIndexProperty;
        private int oldSizeIndex;
        private FieldInfo gameTextureField;
        private MediaEncoder encoder;
        private Texture2D texture;
        private RenderTexture readback;
        private NativeArray<float> samples;
        private GameplayRecorderPointer pointer;
        private Coroutine routine;
        private bool audioStarted, finished;
        private string temporaryPath;
        private double deadline;

        internal RecordingSession(GameplayRecorder owner)
        {
            Owner = owner;
            RecordedScene = owner.gameObject.scene;
            options = owner.Settings ?? new GameplayRecordingSettings();
            fps = Mathf.Clamp(options.framesPerSecond, 15, 60);
            oldCaptureDelta = Time.captureDeltaTime;
            oldTargetFrameRate = Application.targetFrameRate;
            oldVsync = QualitySettings.vSyncCount;
            oldBackground = Application.runInBackground;
            oldCursor = Cursor.visible;
            oldLock = Cursor.lockState;
            PlayModeWindow.GetRenderingResolution(out oldWidth, out oldHeight);
            startedAt = EditorApplication.timeSinceStartup;
        }

        internal void Begin()
        {
            string folder = string.IsNullOrWhiteSpace(options.outputFolder) ? "Recordings" : options.outputFolder;
            if (!Path.IsPathRooted(folder)) folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, folder);
            Directory.CreateDirectory(folder);
            string prefix = SafeName(options.filePrefix);
            string scene = SafeName(Owner.gameObject.scene.name);
            string name = prefix + "_" + scene + "_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            OutputPath = Path.Combine(folder, name + ".mp4");
            temporaryPath = Path.Combine(folder, name + ".recording.mp4");

            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (type == null) throw new NotSupportedException("Unity Game view is unavailable.");
            gameView = EditorWindow.GetWindow(type);
            gameTextureField = type.GetField("m_RenderTexture", BindingFlags.Instance | BindingFlags.NonPublic);
            if (gameTextureField == null) throw new NotSupportedException("This Unity version exposes no Game view render texture. Gameplay Recorder targets Unity 6.");
            sizeIndexProperty = type.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            oldSizeIndex = sizeIndexProperty != null ? (int)sizeIndexProperty.GetValue(gameView) : -1;
            PlayModeWindow.SetCustomRenderingResolution(GameplayRecordingSettings.Width, GameplayRecordingSettings.Height, "Brototo recording — 1080x1920");
            gameView.Show();
            gameView.Focus();

            Time.captureDeltaTime = 1f / fps;
            Application.targetFrameRate = fps;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
            routine = Owner.StartCoroutine(Record());
        }

        private IEnumerator Record()
        {
            var endOfFrame = new WaitForEndOfFrame();
            double timeout = EditorApplication.timeSinceStartup + 5d;
            RenderTexture source = null;
            while (!finished)
            {
                yield return endOfFrame;
                if (finished) yield break;
                try { source = gameTextureField.GetValue(gameView) as RenderTexture; }
                catch (Exception error) { GameplayRecorderEditor.Stop("Game view unavailable", error); yield break; }
                if (source != null && source.width == GameplayRecordingSettings.Width && source.height == GameplayRecordingSettings.Height) break;
                if (EditorApplication.timeSinceStartup > timeout)
                {
                    GameplayRecorderEditor.Stop("Resolution timeout", new InvalidOperationException("Game view did not switch to 1080 × 1920."));
                    yield break;
                }
            }
            if (finished) yield break;
            try { InitializeEncoder(); }
            catch (Exception error) { GameplayRecorderEditor.Stop("Encoder initialization failed", error); yield break; }
            while (!finished)
            {
                yield return endOfFrame;
                if (finished) yield break;
                try
                {
                    source = gameTextureField.GetValue(gameView) as RenderTexture;
                    if (source == null || source.width != GameplayRecordingSettings.Width || source.height != GameplayRecordingSettings.Height)
                        throw new InvalidOperationException("Game view resolution changed during recording. Keep the recording view at 1080 × 1920.");
                    Capture(source);
                    PaceFrame();
                }
                catch (Exception error) { GameplayRecorderEditor.Stop("Capture interrupted", error); yield break; }
            }
        }

        private void InitializeEncoder()
        {
            texture = new Texture2D(GameplayRecordingSettings.Width, GameplayRecordingSettings.Height, TextureFormat.RGBA32, false);
            readback = new RenderTexture(GameplayRecordingSettings.Width, GameplayRecordingSettings.Height, 0, RenderTextureFormat.ARGB32);
            readback.Create();
            var video = new VideoTrackAttributes
            {
                frameRate = new MediaRational(fps), width = GameplayRecordingSettings.Width, height = GameplayRecordingSettings.Height,
                includeAlpha = false, bitRateMode = VideoBitrateMode.High
            };
            if (options.includeAudio)
            {
                var audio = new AudioTrackAttributes { sampleRate = new MediaRational(AudioSettings.outputSampleRate), channelCount = 2, language = "en" };
                encoder = new MediaEncoder(temporaryPath, video, audio);
                audioStarted = AudioRenderer.Start();
                if (!audioStarted) throw new InvalidOperationException("Unity audio capture is already in use. Stop the other recorder or disable Include Audio.");
            }
            else encoder = new MediaEncoder(temporaryPath, video);

            var root = new GameObject("[Gameplay Recorder] Pointer", typeof(RectTransform)) { hideFlags = HideFlags.DontSave };
            SceneManager.MoveGameObjectToScene(root, Owner.gameObject.scene);
            pointer = new GameplayRecorderPointer(root);
            pointer.Initialize(options, gameView);
            Owner.LateFrame += pointer.Tick;
            Owner.ReportStarted(OutputPath);
            deadline = EditorApplication.timeSinceStartup + 1d / fps;
            Debug.Log("[Gameplay Recorder] Recording 1080 × 1920 at " + fps + " fps. Stop Play Mode or leave this scene to save.\n" + OutputPath, Owner);
        }

        private void Capture(RenderTexture source)
        {
            // Read the rendered Game view, including UI, rather than the Editor window or an empty backbuffer.
            bool flip = SystemInfo.graphicsUVStartsAtTop;
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, readback, flip ? new Vector2(1f, -1f) : Vector2.one, flip ? Vector2.up : Vector2.zero);
                RenderTexture.active = readback;
                texture.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0, false);
                texture.Apply(false, false);
            }
            finally { RenderTexture.active = previous; }
            if (!encoder.AddFrame(texture)) throw new IOException("Unity could not encode a video frame.");
            FrameCount++;
            if (!audioStarted) return;
            int count = AudioRenderer.GetSampleCountForCaptureFrame() * 2;
            if (count <= 0) return;
            if (!samples.IsCreated || samples.Length != count)
            {
                if (samples.IsCreated) samples.Dispose();
                samples = new NativeArray<float>(count, Allocator.Persistent);
            }
            if (!AudioRenderer.Render(samples) || !encoder.AddSamples(samples)) throw new IOException("Unity could not encode the game audio.");
        }

        private void PaceFrame()
        {
            // captureDeltaTime fixes simulation time; cap wall time too so manual play is not sped up by a fast Editor.
            double now = EditorApplication.timeSinceStartup;
            int milliseconds = (int)((deadline - now) * 1000d);
            if (milliseconds > 0) Thread.Sleep(milliseconds);
            deadline = Math.Max(deadline + 1d / fps, EditorApplication.timeSinceStartup);
        }

        internal void Finish(string reason, Exception error)
        {
            if (finished) return;
            finished = true;
            try
            {
                if (Owner != null && routine != null) Owner.StopCoroutine(routine);
                encoder?.Dispose();
                encoder = null;
                if (FrameCount > 0 && File.Exists(temporaryPath))
                {
                    File.Move(temporaryPath, OutputPath);
                    var result = new RecordingResult
                    {
                        width = GameplayRecordingSettings.Width, height = GameplayRecordingSettings.Height,
                        frameRate = fps, frames = FrameCount, durationSeconds = FrameCount / (double)fps,
                        wallClockSeconds = EditorApplication.timeSinceStartup - startedAt, audio = audioStarted,
                        stoppedBecause = reason, error = error?.Message
                    };
                    File.WriteAllText(Path.ChangeExtension(OutputPath, ".json"), JsonUtility.ToJson(result, true));
                    GameplayRecorderEditor.RememberOutput(OutputPath);
                    Debug.Log("[Gameplay Recorder] Saved " + FrameCount + " frames: " + OutputPath);
                }
                else if (!string.IsNullOrEmpty(temporaryPath) && File.Exists(temporaryPath)) File.Delete(temporaryPath);
            }
            catch (Exception finalizationError) { Debug.LogError("[Gameplay Recorder] Could not finalize the video: " + finalizationError.Message); }
            finally
            {
                if (audioStarted) AudioRenderer.Stop();
                if (samples.IsCreated) samples.Dispose();
                if (pointer != null)
                {
                    if (Owner != null) Owner.LateFrame -= pointer.Tick;
                    pointer.Dispose();
                }
                if (readback != null)
                {
                    if (RenderTexture.active == readback) RenderTexture.active = null;
                    readback.Release();
                    UnityEngine.Object.DestroyImmediate(readback);
                }
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
                Time.captureDeltaTime = oldCaptureDelta;
                Application.targetFrameRate = oldTargetFrameRate;
                Application.runInBackground = oldBackground;
                QualitySettings.vSyncCount = oldVsync;
                Cursor.lockState = oldLock;
                Cursor.visible = oldCursor;
                if (gameView != null && oldSizeIndex >= 0 && sizeIndexProperty != null && sizeIndexProperty.CanWrite)
                    sizeIndexProperty.SetValue(gameView, oldSizeIndex);
                else if (oldWidth > 0 && oldHeight > 0)
                    PlayModeWindow.SetCustomRenderingResolution(oldWidth, oldHeight, "Previous Game view");
                if (Owner != null) Owner.ReportStopped();
            }
            if (error != null) Debug.LogError("[Gameplay Recorder] " + reason + ": " + error.Message);
        }

        private static string SafeName(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Gameplay";
            foreach (char character in Path.GetInvalidFileNameChars()) value = value.Replace(character, '_');
            return value;
        }

        [Serializable]
        private sealed class RecordingResult
        {
            public int width, height, frameRate, frames;
            public double durationSeconds, wallClockSeconds;
            public bool audio;
            public string stoppedBecause, error;
        }
    }
}
