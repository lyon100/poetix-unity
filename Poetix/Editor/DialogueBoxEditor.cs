#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using PoetixSDK.Core.Layout;
using PoetixSDK.UI;
using PoetixSDK.UI.Themes;
using Object = UnityEngine.Object;

namespace PoetixSDK.Editor
{
    /// <summary>
    /// Custom Inspector for <see cref="DialogueBox"/>. Shows the handful of settings most projects change,
    /// a setup health check, and groups everything else into collapsed sections.
    /// </summary>
    [CustomEditor(typeof(DialogueBox), true)]
    [CanEditMultipleObjects]
    public class DialogueBoxEditor : UnityEditor.Editor
    {
        private sealed class Section
        {
            public readonly string Title;
            public readonly string[] Properties;

            public Section(string title, params string[] properties)
            {
                Title = title;
                Properties = properties;
            }
        }

        private static readonly string[] MainProperties =
        {
            "dialogueManager", "activeTheme"
        };

        private const string LayoutTitle = "Layout";
        private const string ReferencesTitle = "UI References";
        private const string DebuggingTitle = "Debugging";
        private const string EventsTitle = "Events";
        private const string AdvancedTitle = "Advanced";
        private const string InputTitle = "Input & Choices";
        private const string PacingTitle = "Text & Pacing";
        private const string AudioTitle = "Audio";

        // Events, Debugging and Advanced also show the settings of the Dialogue Manager on the same object.
        private static readonly Section[] Sections =
        {
            // Drawn by DrawLayoutSection: the preset, the settings and the Arrange Pieces by Hand toggle.
            new(LayoutTitle, "layout"),
            // Drawn by DrawPacingSection: how lines appear and move on, each setting under the feature it belongs to.
            new(PacingTitle, "useTypewriter", "typingSpeed", "pauseAfterCommas", "pauseAfterSentences", "autoAdvance",
                "autoAdvanceDelay", "autoAdvancePerCharacter", "enableFastForward", "fastForwardLineDelay"),
            // Drawn by DrawInputSection; listed so they are not repeated under Additional Settings.
            new(InputTitle, "advanceWithSpace", "advanceWithEnter", "advanceWithE", "enableClickToAdvance", "advanceWithGamepad",
                "fastForwardWithCtrl", "fastForwardWithTab", "fastForwardWithGamepad", "chooseWithNumberKeys", "navigateWithArrows",
                "navigateWithWS", "navigateWithGamepad", "pickWithEnter", "pickWithSpace", "pickWithGamepad", "autoFocusFirstChoice",
                "choiceInputDelay", "lockedChoices", "advanceAction", "fastForwardAction", "navigateAction", "pickAction"),
            // Drawn by DrawAudioSection. Sound clips come from the theme; the box keeps the volume, output and typing sound.
            new(AudioTitle, "audioConfig", "playTypingSound", "typingSoundEvery"),
            new(EventsTitle),
            new(DebuggingTitle, "showFailedConditions"),
            new(AdvancedTitle, "pauseWithGameTime"),
            // The objects the script drives; already connected in the built-in box, so last and collapsed.
            new(ReferencesTitle, "dialoguePanel", "speakerNameText", "dialogueBodyText", "portraitImage",
                "continueIndicator", "continueButton", "choicesContainer", "choiceButtonPrefab"),
        };

        // The presets offered in the menu; Custom is shown only while the settings match no preset, and Manual is the
        // Arrange Pieces by Hand toggle.
        private static readonly LayoutPreset[] MenuPresets =
        {
            LayoutPreset.Classic, LayoutPreset.SideChoices, LayoutPreset.Storybook, LayoutPreset.JRPG, LayoutPreset.VisualNovel,
            LayoutPreset.Subtitles,
        };

        private static readonly (string Property, string Label)[] LayoutSettings =
        {
            ("boxPosition", "Box Position"),
            ("boxWidth", "Box Width"),
            ("boxHeight", "Box Height"),
            ("choices", "Choices"),
            ("portrait", "Portrait"),
            ("name", "Speaker Name"),
            ("lineAlignment", "Line Alignment"),
        };

        private static readonly GUIContent[] RevealOptions = { new("Typewriter"), new("Instant") };

        // Child object names used by the canvas creator, used to reconnect missing references.
        private static readonly (string Property, string ObjectName, Type? Component)[] RepairTargets =
        {
            ("dialoguePanel", "DialoguePanel", null),
            ("speakerNameText", "SpeakerName", typeof(TMP_Text)),
            ("dialogueBodyText", "DialogueBody", typeof(TMP_Text)),
            ("portraitImage", "PortraitImage", typeof(Image)),
            ("continueIndicator", "ContinueIndicator", null),
            ("choicesContainer", "ChoicesContainer", typeof(Transform)),
        };

        private static readonly string[] RequiredReferences =
        {
            "dialoguePanel", "speakerNameText", "dialogueBodyText", "choicesContainer", "choiceButtonPrefab"
        };

        private readonly HashSet<string> _knownProperties = new() { "m_Script" };
        private string? _repairMessage;

        // The Dialogue Manager on the same object (the built-in Dialogue Box has one); its settings are drawn here
        // because the manager component itself is hidden.
        private SerializedObject? _managerSo;

        // Characters of the current story, cached by payload so the JSON is not parsed on every repaint.
        private string? _charactersPayload;
        private List<PoetixSDK.Core.Character> _characters = new();

        private Texture2D? _preview;
        private string? _previewKey;
        private DialogueTheme? _previewTheme;

        private void OnDisable()
        {
            if (_preview != null) DestroyImmediate(_preview);
        }

