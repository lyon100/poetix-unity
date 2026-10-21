using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Poetix.Core;

namespace Poetix.Editor
{
    /// <summary>
    /// Custom PropertyDrawer rendering a searchable/selectable dropdown of human-readable beat names
    /// for any string property decorated with [BeatPicker].
    /// </summary>
    [CustomPropertyDrawer(typeof(BeatPickerAttribute))]
    public class BeatPickerDrawer : PropertyDrawer
    {
        private static readonly Dictionary<string, (int Hash, List<BeatOption> Options)> Cache = new();

        private struct BeatOption
        {
            public string Display;
            public string Name;
            public string Id;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            var beatPicker = (BeatPickerAttribute)attribute;
            var storyAsset = FindStoryAsset(property, beatPicker.StoryAssetFieldName);

            if (storyAsset == null || string.IsNullOrEmpty(storyAsset.JsonPayload))
            {
                // Fallback to standard text field if no asset is linked yet
                EditorGUI.PropertyField(position, property, new GUIContent(label.text, label.tooltip + " (Assign a StoryAsset to enable the beat dropdown)"));
                return;
            }

            var options = GetBeatOptions(storyAsset);
            if (options.Count == 0)
            {
                EditorGUI.PropertyField(position, property, label);
                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            string currentValue = property.stringValue ?? string.Empty;
            int selectedIndex = 0; // default to first option: "(Default / Root Beat)"

            string[] displayStrings = new string[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                displayStrings[i] = options[i].Display;
                // Match either by human-readable Name OR legacy ID
                if (!string.IsNullOrEmpty(currentValue) &&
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
                extended.Add($"[Unknown Beat] ({currentValue})");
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

        private static List<BeatOption> GetBeatOptions(DialogueAsset asset)
        {
            string payload = asset.JsonPayload;
            int hash = payload.GetHashCode();
            // Keyed by asset GUID: instance IDs are obsolete (errors from Unity 6.5) and change between sessions.
            string assetPath = AssetDatabase.GetAssetPath(asset);
            string key = string.IsNullOrEmpty(assetPath) ? asset.name : AssetDatabase.AssetPathToGUID(assetPath);

            if (Cache.TryGetValue(key, out var cached) && cached.Hash == hash)
            {
                return cached.Options;
            }

            var options = new List<BeatOption>
            {
                new BeatOption { Display = "★ (Root Beat / Auto-Detect)", Name = "", Id = "" }
            };

            try
            {
                var story = JsonParser.ParseStory(payload);
                if (story?.Beats != null)
                {
                    foreach (var beat in story.Beats)
                    {
                        string displayName = string.IsNullOrWhiteSpace(beat.Name)
                            ? (!string.IsNullOrWhiteSpace(beat.Id) ? $"(Untitled Beat - {beat.Id})" : "(Untitled Beat)")
                            : beat.Name;
                        string storedValue = !string.IsNullOrWhiteSpace(beat.Name)
                            ? beat.Name
                            : (beat.Id ?? string.Empty);
                        options.Add(new BeatOption { Display = displayName, Name = storedValue, Id = beat.Id ?? string.Empty });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[BeatPickerDrawer] Could not parse beats from StoryAsset: {ex.Message}");
            }

            Cache[key] = (hash, options);
            return options;
        }

        private static DialogueAsset? FindStoryAsset(SerializedProperty property, string fieldName)
        {
            var target = property.serializedObject.targetObject;
            if (target is DialogueRunner runner && runner.storyAsset != null)
            {
                return runner.storyAsset;
            }

            var assetProp = property.serializedObject.FindProperty(fieldName);
            if (assetProp != null && assetProp.propertyType == SerializedPropertyType.ObjectReference)
            {
                if (assetProp.objectReferenceValue is DialogueAsset da) return da;
            }

            // Also check for "storyAsset" or "dialogueAsset" fallbacks if a custom name wasn't found
            if (!string.Equals(fieldName, "storyAsset", StringComparison.Ordinal))
            {
                var fallbackProp = property.serializedObject.FindProperty("storyAsset");
                if (fallbackProp != null && fallbackProp.objectReferenceValue is DialogueAsset daFallback)
                {
                    return daFallback;
                }
            }

            // Check if there is a DialogueRunner on the same GameObject
            if (target is Component comp)
            {
                var localRunner = comp.GetComponent<DialogueRunner>();
                if (localRunner != null && localRunner.storyAsset != null)
                {
                    return localRunner.storyAsset;
                }
            }

            return null;
        }
    }
}
