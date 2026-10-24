using System;
using System.Linq;

using PoetixSDK.Core.Layout;

using Xunit;

namespace PoetixSDK.Tests.CoreTests
{
    public class DialogueLayoutTests
    {
        private static DialogueLayoutResult Calc(DialogueLayoutOptions options, float paddingTop = 15f) =>
            DialogueLayoutCalculator.Calculate(options, paddingTop);

        public static TheoryData<LayoutPreset> NamedPresets()
        {
            var data = new TheoryData<LayoutPreset>();
            foreach (LayoutPreset preset in Enum.GetValues(typeof(LayoutPreset)))
            {
                if (preset != LayoutPreset.Custom && preset != LayoutPreset.Manual) data.Add(preset);
            }
            return data;
        }

        [Theory]
        [MemberData(nameof(NamedPresets))]
        public void EveryPreset_IsRecognizedFromItsSettings(LayoutPreset preset)
        {
            Assert.Equal(preset, DialogueLayoutOptions.For(preset).MatchingPreset());
        }

        [Fact]
        public void PresetsAreAllDifferent()
        {
            var presets = NamedPresets().Select(row => DialogueLayoutOptions.For((LayoutPreset)row[0])).ToList();
            for (int i = 0; i < presets.Count; i++)
                for (int j = i + 1; j < presets.Count; j++)
                    Assert.False(presets[i].Equals(presets[j]), $"presets {i} and {j} are the same");
        }

        [Fact]
        public void ChangingASetting_MakesItCustom()
        {
            var options = DialogueLayoutOptions.For(LayoutPreset.Classic);
            options.Portrait = PortraitPlacement.Right;
            Assert.Equal(LayoutPreset.Custom, options.MatchingPreset());
        }

        [Fact]
        public void Classic_IsTodaysLayout()
        {
            var result = Calc(DialogueLayoutOptions.For(LayoutPreset.Classic));
            Assert.Equal(new LayoutVector(0.5f, 0f), result.Panel.AnchorMin);
            Assert.Equal(new LayoutVector(0f, 30f), result.Panel.Position);
            Assert.Equal(new LayoutVector(1200f, 270f), result.Panel.Size);
            Assert.True(result.InBoxPortrait);
            Assert.Equal(225f, result.TextInsetLeft);
            Assert.Equal(new LayoutVector(0f, -3f), result.NamePlate.Position);
            Assert.Equal(50f, result.LineTop);
        }

        [Theory]
        [InlineData(ChoicePlacement.AboveBox)]
        [InlineData(ChoicePlacement.SideList)]
        public void ChoicesNextToABottomBox_StartAboveIt(ChoicePlacement placement)
        {
            var options = new DialogueLayoutOptions { Choices = placement };
            var result = Calc(options);
            float panelTop = result.Panel.Position.Y + result.Panel.Size.Y;
            Assert.Equal(0f, result.Choices.Pivot.Y);
            Assert.True(result.Choices.Position.Y >= panelTop, "choices overlap the box");
            Assert.False(result.ChoicesGrowDown);
        }

        [Fact]
        public void ATopBox_PutsChoicesBelowIt()
        {
            var result = Calc(new DialogueLayoutOptions { Box = BoxPosition.Top });
            Assert.Equal(1f, result.Panel.AnchorMin.Y);
            Assert.Equal(1f, result.Choices.Pivot.Y);
            Assert.True(result.Choices.Position.Y <= -(30f + 270f), "choices overlap the box");
            Assert.True(result.ChoicesGrowDown);
        }

        [Fact]
        public void SideList_IsRightAlignedWithTheBox()
        {
            var wide = Calc(new DialogueLayoutOptions { Choices = ChoicePlacement.SideList });
            Assert.Equal(1f, wide.Choices.Pivot.X);
            Assert.Equal(600f, wide.Choices.Position.X);

            var full = Calc(new DialogueLayoutOptions { Width = BoxWidth.Full, Choices = ChoicePlacement.SideList });
            Assert.Equal(1f, full.Choices.AnchorMin.X);
            Assert.Equal(-40f, full.Choices.Position.X);
        }