        /// <summary>A small preview of this box with its theme and layout (sample name, line and choices).</summary>
        private void DrawBoxPreview(DialogueBox box)
        {
            const string key = "Poetix.DialogueBox.Preview";
            bool expanded = SessionState.GetBool(key, false);
            bool newExpanded = EditorGUILayout.Foldout(expanded, "Preview", true);
            if (newExpanded != expanded) SessionState.SetBool(key, newExpanded);
            if (!newExpanded) return;

            // Rendered only in the Layout event: its height sets the row's, which must stay the same until the Repaint.
            if (Event.current.type == EventType.Layout)
            {
                var theme = box.EffectiveTheme;
                string previewKey = box.Layout.Key;
                if (_preview == null || previewKey != _previewKey || theme != _previewTheme)
                {
                    _previewKey = previewKey;
                    _previewTheme = theme;
                    if (_preview != null) DestroyImmediate(_preview);
                    _preview = DialogueThemePreview.Render(theme, 960, 540, null, null, box.Layout, cropToBox: true);
                }
            }

            float width = EditorGUIUtility.currentViewWidth - 30f;
            float shape = _preview != null ? (float)_preview.height / _preview.width : 9f / 16f;
            var rect = GUILayoutUtility.GetRect(width, width * shape);
            if (Event.current.type == EventType.Repaint && _preview != null) GUI.DrawTexture(rect, _preview, ScaleMode.ScaleToFit);
        }

        private void OnEnable()
        {
            _knownProperties.UnionWith(MainProperties);
            foreach (var section in Sections) _knownProperties.UnionWith(section.Properties);
            DialogueManagerGUI.RefreshStoryPaths();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DialogueManagerGUI.WidenLabels();
            var manager = targets.Length == 1 ? ((Component)target).GetComponent<DialogueManager>() : null;
            if (manager == null) _managerSo = null;
            else
            {
                if (_managerSo == null || _managerSo.targetObject != manager) _managerSo = new SerializedObject(manager);
                _managerSo.Update();
            }

            if (_managerSo != null)
            {
                DialogueManagerGUI.DrawStoryRow(_managerSo);
                DialogueManagerGUI.DrawPlayOnStart(_managerSo);
                EditorGUILayout.Space(4);
            }
            else
            {
                DrawProperty("dialogueManager");
            }

            DrawThemeRow();
            if (manager != null) DrawCharacters(manager);

            EditorGUILayout.Space(8);
            if (targets.Length == 1)
            {
                if (_managerSo != null) DialogueManagerGUI.DrawStoryCheck(_managerSo);
                DrawHealthCheck((DialogueBox)target);
                DrawLayoutSource((DialogueBox)target);
                DrawBoxPreview((DialogueBox)target);
            }

            EditorGUILayout.Space(6);
            foreach (var section in Sections)
            {
                DrawSection(section.Title, section.Properties);
            }
            DrawExtraProperties();

            serializedObject.ApplyModifiedProperties();
            _managerSo?.ApplyModifiedProperties();
            DialogueManagerGUI.ResetLabels();
        }

        private static string? AdvancedLabel(string name) => name == "pauseWithGameTime" ? "Pause With Game Time" : null;

        /// <summary>True when the toggle is on, or differs between the selected boxes.</summary>
        private static bool IsOn(SerializedProperty? toggle) => toggle != null && (toggle.boolValue || toggle.hasMultipleDifferentValues);

