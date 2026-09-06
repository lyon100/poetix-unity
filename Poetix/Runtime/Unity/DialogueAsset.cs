using UnityEngine;

namespace Poetix
{
    public class DialogueAsset : ScriptableObject
    {
        [SerializeField, HideInInspector]
        private string jsonPayload;

        public string JsonPayload => jsonPayload;
        public string GetStoryJson() => jsonPayload;

        public void SetPayload(string payload)
        {
            jsonPayload = payload;
        }
    }
}
