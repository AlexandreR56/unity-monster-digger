using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Brototo.ProjectTools.Editor
{
    /// <summary>Processes explicit CLI requests in the open editor or Unity batch mode.</summary>
    [InitializeOnLoad]
    public static class AndroidBuildAutomation
    {
        private static string Folder => Path.Combine(AndroidPlayerBuild.Project, "Library", "BrototoAndroidBuild");
        private static string Queue => Path.Combine(Folder, "request.json");
        private static double nextPoll;

        static AndroidBuildAutomation() => EditorApplication.update += Poll;

        private static void Poll()
        {
            if (Application.isBatchMode || EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(Queue)) return;
            Execute();
        }

        public static void RunBatch()
        {
            if (!Execute()) EditorApplication.Exit(1);
        }

        private static bool Execute()
        {
            var request = ReadRequest();
            if (request == null) return false;

            var status = new AndroidBuildStatus { id = request.id, state = "Running", phase = "Preparing Android build" };
            try
            {
                if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Install Android Build Support for this Unity version.");
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    status.phase = "Stopping Play Mode";
                    Write(status);
                    EditorApplication.isPlaying = false;
                    return true;
                }
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                {
                    if (Application.isBatchMode)
                        throw new InvalidOperationException("Start Unity batch mode with Android as the build target.");
                    status.phase = "Switching to Android";
                    Write(status);
                    if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                        throw new InvalidOperationException("Unity could not activate Android.");
                    return true; // The request remains queued across the assembly reload.
                }
                File.Delete(Queue);
                Write(status);
                AndroidPlayerBuild.Build(request, status, () => Write(status));
                status.state = "Succeeded";
                status.phase = "Completed";
            }
            catch (Exception error)
            {
                File.Delete(Queue);
                status.state = "Failed";
                status.phase = "Failed";
                status.error = error.Message;
                Debug.LogError("[Brototo Android] " + status.error);
            }

            try
            {
                if (!string.IsNullOrEmpty(status.report))
                    WriteJson(Path.Combine(AndroidPlayerBuild.Project, status.report), status);
            }
            catch (IOException error)
            {
                status.warning = "Could not write the build report. " + error.Message;
            }
            catch (UnauthorizedAccessException error)
            {
                status.warning = "Could not write the build report. " + error.Message;
            }
            Write(status);
            return status.state == "Succeeded";
        }

        private static AndroidBuildRequest ReadRequest()
        {
            string owner = Path.Combine(Folder, "active", "owner.json");
            if (!File.Exists(Queue) || !File.Exists(owner)) return null;
            try
            {
                var request = JsonUtility.FromJson<AndroidBuildRequest>(File.ReadAllText(Queue));
                var reservation = JsonUtility.FromJson<AndroidBuildRequest>(File.ReadAllText(owner));
                if (request != null && request.batch == Application.isBatchMode
                    && reservation?.id == request.id && Guid.TryParseExact(request.id, "N", out _))
                    return request;
            }
            catch (Exception error) when (error is IOException || error is ArgumentException)
            {
                Debug.LogError("[Brototo Android] Cannot read the build request.");
            }
            return null;
        }

        private static void Write(AndroidBuildStatus status)
            => WriteJson(Path.Combine(Folder, status.id + ".json"), status);

        private static void WriteJson(string path, AndroidBuildStatus status)
        {
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(status, true));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
    }
}
