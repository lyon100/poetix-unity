using System;

using UnityEngine;

namespace Poetix.UI.Audio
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
        [SerializeField] private AudioSource? audioSource;

        [Header("Dialogue Lifecycle SFX")]
        [SerializeField] private AudioClip? dialogueOpenClip;
        [SerializeField] private AudioClip? dialogueCloseClip;
        [SerializeField] private AudioClip? dialogueNextClip;

        [Header("Choice Interaction SFX")]
        [SerializeField] private AudioClip? choiceHoverClip;
        [SerializeField] private AudioClip? choiceSelectClip;

        [Header("Typewriter Blip SFX")]
        [SerializeField] private AudioClip? typewriterBlipClip;
        [Range(0f, 0.3f)]
        [SerializeField] private float typewriterPitchJitter = 0.08f;

        [Header("Volume Controls")]
        [Range(0f, 1f)][SerializeField] private float masterVolume = 1f;

        /// <summary>Gets or sets the AudioSource component used for audio playback.</summary>
        public AudioSource? AudioSource
        {
            get => audioSource;
            set => audioSource = value;
        }

        /// <summary>SFX played when a dialogue conversation opens.</summary>
        public AudioClip? DialogueOpenClip
        {
            get => dialogueOpenClip;
            set => dialogueOpenClip = value;
        }

        /// <summary>SFX played when a dialogue conversation closes.</summary>
        public AudioClip? DialogueCloseClip
        {
            get => dialogueCloseClip;
            set => dialogueCloseClip = value;
        }

        /// <summary>SFX played when advancing to the next dialogue line.</summary>
        public AudioClip? DialogueNextClip
        {
            get => dialogueNextClip;
            set => dialogueNextClip = value;
        }

        /// <summary>SFX played when hovering or selecting a choice button.</summary>
        public AudioClip? ChoiceHoverClip
        {
            get => choiceHoverClip;
            set => choiceHoverClip = value;
        }

        /// <summary>SFX played when confirming a dialogue choice.</summary>
        public AudioClip? ChoiceSelectClip
        {
            get => choiceSelectClip;
            set => choiceSelectClip = value;
        }

        /// <summary>Short audio blip played during typewriter text streaming.</summary>
        public AudioClip? TypewriterBlipClip
        {
            get => typewriterBlipClip;
            set => typewriterBlipClip = value;
        }

        // Theme-supplied clips layered over the configured ones. Kept out of serialization so switching
        // or clearing a theme never overwrites what was assigned in the Inspector.
        [NonSerialized] private AudioClip? _themeOpenClip;
        [NonSerialized] private AudioClip? _themeCloseClip;
        [NonSerialized] private AudioClip? _themeNextClip;
        [NonSerialized] private AudioClip? _themeChoiceHoverClip;
        [NonSerialized] private AudioClip? _themeChoiceSelectClip;
        [NonSerialized] private AudioClip? _themeTypewriterBlipClip;

        /// <summary>
        /// Sets theme clips that take precedence over the configured clips without replacing them.
        /// Pass null for any clip to fall back to the configured one.
        /// </summary>
        public void SetThemeClips(AudioClip? open, AudioClip? close, AudioClip? next, AudioClip? choiceHover, AudioClip? choiceSelect, AudioClip? typewriterBlip)
        {
            _themeOpenClip = open;
            _themeCloseClip = close;
            _themeNextClip = next;
            _themeChoiceHoverClip = choiceHover;
            _themeChoiceSelectClip = choiceSelect;
            _themeTypewriterBlipClip = typewriterBlip;
        }

        /// <summary>Removes all theme clips so playback uses the configured clips again.</summary>
        public void ClearThemeClips() => SetThemeClips(null, null, null, null, null, null);

        /// <summary>Optional custom delegate to override open SFX playback.</summary>
        public Action? CustomPlayOpen { get; set; }
        /// <summary>Optional custom delegate to override close SFX playback.</summary>
        public Action? CustomPlayClose { get; set; }
        /// <summary>Optional custom delegate to override line progression SFX playback.</summary>
        public Action? CustomPlayNext { get; set; }
        /// <summary>Optional custom delegate to override choice hover SFX playback.</summary>
        public Action? CustomPlayChoiceHover { get; set; }
        /// <summary>Optional custom delegate to override choice select SFX playback.</summary>
        public Action? CustomPlayChoiceSelect { get; set; }
        /// <summary>Optional custom delegate to override typewriter blip SFX playback.</summary>
        public Action? CustomPlayTypewriterBlip { get; set; }

        /// <summary>
        /// Initializes the audio configuration, ensuring an AudioSource is available on the host GameObject.
        /// </summary>
        /// <param name="host">The host GameObject.</param>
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

        /// <summary>Plays the dialogue open SFX.</summary>
        public void PlayOpen()
        {
            if (CustomPlayOpen != null) { CustomPlayOpen.Invoke(); return; }
            Play(Pick(_themeOpenClip, dialogueOpenClip), 0.75f);
        }

        /// <summary>Plays the dialogue close SFX.</summary>
        public void PlayClose()
        {
            if (CustomPlayClose != null) { CustomPlayClose.Invoke(); return; }
            Play(Pick(_themeCloseClip, dialogueCloseClip), 0.75f);
        }

        /// <summary>Plays the dialogue line progression SFX.</summary>
        public void PlayNext()
        {
            if (CustomPlayNext != null) { CustomPlayNext.Invoke(); return; }
            Play(Pick(_themeNextClip, dialogueNextClip), 0.65f);
        }

        /// <summary>Plays the choice button hover SFX.</summary>
        public void PlayChoiceHover()
        {
            if (CustomPlayChoiceHover != null) { CustomPlayChoiceHover.Invoke(); return; }
            Play(Pick(_themeChoiceHoverClip, choiceHoverClip), 0.55f);
        }

        /// <summary>Plays the choice button confirmation SFX.</summary>
        public void PlayChoiceSelect()
        {
            if (CustomPlayChoiceSelect != null) { CustomPlayChoiceSelect.Invoke(); return; }
            var clip = Pick(_themeChoiceSelectClip, choiceSelectClip) ?? Pick(_themeNextClip, dialogueNextClip);
            Play(clip, 0.75f);
        }

        /// <summary>Plays a pitch-jittered typewriter character blip SFX, optionally overriding clip and pitch.</summary>
        public void PlayTypewriterBlip(AudioClip? overrideClip = null, float basePitch = 1.0f)
        {
            if (CustomPlayTypewriterBlip != null)
            {
                CustomPlayTypewriterBlip.Invoke();
                return;
            }

            var clipToPlay = Pick(overrideClip, Pick(_themeTypewriterBlipClip, typewriterBlipClip));
            if (audioSource == null || clipToPlay == null) return;

            float originalPitch = audioSource.pitch;
            float targetPitch = basePitch > 0f ? basePitch : 1.0f;
            if (typewriterPitchJitter > 0f)
            {
                audioSource.pitch = UnityEngine.Random.Range(targetPitch - typewriterPitchJitter, targetPitch + typewriterPitchJitter);
            }
            else
            {
                audioSource.pitch = targetPitch;
            }
            audioSource.PlayOneShot(clipToPlay, masterVolume * 0.35f);
            audioSource.pitch = originalPitch;
        }

        private static AudioClip? Pick(AudioClip? preferred, AudioClip? fallback) => preferred != null ? preferred : fallback;

        private void Play(AudioClip? clip, float volume = 1f)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, masterVolume * volume);
            }
        }
    }
}
