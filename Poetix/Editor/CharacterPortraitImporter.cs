using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using PoetixSDK.Core;

namespace PoetixSDK.Editor
{
    /// <summary>Outcome of a character portrait import.</summary>
    public class CharacterPortraitImportResult
    {
        /// <summary>Per-character problems, e.g. failed downloads or unsupported image formats.</summary>
        public List<string> Errors { get; } = new();
    }

    /// <summary>
    /// Brings the character images set in the Poetix app into Unity, as sprites saved in the project and assigned to the
    /// story's characters. The app is the source: an image changed or removed there changes or is removed here. Runs by
    /// itself when a story is added or updated (see <see cref="StoryAutoImport"/>). Game code can still show another portrait
    /// with DialogueBox.SetPortraitResolver.
    /// </summary>
    public static class CharacterPortraitImporter
    {
        /// <summary>Project folder under which downloaded portraits are saved, one subfolder per story.</summary>
        public const string PortraitRoot = "Assets/Poetix/Portraits";

        private const int DownloadTimeoutSeconds = 30;

        /// <summary>Makes the story's portraits match its characters' images. Unchanged images are not downloaded again.</summary>
        public static async Task<CharacterPortraitImportResult> ImportAsync(StoryAsset asset)
        {
            var result = new CharacterPortraitImportResult();
            if (asset == null) return result;
            string storyPath = AssetDatabase.GetAssetPath(asset);
            if (AssetImporter.GetAtPath(storyPath) is not StoryImporter importer) return result;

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
            string folder = PortraitFolderFor(asset);
            var existing = importer.PortraitPaths();
            var changes = new Dictionary<string, Sprite?>(StringComparer.OrdinalIgnoreCase);
            // Being offline fails every image the same way, so characters with the same problem share one line.
            var problems = new Dictionary<string, List<string>>();

            foreach (var character in characters)
            {
                if (character == null || string.IsNullOrEmpty(character.Id)) continue;

                existing.TryGetValue(character.Id, out string? currentPath);
                if (string.IsNullOrEmpty(currentPath)) currentPath = FindImportedPortraitPath(folder, character.Id);

                if (string.IsNullOrWhiteSpace(character.Img))
                {
                    if (existing.ContainsKey(character.Id)) changes[character.Id] = null;
                    DeleteIfDownloaded(currentPath);
                    continue;
                }

                try
                {
                    // Follows the existing file's folder, so renaming the story doesn't download a second copy.
                    string targetFolder = !string.IsNullOrEmpty(currentPath) ? Path.GetDirectoryName(currentPath)!.Replace('\\', '/') : folder;
                    var sprite = await ResolvePortraitAsync(targetFolder, currentPath, character.Id, character.Img.Trim());
                    if (sprite != null) changes[character.Id] = sprite;
                }
                catch (Exception ex)
                {
                    if (!problems.TryGetValue(ex.Message, out var names)) problems[ex.Message] = names = new List<string>();
                    names.Add(string.IsNullOrEmpty(character.Name) ? "A character without a name" : character.Name);
                }
            }

            foreach (var problem in problems)
            {
                result.Errors.Add($"{string.Join(", ", problem.Value)}: {problem.Key}");
            }

            // Characters deleted in the app.
            foreach (var entry in existing)
            {
                if (characters.Exists(c => c != null && string.Equals(c.Id, entry.Key, StringComparison.OrdinalIgnoreCase))) continue;
                changes[entry.Key] = null;
                DeleteIfDownloaded(entry.Value);
            }

            // The story may have been imported again during the downloads, which replaces the asset object.
            var current = AssetDatabase.LoadAssetAtPath<StoryAsset>(storyPath);
            if (current != null) StoryImporter.SetPortraits(current, changes);
            return result;
        }

        /// <summary>The folder that holds the downloaded portraits of a new story.</summary>
        public static string PortraitFolderFor(StoryAsset asset) => $"{PortraitRoot}/{SanitizeFileName(asset.name)}";