        /// <summary>
        /// How lines appear and move on: Text Reveal with its speed and punctuation pauses, then Auto Advance and
        /// Fast Forward, each with its settings indented under it and shown only while it is on.
        /// </summary>
        private void DrawPacingSection()
        {
            var useTypewriter = serializedObject.FindProperty("useTypewriter");
            if (useTypewriter != null)
            {
                EditorGUI.showMixedValue = useTypewriter.hasMultipleDifferentValues;
                EditorGUI.BeginChangeCheck();
                int choice = EditorGUILayout.Popup(new GUIContent("Text Reveal", "Typewriter reveals each line letter by letter. Instant shows it in full."),
                    useTypewriter.boolValue ? 0 : 1, RevealOptions);
                if (EditorGUI.EndChangeCheck()) useTypewriter.boolValue = choice == 0;
                EditorGUI.showMixedValue = false;

                if (IsOn(useTypewriter))
                {
                    EditorGUI.indentLevel++;
                    var typingSpeed = serializedObject.FindProperty("typingSpeed");
                    if (typingSpeed != null)
                    {
                        EditorGUILayout.Slider(typingSpeed, 0.005f, 0.1f, new GUIContent("Speed", "Seconds per letter. Lower is faster."));
                    }
                    DrawProperty("pauseAfterCommas", "Pause After Commas");
                    DrawProperty("pauseAfterSentences", "Pause After Sentences");
                    EditorGUI.indentLevel--;
                }
            }

            EditorGUILayout.Space(2);
            var autoAdvance = serializedObject.FindProperty("autoAdvance");
            DrawProperty("autoAdvance", "Auto Advance");
            if (IsOn(autoAdvance))
            {
                EditorGUI.indentLevel++;
                DrawProperty("autoAdvanceDelay", "Wait After Line");
                DrawProperty("autoAdvancePerCharacter", "+ Per Letter");
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space(2);
            var fastForward = serializedObject.FindProperty("enableFastForward");
            DrawProperty("enableFastForward", "Fast Forward");
            if (IsOn(fastForward))
            {
                EditorGUI.indentLevel++;
                DrawProperty("fastForwardLineDelay", "Time per Line");
                EditorGUI.indentLevel--;
            }
        }

        /// <summary>
        /// The box's sound settings. The clips (and each one's volume) are in the theme, so this has the overall
        /// volume, the mixer output and how often the typing sound plays.
        /// </summary>
        private void DrawAudioSection()
        {
            var theme = targets.Length == 1 ? ((DialogueBox)target).EffectiveTheme : null;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Sounds come from the theme.", EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUI.DisabledScope(theme == null))
            {
                if (GUILayout.Button(new GUIContent("Open Theme", "Select the theme to see or change its sounds."), EditorStyles.miniButton,
                        GUILayout.Width(90f)) && theme != null)
                {
                    Selection.activeObject = theme;
                    EditorGUIUtility.PingObject(theme);
                }
            }
            EditorGUILayout.EndHorizontal();

            var volume = serializedObject.FindProperty("audioConfig.volume");
            if (volume != null) EditorGUILayout.PropertyField(volume, new GUIContent("Volume", volume.tooltip));
            var output = serializedObject.FindProperty("audioConfig.output");
            if (output != null) EditorGUILayout.PropertyField(output, new GUIContent("Output", output.tooltip));

            // The typing sound plays only with the typewriter.
            if (!IsOn(serializedObject.FindProperty("useTypewriter"))) return;
            var playTypingSound = serializedObject.FindProperty("playTypingSound");
            DrawProperty("playTypingSound", "Typing Sound");
            if (IsOn(playTypingSound))
            {
                EditorGUI.indentLevel++;
                DrawProperty("typingSoundEvery", "Every N Letters");
                if (theme != null && theme.typingSound == null)
                {
                    EditorGUILayout.LabelField("This theme has no typing sound.", EditorStyles.wordWrappedMiniLabel);
                }
                EditorGUI.indentLevel--;
            }
        }

        /// <summary>
        /// One line summarising the story's portraits. Portraits are set on the story asset (they belong to its
        /// characters), so this links there instead of editing them here.
        /// </summary>
        private void DrawCharacters(DialogueManager manager)
        {
            var story = manager.StoryAsset;
            if (story == null) return;

            if (!ReferenceEquals(_charactersPayload, story.JsonPayload))
            {
                _charactersPayload = story.JsonPayload;
                try
                {
                    _characters = PoetixSDK.Core.JsonParser.ParseStory(story.JsonPayload).Characters ?? new List<PoetixSDK.Core.Character>();
                }
                catch (Exception)
                {
                    _characters = new List<PoetixSDK.Core.Character>();
                }
            }
            if (_characters.Count == 0) return;

            int withPortrait = 0;
            foreach (var character in _characters)
            {
                if (character != null && story.GetPortrait(character.Id) != null) withPortrait++;
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("Characters", "Character images come from the Poetix app and update when the story does."));
            EditorGUILayout.LabelField($"{withPortrait} of {_characters.Count} with portraits", GUILayout.MinWidth(60));
            if (GUILayout.Button(new GUIContent("View", "Select the story to see its characters."), EditorStyles.miniButton, GUILayout.Width(40)))
            {
                Selection.activeObject = story;
                EditorGUIUtility.PingObject(story);
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawProperty(string name, string? label = null)
        {
            var prop = serializedObject.FindProperty(name);
            if (prop == null) return;
            if (label == null) EditorGUILayout.PropertyField(prop, true);
            else EditorGUILayout.PropertyField(prop, new GUIContent(label, prop.tooltip), true);
        }

        private void DrawThemeRow()
        {
            var themeProp = serializedObject.FindProperty("activeTheme");
            if (themeProp == null) return;
            var current = themeProp.hasMultipleDifferentValues ? null : themeProp.objectReferenceValue as DialogueTheme;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(new GUIContent("Theme", "The look and feel of the dialogue box: fonts, panel, choice buttons, motion and sounds."));
            string label = themeProp.hasMultipleDifferentValues ? "-" : current != null ? ThemeLabel(current) : NoThemeLabel();
            if (EditorGUILayout.DropdownButton(new GUIContent(label), FocusType.Keyboard))
            {
                ShowThemeMenu(current);
            }

            if (current != null && targets.Length == 1)
            {
                bool builtIn = DialogueThemeBuilder.IsBuiltIn(current);
                var buttonContent = builtIn
                    ? new GUIContent("Customize", "Make your own copy of this theme to edit, and use it here.")
                    : new GUIContent("Edit", "Select the theme asset to edit it.");
                if (GUILayout.Button(buttonContent, EditorStyles.miniButton, GUILayout.Width(72)))
                {
                    if (builtIn)
                    {
                        var copy = DialogueThemeBuilder.CreateEditableCopy(current);
                        if (copy != null)
                        {
                            SetTheme(copy);
                            Selection.activeObject = copy;
                        }
                    }
                    else
                    {
                        Selection.activeObject = current;
                    }
                    GUIUtility.ExitGUI();
                }
            }
            EditorGUILayout.EndHorizontal();
            DrawSuggestedLayout(current);
        }

        /// <summary>When the theme is designed for another layout, offers to switch to it.</summary>
        private void DrawSuggestedLayout(DialogueTheme? theme)
        {
            if (theme == null || targets.Length != 1) return;
            var preset = serializedObject.FindProperty("layout.preset");
            // Not offered while the pieces are arranged by hand (using it would move them).
            if (preset == null || preset.enumValueIndex == (int)theme.suggestedLayout || preset.enumValueIndex == (int)LayoutPreset.Manual) return;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel(" ");
            EditorGUILayout.LabelField($"Designed for the {ObjectNames.NicifyVariableName(theme.suggestedLayout.ToString())} layout.",
                EditorStyles.wordWrappedMiniLabel);
            if (GUILayout.Button("Use It", EditorStyles.miniButton, GUILayout.Width(72)))
            {
                var suggested = theme.suggestedLayout;
                SetLayout("Use Layout " + ObjectNames.NicifyVariableName(suggested.ToString()), box => box.ApplyLayout(suggested));
            }
            EditorGUILayout.EndHorizontal();
        }

        // A missing theme (e.g. a deleted asset) falls back to the built-in default; only "None" chosen on purpose shows none.
        private string NoThemeLabel()
        {
            if (serializedObject.FindProperty("noTheme")?.boolValue ?? true) return "None";
            var fallback = serializedObject.FindProperty("fallbackTheme")?.objectReferenceValue as DialogueTheme;
            return fallback != null ? ThemeLabel(fallback) + " (theme missing)" : "None";
        }

        private static string ThemeLabel(DialogueTheme theme) =>
            string.IsNullOrWhiteSpace(theme.themeName) ? theme.name : theme.themeName;

        private void ShowThemeMenu(DialogueTheme? current)
        {
            var menu = new GenericMenu();
            foreach (var theme in DialogueThemeBuilder.LoadBuiltInThemes())
            {
                var captured = theme;
                menu.AddItem(new GUIContent(ThemeLabel(theme)), theme == current, () => SetTheme(captured));
            }

            var own = new List<DialogueTheme>();
            foreach (string guid in AssetDatabase.FindAssets("t:DialogueTheme"))
            {
                var theme = AssetDatabase.LoadAssetAtPath<DialogueTheme>(AssetDatabase.GUIDToAssetPath(guid));
                if (theme != null && !DialogueThemeBuilder.IsBuiltIn(theme)) own.Add(theme);
            }
            if (own.Count > 0)
            {
                menu.AddSeparator(string.Empty);
                foreach (var theme in own)
                {
                    var captured = theme;
                    menu.AddItem(new GUIContent("Your Themes/" + ThemeLabel(theme)), theme == current, () => SetTheme(captured));
                }
            }

            menu.AddSeparator(string.Empty);
            bool mixed = serializedObject.FindProperty("activeTheme").hasMultipleDifferentValues;
            menu.AddItem(new GUIContent("None"), current == null && !mixed, () => SetTheme(null));
            menu.ShowAsContext();
        }

        /// <summary>"Events", with the number of connected listeners when there are any.</summary>
        private string EventsLabel()
        {
            if (targets.Length != 1) return EventsTitle;
            int count = _managerSo != null ? DialogueManagerGUI.CountEventListeners((DialogueManager)_managerSo.targetObject) : 0;
            return count > 0 ? $"{EventsTitle} ({count})" : EventsTitle;
        }

        private void DrawSection(string title, string[] properties)
        {
            string key = $"Poetix.DialogueBox.{title}";
            string label = title == EventsTitle ? EventsLabel() : title;
            bool expanded = SessionState.GetBool(key, title == PacingTitle);
            bool newExpanded = EditorGUILayout.Foldout(expanded, label, true, EditorStyles.foldoutHeader);
            if (newExpanded != expanded) SessionState.SetBool(key, newExpanded);
            if (!newExpanded) return;

            EditorGUI.indentLevel++;
            if (title == EventsTitle)
            {
                EditorGUILayout.LabelField(DialogueManagerGUI.EventsHelp, EditorStyles.wordWrappedMiniLabel);
            }
            if (title == ReferencesTitle)
            {
                EditorGUILayout.LabelField("The objects this script fills in: where the name and line are written, where choices " +
                                           "go, and so on. The built-in dialogue box connects them already; they only matter after " +
                                           "changing an editable copy (Repair References reconnects them). Choice Button Prefab " +
                                           "can be replaced with your own button.", EditorStyles.wordWrappedMiniLabel);
            }
            if (title == InputTitle)
            {
                DrawInputSection();
            }
            else if (title == LayoutTitle)
            {
                DrawLayoutSection();
            }
            else if (title == PacingTitle)
            {
                DrawPacingSection();
            }
            else if (title == AudioTitle)
            {
                DrawAudioSection();
            }
            else
            {
                foreach (string name in properties) DrawProperty(name, title == AdvancedTitle ? AdvancedLabel(name) : null);
            }
            if (_managerSo != null)
            {
                if (title == EventsTitle) DialogueManagerGUI.DrawEventFields(_managerSo);
                if (title == DebuggingTitle) DialogueManagerGUI.DrawDebuggingFields(_managerSo);
                if (title == AdvancedTitle) DialogueManagerGUI.DrawAdvancedFields(_managerSo);
            }
            if (title == DebuggingTitle) DrawDebugMenuToggle();
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
        }

        /// <summary>
        /// The layout preset and its settings, and the Arrange Pieces by Hand toggle (the Manual preset), which turns the
        /// layout off so pieces moved by hand stay where they are.
        /// </summary>
        private void DrawLayoutSection()
        {
            var preset = serializedObject.FindProperty("layout.preset");
            if (preset == null) return;
            bool mixed = preset.hasMultipleDifferentValues;
            bool byHand = !mixed && preset.enumValueIndex == (int)LayoutPreset.Manual;

            if (!byHand)
            {
                var current = (LayoutPreset)preset.enumValueIndex;
                var options = new List<LayoutPreset>(MenuPresets);
                if (current == LayoutPreset.Custom) options.Add(LayoutPreset.Custom);
                var labels = options.ConvertAll(p => new GUIContent(ObjectNames.NicifyVariableName(p.ToString()))).ToArray();
                EditorGUI.showMixedValue = mixed;
                EditorGUI.BeginChangeCheck();
                int chosen = EditorGUILayout.Popup(new GUIContent("Preset", preset.tooltip), options.IndexOf(current), labels);
                EditorGUI.showMixedValue = false;
                if (EditorGUI.EndChangeCheck() && chosen >= 0 && options[chosen] != LayoutPreset.Custom)
                {
                    SetLayout("Use Layout " + labels[chosen].text, box => box.ApplyLayout(options[chosen]));
                }

                foreach (var (property, label) in LayoutSettings)
                {
                    var prop = serializedObject.FindProperty("layout." + property);
                    if (prop != null) EditorGUILayout.PropertyField(prop, new GUIContent(label, prop.tooltip));
                }
            }

            EditorGUI.showMixedValue = mixed;
            EditorGUI.BeginChangeCheck();
            bool newByHand = EditorGUILayout.Toggle(new GUIContent("Arrange Pieces by Hand",
                "Turns the layout off: pieces you move in the Scene view (or in an editable copy of the prefab) stay where you put " +
                "them. The theme still styles them."), byHand);
            EditorGUI.showMixedValue = false;
            if (EditorGUI.EndChangeCheck())
            {
                if (newByHand) SetLayout("Arrange Pieces by Hand", box => box.ApplyLayout(LayoutPreset.Manual));
                else SetLayout("Use Layout Settings", box =>
                {
                    // Back to the layout settings kept from before (the matching preset, or Custom).
                    box.Layout.preset = LayoutPreset.Custom;
                    box.Layout.UpdatePresetFromSettings();
                    box.RefreshLayout();
                });
            }
            if (byHand)
            {
                EditorGUILayout.HelpBox("The layout no longer moves the pieces: drag them in the Scene view (or in your editable " +
                                        "copy of the prefab). Turning this off puts them back where the layout settings say.",
                    MessageType.None);
            }
        }

        // Changes the layout of every selected box with undo, then shows it with the theme.
        private void SetLayout(string undoName, Action<DialogueBox> change)
        {
            serializedObject.ApplyModifiedProperties();
            foreach (var targetObj in targets)
            {
                if (!(targetObj is DialogueBox box)) continue;
                var record = new HashSet<Object>();
                CollectObjectsToRecord(box, record);
                var arr = new Object[record.Count];
                record.CopyTo(arr);
                Undo.RecordObjects(arr, undoName);
                change(box);
                box.RefreshThemePreview();
            }
            serializedObject.Update();
            _previewKey = null;
        }

        /// <summary>
        /// Which keys advance, fast-forward and pick choices, as a row of toggles per action, followed by the choice
        /// settings that apply to the keys turned on.
        /// </summary>
        private void DrawInputSection()
        {
            bool hasAdvanceAction = HasObjectReference("advanceAction");
            bool hasFastForwardAction = HasObjectReference("fastForwardAction");
            bool hasNavigateAction = HasObjectReference("navigateAction");
            bool hasPickAction = HasObjectReference("pickAction");

            DrawToggleRow("Advance", "Keys that show the next line, or the rest of the line being typed.",
                ("advanceWithSpace", "Space", hasAdvanceAction),
                ("advanceWithEnter", "Enter", hasAdvanceAction),
                ("advanceWithE", "E", hasAdvanceAction),
                ("enableClickToAdvance", "Click / Tap", false),
                ("advanceWithGamepad", "Gamepad A", hasAdvanceAction));

            bool fastForwardOn = serializedObject.FindProperty("enableFastForward")?.boolValue ?? true;
            using (new EditorGUI.DisabledScope(!fastForwardOn))
            {
                DrawToggleRow("Fast Forward", fastForwardOn ? "Keys to hold to skip through lines." : "Turn on Allow Fast Forward to use these.",
                    ("fastForwardWithCtrl", "Ctrl", hasFastForwardAction),
                    ("fastForwardWithTab", "Tab", hasFastForwardAction),
                    ("fastForwardWithGamepad", "Gamepad RB", hasFastForwardAction));
            }

            DrawToggleRow("Move Highlight",
                "Keys that move the highlight up and down between choices. Turn off the keys your game uses to move the player.",
                ("navigateWithArrows", "Arrows ↑↓", hasNavigateAction),
                ("navigateWithWS", "W / S", hasNavigateAction),
                ("navigateWithGamepad", "Gamepad", hasNavigateAction));

            DrawToggleRow("Pick Choice",
                "Keys that pick a choice. Enter, Space and Gamepad A pick the highlighted choice; number keys pick a choice by its " +
                "number. Clicking a choice always works.",
                ("pickWithEnter", "Enter", hasPickAction),
                ("pickWithSpace", "Space", hasPickAction),
                ("pickWithGamepad", "Gamepad A", hasPickAction),
                ("chooseWithNumberKeys", "Number Keys 1–9", false));

            // Highlighting matters only while some key moves the highlight or picks the highlighted choice.
            if (hasNavigateAction || hasPickAction || hasAdvanceAction ||
                AnyOn("navigateWithArrows", "navigateWithWS", "navigateWithGamepad", "pickWithEnter", "pickWithSpace", "pickWithGamepad"))
            {
                DrawProperty("autoFocusFirstChoice", "Highlight First Choice");
            }
            DrawProperty("choiceInputDelay", "Choice Input Delay");
            DrawProperty("lockedChoices", "Locked Choices");

            // Only present when the project uses the Input System.
            if (serializedObject.FindProperty("advanceAction") == null) return;
            const string actionsKey = "Poetix.DialogueBox.CustomInputActions";
            bool expanded = SessionState.GetBool(actionsKey, hasAdvanceAction || hasFastForwardAction || hasNavigateAction || hasPickAction);
            bool newExpanded = EditorGUILayout.Foldout(expanded, new GUIContent("Custom Input Actions",
                "Optional Input System actions for full rebinding. An assigned action replaces that row's keys (Click / Tap and the " +
                "number keys always stay). The Dialogue Box " +
                "switches assigned actions on when it starts; after that, switching their action map off also turns these keys off."), true);
            if (newExpanded != expanded) SessionState.SetBool(actionsKey, newExpanded);
            if (!newExpanded) return;
            EditorGUI.indentLevel++;
            DrawProperty("advanceAction", "Advance");
            DrawProperty("fastForwardAction", "Fast Forward");
            DrawProperty("navigateAction", "Move Highlight");
            DrawProperty("pickAction", "Pick Choice");
            EditorGUI.indentLevel--;
        }

        private bool AnyOn(params string[] names)
        {
            foreach (string name in names)
            {
                var prop = serializedObject.FindProperty(name);
                if (prop == null || prop.boolValue || prop.hasMultipleDifferentValues) return true;
            }
            return false;
        }

        private bool HasObjectReference(string name)
        {
            var prop = serializedObject.FindProperty(name);
            return prop != null && (prop.objectReferenceValue != null || prop.hasMultipleDifferentValues);
        }

        /// <summary>A label followed by compact toggles that wrap onto further lines when the Inspector is narrow.</summary>
        private void DrawToggleRow(string label, string tooltip, params (string Property, string Text, bool Disabled)[] toggles)
        {
            const float spacing = 8f;
            var rect = EditorGUILayout.GetControlRect();
            var area = EditorGUI.PrefixLabel(rect, new GUIContent(label, tooltip));
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            float left = area.x;
            float x = left;
            foreach (var (propertyName, text, disabled) in toggles)
            {
                var prop = serializedObject.FindProperty(propertyName);
                if (prop == null) continue;
                var content = new GUIContent(text, prop.tooltip);
                float width = EditorStyles.toggle.CalcSize(content).x;
                if (x > left && x + width > area.xMax)
                {
                    area = EditorGUILayout.GetControlRect();
                    area.xMin = left;
                    x = left;
                }

                var toggleRect = new Rect(x, area.y, width, area.height);
                using (new EditorGUI.DisabledScope(disabled))
                {
                    EditorGUI.BeginProperty(toggleRect, content, prop);
                    EditorGUI.showMixedValue = prop.hasMultipleDifferentValues;
                    EditorGUI.BeginChangeCheck();
                    bool value = EditorGUI.ToggleLeft(toggleRect, content, prop.boolValue);
                    if (EditorGUI.EndChangeCheck()) prop.boolValue = value;
                    EditorGUI.showMixedValue = false;
                    EditorGUI.EndProperty();
                }
                x += width + spacing;
            }

            EditorGUI.indentLevel = indent;
        }

        /// <summary>
        /// The in-game debug menu is a separate component; this toggle adds or removes it so both debug
        /// features are switched from the same place.
        /// </summary>
        private void DrawDebugMenuToggle()
        {
            bool allHaveMenu = true;
            bool anyHasMenu = false;
            foreach (var targetObj in targets)
            {
                bool has = ((Component)targetObj).GetComponent<PoetixDebugMenu>() != null;
                allHaveMenu &= has;
                anyHasMenu |= has;
            }

            EditorGUI.showMixedValue = anyHasMenu && !allHaveMenu;
            EditorGUI.BeginChangeCheck();
            bool enable = EditorGUILayout.Toggle(new GUIContent("Debug Menu",
                "In-game menu for editing variables, jumping between beats and reading a log of what the story did. Works in the " +
                "Editor and Development builds, and in release builds with Also in Release Builds."), allHaveMenu);
            EditorGUI.showMixedValue = false;
            if (EditorGUI.EndChangeCheck())
            {
                foreach (var targetObj in targets)
                {
                    var ui = (DialogueBox)targetObj;
                    var existing = ui.GetComponent<PoetixDebugMenu>();
                    if (enable && existing == null)
                    {
                        var menu = Undo.AddComponent<PoetixDebugMenu>(ui.gameObject);
                        // Hidden like the Dialogue Manager: its settings are drawn here.
                        menu.hideFlags |= HideFlags.HideInInspector;
                        var menuSo = new SerializedObject(menu);
                        menuSo.FindProperty("dialogueManager").objectReferenceValue =
                            serializedObject.FindProperty("dialogueManager")?.objectReferenceValue;
                        menuSo.ApplyModifiedProperties();
                    }
                    else if (!enable && existing != null)
                    {
                        Undo.DestroyObjectImmediate(existing);
                    }
                }
                serializedObject.ApplyModifiedProperties();
                GUIUtility.ExitGUI();
            }

            if (allHaveMenu) DrawDebugMenuSettings();
        }

        /// <summary>The Debug Menu's own settings, under its toggle (the component itself is hidden on a Dialogue Box).</summary>
        private void DrawDebugMenuSettings()
        {
            var menus = new Object[targets.Length];
            for (int i = 0; i < targets.Length; i++) menus[i] = ((Component)targets[i]).GetComponent<PoetixDebugMenu>();
            if (_debugMenuSo == null || _debugMenuSo.targetObjects.Length != menus.Length || _debugMenuSo.targetObject != menus[0])
            {
                _debugMenuSo = new SerializedObject(menus);
            }

            _debugMenuSo.Update();
            EditorGUI.indentLevel++;
            PoetixDebugMenuEditor.DrawSettings(_debugMenuSo);
            EditorGUI.indentLevel--;
            _debugMenuSo.ApplyModifiedProperties();
        }

        private SerializedObject? _debugMenuSo;

        /// <summary>Draws serialized fields added by subclasses so they are never hidden by the grouped layout.</summary>
        private void DrawExtraProperties()
        {
            var extras = new List<string>();
            var iterator = serializedObject.GetIterator();
            for (bool enter = true; iterator.NextVisible(enter); enter = false)
            {
                if (!_knownProperties.Contains(iterator.name)) extras.Add(iterator.name);
            }
            if (extras.Count > 0) DrawSection("Additional Settings", extras.ToArray());
        }

        /// <summary>
        /// A Dialogue Manager on its own object (e.g. a "DialogueManager" from an older setup) competes with the one in
        /// this Dialogue Box: triggers may pick it, and it has no dialogue box of its own.
        /// </summary>
        private static void DrawStandaloneManagerCheck(DialogueBox ui)
        {
            if (Application.isPlaying || EditorUtility.IsPersistent(ui)) return;
            var ownManager = ui.GetComponent<DialogueManager>();
            if (ownManager == null) return;

            var standalone = DialogueBoxCreator.FindStandaloneManagers();
            if (standalone.Count == 0) return;

            string names = string.Join(", ", standalone.ConvertAll(r => $"'{r.name}'"));
            EditorGUILayout.HelpBox($"{names} has its own Dialogue Manager, but this Dialogue Box already includes one. " +
                                    "Remove it so triggers use this one. Its story is moved here if this box has none.",
                MessageType.Warning);
            if (GUILayout.Button("Remove " + (standalone.Count == 1 ? standalone[0].name : "Other Managers")))
            {
                DialogueBoxCreator.RemoveStandaloneManagers(ownManager, standalone);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawHealthCheck(DialogueBox ui)
        {
            var problems = new List<string>();

            if (serializedObject.FindProperty("dialogueManager")?.objectReferenceValue == null && FindManagerInScene() == null)
            {
                problems.Add("No Dialogue Manager found. Use GameObject > Poetix > Dialogue Box, which includes one.");
            }

            DrawStandaloneManagerCheck(ui);

            var duplicate = FindOtherDialogueBoxOnSameManager(ui);
            if (duplicate != null)
            {
                problems.Add($"'{duplicate.name}' is another dialogue box using the same Dialogue Manager, so every line " +
                             "would appear twice. Remove or disable one of them.");
            }

            foreach (string name in RequiredReferences)
            {
                var prop = serializedObject.FindProperty(name);
                if (prop != null && prop.objectReferenceValue == null)
                {
                    problems.Add($"{prop.displayName} is not connected.");
                }
            }

            if (serializedObject.FindProperty("choiceButtonPrefab")?.objectReferenceValue is GameObject choicePrefab &&
                choicePrefab.GetComponent<DialogueChoiceButton>() == null)
            {
                problems.Add("Choice Button Prefab has no Dialogue Choice Button component, so choices will not work.");
            }

            var theme = serializedObject.FindProperty("activeTheme")?.objectReferenceValue;
            if (theme != null && !EditorUtility.IsPersistent(theme))
            {
                problems.Add("The theme is not saved as an asset and will be lost when the scene reloads. Pick it again from the Theme menu.");
            }

            if (!TmpEssentials.IsInstalled)
            {
                EditorGUILayout.HelpBox("TextMesh Pro Essential Resources are missing, so the dialogue box cannot show any text.",
                    MessageType.Error);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                {
                    if (GUILayout.Button(EditorApplication.isPlaying ? "Import TMP Essentials (exit Play Mode first)" : "Import TMP Essentials"))
                    {
                        TmpEssentials.ImportIfMissing();
                    }
                }
            }

            if (problems.Count > 0)
            {
                EditorGUILayout.HelpBox(string.Join("\n", problems), MessageType.Warning);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Repair References"))
                {
                    _repairMessage = RepairReferences(ui);
                }
                if (GUILayout.Button("Show References"))
                {
                    SessionState.SetBool($"Poetix.DialogueBox.{ReferencesTitle}", true);
                }
                EditorGUILayout.EndHorizontal();
            }

            if (!string.IsNullOrEmpty(_repairMessage))
            {
                EditorGUILayout.HelpBox(_repairMessage, MessageType.None);
            }
        }

        /// <summary>
        /// When this dialogue box is linked directly to the built-in package prefab, offers to save it as the user's
        /// own prefab variant so the layout can be edited without touching package files.
        /// </summary>
        private void DrawLayoutSource(DialogueBox ui)
        {
            if (Application.isPlaying || EditorUtility.IsPersistent(ui)) return;
            if (PrefabUtility.GetOutermostPrefabInstanceRoot(ui.gameObject) != ui.gameObject) return;
            var source = PrefabUtility.GetCorrespondingObjectFromSource(ui.gameObject);
            if (!DialoguePrefabBuilder.IsBuiltInPrefab(source)) return;

            EditorGUILayout.Space(2);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField("Uses the built-in Poetix layout. To move, resize or restyle its parts, " +
                                       "create an editable copy first. Package updates still reach the copy.", EditorStyles.wordWrappedMiniLabel);
            if (GUILayout.Button("Create Editable Copy"))
            {
                CreateEditableCopy(ui);
                GUIUtility.ExitGUI();
            }
            EditorGUILayout.EndVertical();
        }

        private static void CreateEditableCopy(DialogueBox ui)
        {
            const string folder = "Assets/Poetix/UI";
            if (!AssetDatabase.IsValidFolder("Assets/Poetix")) AssetDatabase.CreateFolder("Assets", "Poetix");
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Poetix", "UI");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/PoetixDialogueBox.prefab");

            // Scene objects cannot be stored in a prefab asset, so the runner link is restored on the instance afterwards.
            var uiSo = new SerializedObject(ui);
            var runner = uiSo.FindProperty("dialogueManager").objectReferenceValue;

            // Saving a prefab instance as a new asset creates a variant of the built-in prefab and links the instance to it.
            var variant = PrefabUtility.SaveAsPrefabAssetAndConnect(ui.gameObject, path, InteractionMode.UserAction);
            if (variant == null)
            {
                EditorUtility.DisplayDialog("Poetix", $"Could not create an editable copy at {path}.", "OK");
                return;
            }

            uiSo = new SerializedObject(ui);
            uiSo.FindProperty("dialogueManager").objectReferenceValue = runner;
            uiSo.ApplyModifiedProperties();

            EditorGUIUtility.PingObject(variant);
            Debug.Log($"[Poetix] Created an editable Dialogue Box at {path}. Double-click it to edit the layout.", variant);
        }

        /// <summary>Reconnects missing references to child objects with the standard names. Returns a summary.</summary>
        private string RepairReferences(DialogueBox ui)
        {
            var children = ui.GetComponentsInChildren<Transform>(true);
            var fixedNames = new List<string>();
            var missingNames = new List<string>();

            foreach (var (property, objectName, component) in RepairTargets)
            {
                var prop = serializedObject.FindProperty(property);
                if (prop == null || prop.objectReferenceValue != null) continue;

                var match = Array.Find(children, t => t.name == objectName);
                Object? value = match == null ? null : component == null ? match.gameObject : match.GetComponent(component);
                if (value != null)
                {
                    prop.objectReferenceValue = value;
                    fixedNames.Add(prop.displayName);
                }
                else
                {
                    missingNames.Add($"{prop.displayName} (no child named '{objectName}')");
                }
            }

            var runnerProp = serializedObject.FindProperty("dialogueManager");
            if (runnerProp != null && runnerProp.objectReferenceValue == null)
            {
                var runner = ui.GetComponent<DialogueManager>();
                if (runner == null) runner = FindManagerInScene();
                if (runner != null)
                {
                    runnerProp.objectReferenceValue = runner;
                    fixedNames.Add(runnerProp.displayName);
                }
            }

            serializedObject.ApplyModifiedProperties();

            var choicePrefab = serializedObject.FindProperty("choiceButtonPrefab");
            if (choicePrefab != null && choicePrefab.objectReferenceValue == null)
            {
                missingNames.Add("Choice Button Prefab (assign it by hand)");
            }

            string message = fixedNames.Count > 0 ? "Connected: " + string.Join(", ", fixedNames) + "." : "Nothing could be connected automatically.";
            if (missingNames.Count > 0) message += "\nStill missing: " + string.Join(", ", missingNames) + ".";
            return message;
        }

        private static DialogueBox? FindOtherDialogueBoxOnSameManager(DialogueBox ui)
        {
            if (!IsLive(ui)) return null;
            var runner = new SerializedObject(ui).FindProperty("dialogueManager")?.objectReferenceValue ?? FindManagerInScene();
            if (runner == null) return null;

#if UNITY_6000_6_OR_NEWER
            var all = Object.FindObjectsByType<DialogueBox>();
#elif UNITY_2023_1_OR_NEWER
            var all = Object.FindObjectsByType<DialogueBox>(FindObjectsSortMode.None);
#else
            var all = Object.FindObjectsOfType<DialogueBox>();
#endif
            foreach (var other in all)
            {
                if (other == ui || !IsLive(other) || other.gameObject.scene != ui.gameObject.scene) continue;
                // An unassigned runner field resolves to the scene's runner at play time.
                var otherManager = new SerializedObject(other).FindProperty("dialogueManager")?.objectReferenceValue ?? FindManagerInScene();
                if (otherManager == runner) return other;
            }
            return null;
        }

        // isActiveAndEnabled is not reliable in edit mode for components that do not run in the editor.
        private static bool IsLive(Behaviour behaviour) => behaviour.enabled && behaviour.gameObject.activeInHierarchy;

        private static DialogueManager? FindManagerInScene()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<DialogueManager>();
#else
            return Object.FindObjectOfType<DialogueManager>();
#endif
        }

        private void SetTheme(DialogueTheme? theme)
        {
            // Record targeted components for clean Undo without capturing dynamic TextMeshPro submesh GameObjects
            var objectsToRecord = new HashSet<Object>();
            foreach (var targetObj in targets)
            {
                if (targetObj is DialogueBox ui)
                {
                    CollectObjectsToRecord(ui, objectsToRecord);
                }
            }

            if (objectsToRecord.Count > 0)
            {
                var arr = new Object[objectsToRecord.Count];
                objectsToRecord.CopyTo(arr);
                Undo.RecordObjects(arr, theme != null ? "Use Theme " + ThemeLabel(theme) : "Remove Theme");
            }

            foreach (var targetObj in targets)
            {
                if (targetObj is DialogueBox ui)
                {
                    ui.ActiveTheme = theme;
                    foreach (var obj in ui.Parts.StyledObjects())
                    {
                        if (obj != null && PrefabUtility.IsPartOfPrefabInstance(obj)) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                    }
                    if (PrefabUtility.IsPartOfPrefabInstance(ui)) PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
                    EditorUtility.SetDirty(ui);
                    if (!Application.isPlaying && ui.gameObject.scene.IsValid())
                    {
                        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
                    }
                }
            }
        }

        private static void CollectObjectsToRecord(DialogueBox ui, HashSet<Object> set)
        {
            if (ui == null) return;
            set.Add(ui);

            foreach (var obj in ui.Parts.StyledObjects()) set.Add(obj);

            var graphics = ui.GetComponentsInChildren<Graphic>(true);
            foreach (var graphic in graphics)
            {
                if (graphic == null) continue;
                // Exclude internal TMP SubMeshUI components so they don't become dangling on Undo
                if (graphic.GetType().Name.IndexOf("SubMesh", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                set.Add(graphic);
            }

            var selectables = ui.GetComponentsInChildren<Selectable>(true);
            foreach (var selectable in selectables)
            {
                if (selectable != null) set.Add(selectable);
            }
            // The choice button prefab is not recorded: themes style spawned choice instances, never the prefab.
        }
    }
}
#endif
