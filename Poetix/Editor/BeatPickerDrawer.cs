using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PoetixSDK.Core;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Custom PropertyDrawer rendering a searchable/selectable dropdown of human-readable beat names
    /// for any string property decorated with [BeatPicker].
    /// </summary>
    [CustomPropertyDrawer(typeof(BeatPickerAttribute))]
    public class BeatPickerDrawer : PropertyDrawer
    {
        private static readonly Dictionary<string, (int Hash, BeatList List)> Cache = new();

        private struct BeatOption
        {
            public string Display;
            public string Name;
            public string Id;
        }

        private sealed class BeatList
        {
            public readonly List<BeatOption> Options = new();
            public readonly List<string> RootNames = new();
        }

        private const float HelpBoxSpacing = 2f;

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight;
            string? message = GetRootMessage(property, out _);
            if (message != null)
            {
                height += HelpBoxSpacing + HelpBoxHeight(message);
            }
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var lineRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            DrawPopup(lineRect, property, label);

            string? message = GetRootMessage(property, out var messageType);
            if (message != null)
            {
                float y = lineRect.yMax + HelpBoxSpacing;
                var boxRect = EditorGUI.IndentedRect(new Rect(position.x, y, position.width, position.yMax - y));
                EditorGUI.HelpBox(boxRect, message, messageType);
            }
        }

        private void DrawPopup(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            var storyAsset = FindStoryAsset(property, ((BeatPickerAttribute)attribute).StoryAssetFieldName);
            if (storyAsset == null || string.IsNullOrEmpty(storyAsset.JsonPayload))
            {
                // Fallback to standard text field if no asset is linked yet
                EditorGUI.PropertyField(position, property, new GUIContent(label.text, label.tooltip + " (Assign a StoryAsset to enable the beat dropdown)"));
                return;
            }

            var options = GetBeatList(storyAsset).Options;
            if (options.Count == 0)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            string currentValue = property.stringValue ?? string.Empty;
            int selectedIndex = 0; // default to the first option: the root beat

            string[] displayStrings = new string[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                displayStrings[i] = options[i].Display;
                // Match either by human-readable Name OR legacy ID
                if (i > 0 && !string.IsNullOrEmpty(currentValue) &&
                    (string.Equals(options[i].Name, currentValue, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(options[i].Id, currentValue, StringComparison.OrdinalIgnoreCase)))
                {
                    selectedIndex = i;
                }
            }

            // If the current value is not recognized in the story asset, dynamically append it so it's not lost
            if (selectedIndex == 0 && !string.IsNullOrEmpty(currentValue))
            {
                var extended = new List<string>(displayStrings);
                extended.Add(EscapeMenuText($"[Unknown Beat] ({currentValue})"));
                displayStrings = extended.ToArray();
                selectedIndex = displayStrings.Length - 1;
            }

            int newIndex = EditorGUI.Popup(position, label.text, selectedIndex, displayStrings);
            if (newIndex != selectedIndex && newIndex >= 0 && newIndex < options.Count)
            {
                // Store the human-readable Beat Name
                property.stringValue = options[newIndex].Name;
            }

            EditorGUI.EndProperty();
        }

        /// <summary>
        /// Returns a warning when the field is left on Root Beat and the story does not have exactly one root,
        /// so it is clear which beat will play (or that none can).
        /// </summary>
        private string? GetRootMessage(SerializedProperty property, out MessageType messageType)
        {
            messageType = MessageType.None;
            if (property.propertyType != SerializedPropertyType.String || !string.IsNullOrEmpty(property.stringValue)) return null;

            var storyAsset = FindStoryAsset(property, ((BeatPickerAttribute)attribute).StoryAssetFieldName);
            if (storyAsset == null || string.IsNullOrEmpty(storyAsset.JsonPayload)) return null;

            var list = GetBeatList(storyAsset);
            if (list.Options.Count <= 1) return null;

            var roots = list.RootNames;
            if (roots.Count == 0)
            {
                messageType = MessageType.Error;
                return "This story has no root beat (every beat is reached by a choice), so it cannot start on its own. Pick a starting beat.";
            }
            if (roots.Count > 1)
            {
                messageType = MessageType.Warning;
                const int maxListed = 4;
                string listed = string.Join(", ", roots.GetRange(0, Math.Min(maxListed, roots.Count)));
                if (roots.Count > maxListed) listed += ", …";
                return $"This story has {roots.Count} starting points ({listed}). Root Beat uses {roots[0]}; pick one to be sure.";
            }
            return null;
        }

        private static float HelpBoxHeight(string message)
        {
            float width = Mathf.Max(100f, EditorGUIUtility.currentViewWidth - 60f);
            // The help box icon takes roughly 40 pixels of the width.
            return Mathf.Max(EditorGUIUtility.singleLineHeight * 2f, EditorStyles.helpBox.CalcHeight(new GUIContent(message), width - 40f));
        }

        private static BeatList GetBeatList(StoryAsset asset)
        {
            string payload = asset.JsonPayload;
            int hash = payload.GetHashCode();
            // Keyed by asset GUID: instance IDs are obsolete (errors from Unity 6.5) and change between sessions.
            string assetPath = AssetDatabase.GetAssetPath(asset);
            string key = string.IsNullOrEmpty(assetPath) ? asset.name : AssetDatabase.AssetPathToGUID(assetPath);

            if (Cache.TryGetValue(key, out var cached) && cached.Hash == hash)
            {
                return cached.List;
            }

            var list = new BeatList();
            try
            {
                var story = JsonParser.ParseStory(payload);
                if (story?.Beats != null)
                {
                    foreach (var root in SceneSimulatorManager.FindRootBeats(story.Beats))
                    {
                        list.RootNames.Add(DisplayName(root));
                    }

                    foreach (var beat in story.Beats)
                    {
                        if (beat == null || beat.DeletedAt != null) continue;
                        string storedValue = !string.IsNullOrWhiteSpace(beat.Name)
                            ? beat.Name
                            : (beat.Id ?? string.Empty);
                        list.Options.Add(new BeatOption { Display = EscapeMenuText(DisplayName(beat)), Name = storedValue, Id = beat.Id ?? string.Empty });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BeatPickerDrawer] Could not parse beats from StoryAsset: {ex.Message}");
            }

            string rootLabel = list.RootNames.Count switch
            {
                0 => "★ Root Beat (none found)",
                _ => $"★ Root Beat ({list.RootNames[0]})",
            };
            list.Options.Insert(0, new BeatOption { Display = EscapeMenuText(rootLabel), Name = "", Id = "" });

            Cache[key] = (hash, list);
            return list;
        }

        private static string DisplayName(Beat beat)
        {
            if (!string.IsNullOrWhiteSpace(beat.Name)) return beat.Name;
            return !string.IsNullOrWhiteSpace(beat.Id) ? $"Untitled Beat - {beat.Id}" : "Untitled Beat";
        }

        // Unity popups treat '/' as a submenu separator; a look-alike division slash keeps names on one level.
        private static string EscapeMenuText(string text) => text.Replace('/', '∕');

        private static StoryAsset? FindStoryAsset(SerializedProperty property, string fieldName)
        {
            var target = property.serializedObject.targetObject;
            if (target is DialogueManager runner && runner.StoryAsset != null)
            {
                return runner.StoryAsset;
            }

            var assetProp = property.serializedObject.FindProperty(fieldName);
            if (assetProp != null && assetProp.propertyType == SerializedPropertyType.ObjectReference)
            {
                if (assetProp.objectReferenceValue is StoryAsset da) return da;
            }

            // Also check for "storyAsset" or "dialogueAsset" fallbacks if a custom name wasn't found
            if (!string.Equals(fieldName, "storyAsset", StringComparison.Ordinal))
            {
                var fallbackProp = property.serializedObject.FindProperty("storyAsset");
                if (fallbackProp != null && fallbackProp.objectReferenceValue is StoryAsset daFallback)
                {
                    return daFallback;
                }
            }

            // Check if there is a DialogueManager on the same GameObject
            if (target is Component comp)
            {
                var localRunner = comp.GetComponent<DialogueManager>();
                if (localRunner != null && localRunner.StoryAsset != null)
                {
                    return localRunner.StoryAsset;
                }

                // A trigger without its own story plays the scene runner's story.
#if UNITY_2023_1_OR_NEWER
                var sceneRunner = UnityEngine.Object.FindAnyObjectByType<DialogueManager>();
#else
                var sceneRunner = UnityEngine.Object.FindObjectOfType<DialogueManager>();
#endif
                if (sceneRunner != null && sceneRunner.StoryAsset != null)
                {
                    return sceneRunner.StoryAsset;
                }
            }

            return null;
        }
    }
}
