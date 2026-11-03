using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using PoetixSDK.Core;

namespace PoetixSDK.Editor
{
    /// <summary>A problem that stopped a story from being added or updated. The message is meant for the person using Unity.</summary>
    internal sealed class StorySyncException : Exception
    {
        public StorySyncException(string message, bool needsNewCode = false) : base(message)
        {
            NeedsNewCode = needsNewCode;
        }

        /// <summary>The code was revoked, or its story or snapshot was deleted, so only another code can help.</summary>
        public bool NeedsNewCode { get; }
    }

    /// <summary>A story from the Poetix app that was read and checked, ready to be saved in the project.</summary>
    internal sealed class StoryDownload
    {
        public StoryDownload(StorySyncResponse response, Story story)
        {
            Response = response;
            Story = story;
        }

        public StorySyncResponse Response { get; }
        public Story Story { get; }
        public string Title => string.IsNullOrWhiteSpace(Story.Title) ? "Untitled story" : Story.Title;
        public string Version => VersionLabel(Response.IsSnapshot, Response.SnapshotDate);

        internal static string VersionLabel(bool isSnapshot, string snapshotDate)
        {
            if (!isSnapshot) return "Latest draft";
            string date = FormatDate(snapshotDate);
            return date.Length == 0 ? "Snapshot" : $"Snapshot from {date}";
        }

