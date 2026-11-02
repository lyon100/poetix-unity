#nullable enable
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PoetixSDK.Core.Layout;
using PoetixSDK.UI.Themes;

namespace PoetixSDK.UI.Layout
{
    /// <summary>
    /// Moves the parts of a dialogue box layout to where <see cref="DialogueLayoutCalculator"/> says. Parts are only moved,
    /// never re-parented, so this also works on prefab instances in the editor.
    /// </summary>
    public static class DialogueLayoutApplier
    {
        /// <summary>Applies the layout; returns where things went, or null for Manual (nothing moved).</summary>
        /// <param name="contentPaddingTop">The theme's space above the panel's contents (a name on the edge is lifted by it).</param>
        public static DialogueLayoutResult? Apply(DialogueLayoutSettings settings, DialogueBoxParts parts, float contentPaddingTop)
        {
            var metrics = DialogueLayoutMetrics.Default;
            metrics.ContentPaddingTop = contentPaddingTop;
            return Apply(settings, parts, metrics);
        }

        /// <summary>Applies the layout; returns where things went, or null for Manual (nothing moved).</summary>
        /// <param name="metrics">The theme's sizes the layout makes room for.</param>
        public static DialogueLayoutResult? Apply(DialogueLayoutSettings settings, DialogueBoxParts parts, DialogueLayoutMetrics metrics)
        {
            if (settings.IsManual) return null;
            var result = DialogueLayoutCalculator.Calculate(settings.ToOptions(), metrics);

            if (parts.Panel != null) Place(parts.Panel.rectTransform, result.Panel, setSize: true);

            if (parts.ChoiceLayout != null)
            {
                parts.ChoiceLayout.childAlignment = result.ChoicesGrowDown ? TextAnchor.UpperCenter : TextAnchor.LowerCenter;
            }

            if (parts.PortraitFrame != null && result.InBoxPortrait) Place(parts.PortraitFrame.rectTransform, result.Portrait, setSize: true);
            if (parts.LargePortrait != null && result.LargePortrait) Place(parts.LargePortrait.rectTransform, result.LargePortraitRect, setSize: true);

            if (parts.TextArea != null)
            {
                parts.TextArea.offsetMin = new Vector2(result.TextInsetLeft, parts.TextArea.offsetMin.y);
                parts.TextArea.offsetMax = new Vector2(-result.TextInsetRight, parts.TextArea.offsetMax.y);
            }

            if (parts.NamePlate != null)
            {
                var plate = parts.NamePlate.rectTransform;
                plate.anchorMin = ToVector(result.NamePlate.AnchorMin);
                plate.anchorMax = ToVector(result.NamePlate.AnchorMax);
                plate.pivot = ToVector(result.NamePlate.Pivot);
                plate.anchoredPosition = ToVector(result.NamePlate.Position);
            }

            if (parts.Body != null)
            {
                parts.Body.alignment = result.Alignment == DialogueTextAlignment.Center ? TextAlignmentOptions.Top : TextAlignmentOptions.TopLeft;
                // Set here as well as in the prefab: a prefab saved by Unity 6 stores this under a name older versions do not read.
#if UNITY_6000_0_OR_NEWER
                parts.Body.textWrappingMode = TextWrappingModes.Normal;
#else
#pragma warning disable CS0618
                parts.Body.enableWordWrapping = true;
#pragma warning restore CS0618
#endif
            }
            ApplyNameRoom(result, parts);
            return result;
        }

        /// <summary>
        /// Applies only what depends on the name plate's size: where the line starts below it, and how far the choice list
        /// keeps clear of a name on the box's edge. Used again once the theme's name plate size is known.
        /// </summary>
        public static void ApplyNameRoom(DialogueLayoutResult result, DialogueBoxParts parts)
        {
            if (parts.ChoicesRect != null)
            {
                Place(parts.ChoicesRect, result.Choices, setSize: false);
                parts.ChoicesRect.sizeDelta = new Vector2(result.Choices.Size.X, parts.ChoicesRect.sizeDelta.y);
            }
            if (parts.Body != null)
            {
                var body = parts.Body.rectTransform;
                body.offsetMax = new Vector2(body.offsetMax.x, -result.LineTop);
            }
            if (parts.InlineChoices != null)
            {
                var inline = (RectTransform)parts.InlineChoices;
                inline.offsetMax = new Vector2(inline.offsetMax.x, -result.LineTop);
            }
        }

