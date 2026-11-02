#if ENABLE_INPUT_SYSTEM
#nullable enable
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PoetixSDK.Tests.PlayMode
{
    /// <summary>The Dialogue Starter's When clicked mode, with a simulated mouse (Input System projects).</summary>
    public class PoetixStarterTests : InputTestFixture
    {
        private readonly List<Object> _created = new();
        private Mouse _mouse = null!;
        private Camera _camera = null!;
        private GameObject _character = null!;
        private DialogueStarter _starter = null!;

        public override void Setup()
        {
            base.Setup();
            DialogueManager.ClearGlobalBlackboardCache();
            _mouse = InputSystem.AddDevice<Mouse>();

            var story = ScriptableObject.CreateInstance<StoryAsset>();
            story.SetPayload(PoetixPlayModeTests.StoryJson);
            _created.Add(story);

            // A Dialogue Manager with no Dialogue Box, so no UI is under the mouse.
            var managerObject = new GameObject("Manager");
            managerObject.AddComponent<DialogueManager>().StoryAsset = story;
            _created.Add(managerObject);

            var cameraObject = new GameObject("Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            _camera = cameraObject.AddComponent<Camera>();
            _created.Add(cameraObject);

            // The character, built like GameObject > Poetix > Clickable Character: a solid collider, and a child with the
            // talking range and the starter.
            _character = new GameObject("Character");
            _character.AddComponent<BoxCollider>().size = Vector3.one;
            _created.Add(_character);
            var range = new GameObject("Talk Range");
            range.transform.SetParent(_character.transform, false);
            range.AddComponent<SphereCollider>().isTrigger = true;
            ((SphereCollider)range.GetComponent<Collider>()).radius = 2f;
            _starter = range.AddComponent<DialogueStarter>();
            _starter.StartOn = DialogueStarter.StartMode.WhenClicked;
            _starter.StartingBeatName = "Intro";
        }

        public override void TearDown()
        {
            foreach (var obj in _created)
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            _created.Clear();
            DialogueManager.ClearGlobalBlackboardCache();
            base.TearDown();
        }

        private void PointAt(Vector3 world) => Set(_mouse.position, (Vector2)_camera.WorldToScreenPoint(world));

        private IEnumerator Click()
        {
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
        }

        private IEnumerator AddPlayer(Vector3 position)
        {
            var player = new GameObject("Player") { tag = "Player" };
            player.AddComponent<SphereCollider>().radius = 0.5f;
            player.AddComponent<Rigidbody>().isKinematic = true;
            _created.Add(player);
            yield return MovePlayer(player, position);
        }

        // Waits for physics to report the trigger, then for a normal frame: the mouse can't be set during a physics step.
        private static IEnumerator MovePlayer(GameObject player, Vector3 position)
        {
            player.transform.position = position;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Click_StartsTheConversation_OnRelease()
        {
            _starter.ClickOnlyInRange = false;
            PointAt(_character.transform.position);
            yield return null;

            Press(_mouse.leftButton);
            yield return null;
            Assert.IsFalse(Poetix.IsPlaying, "the press alone starts nothing, so it can't also advance the first line");

            Release(_mouse.leftButton);
            yield return null;
            Assert.IsTrue(Poetix.IsPlaying, "pressing and releasing on the character starts its conversation");
        }

        [UnityTest]
        public IEnumerator Click_BesideTheCharacter_OrInsideTheTalkRange_DoesNothing()
        {
            _starter.ClickOnlyInRange = false;
            PointAt(new Vector3(1.5f, 0f, 0f)); // inside the trigger range, outside the solid collider
            yield return null;
            yield return Click();
            Assert.IsFalse(Poetix.IsPlaying, "the talking range is a trigger, and triggers aren't clickable");
        }

        [UnityTest]
        public IEnumerator OnlyInRange_IgnoresClicks_UntilThePlayerIsInRange()
        {
            yield return AddPlayer(new Vector3(6f, 0f, 0f));
            PointAt(_character.transform.position);
            yield return null;
            yield return Click();
            Assert.IsFalse(Poetix.IsPlaying, "Only in Range is on by default, and the player is far away");

            yield return MovePlayer(GameObject.FindWithTag("Player"), new Vector3(1.5f, 0f, 0f));
            Assert.IsTrue(_starter.IsPlayerInRange);

            yield return Click();
            Assert.IsTrue(Poetix.IsPlaying, "the same click works once the player is in range");
        }

        [UnityTest]
        public IEnumerator APressDuringTheConversation_DoesNotRestartIt()
        {
            _starter.ClickOnlyInRange = false;
            PointAt(_character.transform.position);
            yield return null;
            yield return Click();
            Assert.IsTrue(Poetix.IsPlaying);

            // The press that ends a conversation (e.g. clicking past its last line), released over the character.
            Press(_mouse.leftButton);
            yield return null;
            Poetix.Stop();
            yield return null;
            Release(_mouse.leftButton);
            yield return null;
            Assert.IsFalse(Poetix.IsPlaying, "the press began during the conversation, so it isn't a click on the character");

            yield return Click();
            Assert.IsTrue(Poetix.IsPlaying, "a new click starts it again");
        }

        [UnityTest]
        public IEnumerator PointerEvents_FollowTheMouse_OnlyWhileAClickWouldWork()
        {
            _starter.ClickOnlyInRange = false;
            int entered = 0, exited = 0;
            _starter.OnPointerEntered += () => entered++;
            _starter.OnPointerExited += () => exited++;

            PointAt(new Vector3(5f, 0f, 0f));
            yield return null;
            Assert.AreEqual(0, entered);

            PointAt(_character.transform.position);
            yield return null;
            Assert.AreEqual(1, entered, "the mouse moved over the character");
            Assert.IsTrue(_starter.IsPointerOver);

            yield return Click();
            yield return null;
            Assert.AreEqual(1, exited, "a playing conversation can't be clicked, so the hover ends");

            Poetix.Stop();
            yield return null;
            Assert.AreEqual(2, entered, "it can be clicked again, and the mouse is still over it");

            PointAt(new Vector3(5f, 0f, 0f));
            yield return null;
            Assert.AreEqual(2, exited, "the mouse left the character");
        }

        [UnityTest]
        public IEnumerator PlayOnce_StopsLaterClicks()
        {
            _starter.ClickOnlyInRange = false;
            _starter.PlayOnce = true;
            PointAt(_character.transform.position);
            yield return null;
            yield return Click();
            Assert.IsTrue(Poetix.IsPlaying);
            Poetix.Stop();
            yield return null;

            yield return Click();
            Assert.IsFalse(Poetix.IsPlaying, "Play Once");
        }
    }
}
#endif
