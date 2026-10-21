using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Poetix.Core;
using Poetix.UI;
using Poetix.UI.Characters;

namespace Poetix.Editor
{
    /// <summary>Outcome of a character portrait import.</summary>
    public class CharacterPortraitImportResult
    {
        /// <summary>Characters whose portrait was set from the story.</summary>
        public int Imported { get; set; }

        /// <summary>Characters that keep a portrait assigned by hand in the database.</summary>
        public int KeptManual { get; set; }

        /// <summary>Characters with no image in the story.</summary>
        public int WithoutImage { get; set; }

        /// <summary>Dialogue UIs in open scenes that had no character database and were linked to it.</summary>
        public int LinkedDialogueUIs { get; set; }

        /// <summary>Per-character problems, e.g. failed downloads or unsupported image formats.</summary>
        public List<string> Errors { get; } = new();
    }

    /// <summary>
    /// Brings the character images set in the Poetix app into Unity. Images given as URLs are downloaded once
    /// and saved as sprites; images given as names are matched to existing sprites in the project. The results
    /// are stored in a shared <see cref="CharacterDatabase"/> that dialogue UIs use for portraits.
    /// </summary>
    public static class CharacterPortraitImporter
    {
        /// <summary>Project path of the shared character database populated by the importer.</summary>
        public const string DatabasePath = "Assets/Poetix/Characters/PoetixCharacters.asset";

        /// <summary>Project folder where downloaded portraits are saved.</summary>
        public const string PortraitFolder = "Assets/Poetix/Characters/Portraits";

        private const int DownloadTimeoutSeconds = 30;

        [MenuItem("Assets/Poetix/Import Character Portraits", false, 20)]
        private static async void ImportSelected()
        {
            if (Selection.activeObject is not DialogueAsset asset) return;
            var result = await ImportAsync(asset);
            ShowResultDialog(asset, result);
        }

        [MenuItem("Assets/Poetix/Import Character Portraits", true)]
        private static bool ValidateImportSelected() => Selection.activeObject is DialogueAsset;

        /// <summary>Shows a summary of an import in a dialog.</summary>
        public static void ShowResultDialog(DialogueAsset asset, CharacterPortraitImportResult result)
        {
            string message = $"Imported {result.Imported} portrait(s) from '{asset.name}' into {DatabasePath}.";
            if (result.KeptManual > 0) message += $"\nKept {result.KeptManual} portrait(s) assigned by hand.";
            if (result.WithoutImage > 0) message += $"\n{result.WithoutImage} character(s) have no image in the story.";
            if (result.LinkedDialogueUIs > 0) message += $"\nLinked the database to {result.LinkedDialogueUIs} dialogue UI(s) in open scenes.";
            if (result.Errors.Count > 0) message += "\n\nProblems:\n• " + string.Join("\n• ", result.Errors);
            EditorUtility.DisplayDialog("Poetix Character Portraits", message, "OK");
        }

        /// <summary>
        /// Imports the portraits of every character in the story into the shared character database.
        /// A portrait assigned by hand in the database is never replaced.
        /// </summary>
        public static async Task<CharacterPortraitImportResult> ImportAsync(DialogueAsset asset)
        {
            var result = new CharacterPortraitImportResult();
            if (asset == null) return result;

            Story story;
            try
            {
                story = JsonParser.ParseStory(asset.JsonPayload);
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Could not read the story: {ex.Message}");
                return result;
            }

            var characters = story.Characters ?? new List<Character>();
            var database = LoadOrCreateDatabase();

            try
            {
                for (int i = 0; i < characters.Count; i++)
                {
                    var character = characters[i];
                    if (character == null || string.IsNullOrEmpty(character.Id)) continue;

                    string label = string.IsNullOrEmpty(character.Name) ? character.Id : character.Name;
                    EditorUtility.DisplayProgressBar("Poetix Character Portraits", $"Importing {label}...", (float)i / characters.Count);

                    if (string.IsNullOrWhiteSpace(character.Img))
                    {
                        result.WithoutImage++;
                        continue;
                    }

                    var profile = database.GetProfile(character.Id);
                    if (profile != null && profile.portrait != null && !IsImportedPortrait(profile.portrait))
                    {
                        result.KeptManual++;
                        continue;
                    }

                    Sprite? sprite;
                    try
                    {
                        sprite = await ResolvePortraitAsync(character.Id, character.Img.Trim());
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add($"{label}: {ex.Message}");
                        continue;
                    }

                    if (sprite == null)
                    {
                        result.Errors.Add($"{label}: no sprite named '{character.Img}' was found in the project.");
                        continue;
                    }

                    if (profile == null)
                    {
                        // Display name is left empty on purpose so the name from the story stays the source of truth.
                        profile = new CharacterProfile { characterId = character.Id };
                        database.Profiles.Add(profile);
                    }
                    profile.portrait = sprite;
                    result.Imported++;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            result.LinkedDialogueUIs = LinkDatabaseToOpenScenes(database);
            return result;
        }

        private static async Task<Sprite?> ResolvePortraitAsync(string characterId, string img)
        {
            if (img.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                img.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                string? cachedPath = FindImportedPortraitPath(characterId);
                if (cachedPath != null && AssetImporter.GetAtPath(cachedPath)?.userData == img)
                {
                    var cached = AssetDatabase.LoadAssetAtPath<Sprite>(cachedPath);
                    if (cached != null) return cached;
                }

                byte[] bytes = await DownloadAsync(img);
                return SavePortrait(characterId, bytes, img);
            }

            if (img.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                int comma = img.IndexOf(',');
                if (comma < 0 || img.IndexOf(";base64", 0, comma, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    throw new InvalidOperationException("only base64 data URIs are supported.");
                }
                byte[] bytes = Convert.FromBase64String(img.Substring(comma + 1));
                // Data URIs can be long; a hash is enough to tell whether the image changed.
                return SavePortrait(characterId, bytes, "data:" + Hash128.Compute(img));
            }

            return FindProjectSprite(img);
        }

        private static async Task<byte[]> DownloadAsync(string url)
        {
            using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(DownloadTimeoutSeconds) };
            using var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"download failed ({(int)response.StatusCode} {response.ReasonPhrase}).");
            }
            return await response.Content.ReadAsByteArrayAsync();
        }

