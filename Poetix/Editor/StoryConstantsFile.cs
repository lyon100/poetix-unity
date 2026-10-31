#if UNITY_EDITOR
#nullable enable
using System;
using System.IO;
using UnityEditor;
using PoetixSDK.Core;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// A story's generated constants file. A project has none until <see cref="Generate"/> is called for a story; from
    /// then on the file follows the story. It is tracked by GUID, so it can be moved (e.g. next to an assembly definition),
    /// and deleting it turns the feature off for that story.
    /// </summary>
    public static class StoryConstantsFile
    {
        /// <summary>Where a new constants file is created.</summary>
        public const string DefaultFolder = "Assets/Poetix/Generated";

        private const string Namespace = "PoetixSDK.Generated";

        /// <summary>The project path of the story's constants file, or null when it has none.</summary>
        public static string? PathOf(StoryAsset story)
        {
            if (!(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(story)) is StoryImporter importer)) return null;
            if (string.IsNullOrEmpty(importer.ConstantsFileGuid)) return null;

            string path = AssetDatabase.GUIDToAssetPath(importer.ConstantsFileGuid);
            return !string.IsNullOrEmpty(path) && File.Exists(path) ? path : null;
        }

        /// <summary>The name that starts the file's class names (e.g. "Rubens" gives RubensBeats), or null when it has none.</summary>
        public static string? PrefixOf(StoryAsset story)
        {
            return PathOf(story) != null ? (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(story)) as StoryImporter)?.ConstantsPrefix : null;
        }

        /// <summary>Creates the story's constants file in <see cref="DefaultFolder"/>, or updates the one it already has.</summary>
        /// <returns>The file's project path.</returns>
        public static string Generate(StoryAsset story)
        {
            string? existing = PathOf(story);
            if (existing != null)
            {
                UpdateIfTracked(story);
                return existing;
            }

            string prefix = StoryConstantsGenerator.SanitizeIdentifier(story.name);
            string path = $"{DefaultFolder}/{prefix}Constants.cs";
            // Another story of the same name must not lose its file, or end up with the same class names.
            for (int i = 2; File.Exists(path); i++)
            {
                prefix = $"{StoryConstantsGenerator.SanitizeIdentifier(story.name)}{i}";
                path = $"{DefaultFolder}/{prefix}Constants.cs";
            }

            return GenerateAt(story, path, prefix);
        }

        /// <summary>Writes the constants to a chosen path and tracks that file. Tests use it with a file that does not compile.</summary>
        internal static string GenerateAt(StoryAsset story, string path, string prefix)
        {
            string storyPath = AssetDatabase.GetAssetPath(story);
            if (!(AssetImporter.GetAtPath(storyPath) is StoryImporter importer))
            {
                throw new InvalidOperationException($"'{story.name}' is not an imported .poetix file.");
            }

            string? folder = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(folder)) CharacterPortraitImporter.EnsureFolder(folder!);
            File.WriteAllText(path, Source(story, prefix));
            AssetDatabase.ImportAsset(path);

            importer.TrackConstantsFile(AssetDatabase.AssetPathToGUID(path), prefix);
            return path;
        }

        /// <summary>
        /// Brings the story's constants file up to date. Writes only when something changed, so an unchanged story causes
        /// no recompile. Stops tracking a file that was deleted.
        /// </summary>
        internal static void UpdateIfTracked(StoryAsset story)
        {
            if (!(AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(story)) is StoryImporter importer)) return;
            if (string.IsNullOrEmpty(importer.ConstantsFileGuid)) return;

            string? path = PathOf(story);
            if (path == null)
            {
                importer.TrackConstantsFile(string.Empty, string.Empty);
                return;
            }

            string source = Source(story, importer.ConstantsPrefix);
            if (Normalize(File.ReadAllText(path)) == Normalize(source)) return;

            File.WriteAllText(path, source);
            AssetDatabase.ImportAsset(path);
        }

        private static string Source(StoryAsset story, string prefix)
        {
            return StoryConstantsGenerator.GenerateSource(JsonParser.ParseStory(story.JsonPayload), new StoryConstantsGeneratorOptions
            {
                Namespace = Namespace,
                ClassPrefix = prefix
            });
        }

        // Git may change line endings, which is not a change to the constants.
        private static string Normalize(string text) => text.Replace("\r\n", "\n");
    }
}
#endif
