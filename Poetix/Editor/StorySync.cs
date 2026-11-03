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
        public StorySyncException(string message, bool needsNewKey = false, bool versionGone = false) : base(message)
        {
            NeedsNewKey = needsNewKey;
            VersionGone = versionGone;
        }

        /// <summary>There's no sync key for the story on this machine, or it changed, so only pasting the current one helps.</summary>
        public bool NeedsNewKey { get; }

        /// <summary>The file's snapshot was deleted, so only choosing another version helps.</summary>
        public bool VersionGone { get; }
    }

    /// <summary>A story from the Poetix app that was read and checked, ready to be saved in the project.</summary>
    internal sealed class StoryDownload
    {
        public StoryDownload(StorySyncResponse response, Story story, string versionId)
        {
            Response = response;
            Story = story;
            VersionId = versionId;
        }

        public StorySyncResponse Response { get; }
        public Story Story { get; }

        /// <summary>"draft" or the snapshot's id.</summary>
        public string VersionId { get; }

        public string Title => string.IsNullOrWhiteSpace(Story.Title) ? "Untitled story" : Story.Title;
        public string Version => VersionLabel(Response.IsSnapshot, Response.SnapshotName, Response.SnapshotDate);

        /// <summary>The live draft, or a snapshot by its name, or by its date when it has no name.</summary>
        internal static string VersionLabel(bool isSnapshot, string snapshotName, string snapshotDate)
        {
            if (!isSnapshot) return "Live draft";
            if (!string.IsNullOrWhiteSpace(snapshotName)) return snapshotName.Trim();
            string date = FormatDate(snapshotDate);
            return date.Length == 0 ? "Snapshot" : date;
        }

        internal static string FormatDate(string value, bool withTime = false)
        {
            if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)) return string.Empty;
            return date.ToLocalTime().ToString(withTime ? "d MMM yyyy, HH:mm" : "d MMM yyyy", CultureInfo.CurrentCulture);
        }
    }

    /// <summary>
    /// Keeps .poetix files up to date with their story in the Poetix app. Each story has one sync key, kept on each machine;
    /// each file follows one version of the story (the live draft or a snapshot), pinned in its committed link, so a project
    /// can hold several versions side by side and an update never moves a file to another version.
    /// Only pulls: the app is the source, and an update replaces the whole file. Updates happen only when asked for, so a
    /// half-finished edit never reaches the game by itself. A story is checked before anything is written, so a failed
    /// update leaves the file as it was. Images and constants follow through <see cref="StoryAutoImport"/>.
    /// </summary>
    internal static class StorySync
    {
        internal const string DefaultFolder = "Assets/Stories";

        // Keys are kept on each machine and never in the project, because anyone with a key can read the whole story.
        private const string KeyPrefix = "Poetix.Sync.Key.";
        private const string StoriesKey = "Poetix.Sync.Stories";
        private const string StatusKeyPrefix = "Poetix.Sync.Status.";
        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(5);

        internal const string NoKeyMessage = "Paste this story's sync key to update it. Copy it from the story's settings in Poetix (Game engines).";
        internal const string VersionGoneMessage = "This snapshot was deleted in Poetix. Choose another version.";

        /// <summary>Raised when a story's update status changes, so open Inspectors can update.</summary>
        internal static event Action? StatusChanged;

        // ----- Keys -----

        internal static string GetKey(string storyId) =>
            string.IsNullOrEmpty(storyId) ? string.Empty : EditorPrefs.GetString(KeyPrefix + storyId, string.Empty);

        /// <summary>Keeps the story's key on this machine. It covers every file of the story.</summary>
        internal static void SetKey(string storyId, string key, string? title = null)
        {
            key = key.Trim();
            bool changed = GetKey(storyId) != key;
            EditorPrefs.SetString(KeyPrefix + storyId, key);

            var stories = LoadKnownStories();
            var known = stories.items.Find(s => s.id == storyId);
            if (known == null) stories.items.Add(known = new KnownStory { id = storyId });
            if (!string.IsNullOrWhiteSpace(title)) known.title = title!;
            EditorPrefs.SetString(StoriesKey, JsonUtility.ToJson(stories));

            // Files that failed for want of a key check again with this one.
            if (changed)
            {
                foreach (string path in FindStoryFiles(storyId)) SessionState.EraseString(StatusKey(path));
                StatusChanged?.Invoke();
            }
        }

        internal static void ClearKey(string storyId)
        {
            EditorPrefs.DeleteKey(KeyPrefix + storyId);
            var stories = LoadKnownStories();
            if (stories.items.RemoveAll(s => s.id == storyId) > 0) EditorPrefs.SetString(StoriesKey, JsonUtility.ToJson(stories));
        }

        /// <summary>The stories this machine has a key for, with their titles, to choose from when adding another version.</summary>
        internal static List<KnownStory> GetKnownStories() =>
            LoadKnownStories().items.Where(s => GetKey(s.id).Length > 0).ToList();

        [Serializable]
        internal class KnownStory
        {
            public string id = string.Empty;
            public string title = string.Empty;
        }

        [Serializable]
        private class KnownStoryList
        {
            public List<KnownStory> items = new();
        }

        private static KnownStoryList LoadKnownStories()
        {
            string stored = EditorPrefs.GetString(StoriesKey, string.Empty);
            if (stored.Length == 0) return new KnownStoryList();
            try
            {
                var list = JsonUtility.FromJson<KnownStoryList>(stored) ?? new KnownStoryList();
                list.items ??= new List<KnownStory>();
                return list;
            }
            catch
            {
                return new KnownStoryList();
            }
        }

        // ----- Download -----

        /// <summary>
        /// Gets the key's story and its versions. With <paramref name="storyId"/>, the key must be for that story.
        /// </summary>
        /// <exception cref="StorySyncException">The key doesn't work, or is for another story.</exception>
        internal static async Task<StoryVersions> GetVersionsAsync(string key, string? storyId = null)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new StorySyncException("Paste the sync key from the story's settings in Poetix (Game engines).");

            var response = await StorySyncClient.FetchVersionsAsync(key);
            if (response.Error != StorySyncError.None)
            {
                // A key that was just pasted may simply be copied wrong.
                string message = response.Error == StorySyncError.InvalidKey
                    ? "This sync key doesn't work. Copy the current key from the story's settings in Poetix (Game engines)."
                    : Describe(response.Error);
                throw new StorySyncException(message, needsNewKey: response.Error == StorySyncError.InvalidKey);
            }

            var versions = response.Versions!;
            if (!string.IsNullOrEmpty(storyId) && versions.StoryId != storyId) throw OtherStory(versions.Title);
            return versions;
        }

        /// <summary>
        /// Gets one version of the key's story and checks that this SDK can use it. Returns null when the story didn't
        /// change since <paramref name="etag"/>.
        /// </summary>
        /// <exception cref="StorySyncException">The story couldn't be downloaded or can't be used.</exception>
        internal static async Task<StoryDownload?> DownloadAsync(string key, string versionId, string? etag = null)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new StorySyncException(NoKeyMessage, needsNewKey: true);

            var response = await StorySyncClient.FetchAsync(key, versionId, etag);
            if (response.NotModified) return null;
            if (response.Error != StorySyncError.None) throw ExceptionFor(response.Error, versionId);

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
            return new StoryDownload(response, story, versionId);
        }

        /// <summary>What a failed download means for <paramref name="versionId"/>: a missing snapshot only needs another version.</summary>
        internal static StorySyncException ExceptionFor(StorySyncError error, string versionId)
        {
            if (error == StorySyncError.NotFound && versionId != StorySyncClient.DraftVersion)
            {
                return new StorySyncException(VersionGoneMessage, versionGone: true);
            }
            return new StorySyncException(Describe(error), needsNewKey: error == StorySyncError.InvalidKey);
        }

        internal static string Describe(StorySyncError error) => error switch
        {
            StorySyncError.Offline => "Can't reach Poetix. Check your internet connection, then try again.",
            StorySyncError.InvalidKey => "This story's sync key changed, or sync was turned off. Paste the current key from the story's settings in Poetix (Game engines).",
            StorySyncError.NotFound => "This story was deleted in Poetix.",
            StorySyncError.EmptyStory => "This story has no beats yet. Add some in Poetix, then try again.",
            StorySyncError.RateLimited => "Too many requests to Poetix. Wait a minute, then try again.",
            _ => "Poetix couldn't send the story right now. Try again later."
        };

        private static StorySyncException OtherStory(string title) =>
            new($"This sync key is for \"{title}\", not this story. Paste this story's key from its settings in Poetix (Game engines).", needsNewKey: true);

        /// <summary>A key always belongs to one story, so this only catches a key pasted for another story.</summary>
        private static void EnsureSameStory(StoryDownload download, string storyId)
        {
            if (!string.IsNullOrEmpty(storyId) && download.Story.Id != storyId) throw OtherStory(download.Title);
        }

        // ----- Save -----

        /// <summary>
        /// Saves the story as a new file in <paramref name="folder"/>, named after its title and version, and creates the
        /// folder if it doesn't exist yet.
        /// </summary>
        /// <returns>The new file's path.</returns>
        internal static string AddToProject(StoryDownload download, string key, string folder = DefaultFolder)
        {
            folder = folder.Replace('\\', '/').TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(folder)) CreateFolder(folder);

            // Finding a free name needs the folder to exist.
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{FileName(download.Title, download.Version)}.poetix");
            Save(download, path, key);
            return path;
        }

        private static string FileName(string title, string version) => CharacterPortraitImporter.SanitizeFileName($"{title} - {version}");

        /// <summary>
        /// Saves the story to <paramref name="path"/>, replacing the file if there is one, links it to the story's version in
        /// Poetix and keeps the key on this machine.
        /// </summary>
        internal static void Save(StoryDownload download, string path, string key)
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
                versionId = download.VersionId,
                versionName = download.Response.SnapshotName,
                isSnapshot = download.Response.IsSnapshot,
                snapshotDate = download.Response.SnapshotDate,
                etag = download.Response.ETag,
                updatedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            });
            // One import picks up both the new file and the link.
            importer.SaveAndReimport();

            SetKey(download.Story.Id, key, download.Title);
            SetStatus(path, new SyncStatus { state = SyncState.UpToDate, checkedAt = DateTime.UtcNow.Ticks });
        }

        /// <summary>The version a linked file follows.</summary>
        internal static string VersionOf(StoryImporter.PoetixLink link) =>
            string.IsNullOrEmpty(link.versionId) ? StorySyncClient.DraftVersion : link.versionId;

        internal static string VersionLabel(StoryImporter.PoetixLink link) =>
            StoryDownload.VersionLabel(link.isSnapshot, link.versionName, link.snapshotDate);

        /// <summary>Updates a linked story to the newest content of its own version, with this machine's key for the story.</summary>
        /// <returns>False when the story was already up to date.</returns>
        /// <exception cref="StorySyncException">The story couldn't be downloaded or can't be used. The file is unchanged.</exception>
        internal static async Task<bool> UpdateAsync(string path)
        {
            var importer = LinkedImporter(path);
            var link = importer.Link;
            var download = await Remember(path, DownloadAsync(GetKey(link.storyId), VersionOf(link), link.etag));
            if (download == null)
            {
                await RefreshVersionNameAsync(path, GetKey(link.storyId));
                SetStatus(path, new SyncStatus { state = SyncState.UpToDate, checkedAt = DateTime.UtcNow.Ticks });
                return false;
            }

            EnsureSameStory(download, link.storyId);
            Save(download, path, GetKey(link.storyId));
            return true;
        }

        /// <summary>
        /// Makes a linked story follow another version, downloaded into the same file so scenes that use it keep working.
        /// A file still named after its old version is renamed after the new one.
        /// </summary>
        /// <returns>The file's path, which changes when it was renamed.</returns>
        /// <exception cref="StorySyncException">The version couldn't be downloaded or can't be used. The file is unchanged.</exception>
        internal static async Task<string> ChangeVersionAsync(string path, string versionId)
        {
            var importer = LinkedImporter(path);
            var link = importer.Link;
            string key = GetKey(link.storyId);
            string oldLabel = VersionLabel(link);

            var download = (await DownloadAsync(key, versionId))!;
            EnsureSameStory(download, link.storyId);
            Save(download, path, key);

            if (Path.GetFileNameWithoutExtension(path) != FileName(download.Title, oldLabel)) return path;
            string newName = FileName(download.Title, download.Version);
            if (newName == Path.GetFileNameWithoutExtension(path)) return path;
            // A name that's taken leaves the file as it is.
            if (AssetDatabase.RenameAsset(path, newName).Length > 0) return path;
            return $"{Path.GetDirectoryName(path)!.Replace('\\', '/')}/{newName}.poetix";
        }

        /// <summary>
        /// Links a story file that isn't linked yet, e.g. one exported from the app by hand, to a version of its story, and
        /// updates it to that version.
        /// </summary>
        /// <exception cref="StorySyncException">The key is for another story, or the version couldn't be downloaded.</exception>
        internal static async Task LinkAsync(string path, string key, string versionId)
        {
            if (AssetImporter.GetAtPath(path) is not StoryImporter) throw new StorySyncException("This isn't a Poetix story file.");
            var download = (await DownloadAsync(key, versionId))!;
            EnsureSameStory(download, StoryIdInFile(path));
            Save(download, path, key);
        }

        /// <summary>Saves a pasted key for a story after checking with Poetix that it works and is that story's.</summary>
        /// <exception cref="StorySyncException">The key doesn't work, or is for another story.</exception>
        internal static async Task<StoryVersions> SaveKeyAsync(string storyId, string key)
        {
            var versions = await GetVersionsAsync(key, storyId);
            SetKey(storyId, key, versions.Title);
            return versions;
        }

        /// <summary>
        /// Keeps a snapshot file's name up to date. Renaming a snapshot in the app doesn't change its content, so the story
        /// route answers "not modified" and only the versions list has the new name. Says nothing when the list can't be had:
        /// the name is only a label.
        /// </summary>
        private static async Task RefreshVersionNameAsync(string path, string key)
        {
            if (AssetImporter.GetAtPath(path) is not StoryImporter { IsLinked: true } importer || !importer.Link.isSnapshot) return;

            var response = await StorySyncClient.FetchVersionsAsync(key);
            var version = response.Versions?.Versions.Find(v => v.Id == VersionOf(importer.Link));
            if (version == null || response.Versions!.StoryId != importer.Link.storyId || version.Name == importer.Link.versionName) return;

            // The file may have been re-imported while waiting, which replaces its importer.
            if (AssetImporter.GetAtPath(path) is not StoryImporter { IsLinked: true } current) return;
            current.Link.versionName = version.Name;
            EditorUtility.SetDirty(current);
            // Only the .meta changes, so nothing needs importing again.
            AssetDatabase.WriteImportSettingsIfDirty(path);
        }

        private static StoryImporter LinkedImporter(string path)
        {
            if (AssetImporter.GetAtPath(path) is not StoryImporter importer) throw new StorySyncException("This isn't a Poetix story file.");
            if (!importer.IsLinked) throw new StorySyncException("This story isn't linked to Poetix yet.");
            return importer;
        }

        /// <summary>Keeps a failure that needs the person's help in the file's status, so its Inspector shows the way forward.</summary>
        private static async Task<T> Remember<T>(string path, Task<T> task)
        {
            try
            {
                return await task;
            }
            catch (StorySyncException ex) when (ex.NeedsNewKey || ex.VersionGone)
            {
                SetStatus(path, new SyncStatus
                {
                    state = SyncState.Failed,
                    checkedAt = DateTime.UtcNow.Ticks,
                    message = ex.Message,
                    needsNewKey = ex.NeedsNewKey,
                    versionGone = ex.VersionGone
                });
                throw;
            }
        }

        /// <summary>
        /// The .poetix files in the project that hold this story, linked or not. With <paramref name="versionId"/>, only the
        /// linked files that follow that version.
        /// </summary>
        internal static List<string> FindStoryFiles(string storyId, string? versionId = null)
        {
            var paths = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(StoryAsset)))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".poetix", StringComparison.OrdinalIgnoreCase)) continue;
                var importer = AssetImporter.GetAtPath(path) as StoryImporter;
                bool linked = importer != null && importer.IsLinked;
                string id = linked ? importer!.Link.storyId : StoryIdInFile(path);
                if (id != storyId) continue;
                if (versionId != null && (!linked || VersionOf(importer!.Link) != versionId)) continue;
                paths.Add(path);
            }
            return paths;
        }

        internal static string StoryIdInFile(string path)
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
            public bool needsNewKey;
            public bool versionGone;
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
        /// Asks Poetix whether the file's version changed, at most every few minutes unless <paramref name="force"/> is set.
        /// Only checks: the file is updated when the person asks for it. Skipped when this machine has no key for the story.
        /// </summary>
        internal static async Task CheckAsync(string path, bool force = false)
        {
            if (AssetImporter.GetAtPath(path) is not StoryImporter { IsLinked: true } importer) return;
            var link = importer.Link;
            string key = GetKey(link.storyId);
            if (key.Length == 0) return;

            var status = GetStatus(path);
            var sinceLastCheck = DateTime.UtcNow - new DateTime(status.checkedAt, DateTimeKind.Utc);
            // A check stopped by a script reload stays marked as running, so an old one is started again.
            if (status.state == SyncState.Checking && sinceLastCheck < TimeSpan.FromMinutes(1)) return;
            if (!force && status.state != SyncState.Unknown && status.state != SyncState.Checking && sinceLastCheck < CheckInterval) return;

            string etag = link.etag;
            string versionId = VersionOf(link);
            SetStatus(path, new SyncStatus { state = SyncState.Checking, checkedAt = DateTime.UtcNow.Ticks });

            var result = new SyncStatus { checkedAt = DateTime.UtcNow.Ticks };
            try
            {
                var response = await StorySyncClient.FetchAsync(key, versionId, etag);
                if (response.NotModified)
                {
                    result.state = SyncState.UpToDate;
                }
                else if (response.Error != StorySyncError.None)
                {
                    var error = ExceptionFor(response.Error, versionId);
                    result.state = SyncState.Failed;
                    result.message = error.Message;
                    result.needsNewKey = error.NeedsNewKey;
                    result.versionGone = error.VersionGone;
                }
                else
                {
                    result.state = response.ETag == etag ? SyncState.UpToDate : SyncState.UpdateAvailable;
                }
                if (result.state == SyncState.UpToDate) await RefreshVersionNameAsync(path, key);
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
