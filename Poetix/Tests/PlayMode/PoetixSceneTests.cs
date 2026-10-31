#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PoetixSDK.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PoetixSDK.Tests.PlayMode
{
    /// <summary>Variables across scene changes and stories, and saving and loading.</summary>
    public class PoetixSceneTests
    {
        private const string PrefabPath = "Packages/com.poetix.sdk/Runtime/UI/Prefabs/PoetixDialogueBox.prefab";

        private readonly List<Object> _created = new();
        private readonly List<Scene> _scenes = new();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return null;
            DialogueManager.ClearGlobalBlackboardCache();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var obj in _created)
            {
                if (obj != null) Object.Destroy(obj);
            }
            _created.Clear();
            foreach (var scene in _scenes)
            {
                if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            }
            _scenes.Clear();
            yield return null;
            DialogueManager.ClearGlobalBlackboardCache();
        }

        private StoryAsset Story(string storyId, string extraVariable = "", string introBeatId = "b_intro")
        {
            string json = PoetixPlayModeTests.StoryJson.Replace("\"_id\": \"s1\"", $"\"_id\": \"{storyId}\"")
                .Replace("\"b_intro\"", $"\"{introBeatId}\"");
            if (extraVariable.Length > 0)
            {
                json = json.Replace("\"value\": 0 } ]", $"\"value\": 0 }}, {{ \"id\": \"v_{extraVariable}\", \"name\": \"{extraVariable}\", \"type\": \"number\", \"value\": 0 }} ]");
            }
            var story = ScriptableObject.CreateInstance<StoryAsset>();
            story.name = storyId;
            story.SetPayload(json);
            _created.Add(story);
            return story;
        }

        private Scene NewScene(string name)
        {
            var scene = SceneManager.CreateScene(name + "_" + _scenes.Count);
            _scenes.Add(scene);
            return scene;
        }

        // A Dialogue Box in the given scene, the way a scene with its own box starts.
        private DialogueBox BoxIn(Scene scene, StoryAsset story, bool keepBetweenScenes = false)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
#else
            GameObject? prefab = null;