        [Fact]
        public void FullWidth_StretchesAcrossTheScreen()
        {
            var result = Calc(new DialogueLayoutOptions { Width = BoxWidth.Full });
            Assert.Equal(0f, result.Panel.AnchorMin.X);
            Assert.Equal(1f, result.Panel.AnchorMax.X);
            Assert.Equal(-80f, result.Panel.Size.X);
        }

        [Fact]
        public void PortraitRight_MirrorsLeft()
        {
            var left = Calc(new DialogueLayoutOptions { Portrait = PortraitPlacement.Left });
            var right = Calc(new DialogueLayoutOptions { Portrait = PortraitPlacement.Right });
            Assert.Equal(left.TextInsetLeft, right.TextInsetRight);
            Assert.Equal(0f, right.TextInsetLeft);
            Assert.Equal(1f, right.Portrait.AnchorMin.X);
            Assert.Equal(-left.Portrait.Position.X, right.Portrait.Position.X);
        }

        [Fact]
        public void WithoutAPortrait_TheTextUsesTheFullWidth()
        {
            var result = Calc(new DialogueLayoutOptions { Portrait = PortraitPlacement.None });
            Assert.False(result.InBoxPortrait);
            Assert.False(result.LargePortrait);
            Assert.Equal(0f, result.TextInsetLeft);
            Assert.Equal(0f, result.TextInsetRight);
        }

        [Theory]
        [InlineData(BoxWidth.Full)]
        [InlineData(BoxWidth.Wide)]
        public void ALargePortrait_StandsInFrontOfTheBox_AndTheTextMovesBesideIt(BoxWidth width)
        {
            var left = Calc(new DialogueLayoutOptions { Portrait = PortraitPlacement.LargeLeft, Width = width });
            Assert.True(left.LargePortrait);
            Assert.False(left.InBoxPortrait);
            // The portrait's right edge, measured from the box's left edge at the reference width.
            float panelEdge = width == BoxWidth.Full
                ? DialogueLayoutCalculator.FullWidthMargin
                : (DialogueLayoutCalculator.ReferenceWidth - DialogueLayoutCalculator.WideWidth) / 2f;
            float portraitRight = DialogueLayoutCalculator.LargePortraitMargin + DialogueLayoutCalculator.LargePortraitWidth - panelEdge;
            Assert.True(left.TextInsetLeft + DialogueLayoutMetrics.Default.ContentPaddingSide > portraitRight, "text under the portrait");
            Assert.Equal(0f, left.TextInsetRight);

            var right = Calc(new DialogueLayoutOptions { Portrait = PortraitPlacement.LargeRight, Width = width });
            Assert.Equal(left.TextInsetLeft, right.TextInsetRight);
            Assert.Equal(0f, right.TextInsetLeft);
        }

        [Theory]
        [InlineData(BoxHeight.Short)]
        [InlineData(BoxHeight.Normal)]
        [InlineData(BoxHeight.Tall)]
        public void TheInBoxPortrait_FitsInsideTheBox(BoxHeight height)
        {
            var metrics = DialogueLayoutMetrics.Default;
            metrics.ContentPaddingTop = 30f;
            metrics.ContentPaddingBottom = 24f;
            var result = DialogueLayoutCalculator.Calculate(new DialogueLayoutOptions { Height = height }, metrics);
            float inside = result.Panel.Size.Y - 30f - 24f;
            Assert.True(result.Portrait.Size.Y <= inside, $"portrait {result.Portrait.Size.Y} in {inside}");
            Assert.Equal(result.Portrait.Size.X + DialogueLayoutCalculator.PortraitTextGap, result.TextInsetLeft);
        }

