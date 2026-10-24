using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using PoetixSDK;
using PoetixSDK.Core;

namespace PoetixSDK.Editor
{
    public static class StoryConstantsGeneratorMenu
    {
        [MenuItem("Tools/Poetix/Generate Story Constants", false, 40)]
        public static void GenerateAllStoryConstants()
        {
            string[] storyGuids = AssetDatabase.FindAssets("t:StoryAsset");
            string[] storyFilePaths = Directory.GetFiles(Application.dataPath, "*.poetix", SearchOption.AllDirectories);

            if (storyGuids.Length == 0 && storyFilePaths.Length == 0)
            {
                EditorUtility.DisplayDialog("Story Constants Generator", "No .poetix files or StoryAsset objects found in project.", "OK");
                return;
            }

            int generatedCount = 0;

            // Generate for .poetix files on disk
            bool multipleFiles = storyFilePaths.Length > 1;
            foreach (string filePath in storyFilePaths)
            {
                try
                {
                    string json = File.ReadAllText(filePath);
                    var story = JsonParser.ParseStory(json);

                    string fileName = Path.GetFileNameWithoutExtension(filePath);
                    string targetFolder = DetermineGeneratedFolder();
                    string targetFile = multipleFiles
                        ? Path.Combine(targetFolder, $"{StoryConstantsGenerator.SanitizeIdentifier(fileName)}StoryConstants.cs")
                        : Path.Combine(targetFolder, "StoryConstants.cs");

                    var options = new StoryConstantsGeneratorOptions
                    {
                        Namespace = "PoetixSDK.Generated",
                        ClassPrefix = multipleFiles ? StoryConstantsGenerator.SanitizeIdentifier(fileName) : "Story"
                    };

                    string code = StoryConstantsGenerator.GenerateSource(story, options);
                    File.WriteAllText(targetFile, code);
                    generatedCount++;

                    string relativePath = "Assets" + targetFile.Substring(Application.dataPath.Length).Replace('\\', '/');
                    Debug.Log($"[StoryConstantsGenerator] Generated story constants for '{fileName}' at: {relativePath}");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[StoryConstantsGenerator] Failed to generate constants for {filePath}: {ex.Message}");
                }
            }

            // Fallback: If no loose .poetix files were found, inspect StoryAsset objects
            if (storyFilePaths.Length == 0 && storyGuids.Length > 0)
            {
                bool multipleAssets = storyGuids.Length > 1;
                foreach (string guid in storyGuids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    var asset = AssetDatabase.LoadAssetAtPath<StoryAsset>(assetPath);
                    if (asset != null && !string.IsNullOrEmpty(asset.JsonPayload))
                    {
                        try
                        {
                            var story = JsonParser.ParseStory(asset.JsonPayload);
                            string targetFolder = DetermineGeneratedFolder();
                            string targetFile = multipleAssets
                                ? Path.Combine(targetFolder, $"{StoryConstantsGenerator.SanitizeIdentifier(asset.name)}StoryConstants.cs")
                                : Path.Combine(targetFolder, "StoryConstants.cs");

                            var options = new StoryConstantsGeneratorOptions
                            {
                                Namespace = "PoetixSDK.Generated",
                                ClassPrefix = multipleAssets ? StoryConstantsGenerator.SanitizeIdentifier(asset.name) : "Story"
                            };

                            string code = StoryConstantsGenerator.GenerateSource(story, options);
                            File.WriteAllText(targetFile, code);
                            generatedCount++;
                            Debug.Log($"[StoryConstantsGenerator] Generated story constants for '{asset.name}' from asset: {assetPath}");
                            if (!multipleAssets) break;
                        }
                        catch (Exception ex)
                        {
                            Debug.LogError($"[StoryConstantsGenerator] Failed to generate constants from StoryAsset '{assetPath}': {ex.Message}");
                        }
                    }
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Story Constants Generator", $"Successfully generated constants from {generatedCount} story file(s).", "OK");
        }

        [MenuItem("Assets/Poetix/Generate Story Constants", false, 20)]
        public static void GenerateForSelectedAsset()
        {
            var selected = Selection.activeObject;
            if (selected == null) return;

            string assetPath = AssetDatabase.GetAssetPath(selected);
            string? json = null;

            if (selected is StoryAsset dialogueAsset)
            {
                json = dialogueAsset.JsonPayload;
            }
            else if (assetPath.EndsWith(".poetix", StringComparison.OrdinalIgnoreCase))
            {
                json = File.ReadAllText(assetPath);
            }

            if (string.IsNullOrEmpty(json))
            {
                EditorUtility.DisplayDialog("Story Constants Generator", "Selected asset is not a valid dialogue story.", "OK");
                return;
            }

            try
            {
                var story = JsonParser.ParseStory(json!);
                string targetFolder = DetermineGeneratedFolder();
                string targetFile = Path.Combine(targetFolder, "StoryConstants.cs");

                var options = new StoryConstantsGeneratorOptions
                {
                    Namespace = "PoetixSDK.Generated",
                    ClassPrefix = "Story"
                };

                string code = StoryConstantsGenerator.GenerateSource(story, options);
                File.WriteAllText(targetFile, code);
                AssetDatabase.Refresh();

                string relativePath = "Assets" + targetFile.Substring(Application.dataPath.Length).Replace('\\', '/');
                Debug.Log($"[StoryConstantsGenerator] Generated constants at: {relativePath}");
                EditorUtility.DisplayDialog("Story Constants Generator", $"Successfully generated {relativePath}", "OK");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StoryConstantsGenerator] Generation failed: {ex.Message}");
                EditorUtility.DisplayDialog("Story Constants Generator", $"Error: {ex.Message}", "OK");
            }
        }

        [MenuItem("Assets/Poetix/Generate Story Constants", true)]
        public static bool ValidateGenerateForSelectedAsset()
        {
            var selected = Selection.activeObject;
            if (selected == null) return false;
            if (selected is StoryAsset) return true;

            string assetPath = AssetDatabase.GetAssetPath(selected);
            return !string.IsNullOrEmpty(assetPath) && assetPath.EndsWith(".poetix", StringComparison.OrdinalIgnoreCase);
        }

        private static string DetermineGeneratedFolder()
        {
            string scriptsGenerated = Path.Combine(Application.dataPath, "Scripts", "Generated");
            if (Directory.Exists(scriptsGenerated)) return scriptsGenerated;

            string assetsGenerated = Path.Combine(Application.dataPath, "Generated");
            if (Directory.Exists(assetsGenerated)) return assetsGenerated;

            // Default to Assets/Scripts/Generated
            Directory.CreateDirectory(scriptsGenerated);
            return scriptsGenerated;
        }
    }
}