        private static async Task<Sprite?> ResolvePortraitAsync(string folder, string? currentPath, string characterId, string img)
        {
            string source = img.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ? "data:" + Hash128.Compute(img) : img;

            // Remembered on the file, so an unchanged image uses no network.
            if (!string.IsNullOrEmpty(currentPath) && AssetImporter.GetAtPath(currentPath)?.userData == source)
            {
                var cached = AssetDatabase.LoadAssetAtPath<Sprite>(currentPath);
                if (cached != null) return cached;
            }

            if (img.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                img.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                byte[] bytes = await DownloadAsync(img);
                if (DetectImageExtension(bytes) == null)
                {
                    string? converted = ConvertibleUrl(img);
                    if (converted != null) bytes = await DownloadAsync(converted);
                }
                return SavePortrait(folder, currentPath, characterId, bytes, source);
            }

            if (img.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                int comma = img.IndexOf(',');
                if (comma < 0 || img.IndexOf(";base64", 0, comma, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    throw new InvalidOperationException("only base64 data URIs are supported.");
                }
                return SavePortrait(folder, currentPath, characterId, Convert.FromBase64String(img.Substring(comma + 1)), source);
            }

            throw new InvalidOperationException("the character's image is not a link.");
        }

        // The app uploads images to Cloudinary, which can serve any of them as a PNG (e.g. a WebP or GIF, which Unity can't import).
        private static string? ConvertibleUrl(string url)
        {
            const string marker = "res.cloudinary.com/";
            const string upload = "/image/upload/";
            int uploadAt = url.IndexOf(upload, StringComparison.Ordinal);
            if (url.IndexOf(marker, StringComparison.OrdinalIgnoreCase) < 0 || uploadAt < 0) return null;
            return url.Insert(uploadAt + upload.Length, "f_png/");
        }

        private static async Task<byte[]> DownloadAsync(string url)
        {
            using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(DownloadTimeoutSeconds) };
            try
            {
                using var response = await client.GetAsync(url);
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound || response.StatusCode == System.Net.HttpStatusCode.Gone)
                {
                    throw new InvalidOperationException("couldn't download the image because it's no longer at its link. Set it again in the Poetix app.");
                }
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException($"couldn't download the image because the image server had a problem (error {(int)response.StatusCode}). Try again later.");
                }
                return await response.Content.ReadAsByteArrayAsync();
            }
            catch (Exception ex) when (ex is System.Net.Http.HttpRequestException || ex is TaskCanceledException)
            {
                throw new InvalidOperationException("couldn't download the image. Check your internet connection.");
            }
        }

        private static Sprite? SavePortrait(string folder, string? previousPath, string characterId, byte[] bytes, string source)
        {
            string extension = DetectImageExtension(bytes)
                ?? throw new InvalidOperationException("the image is not PNG or JPEG, which Unity cannot import. Upload a PNG or JPEG in the Poetix app.");

            EnsureFolder(folder);
            string path = $"{folder}/{SanitizeFileName(characterId)}{extension}";
            if (!string.IsNullOrEmpty(previousPath) && previousPath != path)
            {
                DeleteIfDownloaded(previousPath);
            }

            bool isNew = !File.Exists(path);
            File.WriteAllBytes(Path.GetFullPath(path), bytes);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                // Settings changed on an image that already exists stay, e.g. Filter Mode for pixel art.
                if (isNew)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                }
                // Remembers where the image came from, so unchanged images are not downloaded again.
                importer.userData = source;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Only files this importer saved: a sprite from an older hand-made assignment stays in the project.
        private static void DeleteIfDownloaded(string? path)
        {
            if (string.IsNullOrEmpty(path)) return;
            string? source = AssetImporter.GetAtPath(path)?.userData;
            if (string.IsNullOrEmpty(source)) return;
            if (source!.StartsWith("http", StringComparison.OrdinalIgnoreCase) || source.StartsWith("data:", StringComparison.Ordinal))
            {
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static string? FindImportedPortraitPath(string folder, string characterId)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            string fileName = SanitizeFileName(characterId);
            foreach (string guid in AssetDatabase.FindAssets(fileName, new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.Equals(Path.GetFileNameWithoutExtension(path), fileName, StringComparison.Ordinal))
                {
                    return path;
                }
            }
            return null;
        }

        private static string? DetectImageExtension(byte[] bytes)
        {
            if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47) return ".png";
            if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF) return ".jpg";
            return null;
        }

        internal static string SanitizeFileName(string value)
        {
            var chars = value.ToCharArray();
            var invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0 || chars[i] == ' ') chars[i] = '_';
            }
            return new string(chars);
        }

        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
