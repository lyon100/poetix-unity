#nullable enable
using System;
using UnityEngine;
using TMPro;
using PoetixSDK.Core;

namespace PoetixSDK.UI.Themes
{
    /// <summary>How the dialogue box appears and disappears.</summary>
    public enum DialogueOpenAnimation
    {
        None,
        Fade,
        SlideUp,
        Pop,
    }

    /// <summary>How a choice's number is shown.</summary>
    public enum ChoiceNumberStyle
    {
        /// <summary>Text before the choice (the Dialogue Box's Number Hint Format).</summary>
        Prefix,

        /// <summary>In a badge before the choice text.</summary>
        Badge,

        /// <summary>Not shown (number keys still pick choices).</summary>
        None,
    }

    /// <summary>Where the highlight marker is drawn on the highlighted choice.</summary>
    public enum ChoiceMarkerPosition
    {
        /// <summary>Before the text (a cursor).</summary>
        Before,

        /// <summary>At the end of the choice (a chevron or arrow).</summary>
        After,

        /// <summary>On both ends of the choice (ornaments).</summary>
        BothEnds,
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

        [Tooltip("Repeat the sprite instead of stretching it (patterns: halftone, stripes, scanlines).")]
        public bool tiled;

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

        [Tooltip("The layout this theme is designed for. The Dialogue Box offers to switch to it, and previews use it.")]
        public PoetixSDK.Core.Layout.LayoutPreset suggestedLayout = PoetixSDK.Core.Layout.LayoutPreset.Classic;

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

        [Tooltip("Fine-tunes the name plate's position. Where the name goes (inside, or on the box's edge) is set by the layout.")]
        public Vector2 namePlateOffset;

        [Tooltip("Extra piece next to the name plate (e.g. \"///\" stripes). Alpha 0 turns it off.")]
        public ThemeImageStyle namePlateDecoration = new(null, Color.clear);

        public Vector2 namePlateDecorationSize = new(48f, 20f);

        [Tooltip("Position of the decoration from the name plate's right edge.")]
        public Vector2 namePlateDecorationOffset = new(8f, 0f);

        [Tooltip("Tilts the name plate (degrees).")]
        [Range(-15f, 15f)]
        public float namePlateRotation;

        // ---------------------------------------------------------------- Portrait
        [Tooltip("Frame behind the character's portrait.")]
        public ThemeImageStyle portraitFrame = new(null, new Color(0.15f, 0.18f, 0.25f, 0.8f));

        [Tooltip("Shape the portrait is cut to (e.g. a circle). Empty keeps it rectangular.")]
        public Sprite? portraitMask;

        [Tooltip("Space between the frame's edges and the portrait.")]
        [Min(0f)]
        public float portraitPadding = 8f;

        [Tooltip("Drawn over the portrait (corner brackets, an arch border). Alpha 0 turns it off.")]
        public ThemeImageStyle portraitOverlay = new(null, Color.clear);

        [Tooltip("How far the overlay sits inside the frame's edges (negative: outside).")]
        public float portraitOverlayInset;

        [Tooltip("Behind the portrait, inside its shape (a color or a tiled pattern). Alpha 0 turns it off.")]
        public ThemeImageStyle portraitBackdrop = new(null, Color.clear);

        [Tooltip("Tilts the portrait (degrees).")]
        [Range(-15f, 15f)]
        public float portraitRotation;

        // ---------------------------------------------------------------- Panel extras
        [Tooltip("Ornament in each corner of the panel (rivets, ticks), mirrored for each corner. Alpha 0 turns it off.")]
        public ThemeImageStyle panelCornerOrnament = new(null, Color.clear);

        [Min(4f)]
        public float panelCornerSize = 24f;

        [Tooltip("Distance of the corner ornaments from the panel's corners.")]
        public float panelCornerInset = 6f;

        // ---------------------------------------------------------------- Shadows
        [Tooltip("Hard drop shadow color. Alpha 0 turns shadows off.")]
        public Color shadowColor = Color.clear;

        public Vector2 shadowOffset = new(6f, -6f);
        public bool shadowOnPanel = true;
        public bool shadowOnNamePlate = true;
        public bool shadowOnChoices = true;
        public bool shadowOnPortrait = true;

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

        [Tooltip("Tilts the highlighted choice (degrees).")]
        [Range(-10f, 10f)]
        public float choiceHighlightRotation;