        internal static string FormatDate(string value, bool withTime = false)
        {
            if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)) return string.Empty;
            return date.ToLocalTime().ToString(withTime ? "d MMM yyyy, HH:mm" : "d MMM yyyy", CultureInfo.CurrentCulture);
        }
    }

    /// <summary>
    /// Keeps a .poetix file up to date with its story in the Poetix app, using a code made in the story's settings.
    /// Only pulls: the app is the source, and an update replaces the whole file. Updates happen only when asked for, so a
    /// half-finished edit never reaches the game by itself. A story is checked before anything is written, so a failed
    /// update leaves the file as it was. Images and constants follow through <see cref="StoryAutoImport"/>.
    /// </summary>
    internal static class StorySync
    {
        internal const string DefaultFolder = "Assets/Stories";

        // Codes are kept on each machine and never in the project, because anyone with a code can read the whole story.
        private const string CodeKeyPrefix = "Poetix.Sync.Code.";
        private const string StatusKeyPrefix = "Poetix.Sync.Status.";
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);

        /// <summary>Raised when a story's update status changes, so open Inspectors can update.</summary>
        internal static event Action? StatusChanged;

        // ----- Codes -----

        internal static string GetCode(string path) => EditorPrefs.GetString(CodeKeyPrefix + AssetDatabase.AssetPathToGUID(path), string.Empty);

        internal static void SetCode(string path, string code) => EditorPrefs.SetString(CodeKeyPrefix + AssetDatabase.AssetPathToGUID(path), code.Trim());

        internal static void ClearCode(string path) => EditorPrefs.DeleteKey(CodeKeyPrefix + AssetDatabase.AssetPathToGUID(path));

        // ----- Download -----

        /// <summary>
        /// Gets the story the code is for and checks that this SDK can use it. Returns null when the story didn't change
        /// since <paramref name="etag"/>.
        /// </summary>
        /// <exception cref="StorySyncException">The story couldn't be downloaded or can't be used.</exception>
        internal static async Task<StoryDownload?> DownloadAsync(string code, string? etag = null)
        {
            if (string.IsNullOrWhiteSpace(code)) throw new StorySyncException("Paste a code from the story's settings in the Poetix app.");

            var response = await StorySyncClient.FetchAsync(code, etag);
            if (response.NotModified) return null;
            if (response.Error != StorySyncError.None) throw new StorySyncException(Describe(response.Error), NeedsNewCode(response.Error));

            Story story;
            try
            {
                story = JsonParser.ParseStory(response.Json);
            }
            catch (NotSupportedException)
            {
                throw new StorySyncException("This story needs a newer version of the Poetix SDK. Update the SDK, then try again.");
            }
            catch (Exception ex)
            {
                throw new StorySyncException($"The story from Poetix couldn't be read: {ex.Message}");
            }

            var report = StoryValidator.Validate(story);
            if (!report.IsValid)
            {
                var errors = report.Errors.Select(e => e.Message);
                throw new StorySyncException("The story has problems, so it wasn't saved. Fix them in the Poetix app, then try again.\n" +
                                             string.Join("\n", errors));
            }
            return new StoryDownload(response, story);
        }

        internal static bool NeedsNewCode(StorySyncError error) => error == StorySyncError.InvalidCode || error == StorySyncError.NotFound;

        internal static string Describe(StorySyncError error) => error switch
        {
            StorySyncError.Offline => "Can't reach Poetix. Check your internet connection, then try again.",
            StorySyncError.InvalidCode => "This code doesn't work. It may have been revoked or copied wrong. Create a new one in the story's settings in Poetix.",
            StorySyncError.NotFound => "This story or snapshot was deleted in Poetix. Create a new code in the story's settings.",
            StorySyncError.EmptyStory => "This story has no beats yet. Add some in Poetix, then try again.",
            StorySyncError.RateLimited => "Too many requests to Poetix. Wait a minute, then try again.",
            _ => "Poetix couldn't send the story right now. Try again later."
        };

        // ----- Save -----

        /// <summary>
        /// Saves the story as a new file in <paramref name="folder"/>, named after its title, and creates the folder if it
        /// doesn't exist yet.
        /// </summary>
        /// <returns>The new file's path.</returns>
        internal static string AddToProject(StoryDownload download, string code, string folder = DefaultFolder)
        {
            folder = folder.Replace('\\', '/').TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(folder)) CreateFolder(folder);

            // Finding a free name needs the folder to exist.
            string name = CharacterPortraitImporter.SanitizeFileName(download.Title);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{name}.poetix");
            Save(download, path, code);
            return path;
        }

        /// <summary>
        /// Saves the story to <paramref name="path"/>, replacing the file if there is one, links it to the story in Poetix
        /// and keeps the code on this machine.
        /// </summary>
        internal static void Save(StoryDownload download, string path, string code)
        {
            string? folder = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(folder) && !AssetDatabase.IsValidFolder(folder)) CreateFolder(folder!);

            File.WriteAllText(Path.GetFullPath(path), download.Response.Json);
            if (AssetImporter.GetAtPath(path) is not StoryImporter importer)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                importer = (StoryImporter)AssetImporter.GetAtPath(path);
            }

            importer.SetLink(new StoryImporter.PoetixLink
            {
                storyId = download.Story.Id,
                isSnapshot = download.Response.IsSnapshot,
                snapshotDate = download.Response.SnapshotDate,
                etag = download.Response.ETag,
                updatedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            });
            // One import picks up both the new file and the link.
            importer.SaveAndReimport();

            SetCode(path, code);
            SetStatus(path, new SyncStatus { state = SyncState.UpToDate, checkedAt = DateTime.UtcNow.Ticks, isSnapshot = download.Response.IsSnapshot });
        }

        /// <summary>
        /// Updates a story in the project. <paramref name="confirmOtherStory"/> is asked, with the downloaded story's title,
        /// before a file is replaced by a different story than the one it holds.
        /// </summary>
        /// <returns>False when the story was already up to date or the person cancelled.</returns>
        /// <exception cref="StorySyncException">The story couldn't be downloaded or can't be used. The file is unchanged.</exception>
        internal static async Task<bool> UpdateAsync(string path, string code, Func<string, bool> confirmOtherStory)
        {
            var importer = AssetImporter.GetAtPath(path) as StoryImporter ?? throw new StorySyncException("This isn't a Poetix story file.");
            bool sameCode = code.Trim() == GetCode(path);
            // A new code may get a different version, so the story is downloaded again even if this one didn't change.
            var download = await DownloadAsync(code, sameCode && importer.IsLinked ? importer.Link.etag : null);
            if (download == null)
            {
                SetStatus(path, new SyncStatus { state = SyncState.UpToDate, checkedAt = DateTime.UtcNow.Ticks, isSnapshot = importer.Link.isSnapshot });
                return false;
            }

            string currentId = importer.IsLinked ? importer.Link.storyId : StoryIdInFile(path);
            if (!string.IsNullOrEmpty(currentId) && currentId != download.Story.Id && !confirmOtherStory(download.Title)) return false;

            Save(download, path, code);
            return true;
        }

        /// <summary>The .poetix files in the project that hold this story, linked or not.</summary>
        internal static List<string> FindStoryFiles(string storyId)
        {
            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(StoryAsset)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".poetix", StringComparison.OrdinalIgnoreCase)) continue;
                string id = AssetImporter.GetAtPath(path) is StoryImporter { IsLinked: true } importer ? importer.Link.storyId : StoryIdInFile(path);
                if (id == storyId) paths.Add(path);
            }
            return paths;
        }

        private static string StoryIdInFile(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<StoryAsset>(path);
            if (asset == null || string.IsNullOrEmpty(asset.JsonPayload)) return string.Empty;
            try
            {
                return JsonParser.ParseStory(asset.JsonPayload).Id;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static void CreateFolder(string folder)
        {
            string parent = Path.GetDirectoryName(folder)!.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) CreateFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        // ----- Checking for updates -----

        internal enum SyncState
        {
            Unknown,
            Checking,
            UpToDate,
            UpdateAvailable,
            Failed
        }

        /// <summary>The result of the last check, kept for the Editor session so Inspectors don't ask Poetix on every repaint.</summary>
        [Serializable]
        internal class SyncStatus
        {
            public SyncState state;
            public long checkedAt;
            public string message = string.Empty;
            public bool needsNewCode;

            // The version the code gets, which may differ from the file's when a teammate updated with another code.
            public bool isSnapshot;
            public string snapshotDate = string.Empty;
        }

        internal static SyncStatus GetStatus(string path)
        {
            string stored = SessionState.GetString(StatusKey(path), string.Empty);
            if (stored.Length == 0) return new SyncStatus();
            try
            {
                return JsonUtility.FromJson<SyncStatus>(stored) ?? new SyncStatus();
            }
            catch
            {
                return new SyncStatus();
            }
        }

        /// <summary>
        /// Asks Poetix whether the story changed, at most every few minutes unless <paramref name="force"/> is set. Only
        /// checks: the file is updated when the person asks for it.
        /// </summary>
        internal static async Task CheckAsync(string path, bool force = false)
        {
            if (AssetImporter.GetAtPath(path) is not StoryImporter { IsLinked: true } importer) return;
            string code = GetCode(path);
            if (code.Length == 0) return;

            var status = GetStatus(path);
            var sinceLastCheck = DateTime.UtcNow - new DateTime(status.checkedAt, DateTimeKind.Utc);
            // A check stopped by a script reload stays marked as running, so an old one is started again.
            if (status.state == SyncState.Checking && sinceLastCheck < TimeSpan.FromMinutes(1)) return;
            if (!force && status.state != SyncState.Unknown && status.state != SyncState.Checking && sinceLastCheck < CheckInterval) return;

            string etag = importer.Link.etag;
            SetStatus(path, new SyncStatus { state = SyncState.Checking, checkedAt = DateTime.UtcNow.Ticks });

            var result = new SyncStatus { checkedAt = DateTime.UtcNow.Ticks };
            try
            {
                var response = await StorySyncClient.FetchAsync(code, etag);
                if (response.NotModified)
                {
                    result.state = SyncState.UpToDate;
                    result.isSnapshot = importer.Link.isSnapshot;
                    result.snapshotDate = importer.Link.snapshotDate;
                }
                else if (response.Error != StorySyncError.None)
                {
                    result.state = SyncState.Failed;
                    result.message = Describe(response.Error);
                    result.needsNewCode = NeedsNewCode(response.Error);
                }
                else
                {
                    result.state = response.ETag == etag ? SyncState.UpToDate : SyncState.UpdateAvailable;
                    result.isSnapshot = response.IsSnapshot;
                    result.snapshotDate = response.SnapshotDate;
                }
            }
            catch (Exception ex)
            {
                result.state = SyncState.Failed;
                result.message = ex.Message;
            }
            SetStatus(path, result);
        }

        private static void SetStatus(string path, SyncStatus status)
        {
            SessionState.SetString(StatusKey(path), JsonUtility.ToJson(status));
            StatusChanged?.Invoke();
        }

        private static string StatusKey(string path) => StatusKeyPrefix + AssetDatabase.AssetPathToGUID(path);
    }
}
