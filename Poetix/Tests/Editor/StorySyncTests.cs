#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using PoetixSDK.Editor;
using UnityEditor;
using UnityEngine.TestTools;

namespace PoetixSDK.Tests.Editor
{
    /// <summary>Getting stories from the Poetix app with a sync key. The app is replaced by a fake, so no test uses the network.</summary>
    public class StorySyncTests
    {
        private const string Folder = "Assets/PoetixSyncTests";
        private const string StoryPath = Folder + "/SyncStory.poetix";
        private const string StoryId = "sync_story";
        private const string Key = "pxs_test_key";
        private const string OtherId = "other_story";
        private const string OtherKey = "pxs_other_key";
        private const string Draft = "draft";
        private const string Snapshot = "snap_alpha";

        private FakeApp _app = null!;

        [SetUp]
        public void SetUp()
        {
            Clean();
            AssetDatabase.CreateFolder("Assets", "PoetixSyncTests");
            _app = new FakeApp();
            _app.AddStory(Key, StoryId, "Sync");
            _app.Serve(Key, Draft, StoryJson(), "\"v1\"");
            StorySyncClient.HandlerFactory = () => _app;
        }

        [TearDown]
        public void TearDown()
        {
            StorySyncClient.HandlerFactory = null;
            Clean();
        }

        private static void Clean()
        {
            StorySync.ClearKey(StoryId);
            StorySync.ClearKey(OtherId);
            AssetDatabase.DeleteAsset(Folder);
        }

