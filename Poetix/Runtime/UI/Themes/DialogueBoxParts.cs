#nullable enable
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Poetix.UI.Themes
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

        /// <summary>Finds the parts of a layout from the Dialogue Box's references.</summary>
        public static DialogueBoxParts Find(GameObject? panel, TMP_Text? speakerName, TMP_Text? body, Image? portrait,
            GameObject? continuePrompt, Transform? choicesContainer)
        {
            var parts = new DialogueBoxParts { SpeakerName = speakerName, Body = body, ContinuePrompt = continuePrompt };
            if (panel != null)
            {
                parts.Panel = panel.GetComponent<Image>();
                parts.PanelInner = FindChild<Image>(panel.transform, "PanelInner");
                parts.Content = FindChild<RectTransform>(panel.transform, "Content");
                parts.TextArea = FindChild<RectTransform>(panel.transform, "TextArea");
                if (panel.transform.parent != null) parts.Dimmer = FindChild<Image>(panel.transform.parent, "Dimmer", recursive: false);
            }

            if (speakerName != null && speakerName.transform.parent != null && speakerName.transform.parent.name == "NamePlate")
            {
                parts.NamePlate = speakerName.transform.parent.GetComponent<Image>();
                parts.NamePlateLayout = speakerName.transform.parent.GetComponent<HorizontalOrVerticalLayoutGroup>();
            }

            if (portrait != null)
            {
                var parent = portrait.transform.parent;
                if (parent != null && parent.GetComponent<Mask>() != null)
                {
                    parts.PortraitMask = parent.GetComponent<Image>();
                    parent = parent.parent;
                }
                if (parent != null) parts.PortraitFrame = parent.GetComponent<Image>();
            }

            if (continuePrompt != null)
            {
                parts.ContinueGlyph = FindChild<TMP_Text>(continuePrompt.transform, "Glyph") ?? continuePrompt.GetComponent<TMP_Text>();
                parts.ContinueIcon = FindChild<Image>(continuePrompt.transform, "Icon");
            }

            if (choicesContainer != null) parts.ChoiceLayout = choicesContainer.GetComponent<VerticalLayoutGroup>();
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
            };
            foreach (var obj in all)
            {
                if (obj != null) yield return obj;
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
