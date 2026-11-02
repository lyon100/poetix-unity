#if UNITY_EDITOR
#nullable enable
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Inspector for a <see cref="DialogueStarter"/>: shows only the settings the chosen Start On mode uses, and
    /// explains the setup mistakes that make a trigger silently do nothing (no trigger collider, no tagged player,
    /// no Rigidbody, 2D and 3D colliders mixed).
    /// </summary>
    [CustomEditor(typeof(DialogueStarter), true)]
    [CanEditMultipleObjects]
    public class DialogueStarterEditor : UnityEditor.Editor
    {
        private static readonly string[] EventProperties =
        {
            "onPlayerEntered", "onPlayerExited", "onPointerEntered", "onPointerExited", "onDialogueStarted", "onDialogueEnded"
        };

        private static readonly HashSet<string> KnownProperties = new()
        {
            "m_Script", "storyAsset", "startingBeatName", "startOn", "playOnce", "interactKey", "interactWithGamepad",
            "interactAction", "clickOnlyInRange", "playerTag", "interactionPrompt", "targetManager",
            "onPlayerEntered", "onPlayerExited", "onPointerEntered", "onPointerExited", "onDialogueStarted", "onDialogueEnded"
        };

        private void OnEnable()
        {
            DialogueManagerGUI.RefreshStoryPaths();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DialogueManagerGUI.WidenLabels();

            DialogueManagerGUI.DrawStoryRow(serializedObject);
            var beat = serializedObject.FindProperty("startingBeatName");
            EditorGUILayout.PropertyField(beat, new GUIContent("Start From", beat.tooltip));

            EditorGUILayout.Space(4);
            var startOn = serializedObject.FindProperty("startOn");
            EditorGUILayout.PropertyField(startOn, new GUIContent("Start On", startOn.tooltip));
            var mode = startOn.hasMultipleDifferentValues ? (DialogueStarter.StartMode?)null : (DialogueStarter.StartMode)startOn.enumValueIndex;

            if (mode == DialogueStarter.StartMode.Manually)
            {
                EditorGUILayout.HelpBox("Call Play() on this component from your own code, a UnityEvent, a UI button or a " +
                                        "Timeline signal, e.g. from your game's interact system.", MessageType.None);
            }
            else
            {
                EditorGUI.indentLevel++;
                if (mode == DialogueStarter.StartMode.InteractKeyInRange || mode == null) DrawInteractFields();
                if (mode == DialogueStarter.StartMode.WhenClicked || mode == null) DrawClickFields();
                Draw("playOnce", "Play Once");
                if (UsesRange(mode)) Draw("playerTag", "Player Tag");
                EditorGUI.indentLevel--;
            }

            if (targets.Length == 1)
            {
                var starter = (DialogueStarter)target;
                DrawStoryCheck(starter);
                if (!EditorUtility.IsPersistent(starter))
                {
                    if (mode == DialogueStarter.StartMode.WhenClicked) DrawClickChecks(starter);
                    if (UsesRange(mode)) DrawSetupChecks(starter, serializedObject.FindProperty("playerTag").stringValue);
                }
            }

            EditorGUILayout.Space(6);
            if (DialogueManagerGUI.BeginSection("Events", "StarterEvents"))
            {
                foreach (string name in EventProperties)
                {
                    bool rangeEvent = name == "onPlayerEntered" || name == "onPlayerExited";
                    bool pointerEvent = name == "onPointerEntered" || name == "onPointerExited";
                    if (rangeEvent && !UsesRange(mode)) continue;
                    if (pointerEvent && mode != DialogueStarter.StartMode.WhenClicked && mode != null) continue;
                    EditorGUILayout.PropertyField(serializedObject.FindProperty(name));
                }
                DialogueManagerGUI.EndSection();
            }

            if (DialogueManagerGUI.BeginSection("Advanced", "StarterAdvanced"))
            {
                Draw("targetManager", "Dialogue Manager");
                DialogueManagerGUI.EndSection();
            }

            DrawExtraProperties();
            serializedObject.ApplyModifiedProperties();
            DialogueManagerGUI.ResetLabels();
        }

        private void DrawInteractFields()
        {
            var action = serializedObject.FindProperty("interactAction");
            bool hasAction = action != null && action.objectReferenceValue != null && !action.hasMultipleDifferentValues;
            using (new EditorGUI.DisabledScope(hasAction))
            {
                Draw("interactKey", "Interact Key");
                Draw("interactWithGamepad", "Also Gamepad A");
            }
            // Only exists when the project uses the Input System.
            if (action != null) EditorGUILayout.PropertyField(action, new GUIContent("Interact Action", action.tooltip));
            Draw("interactionPrompt", "Prompt");
        }

        private void DrawClickFields()
        {
            var inRange = serializedObject.FindProperty("clickOnlyInRange");
            EditorGUILayout.PropertyField(inRange, new GUIContent("Only in Range", inRange.tooltip));
            if (inRange.boolValue || inRange.hasMultipleDifferentValues) Draw("interactionPrompt", "Prompt");
        }

        // Whether the mode needs to know when the player is in range (the trigger collider and the player tag).
        private bool UsesRange(DialogueStarter.StartMode? mode)
        {
            switch (mode)
            {
                case DialogueStarter.StartMode.Manually: return false;
                case DialogueStarter.StartMode.WhenClicked:
                    var inRange = serializedObject.FindProperty("clickOnlyInRange");
                    return inRange.boolValue || inRange.hasMultipleDifferentValues;
                default: return true;
            }
        }

        // The mistakes that make clicks on the character do nothing: nothing solid to click, or no camera to click through.
        private static void DrawClickChecks(DialogueStarter starter)
        {
            var go = starter.gameObject;
            var parent = go.transform.parent;
            bool solid = go.GetComponentsInChildren<Collider>().Any(c => !c.isTrigger) ||
                         go.GetComponentsInChildren<Collider2D>().Any(c => !c.isTrigger) ||
                         (parent != null && (parent.GetComponents<Collider>().Any(c => !c.isTrigger) ||
                                             parent.GetComponents<Collider2D>().Any(c => !c.isTrigger)));
            if (!solid)
            {
                string where = parent != null ? $"'{parent.name}' (the object this one is under)" : "this object";
                EditorGUILayout.HelpBox($"There is nothing to click: add a collider without Is Trigger to {where}, covering " +
                                        "the character's sprite or model. Trigger colliders don't count, so clicking inside " +
                                        "the talking range doesn't start the conversation.", MessageType.Warning);
            }

            if (Camera.main == null)
            {
                EditorGUILayout.HelpBox("No camera is tagged MainCamera, so clicks can't reach the character. Select your " +
                                        "game camera and set its Tag to MainCamera.", MessageType.Warning);
            }
        }

        private void Draw(string property, string label)
        {
            var prop = serializedObject.FindProperty(property);
            EditorGUILayout.PropertyField(prop, new GUIContent(label, prop.tooltip));
        }

        private static void DrawStoryCheck(DialogueStarter starter)
        {
            if (EditorUtility.IsPersistent(starter)) return;
            var managers = FindAll<DialogueManager>();
            if (managers.Length == 0 && starter.TargetManager == null)
            {
                EditorGUILayout.HelpBox("This scene has no Dialogue Box, so nothing will show the conversation.", MessageType.Warning);
                if (!Application.isPlaying && GUILayout.Button("Create Dialogue Box"))
                {
                    DialogueBoxCreator.CreateDialogueBoxMenu();
                    GUIUtility.ExitGUI();
                }
                return;
            }

            if (starter.StoryAsset == null && managers.All(m => m.StoryAsset == null))
            {
                EditorGUILayout.HelpBox("No story assigned here or on the Dialogue Box, so there is nothing to play.", MessageType.Warning);
            }
        }

        // The mistakes that make Unity never report the player entering. Each one fails without any error at play time.
        private static void DrawSetupChecks(DialogueStarter starter, string tag)
        {
            var go = starter.gameObject;
            var colliders3D = go.GetComponents<Collider>();
            var colliders2D = go.GetComponents<Collider2D>();
            bool trigger3D = colliders3D.Any(c => c.isTrigger);
            bool trigger2D = colliders2D.Any(c => c.isTrigger);

            if (!trigger3D && !trigger2D)
            {
                if (colliders3D.Length > 0 || colliders2D.Length > 0)
                {
                    EditorGUILayout.HelpBox("This object's collider is solid, not a trigger, so the player bumps into it instead " +
                                            "of entering it. Add a second collider with Is Trigger ticked (usually larger, " +
                                            "covering the talking range), or tick Is Trigger on this one.", MessageType.Warning);
                }
                else
                {
                    EditorGUILayout.HelpBox("This object has no trigger collider, so it cannot tell when the player is in range.",
                        MessageType.Warning);
                }

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Add Sphere Trigger (3D)"))
                {
                    var sphere = Undo.AddComponent<SphereCollider>(go);
                    sphere.isTrigger = true;
                    sphere.radius = 2f;
                }
                if (GUILayout.Button("Add Circle Trigger (2D)"))
                {
                    var circle = Undo.AddComponent<CircleCollider2D>(go);
                    circle.isTrigger = true;
                    circle.radius = 2f;
                }
                EditorGUILayout.EndHorizontal();
                return;
            }

            if (string.IsNullOrEmpty(tag)) return;

            if (!UnityEditorInternal.InternalEditorUtility.tags.Contains(tag))
            {
                EditorGUILayout.HelpBox($"The tag '{tag}' does not exist in this project. Add it under Project Settings > " +
                                        "Tags and Layers, then give it to your player.", MessageType.Warning);
                return;
            }

            var players = GameObject.FindGameObjectsWithTag(tag);
            if (players.Length == 0)
            {
                EditorGUILayout.HelpBox($"No object in the open scenes is tagged '{tag}'. Select your player and set its Tag " +
                                        $"(top of the Inspector) to {tag}. Ignore this if the player is created at play time.",
                    MessageType.Warning);
                return;
            }

            var player = players[0];
            bool playerHas3D = player.GetComponentInChildren<Collider>() != null;
            bool playerHas2D = player.GetComponentInChildren<Collider2D>() != null;

            if (trigger3D && !trigger2D && !playerHas3D && playerHas2D)
            {
                EditorGUILayout.HelpBox($"This trigger is 3D but '{player.name}' only has 2D colliders, so they never touch. " +
                                        "Use a 2D trigger collider here (e.g. Circle Collider 2D).", MessageType.Warning);
                return;
            }
            if (trigger2D && !trigger3D && !playerHas2D && playerHas3D)
            {
                EditorGUILayout.HelpBox($"This trigger is 2D but '{player.name}' only has 3D colliders, so they never touch. " +
                                        "Use a 3D trigger collider here (e.g. Sphere Collider).", MessageType.Warning);
                return;
            }
            if (!playerHas3D && !playerHas2D)
            {
                EditorGUILayout.HelpBox($"'{player.name}' has no collider, so it can never enter this trigger.", MessageType.Warning);
                return;
            }

            // Unity only reports trigger contacts when one of the two objects has a Rigidbody (a Character Controller counts in 3D).
            bool uses2D = trigger2D && playerHas2D;
            bool hasBody = uses2D
                ? go.GetComponentInParent<Rigidbody2D>() != null || player.GetComponentInChildren<Rigidbody2D>() != null
                : go.GetComponentInParent<Rigidbody>() != null || player.GetComponentInChildren<Rigidbody>() != null ||
                  player.GetComponentInChildren<CharacterController>() != null;
            if (!hasBody)
            {
                string body = uses2D ? "Rigidbody 2D" : "Rigidbody";
                EditorGUILayout.HelpBox($"Neither '{player.name}' nor this object has a {body}, so Unity never reports the " +
                                        $"player entering. Add a {body} to the player (set it to Kinematic if your own " +
                                        "script moves the player).", MessageType.Warning);
            }
        }

        private void DrawExtraProperties()
        {
            var iterator = serializedObject.GetIterator();
            bool enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (!KnownProperties.Contains(iterator.name)) EditorGUILayout.PropertyField(iterator, true);
            }
        }

        private static T[] FindAll<T>() where T : Object
        {
#if UNITY_6000_6_OR_NEWER
            return Object.FindObjectsByType<T>();
#elif UNITY_2023_1_OR_NEWER
            return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
            return Object.FindObjectsOfType<T>();
#endif
        }
    }
}
#endif
