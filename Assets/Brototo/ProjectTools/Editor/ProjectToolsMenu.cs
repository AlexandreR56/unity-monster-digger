using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Brototo.ProjectTools.Editor
{
    public static class ProjectToolsMenu
    {
        private const string Root = "Assets/Brototo/ProjectTools";
        private const string Recorder = "Assets/Brototo/GameplayRecorder";
        private const string ByteBrew = "Assets/ByteBrewSDK";

        [MenuItem("Tools/Brototo/Project Tools/Open README")]
        public static void OpenReadme()
        {
            var readme = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(Root + "/README.md");
            if (readme != null) AssetDatabase.OpenAsset(readme);
        }

        [MenuItem("Tools/Brototo/Project Tools/Configure ByteBrew")]
        public static void ConfigureByteBrew() => ByteBrewSettingsUtility.SelectSettings();

        [MenuItem("Tools/Brototo/Project Tools/Export Unity package")]
        public static void ExportPackage()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before exporting Project Tools.");
            string[] roots = { Root, Recorder, ByteBrew };
            if (!roots.All(AssetDatabase.IsValidFolder))
                throw new InvalidOperationException("Import Brototo Project Tools, Gameplay Recorder and ByteBrew before exporting.");
            const string output = "art-exports/packages/Brototo.ProjectTools.unitypackage";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            // Older ByteBrew imports may still have credentials below the SDK root.
            string[] paths = AssetDatabase.GetAllAssetPaths()
                .Where(path => roots.Any(root => IsInFolder(path, root)) &&
                    !IsInFolder(path, ByteBrew + "/Resources") &&
                    !Path.GetFileName(path).Equals("ByteBrewSettings.asset", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            AssetDatabase.ExportPackage(paths, output, ExportPackageOptions.Default);
            Debug.Log("[Brototo Project Tools] Exported: " + Path.GetFullPath(output));
        }

        private static bool IsInFolder(string path, string folder) =>
            path.Equals(folder, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);
    }
}
