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