        private static Sprite? SavePortrait(string characterId, byte[] bytes, string source)
        {
            string extension = DetectImageExtension(bytes)
                ?? throw new InvalidOperationException("the image is not PNG or JPEG, which Unity cannot import.");

            EnsureFolder(PortraitFolder);
            string? previousPath = FindImportedPortraitPath(characterId);
            string path = $"{PortraitFolder}/{SanitizeFileName(characterId)}{extension}";
            if (previousPath != null && previousPath != path)
            {
                AssetDatabase.DeleteAsset(previousPath);
            }

            File.WriteAllBytes(Path.GetFullPath(path), bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                // Remembers where the image came from, so unchanged images are not downloaded again.
                importer.userData = source;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite? FindProjectSprite(string name)
        {
            var direct = AssetDatabase.LoadAssetAtPath<Sprite>(name);
            if (direct != null) return direct;

            string searchName = Path.GetFileNameWithoutExtension(name);
            if (string.IsNullOrEmpty(searchName)) return null;

            Sprite? partialMatch = null;
            foreach (string guid in AssetDatabase.FindAssets($"{searchName} t:Sprite"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                if (string.Equals(Path.GetFileNameWithoutExtension(path), searchName, StringComparison.OrdinalIgnoreCase))
                {
                    return sprite;
                }
                partialMatch ??= sprite;
            }
            return partialMatch;
        }

        private static string? FindImportedPortraitPath(string characterId)
        {
            if (!AssetDatabase.IsValidFolder(PortraitFolder)) return null;
            string fileName = SanitizeFileName(characterId);
            foreach (string guid in AssetDatabase.FindAssets(fileName, new[] { PortraitFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(Path.GetFileNameWithoutExtension(path), fileName, StringComparison.Ordinal))
                {
                    return path;
                }
            }
            return null;
        }

        private static bool IsImportedPortrait(Sprite sprite)
        {
            string path = AssetDatabase.GetAssetPath(sprite);
            return !string.IsNullOrEmpty(path) && path.StartsWith(PortraitFolder + "/", StringComparison.Ordinal);
        }

        private static string? DetectImageExtension(byte[] bytes)
        {
            if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47) return ".png";
            if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF) return ".jpg";
            return null;
        }

        private static string SanitizeFileName(string value)
        {
            var chars = value.ToCharArray();
            var invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0 || chars[i] == ' ') chars[i] = '_';
            }
            return new string(chars);
        }

        private static CharacterDatabase LoadOrCreateDatabase()
        {
            var database = AssetDatabase.LoadAssetAtPath<CharacterDatabase>(DatabasePath);
            if (database != null) return database;

            EnsureFolder(Path.GetDirectoryName(DatabasePath)!.Replace('\\', '/'));
            database = ScriptableObject.CreateInstance<CharacterDatabase>();
            AssetDatabase.CreateAsset(database, DatabasePath);
            return database;
        }

        /// <summary>Assigns the database to dialogue UIs in open scenes that have none. Returns how many were linked.</summary>
        private static int LinkDatabaseToOpenScenes(CharacterDatabase database)
        {
            int linked = 0;
#if UNITY_2023_1_OR_NEWER
            var views = UnityEngine.Object.FindObjectsByType<StandardDialogueUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
#else
            var views = UnityEngine.Object.FindObjectsOfType<StandardDialogueUI>(true);
#endif
            foreach (var view in views)
            {
                if (view.CharacterDatabase != null) continue;
                Undo.RecordObject(view, "Link Poetix Character Database");
                view.CharacterDatabase = database;
                EditorUtility.SetDirty(view);
                if (PrefabUtility.IsPartOfPrefabInstance(view))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(view);
                }
                EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
                linked++;
            }
            return linked;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
