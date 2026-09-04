using UnityEngine;
using DialogueSystem.UI;
using SampleGame2D.Audio;

namespace SampleGame2D.UI
{
    /// <summary>
    /// SampleGame2D integration wrapper for the package's <see cref="StandardDialogueUI"/>.
    /// Preserves Unity scene/prefab serialization while delegating core presentation logic to the package.
    /// Automatically synchronizes audio clips from AudioSFXManager if unassigned.
    /// </summary>
    public class DialogueUI : StandardDialogueUI
    {
        public static new DialogueUI? Instance => StandardDialogueUI.Instance as DialogueUI;
        public static new bool IsDialogueOpen => StandardDialogueUI.IsDialogueOpen;

        protected override void Awake()
        {
            base.Awake();
            SyncAudioClips();
        }

        protected override void Start()
        {
            base.Start();
            SyncAudioClips();
        }

        private void SyncAudioClips()
        {
            var sfx = AudioSFXManager.Instance ?? FindFirstObjectByType<AudioSFXManager>();
            if (sfx != null)
            {
                if (AudioConfig.AudioSource == null) AudioConfig.AudioSource = sfx.GetComponent<AudioSource>();
                if (AudioConfig.DialogueOpenClip == null) AudioConfig.DialogueOpenClip = sfx.DialogueOpenClip;
                if (AudioConfig.DialogueCloseClip == null) AudioConfig.DialogueCloseClip = sfx.DialogueCloseClip;
                if (AudioConfig.DialogueNextClip == null) AudioConfig.DialogueNextClip = sfx.DialogueNextClip;
                if (AudioConfig.ChoiceHoverClip == null) AudioConfig.ChoiceHoverClip = sfx.ChoiceHoverClip;
                if (AudioConfig.ChoiceSelectClip == null) AudioConfig.ChoiceSelectClip = sfx.DialogueNextClip;
                if (AudioConfig.TypewriterBlipClip == null) AudioConfig.TypewriterBlipClip = sfx.TypewriterBlipClip;
            }
        }
    }
}
