using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using TMPro;
using PoetixSDK;
using PoetixSDK.Generated;
using PoetixDemo.Gameplay;

namespace PoetixDemo.UI
{
    /// <summary>
    /// The "Complete" screen. The Dialogue Area inside the open gate plays the epilogue, and its On Dialogue Ended event
    /// (set in the Inspector) calls <see cref="Show"/>. Play Again resets the story's variables and reloads the scene.
    /// </summary>
    public class EndScreenUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text endingText;
        [SerializeField] private Button playAgainButton;

        // Keys are ignored for a moment after the screen appears: the press that ends the last line must not also restart.
        private const float KeyDelay = 0.5f;

        private bool _shown;
        private float _shownAt;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (playAgainButton != null) playAgainButton.onClick.AddListener(PlayAgain);
        }

        /// <summary>Shows the screen, with a line for the way the player got through the gate.</summary>
        public void Show()
        {
            if (_shown) return;
            _shown = true;

            if (endingText != null)
            {
                endingText.text = Poetix.GetVar<bool>(TheTowerVariables.SwordUpgraded)
                    ? "Varek's silvered blade broke the lock."
                    : "Kael's amulet opened the gate.";
            }
            if (panel != null)
            {
                EnsureClickable();
                panel.SetActive(true);
            }
            _shownAt = Time.unscaledTime;

            // Nothing else should react to keys now: no dialogue, no walking.
            Poetix.BlockInput(this);
            var player = FindFirstObjectByType<PlayerController2D>();
            if (player != null) player.enabled = false;
        }

        private void Update()
        {
            if (!_shown || Time.unscaledTime - _shownAt < KeyDelay) return;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                               kb.numpadEnterKey.wasPressedThisFrame)) PlayAgain();
#else
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
                Input.GetKeyDown(KeyCode.KeypadEnter)) PlayAgain();
#endif
        }

        // A Canvas only receives clicks with a Graphic Raycaster, and the HUD canvas had none, so Play Again ignored clicks.
        private void EnsureClickable()
        {
            var canvas = panel.GetComponentInParent<Canvas>(true);
            if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        /// <summary>New game: every story variable back to its starting value, and the scene from the start.</summary>
        public void PlayAgain()
        {
            Poetix.UnblockInput(this);
            Poetix.ResetState();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
