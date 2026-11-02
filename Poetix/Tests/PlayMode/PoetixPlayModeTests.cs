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

        internal const string StoryJson = @"{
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
            manager.StoryAsset = _story;
            var box = go.GetComponent<DialogueBox>();
            // Instant text keeps the test about events, not typing speed.
            box.UseTypewriter = false;
            return box;
        }

        private DialogueManager CreateManagerOnly()
        {
            var go = new GameObject("Manager (custom UI)");
            _created.Add(go);
            var manager = go.AddComponent<DialogueManager>();
            manager.StoryAsset = _story;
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
        public IEnumerator Closing_KeepsThePortraitAndText_UntilTheBoxIsClosed()
        {
            var box = CreateBox();
            var theme = ScriptableObject.CreateInstance<PoetixSDK.UI.Themes.DialogueTheme>();
            theme.openAnimation = PoetixSDK.UI.Themes.DialogueOpenAnimation.Fade;
            theme.closeDuration = 0.3f;
            _created.Add(theme);
            box.ActiveTheme = theme;
            var texture = new Texture2D(4, 4);
            _created.Add(texture);
            var portrait = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.zero);
            _created.Add(portrait);
            yield return null;

            Poetix.Play("Intro");
            box.SetPortrait(portrait);
            yield return new WaitForSecondsRealtime(0.3f); // past the open animation
            var frame = box.Parts.PortraitFrame!.gameObject;
            var textArea = box.Parts.TextArea!;
            float textLeft = textArea.offsetMin.x;
            Assert.IsTrue(frame.activeSelf);

            Poetix.Stop();
            yield return null;
            Assert.IsTrue(frame.activeSelf, "the portrait stays while the box closes");
            Assert.AreEqual(textLeft, textArea.offsetMin.x, "the name and line stay where they are");

            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(frame.activeSelf, "removed once the box is closed");
        }

        [UnityTest]
        public IEnumerator SpeakerNameResolver_ChangesTheShownName_AndNullMeansTheStorysName()
        {
            var box = CreateBox();
            yield return null;
            var nameText = (TMP_Text)typeof(DialogueBox).GetField("speakerNameText", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(box);

            box.SetSpeakerNameResolver(characterId => Poetix.GetVar<int>("Gold") > 0 ? null : "???");
            Poetix.Play("Intro");
            yield return null;
            Assert.AreEqual("???", nameText.text, "the callback's name");

            Poetix.SetVar("Gold", 1);
            box.AdvanceOrCompleteTyping();
            yield return null;
            Assert.AreEqual("Guide", nameText.text, "null shows the story's name");
            box.SetSpeakerNameResolver(null);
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
            string picked = null;
            Action<SimChoice> onPicked = choice => picked = choice.Text;
            Poetix.LineReady += onLine;
            Poetix.ChoicesReady += onChoices;
            Poetix.ChoicePicked += onPicked;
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
                Assert.AreEqual("Take the gold", picked, "ChoicePicked passes the choice");

                var history = Poetix.History;
                Assert.AreEqual(4, history.Count, "three lines and the picked choice");
                Assert.AreEqual("Guide", history[0].SpeakerName);
                Assert.AreEqual("Intro", history[0].BeatName);
                Assert.IsTrue(history[2].IsChoice);
                Assert.AreEqual("Take the gold", history[2].Text);
                Assert.AreEqual("End", history[3].BeatName);

                yield return null;
                Poetix.Continue();
                Assert.IsFalse(Poetix.IsPlaying);
            }
            finally
            {
                Poetix.LineReady -= onLine;
                Poetix.ChoicesReady -= onChoices;
                Poetix.ChoicePicked -= onPicked;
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
        public IEnumerator BlockInput_StopsClicksOnTheBox()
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
            // Clicks on choices need a pointer press: see PoetixInputTests.BlockInput_StopsChoiceClicks.
        }
    }
}