#endif
            Assert.IsNotNull(prefab, "built-in prefab not found");
            // Created inactive, so its settings are in place before Awake runs.
            var holder = new GameObject("holder");
            holder.SetActive(false);
            var go = Object.Instantiate(prefab!, holder.transform);
            go.GetComponent<DialogueManager>().StoryAsset = story;
            go.GetComponent<DialogueManager>().DontDestroyOnLoadEnabled = keepBetweenScenes;
            go.GetComponent<DialogueBox>().UseTypewriter = false;
            go.transform.SetParent(null);
            SceneManager.MoveGameObjectToScene(go, scene);
            Object.Destroy(holder);
            _created.Add(go);
            return go.GetComponent<DialogueBox>();
        }

        [UnityTest]
        public IEnumerator Variables_CarryOverToTheNextScenesDialogueBox()
        {
            var story = Story("s1");
            var first = NewScene("First");
            BoxIn(first, story);
            yield return null;
            Poetix.SetVar("Gold", 7);

            yield return SceneManager.UnloadSceneAsync(first);
            BoxIn(NewScene("Second"), story);
            yield return null;

            Assert.AreEqual(7, Poetix.GetVar<int>("Gold"));
        }

        [UnityTest]
        public IEnumerator Variables_CarryOver_WhenTheNextSceneLoadsBeforeTheOldOneUnloads()
        {
            var story = Story("s1");
            var first = NewScene("First");
            BoxIn(first, story);
            yield return null;
            Poetix.Play("Intro");
            yield return null;
            Poetix.Continue();
            yield return null;
            Poetix.Choose(0); // the story gives 10 gold
            Poetix.Stop();

            BoxIn(NewScene("Second"), story);
            yield return null;
            yield return SceneManager.UnloadSceneAsync(first);

            Assert.AreEqual(10, Poetix.GetVar<int>("Gold"));
        }

        [UnityTest]
        public IEnumerator KeepBetweenScenes_KeepsTheBoxAndItsConversation()
        {
            var story = Story("s1");
            var kept = BoxIn(NewScene("First"), story, keepBetweenScenes: true);
            yield return null;
            Poetix.Play("Intro");
            yield return null;

            var replaced = BoxIn(NewScene("Second"), story);
            yield return null;
            yield return null;

            Assert.IsTrue(replaced == null, "the next scene's own Dialogue Box is removed");
            Assert.AreSame(kept.GetComponent<DialogueManager>(), DialogueManager.Instance);
            Assert.IsTrue(Poetix.IsPlaying, "the conversation keeps playing");
            StringAssert.Contains("Hello", Poetix.CurrentLine!.Text);
        }

        [UnityTest]
        public IEnumerator TwoStories_KeepTheirOwnVariables()
        {
            var chapter1 = Story("chapter1");
            var chapter2 = Story("chapter2");
            BoxIn(NewScene("Scene"), chapter1);
            yield return null;

            Poetix.SetVar("Gold", 10);
            Assert.IsTrue(Poetix.Play(chapter2, "Intro"));
            yield return null;
            Assert.AreEqual(0, Poetix.GetVar<int>("Gold"), "chapter 2 has its own Gold");
            Poetix.SetVar("Gold", 3);
            Poetix.Stop();

            Assert.IsTrue(Poetix.Play(chapter1, "Intro"));
            yield return null;
            Assert.AreEqual(10, Poetix.GetVar<int>("Gold"), "chapter 1 kept its Gold");
            StringAssert.Contains("you have 10 gold", Poetix.CurrentLine!.Text);
            Poetix.Stop();

            Poetix.ResetState();
            Assert.AreEqual(0, Poetix.GetVar<int>("Gold"), "New Game resets chapter 1");
            Poetix.Play(chapter2, "Intro");
            yield return null;
            Assert.AreEqual(0, Poetix.GetVar<int>("Gold"), "and chapter 2");
        }

        [UnityTest]
        public IEnumerator SaveAndLoad_ResumesTheConversationAtTheSavedLine()
        {
            var story = Story("s1");
            BoxIn(NewScene("Scene"), story);
            yield return null;
            Poetix.SetVar("Gold", 4);
            Poetix.Play("Intro");
            yield return null;
            Poetix.Continue();
            yield return null;
            string save = Poetix.SaveState();

            Poetix.Stop();
            Poetix.SetVar("Gold", 99);
            Poetix.LoadState(save);
            yield return null;

            Assert.IsTrue(Poetix.IsPlaying);
            Assert.AreEqual("Pick one.", Poetix.CurrentLine!.Text);
            Assert.AreEqual(2, Poetix.CurrentChoices.Count);
            Assert.AreEqual(4, Poetix.GetVar<int>("Gold"));
        }

        [UnityTest]
        public IEnumerator Load_AfterTheStoryChanged_KeepsWhatStillFits()
        {
            var before = Story("s1", extraVariable: "Karma");
            var box = BoxIn(NewScene("Scene"), before);
            yield return null;
            Poetix.SetVar("Gold", 6);
            Poetix.SetVar("Karma", 2);
            Poetix.Play("Intro");
            yield return null;
            string save = Poetix.SaveState();
            Poetix.Stop();

            // The story was edited: Karma deleted, Silver added, and the Intro beat replaced by a new one.
            var after = Story("s1", extraVariable: "Silver", introBeatId: "b_intro_new");
            box.GetComponent<DialogueManager>().StoryAsset = after;

            LogAssert.Expect(LogType.Warning, new Regex("left out: Karma"));
            LogAssert.Expect(LogType.Warning, new Regex("no longer in the story"));
            Poetix.LoadState(save);
            yield return null;

            Assert.IsFalse(Poetix.IsPlaying, "the saved conversation point is gone");
            Assert.AreEqual(6, Poetix.GetVar<int>("Gold"), "Gold still fits");
            Assert.AreEqual(0, Poetix.GetVar<int>("Silver"), "a new variable starts at its starting value");
        }

        [UnityTest]
        public IEnumerator WatchVar_KeepsWorking_AcrossASceneChange()
        {
            var story = Story("s1");
            var first = NewScene("First");
            BoxIn(first, story);
            yield return null;

            var calls = new List<string>();
            var watch = Poetix.WatchVar<int>("Gold", (before, after) => calls.Add($"{before}->{after}"));
            Poetix.SetVar("Gold", 3);

            yield return SceneManager.UnloadSceneAsync(first);
            BoxIn(NewScene("Second"), story);
            yield return null;
            Assert.AreEqual(new[] { "0->3" }, calls.ToArray(), "the new scene starts from the same value, so nothing is reported");

            Poetix.SetVar("Gold", 4);
            Assert.AreEqual("3->4", calls[calls.Count - 1], "the new scene's Dialogue Manager reports changes");
            watch.Dispose();
        }

        [UnityTest]
        public IEnumerator KeepBetweenScenes_InstanceStaysOnTheKeptBox()
        {
            var story = Story("s1");
            var kept = BoxIn(NewScene("First"), story, keepBetweenScenes: true);
            yield return null;

            BoxIn(NewScene("Second"), story);
            yield return null;
            yield return null;

            Assert.AreEqual(kept, DialogueBox.Instance);
        }

        [UnityTest]
        public IEnumerator WatchVar_WithAnOwner_StopsWhenTheOwnerIsDestroyed()
        {
            BoxIn(NewScene("First"), Story("s1"));
            yield return null;

            int calls = 0;
            var owner = new GameObject("owner");
            Poetix.WatchVar<int>("Gold", (before, after) => calls++, owner: owner);
            Poetix.SetVar("Gold", 1);
            Assert.AreEqual(1, calls);

            Object.Destroy(owner);
            yield return null;
            Poetix.SetVar("Gold", 2);
            Assert.AreEqual(1, calls, "a callback using a local variable still stops with its owner");
        }
    }
}
