#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PoetixSDK.UI;
using PoetixSDK.UI.Themes;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PoetixSDK.Tests.PlayMode
{
    /// <summary>Text & Pacing and Audio settings of the built-in Dialogue Box.</summary>
    public class PoetixPacingTests
    {
        private const string PrefabPath = "Packages/com.poetix.sdk/Runtime/UI/Prefabs/PoetixDialogueBox.prefab";

        private readonly List<Object> _created = new();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            foreach (var obj in _created)
            {
                if (obj != null) Object.Destroy(obj);
            }
            _created.Clear();
            yield return null;
            DialogueManager.ClearGlobalBlackboardCache();
        }

        private DialogueBox CreateTypingBox(bool pauseWithGameTime)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
#else
            GameObject? prefab = null;
#endif
            Assert.IsNotNull(prefab, "built-in prefab not found");
            var story = ScriptableObject.CreateInstance<StoryAsset>();
            story.SetPayload(PoetixPlayModeTests.StoryJson);
            _created.Add(story);
            var go = Object.Instantiate(prefab!);
            _created.Add(go);
            go.GetComponent<DialogueManager>().StoryAsset = story;
            var box = go.GetComponent<DialogueBox>();
            box.UseTypewriter = true;
            box.TypingSpeed = 0.001f;
            box.PauseWithGameTime = pauseWithGameTime;
            return box;
        }

        private static bool IsTyping(DialogueBox box) =>
            (bool)typeof(DialogueBox).GetProperty("IsTyping", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(box);

        private static int VisibleLetters(DialogueBox box)
        {
            var text = (TMP_Text)typeof(DialogueBox).GetField("dialogueBodyText", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(box);
            return text.maxVisibleCharacters;
        }

        [Test]
        public void BuiltInBox_Defaults()
        {
#if UNITY_EDITOR
            var box = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<DialogueBox>();
            Assert.IsFalse(box.PauseWithGameTime, "dialogue keeps running in a pause menu that stops time");
            Assert.AreEqual(0.1f, box.PauseAfterCommas, 0.0001f);
            Assert.AreEqual(0.2f, box.PauseAfterSentences, 0.0001f);
            Assert.IsTrue(box.PlayTypingSound);
            Assert.AreEqual(2, box.TypingSoundEvery);
            Assert.AreEqual(1f, box.AudioConfig.Volume);
            Assert.IsNull(box.AudioConfig.Output);
#endif
        }

        [UnityTest]
        public IEnumerator Typing_KeepsRunning_WhenTimeIsStopped()
        {
            var box = CreateTypingBox(pauseWithGameTime: false);
            yield return null;
            Time.timeScale = 0f;
            Poetix.Play("Intro");
            yield return new WaitForSecondsRealtime(1f);

            Assert.IsFalse(IsTyping(box), "the line finished typing while time was stopped");
        }

        [UnityTest]
        public IEnumerator PauseWithGameTime_StopsTyping_UntilTimeRunsAgain()
        {
            var box = CreateTypingBox(pauseWithGameTime: true);
            yield return null;
            Time.timeScale = 0f;
            Poetix.Play("Intro");
            yield return new WaitForSecondsRealtime(1f);

            Assert.IsTrue(IsTyping(box), "typing waits while time is stopped");
            Assert.LessOrEqual(VisibleLetters(box), 1);

            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsFalse(IsTyping(box), "typing finishes once time runs again");
        }

        [Test]
        public void ThemeSoundVolumes_StartAtTheirDefaults()
        {
            var theme = ScriptableObject.CreateInstance<DialogueTheme>();
            _created.Add(theme);
            Assert.AreEqual(0.75f, theme.openVolume);
            Assert.AreEqual(0.75f, theme.closeVolume);
            Assert.AreEqual(0.65f, theme.nextLineVolume);
            Assert.AreEqual(0.55f, theme.choiceHoverVolume);
            Assert.AreEqual(0.75f, theme.choiceSelectVolume);
            Assert.AreEqual(0.35f, theme.typingVolume);
        }
    }
}
