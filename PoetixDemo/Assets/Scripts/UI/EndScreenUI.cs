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

        private bool _shown;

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
                endingText.text = Poetix.GetVar<bool>(ForsakenOutpostVariables.SwordUpgraded)
                    ? "You cut through the wards with Varek's tempered blade."
                    : "Kael's amulet dissolved the seal.";
            }
            if (panel != null) panel.SetActive(true);

            // Nothing else should react to keys now: no dialogue, no walking.
            Poetix.BlockInput(this);
            var player = FindFirstObjectByType<PlayerController2D>();
            if (player != null) player.enabled = false;
        }

        private void Update()
        {
            if (!_shown) return;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) PlayAgain();
#else
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return)) PlayAgain();
#endif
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
