#if ENABLE_INPUT_SYSTEM
#nullable enable
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PoetixSDK.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PoetixSDK.Tests.PlayMode
{
    /// <summary>Choice navigation keys with simulated keyboards and gamepads (Input System projects).</summary>
    public class PoetixInputTests : InputTestFixture
    {
        private const string PrefabPath = "Packages/com.poetix.sdk/Runtime/UI/Prefabs/PoetixDialogueBox.prefab";

        private GameObject? _boxObject;
        private StoryAsset? _story;

        public override void TearDown()
        {
            if (_boxObject != null) Object.DestroyImmediate(_boxObject);
            if (_story != null) Object.DestroyImmediate(_story);
            DialogueManager.ClearGlobalBlackboardCache();
            base.TearDown();
        }

        // A box showing the test story's two choices, both pickable, with the first one highlighted (unless highlightFirst is off).
        private IEnumerator ShowTwoChoices(bool arrows, bool ws, bool gamepad, bool highlightFirst = true)
        {
            _story = ScriptableObject.CreateInstance<StoryAsset>();
            _story.SetPayload(PoetixPlayModeTests.StoryJson);
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
#else
            GameObject? prefab = null;
#endif
            Assert.IsNotNull(prefab, "built-in prefab not found");
            _boxObject = Object.Instantiate(prefab!);
            var manager = _boxObject.GetComponent<DialogueManager>();
            manager.StoryAsset = _story;
            var box = _boxObject.GetComponent<DialogueBox>();
            box.UseTypewriter = false;
            box.NavigateWithArrows = arrows;
            box.NavigateWithWS = ws;
            box.NavigateWithGamepad = gamepad;
            box.AutoFocusFirstChoice = highlightFirst;
            yield return null;

            Poetix.SetVar("Gold", 100); // makes the second choice pickable too
            Poetix.Play("Intro");
            yield return null;
            box.AdvanceOrCompleteTyping();
            yield return null;
            Assert.AreEqual(2, box.GetComponentsInChildren<DialogueChoiceButton>(false).Length);
        }

        private int HighlightedChoice()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            var buttons = _boxObject!.GetComponentsInChildren<DialogueChoiceButton>(false);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (selected != null && selected.transform.IsChildOf(buttons[i].transform)) return i;
            }
            return -1;
        }

        private IEnumerator Tap(UnityEngine.InputSystem.Controls.ButtonControl control)
        {
            Press(control);
            yield return null;
            Release(control);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ArrowsTurnedOff_DoNotMoveTheHighlight_ButWSDoes()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return ShowTwoChoices(arrows: false, ws: true, gamepad: false);
            Assert.AreEqual(0, HighlightedChoice(), "the first choice starts highlighted");

            yield return Tap(keyboard.downArrowKey);
            Assert.AreEqual(0, HighlightedChoice(), "the arrows are off, and Unity's own navigation must not move it either");

            yield return Tap(keyboard.sKey);
            Assert.AreEqual(1, HighlightedChoice(), "S moves to the next choice");

            yield return Tap(keyboard.sKey);
            Assert.AreEqual(0, HighlightedChoice(), "it wraps around");

            yield return Tap(keyboard.wKey);
            Assert.AreEqual(1, HighlightedChoice(), "W moves to the previous choice");
        }

        [UnityTest]
        public IEnumerator Gamepad_DpadMovesTheHighlight_OnlyWhenTurnedOn()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            yield return ShowTwoChoices(arrows: true, ws: true, gamepad: false);
            yield return Tap(pad.dpad.down);
            Assert.AreEqual(0, HighlightedChoice(), "Gamepad is off");

            _boxObject!.GetComponent<DialogueBox>().NavigateWithGamepad = true;
            yield return Tap(pad.dpad.down);
            Assert.AreEqual(1, HighlightedChoice(), "Gamepad is on");
        }

        [UnityTest]
        public IEnumerator NavigateAndPickActions_ReplaceTheKeys()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return ShowTwoChoices(arrows: true, ws: true, gamepad: true);

            // The game's own actions, in an action asset like a real project's.
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = asset.AddActionMap("Dialogue");
            var navigate = map.AddAction("Navigate", InputActionType.Value, expectedControlLayout: "Vector2");
            navigate.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/i").With("Down", "<Keyboard>/k")
                .With("Left", "<Keyboard>/j").With("Right", "<Keyboard>/l");
            var pick = map.AddAction("Pick", InputActionType.Button, "<Keyboard>/p");
            asset.Enable();
            var box = _boxObject!.GetComponent<DialogueBox>();
            typeof(DialogueBox).GetField("navigateAction", BindingFlags.NonPublic | BindingFlags.Instance)!
                .SetValue(box, InputActionReference.Create(navigate));
            typeof(DialogueBox).GetField("pickAction", BindingFlags.NonPublic | BindingFlags.Instance)!
                .SetValue(box, InputActionReference.Create(pick));
            try
            {
                yield return Tap(keyboard.downArrowKey);
                Assert.AreEqual(0, HighlightedChoice(), "with a Navigate action, the arrows no longer move the highlight");

                yield return Tap(keyboard.kKey);
                Assert.AreEqual(1, HighlightedChoice(), "the Navigate action moves it");

                yield return new WaitForSecondsRealtime(0.4f); // past the Choice Input Delay
                yield return Tap(keyboard.enterKey);
                Assert.AreEqual(2, Poetix.CurrentChoices.Count, "with a Pick action, Enter no longer picks");

                yield return Tap(keyboard.pKey);
                Assert.AreEqual(0, Poetix.CurrentChoices.Count, "the Pick action picks");
            }
            finally
            {
                asset.Disable();
                Object.DestroyImmediate(asset);
            }
        }

        // A mouse click on a choice button: the press, then the button's click in the same frame (as Unity's UI does).
        private IEnumerator ClickChoice(Mouse mouse, int index)
        {
            Press(mouse.leftButton);
            yield return null;
            _boxObject!.GetComponentsInChildren<DialogueChoiceButton>(false)[index].GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Release(mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BlockInput_StopsChoiceClicks()
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return ShowTwoChoices(arrows: true, ws: true, gamepad: true);
            yield return new WaitForSecondsRealtime(0.4f); // past the Choice Input Delay

            var owner = new object();
            Poetix.BlockInput(owner);
            yield return ClickChoice(mouse, 1);
            Assert.AreEqual(2, Poetix.CurrentChoices.Count, "a click while blocked is ignored");

            Poetix.UnblockInput(owner);
            yield return ClickChoice(mouse, 1);
            Assert.AreEqual(0, Poetix.CurrentChoices.Count, "the same click works once unblocked");
        }

        [UnityTest]
        public IEnumerator EventSystemSubmit_CannotPick_WithThePickKeysOff()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return ShowTwoChoices(arrows: true, ws: true, gamepad: false);
            var box = _boxObject!.GetComponent<DialogueBox>();
            box.PickWithEnter = false;
            box.PickWithSpace = false;
            Assert.AreEqual(0, HighlightedChoice());
            yield return new WaitForSecondsRealtime(0.4f);

            yield return Tap(keyboard.enterKey);
            Assert.AreEqual(2, Poetix.CurrentChoices.Count, "Enter is turned off in Pick Choice");
            yield return Tap(keyboard.spaceKey);
            Assert.AreEqual(2, Poetix.CurrentChoices.Count, "Space is turned off in Pick Choice");
        }

        [UnityTest]
        public IEnumerator Enter_Picks_WithTheMoveKeysOff()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return ShowTwoChoices(arrows: false, ws: false, gamepad: false);
            Assert.AreEqual(0, HighlightedChoice(), "the first choice is highlighted even though no key moves the highlight");

            yield return new WaitForSecondsRealtime(0.4f); // past the Choice Input Delay
            yield return Tap(keyboard.enterKey);
            Assert.AreEqual(0, Poetix.CurrentChoices.Count, "Enter picks on its own, not only with Arrows or W / S on");
        }

        [UnityTest]
        public IEnumerator WithoutHighlightFirst_TheFirstPressHighlights_AndTheNextPicks()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return ShowTwoChoices(arrows: true, ws: true, gamepad: false, highlightFirst: false);
            Assert.AreEqual(-1, HighlightedChoice(), "nothing is highlighted");
            yield return new WaitForSecondsRealtime(0.4f); // past the Choice Input Delay

            yield return Tap(keyboard.enterKey);
            Assert.AreEqual(0, HighlightedChoice(), "the first press highlights the first choice");
            Assert.AreEqual(2, Poetix.CurrentChoices.Count, "and picks nothing");

            yield return Tap(keyboard.enterKey);
            Assert.AreEqual(0, Poetix.CurrentChoices.Count, "the next press picks it");
        }

        [UnityTest]
        public IEnumerator Enter_PicksTheHighlightedChoice_AfterTheInputDelay()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return ShowTwoChoices(arrows: true, ws: false, gamepad: false);
            yield return Tap(keyboard.downArrowKey);
            Assert.AreEqual(1, HighlightedChoice());

            yield return new WaitForSecondsRealtime(0.4f); // past the Choice Input Delay
            yield return Tap(keyboard.enterKey);
            Assert.AreEqual(100, Poetix.GetVar<int>("Gold"), "the second choice changes nothing");
            Assert.AreEqual(0, Poetix.CurrentChoices.Count, "a choice was picked");
        }
    }
}
#endif
