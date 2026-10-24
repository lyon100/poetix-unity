using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PoetixSDK;
using PoetixSDK.Core;
using PoetixSDK.UI;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PoetixSDK.Tests.PlayMode
{
    /// <summary>Play-mode checks for the event-based Dialogue Box, the custom-UI path, WatchVar and BlockInput.</summary>
    public class PoetixPlayModeTests
    {
        private const string PrefabPath = "Packages/com.poetix.sdk/Runtime/UI/Prefabs/PoetixDialogueBox.prefab";

        private const string StoryJson = @"{
      ""formatVersion"": 1,
      ""story"": {
        ""_id"": ""s1"", ""title"": ""Play Mode Test"",
        ""characters"": [ { ""id"": ""c_guide"", ""name"": ""Guide"", ""description"": """", ""img"": """" } ],
        ""scenes"": [],
        ""blackboard"": [ { ""id"": ""v_gold"", ""name"": ""Gold"", ""type"": ""number"", ""value"": 0 } ]
      },
      ""beats"": [
        {
          ""_id"": ""b_intro"", ""name"": ""Intro"", ""autoChoice"": false,
          ""lines"": [
            { ""id"": ""l1"", ""order"": ""a0"", ""characterId"": ""c_guide"", ""txt"": ""Hello, you have {{Gold}} gold."", ""logic"": ""&&"", ""conditions"": [], ""results"": [] },
            { ""id"": ""l2"", ""order"": ""a1"", ""characterId"": ""c_guide"", ""txt"": ""Pick one."", ""logic"": ""&&"", ""conditions"": [], ""results"": [] }
          ],
          ""choices"": [
            { ""id"": ""ch_take"", ""order"": ""a0"", ""txt"": ""Take the gold"", ""nextBeatId"": ""b_end"", ""logic"": ""&&"", ""conditions"": [],
              ""results"": [ { ""storyVarId"": ""v_gold"", ""action"": ""increment"", ""value"": 10 } ] },
            { ""id"": ""ch_rich"", ""order"": ""a1"", ""txt"": ""Buy the castle"", ""nextBeatId"": ""b_end"", ""logic"": ""&&"",
              ""conditions"": [ { ""storyVarId"": ""v_gold"", ""operator"": "">="", ""value"": 100 } ], ""results"": [] }
          ]
        },
        {
          ""_id"": ""b_end"", ""name"": ""End"", ""autoChoice"": false,
          ""lines"": [ { ""id"": ""l3"", ""order"": ""a0"", ""characterId"": ""c_guide"", ""txt"": ""You have {{Gold}} gold now."", ""logic"": ""&&"", ""conditions"": [], ""results"": [] } ],
          ""choices"": []
        }
      ]
    }";

        private readonly List<Object> _created = new();
        private StoryAsset _story = null!;

        [SetUp]
        public void SetUp()
        {
            DialogueManager.ClearGlobalBlackboardCache();
            _story = ScriptableObject.CreateInstance<StoryAsset>();
            _story.SetPayload(StoryJson);
            _created.Add(_story);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var obj in _created)
            {
                if (obj != null) Object.Destroy(obj);
            }
            _created.Clear();
            // Destroy runs at the end of the frame, and a destroyed manager keeps its variables for the next scene.
            yield return null;
            DialogueManager.ClearGlobalBlackboardCache();
        }

        private DialogueBox CreateBox()
        {
    #if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    #else
            GameObject prefab = null;
    #endif
            Assert.IsNotNull(prefab, "built-in prefab not found");
            var go = Object.Instantiate(prefab);
            _created.Add(go);
            var manager = go.GetComponent<DialogueManager>();
            manager.storyAsset = _story;
            manager.InvalidateStoryCache();
            var box = go.GetComponent<DialogueBox>();
            // Instant text keeps the test about events, not typing speed.
            typeof(DialogueBox).GetField("useTypewriter", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(box, false);
            return box;
        }

        private DialogueManager CreateManagerOnly()
        {
            var go = new GameObject("Manager (custom UI)");
            _created.Add(go);
            var manager = go.AddComponent<DialogueManager>();
            manager.storyAsset = _story;
            manager.InvalidateStoryCache();
            return manager;
        }

        private static string Body(DialogueBox box)
        {
            var text = (TMP_Text)typeof(DialogueBox).GetField("dialogueBodyText", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(box);
            return text.text;
        }

        private static List<DialogueChoiceButton> ShownChoiceButtons(DialogueBox box)
        {
            var result = new List<DialogueChoiceButton>();
            foreach (var button in box.GetComponentsInChildren<DialogueChoiceButton>(false)) result.Add(button);
            return result;
        }

        private static void ClickNonChoiceButtons(DialogueBox box)
        {
            foreach (var button in box.GetComponentsInChildren<Button>(false))
            {
                if (button.GetComponent<DialogueChoiceButton>() == null) button.onClick.Invoke();
            }
        }

        [UnityTest]
        public IEnumerator BuiltInBox_PlaysAStory_ThroughThePublicEvents()
        {
            var box = CreateBox();
            yield return null; // Start connects the box

            Assert.IsTrue(Poetix.Play("Intro"));
            yield return null;
            Assert.IsTrue(Poetix.IsPlaying);
            StringAssert.Contains("Hello, you have 0 gold.", Body(box));

            box.AdvanceOrCompleteTyping();
            yield return null;
            StringAssert.Contains("Pick one.", Body(box));
            Assert.AreEqual(2, Poetix.CurrentChoices.Count, "both choices are offered");
            Assert.AreEqual(1, ShownChoiceButtons(box).Count, "the locked choice is hidden");

            box.SelectChoiceByIndex(0);
            yield return null;
            Assert.AreEqual(10, Poetix.GetVar<int>("Gold"));
            StringAssert.Contains("You have 10 gold now.", Body(box));

            box.AdvanceOrCompleteTyping();
            yield return null;
            Assert.IsFalse(Poetix.IsPlaying);
        }

        [UnityTest]
        public IEnumerator CustomUi_WithEventsOnly_PlaysAStory()
        {
            CreateManagerOnly();
            yield return null;

            var lines = new List<string>();
            IReadOnlyList<SimChoice> shown = null;
            Action<SimLine> onLine = line => lines.Add(line.Text);
            Action<IReadOnlyList<SimChoice>> onChoices = choices => shown = choices;
            Poetix.LineReady += onLine;
            Poetix.ChoicesReady += onChoices;
            try
            {
                Assert.IsTrue(Poetix.Play()); // root beat
                Assert.AreEqual(new[] { "Hello, you have 0 gold." }, lines.ToArray());

                Poetix.Continue(); // same frame as the line appeared: ignored
                Assert.AreEqual(1, lines.Count, "a second answer in the same frame is ignored");

                yield return null;
                Poetix.Continue();
                Assert.AreEqual("Pick one.", lines[1]);
                Assert.IsNotNull(shown);
                Assert.AreEqual(2, shown.Count);
                Assert.AreEqual(2, Poetix.CurrentChoices.Count, "a UI turned on now can catch up");

                yield return null;
                LogAssert.Expect(LogType.Warning, new Regex("no choice number 1"));
                Poetix.Choose(1); // only one choice can be picked
                LogAssert.Expect(LogType.Warning, new Regex("cannot be picked"));
                Poetix.Choose(shown[1]); // locked
                Assert.AreEqual(2, lines.Count);

                Poetix.Choose(0);
                Assert.AreEqual("You have 10 gold now.", lines[2]);

                yield return null;
                Poetix.Continue();
                Assert.IsFalse(Poetix.IsPlaying);
            }
            finally
            {
                Poetix.LineReady -= onLine;
                Poetix.ChoicesReady -= onChoices;
            }
        }

        private class WatchOwner : MonoBehaviour
        {
            public int Calls;
            public void Watch() => Poetix.WatchVar<int>("Gold", OnGold);
            private void OnGold(int before, int after) => Calls++;
        }

        [UnityTest]
        public IEnumerator WatchVar_ReportsEveryWayAVariableChanges()
        {
            CreateManagerOnly();
            yield return null;

            var calls = new List<string>();
            var watch = Poetix.WatchVar<int>("Gold", (before, after) => calls.Add($"{before}->{after}"), callNow: true);
            Assert.AreEqual(new[] { "0->0" }, calls.ToArray(), "callNow reports the current value");

            string save = Poetix.SaveState();
            Poetix.SetVar("Gold", 5);
            Assert.AreEqual("0->5", calls[^1], "SetVar before any conversation");

            Poetix.Play();
            yield return null;
            Poetix.Continue();
            yield return null;
            Poetix.Choose(0);
            Assert.AreEqual("5->15", calls[^1], "a choice's result");
            Poetix.Stop();

            Poetix.LoadState(save);
            Assert.AreEqual("15->0", calls[^1], "LoadState");

            Poetix.SetVar("Gold", 3);
            Poetix.ResetState();
            Assert.AreEqual("3->0", calls[^1], "ResetState");

            int count = calls.Count;
            watch.Dispose();
            Poetix.SetVar("Gold", 7);
            Assert.AreEqual(count, calls.Count, "a disposed watch is silent");

            var ownerObject = new GameObject("Watch owner");
            var owner = ownerObject.AddComponent<WatchOwner>();
            owner.Watch();
            Poetix.SetVar("Gold", 8);
            Assert.AreEqual(1, owner.Calls);
            Object.Destroy(ownerObject);
            yield return null;
            Poetix.SetVar("Gold", 9); // must not throw or call into the destroyed owner
            Assert.AreEqual(1, owner.Calls, "a watch stops when its owner is destroyed");
        }

        [UnityTest]
        public IEnumerator BlockInput_StopsClicksOnTheBoxAndItsChoices()
        {
            var box = CreateBox();
            yield return null;
            Poetix.Play("Intro");
            yield return null;

            var owner = new object();
            Poetix.BlockInput(owner);
            ClickNonChoiceButtons(box);
            yield return null;
            StringAssert.Contains("Hello", Body(box), "a click while blocked does not advance");

            Poetix.UnblockInput(owner);
            ClickNonChoiceButtons(box);
            yield return null;
            StringAssert.Contains("Pick one.", Body(box), "a click advances once unblocked");

            yield return new WaitForSecondsRealtime(0.4f); // past the Choice Input Delay
            var choice = ShownChoiceButtons(box)[0].GetComponent<Button>();

            Poetix.BlockInput(owner);
            choice.onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, Poetix.GetVar<int>("Gold"), "a choice click while blocked is ignored");

            Poetix.UnblockInput(owner);
            choice.onClick.Invoke();
            yield return null;
            Assert.AreEqual(10, Poetix.GetVar<int>("Gold"), "the same click works once unblocked");
        }
    }
}
