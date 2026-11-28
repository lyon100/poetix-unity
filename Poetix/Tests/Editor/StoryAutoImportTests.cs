#nullable enable
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using PoetixSDK.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PoetixSDK.Tests.Editor
{
    /// <summary>Character images and constants following a story. Images are data URIs, so no test uses the network.</summary>
    public class StoryAutoImportTests
    {
        private const string Folder = "Assets/PoetixAutoImportTests";
        private const string StoryPath = Folder + "/AutoImportStory.poetix";
        private const string PortraitFolder = CharacterPortraitImporter.PortraitRoot + "/AutoImportStory";
        private const string ConstantsPath = Folder + "/Constants.txt";

        // 1x1 PNGs: red and blue.
        private const string Red = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8DwHwAFBQIAX8jx0gAAAABJRU5ErkJggg==";
        private const string Blue = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPj/HwADBwIAMCbHYQAAAABJRU5ErkJggg==";

        [SetUp]
        public void SetUp()
        {
            Clean();
            AssetDatabase.CreateFolder("Assets", "PoetixAutoImportTests");
        }

        [TearDown]
        public void TearDown()
        {
            StoryAutoImport.RunInBatchMode = false;
            Clean();
        }

        private static void Clean()
        {
            AssetDatabase.DeleteAsset(Folder);
            AssetDatabase.DeleteAsset(PortraitFolder);
        }

        private static string StoryJson(string characters, string beatName = "Opening") => @"{
  ""formatVersion"": 1,
  ""story"": { ""_id"": ""auto_story"", ""title"": ""Auto"", ""characters"": [" + characters + @"], ""scenes"": [], ""blackboard"": [] },
  ""beats"": [ { ""_id"": ""root"", ""name"": """ + beatName + @""", ""storyId"": ""auto_story"", ""sceneId"": ""s"", ""autoChoice"": false,
    ""lines"": [ { ""id"": ""l1"", ""characterId"": """", ""txt"": ""Hello"", ""order"": ""a0"", ""logic"": ""&&"", ""conditions"": [], ""results"": [] } ],
    ""choices"": [] } ]
}";

        private static string Hero(string image) => $@"{{ ""id"": ""hero"", ""name"": ""Hero"", ""description"": """", ""img"": ""{image}"" }}";

        private static StoryAsset WriteStory(string json)
        {
            File.WriteAllText(StoryPath, json);
            AssetDatabase.ImportAsset(StoryPath, ImportAssetOptions.ForceUpdate);
            var story = AssetDatabase.LoadAssetAtPath<StoryAsset>(StoryPath);
            Assert.IsNotNull(story, "the test story should import");
            return story;
        }

        private static StoryAsset Reloaded() => AssetDatabase.LoadAssetAtPath<StoryAsset>(StoryPath);

        private static void Import(StoryAsset story)
        {
            var result = CharacterPortraitImporter.ImportAsync(story).GetAwaiter().GetResult();
            Assert.IsEmpty(result.Errors);
        }

        [Test]
        public void Import_SavesTheImageAndAssignsIt()
        {
            Import(WriteStory(StoryJson(Hero(Red))));

            var portrait = Reloaded().GetPortrait("hero");
            Assert.IsNotNull(portrait);
            Assert.AreEqual(PortraitFolder + "/hero.png", AssetDatabase.GetAssetPath(portrait));
        }

        [Test]
        public void Import_WithNothingChanged_DoesNotReimportTheStory()
        {
            Import(WriteStory(StoryJson(Hero(Red))));
            var before = Reloaded();

            Import(before);

            Assert.IsTrue(ReferenceEquals(before, Reloaded()), "a re-import would replace the asset object");
        }

        [Test]
        public void Import_ReplacesAnImageChangedInTheApp_AndKeepsItsSettings()
        {
            Import(WriteStory(StoryJson(Hero(Red))));
            string path = PortraitFolder + "/hero.png";
            var settings = (TextureImporter)AssetImporter.GetAtPath(path);
            settings.filterMode = FilterMode.Point;
            settings.SaveAndReimport();
            string before = Convert.ToBase64String(File.ReadAllBytes(path));

            Import(WriteStory(StoryJson(Hero(Blue))));

            Assert.AreNotEqual(before, Convert.ToBase64String(File.ReadAllBytes(path)));
            Assert.AreEqual(FilterMode.Point, ((TextureImporter)AssetImporter.GetAtPath(path)).filterMode);
        }

        [Test]
        public void Import_RemovesAnImageRemovedInTheApp()
        {
            Import(WriteStory(StoryJson(Hero(Red))));

            Import(WriteStory(StoryJson(Hero(string.Empty))));

            Assert.IsNull(Reloaded().GetPortrait("hero"));
            Assert.IsFalse(File.Exists(PortraitFolder + "/hero.png"));
        }

        [Test]
        public void Import_RemovesTheImageOfACharacterDeletedInTheApp()
        {
            Import(WriteStory(StoryJson(Hero(Red))));

            Import(WriteStory(StoryJson(string.Empty)));

            Assert.IsNull(Reloaded().GetPortrait("hero"));
            Assert.IsFalse(File.Exists(PortraitFolder + "/hero.png"));
        }

        [Test]
        public void Import_AfterTheStoryIsRenamed_KeepsTheSameFile()
        {
            Import(WriteStory(StoryJson(Hero(Red))));
            Assert.IsEmpty(AssetDatabase.RenameAsset(StoryPath, "RenamedStory"));
            string renamedPath = Folder + "/RenamedStory.poetix";

            Import(AssetDatabase.LoadAssetAtPath<StoryAsset>(renamedPath));

            var portrait = AssetDatabase.LoadAssetAtPath<StoryAsset>(renamedPath).GetPortrait("hero");
            Assert.AreEqual(PortraitFolder + "/hero.png", AssetDatabase.GetAssetPath(portrait));
            Assert.IsFalse(AssetDatabase.IsValidFolder(CharacterPortraitImporter.PortraitRoot + "/RenamedStory"));
        }

        [Test]
        public void Rename_KeepsTheStorysIdInsideTheFile_SoSceneReferencesSurvive()
        {
            var story = WriteStory(StoryJson(string.Empty));
            Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(story, out string guid, out long idBefore));

            Assert.IsEmpty(AssetDatabase.RenameAsset(StoryPath, "RenamedStory"));
            var renamed = AssetDatabase.LoadAssetAtPath<StoryAsset>(Folder + "/RenamedStory.poetix");

            Assert.IsTrue(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renamed, out string guidAfter, out long idAfter));
            Assert.AreEqual(guid, guidAfter);
            Assert.AreEqual(idBefore, idAfter, "a scene stores this ID; if it changes, the scene loses the story");
        }

        [Test]
        public void Import_ReportsAnImageThatIsNotALink()
        {
            var result = CharacterPortraitImporter.ImportAsync(WriteStory(StoryJson(Hero("some_sprite")))).GetAwaiter().GetResult();

            Assert.AreEqual(1, result.Errors.Count);
            StringAssert.StartsWith("Hero:", result.Errors[0]);
        }

        [UnityTest]
        public IEnumerator Import_WithNoConnection_GivesOneClearLineForTheCharactersAffected()
        {
            // The .invalid domain never resolves, online or offline.
            string link = "https://poetix.invalid/image.png";
            string characters = Hero(link) + @", { ""id"": ""villain"", ""name"": ""Villain"", ""description"": """", ""img"": """ + link + @""" }";

            var task = CharacterPortraitImporter.ImportAsync(WriteStory(StoryJson(characters)));
            while (!task.IsCompleted) yield return null;

            Assert.AreEqual(new[] { "Hero, Villain: couldn't download the image. Check your internet connection." }, task.Result.Errors.ToArray());
        }

        [Test]
        public void SelectingAStory_ShowsOnlyTheStory()
        {
            WriteStory(StoryJson(string.Empty));

            var editor = UnityEditor.Editor.CreateEditor(AssetImporter.GetAtPath(StoryPath));
            try
            {
                Assert.IsInstanceOf<StoryImporterEditor>(editor);
                Assert.IsFalse(((StoryImporterEditor)editor).showImportedObject);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(editor);
            }
        }

        [UnityTest]
        public IEnumerator ImportingAStory_BringsInItsImagesByItself_AndSettles()
        {
            StoryAutoImport.RunInBatchMode = true;
            WriteStory(StoryJson(Hero(Red)));

            double deadline = EditorApplication.timeSinceStartup + 30;
            while (!StoryAutoImport.IsIdle)
            {
                Assert.Less(EditorApplication.timeSinceStartup, deadline, "the import should finish and not keep re-importing");
                yield return null;
            }

            Assert.IsNotNull(Reloaded().GetPortrait("hero"));
            Assert.IsEmpty(StoryAutoImport.GetProblems(StoryPath));
        }

        [Test]
        public void Constants_ANewStoryHasNoFile()
        {
            Assert.IsNull(StoryConstantsFile.PathOf(WriteStory(StoryJson(string.Empty))));
        }

        [Test]
        public void Constants_FollowTheStory_AndKeepTheirClassNames()
        {
            StoryConstantsFile.GenerateAt(WriteStory(StoryJson(string.Empty)), ConstantsPath, "Fixed");
            StringAssert.Contains("class FixedBeats", File.ReadAllText(ConstantsPath));

            StoryConstantsFile.UpdateIfTracked(WriteStory(StoryJson(string.Empty, "Boss Reveal")));

            string text = File.ReadAllText(ConstantsPath);
            StringAssert.Contains("class FixedBeats", text);
            StringAssert.Contains("BossReveal", text);
        }

        [Test]
        public void Constants_AnUnchangedStory_DoesNotRewriteTheFile()
        {
            StoryConstantsFile.GenerateAt(WriteStory(StoryJson(string.Empty)), ConstantsPath, "Fixed");
            var written = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(ConstantsPath, written);

            StoryConstantsFile.UpdateIfTracked(Reloaded());

            Assert.AreEqual(written, File.GetLastWriteTimeUtc(ConstantsPath));
        }

        [Test]
        public void Constants_AMovedFile_KeepsUpdating()
        {
            StoryConstantsFile.GenerateAt(WriteStory(StoryJson(string.Empty)), ConstantsPath, "Fixed");
            string moved = Folder + "/Moved.txt";
            Assert.IsEmpty(AssetDatabase.MoveAsset(ConstantsPath, moved));

            StoryConstantsFile.UpdateIfTracked(WriteStory(StoryJson(string.Empty, "Boss Reveal")));

            Assert.AreEqual(moved, StoryConstantsFile.PathOf(Reloaded()));
            StringAssert.Contains("BossReveal", File.ReadAllText(moved));
        }

        [Test]
        public void Constants_DeletingTheFile_StopsTheUpdates()
        {
            StoryConstantsFile.GenerateAt(WriteStory(StoryJson(string.Empty)), ConstantsPath, "Fixed");
            AssetDatabase.DeleteAsset(ConstantsPath);

            StoryConstantsFile.UpdateIfTracked(WriteStory(StoryJson(string.Empty, "Boss Reveal")));

            Assert.IsNull(StoryConstantsFile.PathOf(Reloaded()));
            Assert.IsFalse(File.Exists(ConstantsPath));
        }
    }
}
