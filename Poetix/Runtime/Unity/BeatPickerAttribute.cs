using System;

using UnityEngine;

namespace PoetixSDK
{
    /// <summary>
    /// Displays a dropdown of human-readable beat names from an assigned StoryAsset or DialogueManager
    /// rather than requiring manual hexadecimal ID entry in the Unity Inspector.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = true, AllowMultiple = false)]
    public class BeatPickerAttribute : PropertyAttribute
    {
        /// <summary>
        /// Name of the sibling StoryAsset or DialogueManager field on the same MonoBehaviour.
        /// Defaults to "storyAsset".
        /// </summary>
        public string StoryAssetFieldName { get; }

        public BeatPickerAttribute(string storyAssetFieldName = "storyAsset")
        {
            StoryAssetFieldName = storyAssetFieldName;
        }
    }
}
