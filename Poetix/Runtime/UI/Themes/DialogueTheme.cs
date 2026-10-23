#nullable enable
using System;
using UnityEngine;
using TMPro;

namespace Poetix.UI.Themes
{
    /// <summary>How the dialogue box appears and disappears.</summary>
    public enum DialogueOpenAnimation
    {
        None,
        Fade,
        SlideUp,
        Pop,
    }

    /// <summary>How the "continue" prompt moves while it waits for the player.</summary>
    public enum ContinuePromptAnimation
    {
        None,
        Pulse,
        Bounce,
        Blink,
    }

    /// <summary>Font and look of one kind of text (speaker name, line, choices).</summary>
    [Serializable]
    public class ThemeTextStyle
    {
        [Tooltip("Font file (.ttf or .otf) for this text. A TextMesh Pro font asset is made from it automatically. " +
                 "Empty (with no Font Asset either) keeps the layout's font.")]
        public Font? fontFile;

        [Tooltip("Optional TextMesh Pro font asset, used instead of the font file (e.g. to use a material preset below).")]
        public TMP_FontAsset? font;

        [Tooltip("Optional material preset of the Font Asset above (outline, shadow, glow). Empty uses the font's default material.")]
        public Material? material;

        public Color color = Color.white;

        [Tooltip("Size compared with the layout's size (1 = unchanged).")]
        [Range(0.5f, 2f)]
        public float size = 1f;

        [Tooltip("Extra space between letters.")]
        public float characterSpacing;

        public FontStyles fontStyle = FontStyles.Normal;
    }

    /// <summary>Distances from each edge, in layout units (the box is laid out at 1920x1080).</summary>
    [Serializable]
    public struct ThemePadding
    {
        public int left;
        public int right;
        public int top;
        public int bottom;

        public ThemePadding(int left, int right, int top, int bottom)
        {
            this.left = left;
            this.right = right;
            this.top = top;
            this.bottom = bottom;
        }

        /// <summary>The same distances as a uGUI RectOffset (for layout groups).</summary>
        public RectOffset ToRectOffset() => new(left, right, top, bottom);
    }

    /// <summary>A sprite and color for one part of the dialogue box.</summary>
    [Serializable]
    public class ThemeImageStyle
    {
        [Tooltip("Sprite for this part. Sprites with borders (9-slice) stretch without distorting their corners. " +
                 "Empty draws a plain rectangle.")]
        public Sprite? sprite;

        [Tooltip("Tint. Set alpha to 0 to hide this part.")]
        public Color color = Color.white;

        [Tooltip("Scales a 9-slice sprite's borders. Pixel art usually needs 3 or 4 so each pixel stays crisp and visible.")]
        [Min(0.05f)]
        public float borderScale = 1f;

        /// <summary>True when this part is drawn (its color is not fully transparent).</summary>
        public bool IsVisible => color.a > 0.001f;

        public ThemeImageStyle()
        {
        }

        public ThemeImageStyle(Sprite? sprite, Color color, float borderScale = 1f)
        {
            this.sprite = sprite;
            this.color = color;
            this.borderScale = borderScale;
        }
    }

    /// <summary>
    /// The complete look and feel of a dialogue box: fonts, panel, name plate, portrait frame, choices, continue prompt,
    /// background dimmer, motion and sounds. The layout (where things are) comes from the dialogue box prefab; a theme
    /// only styles its parts, so every theme works with every layout.
    /// </summary>
    [CreateAssetMenu(fileName = "NewDialogueTheme", menuName = "Poetix/Dialogue Theme", order = 10)]
    public class DialogueTheme : ScriptableObject
    {
        // Field groups are drawn as sections by DialogueThemeEditor; keep its lists in sync when adding fields.
        public string themeName = "Custom Theme";

        [TextArea(2, 4)]
        public string description = string.Empty;

        // ---------------------------------------------------------------- Text
        public ThemeTextStyle speakerName = new() { color = new Color(1f, 0.88f, 0.45f), fontStyle = FontStyles.Bold };
        public ThemeTextStyle body = new() { color = new Color(0.92f, 0.94f, 0.96f) };
        public ThemeTextStyle choiceText = new() { color = new Color(0.92f, 0.94f, 0.96f) };

        // ---------------------------------------------------------------- Panel
        [Tooltip("The dialogue box's background.")]
        public ThemeImageStyle panel = new(null, new Color(0.08f, 0.10f, 0.15f, 0.94f));

        [Tooltip("A second layer drawn on the panel: a parchment inside a wooden frame, or a border.")]
        public ThemeImageStyle panelInner = new(null, Color.clear);

        [Tooltip("How far the second layer sits inside the panel's edges.")]
        public ThemePadding panelInnerInset;