        [Theory]
        [InlineData(NamePlacement.Inside)]
        [InlineData(NamePlacement.EdgeLeft)]
        public void ATallerNamePlate_PushesTheLineAndTheChoicesFurther(NamePlacement name)
        {
            var options = new DialogueLayoutOptions { Name = name };
            var small = DialogueLayoutMetrics.Default;
            var tall = small;
            tall.NamePlateHeight = small.NamePlateHeight + 20f;
            var a = DialogueLayoutCalculator.Calculate(options, small);
            var b = DialogueLayoutCalculator.Calculate(options, tall);
            Assert.True(b.LineTop > a.LineTop, "line below the name");
            if (name == NamePlacement.Inside) Assert.Equal(a.Choices.Position.Y, b.Choices.Position.Y);
            else Assert.True(b.Choices.Position.Y > a.Choices.Position.Y, "choices above the name");
        }

        [Fact]
        public void NameOnTheEdge_IsLiftedByTheThemesPadding_AndCenteredOnThePanel()
        {
            var edge = Calc(new DialogueLayoutOptions { Name = NamePlacement.EdgeLeft }, paddingTop: 28f);
            Assert.Equal(28f, edge.NamePlate.Position.Y);
            Assert.Equal(0.5f, edge.NamePlate.Pivot.Y);

            var center = Calc(new DialogueLayoutOptions { Name = NamePlacement.EdgeCenter });
            // The text area starts after the portrait; half of that is the offset to the panel's center.
            Assert.Equal(-112.5f, center.NamePlate.Position.X);
            Assert.Equal(0.5f, center.NamePlate.AnchorMin.X);
            Assert.True(center.LineTop < 50f, "no room for an inside name is kept");
        }

        [Fact]
        public void Subtitles_AreSmallCenteredAndWithoutPortrait()
        {
            var result = Calc(DialogueLayoutOptions.For(LayoutPreset.Subtitles));
            Assert.Equal(DialogueTextAlignment.Center, result.Alignment);
            Assert.Equal(new LayoutVector(900f, 190f), result.Panel.Size);
            Assert.False(result.InBoxPortrait);
            Assert.Equal(0.5f, result.NamePlate.Pivot.X);
        }

        [Fact]
        public void VisualNovel_HasALargePortrait_AndChoicesInTheMiddle()
        {
            var result = Calc(DialogueLayoutOptions.For(LayoutPreset.VisualNovel));
            Assert.True(result.LargePortrait);
            Assert.Equal(0.5f, result.Choices.AnchorMin.Y);
            Assert.Equal(320f, result.Panel.Size.Y);
        }

        [Theory]
        [InlineData(NamePlacement.EdgeCenter, ChoicePlacement.AboveBox, true)]
        [InlineData(NamePlacement.EdgeLeft, ChoicePlacement.AboveBox, true)]
        [InlineData(NamePlacement.EdgeCenter, ChoicePlacement.SideList, true)]
        [InlineData(NamePlacement.EdgeLeft, ChoicePlacement.SideList, true)]
        [InlineData(NamePlacement.EdgeLeft, ChoicePlacement.CenterScreen, false)]
        [InlineData(NamePlacement.Inside, ChoicePlacement.AboveBox, false)]
        public void ChoicesKeepClearOfANameOnTheTopEdge(NamePlacement name, ChoicePlacement choices, bool lifted)
        {
            float inside = Calc(new DialogueLayoutOptions { Choices = choices }).Choices.Position.Y;
            float withName = Calc(new DialogueLayoutOptions { Choices = choices, Name = name }).Choices.Position.Y;
            Assert.Equal(lifted ? inside + DialogueLayoutCalculator.EdgeNameReach : inside, withName, 3);
        }

        [Fact]
        public void InsideBox_IsFlagged()
        {
            Assert.True(Calc(new DialogueLayoutOptions { Choices = ChoicePlacement.InsideBox }).ChoicesInsideBox);
        }
    }
}