        [Tooltip("Font style of the highlighted choice (e.g. Bold). Normal keeps the choice text's style.")]
        public FontStyles choiceHighlightedFontStyle = FontStyles.Normal;

        [Tooltip("Background sprite of a locked choice (e.g. stripes). Empty keeps the normal sprite.")]
        public Sprite? choiceLockedSprite;

        [Tooltip("Prefix: text before the choice (the Dialogue Box's Number Hint Format). Badge: the number in a badge. None: no number (number keys still work).")]
        public ChoiceNumberStyle choiceNumberStyle = ChoiceNumberStyle.Prefix;

        public ChoiceNumerals choiceNumerals = ChoiceNumerals.Arabic;

        [Tooltip("How the number is written, {0} is the number (e.g. \"{0}.\"). Empty: the Dialogue Box's Number Hint Format " +
                 "for Prefix, the plain number for Badge.")]
        public string choiceNumberFormat = string.Empty;

        [Tooltip("Color of the number. Alpha 0 uses the choice text color.")]
        public Color choiceNumberColor = Color.clear;

        [Tooltip("Color of the number on the highlighted choice (badge). Alpha 0 uses the highlighted text color.")]
        public Color choiceNumberHighlightedColor = Color.clear;

        [Tooltip("The badge behind the number (Badge style).")]
        public ThemeImageStyle choiceNumberBadge = new(null, Color.clear);

        [Tooltip("Badge tint on the highlighted choice. Alpha 0 keeps the badge's color.")]
        public Color choiceNumberBadgeHighlightedColor = Color.clear;

        public Vector2 choiceNumberBadgeSize = new(28f, 28f);

        [Tooltip("Where the highlight marker is drawn: before the text, at the end, or on both ends.")]
        public ChoiceMarkerPosition choiceMarkerPosition = ChoiceMarkerPosition.Before;

        [Tooltip("Color of the highlight marker. Alpha 0 uses the highlighted choice's text color.")]
        public Color choiceMarkerColor = Color.clear;

        [Tooltip("One shared background behind the whole choice list (e.g. a single pixel box). Alpha 0 turns it off.")]
        public ThemeImageStyle choiceListPanel = new(null, Color.clear);

        [Tooltip("Space between the choice list's background and the choices.")]
        public ThemePadding choiceListPadding;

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

        [Tooltip("Word before the prompt, e.g. CONTINUE or NEXT. Empty shows none.")]
        public string continueLabel = string.Empty;

        [Tooltip("Color of the label. Alpha 0 uses the prompt's color.")]
        public Color continueLabelColor = Color.clear;

        [Tooltip("Show the key that continues (e.g. SPACE), from the Dialogue Box's Advance keys.")]
        public bool continueShowKey;

        [Tooltip("Box behind the key name.")]
        public ThemeImageStyle continueKeyStyle = new(null, Color.clear);

        [Tooltip("Round button behind the prompt symbol (a wax seal, a circle). Alpha 0 turns it off.")]
        public ThemeImageStyle continueButton = new(null, Color.clear);

        [Tooltip("Size of the prompt's symbol and its button.")]
        [Min(12f)]
        public float continueSize = 36f;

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
        // Each sound's volume (0 to 1) is multiplied by the Dialogue Box's Volume.
        [Tooltip("Played when a conversation opens.")]
        public AudioClip? openSound;
        [Range(0f, 1f)] public float openVolume = 0.75f;
        [Tooltip("Played when a conversation closes.")]
        public AudioClip? closeSound;
        [Range(0f, 1f)] public float closeVolume = 0.75f;
        [Tooltip("Played when the player moves to the next line.")]
        public AudioClip? nextLineSound;
        [Range(0f, 1f)] public float nextLineVolume = 0.65f;
        [Tooltip("Played when a choice is highlighted.")]
        public AudioClip? choiceHoverSound;
        [Range(0f, 1f)] public float choiceHoverVolume = 0.55f;
        [Tooltip("Played when a choice is picked. Empty: the next-line sound plays.")]
        public AudioClip? choiceSelectSound;
        [Range(0f, 1f)] public float choiceSelectVolume = 0.75f;
        [Tooltip("Played while letters appear (the Dialogue Box sets how often).")]
        public AudioClip? typingSound;
        [Range(0f, 1f)] public float typingVolume = 0.35f;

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
