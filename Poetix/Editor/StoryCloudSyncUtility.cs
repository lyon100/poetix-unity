#if UNITY_EDITOR
#nullable enable

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using Poetix.Core;

namespace Poetix.Editor
{
    /// <summary>
    /// Configuration options for syncing story data from a remote URL.
    /// </summary>
    public class StoryCloudSyncOptions
    {
        /// <summary>Target project directory to save the imported .story asset (e.g., Assets/Stories).</summary>
        public string TargetFolderPath { get; set; } = "Assets/Stories";

        /// <summary>Optional filename override (e.g. MyStory). If blank, inferred from Story title or URL.</summary>
        public string? StoryFileName { get; set; }

        /// <summary>Whether to automatically generate type-safe C# constants after saving.</summary>
        public bool AutoGenerateConstants { get; set; } = true;

        /// <summary>Whether to validate the story graph before saving.</summary>
        public bool ValidateStory { get; set; } = true;

        /// <summary>Whether to overwrite an existing .story asset if one already exists at the target path.</summary>
        public bool OverwriteExisting { get; set; } = true;
    }

    /// <summary>
    /// Detailed diagnostic result returned by cloud sync operations.
    /// </summary>
    public class StoryCloudSyncResult
    {
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public string? DownloadedJson { get; set; }
        public Story? ParsedStory { get; set; }
        public ValidationReport? ValidationReport { get; set; }
        public string? SavedFilePath { get; set; }
        public DialogueAsset? DialogueAsset { get; set; }
        public string? ConstantsFilePath { get; set; }

        public int BeatCount => ParsedStory?.Beats?.Count ?? 0;
        public int CharacterCount => ParsedStory?.Characters?.Count ?? 0;
        public int VariableCount => ParsedStory?.Blackboard?.Count ?? 0;
    }

    /// <summary>
    /// Editor utility for downloading, validating, saving, and compiling Poetix stories
    /// hosted on remote web authoring services, CMS endpoints, or Git repositories.
    /// </summary>
    public static class StoryCloudSyncUtility
    {
        private const int RequestTimeoutSeconds = 20;

