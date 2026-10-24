#nullable enable
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PoetixSDK.UI.Themes
{
    /// <summary>
    /// The parts of a dialogue box layout that a theme styles. The required parts come from the Dialogue Box's UI
    /// References; the optional ones are found by name, so any layout that uses these names works with every theme:
    /// <list type="bullet">
    /// <item><c>Dimmer</c>: a full-screen Image next to the panel.</item>
    /// <item><c>PanelInner</c>: an Image inside the panel (second layer).</item>
    /// <item><c>Content</c>: the panel's contents, moved by the theme's content padding.</item>
    /// <item><c>TextArea</c>: holds the name and the line; moves left into the portrait's space when there is no portrait.</item>
    /// <item><c>NamePlate</c>: an Image with a layout group, parent of the speaker name.</item>
    /// <item><c>PortraitMask</c>: an Image with a Mask, parent of the portrait; its parent Image is the portrait frame.</item>
    /// <item>Continue prompt children <c>Glyph</c> (text) and <c>Icon</c> (Image).</item>
    /// <item><c>LargePortrait</c>: an Image next to the panel, for layouts with a large standing portrait.</item>
    /// <item><c>InlineChoices</c>: a layout group in the text area, for layouts with choices inside the box.</item>
    /// <item><c>CornerTL</c>, <c>CornerTR</c>, <c>CornerBL</c>, <c>CornerBR</c>: corner ornament Images in the panel.</item>
    /// <item><c>Decoration</c> (in the name plate), <c>PortraitOverlay</c> (in the portrait frame) and <c>PortraitBackdrop</c>
    /// (in the portrait mask): Images for the theme's extras.</item>
    /// <item>Continue prompt children <c>Label</c> (text), <c>KeyHint</c> (Image) with <c>KeyText</c>, and <c>Marker</c>
    /// holding <c>ButtonBg</c> (Image), <c>Glyph</c> and <c>Icon</c>.</item>
    /// <item>Disabled <c>Shadow</c> components on the panel, the name plate and the portrait frame (the theme's drop shadow).</item>
    /// </list>
    /// </summary>
    public sealed class DialogueBoxParts
    {
        public Image? Panel;
        public Image? PanelInner;
        public RectTransform? Content;
        public RectTransform? TextArea;
        public Image? NamePlate;
        public HorizontalOrVerticalLayoutGroup? NamePlateLayout;
        public TMP_Text? SpeakerName;
        public TMP_Text? Body;
        public Image? PortraitFrame;
        public Image? PortraitMask;
        public GameObject? ContinuePrompt;
        public TMP_Text? ContinueGlyph;
        public Image? ContinueIcon;
        public Image? Dimmer;
        public VerticalLayoutGroup? ChoiceLayout;
        public RectTransform? ChoicesRect;
        public Transform? InlineChoices;
        public VerticalLayoutGroup? InlineChoiceLayout;
        public Image? LargePortrait;
        public Image[] Corners = new Image[0];
        public Shadow? PanelShadow;
        public Shadow? NamePlateShadow;
        public Shadow? PortraitShadow;
        public Image? NamePlateDecoration;
        public Image? PortraitOverlay;
        public Image? PortraitBackdrop;
        public Image? ChoiceListPanel;
        public TMP_Text? ContinueLabel;
        public Image? ContinueKey;
        public TMP_Text? ContinueKeyText;
        public RectTransform? ContinueMarker;
        public Image? ContinueButton;

        /// <summary>Finds the parts of a layout from the Dialogue Box's references.</summary>
        public static DialogueBoxParts Find(GameObject? panel, TMP_Text? speakerName, TMP_Text? body, Image? portrait,
            GameObject? continuePrompt, Transform? choicesContainer)
        {
            var parts = new DialogueBoxParts { SpeakerName = speakerName, Body = body, ContinuePrompt = continuePrompt };
            if (panel != null)
            {
                parts.Panel = panel.GetComponent<Image>();
                parts.PanelShadow = panel.GetComponent<Shadow>();
                var corners = new System.Collections.Generic.List<Image>();
                foreach (string name in new[] { "CornerTL", "CornerTR", "CornerBL", "CornerBR" })
                {
                    var corner = FindChild<Image>(panel.transform, name, recursive: false);
                    if (corner != null) corners.Add(corner);
                }
                parts.Corners = corners.ToArray();
                parts.PanelInner = FindChild<Image>(panel.transform, "PanelInner");
                parts.Content = FindChild<RectTransform>(panel.transform, "Content");
                parts.TextArea = FindChild<RectTransform>(panel.transform, "TextArea");
                parts.InlineChoices = FindChild<RectTransform>(panel.transform, "InlineChoices");
                if (parts.InlineChoices != null) parts.InlineChoiceLayout = parts.InlineChoices.GetComponent<VerticalLayoutGroup>();
                if (panel.transform.parent != null)
                {
                    parts.Dimmer = FindChild<Image>(panel.transform.parent, "Dimmer", recursive: false);
                    parts.LargePortrait = FindChild<Image>(panel.transform.parent, "LargePortrait", recursive: false);
                }
            }

            if (speakerName != null && speakerName.transform.parent != null && speakerName.transform.parent.name == "NamePlate")
            {
                parts.NamePlate = speakerName.transform.parent.GetComponent<Image>();
                parts.NamePlateLayout = speakerName.transform.parent.GetComponent<HorizontalOrVerticalLayoutGroup>();
                parts.NamePlateShadow = speakerName.transform.parent.GetComponent<Shadow>();
                parts.NamePlateDecoration = FindChild<Image>(speakerName.transform.parent, "Decoration", recursive: false);
            }

            if (portrait != null)
            {
                var parent = portrait.transform.parent;
                if (parent != null && parent.GetComponent<Mask>() != null)
                {
                    parts.PortraitMask = parent.GetComponent<Image>();
                    parts.PortraitBackdrop = FindChild<Image>(parent, "PortraitBackdrop", recursive: false);
                    parent = parent.parent;
                }
                if (parent != null)
                {
                    parts.PortraitFrame = parent.GetComponent<Image>();
                    parts.PortraitShadow = parent.GetComponent<Shadow>();
                    parts.PortraitOverlay = FindChild<Image>(parent, "PortraitOverlay", recursive: false);
                }
            }

            if (continuePrompt != null)
            {
                parts.ContinueGlyph = FindChild<TMP_Text>(continuePrompt.transform, "Glyph") ?? continuePrompt.GetComponent<TMP_Text>();
                parts.ContinueIcon = FindChild<Image>(continuePrompt.transform, "Icon");
                parts.ContinueLabel = FindChild<TMP_Text>(continuePrompt.transform, "Label");
                parts.ContinueKey = FindChild<Image>(continuePrompt.transform, "KeyHint");
                parts.ContinueKeyText = FindChild<TMP_Text>(continuePrompt.transform, "KeyText");
                parts.ContinueMarker = FindChild<RectTransform>(continuePrompt.transform, "Marker");
                parts.ContinueButton = FindChild<Image>(continuePrompt.transform, "ButtonBg");
            }

            if (choicesContainer != null)
            {
                parts.ChoiceLayout = choicesContainer.GetComponent<VerticalLayoutGroup>();
                parts.ChoicesRect = choicesContainer as RectTransform;
                parts.ChoiceListPanel = choicesContainer.GetComponent<Image>();
            }
            return parts;
        }

        /// <summary>The GameObject to show or hide with the speaker's name (the name plate when there is one).</summary>
        public GameObject? SpeakerRoot => NamePlate != null ? NamePlate.gameObject : SpeakerName != null ? SpeakerName.gameObject : null;

        /// <summary>Every component a theme may change, for recording edits in the editor.</summary>
        public IEnumerable<Object> StyledObjects()
        {
            Object?[] all =
            {
                Panel, PanelInner, Content, NamePlate, NamePlateLayout, NamePlate != null ? NamePlate.transform : null,
                SpeakerName, Body, PortraitFrame, PortraitMask, PortraitMask != null ? PortraitMask.transform : null,
                ContinueGlyph, ContinueIcon, ContinueGlyph != null ? ContinueGlyph.gameObject : null,
                ContinueIcon != null ? ContinueIcon.gameObject : null, Dimmer, ChoiceLayout,
                PanelInner != null ? PanelInner.transform : null,
                // Moved by layouts.
                Panel != null ? Panel.transform : null, ChoicesRect, TextArea, PortraitFrame != null ? PortraitFrame.transform : null,
                LargePortrait, LargePortrait != null ? LargePortrait.transform : null, Body != null ? Body.transform : null,
                InlineChoices, InlineChoiceLayout,
                // Theme extras.
                PanelShadow, NamePlateShadow, PortraitShadow, NamePlateDecoration, NamePlateDecoration != null ? NamePlateDecoration.transform : null,
                PortraitOverlay, PortraitOverlay != null ? PortraitOverlay.transform : null, PortraitBackdrop, ChoiceListPanel,
                ContinueLabel, ContinueLabel != null ? ContinueLabel.gameObject : null, ContinueKey, ContinueKey != null ? ContinueKey.gameObject : null,
                ContinueKeyText, ContinueButton, NamePlate != null ? NamePlate.transform : null,
            };
            foreach (var obj in all)
            {
                if (obj != null) yield return obj;
            }
            foreach (var corner in Corners)
            {
                if (corner == null) continue;
                yield return corner;
                yield return corner.transform;
            }
        }

        private static T? FindChild<T>(Transform root, string name, bool recursive = true) where T : Component
        {
            foreach (Transform child in root)
            {
                if (child.name == name)
                {
                    var component = child.GetComponent<T>();
                    if (component != null) return component;
                }
                if (recursive)
                {
                    var found = FindChild<T>(child, name);
                    if (found != null) return found;
                }
            }
            return null;
        }
    }
}
