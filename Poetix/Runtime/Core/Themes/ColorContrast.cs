using System;

namespace PoetixSDK.Core.Themes
{
    /// <summary>
    /// Pure C# RGB color representation for engine-agnostic theme checks.
    /// </summary>
    public readonly struct ThemeColor : IEquatable<ThemeColor>
    {
        /// <summary>Red channel (0 to 1).</summary>
        public float R { get; }

        /// <summary>Green channel (0 to 1).</summary>
        public float G { get; }

        /// <summary>Blue channel (0 to 1).</summary>
        public float B { get; }

        /// <summary>Alpha channel (0 to 1).</summary>
        public float A { get; }

        /// <summary>Creates a new color with specified RGBA channels.</summary>
        public ThemeColor(float r, float g, float b, float a = 1f)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        /// <summary>Checks equality against another color.</summary>
        public bool Equals(ThemeColor other)
        {
            return Math.Abs(R - other.R) < 0.001f &&
                   Math.Abs(G - other.G) < 0.001f &&
                   Math.Abs(B - other.B) < 0.001f &&
                   Math.Abs(A - other.A) < 0.001f;
        }

        /// <summary>Checks equality against an object.</summary>
        public override bool Equals(object? obj) => obj is ThemeColor other && Equals(other);

        /// <summary>Gets the hash code for this color.</summary>
        public override int GetHashCode() => HashCode.Combine(R, G, B, A);

        /// <summary>Returns a formatted string representing this color.</summary>
        public override string ToString() => $"RGBA({R:F2}, {G:F2}, {B:F2}, {A:F2})";
    }

    /// <summary>
    /// Text contrast as defined by WCAG 2.x, used to check that themes keep text readable (4.5:1 for normal text,
    /// 7:1 for enhanced contrast).
    /// </summary>
    public static class ColorContrast
    {
        /// <summary>Relative luminance of an opaque color (0 for black, 1 for white).</summary>
        public static double RelativeLuminance(ThemeColor color)
        {
            return 0.2126 * Channel(color.R) + 0.7152 * Channel(color.G) + 0.0722 * Channel(color.B);
        }

        /// <summary>Contrast ratio between two opaque colors, from 1 (same) to 21 (black on white).</summary>
        public static double Ratio(ThemeColor a, ThemeColor b)
        {
            double la = RelativeLuminance(a);
            double lb = RelativeLuminance(b);
            return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
        }

        /// <summary>The opaque color seen when <paramref name="top"/> (with its alpha) is drawn over <paramref name="below"/>.</summary>
        public static ThemeColor Blend(ThemeColor top, ThemeColor below)
        {
            float a = Math.Max(0f, Math.Min(1f, top.A));
            return new ThemeColor(
                top.R * a + below.R * (1f - a),
                top.G * a + below.G * (1f - a),
                top.B * a + below.B * (1f - a));
        }

        private static double Channel(float value)
        {
            double c = Math.Max(0f, Math.Min(1f, value));
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
    }
}
