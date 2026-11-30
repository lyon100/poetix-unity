using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using TMPro;
using PoetixSDK.UI;
using PoetixSDK.UI.Themes;

namespace PoetixDemo.UI
{
    /// <summary>
    /// Extras for the web demo: <c>T</c> switches the dialogue box to the next theme, and a corner hint names the keys.
    /// Theme switching is one line of SDK code: <see cref="DialogueBox.ActiveTheme"/>.
    /// </summary>
    public class DemoShowcase : MonoBehaviour
    {
        [Tooltip("The themes T cycles through, in order.")]
        [SerializeField] private List<DialogueTheme> themes = new();

        [SerializeField] private string hint = "Made with Poetix · F2 story debug · T theme";
        [SerializeField] private float hintFontSize = 22f;
        [SerializeField] private Color hintColor = new(1f, 1f, 1f, 0.6f);
        [Tooltip("Distance from the top of the screen.")]
        [SerializeField] private float hintTopMargin = 25f;

        // Kept through Play Again, which reloads the scene.
        private static int s_themeIndex = -1;

        private DialogueBox _box;

        private void Start()
        {
            _box = FindFirstObjectByType<DialogueBox>();
            if (_box != null && s_themeIndex >= 0 && s_themeIndex < themes.Count && themes[s_themeIndex] != null)
            {
                _box.ActiveTheme = themes[s_themeIndex];
            }
            CreateHint();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            bool pressed = kb != null && kb.tKey.wasPressedThisFrame;
#else
            bool pressed = Input.GetKeyDown(KeyCode.T);
#endif
            if (pressed) NextTheme();
        }

        private void NextTheme()
        {
            if (_box == null || themes.Count == 0) return;
            // The first press starts from whatever theme the scene set up.
            if (s_themeIndex < 0) s_themeIndex = Mathf.Max(0, themes.IndexOf(_box.ActiveTheme));

            for (int i = 0; i < themes.Count; i++)
            {
                s_themeIndex = (s_themeIndex + 1) % themes.Count;
                if (themes[s_themeIndex] != null) break;
            }
            if (themes[s_themeIndex] != null) _box.ActiveTheme = themes[s_themeIndex];
        }

        // Top center: the Gold panel is top left, and the Debug Menu button's place in the top right depends on the screen.
        private void CreateHint()
        {
            if (string.IsNullOrEmpty(hint)) return;

            var go = new GameObject("ShowcaseHint", typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -hintTopMargin);
            rect.sizeDelta = new Vector2(900f, 40f);

            var text = go.AddComponent<TextMeshProUGUI>();
            text.text = hint;
            text.fontSize = hintFontSize;
            text.color = hintColor;
            text.alignment = TextAlignmentOptions.Top;
            text.raycastTarget = false;
        }
    }
}
