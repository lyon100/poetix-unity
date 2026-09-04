using System;
using UnityEngine;

namespace DialogueSystem.UI.Audio
{
    /// <summary>
    /// Pluggable audio configuration for dialogue windows, choice interactions, and typewriter typing blips.
    /// Can be embedded in UI components or configured via ScriptableObject / Inspector slots.
    /// </summary>
    [Serializable]
    public class DialogueAudioConfig
    {
        [Header("Audio Source")]
        [Tooltip("Audio source used for playback. If unassigned, one will be created automatically.")]
        [SerializeField] private AudioSource audioSource;

        [Header("Dialogue Lifecycle SFX")]
        [SerializeField] private AudioClip dialogueOpenClip;
        [SerializeField] private AudioClip dialogueCloseClip;
        [SerializeField] private AudioClip dialogueNextClip;

        [Header("Choice Interaction SFX")]
        [SerializeField] private AudioClip choiceHoverClip;
        [SerializeField] private AudioClip choiceSelectClip;

        [Header("Typewriter Blip SFX")]
        [SerializeField] private AudioClip typewriterBlipClip;
        [Range(0f, 0.3f)]
        [SerializeField] private float typewriterPitchJitter = 0.08f;

        [Header("Volume Controls")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;

        public AudioSource AudioSource
        {
            get => audioSource;
            set => audioSource = value;
        }

        public void Initialize(GameObject host)
        {
            if (audioSource == null && host != null)
            {
                audioSource = host.GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = host.AddComponent<AudioSource>();
                }
                audioSource.spatialBlend = 0f; // 2D UI sound
                audioSource.playOnAwake = false;
            }
        }

        public void PlayOpen() => Play(dialogueOpenClip, 0.75f);
        public void PlayClose() => Play(dialogueCloseClip, 0.75f);
        public void PlayNext() => Play(dialogueNextClip, 0.65f);
        public void PlayChoiceHover() => Play(choiceHoverClip, 0.55f);
        public void PlayChoiceSelect() => Play(choiceSelectClip, 0.75f);

        public void PlayTypewriterBlip()
        {
            if (audioSource == null || typewriterBlipClip == null) return;

            float originalPitch = audioSource.pitch;
            if (typewriterPitchJitter > 0f)
            {
                audioSource.pitch = UnityEngine.Random.Range(1f - typewriterPitchJitter, 1f + typewriterPitchJitter);
            }
            audioSource.PlayOneShot(typewriterBlipClip, masterVolume * 0.35f);
            audioSource.pitch = originalPitch;
        }

        private void Play(AudioClip clip, float volume = 1f)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, masterVolume * volume);
            }
        }
    }
}
