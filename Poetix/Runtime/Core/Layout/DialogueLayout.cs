using System;

namespace PoetixSDK.Core.Layout
{
    /// <summary>Named starting points for a dialogue box layout. Custom means the settings were changed after picking one.</summary>
    public enum LayoutPreset
    {
        /// <summary>Box at the bottom, portrait left, name above the line, choices above the box.</summary>
        Classic,

        /// <summary>Like Classic, with the name on the box's top edge and choices in a list at the right.</summary>
        SideChoices,

        /// <summary>Like Classic, with the name centered on the box's top edge.</summary>
        Storybook,

        /// <summary>A full-width box with the name on its top edge and choices in a list at the right.</summary>
        JRPG,

        /// <summary>A large portrait standing on a full-width box; choices in the middle of the screen.</summary>
        VisualNovel,

        /// <summary>Centered text at the bottom of the screen without a panel or portrait, like subtitles.</summary>
        Subtitles,

        /// <summary>Settings changed by hand after picking a preset.</summary>
        Custom,

        /// <summary>The layout system is off: the layout's own arrangement is kept (e.g. pieces arranged by hand).</summary>
        Manual,
    }

    public enum BoxPosition { Bottom, Top, Center }

    public enum BoxWidth { Wide, Compact, Full }

    public enum BoxHeight { Normal, Short, Tall }

    public enum ChoicePlacement
    {
        /// <summary>Stacked above the box (below it when the box is at the top).</summary>
        AboveBox,

        /// <summary>A narrower list at the right, above the box.</summary>
        SideList,

        /// <summary>In the box, in place of the line, while choices are shown.</summary>
        InsideBox,

        /// <summary>In the middle of the screen.</summary>
        CenterScreen,
    }

    public enum PortraitPlacement { Left, Right, None, LargeLeft, LargeRight }

    public enum NamePlacement
    {
        /// <summary>Inside the box, above the line.</summary>
        Inside,

        /// <summary>On the box's top edge, at the start of the line.</summary>
        EdgeLeft,

        /// <summary>On the box's top edge, centered.</summary>
        EdgeCenter,
    }

    public enum DialogueTextAlignment { Left, Center }

    /// <summary>A layout's settings (engine-agnostic copy of the Dialogue Box's layout settings).</summary>
    public sealed class DialogueLayoutOptions
    {
        public BoxPosition Box { get; set; } = BoxPosition.Bottom;
        public BoxWidth Width { get; set; } = BoxWidth.Wide;
        public BoxHeight Height { get; set; } = BoxHeight.Normal;
        public ChoicePlacement Choices { get; set; } = ChoicePlacement.AboveBox;
        public PortraitPlacement Portrait { get; set; } = PortraitPlacement.Left;
        public NamePlacement Name { get; set; } = NamePlacement.Inside;
        public DialogueTextAlignment Alignment { get; set; } = DialogueTextAlignment.Left;

        /// <summary>Whether the panel is drawn. Without it only the name and line show, outlined so they read over the game.</summary>
        public bool ShowPanel { get; set; } = true;

        /// <summary>The settings a preset stands for (Custom and Manual return Classic's).</summary>
        public static DialogueLayoutOptions For(LayoutPreset preset)
        {
            switch (preset)
            {
                case LayoutPreset.SideChoices:
                    return new DialogueLayoutOptions { Choices = ChoicePlacement.SideList, Name = NamePlacement.EdgeLeft };
                case LayoutPreset.Storybook:
                    return new DialogueLayoutOptions { Name = NamePlacement.EdgeCenter };
                case LayoutPreset.JRPG:
                    return new DialogueLayoutOptions { Width = BoxWidth.Full, Choices = ChoicePlacement.SideList, Name = NamePlacement.EdgeLeft };
                case LayoutPreset.VisualNovel:
                    return new DialogueLayoutOptions
                    {
                        Width = BoxWidth.Full,
                        Choices = ChoicePlacement.CenterScreen,
                        Portrait = PortraitPlacement.LargeLeft,
                        Name = NamePlacement.EdgeLeft,
                    };
                case LayoutPreset.Subtitles:
                    return new DialogueLayoutOptions
                    {
                        Width = BoxWidth.Compact,
                        Height = BoxHeight.Short,
                        Portrait = PortraitPlacement.None,
                        Name = NamePlacement.Inside,
                        Alignment = DialogueTextAlignment.Center,
                        ShowPanel = false,
                    };
                default:
                    return new DialogueLayoutOptions();
            }
        }

