#nullable enable
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace PoetixSDK.UI.Themes
{
    /// <summary>
    /// Turns a theme's font file (.ttf or .otf) into a TextMesh Pro font asset in memory, once per font. Nothing is
    /// saved: the asset adds letters as text needs them, so any language works, and project or package files never
    /// change when text is shown.
    /// </summary>
    public static class ThemeFonts
    {
        private static readonly Dictionary<Font, TMP_FontAsset> s_cache = new();

        /// <summary>The theme text style's font: its font asset when set, otherwise one made from its font file.</summary>
        public static TMP_FontAsset? Resolve(ThemeTextStyle style) => style.font != null ? style.font : Get(style.fontFile);

        /// <summary>A dynamic font asset for the font file, created on first use and shared afterwards.</summary>
        public static TMP_FontAsset? Get(Font? fontFile)
        {
            if (fontFile == null) return null;
            if (s_cache.TryGetValue(fontFile, out var cached) && cached != null) return cached;

            string name = fontFile.name + " (Poetix)";
#if UNITY_EDITOR
            // After a script reload the cache is empty but the font assets made before it still exist; reuse them.
            foreach (var existing in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (existing != null && existing.name == name && existing.sourceFontFile == fontFile)
                {
                    s_cache[fontFile] = existing;
                    return existing;
                }
            }
#endif
            // 48 px sampling on a 512 atlas is enough for dialogue text up to about 48 px; more atlases are added when full.
            // The padding leaves room for the outline that text without a panel gets (a fifth of the letter height).
            var fontAsset = TMP_FontAsset.CreateFontAsset(fontFile, 48, 10, GlyphRenderMode.SDFAA, 512, 512, AtlasPopulationMode.Dynamic, true);
            if (fontAsset == null) return null;
            fontAsset.name = name;
            fontAsset.hideFlags = HideFlags.DontSave;
            if (fontAsset.material != null) fontAsset.material.hideFlags = HideFlags.DontSave;
            if (fontAsset.atlasTextures != null)
            {
                foreach (var texture in fontAsset.atlasTextures)
                {
                    if (texture != null) texture.hideFlags = HideFlags.DontSave;
                }
            }
            s_cache[fontFile] = fontAsset;
            return fontAsset;
        }
    }
}