        private static string StoryJson(string storyId = StoryId, string title = "Sync", string line = "Hello",
                                        int formatVersion = 1, string secondBeatId = "second") => @"{
  ""formatVersion"": " + formatVersion + @",
  ""story"": { ""_id"": """ + storyId + @""", ""title"": """ + title + @""", ""characters"": [], ""scenes"": [], ""blackboard"": [] },
  ""beats"": [
    { ""_id"": ""root"", ""name"": ""Opening"", ""storyId"": """ + storyId + @""", ""sceneId"": ""s"", ""autoChoice"": false,
      ""lines"": [ { ""id"": ""l1"", ""characterId"": """", ""txt"": """ + line + @""", ""order"": ""a0"", ""logic"": ""&&"", ""conditions"": [], ""results"": [] } ],
      ""choices"": [] },
    { ""_id"": """ + secondBeatId + @""", ""name"": ""Second"", ""storyId"": """ + storyId + @""", ""sceneId"": ""s"", ""autoChoice"": false,
      ""lines"": [], ""choices"": [] } ]
}";

        /// <summary>Waits for an async call while the Editor keeps running, so its continuations can run.</summary>
        private static IEnumerator Wait(Task task)
        {
            while (!task.IsCompleted) yield return null;
        }

        private static string FileText(string path = StoryPath) => File.ReadAllText(path);

        private static StoryImporter Importer(string path = StoryPath) => (StoryImporter)AssetImporter.GetAtPath(path);

        private static StorySyncException Error(Task task)
        {
            Assert.IsTrue(task.IsFaulted, "the call should have failed");
            return (StorySyncException)task.Exception!.InnerException!;
        }

        /// <summary>Saves a version of the story at <paramref name="path"/>, the way the Add Story window does.</summary>
        private static IEnumerator Add(string path = StoryPath, string versionId = Draft, string key = Key)
        {
            var download = StorySync.DownloadAsync(key, versionId);
            yield return Wait(download);
            StorySync.Save(download.Result!, path, key);
        }

        // ----- Adding -----

        [UnityTest]
        public IEnumerator Save_WritesTheStoryAndLinksItsVersion()
        {
            yield return Add();

            Assert.AreEqual(StoryJson(), FileText());
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<StoryAsset>(StoryPath));
            var link = Importer().Link;
            Assert.AreEqual(StoryId, link.storyId);
            Assert.AreEqual(Draft, link.versionId);
            Assert.IsFalse(link.isSnapshot);
            Assert.AreEqual("\"v1\"", link.etag);
            Assert.AreEqual("Bearer " + Key, _app.LastAuthorization);
            Assert.AreEqual(Draft, _app.LastVersion);
            Assert.AreEqual("unity", _app.LastEngine);
        }

        [UnityTest]
        public IEnumerator AddToProject_CreatesAMissingFolder_AndNamesTheFileAfterTheVersion()
        {
            const string newFolder = Folder + "/Not/There";
            _app.Serve(Key, Draft, StoryJson(title: "My Story"), "\"v1\"");
            _app.Serve(Key, Snapshot, StoryJson(title: "My Story"), "\"s1\"", name: "Alpha");

            var draft = StorySync.DownloadAsync(Key, Draft);
            yield return Wait(draft);
            var snapshot = StorySync.DownloadAsync(Key, Snapshot);
            yield return Wait(snapshot);

            Assert.AreEqual(newFolder + "/My_Story_-_Live_draft.poetix", StorySync.AddToProject(draft.Result!, Key, newFolder));
            Assert.AreEqual(newFolder + "/My_Story_-_Alpha.poetix", StorySync.AddToProject(snapshot.Result!, Key, newFolder));
        }

        [UnityTest]
        public IEnumerator Save_KeepsTheKeyOutOfTheProject()
        {
            yield return Add();

            Assert.AreEqual(Key, StorySync.GetKey(StoryId));
            Assert.AreEqual(Key, EditorPrefs.GetString("Poetix.Sync.Key." + StoryId));
            StringAssert.DoesNotContain(Key, File.ReadAllText(StoryPath + ".meta"));
        }

        [UnityTest]
        public IEnumerator Save_RemembersTheStoryForTheAddWindow()
        {
            yield return Add();

            var known = StorySync.GetKnownStories().Single(s => s.id == StoryId);
            Assert.AreEqual("Sync", known.title);
        }

        [UnityTest]
        public IEnumerator GetVersions_ListsTheLiveDraftThenSnapshots()
        {
            _app.Serve(Key, Snapshot, StoryJson(), "\"s1\"", name: "Alpha");

            var versions = StorySync.GetVersionsAsync(Key);
            yield return Wait(versions);

            Assert.AreEqual(StoryId, versions.Result.StoryId);
            Assert.AreEqual("Sync", versions.Result.Title);
            CollectionAssert.AreEqual(new[] { "Live draft", "Alpha" }, versions.Result.Versions.Select(v => v.Label));
            Assert.IsTrue(versions.Result.Versions[1].IsSnapshot);
        }

        [UnityTest]
        public IEnumerator GetVersions_WithAWrongKey_SaysSo()
        {
            var versions = StorySync.GetVersionsAsync("pxs_wrong");
            yield return Wait(versions);

            StringAssert.Contains("doesn't work", Error(versions).Message);
        }

        [UnityTest]
        public IEnumerator SnapshotName_WithAnyCharacters_SurvivesTheHeader()
        {
            const string name = "Ébauche ✨ «2»";
            _app.Serve(Key, Snapshot, StoryJson(), "\"s1\"", name: name);

            yield return Add(versionId: Snapshot);

            Assert.AreEqual(name, Importer().Link.versionName);
            Assert.AreEqual(Snapshot, Importer().Link.versionId);
            Assert.AreEqual(name, StorySync.VersionLabel(Importer().Link));
        }

        [UnityTest]
        public IEnumerator SnapshotRenamedInTheApp_GetsItsNewNameWhenChecked()
        {
            string snapshotJson = StoryJson(line: "Alpha");
            _app.Serve(Key, Snapshot, snapshotJson, "\"s1\"", name: "Alpha");
            yield return Add(versionId: Snapshot);
            // Renaming doesn't change the content, so the story route says nothing changed.
            _app.Serve(Key, Snapshot, snapshotJson, "\"s1\"", name: "Beta");

            yield return Wait(StorySync.CheckAsync(StoryPath, force: true));

            Assert.AreEqual(StorySync.SyncState.UpToDate, StorySync.GetStatus(StoryPath).state);
            Assert.AreEqual("Beta", Importer().Link.versionName);
            StringAssert.Contains("Beta", File.ReadAllText(StoryPath + ".meta"));
            Assert.AreEqual(snapshotJson, FileText());
        }

        // ----- Updating -----

        [UnityTest]
        public IEnumerator Update_BringsInTheNewContent()
        {
            yield return Add();
            string changed = StoryJson(line: "Changed in the app");
            _app.Serve(Key, Draft, changed, "\"v2\"");

            var update = StorySync.UpdateAsync(StoryPath);
            yield return Wait(update);

            Assert.IsTrue(update.Result);
            Assert.AreEqual(changed, FileText());
            Assert.AreEqual("\"v2\"", Importer().Link.etag);
            Assert.AreEqual("\"v1\"", _app.LastIfNoneMatch, "the version in the project is sent, so an unchanged story isn't sent again");
        }

        [UnityTest]
        public IEnumerator Update_WhenNothingChanged_LeavesTheFile()
        {
            yield return Add();

            var update = StorySync.UpdateAsync(StoryPath);
            yield return Wait(update);

            Assert.IsFalse(update.Result);
            Assert.AreEqual(StoryJson(), FileText());
            Assert.AreEqual(StorySync.SyncState.UpToDate, StorySync.GetStatus(StoryPath).state);
        }

        [UnityTest]
        public IEnumerator TwoVersions_EachUpdatesOnlyItsOwn()
        {
            const string snapshotPath = Folder + "/Alpha.poetix";
            string snapshotJson = StoryJson(line: "Alpha");
            _app.Serve(Key, Snapshot, snapshotJson, "\"s1\"", name: "Alpha");
            yield return Add();
            yield return Add(snapshotPath, Snapshot);

            string changed = StoryJson(line: "Changed in the draft");
            _app.Serve(Key, Draft, changed, "\"v2\"");
            var draftUpdate = StorySync.UpdateAsync(StoryPath);
            yield return Wait(draftUpdate);
            var snapshotUpdate = StorySync.UpdateAsync(snapshotPath);
            yield return Wait(snapshotUpdate);

            Assert.IsTrue(draftUpdate.Result);
            Assert.IsFalse(snapshotUpdate.Result);
            Assert.AreEqual(changed, FileText());
            Assert.AreEqual(snapshotJson, FileText(snapshotPath));
            Assert.AreEqual(Snapshot, _app.LastVersion);
        }

        [UnityTest]
        public IEnumerator Update_WithAChangedKey_LeavesTheFile()
        {
            yield return Add();
            _app.ReplaceKey(Key, "pxs_regenerated");
            yield return FailsAndLeavesTheFile("sync key changed");
        }

        [UnityTest]
        public IEnumerator Update_WithADeletedStory_LeavesTheFile()
        {
            yield return Add();
            _app.Remove(Key, Draft);
            yield return FailsAndLeavesTheFile("story was deleted");
        }

        [UnityTest]
        public IEnumerator Update_WithANewerFormat_LeavesTheFile()
        {
            yield return Add();
            _app.Serve(Key, Draft, StoryJson(formatVersion: 99), "\"v2\"");
            yield return FailsAndLeavesTheFile("newer version");
        }

        [UnityTest]
        public IEnumerator Update_WithStoryErrors_LeavesTheFile()
        {
            yield return Add();
            _app.Serve(Key, Draft, StoryJson(secondBeatId: "root"), "\"v2\"");
            yield return FailsAndLeavesTheFile("problems");
        }

        private static IEnumerator FailsAndLeavesTheFile(string expectedMessage, string path = StoryPath, string? expectedJson = null)
        {
            string etag = Importer(path).Link.etag;
            var update = StorySync.UpdateAsync(path);
            yield return Wait(update);

            StringAssert.Contains(expectedMessage, Error(update).Message);
            Assert.AreEqual(expectedJson ?? StoryJson(), FileText(path));
            Assert.AreEqual(etag, Importer(path).Link.etag);
        }

        [UnityTest]
        public IEnumerator Update_WithAChangedKey_AsksForTheCurrentOne()
        {
            yield return Add();
            _app.ReplaceKey(Key, "pxs_regenerated");

            var update = StorySync.UpdateAsync(StoryPath);
            yield return Wait(update);
            Assert.IsTrue(Error(update).NeedsNewKey);
            Assert.IsTrue(StorySync.GetStatus(StoryPath).needsNewKey);

            yield return Wait(StorySync.CheckAsync(StoryPath, force: true));
            Assert.IsTrue(StorySync.GetStatus(StoryPath).needsNewKey);
        }

        [UnityTest]
        public IEnumerator Update_WithADeletedSnapshot_AsksForAnotherVersion()
        {
            string snapshotJson = StoryJson(line: "Alpha");
            _app.Serve(Key, Snapshot, snapshotJson, "\"s1\"", name: "Alpha");
            yield return Add(versionId: Snapshot);
            _app.Remove(Key, Snapshot);

            yield return FailsAndLeavesTheFile("Choose another version", expectedJson: snapshotJson);
            Assert.IsTrue(StorySync.GetStatus(StoryPath).versionGone);
            Assert.IsFalse(StorySync.GetStatus(StoryPath).needsNewKey);
        }

        [UnityTest]
        public IEnumerator Update_WhenOffline_SaysSo()
        {
            yield return Add();
            _app.Fail = true;

            var update = StorySync.UpdateAsync(StoryPath);
            yield return Wait(update);

            var error = Error(update);
            StringAssert.Contains("Can't reach Poetix", error.Message);
            Assert.IsFalse(error.NeedsNewKey, "the same key works again once back online");
        }

        [UnityTest]
        public IEnumerator GetVersions_FromAServerWithoutTheRoute_DoesNotSayTheStoryWasDeleted()
        {
            _app.NoRoutes = true;

            var versions = StorySync.GetVersionsAsync("pxs_random");
            yield return Wait(versions);

            var error = Error(versions);
            StringAssert.Contains("couldn't send the story", error.Message);
            Assert.IsFalse(error.NeedsNewKey);
        }

        [UnityTest]
        public IEnumerator Update_FromAServerWithoutTheRoute_DoesNotSayTheSnapshotWasDeleted()
        {
            string snapshotJson = StoryJson(line: "Alpha");
            _app.Serve(Key, Snapshot, snapshotJson, "\"s1\"", name: "Alpha");
            yield return Add(versionId: Snapshot);
            _app.NoRoutes = true;

            yield return FailsAndLeavesTheFile("couldn't send the story", expectedJson: snapshotJson);
            Assert.IsFalse(StorySync.GetStatus(StoryPath).versionGone);
        }

        // ----- Keys -----

        [UnityTest]
        public IEnumerator NoKeyOnThisMachine_SkipsTheCheck_AndUpdateAsksForIt()
        {
            yield return Add();
            // A teammate who pulled the project has the link but not the key.
            StorySync.ClearKey(StoryId);
            int requests = _app.Requests;

            yield return Wait(StorySync.CheckAsync(StoryPath, force: true));
            Assert.AreEqual(requests, _app.Requests, "nothing is asked without a key");

            var update = StorySync.UpdateAsync(StoryPath);
            yield return Wait(update);
            Assert.IsTrue(Error(update).NeedsNewKey);
            Assert.AreEqual(requests, _app.Requests);
        }

        [UnityTest]
        public IEnumerator AKeySavedOnce_WorksForEveryFileOfTheStory()
        {
            const string snapshotPath = Folder + "/Alpha.poetix";
            _app.Serve(Key, Snapshot, StoryJson(line: "Alpha"), "\"s1\"", name: "Alpha");
            yield return Add();
            yield return Add(snapshotPath, Snapshot);
            StorySync.ClearKey(StoryId);

            yield return Wait(StorySync.SaveKeyAsync(StoryId, Key));
            _app.Serve(Key, Draft, StoryJson(line: "New draft"), "\"v2\"");
            _app.Serve(Key, Snapshot, StoryJson(line: "New alpha"), "\"s2\"", name: "Alpha");
            var draftUpdate = StorySync.UpdateAsync(StoryPath);
            yield return Wait(draftUpdate);
            var snapshotUpdate = StorySync.UpdateAsync(snapshotPath);
            yield return Wait(snapshotUpdate);

            Assert.IsTrue(draftUpdate.Result);
            Assert.IsTrue(snapshotUpdate.Result);
        }

        [UnityTest]
        public IEnumerator SaveKey_RejectsAKeyForAnotherStoryWithTheSameTitle()
        {
            _app.AddStory(OtherKey, OtherId, "Sync");
            _app.Serve(OtherKey, Draft, StoryJson(storyId: OtherId), "\"o1\"");
            yield return Add();

            var save = StorySync.SaveKeyAsync(StoryId, OtherKey);
            yield return Wait(save);

            StringAssert.Contains("not this story", Error(save).Message);
            Assert.AreEqual(Key, StorySync.GetKey(StoryId));
        }

        [UnityTest]
        public IEnumerator StoriesWithTheSameTitle_GetSeparateFilesAndKeys()
        {
            _app.AddStory(OtherKey, OtherId, "Sync");
            string otherJson = StoryJson(storyId: OtherId, line: "Other");
            _app.Serve(OtherKey, Draft, otherJson, "\"o1\"");

            var first = StorySync.DownloadAsync(Key, Draft);
            yield return Wait(first);
            var second = StorySync.DownloadAsync(OtherKey, Draft);
            yield return Wait(second);
            string firstPath = StorySync.AddToProject(first.Result!, Key, Folder);
            string secondPath = StorySync.AddToProject(second.Result!, OtherKey, Folder);

            Assert.AreNotEqual(firstPath, secondPath);
            Assert.AreEqual(StoryJson(), FileText(firstPath));
            Assert.AreEqual(otherJson, FileText(secondPath));
            Assert.AreEqual(Key, StorySync.GetKey(StoryId));
            Assert.AreEqual(OtherKey, StorySync.GetKey(OtherId));

            _app.Serve(OtherKey, Draft, StoryJson(storyId: OtherId, line: "Other changed"), "\"o2\"");
            var update = StorySync.UpdateAsync(firstPath);
            yield return Wait(update);
            Assert.IsFalse(update.Result, "the first story didn't change");
            Assert.AreEqual(StoryJson(), FileText(firstPath));
        }

        // ----- Changing version and linking -----

        [UnityTest]
        public IEnumerator ChangeVersion_KeepsTheFileAndRenamesIt()
        {
            string snapshotJson = StoryJson(line: "Alpha");
            _app.Serve(Key, Snapshot, snapshotJson, "\"s1\"", name: "Alpha");
            var download = StorySync.DownloadAsync(Key, Draft);
            yield return Wait(download);
            string path = StorySync.AddToProject(download.Result!, Key, Folder);
            string guid = AssetDatabase.AssetPathToGUID(path);

            var change = StorySync.ChangeVersionAsync(path, Snapshot);
            yield return Wait(change);

            Assert.AreEqual(Folder + "/Sync_-_Alpha.poetix", change.Result);
            Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(change.Result), "scenes that use the story keep working");
            Assert.AreEqual(snapshotJson, FileText(change.Result));
            Assert.AreEqual(Snapshot, Importer(change.Result).Link.versionId);
            Assert.AreEqual("Alpha", Importer(change.Result).Link.versionName);
            Assert.IsNull(_app.LastIfNoneMatch, "another version is always downloaded");
        }

        [UnityTest]
        public IEnumerator ChangeVersion_KeepsANameThePersonChose()
        {
            _app.Serve(Key, Snapshot, StoryJson(line: "Alpha"), "\"s1\"", name: "Alpha");
            yield return Add();

            var change = StorySync.ChangeVersionAsync(StoryPath, Snapshot);
            yield return Wait(change);

            Assert.AreEqual(StoryPath, change.Result);
            Assert.AreEqual(Snapshot, Importer().Link.versionId);
        }

        [UnityTest]
        public IEnumerator Link_LinksAFileExportedByHand()
        {
            File.WriteAllText(StoryPath, StoryJson(line: "Exported"));
            AssetDatabase.ImportAsset(StoryPath);

            var link = StorySync.LinkAsync(StoryPath, Key, Draft);
            yield return Wait(link);

            Assert.IsFalse(link.IsFaulted);
            Assert.AreEqual(StoryJson(), FileText());
            Assert.AreEqual(StoryId, Importer().Link.storyId);
            Assert.AreEqual(Key, StorySync.GetKey(StoryId));
        }

        [UnityTest]
        public IEnumerator Link_RejectsAKeyForAnotherStory()
        {
            _app.AddStory(OtherKey, OtherId, "Sync");
            _app.Serve(OtherKey, Draft, StoryJson(storyId: OtherId), "\"o1\"");
            string exported = StoryJson(line: "Exported");
            File.WriteAllText(StoryPath, exported);
            AssetDatabase.ImportAsset(StoryPath);

            var link = StorySync.LinkAsync(StoryPath, OtherKey, Draft);
            yield return Wait(link);

            StringAssert.Contains("not this story", Error(link).Message);
            Assert.AreEqual(exported, FileText());
            Assert.IsFalse(Importer().IsLinked);
            Assert.AreEqual(string.Empty, StorySync.GetKey(OtherId));
        }

        // ----- Checking -----

        [UnityTest]
        public IEnumerator Check_FindsAnUpdate_WithoutChangingTheFile()
        {
            yield return Add();
            _app.Serve(Key, Draft, StoryJson(line: "Changed"), "\"v2\"");

            yield return Wait(StorySync.CheckAsync(StoryPath, force: true));

            Assert.AreEqual(StorySync.SyncState.UpdateAvailable, StorySync.GetStatus(StoryPath).state);
            Assert.AreEqual(StoryJson(), FileText());
        }

        [UnityTest]
        public IEnumerator FindStoryFiles_FindsTheStoryAndItsVersions()
        {
            const string snapshotPath = Folder + "/Alpha.poetix";
            _app.Serve(Key, Snapshot, StoryJson(line: "Alpha"), "\"s1\"", name: "Alpha");
            yield return Add();
            yield return Add(snapshotPath, Snapshot);

            CollectionAssert.AreEquivalent(new[] { StoryPath, snapshotPath }, StorySync.FindStoryFiles(StoryId));
            CollectionAssert.AreEqual(new[] { snapshotPath }, StorySync.FindStoryFiles(StoryId, Snapshot));
            CollectionAssert.IsEmpty(StorySync.FindStoryFiles(OtherId));
        }

        /// <summary>Answers like the Poetix app's sync routes, for any number of stories, each with its own key.</summary>
        private sealed class FakeApp : HttpMessageHandler
        {
            private sealed class FakeVersion
            {
                public string Body = string.Empty;
                public string ETag = string.Empty;
                public string? Name;
            }

            private sealed class FakeStory
            {
                public string Id = string.Empty;
                public string Title = string.Empty;
                // The draft first, then snapshots in the order they were served.
                public readonly List<KeyValuePair<string, FakeVersion>> Versions = new();
            }

            private readonly Dictionary<string, FakeStory> _byKey = new();

            public bool Fail { get; set; }
            /// <summary>Like a server that doesn't have the sync routes: every request gets a 404 web page.</summary>
            public bool NoRoutes { get; set; }
            public int Requests { get; private set; }
            public string? LastAuthorization { get; private set; }
            public string? LastIfNoneMatch { get; private set; }
            public string? LastVersion { get; private set; }
            public string? LastEngine { get; private set; }

            public void AddStory(string key, string id, string title) => _byKey[key] = new FakeStory { Id = id, Title = title };

            public void Serve(string key, string versionId, string body, string etag, string? name = null)
            {
                var story = _byKey[key];
                story.Versions.RemoveAll(v => v.Key == versionId);
                var version = new KeyValuePair<string, FakeVersion>(versionId, new FakeVersion { Body = body, ETag = etag, Name = name });
                if (versionId == Draft) story.Versions.Insert(0, version);
                else story.Versions.Add(version);
            }

            public void Remove(string key, string versionId) => _byKey[key].Versions.RemoveAll(v => v.Key == versionId);

            /// <summary>Like regenerating the key in the app: the old one stops working.</summary>
            public void ReplaceKey(string oldKey, string newKey)
            {
                _byKey[newKey] = _byKey[oldKey];
                _byKey.Remove(oldKey);
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                if (Fail) throw new HttpRequestException("No connection");
                Requests++;
                if (NoRoutes) return Respond(HttpStatusCode.NotFound, "<html>Page not found</html>", "text/html");

                LastAuthorization = request.Headers.TryGetValues("Authorization", out var auth) ? string.Join(",", auth) : null;
                LastIfNoneMatch = request.Headers.TryGetValues("If-None-Match", out var match) ? string.Join(",", match) : null;
                string key = LastAuthorization?.StartsWith("Bearer ") == true ? LastAuthorization.Substring(7) : string.Empty;
                if (!_byKey.TryGetValue(key, out var story)) return Respond(HttpStatusCode.Unauthorized);

                string route = request.RequestUri!.AbsolutePath;
                if (route == StorySyncClient.VersionsRoute) return Respond(HttpStatusCode.OK, VersionsJson(story));
                if (route != StorySyncClient.StoryRoute) return Respond(HttpStatusCode.NotFound, "<html>Page not found</html>", "text/html");

                var query = Query(request.RequestUri);
                LastVersion = query.TryGetValue("version", out var v) ? v : null;
                LastEngine = query.TryGetValue("engine", out var e) ? e : null;
                if (LastVersion == null) return Respond(HttpStatusCode.BadRequest);

                var found = story.Versions.FirstOrDefault(x => x.Key == LastVersion).Value;
                if (found == null) return Respond(HttpStatusCode.NotFound, NotFoundJson);
                if (LastIfNoneMatch == found.ETag) return Respond(HttpStatusCode.NotModified);

                var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(found.Body, Encoding.UTF8, "application/json") };
                response.Headers.TryAddWithoutValidation("ETag", found.ETag);
                bool isSnapshot = LastVersion != Draft;
                response.Headers.TryAddWithoutValidation("X-Poetix-Version", isSnapshot ? "snapshot" : "draft");
                if (isSnapshot)
                {
                    response.Headers.TryAddWithoutValidation("X-Poetix-Snapshot-Id", LastVersion);
                    response.Headers.TryAddWithoutValidation("X-Poetix-Snapshot-Name", Uri.EscapeDataString(found.Name ?? string.Empty));
                    response.Headers.TryAddWithoutValidation("X-Poetix-Snapshot-Date", "2026-11-02T10:00:00Z");
                }
                return Task.FromResult(response);
            }

            private const string NotFoundJson = @"{ ""error"": ""Story not found"", ""code"": ""not_found"" }";

            private static Task<HttpResponseMessage> Respond(HttpStatusCode status, string body = "", string type = "application/json") =>
                Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, type) });

            private static Dictionary<string, string> Query(Uri uri)
            {
                var values = new Dictionary<string, string>();
                foreach (string pair in uri.Query.TrimStart('?').Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int equals = pair.IndexOf('=');
                    if (equals > 0) values[Uri.UnescapeDataString(pair.Substring(0, equals))] = Uri.UnescapeDataString(pair.Substring(equals + 1));
                }
                return values;
            }

            private static string VersionsJson(FakeStory story)
            {
                var versions = story.Versions.Select(v => v.Key == Draft
                    ? @"{ ""id"": ""draft"", ""type"": ""draft"", ""name"": ""Live draft"" }"
                    : $@"{{ ""id"": ""{v.Key}"", ""type"": ""snapshot"", ""name"": ""{v.Value.Name}"", ""createdAt"": ""2026-11-01T10:00:00Z"", ""updatedAt"": ""2026-11-02T10:00:00Z"" }}");
                return $@"{{ ""story"": {{ ""id"": ""{story.Id}"", ""title"": ""{story.Title}"" }}, ""versions"": [ {string.Join(", ", versions)} ] }}";
            }
        }
    }
}
