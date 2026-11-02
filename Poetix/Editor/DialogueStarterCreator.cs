#if UNITY_EDITOR
#nullable enable
using UnityEditor;
using UnityEngine;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// The ready-made objects under GameObject > Poetix that start a conversation: presets of one
    /// <see cref="DialogueStarter"/>. Right-clicking a character in the Hierarchy adds the talking range to it.
    /// </summary>
    internal static class DialogueStarterCreator
    {
        private const float TalkRangeRadius = 2f;

        /// <summary>A character the player talks to with the interact key while in range.</summary>
        [MenuItem("GameObject/Poetix/Talking Character", false, 22)]
        private static void CreateTalkingCharacter(MenuCommand command)
        {
            CreateCharacter(command, "Talking Character", DialogueStarter.StartMode.InteractKeyInRange);
        }

        /// <summary>A character the player clicks or taps to talk to, while in range.</summary>
        [MenuItem("GameObject/Poetix/Clickable Character", false, 23)]
        private static void CreateClickableCharacter(MenuCommand command)
        {
            CreateCharacter(command, "Clickable Character", DialogueStarter.StartMode.WhenClicked);
        }

        /// <summary>Creates an invisible area that starts a conversation once, the first time the player walks into it.</summary>
        [MenuItem("GameObject/Poetix/Dialogue Area", false, 24)]
        private static void CreateDialogueArea(MenuCommand command)
        {
            var go = new GameObject("Dialogue Area");
            if (In2D(command.context as GameObject))
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(3f, 3f);
            }
            else
            {
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(3f, 2f, 3f);
            }

            var starter = go.AddComponent<DialogueStarter>();
            starter.StartOn = DialogueStarter.StartMode.WhenPlayerEnters;
            starter.PlayOnce = true;

            if (command.context is GameObject parent)
            {
                GameObjectUtility.SetParentAndAlign(go, parent);
            }
            else if (SceneView.lastActiveSceneView != null)
            {
                go.transform.position = SceneView.lastActiveSceneView.pivot;
            }

            Undo.RegisterCreatedObjectUndo(go, "Create Dialogue Area");
            Selection.activeGameObject = go;
        }

        // The right-clicked object is the character, and gets a "Talk Range" child. With nothing right-clicked, a
        // placeholder character with a solid collider is created for the user's sprite or model to go under.
        private static void CreateCharacter(MenuCommand command, string name, DialogueStarter.StartMode mode)
        {
            var character = command.context as GameObject;
            bool in2D = In2D(character);

            if (character == null)
            {
                character = new GameObject(name);
                if (in2D)
                {
                    character.AddComponent<BoxCollider2D>().size = new Vector2(1f, 1f);
                }
                else
                {
                    var capsule = character.AddComponent<CapsuleCollider>();
                    capsule.center = new Vector3(0f, 1f, 0f);
                    capsule.height = 2f;
                    capsule.radius = 0.5f;
                }
                if (SceneView.lastActiveSceneView != null) character.transform.position = SceneView.lastActiveSceneView.pivot;
                Undo.RegisterCreatedObjectUndo(character, $"Create {name}");
            }

            var range = new GameObject("Talk Range");
            if (in2D)
            {
                var circle = range.AddComponent<CircleCollider2D>();
                circle.isTrigger = true;
                circle.radius = TalkRangeRadius;
            }
            else
            {
                var sphere = range.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = TalkRangeRadius;
            }
            range.AddComponent<DialogueStarter>().StartOn = mode;

            GameObjectUtility.SetParentAndAlign(range, character);
            Undo.RegisterCreatedObjectUndo(range, $"Create {name}");
            Selection.activeGameObject = range;
        }

        // A right-clicked object decides by what it already has (sprites and 2D colliders, or meshes and 3D colliders);
        // otherwise the Scene view's 2D mode does.
        private static bool In2D(GameObject? context)
        {
            if (context != null)
            {
                if (context.GetComponentInChildren<Collider2D>() != null || context.GetComponentInChildren<SpriteRenderer>() != null) return true;
                if (context.GetComponentInChildren<Collider>() != null || context.GetComponentInChildren<MeshRenderer>() != null ||
                    context.GetComponentInChildren<SkinnedMeshRenderer>() != null)
                {
                    return false;
                }
            }
            return SceneView.lastActiveSceneView != null && SceneView.lastActiveSceneView.in2DMode;
        }
    }
}
#endif