        /// <summary>The preset whose settings these are, or Custom when none matches.</summary>
        public LayoutPreset MatchingPreset()
        {
            foreach (LayoutPreset preset in Enum.GetValues(typeof(LayoutPreset)))
            {
                if (preset == LayoutPreset.Custom || preset == LayoutPreset.Manual) continue;
                if (Equals(For(preset))) return preset;
            }
            return LayoutPreset.Custom;
        }

        public bool Equals(DialogueLayoutOptions other) =>
            Box == other.Box && Width == other.Width && Height == other.Height && Choices == other.Choices &&
            Portrait == other.Portrait && Name == other.Name && Alignment == other.Alignment && ShowPanel == other.ShowPanel;
    }

    /// <summary>A 2D value (engine-agnostic Vector2).</summary>
    public readonly struct LayoutVector : IEquatable<LayoutVector>
    {
        public float X { get; }
        public float Y { get; }

        public LayoutVector(float x, float y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(LayoutVector other) => Math.Abs(X - other.X) < 0.001f && Math.Abs(Y - other.Y) < 0.001f;
        public override bool Equals(object? obj) => obj is LayoutVector other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X}, {Y})";
    }

    /// <summary>A RectTransform's placement: anchors, pivot, position and size, in layout units (1920x1080 reference).</summary>
    public readonly struct LayoutRect
    {
        public LayoutVector AnchorMin { get; }
        public LayoutVector AnchorMax { get; }
        public LayoutVector Pivot { get; }
        public LayoutVector Position { get; }
        public LayoutVector Size { get; }

        public LayoutRect(LayoutVector anchorMin, LayoutVector anchorMax, LayoutVector pivot, LayoutVector position, LayoutVector size)
        {
            AnchorMin = anchorMin;
            AnchorMax = anchorMax;
            Pivot = pivot;
            Position = position;
            Size = size;
        }

        /// <summary>Anchored at one point (all anchors equal).</summary>
        public static LayoutRect At(float anchorX, float anchorY, float pivotX, float pivotY, float x, float y, float width, float height) =>
            new(new LayoutVector(anchorX, anchorY), new LayoutVector(anchorX, anchorY), new LayoutVector(pivotX, pivotY),
                new LayoutVector(x, y), new LayoutVector(width, height));
    }

    /// <summary>The sizes from the theme that a layout makes room for.</summary>
    public struct DialogueLayoutMetrics
    {
        /// <summary>Space between the panel's top edge and its contents (a name on the edge is lifted by it).</summary>
        public float ContentPaddingTop { get; set; }

        /// <summary>Space between the panel's bottom edge and its contents.</summary>
        public float ContentPaddingBottom { get; set; }

        /// <summary>Space between the panel's left (or right) edge and its contents.</summary>
        public float ContentPaddingSide { get; set; }

        /// <summary>Height of the name plate with the theme's font and padding (including what a tilt adds).</summary>
        public float NamePlateHeight { get; set; }

        /// <summary>How far the choices' drop shadows hang below them; the choice list keeps that much further from the box.</summary>
        public float ChoiceOverhang { get; set; }

        /// <summary>The built-in prefab's sizes, without a theme.</summary>
        public static DialogueLayoutMetrics Default => new()
        {
            ContentPaddingTop = 15f,
            ContentPaddingBottom = 15f,
            ContentPaddingSide = 20f,
            NamePlateHeight = DialogueLayoutCalculator.DefaultNamePlateHeight,
        };
    }

    /// <summary>Where each part of the dialogue box goes for a layout.</summary>
    public sealed class DialogueLayoutResult
    {
        /// <summary>The panel, in canvas space.</summary>
        public LayoutRect Panel { get; set; }

        /// <summary>The choice list (a direct child of the canvas), used unless <see cref="ChoicesInsideBox"/>.</summary>
        public LayoutRect Choices { get; set; }

        /// <summary>Choices replace the line inside the box.</summary>
        public bool ChoicesInsideBox { get; set; }

        /// <summary>Choices grow downwards (box at the top); otherwise upwards.</summary>
        public bool ChoicesGrowDown { get; set; }

        /// <summary>The portrait frame inside the box (when <see cref="InBoxPortrait"/>).</summary>
        public LayoutRect Portrait { get; set; }

        /// <summary>The portrait is shown in the box (Left or Right).</summary>
        public bool InBoxPortrait { get; set; }

        /// <summary>The large standing portrait, in canvas space (when <see cref="LargePortrait"/>).</summary>
        public LayoutRect LargePortraitRect { get; set; }

        /// <summary>The portrait is shown large beside the box instead of in it.</summary>
        public bool LargePortrait { get; set; }

        /// <summary>
        /// How far a name on the box's edge is moved right to clear a large portrait standing on the box (included in
        /// <see cref="NamePlate"/>; 0 when nothing stands there).
        /// </summary>
        public float NameShiftForPortrait { get; set; }

        /// <summary>Size of the in-box portrait (smaller than usual in a short box).</summary>
        public float PortraitSize { get; set; }

        /// <summary>Space kept free at the left and right of the name and line for the portrait (in the box, or a large one in front of it).</summary>
        public float TextInsetLeft { get; set; }

        public float TextInsetRight { get; set; }

        /// <summary>The name plate's anchor, pivot and position inside the text area (its size follows the name).</summary>
        public LayoutRect NamePlate { get; set; }

        /// <summary>Distance from the text area's top to the line (room for the name when it is inside).</summary>
        public float LineTop { get; set; }

        public DialogueTextAlignment Alignment { get; set; }

        /// <summary>The panel is drawn; without it the name and line are outlined to read over the game.</summary>
        public bool ShowPanel { get; set; } = true;
    }

    /// <summary>
    /// Computes where the dialogue box's parts go for a layout. All positions are anchored to screen edges or centers, so
    /// a layout works at any aspect ratio. Reference resolution 1920x1080.
    /// </summary>
    public static class DialogueLayoutCalculator
    {
        public const float ScreenMargin = 30f;
        public const float FullWidthMargin = 40f;
        public const float WideWidth = 1200f;
        public const float CompactWidth = 900f;
        public const float ReferenceHeight = 1080f;
        public const float NormalHeight = 270f;
        public const float ShortHeight = 190f;
        public const float TallHeight = 320f;
        public const float ChoiceGap = 20f;
        public const float ChoiceListWidth = 800f;
        public const float SideListWidth = 560f;
        public const float PortraitSize = 190f;
        public const float MinPortraitSize = 60f;
        public const float PortraitTextGap = 35f;
        public const float LargePortraitWidth = 480f;
        public const float LargePortraitHeight = 760f;
        public const float NameGap = 6f;
        public const float DefaultNamePlateHeight = 44f;
        public const float EdgeNameRoom = 6f;

        /// <summary>How far a name on the box's edge reaches above (and into) the box with the default name plate.</summary>
        public const float EdgeNameReach = DefaultNamePlateHeight / 2f + NameGap;

        /// <summary>Room above the line for a name inside the box, with the default name plate.</summary>
        public const float InsideNameRoom = DefaultNamePlateHeight + NameGap;

        /// <summary>Panel height for a height setting.</summary>
        public static float HeightOf(BoxHeight height) => height switch
        {
            BoxHeight.Short => ShortHeight,
            BoxHeight.Tall => TallHeight,
            _ => NormalHeight,
        };

        /// <summary>Panel width for a width setting (Full has no fixed width).</summary>
        public static float WidthOf(BoxWidth width) => width == BoxWidth.Compact ? CompactWidth : WideWidth;

        /// <param name="options">The layout.</param>
        /// <param name="contentPaddingTop">The theme's space between the panel's top edge and its contents; a name on the edge is lifted by it.</param>
        public static DialogueLayoutResult Calculate(DialogueLayoutOptions options, float contentPaddingTop)
        {
            var metrics = DialogueLayoutMetrics.Default;
            metrics.ContentPaddingTop = contentPaddingTop;
            return Calculate(options, metrics);
        }

        /// <param name="options">The layout.</param>
        /// <param name="metrics">The theme's sizes the layout makes room for.</param>
        public static DialogueLayoutResult Calculate(DialogueLayoutOptions options, DialogueLayoutMetrics metrics)
        {
            float contentPaddingTop = metrics.ContentPaddingTop;
            float plateHeight = metrics.NamePlateHeight > 0f ? metrics.NamePlateHeight : DefaultNamePlateHeight;
            // A name on the edge is centered on it: half of it sticks out above the box, half reaches into it.
            float edgeReach = plateHeight / 2f + NameGap;
            var result = new DialogueLayoutResult { Alignment = options.Alignment, ShowPanel = options.ShowPanel };
            float height = HeightOf(options.Height);
            float width = WidthOf(options.Width);
            bool full = options.Width == BoxWidth.Full;

            // Panel: anchored to the bottom, top or middle of the screen.
            float anchorY = options.Box == BoxPosition.Bottom ? 0f : options.Box == BoxPosition.Top ? 1f : 0.5f;
            float pivotY = anchorY;
            float y = options.Box == BoxPosition.Bottom ? ScreenMargin : options.Box == BoxPosition.Top ? -ScreenMargin : 0f;
            result.Panel = full
                ? new LayoutRect(new LayoutVector(0f, anchorY), new LayoutVector(1f, anchorY), new LayoutVector(0.5f, pivotY),
                    new LayoutVector(0f, y), new LayoutVector(-2f * FullWidthMargin, height))
                : LayoutRect.At(0.5f, anchorY, 0.5f, pivotY, 0f, y, width, height);

            // Choices: relative to the panel's edge on the screen, so they move with it.
            result.ChoicesInsideBox = options.Choices == ChoicePlacement.InsideBox;
            result.ChoicesGrowDown = options.Box == BoxPosition.Top && options.Choices != ChoicePlacement.CenterScreen;
            float boxFarEdge = options.Box == BoxPosition.Center ? height / 2f : ScreenMargin + height;
            float choicesY = boxFarEdge + ChoiceGap + Math.Max(0f, metrics.ChoiceOverhang);
            // A name on the box's top edge sticks out above it; choices next to that edge keep clear of it (a side list
            // reaches over the name too when the box is narrow).
            bool nameOnFacingEdge = options.Name != NamePlacement.Inside && options.Box != BoxPosition.Top &&
                (options.Choices == ChoicePlacement.AboveBox || options.Choices == ChoicePlacement.SideList);
            if (nameOnFacingEdge) choicesY += edgeReach;
            switch (options.Choices)
            {
                case ChoicePlacement.CenterScreen:
                    result.Choices = LayoutRect.At(0.5f, 0.5f, 0.5f, 0.5f, 0f, 60f, ChoiceListWidth, 0f);
                    break;
                case ChoicePlacement.SideList:
                    {
                        // Right-aligned with the panel's right edge.
                        float rightX = full ? -FullWidthMargin : width / 2f;
                        float anchorX = full ? 1f : 0.5f;
                        result.Choices = ChoicesNear(options.Box, anchorX, 1f, rightX, choicesY, SideListWidth);
                        break;
                    }
                default:
                    result.Choices = ChoicesNear(options.Box, 0.5f, 0.5f, 0f, choicesY, Math.Min(ChoiceListWidth, full ? ChoiceListWidth : width));
                    break;
            }

            // Portrait: in the box (left or right), large beside it, or none. The in-box portrait fits the box's inside.
            float contentHeight = height - contentPaddingTop - metrics.ContentPaddingBottom;
            float portraitSize = Math.Max(MinPortraitSize, Math.Min(PortraitSize, contentHeight));
            result.PortraitSize = portraitSize;
            float textRoom = portraitSize + PortraitTextGap;
            switch (options.Portrait)
            {
                case PortraitPlacement.Left:
                    result.InBoxPortrait = true;
                    result.Portrait = LayoutRect.At(0f, 0.5f, 0f, 0.5f, 5f, 0f, portraitSize, portraitSize);
                    result.TextInsetLeft = textRoom;
                    break;
                case PortraitPlacement.Right:
                    result.InBoxPortrait = true;
                    result.Portrait = LayoutRect.At(1f, 0.5f, 1f, 0.5f, -5f, 0f, portraitSize, portraitSize);
                    result.TextInsetRight = textRoom;
                    break;
                case PortraitPlacement.LargeLeft:
                case PortraitPlacement.LargeRight:
                    {
                        bool left = options.Portrait == PortraitPlacement.LargeLeft;
                        result.LargePortrait = true;
                        // Lined up with the box's contents (the same side padding as the text). Its size is the most it
                        // takes; FitLargePortrait shrinks it to the image.
                        float sideX = (full ? FullWidthMargin : 0f) + metrics.ContentPaddingSide;
                        float anchorX = full ? (left ? 0f : 1f) : 0.5f;
                        float x = full ? (left ? sideX : -sideX) : (left ? -width / 2f + sideX : width / 2f - sideX);
                        if (options.Box == BoxPosition.Bottom)
                        {
                            // Stands on the box's top edge, with the room above the box; the line keeps the box's full
                            // width, and a name on the edge moves beside the portrait.
                            float boxTop = ScreenMargin + height;
                            float room = Math.Min(LargePortraitHeight, ReferenceHeight - boxTop - ScreenMargin);
                            result.LargePortraitRect = LayoutRect.At(anchorX, 0f, left ? 0f : 1f, 0f, x, boxTop, LargePortraitWidth, room);
                            if (left && options.Name == NamePlacement.EdgeLeft) result.NameShiftForPortrait = LargePortraitWidth + PortraitTextGap;
                        }
                        else
                        {
                            // Stands on the bottom of the screen in front of the box; the name and line move beside it.
                            result.LargePortraitRect = LayoutRect.At(anchorX, 0f, left ? 0f : 1f, 0f, x, ScreenMargin, LargePortraitWidth, LargePortraitHeight);
                            float inset = LargePortraitWidth + PortraitTextGap;
                            if (left) result.TextInsetLeft = inset;
                            else result.TextInsetRight = inset;
                        }
                        break;
                    }
            }

            // Name: inside above the line, or on the panel's top edge (lifted by the theme's content padding).
            bool centered = options.Name == NamePlacement.EdgeCenter || (options.Name == NamePlacement.Inside && options.Alignment == DialogueTextAlignment.Center);
            if (options.Name == NamePlacement.Inside)
            {
                result.NamePlate = centered ? LayoutRect.At(0.5f, 1f, 0.5f, 1f, 0f, -3f, 0f, 0f) : LayoutRect.At(0f, 1f, 0f, 1f, 0f, -3f, 0f, 0f);
                result.LineTop = plateHeight + NameGap;
            }
            else
            {
                // Centered on the whole panel, not just the text area beside an in-box portrait (a large portrait in
                // front of the box covers part of it, so the name centers on the visible text area).
                float panelCenterX = result.InBoxPortrait ? (result.TextInsetRight - result.TextInsetLeft) / 2f : 0f;
                result.NamePlate = centered
                    ? LayoutRect.At(0.5f, 1f, 0.5f, 0.5f, panelCenterX, contentPaddingTop, 0f, 0f)
                    : LayoutRect.At(0f, 1f, 0f, 0.5f, result.NameShiftForPortrait, contentPaddingTop, 0f, 0f);
                // The lower half of a name plate on the edge reaches into the panel; keep the line below it.
                result.LineTop = Math.Max(EdgeNameRoom, edgeReach - contentPaddingTop);
            }
            return result;
        }

        /// <summary>
        /// Size of a large portrait for an image of this size: as big as fits the large portrait's room, keeping the image's
        /// shape, so a square or wide image stands on the box instead of floating in a tall empty slot.
        /// </summary>
        /// <param name="room">The most the portrait takes (<see cref="DialogueLayoutResult.LargePortraitRect"/>'s size).</param>
        public static LayoutVector FitLargePortrait(LayoutVector room, float imageWidth, float imageHeight)
        {
            if (imageWidth <= 0f || imageHeight <= 0f) return room;
            float scale = Math.Min(room.X / imageWidth, room.Y / imageHeight);
            return new LayoutVector(imageWidth * scale, imageHeight * scale);
        }

        // A choice list next to the panel's far edge: above a bottom or centered box, below a top box.
        private static LayoutRect ChoicesNear(BoxPosition box, float anchorX, float pivotX, float x, float distance, float width)
        {
            switch (box)
            {
                case BoxPosition.Top:
                    return LayoutRect.At(anchorX, 1f, pivotX, 1f, x, -distance, width, 0f);
                case BoxPosition.Center:
                    return LayoutRect.At(anchorX, 0.5f, pivotX, 0f, x, distance, width, 0f);
                default:
                    return LayoutRect.At(anchorX, 0f, pivotX, 0f, x, distance, width, 0f);
            }
        }
    }
}
