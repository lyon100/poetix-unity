#if UNITY_EDITOR
#nullable enable
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Poetix.UI;
using Poetix.UI.Themes;
using Object = UnityEngine.Object;

namespace Poetix.Editor
{
    /// <summary>
    /// Custom Inspector for <see cref="DialogueBox"/>. Shows the handful of settings most projects change,
    /// a setup health check, and groups everything else into collapsed sections.
    /// </summary>
    [CustomEditor(typeof(DialogueBox), true)]
    [CanEditMultipleObjects]
    public class DialogueBoxEditor : UnityEditor.Editor
    {
        private readonly struct ThemePreset
        {
            public readonly string AssetName;
            public readonly string MenuPath;
            public readonly Func<DialogueTheme> Factory;

            public ThemePreset(string assetName, string menuPath, Func<DialogueTheme> factory)
            {
                AssetName = assetName;
                MenuPath = menuPath;
                Factory = factory;
            }
        }

        // Legacy presets are color-only variants kept so existing scenes keep working; they are slated for removal.
        private static readonly ThemePreset[] Presets =
        {
            new("ModernMinimal", "Modern Minimal", DialogueTheme.CreateModernMinimal),
            new("FantasyParchment", "Fantasy Parchment", DialogueTheme.CreateFantasyParchment),
            new("HighContrast", "High Contrast", DialogueTheme.CreateHighContrast),
            new("Retro8Bit", "Legacy/Retro 8-Bit", DialogueTheme.CreateRetro8Bit),
            new("CyberGold", "Legacy/Cyber Gold", DialogueTheme.CreateCyberGold),
            new("CleanMinimalWhite", "Legacy/Clean Minimal White", DialogueTheme.CreateMinimalWhite),
        };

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
            "dialogueRunner", "activeTheme", "characterDatabase", "typingSpeed", "useTypewriter", "enableFastForward"
        };

        private const string ReferencesTitle = "UI References";
        private const string DebuggingTitle = "Debugging";

        private static readonly Section[] Sections =
        {
            new("Playback", "playTypewriterAudio", "blipCharacterFrequency", "usePunctuationPauses", "commaPauseMultiplier",
                "sentencePauseMultiplier", "useUnscaledTime", "fastForwardLineDelay", "fastForwardKey"),
            new("Input & Choices", "enableClickToAdvance", "enableKeyboardShortcuts", "autoFocusFirstChoice",
                "allowSpaceToSubmitChoice", "requireNavigationBeforeSubmit", "choiceInputDelay", "choiceNumberFormat"),
            new("Characters", "characterProfiles"),
            new("Audio", "audioConfig"),
            new("Events", "onDialogueOpened", "onDialogueClosed"),
            new(DebuggingTitle, "showDebugInfo"),
            new(ReferencesTitle, "dialoguePanel", "speakerNameText", "dialogueBodyText", "portraitImage",
                "continueIndicator", "continueButton", "choicesContainer", "choiceButtonPrefab"),
        };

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

