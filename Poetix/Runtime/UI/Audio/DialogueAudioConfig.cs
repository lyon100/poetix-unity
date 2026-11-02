#nullable enable
using System;

using UnityEngine;
using UnityEngine.Audio;

using PoetixSDK.UI.Themes;

namespace PoetixSDK.UI.Audio
{
    /// <summary>
    /// Plays the dialogue box's sounds. The clips and their volumes come from the active theme
    /// (<see cref="DialogueTheme"/>); this holds the overall volume and output, and lets code replace any sound through
    /// the <c>CustomPlay*</c> hooks (e.g. to play it through FMOD or Wwise).
    /// </summary>
    [Serializable]
    public class DialogueAudioConfig
    {
        [Tooltip("Audio source used for playback. If unassigned, one is added to the dialogue box.")]
        [SerializeField] private AudioSource? audioSource;

        [Tooltip("Volume of all dialogue sounds. Each sound's own volume is set in the theme.")]
        [Range(0f, 1f)][SerializeField] private float volume = 1f;

        [Tooltip("The Audio Mixer group dialogue sounds play through, e.g. your sound effects group, so your game's volume " +
                 "settings apply to them. Leave empty if your game has no Audio Mixer.")]
        [SerializeField] private AudioMixerGroup? output;

        /// <summary>
        /// The Audio Source the sounds play from. When none is set, the dialogue box uses an Audio Source on its object as it
        /// is set up, or adds a hidden 2D one. Set your own for 3D sound or effects.
        /// </summary>
        public AudioSource? AudioSource
        {
            get => audioSource;
            set
            {
                audioSource = value;
                ApplyOutput();
            }
        }

        /// <summary>Volume of all dialogue sounds (0 to 1). Each sound's own volume is set in the theme.</summary>
        public float Volume
        {
            get => volume;
            set => volume = Mathf.Clamp01(value);
        }

        /// <summary>The Audio Mixer group dialogue sounds play through, or null to play straight to the output.</summary>
        public AudioMixerGroup? Output
        {
            get => output;
            set
            {
                output = value;
                ApplyOutput();
            }
        }

        // The theme's sounds; not serialized because they belong to the theme.
        [NonSerialized] private DialogueTheme? _theme;

        /// <summary>Plays the sounds of this theme, or none when null.</summary>
        public void UseTheme(DialogueTheme? theme) => _theme = theme;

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
                // An Audio Source already on the object is the game's own: it is used as it is set up.
                audioSource = host.GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    audioSource = host.AddComponent<AudioSource>();
                    audioSource.spatialBlend = 0f; // 2D UI sound
                    audioSource.playOnAwake = false;
                    // The box's Audio section has the settings that matter (Volume, Output), so the added source stays out of the Inspector.
                    audioSource.hideFlags |= HideFlags.HideInInspector;
                }
            }
            ApplyOutput();
        }

        // An empty Output leaves the source's own group alone, so a source set up by hand keeps its routing.
        private void ApplyOutput()
        {
            if (audioSource != null && output != null) audioSource.outputAudioMixerGroup = output;
        }

        /// <summary>Plays the dialogue open SFX.</summary>
        public void PlayOpen()
        {
            if (CustomPlayOpen != null) { CustomPlayOpen.Invoke(); return; }
            if (_theme != null) Play(_theme.openSound, _theme.openVolume);
        }

        /// <summary>Plays the dialogue close SFX.</summary>
        public void PlayClose()
        {
            if (CustomPlayClose != null) { CustomPlayClose.Invoke(); return; }
            if (_theme != null) Play(_theme.closeSound, _theme.closeVolume);
        }

        /// <summary>Plays the dialogue line progression SFX.</summary>
        public void PlayNext()
        {
            if (CustomPlayNext != null) { CustomPlayNext.Invoke(); return; }
            if (_theme != null) Play(_theme.nextLineSound, _theme.nextLineVolume);
        }

        /// <summary>Plays the choice button hover SFX.</summary>
        public void PlayChoiceHover()
        {
            if (CustomPlayChoiceHover != null) { CustomPlayChoiceHover.Invoke(); return; }
            if (_theme != null) Play(_theme.choiceHoverSound, _theme.choiceHoverVolume);
        }

        /// <summary>Plays the choice button confirmation SFX (the next-line sound when the theme has none).</summary>
        public void PlayChoiceSelect()
        {
            if (CustomPlayChoiceSelect != null) { CustomPlayChoiceSelect.Invoke(); return; }
            if (_theme == null) return;
            if (_theme.choiceSelectSound != null) Play(_theme.choiceSelectSound, _theme.choiceSelectVolume);
            else Play(_theme.nextLineSound, _theme.nextLineVolume);
        }

        /// <summary>Plays a pitch-varied typewriter blip, optionally overriding the clip and base pitch.</summary>
        public void PlayTypewriterBlip(AudioClip? overrideClip = null, float basePitch = 1.0f)
        {
            if (CustomPlayTypewriterBlip != null)
            {
                CustomPlayTypewriterBlip.Invoke();
                return;
            }

            var clipToPlay = overrideClip != null ? overrideClip : _theme != null ? _theme.typingSound : null;
            if (audioSource == null || clipToPlay == null) return;

            float pitchVariation = _theme != null ? _theme.typingPitchVariation : 0f;
            float originalPitch = audioSource.pitch;
            float targetPitch = basePitch > 0f ? basePitch : 1.0f;
            audioSource.pitch = pitchVariation > 0f
                ? UnityEngine.Random.Range(targetPitch - pitchVariation, targetPitch + pitchVariation)
                : targetPitch;
            audioSource.PlayOneShot(clipToPlay, volume * (_theme != null ? _theme.typingVolume : 1f));
            audioSource.pitch = originalPitch;
        }

        private void Play(AudioClip? clip, float clipVolume)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, volume * clipVolume);
            }
        }
    }
}
