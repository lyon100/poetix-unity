using UnityEngine;

namespace Poetix
{
    /// <summary>
    /// Unity ScriptableObject container holding compiled story graphs, beats, and blackboard variables.
    /// Created automatically by <see cref="Poetix.Editor.DialogueImporter"/> when importing .story JSON files.
    /// </summary>
    public class DialogueAsset : ScriptableObject
    {
        [SerializeField, HideInInspector]
        private string jsonPayload = string.Empty;

        /// <summary>Gets the raw JSON text payload representing the compiled story.</summary>
        public string JsonPayload => jsonPayload;

        /// <summary>Returns the raw JSON text payload representing the compiled story.</summary>
        /// <returns>The raw story JSON string.</returns>
        public string GetStoryJson() => jsonPayload;

        /// <summary>Assigns the raw JSON text payload for this story asset.</summary>
        /// <param name="payload">The story JSON text.</param>
        public void SetPayload(string payload)
        {
            jsonPayload = payload;
        }
    }
}
