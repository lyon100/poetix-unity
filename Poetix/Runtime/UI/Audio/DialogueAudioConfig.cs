#nullable enable
using System;

using UnityEngine;

namespace PoetixSDK.UI.Audio
{
    /// <summary>
    /// Plays the dialogue box's sounds. The clips come from the active theme (<see cref="Themes.DialogueTheme"/>);
    /// this holds the audio source and volume, and lets code replace any sound through the <c>CustomPlay*</c> hooks.
    /// </summary>
    [Serializable]
    public class DialogueAudioConfig
    {
        [Tooltip("Audio source used for playback. If unassigned, one is added to the dialogue box.")]
        [SerializeField] private AudioSource? audioSource;

        [Tooltip("Volume of all dialogue sounds.")]
        [Range(0f, 1f)][SerializeField] private float masterVolume = 1f;

        /// <summary>Gets or sets the AudioSource component used for audio playback.</summary>
        public AudioSource? AudioSource
        {
            get => audioSource;
            set => audioSource = value;
        }

        /// <summary>Gets or sets the volume of all dialogue sounds (0 to 1).</summary>
        public float MasterVolume
        {
            get => masterVolume;
            set => masterVolume = Mathf.Clamp01(value);
        }

        // Theme clips; not serialized because they belong to the theme.
        [NonSerialized] private AudioClip? _openClip;
        [NonSerialized] private AudioClip? _closeClip;
        [NonSerialized] private AudioClip? _nextClip;
        [NonSerialized] private AudioClip? _choiceHoverClip;
        [NonSerialized] private AudioClip? _choiceSelectClip;
        [NonSerialized] private AudioClip? _typingClip;
        [NonSerialized] private float _typingPitchVariation = 0.08f;

        /// <summary>Sets the clips to play (from the theme). Pass null for any clip to play nothing for it.</summary>
        public void SetThemeClips(AudioClip? open, AudioClip? close, AudioClip? next, AudioClip? choiceHover, AudioClip? choiceSelect,
            AudioClip? typing, float typingPitchVariation = 0.08f)
        {
            _openClip = open;
            _closeClip = close;
            _nextClip = next;
            _choiceHoverClip = choiceHover;
            _choiceSelectClip = choiceSelect;
            _typingClip = typing;
            _typingPitchVariation = typingPitchVariation;
        }

        /// <summary>Removes all clips (no theme).</summary>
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
            Play(_openClip, 0.75f);
        }

        /// <summary>Plays the dialogue close SFX.</summary>
        public void PlayClose()
        {
            if (CustomPlayClose != null) { CustomPlayClose.Invoke(); return; }
            Play(_closeClip, 0.75f);
        }

        /// <summary>Plays the dialogue line progression SFX.</summary>
        public void PlayNext()
        {
            if (CustomPlayNext != null) { CustomPlayNext.Invoke(); return; }
            Play(_nextClip, 0.65f);
        }

        /// <summary>Plays the choice button hover SFX.</summary>
        public void PlayChoiceHover()
        {
            if (CustomPlayChoiceHover != null) { CustomPlayChoiceHover.Invoke(); return; }
            Play(_choiceHoverClip, 0.55f);
        }

        /// <summary>Plays the choice button confirmation SFX.</summary>
        public void PlayChoiceSelect()
        {
            if (CustomPlayChoiceSelect != null) { CustomPlayChoiceSelect.Invoke(); return; }
            Play(_choiceSelectClip != null ? _choiceSelectClip : _nextClip, 0.75f);
        }

        /// <summary>Plays a pitch-varied typewriter blip, optionally overriding the clip and base pitch.</summary>
        public void PlayTypewriterBlip(AudioClip? overrideClip = null, float basePitch = 1.0f)
        {
            if (CustomPlayTypewriterBlip != null)
            {
                CustomPlayTypewriterBlip.Invoke();
                return;
            }

            var clipToPlay = overrideClip != null ? overrideClip : _typingClip;
            if (audioSource == null || clipToPlay == null) return;

            float originalPitch = audioSource.pitch;
            float targetPitch = basePitch > 0f ? basePitch : 1.0f;
            audioSource.pitch = _typingPitchVariation > 0f
                ? UnityEngine.Random.Range(targetPitch - _typingPitchVariation, targetPitch + _typingPitchVariation)
                : targetPitch;
            audioSource.PlayOneShot(clipToPlay, masterVolume * 0.35f);
            audioSource.pitch = originalPitch;
        }

        private void Play(AudioClip? clip, float volume = 1f)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, masterVolume * volume);
            }
        }
    }
}