        private void OnEnable()
        {
            _knownProperties.UnionWith(MainProperties);
            foreach (var section in Sections) _knownProperties.UnionWith(section.Properties);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawRunnerField();
            DrawThemeRow();
            DrawProperty("characterDatabase");

            EditorGUILayout.Space(4);
            var typingSpeed = serializedObject.FindProperty("typingSpeed");
            if (typingSpeed != null)
            {
                EditorGUILayout.Slider(typingSpeed, 0f, 0.1f,
                    new GUIContent("Typing Speed", "Seconds per character. Lower is faster; 0 shows each line instantly."));
            }
            DrawProperty("useTypewriter");
            DrawProperty("enableFastForward", "Allow Fast Forward");

            EditorGUILayout.Space(8);
            if (targets.Length == 1)
            {
                DrawHealthCheck((DialogueBox)target);
                DrawLayoutSource((DialogueBox)target);
            }

            EditorGUILayout.Space(6);
            foreach (var section in Sections)
            {
                DrawSection(section.Title, section.Properties);
            }
            DrawExtraProperties();

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawProperty(string name, string? label = null)
        {
            var prop = serializedObject.FindProperty(name);
            if (prop == null) return;
            if (label == null) EditorGUILayout.PropertyField(prop, true);
            else EditorGUILayout.PropertyField(prop, new GUIContent(label, prop.tooltip), true);
        }

        /// <summary>
        /// The built-in Dialogue Box carries its own runner, shown just above in the Inspector, so the field is only
        /// drawn when this box uses a runner elsewhere (or none).
        /// </summary>
        private void DrawRunnerField()
        {
            var prop = serializedObject.FindProperty("dialogueRunner");
            if (prop == null) return;
            if (!prop.hasMultipleDifferentValues && prop.objectReferenceValue is DialogueRunner runner &&
                runner.gameObject == ((Component)target).gameObject)
            {
                return;
            }
            EditorGUILayout.PropertyField(prop);
        }

        private void DrawThemeRow()
        {
            var themeProp = serializedObject.FindProperty("activeTheme");
            if (themeProp == null) return;

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(themeProp, new GUIContent("Theme", themeProp.tooltip));
            if (EditorGUILayout.DropdownButton(new GUIContent("Presets"), FocusType.Passive, GUILayout.Width(70)))
            {
                var menu = new GenericMenu();
                foreach (var preset in Presets)
                {
                    var captured = preset;
                    menu.AddItem(new GUIContent(captured.MenuPath), false, () => ApplyPreset(captured));
                }
                menu.ShowAsContext();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSection(string title, string[] properties)
        {
            string key = $"Poetix.DialogueBox.{title}";
            bool expanded = SessionState.GetBool(key, false);
            bool newExpanded = EditorGUILayout.Foldout(expanded, title, true, EditorStyles.foldoutHeader);
            if (newExpanded != expanded) SessionState.SetBool(key, newExpanded);
            if (!newExpanded) return;

            EditorGUI.indentLevel++;
            foreach (string name in properties)
            {
                DrawProperty(name);
            }
            if (title == DebuggingTitle) DrawDebugMenuToggle();
            EditorGUI.indentLevel--;
            EditorGUILayout.Space(4);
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
                bool has = ((Component)targetObj).GetComponent<DeveloperDebugHUD>() != null;
                allHaveMenu &= has;
                anyHasMenu |= has;
            }

            EditorGUI.showMixedValue = anyHasMenu && !allHaveMenu;
            EditorGUI.BeginChangeCheck();
            bool enable = EditorGUILayout.Toggle(new GUIContent("Developer Debug Menu",
                "In-game panel (F1 or ~) for inspecting variables, history, and jumping between beats. " +
                "Only active in the Editor and Development builds."), allHaveMenu);
            EditorGUI.showMixedValue = false;
            if (!EditorGUI.EndChangeCheck()) return;

            foreach (var targetObj in targets)
            {
                var ui = (DialogueBox)targetObj;
                var existing = ui.GetComponent<DeveloperDebugHUD>();
                if (enable && existing == null)
                {
                    var hud = Undo.AddComponent<DeveloperDebugHUD>(ui.gameObject);
                    var hudSo = new SerializedObject(hud);
                    hudSo.FindProperty("dialogueUI").objectReferenceValue = ui;
                    hudSo.FindProperty("dialogueRunner").objectReferenceValue =
                        serializedObject.FindProperty("dialogueRunner")?.objectReferenceValue;
                    hudSo.ApplyModifiedProperties();
                }
                else if (!enable && existing != null)
                {
                    Undo.DestroyObjectImmediate(existing);
                }
            }
            serializedObject.ApplyModifiedProperties();
            GUIUtility.ExitGUI();
        }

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
        /// A Dialogue Runner on its own object (e.g. a "DialogueManager" from an older setup) competes with the one in
        /// this Dialogue Box: triggers may pick it, and it has no dialogue box of its own.
        /// </summary>
        private static void DrawStandaloneRunnerCheck(DialogueBox ui)
        {
            if (Application.isPlaying || EditorUtility.IsPersistent(ui)) return;
            var ownRunner = ui.GetComponent<DialogueRunner>();
            if (ownRunner == null) return;

            var standalone = DialogueBoxCreator.FindStandaloneRunners();
            if (standalone.Count == 0) return;

            string names = string.Join(", ", standalone.ConvertAll(r => $"'{r.name}'"));
            EditorGUILayout.HelpBox($"{names} has its own Dialogue Runner, but this Dialogue Box already includes one. " +
                                    "Remove it so triggers use this one. Its story is moved here if this box has none.",
                MessageType.Warning);
            if (GUILayout.Button("Remove " + (standalone.Count == 1 ? standalone[0].name : "Other Runners")))
            {
                DialogueBoxCreator.RemoveStandaloneRunners(ownRunner, standalone);
                GUIUtility.ExitGUI();
            }
        }

        private void DrawHealthCheck(DialogueBox ui)
        {
            var problems = new List<string>();

            if (serializedObject.FindProperty("dialogueRunner")?.objectReferenceValue == null && FindRunnerInScene() == null)
            {
                problems.Add("No Dialogue Runner found. Use GameObject > Poetix > Dialogue Box, which includes one.");
            }

            DrawStandaloneRunnerCheck(ui);

            var duplicate = FindOtherDialogueBoxOnSameRunner(ui);
            if (duplicate != null)
            {
                problems.Add($"'{duplicate.name}' is another dialogue box using the same Dialogue Runner, so every line " +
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
                problems.Add("The theme is not saved as an asset and will be lost when the scene reloads. Pick it again from Presets.");
            }

            bool tmpReady = TmpEssentials.IsInstalled;
            if (!tmpReady)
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

            if (problems.Count == 0)
            {
                if (tmpReady) EditorGUILayout.HelpBox("✓ Dialogue Box is set up correctly.", MessageType.Info);
            }
            else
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
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/DialogueBox.prefab");

            // Scene objects cannot be stored in a prefab asset, so the runner link is restored on the instance afterwards.
            var uiSo = new SerializedObject(ui);
            var runner = uiSo.FindProperty("dialogueRunner").objectReferenceValue;

            // Saving a prefab instance as a new asset creates a variant of the built-in prefab and links the instance to it.
            var variant = PrefabUtility.SaveAsPrefabAssetAndConnect(ui.gameObject, path, InteractionMode.UserAction);
            if (variant == null)
            {
                EditorUtility.DisplayDialog("Poetix", $"Could not create an editable copy at {path}.", "OK");
                return;
            }

            uiSo = new SerializedObject(ui);
            uiSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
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

            var runnerProp = serializedObject.FindProperty("dialogueRunner");
            if (runnerProp != null && runnerProp.objectReferenceValue == null)
            {
                var runner = ui.GetComponent<DialogueRunner>();
                if (runner == null) runner = FindRunnerInScene();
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

        private static DialogueBox? FindOtherDialogueBoxOnSameRunner(DialogueBox ui)
        {
            if (!IsLive(ui)) return null;
            var runner = new SerializedObject(ui).FindProperty("dialogueRunner")?.objectReferenceValue ?? FindRunnerInScene();
            if (runner == null) return null;

#if UNITY_2023_1_OR_NEWER
            var all = Object.FindObjectsByType<DialogueBox>(FindObjectsSortMode.None);
#else
            var all = Object.FindObjectsOfType<DialogueBox>();
#endif
            foreach (var other in all)
            {
                if (other == ui || !IsLive(other) || other.gameObject.scene != ui.gameObject.scene) continue;
                // An unassigned runner field resolves to the scene's runner at play time.
                var otherRunner = new SerializedObject(other).FindProperty("dialogueRunner")?.objectReferenceValue ?? FindRunnerInScene();
                if (otherRunner == runner) return other;
            }
            return null;
        }

        // isActiveAndEnabled is not reliable in edit mode for components that do not run in the editor.
        private static bool IsLive(Behaviour behaviour) => behaviour.enabled && behaviour.gameObject.activeInHierarchy;

        private static DialogueRunner? FindRunnerInScene()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindAnyObjectByType<DialogueRunner>();
#else
            return Object.FindObjectOfType<DialogueRunner>();
#endif
        }

        private void ApplyPreset(ThemePreset preset)
        {
            var theme = DialogueBoxCreator.GetOrCreateThemePresetAsset(preset.AssetName, preset.Factory);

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
                Undo.RecordObjects(arr, $"Apply Theme Preset {preset.AssetName}");
            }

            foreach (var targetObj in targets)
            {
                if (targetObj is DialogueBox ui)
                {
                    ui.ActiveTheme = theme;
                    EditorUtility.SetDirty(ui);
                    EditorUtility.SetDirty(ui.gameObject);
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
