using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Brototo.ProjectTools.Editor
{
    [Serializable]
    internal sealed class AndroidBuildRequest
    {
        public string id, build, version, scene, signingConfig;
        public bool release, batch;
    }

    [Serializable]
    internal sealed class AndroidBuildStatus
    {
        public string id, state, phase, error, warning, report, version, applicationId, unityVersion;
        public int versionCode;
        public bool release;
        public string[] scenes;
        public List<AndroidBuildArtifact> artifacts = new List<AndroidBuildArtifact>();
    }

    [Serializable]
    internal sealed class AndroidBuildArtifact
    {
        public string format, path, result, duration;
        public long bytes;
        public int errors, warnings;
    }

    /// <summary>Uses the host project's scenes, Player Settings and local signing configuration.</summary>
    internal static class AndroidPlayerBuild
    {
        [Serializable]
        private sealed class Signing
        {
            public string keystorePath, keyAlias, storePassword, keyPassword;

            public string Redact(string message)
                => message.Replace(storePassword, "[redacted]").Replace(keyPassword, "[redacted]");
        }

        internal static string Project => Directory.GetParent(Application.dataPath).FullName;
        private static string OutputRoot => Path.Combine(Project, "Builds", "Android");

        internal static void Build(AndroidBuildRequest request, AndroidBuildStatus status, Action progress)
        {
            string[] formats = GetFormats(request.build);
            bool versionRequested = !string.IsNullOrEmpty(request.version);
            if (versionRequested && !Regex.IsMatch(request.version, @"\A[0-9]+\.[0-9]+\.[0-9]+\z"))
                throw new ArgumentException("Use X.Y.Z for the public version, for example 1.2.0.");
            string[] scenes = GetScenes(request.scene);
            bool release = request.release || request.build != "apk";
            Signing signing = release ? ReadSigning(request.signingConfig) : null;
            SaveOpenScenes();

            string oldVersion = PlayerSettings.bundleVersion;
            int oldCode = PlayerSettings.Android.bundleVersionCode;
            status.applicationId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            status.unityVersion = Application.unityVersion;
            status.scenes = scenes;
            status.release = release;
            status.version = versionRequested ? request.version : oldVersion;
            status.versionCode = versionRequested ? NextVersionCode(status.applicationId, oldCode) : oldCode;

            string product = FileLabel(PlayerSettings.productName);
            string date = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string name = $"{product}-{FileLabel(status.version)}-build{status.versionCode}-{date}-{request.id.Substring(0, 8)}";
            string output = Path.Combine("Builds", "Android", name).Replace('\\', '/');
            Directory.CreateDirectory(Path.Combine(Project, output));
            status.report = output + "/build-report.json";

            bool oldBundle = EditorUserBuildSettings.buildAppBundle;
            bool oldExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            bool oldDevelopment = EditorUserBuildSettings.development;
            bool oldProfiler = EditorUserBuildSettings.connectProfiler;
            bool oldDebugging = EditorUserBuildSettings.allowDebugging;
            bool oldCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            string oldKeystore = PlayerSettings.Android.keystoreName;
            string oldAlias = PlayerSettings.Android.keyaliasName;
            string oldStorePassword = PlayerSettings.Android.keystorePass;
            string oldKeyPassword = PlayerSettings.Android.keyaliasPass;
            bool completed = false;
            try
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                EditorUserBuildSettings.development = false;
                EditorUserBuildSettings.connectProfiler = false;
                EditorUserBuildSettings.allowDebugging = false;
                PlayerSettings.Android.useCustomKeystore = release;
                if (signing != null)
                {
                    PlayerSettings.Android.keystoreName = signing.keystorePath;
                    PlayerSettings.Android.keyaliasName = signing.keyAlias;
                    PlayerSettings.Android.keystorePass = signing.storePassword;
                    PlayerSettings.Android.keyaliasPass = signing.keyPassword;
                }
                if (versionRequested)
                {
                    PlayerSettings.bundleVersion = status.version;
                    PlayerSettings.Android.bundleVersionCode = status.versionCode;
                }

                foreach (string format in formats)
                {
                    status.phase = "Building " + format.ToUpperInvariant();
                    progress();
                    string relativePath = $"{output}/{product}-{FileLabel(status.version)}.{format}";
                    BuildArtifact(format, relativePath, scenes, status);
                }
                completed = true;
            }
            catch (Exception error) when (signing != null)
            {
                throw new BuildFailedException(signing.Redact(error.Message));
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = oldBundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = oldExport;
                EditorUserBuildSettings.development = oldDevelopment;
                EditorUserBuildSettings.connectProfiler = oldProfiler;
                EditorUserBuildSettings.allowDebugging = oldDebugging;
                PlayerSettings.Android.useCustomKeystore = oldCustomKeystore;
                PlayerSettings.Android.keystoreName = oldKeystore;
                PlayerSettings.Android.keyaliasName = oldAlias;
                PlayerSettings.Android.keystorePass = oldStorePassword;
                PlayerSettings.Android.keyaliasPass = oldKeyPassword;
                if (versionRequested && !completed)
                {
                    PlayerSettings.bundleVersion = oldVersion;
                    PlayerSettings.Android.bundleVersionCode = oldCode;
                }
                AssetDatabase.SaveAssets();
            }
        }

        private static void BuildArtifact(string format, string path, string[] scenes, AndroidBuildStatus status)
        {
            EditorUserBuildSettings.buildAppBundle = format == "aab";
            string output = Path.Combine(Project, path);
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });
            var summary = report.summary;
            var artifact = new AndroidBuildArtifact
            {
                format = format,
                path = path,
                result = summary.result.ToString(),
                bytes = File.Exists(output) ? new FileInfo(output).Length : 0,
                duration = summary.totalTime.ToString("c", CultureInfo.InvariantCulture),
                errors = summary.totalErrors,
                warnings = summary.totalWarnings
            };
            status.artifacts.Add(artifact);
            if (summary.result != BuildResult.Succeeded || artifact.bytes == 0)
                throw new BuildFailedException($"{format.ToUpperInvariant()} build {artifact.result}. See the Unity log.");
        }

        private static string[] GetFormats(string build)
        {
            switch (build)
            {
                case "apk": return new[] { "apk" };
                case "aab": return new[] { "aab" };
                case "both": return new[] { "apk", "aab" };
                default: throw new ArgumentException("Select apk, aab or both.");
            }
        }

        private static string[] GetScenes(string scene)
        {
            if (string.IsNullOrEmpty(scene))
            {
                var enabled = EditorBuildSettings.scenes.Where(entry => entry.enabled).Select(entry => entry.path).ToArray();
                if (enabled.Length == 0)
                    throw new BuildFailedException("Enable a scene in Unity's build scene list first.");
                return enabled;
            }
            if (!scene.StartsWith("Assets/", StringComparison.Ordinal) || AssetDatabase.LoadAssetAtPath<SceneAsset>(scene) == null)
                throw new ArgumentException("Select an existing Assets/... scene.");
            return new[] { scene };
        }

        private static Signing ReadSigning(string config)
        {
            if (string.IsNullOrEmpty(config) || !File.Exists(config))
                throw new BuildFailedException("Missing local signing file. See the Brototo README.");
            Signing signing;
            try { signing = JsonUtility.FromJson<Signing>(File.ReadAllText(config)); }
            catch (Exception error) when (error is IOException || error is ArgumentException || error is UnauthorizedAccessException)
            {
                throw new BuildFailedException("Cannot read the project's local signing JSON.");
            }
            if (signing == null || string.IsNullOrEmpty(signing.keystorePath) || string.IsNullOrEmpty(signing.keyAlias)
                || string.IsNullOrEmpty(signing.storePassword) || string.IsNullOrEmpty(signing.keyPassword))
                throw new BuildFailedException("Signing JSON needs keystorePath, keyAlias, storePassword and keyPassword.");
            signing.keystorePath = Path.GetFullPath(Path.Combine(Project, signing.keystorePath));
            if (!File.Exists(signing.keystorePath))
                throw new BuildFailedException("The configured publication keystore could not be found.");
            return signing;
        }

        private static int NextVersionCode(string applicationId, int latest)
        {
            if (Directory.Exists(OutputRoot))
            {
                foreach (string path in Directory.EnumerateFiles(OutputRoot, "build-report.json", SearchOption.AllDirectories))
                {
                    var previous = JsonUtility.FromJson<AndroidBuildStatus>(File.ReadAllText(path));
                    if (previous?.state == "Succeeded" && previous.applicationId == applicationId)
                        latest = Math.Max(latest, previous.versionCode);
                }
            }
            return checked(latest + 1);
        }

        private static void SaveOpenScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isDirty) continue;
                if (string.IsNullOrEmpty(scene.path))
                    throw new BuildFailedException("Save or close the unnamed scene before building.");
                if (!EditorSceneManager.SaveScene(scene))
                    throw new BuildFailedException("Could not save the open scene " + scene.path);
            }
        }

        private static string FileLabel(string value)
        {
            string safe = Regex.Replace(value ?? "", @"[^A-Za-z0-9._-]+", "-").Trim('.', '-');
            return safe.Length == 0 ? "Unity" : safe;
        }
    }
}