        /// <summary>
        /// Asynchronously downloads a story JSON payload from a cloud URL or raw export endpoint,
        /// parses and validates it, writes it to disk as a .story asset, and triggers Unity re-import.
        /// </summary>
        public static async System.Threading.Tasks.Task<StoryCloudSyncResult> SyncFromUrlAsync(string url, StoryCloudSyncOptions? options = null)
        {
            options ??= new StoryCloudSyncOptions();

            if (string.IsNullOrWhiteSpace(url))
            {
                return new StoryCloudSyncResult
                {
                    Success = false,
                    ErrorMessage = "URL cannot be empty."
                };
            }

            url = url.Trim();

            // 1. Download payload
            string json;
            try
            {
                EditorUtility.DisplayProgressBar("Poetix Cloud Sync", $"Fetching {url}...", 0.3f);

                string localPath = url.StartsWith("file://", StringComparison.OrdinalIgnoreCase)
                    ? new Uri(url).LocalPath
                    : url;

                if (File.Exists(localPath))
                {
                    json = File.ReadAllText(localPath);
                }
                else
                {
                    using var client = new System.Net.Http.HttpClient();
                    client.Timeout = TimeSpan.FromSeconds(RequestTimeoutSeconds);
                    client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Poetix-StorySync-Unity");

                    var response = await client.GetAsync(url);
                    if (!response.IsSuccessStatusCode)
                    {
                        return new StoryCloudSyncResult
                        {
                            Success = false,
                            ErrorMessage = $"HTTP request failed with status {(int)response.StatusCode} ({response.ReasonPhrase})"
                        };
                    }
                    json = await response.Content.ReadAsStringAsync();
                }

                if (string.IsNullOrWhiteSpace(json))
                {
                    return new StoryCloudSyncResult
                    {
                        Success = false,
                        ErrorMessage = "Downloaded response body was empty."
                    };
                }
            }
            catch (Exception ex)
            {
                return new StoryCloudSyncResult
                {
                    Success = false,
                    ErrorMessage = $"Download exception: {ex.Message}"
                };
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            // 2. Parse and Validate
            Story story;
            try
            {
                story = JsonParser.ParseStory(json);
            }
            catch (Exception ex)
            {
                return new StoryCloudSyncResult
                {
                    Success = false,
                    DownloadedJson = json,
                    ErrorMessage = $"Story JSON parsing error: {ex.Message}"
                };
            }

            ValidationReport? report = null;
            if (options.ValidateStory)
            {
                report = StoryValidator.Validate(story);
                if (!report.IsValid)
                {
                    string errors = string.Join("; ", report.Errors);
                    return new StoryCloudSyncResult
                    {
                        Success = false,
                        DownloadedJson = json,
                        ParsedStory = story,
                        ValidationReport = report,
                        ErrorMessage = $"Story graph validation failed with {report.Errors.Count} error(s): {errors}"
                    };
                }
            }

            // 3. Determine target filename and folder
            string targetFolder = string.IsNullOrWhiteSpace(options.TargetFolderPath) ? "Assets/Stories" : options.TargetFolderPath;
            if (!Directory.Exists(targetFolder))
            {
                Directory.CreateDirectory(targetFolder);
            }

            string fileName = options.StoryFileName ?? string.Empty;
            if (string.IsNullOrWhiteSpace(fileName))
            {
                if (!string.IsNullOrWhiteSpace(story.Title))
                {
                    fileName = StoryConstantsGenerator.SanitizeIdentifier(story.Title);
                }
                else
                {
                    try
                    {
                        var uri = new Uri(url);
                        string leaf = Path.GetFileNameWithoutExtension(uri.LocalPath);
                        fileName = !string.IsNullOrWhiteSpace(leaf) ? StoryConstantsGenerator.SanitizeIdentifier(leaf) : "SyncedStory";
                    }
                    catch
                    {
                        fileName = "SyncedStory";
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(fileName))
            {
                fileName = "SyncedStory.story";
            }
            else if (!fileName.EndsWith(".story", StringComparison.OrdinalIgnoreCase))
            {
                fileName += ".story";
            }

            string fullFilePath = Path.Combine(targetFolder, fileName).Replace('\\', '/');
            if (File.Exists(fullFilePath) && !options.OverwriteExisting)
            {
                return new StoryCloudSyncResult
                {
                    Success = false,
                    ErrorMessage = $"File already exists at {fullFilePath} and OverwriteExisting is false.",
                    DownloadedJson = json,
                    ParsedStory = story,
                    ValidationReport = report
                };
            }

            // 4. Save to disk and import asset
            try
            {
                File.WriteAllText(fullFilePath, json);
                AssetDatabase.ImportAsset(fullFilePath, ImportAssetOptions.ForceUpdate);
                AssetDatabase.Refresh();
            }
            catch (Exception ex)
            {
                return new StoryCloudSyncResult
                {
                    Success = false,
                    ErrorMessage = $"Failed to write or import file '{fullFilePath}': {ex.Message}",
                    DownloadedJson = json,
                    ParsedStory = story,
                    ValidationReport = report
                };
            }

            var importedAsset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(fullFilePath);

            // 5. Auto-generate constants if requested
            string? constantsPath = null;
            if (options.AutoGenerateConstants)
            {
                constantsPath = GenerateConstantsForStory(story, Path.GetFileNameWithoutExtension(fileName));
            }

            return new StoryCloudSyncResult
            {
                Success = true,
                DownloadedJson = json,
                ParsedStory = story,
                ValidationReport = report,
                SavedFilePath = fullFilePath,
                DialogueAsset = importedAsset,
                ConstantsFilePath = constantsPath
            };
        }

        /// <summary>
        /// Synchronously downloads a story JSON payload from a cloud URL or raw export endpoint.
        /// </summary>
        public static StoryCloudSyncResult SyncFromUrl(string url, StoryCloudSyncOptions? options = null)
        {
            return SyncFromUrlAsync(url, options).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Asynchronously syncs directly into an existing DialogueAsset (.story file) located in the project.
        /// </summary>
        public static async System.Threading.Tasks.Task<StoryCloudSyncResult> SyncToAssetAsync(string url, DialogueAsset existingAsset, bool autoGenerateConstants = true)
        {
            if (existingAsset == null)
            {
                return new StoryCloudSyncResult { Success = false, ErrorMessage = "DialogueAsset reference cannot be null." };
            }

            string assetPath = AssetDatabase.GetAssetPath(existingAsset);
            if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".story", StringComparison.OrdinalIgnoreCase))
            {
                return new StoryCloudSyncResult { Success = false, ErrorMessage = $"Asset '{existingAsset.name}' is not backed by a .story file on disk ({assetPath})." };
            }

            string folder = Path.GetDirectoryName(assetPath)?.Replace('\\', '/') ?? "Assets";
            string file = Path.GetFileName(assetPath);

            var options = new StoryCloudSyncOptions
            {
                TargetFolderPath = folder,
                StoryFileName = file,
                AutoGenerateConstants = autoGenerateConstants,
                ValidateStory = true,
                OverwriteExisting = true
            };

            return await SyncFromUrlAsync(url, options);
        }

        /// <summary>
        /// Syncs directly into an existing DialogueAsset (.story file) located in the project.
        /// </summary>
        public static StoryCloudSyncResult SyncToAsset(string url, DialogueAsset existingAsset, bool autoGenerateConstants = true)
        {
            return SyncToAssetAsync(url, existingAsset, autoGenerateConstants).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Generates strongly typed C# constants for the specified story in Assets/Scripts/Generated.
        /// </summary>
        public static string? GenerateConstantsForStory(Story story, string storyName)
        {
            try
            {
                string targetFolder = Path.Combine(Application.dataPath, "Scripts", "Generated");
                if (!Directory.Exists(targetFolder))
                {
                    Directory.CreateDirectory(targetFolder);
                }

                string prefix = StoryConstantsGenerator.SanitizeIdentifier(storyName);
                string targetFile = Path.Combine(targetFolder, $"{prefix}Constants.cs");
                var options = new StoryConstantsGeneratorOptions
                {
                    Namespace = "Poetix.Generated",
                    ClassPrefix = prefix
                };

                string code = StoryConstantsGenerator.GenerateSource(story, options);
                File.WriteAllText(targetFile, code);
                AssetDatabase.Refresh();

                return "Assets" + targetFile.Substring(Application.dataPath.Length).Replace('\\', '/');
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Poetix] Failed to auto-generate constants for '{storyName}': {ex.Message}");
                return null;
            }
        }
    }
}
#endif
