#nullable enable
using System.IO;
using NUnit.Framework;
using PoetixSDK.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PoetixSDK.Tests.Editor
{
    /// <summary>The standalone Dialogue Manager object and the guide its Inspector links to.</summary>
    public class DialogueManagerInspectorTests
    {
        [Test]
        public void CreatedManager_HidesItsTransform_AndKeepsItWhenSaved()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            DialogueBoxCreator.CreateDialogueManagerMenu();

            var manager = Selection.activeGameObject.GetComponent<DialogueManager>();
            Assert.IsNotNull(manager);
            Assert.IsTrue((manager.transform.hideFlags & HideFlags.HideInInspector) != 0);
            Assert.IsTrue((manager.transform.hideFlags & HideFlags.DontSave) == 0);
        }

        [Test]
        public void Box_HidesAPlainTransform_AndKeepsARectTransform()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // No Canvas or text: a full box needs a graphics device, which batch runs do not have.
            var plain = new GameObject("Plain");
            plain.SetActive(false);
            plain.AddComponent<PoetixSDK.UI.DialogueBox>();
            var rect = new GameObject("Rect", typeof(RectTransform));
            rect.SetActive(false);
            rect.AddComponent<PoetixSDK.UI.DialogueBox>();

            bool plainHidden = (plain.transform.hideFlags & HideFlags.HideInInspector) != 0;
            bool rectHidden = (rect.transform.hideFlags & HideFlags.HideInInspector) != 0;
            // Removed now, so the theme they would apply on the next editor update does not reach a later test.
            Object.DestroyImmediate(plain);
            Object.DestroyImmediate(rect);

            Assert.IsTrue(plainHidden);
            Assert.IsFalse(rectHidden);
        }

        [Test]
        public void Guide_IsFound_AndHasTheCustomUiSection()
        {
            string? path = PoetixDocs.GuidePath();

            Assert.IsNotNull(path);
            Assert.IsTrue(File.Exists(path), path);
            Assert.Greater(PoetixDocs.CustomUiLine(File.ReadAllText(path!)), 0);
        }

        [Test]
        public void FindLine_FindsAWholeHeading_AndNothingElse()
        {
            const string text = "# Title\r\n### Other heading\n### Heading\n";

            Assert.AreEqual(3, PoetixDocs.FindLine(text, "### Heading"));
            Assert.AreEqual(-1, PoetixDocs.FindLine(text, "### Head"));
        }
    }
}
