using UnityEngine;

namespace PoetixDemo.Audio
{
    /// <summary>
    /// The game's own sound effects (coins, items). Dialogue sounds (open, close, next line, choices, typing)
    /// are not here: they belong to the Dialogue Box's theme and the SDK plays them.
    /// </summary>
    public class AudioSFXManager : MonoBehaviour
    {
        public static AudioSFXManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
        }

        [SerializeField] private AudioClip goldChangeClip;
        [SerializeField] private AudioClip itemReceivedClip;

        private AudioSource _audioSource;

        private void Awake()
        {
            if (Instance == null) Instance = this;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.spatialBlend = 0f;
            _audioSource.playOnAwake = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void PlayGoldChange() => Play(Instance != null ? Instance.goldChangeClip : null, 0.85f);
        public static void PlayItemReceived() => Play(Instance != null ? Instance.itemReceivedClip : null, 0.85f);

        private static void Play(AudioClip clip, float volume)
        {
            if (Instance != null && Instance._audioSource != null && clip != null)
            {
                Instance._audioSource.PlayOneShot(clip, volume);
            }
        }
    }
}
