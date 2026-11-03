#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    /// <summary>Getting stories from the Poetix app with a code. The app is replaced by a fake, so no test uses the network.</summary>
    public class StorySyncTests
    {
        private const string Folder = "Assets/PoetixSyncTests";
        private const string StoryPath = Folder + "/SyncStory.poetix";
        private const string Code = "pxs_test_code";

        private FakeApp _app = null!;

        [SetUp]
        public void SetUp()
        {
            Clean();
            AssetDatabase.CreateFolder("Assets", "PoetixSyncTests");
            _app = new FakeApp();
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
            if (File.Exists(StoryPath)) StorySync.ClearCode(StoryPath);
            AssetDatabase.DeleteAsset(Folder);
        }

        private static string StoryJson(string storyId = "sync_story", string title = "Sync", string line = "Hello",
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

        private static string FileText() => File.ReadAllText(StoryPath);

        private static StoryImporter Importer() => (StoryImporter)AssetImporter.GetAtPath(StoryPath);

        /// <summary>Adds the story the way the Add Story window does.</summary>
        private IEnumerator AddStory(string json)
        {
            _app.Respond(HttpStatusCode.OK, json, "\"v1\"");
            var download = StorySync.DownloadAsync(Code);
            yield return Wait(download);
            StorySync.Save(download.Result!, StoryPath, Code);
        }

        [UnityTest]
        public IEnumerator Save_WritesTheStoryAndLinksIt()
        {
            string json = StoryJson();
            yield return AddStory(json);

            Assert.AreEqual(json, FileText());
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<StoryAsset>(StoryPath));
            Assert.AreEqual("sync_story", Importer().Link.storyId);
            Assert.AreEqual("\"v1\"", Importer().Link.etag);
            Assert.AreEqual("Bearer " + Code, _app.LastAuthorization);
        }

        [UnityTest]
        public IEnumerator AddToProject_CreatesAMissingFolder()
        {
            const string newFolder = Folder + "/Not/There";
            _app.Respond(HttpStatusCode.OK, StoryJson(title: "My Story"), "\"v1\"");
            var download = StorySync.DownloadAsync(Code);
            yield return Wait(download);

            string path = StorySync.AddToProject(download.Result!, Code, newFolder);

            Assert.AreEqual(newFolder + "/My_Story.poetix", path);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<StoryAsset>(path));
            StorySync.ClearCode(path);
        }

        [UnityTest]
        public IEnumerator Save_KeepsTheCodeOutOfTheProject()
        {
            yield return AddStory(StoryJson());

            Assert.AreEqual(Code, StorySync.GetCode(StoryPath));
            StringAssert.DoesNotContain(Code, File.ReadAllText(StoryPath + ".meta"));
        }

        [UnityTest]
        public IEnumerator Update_BringsInTheNewVersion()
        {
            yield return AddStory(StoryJson());
            string changed = StoryJson(line: "Changed in the app");
            _app.Respond(HttpStatusCode.OK, changed, "\"v2\"");

            var update = StorySync.UpdateAsync(StoryPath, Code, _ => true);
            yield return Wait(update);

            Assert.IsTrue(update.Result);
            Assert.AreEqual(changed, FileText());
            Assert.AreEqual("\"v2\"", Importer().Link.etag);
            Assert.AreEqual("\"v1\"", _app.LastIfNoneMatch, "the version in the project is sent, so an unchanged story isn't sent again");
        }

        [UnityTest]
        public IEnumerator Update_WhenNothingChanged_LeavesTheFile()
        {
            string json = StoryJson();
            yield return AddStory(json);
            _app.Respond(HttpStatusCode.NotModified, string.Empty);

            var update = StorySync.UpdateAsync(StoryPath, Code, _ => true);
            yield return Wait(update);

            Assert.IsFalse(update.Result);
            Assert.AreEqual(json, FileText());
            Assert.AreEqual(StorySync.SyncState.UpToDate, StorySync.GetStatus(StoryPath).state);
        }

        [UnityTest]
        public IEnumerator Update_WithARevokedCode_LeavesTheFile() => FailsAndLeavesTheFile(HttpStatusCode.Unauthorized, string.Empty, "revoked");

        [UnityTest]
        public IEnumerator Update_WithADeletedSnapshot_LeavesTheFile() => FailsAndLeavesTheFile(HttpStatusCode.NotFound, string.Empty, "deleted");

        [UnityTest]
        public IEnumerator Update_WithANewerFormat_LeavesTheFile() => FailsAndLeavesTheFile(HttpStatusCode.OK, StoryJson(formatVersion: 99), "newer version");

        [UnityTest]
        public IEnumerator Update_WithStoryErrors_LeavesTheFile() => FailsAndLeavesTheFile(HttpStatusCode.OK, StoryJson(secondBeatId: "root"), "problems");

        private IEnumerator FailsAndLeavesTheFile(HttpStatusCode status, string body, string expectedMessage)
        {
            string json = StoryJson();
            yield return AddStory(json);
            _app.Respond(status, body, "\"v2\"");

            var update = StorySync.UpdateAsync(StoryPath, Code, _ => true);
            yield return Wait(update);

            Assert.IsTrue(update.IsFaulted);
            var error = update.Exception!.InnerException as StorySyncException;
            Assert.IsNotNull(error);
            StringAssert.Contains(expectedMessage, error!.Message);
            Assert.AreEqual(json, FileText());
            Assert.AreEqual("\"v1\"", Importer().Link.etag);
        }

        [UnityTest]
        public IEnumerator Update_WithARevokedCode_AsksForANewOne()
        {
            yield return AddStory(StoryJson());
            _app.Respond(HttpStatusCode.Unauthorized, string.Empty);

            var update = StorySync.UpdateAsync(StoryPath, Code, _ => true);
            yield return Wait(update);
            yield return Wait(StorySync.CheckAsync(StoryPath, force: true));

            Assert.IsTrue(((StorySyncException)update.Exception!.InnerException!).NeedsNewCode);
            Assert.IsTrue(StorySync.GetStatus(StoryPath).needsNewCode);
        }

        [UnityTest]
        public IEnumerator Update_WhenOffline_SaysSo()
        {
            yield return AddStory(StoryJson());
            _app.Fail = true;

            var update = StorySync.UpdateAsync(StoryPath, Code, _ => true);
            yield return Wait(update);

            var error = (StorySyncException)update.Exception!.InnerException!;
            StringAssert.Contains("Can't reach Poetix", error.Message);
            Assert.IsFalse(error.NeedsNewCode, "the same code works again once back online");
        }

        [UnityTest]
        public IEnumerator Update_WithACodeForAnotherStory_AsksFirst()
        {
            string json = StoryJson();
            yield return AddStory(json);
            _app.Respond(HttpStatusCode.OK, StoryJson(storyId: "other_story", title: "Other"), "\"o1\"");
            string? asked = null;

            var update = StorySync.UpdateAsync(StoryPath, "pxs_other_code", title => { asked = title; return false; });
            yield return Wait(update);

            Assert.AreEqual("Other", asked);
            Assert.IsFalse(update.Result);
            Assert.AreEqual(json, FileText());
            Assert.AreEqual(Code, StorySync.GetCode(StoryPath), "a cancelled update keeps the old code");
        }

        [UnityTest]
        public IEnumerator Update_WithANewCode_DownloadsEvenIfThisVersionDidNotChange()
        {
            yield return AddStory(StoryJson());
            _app.Respond(HttpStatusCode.OK, StoryJson(), "\"v1\"", snapshotDate: "2026-11-02T10:00:00Z");

            var update = StorySync.UpdateAsync(StoryPath, "pxs_snapshot_code", _ => true);
            yield return Wait(update);

            Assert.IsNull(_app.LastIfNoneMatch);
            Assert.IsTrue(Importer().Link.isSnapshot);
            Assert.AreEqual("pxs_snapshot_code", StorySync.GetCode(StoryPath));
        }

        [UnityTest]
        public IEnumerator Check_FindsAnUpdate_WithoutChangingTheFile()
        {
            string json = StoryJson();
            yield return AddStory(json);
            _app.Respond(HttpStatusCode.OK, StoryJson(line: "Changed"), "\"v2\"");

            yield return Wait(StorySync.CheckAsync(StoryPath, force: true));

            Assert.AreEqual(StorySync.SyncState.UpdateAvailable, StorySync.GetStatus(StoryPath).state);
            Assert.AreEqual(json, FileText());
        }

        [UnityTest]
        public IEnumerator FindStoryFiles_FindsTheStoryAlreadyInTheProject()
        {
            yield return AddStory(StoryJson());

            CollectionAssert.AreEqual(new List<string> { StoryPath }, StorySync.FindStoryFiles("sync_story"));
            CollectionAssert.IsEmpty(StorySync.FindStoryFiles("other_story"));
        }

        /// <summary>Answers like the Poetix app's story route.</summary>
        private sealed class FakeApp : HttpMessageHandler
        {
            private HttpStatusCode _status = HttpStatusCode.OK;
            private string _body = string.Empty;
            private string? _etag;
            private string? _snapshotDate;

            public bool Fail { get; set; }
            public string? LastAuthorization { get; private set; }
            public string? LastIfNoneMatch { get; private set; }

            public void Respond(HttpStatusCode status, string body, string? etag = null, string? snapshotDate = null)
            {
                _status = status;
                _body = body;
                _etag = etag;
                _snapshotDate = snapshotDate;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                if (Fail) throw new HttpRequestException("No connection");

                LastAuthorization = request.Headers.TryGetValues("Authorization", out var auth) ? string.Join(",", auth) : null;
                LastIfNoneMatch = request.Headers.TryGetValues("If-None-Match", out var match) ? string.Join(",", match) : null;

                var response = new HttpResponseMessage(_status) { Content = new StringContent(_body, Encoding.UTF8, "application/json") };
                if (_etag != null) response.Headers.TryAddWithoutValidation("ETag", _etag);
                response.Headers.TryAddWithoutValidation("X-Poetix-Version", _snapshotDate != null ? "snapshot" : "draft");
                if (_snapshotDate != null) response.Headers.TryAddWithoutValidation("X-Poetix-Snapshot-Date", _snapshotDate);
                return Task.FromResult(response);
            }
        }
    }
}
