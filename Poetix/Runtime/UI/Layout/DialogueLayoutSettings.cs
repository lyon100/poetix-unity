#nullable enable
using System;
using UnityEngine;
using PoetixSDK.Core.Layout;

namespace PoetixSDK.UI.Layout
{
    /// <summary>
    /// Where the dialogue box's parts go: box position and size, choices, portrait and name. Pick a preset or change the
    /// settings (the preset then shows Custom). <see cref="LayoutPreset.Manual"/> turns layouts off and keeps the
    /// layout prefab's own arrangement.
    /// </summary>
    [Serializable]
    public class DialogueLayoutSettings
    {
        [Tooltip("A starting point for the settings below. Custom: settings changed by hand. Manual (Arrange Pieces by Hand): the layout is off and pieces stay where they were placed.")]
        public LayoutPreset preset = LayoutPreset.Classic;

        [Tooltip("Where the box sits on the screen.")]
        public BoxPosition boxPosition = BoxPosition.Bottom;

        [Tooltip("Wide (1200), Compact (900) or Full (screen width).")]
        public BoxWidth boxWidth = BoxWidth.Wide;

        [Tooltip("Normal (270), Short (190) or Tall (320).")]
        public BoxHeight boxHeight = BoxHeight.Normal;

        [Tooltip("Where choices appear.")]
        public ChoicePlacement choices = ChoicePlacement.AboveBox;

        [Tooltip("Where the speaker's portrait appears. Large: a big standing portrait beside the box (visual novel).")]
        public PortraitPlacement portrait = PortraitPlacement.Left;

        [Tooltip("Where the speaker's name appears: inside above the line, or on the box's top edge.")]
        public NamePlacement name = NamePlacement.Inside;

        [Tooltip("Alignment of the line.")]
        public DialogueTextAlignment lineAlignment = DialogueTextAlignment.Left;

        [Tooltip("Off: only the name and line are shown, without the theme's panel, outlined so they read over the game (subtitles).")]
        public bool showPanel = true;

        /// <summary>True when layouts are off (the prefab's own arrangement is kept).</summary>
        public bool IsManual => preset == LayoutPreset.Manual;

        /// <summary>A text key of all settings, to notice changes.</summary>
        public string Key => $"{preset}|{boxPosition}|{boxWidth}|{boxHeight}|{choices}|{portrait}|{name}|{lineAlignment}|{showPanel}";

        /// <summary>The settings as Core layout options.</summary>
        public DialogueLayoutOptions ToOptions() => new()
        {
            Box = boxPosition, Width = boxWidth, Height = boxHeight, Choices = choices, Portrait = portrait, Name = name, Alignment = lineAlignment,
            ShowPanel = showPanel,
        };

        /// <summary>Selects a preset and fills in its settings (Custom and Manual keep the current settings).</summary>
        public void UsePreset(LayoutPreset value)
        {
            preset = value;
            if (value == LayoutPreset.Custom || value == LayoutPreset.Manual) return;
            var options = DialogueLayoutOptions.For(value);
            boxPosition = options.Box;
            boxWidth = options.Width;
            boxHeight = options.Height;
            choices = options.Choices;
            portrait = options.Portrait;
            name = options.Name;
            lineAlignment = options.Alignment;
            showPanel = options.ShowPanel;
        }

        /// <summary>Sets the preset to the one these settings match, or Custom (Manual is kept).</summary>
        public void UpdatePresetFromSettings()
        {
            if (IsManual) return;
            preset = ToOptions().MatchingPreset();
        }
    }
}
