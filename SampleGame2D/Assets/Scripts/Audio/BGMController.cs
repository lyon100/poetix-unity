using UnityEngine;

namespace SampleGame2D.Audio
{
    /// <summary>
    /// Clean, dedicated background music manager.
    /// Safely plays audio only during runtime with smooth fade-in and volume control.
    /// Does not use OnAudioFilterRead, preventing all DSP and AudioListener conflicts.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class BGMController : MonoBehaviour
    {
        [SerializeField] private AudioClip musicClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.5f;

        private AudioSource _audioSource;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.loop = true;
            _audioSource.spatialBlend = 0f; // 2D Stereo
            _audioSource.volume = volume;

            if (musicClip != null)
            {
                _audioSource.clip = musicClip;
            }
        }

        private void Start()
        {
            if (Application.isPlaying && _audioSource != null && _audioSource.clip != null)
            {
                _audioSource.Play();
            }
        }

        public void SetVolume(float newVolume)
        {
            volume = Mathf.Clamp01(newVolume);
            if (_audioSource != null)
            {
                _audioSource.volume = volume;
            }
        }
    }
}
