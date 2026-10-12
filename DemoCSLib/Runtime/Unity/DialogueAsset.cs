using UnityEngine;

namespace DialogueSystem
{
    public class DialogueAsset : ScriptableObject
    {
        [SerializeField, HideInInspector]
        private string jsonPayload;

        public string JsonPayload => jsonPayload;

        public void SetPayload(string payload)
        {
            jsonPayload = payload;
        }
    }
}
