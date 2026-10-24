#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Editor utility for exporting the Poetix SDK package as a standalone .unitypackage
    /// for distribution on the Unity Asset Store and GitHub Releases.
    /// </summary>
    public static class PackageExporter
    {
        private const string DefaultPackageFileName = "Poetix-v1.1.0.unitypackage";

        /// <summary>
        /// Prompts the user with a save file dialog and exports the complete Poetix package.
        /// </summary>
        public static void ExportReleasePackage()
        {
            string defaultPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), DefaultPackageFileName);
            string outputPath = EditorUtility.SaveFilePanel(
                "Export Poetix Release Package",
                Path.GetDirectoryName(defaultPath),
                DefaultPackageFileName,
                "unitypackage");

            if (string.IsNullOrEmpty(outputPath))
            {
                return;
            }

            bool success = PerformExport(outputPath);
            if (success)
            {
                EditorUtility.DisplayDialog(
                    "Export Successful",
                    $"Poetix SDK package exported successfully to:\n{outputPath}",
                    "OK");
            }
            else
            {
                EditorUtility.DisplayDialog(
                    "Export Failed",
                    "Failed to export Poetix SDK package. Check the Unity Console for details.",
                    "OK");
            }
        }

        /// <summary>
        /// Headless command-line entry point for automated CI/CD builds:
        /// Unity.exe -batchmode -quit -projectPath &lt;path&gt; -executeMethod PoetixSDK.Editor.PackageExporter.ExportCommandLine
        /// </summary>
        public static void ExportCommandLine()
        {
            string outputDir = Path.Combine(Directory.GetCurrentDirectory(), "Releases");
            if (!Directory.Exists(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            string outputPath = Path.Combine(outputDir, DefaultPackageFileName);
            Debug.Log($"[Poetix.PackageExporter] Starting automated export to: {outputPath}");

            bool success = PerformExport(outputPath);
            if (success)
            {
                Debug.Log($"[Poetix.PackageExporter] Automated export completed successfully: {outputPath}");
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError("[Poetix.PackageExporter] Automated export failed.");
                EditorApplication.Exit(1);
            }
        }

        private static bool PerformExport(string outputPath)
        {
            try
            {
                string? packageRoot = ResolvePackageRoot();
                if (string.IsNullOrEmpty(packageRoot))
                {
                    Debug.LogError("[Poetix.PackageExporter] Could not resolve Poetix package root directory in project.");
                    return false;
                }

                Debug.Log($"[Poetix.PackageExporter] Resolved package root: {packageRoot}");

                string[] assetPaths = CollectExportAssets(packageRoot!);
                if (assetPaths == null || assetPaths.Length == 0)
                {
                    Debug.LogError($"[Poetix.PackageExporter] No assets found to export under: {packageRoot}");
                    return false;
                }

                Debug.Log($"[Poetix.PackageExporter] Exporting {assetPaths.Length} assets into {outputPath}...");

#pragma warning disable CS0618 // Deprecated in Unity 6.6; still the only export API on older versions
                AssetDatabase.ExportPackage(
                    assetPaths,
                    outputPath,
                    ExportPackageOptions.Default);
#pragma warning restore CS0618

                return File.Exists(outputPath);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                return false;
            }
        }

        private static string? ResolvePackageRoot()
        {
            // 1. Standard UPM package path in project
            if (Directory.Exists("Packages/com.poetix.sdk"))
            {
                return "Packages/com.poetix.sdk";
            }

            // 2. Standard Assets folder path
            if (AssetDatabase.IsValidFolder("Assets/Poetix"))
            {
                return "Assets/Poetix";
            }

            // 3. Locate via Poetix.Editor.asmdef
            string[] asmdefs = AssetDatabase.FindAssets("Poetix.Editor t:asmdef");
            foreach (string guid in asmdefs)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.EndsWith("Poetix.Editor.asmdef", StringComparison.OrdinalIgnoreCase))
                {
                    string editorDir = Path.GetDirectoryName(path).Replace('\\', '/');
                    string packageRoot = Path.GetDirectoryName(editorDir).Replace('\\', '/');
                    return packageRoot;
                }
            }

            return null;
        }

        private static string[] CollectExportAssets(string packageRoot)
        {
            string[] allGuids = AssetDatabase.FindAssets("", new[] { packageRoot });
            var assetPaths = new List<string>();

            foreach (string guid in allGuids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(assetPath))
                {
                    continue;
                }

                // Ignore tests, test artifacts, and temp build artifacts
                if (assetPath.Contains("/Tests~") ||
                    assetPath.Contains("/.artifacts") ||
                    assetPath.Contains("/obj/") ||
                    assetPath.Contains("/bin/"))
                {
                    continue;
                }

                assetPaths.Add(assetPath);
            }

            return assetPaths.Distinct().OrderBy(p => p).ToArray();
        }
    }
}
#endif
