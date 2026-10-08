using UnityEngine;

namespace SampleGame2D.Audio
{
    /// <summary>
    /// Global sound effects manager for dialogue, UI choices, coins, and item events.
    /// </summary>
    public class AudioSFXManager : MonoBehaviour
    {
        public static AudioSFXManager Instance { get; private set; }
 
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDomainReload()
        {
            Instance = null;
        }

        [Header("Dialogue SFX")]
        [SerializeField] private AudioClip dialogueOpenClip;
        [SerializeField] private AudioClip dialogueCloseClip;
        [SerializeField] private AudioClip dialogueNextClip;
        [SerializeField] private AudioClip choiceHoverClip;
        [SerializeField] private AudioClip typewriterBlipClip;

        [Header("RPG SFX")]
        [SerializeField] private AudioClip goldChangeClip;
        [SerializeField] private AudioClip itemReceivedClip;

        public AudioClip DialogueOpenClip => dialogueOpenClip;
        public AudioClip DialogueCloseClip => dialogueCloseClip;
        public AudioClip DialogueNextClip => dialogueNextClip;
        public AudioClip ChoiceHoverClip => choiceHoverClip;
        public AudioClip TypewriterBlipClip => typewriterBlipClip;
        public AudioClip GoldChangeClip => goldChangeClip;
        public AudioClip ItemReceivedClip => itemReceivedClip;

        private AudioSource _audioSource;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
            }
            _audioSource.spatialBlend = 0f; // 2D Sound
            _audioSource.playOnAwake = false;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public static void PlayDialogueOpen() => Play(Instance?.dialogueOpenClip, 0.75f);
        public static void PlayDialogueClose() => Play(Instance?.dialogueCloseClip, 0.75f);
        public static void PlayDialogueNext() => Play(Instance?.dialogueNextClip, 0.65f);
        public static void PlayChoiceHover() => Play(Instance?.choiceHoverClip, 0.55f);
        public static void PlayTypewriterBlip(float pitchJitter = 0.08f)
        {
            if (Instance != null && Instance._audioSource != null && Instance.typewriterBlipClip != null)
            {
                float prevPitch = Instance._audioSource.pitch;
                Instance._audioSource.pitch = UnityEngine.Random.Range(1f - pitchJitter, 1f + pitchJitter);
                Instance._audioSource.PlayOneShot(Instance.typewriterBlipClip, 0.35f);
                Instance._audioSource.pitch = prevPitch;
            }
        }
        public static void PlayGoldChange() => Play(Instance?.goldChangeClip, 0.85f);
        public static void PlayItemReceived() => Play(Instance?.itemReceivedClip, 0.85f);

        private static void Play(AudioClip clip, float volume = 1f)
        {
            if (Instance != null && Instance._audioSource != null && clip != null)
            {
                Instance._audioSource.PlayOneShot(clip, volume);
            }
        }
    }
}