        /// <summary>
        /// Height of the name plate as the theme draws it: one line of the speaker's font plus the plate's padding, and the
        /// extra height of a tilted plate. Measured on sample text, so it is known before any name is shown. 0 when there is
        /// no name plate.
        /// </summary>
        public static float MeasureNamePlate(DialogueBoxParts parts)
        {
            if (parts.SpeakerName == null || parts.NamePlate == null) return 0f;
            // A typical name: the width only matters for a tilted plate.
            var size = parts.SpeakerName.GetPreferredValues("Speaker Name");
            var padding = parts.NamePlateLayout != null ? parts.NamePlateLayout.padding : null;
            float height = size.y + (padding != null ? padding.top + padding.bottom : 0f);
            float width = size.x + (padding != null ? padding.left + padding.right : 0f);
            // The plate is also at least as tall as its sprite needs (read from the Image, so it works while the box is hidden).
            if (parts.NamePlate.enabled && parts.NamePlate.sprite != null) height = Mathf.Max(height, parts.NamePlate.preferredHeight);
            float tilt = Mathf.Abs(Mathf.DeltaAngle(0f, parts.NamePlate.rectTransform.localEulerAngles.z)) * Mathf.Deg2Rad;
            return height * Mathf.Cos(tilt) + width * Mathf.Sin(tilt);
        }

        /// <summary>
        /// For a layout without a panel: hides the theme's panel (its second layer, corners and shadow too) and outlines the
        /// line, a name without a plate and a continue prompt without a button, so they read over the game. Applied after
        /// the theme, which it overrides; the next application restores the theme's look. The panel stays clickable.
        /// </summary>
        public static void HidePanel(DialogueBoxParts parts)
        {
            if (parts.Panel != null) parts.Panel.color = Color.clear;
            if (parts.PanelInner != null) parts.PanelInner.enabled = false;
            foreach (var corner in parts.Corners) corner.gameObject.SetActive(false);
            if (parts.PanelShadow != null) parts.PanelShadow.enabled = false;

            Outline(parts.Body);
            if (!IsShown(parts.NamePlate)) Outline(parts.SpeakerName);
            if (!IsShown(parts.ContinueButton))
            {
                Outline(parts.ContinueGlyph);
                Outline(parts.ContinueLabel);
            }
        }

        private static bool IsShown(Image? image) => image != null && image.enabled && image.color.a > 0.01f;

        // Outlined copies of font materials, by source material, shared by every box.
        private static readonly System.Collections.Generic.Dictionary<Material, Material> s_outlined = new();

        // Subtitle style: light text with a dark, solid-edged halo (the font material's underlay). Dark text, meant for the
        // theme's panel, is lightened. Fonts whose shader has no underlay keep their material.
        private static void Outline(TMP_Text? text)
        {
            if (text == null) return;
            var c = text.color;
            if (0.299f * c.r + 0.587f * c.g + 0.114f * c.b < 0.5f) text.color = Color.Lerp(c, new Color(1f, 1f, 1f, c.a), 0.8f);

            var source = text.fontSharedMaterial;
            if (source == null || !source.HasProperty(ShaderUtilities.ID_UnderlayColor)) return;
            if (!s_outlined.TryGetValue(source, out var outlined) || outlined == null)
            {
                outlined = new Material(source) { name = source.name + " (Outlined)", hideFlags = HideFlags.DontSave };
                outlined.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                outlined.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.85f));
                outlined.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                outlined.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
                outlined.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.75f);
                outlined.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
                ShaderUtilities.UpdateShaderRatios(outlined);
                s_outlined[source] = outlined;
            }
            text.fontSharedMaterial = outlined;
        }

        private static void Place(RectTransform rect, LayoutRect place, bool setSize)
        {
            rect.anchorMin = ToVector(place.AnchorMin);
            rect.anchorMax = ToVector(place.AnchorMax);
            rect.pivot = ToVector(place.Pivot);
            if (setSize) rect.sizeDelta = ToVector(place.Size);
            rect.anchoredPosition = ToVector(place.Position);
        }

        private static Vector2 ToVector(LayoutVector v) => new(v.X, v.Y);
    }
}
