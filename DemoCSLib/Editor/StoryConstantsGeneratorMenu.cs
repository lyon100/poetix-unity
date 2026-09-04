using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using DialogueSystem;
using DialogueSystem.Core;

namespace DialogueSystem.Editor
{
    public static class StoryConstantsGeneratorMenu
    {
        [MenuItem("Tools/Dialogue System/Generate Story Constants", false, 100)]
        public static void GenerateAllStoryConstants()
        {
            string[] storyGuids = AssetDatabase.FindAssets("t:DialogueAsset");
            string[] storyFilePaths = Directory.GetFiles(Application.dataPath, "*.story", SearchOption.AllDirectories);

            if (storyGuids.Length == 0 && storyFilePaths.Length == 0)
            {
                EditorUtility.DisplayDialog("Story Constants Generator", "No .story files or DialogueAsset objects found in project.", "OK");
                return;
            }

            int generatedCount = 0;

            // Generate for .story files on disk
            foreach (string filePath in storyFilePaths)
            {
                try
                {
                    string json = File.ReadAllText(filePath);
                    var story = JsonParser.ParseStory(json);

                    string fileName = Path.GetFileNameWithoutExtension(filePath);
                    string targetFolder = DetermineGeneratedFolder();
                    string targetFile = Path.Combine(targetFolder, "StoryConstants.cs");

                    var options = new StoryConstantsGeneratorOptions
                    {
                        Namespace = "DialogueSystem.Generated",
                        ClassPrefix = "Story"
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

            // Fallback: If no loose .story files were found, inspect DialogueAsset objects
            if (storyFilePaths.Length == 0 && storyGuids.Length > 0)
            {
                foreach (string guid in storyGuids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(assetPath);
                    if (asset != null && !string.IsNullOrEmpty(asset.JsonPayload))
                    {
                        try
                        {
                            var story = JsonParser.ParseStory(asset.JsonPayload);
                            string targetFolder = DetermineGeneratedFolder();
                            string targetFile = Path.Combine(targetFolder, "StoryConstants.cs");

                            var options = new StoryConstantsGeneratorOptions
                            {
                                Namespace = "DialogueSystem.Generated",
                                ClassPrefix = "Story"
                            };

                            string code = StoryConstantsGenerator.GenerateSource(story, options);
                            File.WriteAllText(targetFile, code);
                            generatedCount++;
                            Debug.Log($"[StoryConstantsGenerator] Generated story constants for '{asset.name}' from asset: {assetPath}");
                            break;
                        }
                        catch (Exception ex)
                        {
                            Debug.LogError($"[StoryConstantsGenerator] Failed to generate constants from DialogueAsset '{assetPath}': {ex.Message}");
                        }
                    }
                }
            }

            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Story Constants Generator", $"Successfully generated constants from {generatedCount} story file(s).", "OK");
        }

        [MenuItem("Assets/Dialogue System/Generate Story Constants", false, 20)]
        public static void GenerateForSelectedAsset()
        {
            var selected = Selection.activeObject;
            if (selected == null) return;

            string assetPath = AssetDatabase.GetAssetPath(selected);
            string json = null;

            if (selected is DialogueAsset dialogueAsset)
            {
                json = dialogueAsset.JsonPayload;
            }
            else if (assetPath.EndsWith(".story", StringComparison.OrdinalIgnoreCase))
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
                var story = JsonParser.ParseStory(json);
                string targetFolder = DetermineGeneratedFolder();
                string targetFile = Path.Combine(targetFolder, "StoryConstants.cs");

                var options = new StoryConstantsGeneratorOptions
                {
                    Namespace = "DialogueSystem.Generated",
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

        [MenuItem("Assets/Dialogue System/Generate Story Constants", true)]
        public static bool ValidateGenerateForSelectedAsset()
        {
            var selected = Selection.activeObject;
            if (selected == null) return false;
            if (selected is DialogueAsset) return true;

            string assetPath = AssetDatabase.GetAssetPath(selected);
            return !string.IsNullOrEmpty(assetPath) && assetPath.EndsWith(".story", StringComparison.OrdinalIgnoreCase);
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
