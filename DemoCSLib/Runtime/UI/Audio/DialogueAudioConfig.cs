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

        public AudioClip? DialogueOpenClip
        {
            get => dialogueOpenClip;
            set => dialogueOpenClip = value;
        }

        public AudioClip? DialogueCloseClip
        {
            get => dialogueCloseClip;
            set => dialogueCloseClip = value;
        }

        public AudioClip? DialogueNextClip
        {
            get => dialogueNextClip;
            set => dialogueNextClip = value;
        }

        public AudioClip? ChoiceHoverClip
        {
            get => choiceHoverClip;
            set => choiceHoverClip = value;
        }

        public AudioClip? ChoiceSelectClip
        {
            get => choiceSelectClip;
            set => choiceSelectClip = value;
        }

        public AudioClip? TypewriterBlipClip
        {
            get => typewriterBlipClip;
            set => typewriterBlipClip = value;
        }

        public Action? CustomPlayOpen { get; set; }
        public Action? CustomPlayClose { get; set; }
        public Action? CustomPlayNext { get; set; }
        public Action? CustomPlayChoiceHover { get; set; }
        public Action? CustomPlayChoiceSelect { get; set; }
        public Action? CustomPlayTypewriterBlip { get; set; }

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

        public void PlayOpen()
        {
            if (CustomPlayOpen != null) { CustomPlayOpen.Invoke(); return; }
            Play(dialogueOpenClip, 0.75f);
        }

        public void PlayClose()
        {
            if (CustomPlayClose != null) { CustomPlayClose.Invoke(); return; }
            Play(dialogueCloseClip, 0.75f);
        }

        public void PlayNext()
        {
            if (CustomPlayNext != null) { CustomPlayNext.Invoke(); return; }
            Play(dialogueNextClip, 0.65f);
        }

        public void PlayChoiceHover()
        {
            if (CustomPlayChoiceHover != null) { CustomPlayChoiceHover.Invoke(); return; }
            Play(choiceHoverClip, 0.55f);
        }

        public void PlayChoiceSelect()
        {
            if (CustomPlayChoiceSelect != null) { CustomPlayChoiceSelect.Invoke(); return; }
            var clip = choiceSelectClip != null ? choiceSelectClip : dialogueNextClip;
            Play(clip, 0.75f);
        }

        public void PlayTypewriterBlip()
        {
            if (CustomPlayTypewriterBlip != null)
            {
                CustomPlayTypewriterBlip.Invoke();
                return;
            }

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