        [Tooltip("Space between the panel's edges and its contents (portrait, name, text), e.g. to clear a thick frame.")]
        public ThemePadding contentPadding = new(20, 20, 15, 15);

        // ---------------------------------------------------------------- Name plate
        [Tooltip("Background behind the speaker's name. Alpha 0 shows the name without one.")]
        public ThemeImageStyle namePlate = new(null, Color.clear);

        [Tooltip("Space between the name plate's edges and the name.")]
        public ThemePadding namePlatePadding;

        [Tooltip("Moves the name plate, e.g. up so it sits on the panel's top edge.")]
        public Vector2 namePlateOffset;

        // ---------------------------------------------------------------- Portrait
        [Tooltip("Frame behind the character's portrait.")]
        public ThemeImageStyle portraitFrame = new(null, new Color(0.15f, 0.18f, 0.25f, 0.8f));

        [Tooltip("Shape the portrait is cut to (e.g. a circle). Empty keeps it rectangular.")]
        public Sprite? portraitMask;

        [Tooltip("Space between the frame's edges and the portrait.")]
        [Min(0f)]
        public float portraitPadding = 8f;

        // ---------------------------------------------------------------- Choices
        [Tooltip("Choice button background in its normal state.")]
        public ThemeImageStyle choiceBackground = new(null, new Color(0.12f, 0.16f, 0.24f, 0.95f));

        [Tooltip("Sprite for the highlighted choice. Empty keeps the normal sprite.")]
        public Sprite? choiceHighlightedSprite;

        public Color choiceHighlightedColor = new(0.22f, 0.32f, 0.48f, 1f);

        [Tooltip("Sprite while a choice is pressed. Empty keeps the highlighted (or normal) sprite.")]
        public Sprite? choicePressedSprite;

        public Color choicePressedColor = new(0.10f, 0.20f, 0.35f, 1f);

        [Tooltip("Background tint of a locked choice (shown when Locked Choices is not Hidden).")]
        public Color choiceLockedColor = new(0.15f, 0.15f, 0.18f, 0.6f);

        public Color choiceHighlightedTextColor = Color.white;

        public Color choiceLockedTextColor = new(0.6f, 0.6f, 0.62f, 1f);

        [Min(20f)]
        public float choiceHeight = 44f;

        [Min(0f)]
        public float choiceSpacing = 8f;

        [Tooltip("Space before the choice text, which also holds the highlight marker.")]
        [Min(0f)]
        public float choiceTextInset = 15f;

        [Tooltip("Size of the highlighted choice (1 = no change).")]
        [Range(1f, 1.15f)]
        public float choiceHighlightScale = 1f;

        [Tooltip("Marker shown before the highlighted choice, e.g. ▶. A sprite is used instead when one is set.")]
        public string choiceMarkerText = string.Empty;

        public Sprite? choiceMarkerSprite;

        [Tooltip("Icon on locked choices when Locked Choices is set to show a lock.")]
        public Sprite? lockIcon;

        // ---------------------------------------------------------------- Continue prompt
        [Tooltip("Symbol shown when the player can continue. A sprite is used instead when one is set.")]
        public string continueText = "▼";

        public Sprite? continueSprite;

        public Color continueColor = new(1f, 0.88f, 0.45f, 0.8f);

        public ContinuePromptAnimation continueAnimation = ContinuePromptAnimation.Pulse;

        // ---------------------------------------------------------------- Background dimmer
        [Tooltip("Full-screen layer behind the dialogue box while it is open, e.g. a dark gradient. Alpha 0 turns it off.")]
        public ThemeImageStyle dimmer = new(null, Color.clear);

        // ---------------------------------------------------------------- Motion
        public DialogueOpenAnimation openAnimation = DialogueOpenAnimation.Fade;

        [Range(0f, 1f)]
        public float openDuration = 0.2f;

        [Range(0f, 1f)]
        public float closeDuration = 0.15f;

        [Tooltip("Delay between choices appearing one after another (0 shows them together).")]
        [Range(0f, 0.3f)]
        public float choiceStagger = 0.04f;

        // ---------------------------------------------------------------- Sounds
        public AudioClip? openSound;
        public AudioClip? closeSound;
        public AudioClip? nextLineSound;
        public AudioClip? choiceHoverSound;
        public AudioClip? choiceSelectSound;
        public AudioClip? typingSound;

        [Tooltip("Random pitch change of the typing sound, so it does not sound mechanical.")]
        [Range(0f, 0.3f)]
        public float typingPitchVariation = 0.08f;

#if UNITY_EDITOR
        /// <summary>Raised in the editor when a theme asset is edited, so dialogue boxes using it can update.</summary>
        public static event Action<DialogueTheme>? Changed;

        private void OnValidate()
        {
            Changed?.Invoke(this);
        }
#endif
    }
}
