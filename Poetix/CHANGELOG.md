# Changelog

All notable changes to the **Poetix SDK** (`com.poetix.sdk`) will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [Unreleased]

### Added
* **A tidier Dialogue Box Inspector.** The Transform is hidden, because the box draws over the screen wherever its object is; **Layout** is what places it. The setup check now appears only when something is wrong. **Play When Scene Starts** and **Theme** have clearer tooltips.
* **Tools > Poetix > Documentation** opens the guide that ships with the SDK. A Dialogue Manager with no Dialogue Box links to its section on building your own UI, next to **Create Dialogue Box**.
* **A tidier Dialogue Manager Inspector.** A manager from **GameObject > Poetix > Dialogue Manager** hides its Transform, setting names are no longer cut off (also on the Dialogue Box and Dialogue Starter), the **Dialogue Boxes** row shows only when one is connected, and the headings above single settings are gone. **Stop on Story Errors** and **Keep Between Scenes** have clearer tooltips, including a fix: Stop on Story Errors stops the conversation, not the game.
* **A cleaner story Inspector.** Selecting a `.poetix` file shows only the story, without Unity's Script, Asset Postprocessor and Imported Object rows. The raw JSON view is gone; the file itself opens with the Inspector's **Open** button.
* **Constants for Code, opt-in per story.** **Generate** on a story creates one constants file in `Assets/Poetix/Generated/`. It updates by itself when the story does, writes only when something changed, can be moved, and stops updating when deleted. Class names start with the story's file name and stay fixed. This replaces **Tools** and **Assets > Poetix > Generate Story Constants**. Scene constants are gone, since nothing takes a scene ID.
* **GameObject > Poetix > Dialogue Manager**: a Dialogue Manager with no Dialogue Box, for a dialogue UI of your own.
* **Audio Mixer output** (Dialogue Box > Audio > **Output**): route dialogue sounds through a mixer group, e.g. your SFX group, so the game's sound volume setting applies to them.
* **Per-sound volumes in the theme.** Each sound (open, close, next line, choice highlight, choice pick, typing) has a volume slider next to its clip in the theme's Sounds section. They start at the volumes the box used before, so the built-in themes sound the same.
* **`Poetix`: one place for game code.** `Poetix.Play("Beat")`, `Stop()`, `IsPlaying`, `Started` / `Ended`; `GetVar` / `SetVar`; `BlockInput` / `UnblockInput`; `History` and `HistoryAdded`; `SaveState` / `LoadState` / `ResetState`. It talks to the scene's Dialogue Manager, so no reference or `Instance` is needed, and works the same with the built-in Dialogue Box and with your own UI.
* **Your own dialogue UI without a base class.** Subscribe to `Poetix.LineReady` and `Poetix.ChoicesReady`, and call `Poetix.Continue()` and `Poetix.Choose(choice)` (or `Choose(index)`). Poetix still checks conditions, applies results and picks the next line. `CurrentLine` and `CurrentChoices` let a UI turned on mid-conversation catch up. A call in the frame the line or choices appeared is ignored, so one key press handled by two scripts answers only once.
* `DialogueManager.OnChoicesReady` and `DialogueManager.CurrentChoices`.
* **`Poetix.WatchVar`**: `Poetix.WatchVar<int>("Gold", (before, after) => …, callNow: true)` calls you whenever a variable changes, however it changed: the story, `SetVar`, `LoadState`, `ResetState`, or a new scene's Dialogue Manager starting from other values. It stops by itself when the object it belongs to is destroyed (pass `owner: this` if the callback uses local variables), or when its handle is disposed. An exception in a callback is logged and does not stop the story.
* `SimLine.SpeakerName`: the speaking character's name, ready to show (empty for a line with no character; never the character's ID).
* Play-mode tests in `Tests/PlayMode` (the built-in box, a custom UI, `WatchVar`, `BlockInput`, and choice keys and actions with simulated keyboards, gamepads and mice), run in Unity 2021.3 (Input System and old Input Manager) and 6.6. Add `"testables": ["com.poetix.sdk"]` to a project's manifest to run them.
* **Layouts** (Dialogue Box > Layout): presets **Classic**, **Side Choices**, **Storybook**, **JRPG**, **Visual Novel** and **Subtitles**, and settings for box position, width and height, where choices go (above the box, side list, inside the box in place of the line, center of the screen), where the portrait goes (left, right, none, or a large standing portrait in front of the box for visual novels), where the speaker's name goes (inside, or on the box's edge at the left or centered) and line alignment. **Arrange Pieces by Hand** (`LayoutPreset.Manual`) turns the layout off so pieces moved by hand stay put. Layouts make room for the theme: the line starts below the name plate as the theme draws it, choices keep clear of a name (even a tilted one) on the box's top edge and of their own drop shadows, and the portrait shrinks to fit a short box. Layouts are computed in Core (`DialogueLayoutCalculator`) and applied to the one built-in prefab, so every theme works with every layout. From code: `ApplyLayout(preset)`, `Layout` + `RefreshLayout()`.
* **More theme details.** Choice numbers as a prefix or in a **badge**, in Arabic or **Roman** numerals, with their own colors; the highlight marker **before** the text, **after** it, or on **both ends**; a sprite for locked choices; a bold (or other font style) and tilted highlighted choice; one **background behind the whole choice list**. A **decoration** next to the name plate; tilted name plate and portrait; a portrait **overlay** (brackets, an arch border) and **backdrop** (a color or pattern); **corner ornaments** on the panel; hard **drop shadows** on the panel, name plate, portrait and choices. The continue prompt can show a **label** ("CONTINUE", with its own color), the **key** that continues ("SPACE", from the Advance keys or the Advance action), and a round **button** behind its symbol; only the symbol moves with the prompt animation. Images can be **tiled** (patterns). Themes also set the marker's color, the number's format (e.g. "{0}." for "I."), the badge size, the continue symbol's size, and can hide numbers (**None**; number keys still work). Numbers (prefix or badge) only show while **Number Keys** are on. Everything is off unless a theme uses it, and switching themes removes it. The built-in prefabs have the new parts (`DialogueBoxParts` lists their names), and `DialogueThemePreview.Render` can show the line without choices.
* Themes name the layout they are designed for (**Suggested Layout**); the Dialogue Box shows a **Use It** button when it uses another one. The Dialogue Box Inspector has a **Preview** of its theme and layout.
* **Six built-in themes with real art, fonts and sounds** (`Runtime/UI/Themes/BuiltIn`): **Modern Minimal** (the default for new dialogue boxes), **Fantasy Parchment** (wooden frame with rivets, ribbon banner, arched portrait, Roman numerals, wax seal), **Retro Pixel** (rounded pixel boxes, one box for all choices), **Sci-Fi HUD** (new), **Comic Pop** (new) and **High Contrast**. Each has its own fonts (Inter; Cinzel and Alegreya; Pixelify Sans; Chakra Petch and IBM Plex Sans; Bangers and Archivo; Atkinson Hyperlegible), panel and choice art, name plate, portrait frame, continue prompt, background dimmer, animations and sounds. Fonts are SIL OFL, Kenney art and sounds are CC0; see `Third Party Notices.md`. High Contrast keeps all text at 7:1 contrast or better.
* **Theme V2.** `DialogueTheme` now covers text styles per role (font, material preset, color, size, spacing, style), a panel and a second panel layer, content padding, a name plate that grows with the name, the portrait frame and mask shape, choice states with sprites and text colors, a highlight marker and lock icon, the continue prompt and its animation, a background dimmer, open/close animations and choice stagger, and sounds. The parts of a layout a theme styles are found by name (`DialogueBoxParts`), so custom layouts keep working with every theme. See `THEMING.md`.
* **Style Library** (`Runtime/UI/Themes/BuiltIn/Library`): extra white, tintable panels (sharp, soft, outline, double border, cut corners, pixel bevel), name plates, portrait shapes, choice markers, continue prompts, background dimmers (vignette, letterbox) and sounds for every slot, including "voice" typing sounds. The theme Inspector has a **Show Style Library** button.
* **Themes use font files.** A text style's **Font File** takes a `.ttf`/`.otf`; the TextMesh Pro font asset is made in memory (`ThemeFonts`), so no font asset needs to be created and nothing is saved when text is shown. A TextMesh Pro font asset can still be used (**Font**).
* **A missing theme falls back to Modern Minimal.** When a theme asset is deleted, dialogue boxes in open scenes switch to Modern Minimal, and boxes elsewhere use it when loaded (`DialogueBox.EffectiveTheme`). Only **None** chosen on purpose shows no theme.
* **Theme menu and Customize** on the Dialogue Box: pick any built-in or project theme; **Customize** copies a built-in theme to `Assets/Poetix/Themes/` and uses the copy. Built-in themes are read-only.
* **Theme Inspector** with a live preview (long name, long line, four choices with one locked, a sample portrait) and grouped sections. Editing a theme updates the dialogue boxes using it in the Scene view.
* **Player settings:** `DialogueBox.TextScale` (0.75 to 2) and `DialogueBox.ReduceMotion`, applied to every dialogue box immediately, for games to offer in their options menu.
* **Locked Choices** (Input & Choices): show choices whose condition is not met as Hidden (default), Greyed Out, or Greyed Out With Lock. The failed condition stays debug-only.
* Lines without a portrait hide the portrait frame and give its space to the name and line.
* **Auto Advance** (Dialogue Box > Text & Pacing). Each line moves on by itself once it has finished typing and been shown for **Wait After Line** (default 1 s) plus **Per Letter** (default 0.05 s per letter). Choices still wait for the player, an Advance key still moves on right away, and the wait pauses while dialogue input is blocked. `dialogueBox.autoAdvance` turns it on from code, e.g. for a cutscene.
* `ChoiceDisplayBuilder` (Core): which choices a dialogue view shows and their number hints, for custom dialogue UIs. QUICKSTART has a complete custom UI example.
* **Key toggles in the Dialogue Box's Input & Choices section.** One row per action (Advance: Space, Enter, E, Click / Tap, Gamepad A; Fast Forward: Ctrl, Tab, Gamepad RB; Choices: Number Keys 1–9, Keyboard / Gamepad Navigation), with the choice settings below that apply to the keys turned on. **E no longer advances by default**, because the Dialogue Trigger starts conversations with E. Projects using the Input System can assign **Custom Input Actions** (Advance, Fast Forward) that replace a row's keys. The Dialogue Trigger gets the same toggles for its interact keys (E, Enter, Gamepad A) and an optional Interact action. Replaces `fastForwardKey` and the trigger's `interactKey` / `secondaryInteractKey`; `enableKeyboardShortcuts` is now `chooseWithNumberKeys`.
* **Choice Input Delay applies to every way of picking a choice.** Before, a mouse click or Unity's Event System pressing the highlighted button skipped the delay, so a player skipping lines could pick a choice by accident. A press rejected by the delay no longer leaves the choice button unusable.
* **`DialogueInput`: one place that decides when dialogue ignores the player's keys and clicks.** The Dialogue Box and Dialogue Trigger now ignore input while the player types in any UI text field (TextMesh Pro or legacy), not only in the Debug Menu. Game code can block dialogue input with `DialogueInput.Block(owner)` / `Unblock(owner)`, for example while a pause menu is open. The Dialogue Box and Dialogue Trigger no longer reference `DeveloperDebugHUD`; the Debug Menu registers itself instead.
* **Poetix icon.** The Dialogue Box, Dialogue Manager and Dialogue Trigger components and `.poetix` story files show the Poetix badge (Inspector headers, Add Component, Project window), and Hierarchy rows of objects with a Dialogue Box, Dialogue Trigger or Dialogue Manager show it at the right edge. The art lives in `Editor/Icons` (editor only, never in builds).
* **One object per scene.** **Tools > Poetix > Create Dialogue Box** (also right-click in the Hierarchy: **Poetix > Dialogue Box**) adds a linked instance of the built-in `PoetixDialogueBox` prefab (shown under that name in the Hierarchy, so it is clearly the Poetix one), which holds both the Dialogue Manager and the dialogue UI. No separate `DialogueManager` and no `EventSystem` are created: the Dialogue Box creates an EventSystem at play time when the scene has none (as a child, so it follows the box between scenes, and switched off whenever the scene has its own). The built-in `PoetixDialogueBox` and `ChoiceButton` prefabs ship in `Runtime/UI/Prefabs`; the project-wide search for a `ChoiceButton` prefab is gone.
* Creating a Dialogue Box in a scene that already has a standalone Dialogue Manager (e.g. an older `DialogueManager`) offers to remove it and moves its story into the box. The `DialogueBox` Inspector shows the same warning with a **Remove** button.
* **Save as My Prefab** (Dialogue Box Inspector > Layout) saves the dialogue box as a prefab variant in `Assets/Poetix/UI/`, for using the changed box in several scenes or rearranging and removing its parts. It still receives package updates. Moving, resizing and restyling parts works in the scene without it.
* **TextMesh Pro Essential Resources are handled in the editor.** Creating a Dialogue Box imports them when missing, and the `DialogueBox` setup check shows an **Import TMP Essentials** button. Before, a new project only found out in Play Mode, where TMP's importer cannot run, and the dialogue box showed no text.
* `DialoguePrefabBuilder` generates the built-in prefabs from code (**Tools > Poetix > Developer > Rebuild Built-in UI Prefabs**, for SDK maintainers).
* `DialogueBox` Inspector redesigned: a short main view (manager, theme, characters, typing speed), a setup check with **Repair References**, and collapsed sections for everything else.
* **Character portraits come from the app, automatically.** When a story is added or updated, its characters' images are downloaded into `Assets/Poetix/Portraits/<story>/` and assigned, with no button to press. The app is the source: a changed image replaces the file (keeping settings changed on it), and a removed image or character is removed. The story's **Characters** list shows them read-only, with **Try Again** if a download failed. Images that aren't PNG or JPEG are converted when the app's image host allows it. `StoryAsset.GetPortrait(characterId)` reads one from code, `DialogueBox.SetPortraitResolver` shows another at play time, and the Dialogue Box shows them automatically.
* `DialogueBox.ShowFailedConditions` and a **Developer Debug Menu** toggle in the Inspector's Debugging section.
* `DialogueBox` and its Inspector warn when two dialogue boxes are connected to the same Dialogue Manager.
* **`DialogueManager` Inspector redesigned.** The main view shows the story, **Play When Scene Starts** (with **Start From**, shown only while it is ticked), and the dialogue boxes connected to the runner, with a warning and a **Create Dialogue Box** button when there are none. Events (with a count of connected listeners), Debugging and Advanced settings are in collapsed sections. A **Choose** menu lists every story in the project, and adding a runner to a project with a single story assigns it automatically.
* The beat dropdown names the beat **Root Beat** will play (e.g. `★ Root Beat (Intro)`), warns when a story has several starting points, and shows an error when it has none.
* `DialogueManager.IsStrict`.
* **`DialogueState`**: `IsActive`, `Started` and `Ended` tell game code whether a conversation is playing, from anywhere and with any dialogue UI, so each game decides what to pause (movement, its own interact key, the HUD). Poetix never pauses the game itself.
* **Dialogue Starter: Start On.** **Manually (call Play)** for games with their own interaction system, **When the player enters**, or **Interact key in range**. The Inspector shows only the settings the chosen mode uses. `Play()` (for UnityEvents, UI buttons and Timeline signals) and `TryPlay()` start the conversation from code. **Play Once** (with `HasPlayed`) starts it only the first time.
* The Dialogue Starter's **Interact Key** is a dropdown (E, F, Enter, Space) with **Also Gamepad A**; the **Interact Action** still replaces both.
* The Dialogue Starter Inspector explains the setup mistakes that make it silently do nothing: no trigger collider (with **Add Sphere Trigger (3D)** / **Add Circle Trigger (2D)**), a solid collider instead of a trigger, a missing player tag or no object with it, no Rigidbody on either object, and 2D and 3D colliders mixed. It also warns when the scene has no Dialogue Box or no story.
* **GameObject > Poetix > Dialogue Area** (Hierarchy right-click menu): an invisible trigger box that plays a conversation once, the first time the player walks in.

### Removed
* **Cloud Sync** (the window and the story's sync section). It only fetched a raw link, and the Poetix app has no such endpoint. Export a `.poetix` file from the app and add it to your project.
* **API cleanup: obsolete and duplicate members.**
  * `DialogueBox.IsDialogueOpen`, `OnAnyDialogueOpened` and `OnAnyDialogueClosed`: use `DialogueState.IsActive`, `Started` and `Ended`, which also work with custom dialogue UIs.
  * `DialogueBox.showLockedChoicesInDebug` and `DialogueBox.DebugMode`: use `ShowFailedConditions`.
  * `DebugModeResolver.ShouldShowLockedChoices` and `ShouldShowLockedChoiceReasons` (Core): nothing used them. The Dialogue Box's **Locked Choices** and **Show Failed Conditions** decide this.
  * `DialogueManager.logDiagnosticsToConsole`: errors and warnings are always logged; subscribe to `OnDiagnostic` for custom handling.
  * `SimulatorOptions.AllowEmptyNextBeatIdToEndStory`: a choice with no target beat always ends the path.
  * `StartingBeatSelector`, `IStartingBeatProvider`, `StartingBeatResolver` and the `StartDialogue(IStartingBeatProvider)` / `SceneSimulatorManager(story, provider)` overloads: pass the beat name, or use a Dialogue Starter.
  * `DialogueHistoryEntry.Speaker` (use `SpeakerName`) and `StoryAsset.GetStoryJson()` (use `JsonPayload`).
  * `DialogueViewBase` and the Dialogue Manager's view list (`DialogueViews`, `AddDialogueView`, `RemoveDialogueView`): a custom UI listens to `Poetix.LineReady` / `ChoicesReady` and calls `Poetix.Continue()` / `Choose()`.
  * `DialogueBox.StartConversation`: use `Poetix.Play(story, beat)`, and `DialogueBox.SetPortrait(sprite)` for a portrait the story does not have.
  * `DialogueBox.OnDialogueOpened` / `OnDialogueClosed`: use `Poetix.Started` / `Ended`.
  * `DialogueBox.CloseDialogue()`: use `StopDialogue()` (or `Poetix.Stop()`), which did the same.
  * **Persist Blackboard State** (`persistBlackboardState`, hidden unless turned off): story variables always carry over between conversations and scenes. For a new game, call `Poetix.ResetState()`.
  * `DialogueManager.GlobalBlackboardCache`: variables are kept per story now. `ClearGlobalBlackboardCache()` stays and clears every story's.
  * No longer public: `DialogueManager.PresentChoices` (use `OnChoicesReady`), `DialogueManager.RecordHistoryEntry` and `Resolve`, `DialogueBox.ResolveSafeIndicatorText`, `DeveloperDebugHUD.IsEditingTextField` (use `DialogueInput.IsTypingInTextField`, which includes the Debug Menu). `DialogueManager.TraceHistory` is read-only.
* The color-only theme presets **Retro 8-Bit**, **Cyber Gold** and **Clean Minimal White**, the `DialogueTheme.Create*` factories, the flat theme fields (`speakerNameColor`, `panelTintColor`, `choiceNormalColor` etc.) and `ThemeFallbackResolver` (Core). Theme assets made with the old fields need to be set up again; use **Customize** on a built-in theme. Core keeps `ThemeColor` and adds `ColorContrast` for contrast checks.
* `DialogueBoxCreator.GetOrCreateThemePresetAsset`.
* The Dialogue Box's Inspector events **On Dialogue Opened / Closed**: they fired together with the Dialogue Manager's **On Dialogue Started / Ended**, which remain (shown in the Dialogue Box's Events section). The code events `DialogueBox.OnDialogueOpened/Closed` were removed too: use `Poetix.Started` / `Ended`.
* `CharacterDatabase`, `CharacterProfile`, and the Dialogue Box's **Character Profiles** list and **Character Database** field. Portraits now live on the story (see Added). The per-character display name override (names come from the Poetix app) and per-character voice blip and pitch were dropped with them; the Dialogue Box's typewriter blip still plays.
* The Debug Menu's **Inject / Override Variable** box (each variable's card already edits its value; variables are declared in the Poetix app) its **History** tab (the Log tab shows the same lines and more) and its **Save/Settings** tab: QuickSave/QuickLoad (`DeveloperDebugHUD.QuickSave` / `QuickLoad`, the F5/F9 keys, which games often use for their own quick save), the raw save JSON, and the locked-choices toggle (still in the Dialogue Box's Debugging section). The history API (`GetHistory`, `OnHistoryEntryAdded`, History Size) is unchanged.

### Changed
* **Text & Pacing section** (was Playback) in the Dialogue Box Inspector, open by default. Text Reveal and Speed moved here from the top of the Inspector, with the punctuation pauses under them; Auto Advance and Fast Forward each show their settings under them, only while turned on. Fast Forward's line time moved next to its toggle (the keys stay in Input & Choices). Labels: **Wait After Line** and **+ Per Letter** (Auto Advance), **Time per Line** (Fast Forward).
* **Punctuation pauses are in seconds.** **Pause After Commas** (default 0.1 s) and **Pause After Sentences** (default 0.2 s) are sliders added to the letter time; 0 turns a pause off. Replaces `usePunctuationPauses`, `commaPauseMultiplier` and `sentencePauseMultiplier` (`PauseAfterCommas` / `PauseAfterSentences` in code). In Core, `TypewriterCadenceCalculator.GetPunctuationMultiplier` is now `GetPunctuationPause` (seconds), and `TypewriterCharacterTiming.Multiplier` is now `Pause`.
* **Pause With Game Time** (Advanced, off by default) replaces `useUnscaledTime` (which was on by default), with the same default behavior: dialogue keeps running while `Time.timeScale` is 0. Turn it on to freeze typing, auto-advance and fast-forward along with the game.
* **Audio section:** **Volume** (was `audioConfig.masterVolume`, now `AudioConfig.Volume`), **Output**, and **Typing Sound** with **Every N Letters** under it (was `playTypewriterAudio` / `blipCharacterFrequency`, now `PlayTypingSound` / `TypingSoundEvery`), shown only with the typewriter. A note shows when the theme has no typing sound, and **Open Theme** selects the theme to change its sounds. The Audio Source field is no longer shown (the box adds its own); set `AudioConfig.AudioSource` in code for 3D sound or effects. `DialogueAudioConfig.SetThemeClips` / `ClearThemeClips` are replaced by `UseTheme(theme)`.
* **The Dialogue Box is built on the public events.** It listens to its Dialogue Manager's `OnLineReady`, `OnChoicesReady`, `OnDialogueStarted` and `OnDialogueEnded`, and answers with `Continue()` and `SelectChoice()`: the same calls a custom UI uses. A box that connects in the middle of a conversation (e.g. in a newly loaded scene) shows the current line and choices.
* **Choose the keys that move between choices.** The **Keyboard / Gamepad Navigation** toggle is now a **Move Highlight** row: **Arrows ↑↓**, **W / S** and **Gamepad** (D-pad and left stick), so a game whose player walks with the arrows or W / S can leave those keys to the player. Only up and down move between choices; left, right and Tab no longer do. The Dialogue Box moves the highlight itself and turns off Unity's own button navigation on choices, which moved it with every arrow key and the stick whatever the settings said. Unity's Event System can no longer pick a choice with a key that is turned off. Replaces `enableChoiceNavigation` with `navigateWithArrows`, `navigateWithWS` and `navigateWithGamepad`.
* **A Pick Choice row** (Input & Choices): **Enter**, **Space** and **Gamepad A** pick the highlighted choice, each with its own toggle, and **Number Keys 1–9** pick by number. Before, Enter only picked while Arrows or W / S was on and Gamepad A only while Gamepad was on. Replaces **Space Picks a Choice** (`allowSpaceToSubmitChoice`, now `pickWithSpace`; saved values are kept) and the **Choices** row. `PickWithEnter`, `PickWithSpace` and `PickWithGamepad` in code.
* **A pick key only picks a highlighted choice.** With **Highlight First Choice** off, the first press highlights the first choice instead of picking a choice that was never highlighted. This replaces **Must Move Before Picking** (`requireNavigationBeforeSubmit`, `RequireNavigationBeforeSubmit`), which is gone.
* **Choice numbers come from the theme.** The Dialogue Box's **Number Hint Format** (`choiceNumberFormat`) is gone; the theme's **Number Style** and **Number Format** decide how numbers look, and a theme with no Number Format shows `[1]` as before.
* Clearer tooltips for **Highlight First Choice**, **Choice Input Delay**, the **Move Highlight** keys and the **Pick Choice** action, and the Input & Choices settings are no longer indented.
* **Custom Input Actions for choices:** **Move Highlight** (a Vector2 such as UI Navigate, or an axis) and **Pick Choice**, next to Advance and Fast Forward. With them assigned, all of the Dialogue Box's keys follow the game's own action maps.
* **Each story keeps its own variables.** Variables carry over between conversations and scenes per story, so a game with one story per chapter never mixes them, and switching stories (`Poetix.Play(otherStory)`) no longer copies the first story's values into the second. Before, every story shared one list. `ResetState()` (and `Poetix.ResetState()`) resets every story for a new game; `ResetBlackboard()` resets the current story only.
* **Saves hold every story and survive story edits.** `SaveState()` / `ExportStateJson()` write every story's variables, the conversation point, and a format version (`SavedGameState`, Core). `LoadState()` keeps the values that still fit a story that changed since the save (new variables start at their starting values; deleted ones, or ones whose type changed, are left out with one warning) and does not resume a conversation whose beat was deleted. Older saves made by this unreleased SDK no longer load.
* Between conversations, `GetVar` and `SetVar` read and change the current story's variables even when the last conversation played another story, or the story was re-imported since.
* **No subclassing of `DialogueBox`.** It is `sealed` and its internals are private, so they can change without breaking game code. To change what the box shows for a character, use `SetSpeakerNameResolver(id => …)` (new, e.g. "???" until the player has met someone) and `SetPortraitResolver(id => …)`; both are asked first, and returning null shows the usual name or portrait. Before, the portrait resolver was only asked when the story had no portrait.
* Empty lines (no text) are documented: the game skips them, their results still apply when the story reaches them, and the Story Viewer says so. A new conformance case (`04_empty_lines`) pins this down for the app's simulator too.
* **Settings are properties.** The Dialogue Box's and Dialogue Manager's public fields became serialized fields with properties of the same name in PascalCase (`dialogueBox.AutoAdvance`, `AdvanceWithSpace`, `NavigateWithArrows`, `LockedChoices`, `TypingSpeed`, `UseTypewriter`; `manager.StoryAsset`, `PlayOnStart`, `StrictMode`, `MaxHistoryCapacity`, …). Saved scenes and prefabs keep their values. Setting `manager.StoryAsset` clears the parsed-story cache, so `InvalidateStoryCache()` is no longer needed after it.
* **History records the choices picked and the beat.** `Poetix.History` has an entry for each choice the player picked (`DialogueHistoryEntry.IsChoice`, its text as `Text`), and every entry has a `BeatName`.
* **IDs are never shown as names.** A character with no name in the story shows no name plate (it showed its ID), and `GetCharacterName`, `TryGetCharacterName` and `DialogueHistoryEntry.SpeakerName` return an empty name instead of the ID.
* `DialogueManager.OnChoiceSelected` passes the picked `SimChoice` (was its ID), and `Poetix.ChoicePicked` is the same for game code.
* `SimLine.CharId` is now `SimLine.CharacterId`, like everywhere else.
* **`Poetix.BlockInput` also stops clicks.** Clicking the continue prompt, the dialogue panel or a choice, and the Event System pressing a highlighted choice (Enter, gamepad A), are now ignored while dialogue input is blocked. Before, only keys were.
* **Namespaces are now `PoetixSDK`, `PoetixSDK.UI`, `PoetixSDK.Core` and `PoetixSDK.Editor`** (were `Poetix`, …), so `Poetix.Play()` can be written in game code: write `using PoetixSDK;`. Assembly names (`Poetix.Runtime`, `Poetix.Editor`, `Poetix.Core`) are unchanged, and scenes and prefabs keep working. Generated story constants use `PoetixSDK.Generated`; generate them again.
* **Story Viewer speaks the Poetix app's language and shows no IDs.** Lines and choices show their conditions the way the app's tester does (`Plays if · gold >= 3`, `Available if · needs all of`) and their results (`gold +5`, `hasMap → true`); line results were not shown before. Auto beats say what Auto does, a choice with no target beat is shown in grey as a normal ending ("picking it ends this path") instead of red, empty lines show as `<empty line>`, and story text is shown as written (markup like `<b>` in a line is no longer applied). Search matches beat names, line and choice text and character names. The Scenes tab and the tab counts skip deleted beats, and searching a scene lists only the matching beats. The Characters tab shows the portrait assigned on the story and the full description, which was cut off before. The Blackboard tab shows starting values like the app (`"Mira"`, `true`, `3`). The window updates by itself when a story is re-imported or synced.
* **Story issues are shown where they are.** Problems appear under the line, choice or beat they belong to, and beats with problems are marked in the list. **Graph Health** is now **Issues**: problems grouped by beat with a **View beat** button, and a **Cleanup** list (see `StoryValidator.FindCleanup` below). The StoryAsset Inspector shows a one-line issue summary and **Open in Story Viewer** in place of **Validate Story Graph**.
* **`StoryValidator` messages name things the way the app does** (beat name, line or choice position, variable name) and no longer include IDs, e.g. "Choice 2 in 'Tavern' leads to a beat that doesn't exist." They also appear this way in import warnings and errors. The IDs are still on each diagnostic (`BeatId`, `LineId`, `ChoiceId`, `StoryVarId`).
* `StoryValidator` warns about an Auto beat with more than one choice without conditions (reaching it stops the dialogue with an error, since only one choice may pass) and about a choice with no text in a beat where the player picks.
* **`StoryValidator.FindCleanup(story)`** lists harmless content worth tidying up: variables no line or choice uses (game code may still use them), characters with no lines, and empty lines that change no variables (empty lines with results are a normal way to change variables and are not listed). It is separate from `Validate`, so imports don't log it.
* **Debug Menu snapshots.** The Blackboard tab has **Take Snapshot** / **Restore Snapshot** (back to the same variables and the same point in the conversation, for undoing changes made while testing) and **Reset Variables**. Snapshots are kept in memory for the play session. The Traces tab is now **Log**, filtered by **Lines**, **Choices** (player and automatic; player choices had no filter before) and **Variables**, with separators where conversations start and end (with the beat, e.g. "Conversation ended at Bridge"; left out under a filter when nothing in that conversation matches it) and where a snapshot is restored or variables are reset; lines with no text are no longer listed. Beat IDs show only on beats that share a name; the menu title shows the Poetix logo.
* **Saves made between conversations hold only the variables.** `ExportStateJson()` saves the beat and line only while a conversation is playing; before, a save made after a conversation ended pointed at its last line (and one made before any conversation at the starting beat), so loading it opened the dialogue box. `ImportStateJson()` of such a save restores the variables and ends any conversation that is playing. A save made during a conversation still reopens it at the saved line.
* **`ResetState()` no longer starts a conversation.** It resets the variables and ends any conversation that is playing. `ResetBlackboard()` now also resets the variables of the last or current conversation, so `GetVar` and the Debug Menu show the starting values right away.
* The Debug Menu's Story Beats tab no longer marks a beat as current after the conversation has ended.
* **Plainer trace messages** (`SimulatorTraceEvent.Message` / `Reason`), without the beat name, which stays in `BeatName`: `Kael: "Hello."`, `Skipped: "Back again?"` (reason `Condition [...] was false`), `Chose "Pay the toll" → Bridge`, `Auto → Ambush`, `Gold: 10 → 15` (reason `decrement Gold by 10, from line "..."`). Lines are logged with `{variables}` filled in, as the player sees them. Code that matched on the old wording needs updating.
* **The Debug Menu scales with the screen.** It grows on screens taller than 1080p instead of staying a fixed pixel size, and its **UI Scale** setting makes it larger still.
* **`DialogueTrigger` is now `DialogueStarter`** (**Add Component > Poetix > Dialogue Starter**), because it is first a place to say which story and beat an object starts, and only optionally a trigger. Existing components keep working (same script file ID); their settings must be set again: `triggerOnEnter` became **Start On**, `interactWithE` / `interactWithEnter` became **Interact Key**, `requiredTag` became **Player Tag**, and `onTriggerEnter` / `onTriggerExit` became **On Player Entered** / **On Player Exited**. `OnUse()` and `TriggerDialogue()` are now `Play()`.
* **Starting a conversation while one is playing does nothing.** `Poetix.Play` and `DialogueManager.StartDialogue` return `false` instead of restarting the current conversation, so pressing an interact key again mid-conversation cannot restart it. Pass `restart: true` to replace it on purpose (the Debug Menu's beat jump does).
* **One interact press starts one conversation.** With several Dialogue Starters in range, only the nearest responds. A player with several colliders stays in range until the last one leaves, and colliders that are disabled or destroyed count as leaving.
* The Dialogue Starter no longer measures distance to the player every frame when it has no collider (the **Interaction Radius** setting is gone): it needs a trigger collider, and the Inspector offers to add one.
* The Dialogue Starter's prompt also hides while another conversation is playing.
* **UI References** (the objects the Dialogue Box script fills in) moved to their own collapsed section at the bottom of the Dialogue Box Inspector, with a short explanation; the setup check's **Show References** opens it.
* The built-in dialogue box's **ChoicesContainer** is now next to the panel instead of inside it, and the prefab gained **LargePortrait** and **InlineChoices** (used by layouts).
* Fantasy Parchment and Retro Pixel no longer lift their name plates with **Name Plate Offset**; their name-on-the-edge look comes from their suggested layouts (Storybook, JRPG).
* **`DialogueBox` was split into focused parts** with no change to its settings or public methods: the typewriter, the choice list and key reading are now separate internal classes. Choice buttons are reused between choice sets instead of being created and destroyed each time.
* The typewriter is driven by the Dialogue Box's Update instead of a coroutine: typing now matches **Speed** exactly instead of being limited to one letter per frame, and it pauses (instead of stopping) while the box is disabled. Subclasses: `TypeTextRoutine`, `_isTyping`, `_typingCoroutine`, `_activeChoiceButtons` and `_activeChoiceIds` are gone; use `IsTyping`, `HasSelectableChoices`, `ResolvePortrait` and `ResolveSpeakerName`.
* **Story files use the `.poetix` extension** (was `.story`), so no other tool's importer can claim them. `.story` files are no longer imported: rename them to `.poetix` in Unity's Project window (renaming there keeps every reference to the story). The **Assets > Create > Poetix** template and the Story Viewer use `.poetix`.
* **Inspector events pass values designers can use.** `DialogueManager.onLineReady` (which passed a `SimLine` only code could read) is now **On Line Shown**, passing the line's text; `onChoiceSelected` (which passed the internal choice ID) is now **On Choice Picked**, passing the choice's text as shown. Accessors: `OnLineShownEvent`, `OnChoicePickedEvent`. Listeners connected to the old events must be reconnected. The C# events `OnLineReady(SimLine)` and `OnChoiceSelected(choiceId)` are unchanged.
* `DialogueTrigger` events renamed to match the manager: `onDialogueStart/End` → `onDialogueStarted/Ended` (saved listeners are kept), `OnDialogueStartEvent/EndEvent` → `OnDialogueStartedEvent/EndedEvent`.
* **The Dialogue Box Inspector is one component.** The built-in Dialogue Box's root object holds only a Transform, the Dialogue Manager (hidden, because the Dialogue Box Inspector shows its settings) and the Dialogue Box; the Canvas, Canvas Scaler and Graphic Raycaster moved to a child object named `Canvas`. The main view shows Story, Play When Scene Starts, Theme, **Text Reveal** (Typewriter or Instant, with the speed shown only for Typewriter), Allow Fast Forward, and a Characters line with portrait count, **Edit** and **Import**. The manager's events, Stop on Story Errors and Advanced settings appear in the Dialogue Box's Events, Debugging and Advanced sections. A Dialogue Manager on its own object keeps its full Inspector.
* **Renamed for one consistent vocabulary** (Story, Dialogue Box, Dialogue Manager, Dialogue Trigger). Scenes and assets keep working; code that uses the old names must be updated:
  * `DialogueRunner` → `DialogueManager` (and `DialogueRunnerEditor` → `DialogueManagerEditor`). Serialized fields that reference it were renamed with `FormerlySerializedAs`: `DialogueBox.dialogueRunner` → `dialogueManager`, `DeveloperDebugHUD.dialogueRunner` → `dialogueManager`, `DialogueTrigger.targetRunner` → `targetManager` (property `TargetRunner` → `TargetManager`).
  * `DialogueAsset` → `StoryAsset` (the imported `.poetix` file).
  * `StandardDialogueUI` → `DialogueBox`; `StandardDialogueUIEditor` → `DialogueBoxEditor`.
  * `DialogueCanvasCreator` → `DialogueBoxCreator`, `CreateStandardDialogueCanvas()` → `CreateDialogueBox()`. The per-theme shortcuts (`CreateFantasyParchmentCanvas()` etc.) were removed: pass a theme to `CreateDialogueBox(theme)`.
  * `DialogueImporter` → `StoryImporter`, `DialogueAssetEditor` → `StoryAssetEditor`.
  * Built-in prefabs `PoetixDialogueUI` → `PoetixDialogueBox`, `PoetixChoiceButton` → `ChoiceButton`; `DialoguePrefabBuilder.LoadBuiltInDialogueUI()` / `BuildDialogueUI()` → `LoadBuiltInDialogueBox()` / `BuildDialogueBox()`.
* **Menus simplified.** **Create Dialogue Box** is the first item in **Tools > Poetix** (it was under **Tools > Poetix > UI**). **Create Theme Preset Assets** was removed: the built-in themes ship as assets and are picked from the Dialogue Box's **Theme** menu.
* **A Dialogue Trigger with no starting beat starts from the story's root beat**, as its tooltip always said. Before, it used the runner's starting beat when one was set. `DialogueManager.StartDialogue()` with no beat now always means the root beat; the runner's `startingBeatName` is only used by **Play When Scene Starts**.
* **`playOnStart` defaults to off** for newly added runners, matching the built-in Dialogue Box. Existing scenes keep their saved value.
* **Story errors and warnings are always logged.** Subscribe to `OnDiagnostic` for custom handling.
* **`strictMode` ("Stop on Story Errors") only applies in the Unity Editor.** Builds always log the error and close the dialogue, so players never hit an exception from story data.
* **Keep Between Scenes (`dontDestroyOnLoad`) works with dialogue boxes in the next scene.** On a Dialogue Box this keeps the whole box; the next scene's own Dialogue Box is removed and its triggers use the kept one. Boxes, triggers and the debug menu that reference a runner being replaced now use the kept one, and the replaced copy no longer runs Play On Start. A dialogue box that connects while a conversation is playing is shown the current line and choices.
* The beat dropdown no longer lists deleted beats, and beat names containing `/` are no longer split into submenus.
* **Lines without a character have no speaker.** The name and portrait are hidden instead of showing "Narrator". `DialogueManager.GetCharacterName("")` returns an empty string, `TryGetCharacterName("")` returns `false`, and `DialogueHistoryEntry.SpeakerName` is empty for such lines. A character with the id `narrator` is now treated like any other character.
* **Debug features are off by default.** Failed conditions are shown only while **Show Failed Conditions** is on, and then only in the Editor and Development builds.
* **Show Debug Info is now Show Failed Conditions** (`ShowFailedConditions`, `AreFailedConditionsShown`; was `ShowDebugInfo`, `IsDebugInfoActive`), the one thing it does. Saved values are kept.
* The Dialogue Box Inspector's **UI References** section has a shorter explanation.
* **The Debug Menu is part of the Dialogue Box Inspector.** `DeveloperDebugHUD` is now `PoetixDebugMenu` (**Add Component > Poetix > Debug Menu**, with the Poetix icon); scenes keep their menus and settings. On a Dialogue Box the component is hidden, like the Dialogue Manager, and its settings appear under the **Debug Menu** toggle (was **Developer Debug Menu**) in the Debugging section: **Open Key**, **Size** (was Ui Scale) and **Also in Release Builds**. A menu on another object has a short Inspector of its own. Code: `IsAnyDebugHUDOpen` → `IsAnyOpen`, `OnHUDOpened` / `OnHUDClosed` → `Opened` / `Closed`, `IsPointerOverDebugHUD` → `IsPointerOverMenu`; new `Size` and `AlsoInReleaseBuilds`.
* **Also in Release Builds** replaces the Debug Menu's **Debug Mode** dropdown (`DebugMode`): Auto Detect is the default (Editor and Development builds), Always On became this toggle (saved menus keep it, with a warning in the Inspector), and Always Off is gone: turn the Debug Menu toggle off instead.
* The Debug Menu's **Dialogue UI** field is gone (nothing used it), its **Dialogue Manager** shows only on a menu that is not on a Dialogue Box, and **Is Open** is no longer a setting (`IsOpen` still opens it from code).
* **The Audio Source the Dialogue Box adds for its sounds is hidden** in Play Mode; Volume and Output in the box's Audio section are its settings. An Audio Source of your own on the same object is used as you set it up: before, the box made it 2D and turned off Play On Awake.
* **The Debug Menu opens with one key, F1 by default.** The component's **Open Key** picks F1–F4, F12, `` ` `` or None (only the on-screen **Dev Tools** button), and the button shows the key. Before, both F1 and `~` opened it, and `~` is where many games open their own console (and sits elsewhere on non-US keyboards).
* Clearer tooltips: **Output** (Audio), **Pause With Game Time**, **History Size** (it sizes `Poetix.History` for your game's backlog screen; the Debug Menu's Log has its own list) and the **Debug Menu** toggle.
* Creating a Dialogue Box no longer adds `DeveloperDebugHUD` automatically.
* Themes no longer modify the choice button prefab asset. Choice buttons are styled as they are spawned, and switching or clearing a theme restores the original look.
* **Sounds come from the theme.** The Dialogue Box's Audio section keeps the audio source, volume and typing sound settings; its own clip slots (and `DialogueAudioConfig.DialogueOpenClip` etc.) were removed, as was its typing pitch jitter (now the theme's **Typing Pitch Variation**).
* The default choice number hint is `[{0}] ` in the choice text color (was gold), so it stays readable on every theme's highlighted choice.
* The choice number prefix and the locked-choice labels are editable (the theme's **Number Format**, `DialogueChoiceButton` locked formats); the defaults look the same as before.
* One key press can no longer answer a line twice: `Poetix.Continue` and `Poetix.Choose` ignore a call in the frame the line or choices appeared, and the Dialogue Box advances at most once per frame.
* **Ending a dialogue path now matches the Poetix Web App** (`manager.ts:goToNextBeatAndApplyResults()`). One story holds many separate paths, so these endings are valid and are reported as warnings, not errors:
  * A choice with no target beat (manual or auto) always ends the path after applying its results.
  * An auto-choice beat where no choice's condition passes ends the path without applying any results. It no longer throws `CHOICE_STARVATION`.
  * A beat where every manual choice is disabled ends the path, including when the beat's last line is skipped by its condition.
* `SceneSimulatorManager.GoToNextBeatAndApplyResults()` now returns `EndReason?`, which is `null` when it moves to a new beat. The reason is also exposed as `SceneSimulatorManager.EndReason` (`ChoiceWithoutTarget` or `NoValidAutoChoice`). The current beat stays where it is when the path ends.
* Selecting a choice id with no valid match now throws `Beat '...' has no valid choice with id '...'` instead of `CHOICE_STARVATION`. More than one valid choice with the same id is now an error (it throws in strict mode, matching the Web App).
* `DialogueManager` closes the dialogue with a single error diagnostic when the story data is broken (missing or duplicated target beats, several matching auto choices, auto-choice cycles), and rethrows in `strictMode`. It no longer matches on exception message text.

### Fixed
* **The box no longer jumps as it closes.** The portrait was removed before the close animation, so the name and line moved into its space while the box faded out. It now stays until the box is closed.
* **Dialogue lines wrap again.** The built-in Dialogue Box had word wrapping turned off, so a long line ran out of the box, in the game and in previews.
* The Dialogue Box Inspector's **Preview** leaves out the empty part of the screen, so the box and choices appear larger. A box in the middle of the screen still shows the whole screen.
* Choice buttons on screen now take the new style when the theme changes (they kept the old theme until the next choice set), and removing the theme returns them to the button's own look. Edits to a theme asset during Play Mode now update the dialogue boxes using it.
* **Unity 6.5+ compatibility:** the editor assembly no longer fails to compile on Unity 6.5 and newer. Those versions turned the obsolete instance-ID APIs into errors. `[OnOpenAsset]` now uses `EntityId` on 6.5+, and the beat picker cache is keyed by asset GUID.
* Replaced `FindFirstObjectByType` (deprecated in Unity 6.6) with `FindAnyObjectByType`, and `FindObjectsByType` uses the overload without a sort mode on 6.6+.
* **TextMeshPro dependency:** the package now declares `com.unity.textmeshpro`. On Unity 2021.3 and 2022.3, a project without TextMeshPro installed failed to compile the SDK. On Unity 6, this resolves to the empty `5.0.0` package that forwards to uGUI, so nothing extra is installed.
* Unity 2021.3.0–2021.3.17 and 2022.1 compatibility: several `FindFirstObjectByType` calls were missing the `UNITY_2023_1_OR_NEWER` fallback to `FindObjectOfType`.
* `DialogueTrigger`'s "Allow Gamepad Interact" option now also works with the legacy Input Manager (Joystick Button 0).
* `DialogueBox` no longer soft-locks when every choice is locked and locked choices are shown (in the editor or debug builds). Continuing now ends the path.
* `DialogueManager.Continue()` is ignored while valid choices are waiting for a pick, instead of ending the dialogue with an error.

## [2.0.0] - 2026-10-18

### Added
* **Poetix Web App Export (`formatVersion: 1`) Schema Support**:
  * `JsonParser.ParseStory(string)` now parses the canonical `formatVersion: 1` `{ formatVersion, story, beats }` envelope exported by `poetix.app`, supporting MongoDB `_id` aliases (`Beat.Id`), `Story.Id`, `Beat.SceneId`, and soft-deletion filtering (`Beat.DeletedAt`).
  * `StoryValue` union struct (`Number`, `Boolean`, `String`) with custom `JsonConverter<StoryValue>` for strongly-typed `StoryVar.Value`, `Condition.Value`, and `Result.Value` serialization without string round-tripping.
  * Fractional-indexing `Order` property on `Line` and `Choice` with automatic ordinal sorting (`(order, id)`) matching the Web App's `byOrder` comparator.
* **Web App Simulation & Diagnostics Parity**:
  * Added `SceneSimulatorManager.HasLines()`, `GetChoicesForCurrentBeat()`, and `StepNextLineRaw()` (`SimulatorOptions.StepSingleLine`) for 0-line transition beats and 1-by-1 Web App stepping parity.
  * Added structured `ConditionClause` (`VarName`, `CurrentValue`, `Operator`, `Value`, `Result`), `ConditionEval.Logic`, `SimResult`, and `SimChoice.NextBeatId` to simulation outputs.
* **Cross-Engine Conformance Suite**:
  * Added `rubens_dagger.story` fixture and shared JSON conformance suite (`Tests~/Conformance/*.json` and `WebAppConformanceTests.cs`), bringing the automated test suite to full coverage.

### Changed
* **Strict Type-Checked Blackboard & Operators**:
  * `ResultAction` now strictly enforces `set`, `increment`, and `decrement` (`Result.Action` defaults to `"set"`), requiring numeric targets/operands for `increment`/`decrement` and matching `StoryVarType` for `set`.
  * `Condition` evaluation enforces strict `StoryVarType` matching (`<`, `>`, `<=`, `>=` restricted to `Number`; `==`, `!=` require matching `StoryVarType`).
  * `RuntimeBlackboard.InterpolateText` now mirrors `interpolateText.ts`: regex `\{\{([^{}]*)\}\}`, `.Trim()` on interior variable names, exact case-sensitive `Name` lookup (`StringComparison.Ordinal`), and lowercase `true`/`false` formatting.
  * `SceneSimulatorManager` constructor requires an explicit, non-empty `startingBeatId`, rejects duplicate beat/character/variable IDs, and enforces the Web App's single-valid-choice rule on `autoChoice: true` beats (`validChoices.Count > 1` throws `InvalidOperationException`).
  * `StoryValidator` updated for `formatVersion: 1` schema validation and `{{VariableName}}` template reference checking.
  * `StoryViewerWindow` updated to use `SceneSimulatorManager.FindRootBeats()` for `★ Root` badges and skip `http://`/`https://` URLs when loading local `AssetDatabase` portraits.

### Fixed
* Fixed choice leak on 0-line `autoChoice: true` beats where choices were previously attached to synthetic `SimLine` outputs.
* Fixed empty-line fast-forward losing accumulated `Results` and `ResultsExpressions`, cleared `LineId`/`CharId` when all lines in a beat fail their conditions, and prevented `DialogueRunner` soft-locks when all manual choices evaluate to `false` or when a choice has an empty `NextBeatId`.

## [1.1.0] - 2026-10-06

### Added
* **Universal Drop-In Interaction (`DialogueTrigger`)**:
  * Drop-in component for 2D and 3D NPCs, trigger volumes, and interactive objects.
  * Supports 2D triggers (`OnTriggerEnter2D`/`OnTriggerExit2D`), 3D triggers (`OnTriggerEnter`/`OnTriggerExit`), and Interact / "OnUse" Key (`E`, `Enter`, Gamepad South, or any custom `KeyCode`).
  * Automatic fallback to `DialogueRunner.storyAsset` when the trigger has no local story asset assigned.
  * Serialized Inspector `UnityEvent` hooks: `onTriggerEnter`, `onTriggerExit`, `onDialogueStart`, and `onDialogueEnd`.
* **ScriptableObject Theme Engine & 5 Built-in Presets (`DialogueTheme`)**:
  * Customizable `DialogueTheme` ScriptableObject defining panel backgrounds, typography (TMP font assets, colors, and dynamic font size multipliers for speaker name & body), choice button styling (normal, hover, pressed, selected, and preserved disabled colors), continue indicators, and audio SFX configs.
  * 5 production-ready presets:
    * **Modern Minimal Dark / Silver**: Sleek slate & silver typography.
    * **Fantasy Parchment (Tree Brown)**: Warm parchment background with aged gold and tree-brown styling.
    * **Retro 8-Bit Pixel**: High-contrast CRT pixel-art aesthetic.
    * **Cyber Gold**: Deep obsidian with radiant gold accents.
    * **Clean Minimal White ("Clean Day")**: Crisp soft-white panel (`#FAFAFA`) with high-contrast dark charcoal and slate typography for clean daytime readability.
  * 1-click theme preset application directly from the `StandardDialogueUI` inspector.
  * Batch theme preset generator: `Tools > Poetix > UI > Create Theme Preset Assets`.
  * Live scene preview: Dragging a theme into `StandardDialogueUI.activeTheme` in the Inspector automatically updates the dialogue visuals in the Scene view via `OnValidate()`.
* **Fast-Forward / Skip Mode**:
  * Rapidly skips through read dialogue by holding `LeftControl`, `RightControl`, `Tab`, or Gamepad Right Shoulder (`RB` / `R1` / `JoystickButton5`).
  * Inspector controls: `enableFastForward`, `fastForwardLineDelay` (0.02s - 0.5s), and `fastForwardKey`.
  * Strict choice decision barrier: automatically halts whenever choices appear so players never skip past narrative decision points.
  * Zero-GC input polling: cached input availability eliminates per-frame exception allocations in pure New Input System projects.
* **Visual Story Viewer Editor Window**:
  * In-engine visual narrative browser accessible via `Tools > Poetix > Story Viewer` or double-clicking any `.story` file.
  * Search bar across beat names, beat IDs, dialogue text, character names, and choices.
  * **Beats Explorer**: Split-pane hierarchy with root badges (`★ Root`), auto-choice badges (`⚡ Auto`), line/choice counts, and interactive jump links (`↳ Jump to: {Beat}`) to navigate the story tree interactively.
  * **Scenes Tab**: Lists all declared scenes with scene IDs, descriptions, and grouped beats.
  * **Characters Tab**: Lists all characters with IDs, display names, and dynamic portrait previews from project textures (with monogram avatar fallbacks).
  * **Blackboard Variables Tab**: Real-time table of state variables, data types, and default values.
  * **Graph Health & Validation Tab**: Real-time `StoryValidator` diagnostics with 1-click jump buttons to fix errors.
* **Studio-Grade Typewriter with Natural Punctuation Cadence**:
  * Simulates natural human speech rhythm with breathing pauses at commas/semicolons (4x base delay) and sentence terminals `.!?` (8x base delay) via `TypewriterCadenceCalculator`.
  * Preserves decimal numbers (`3.14`), digit separators (`1,000,000`), and inequality operators (`<`, `>`) without incorrect pauses or rich-text tag corruption.
  * `useUnscaledTime` toggle: uses unscaled delta time accumulation so pausing gameplay (`Time.timeScale = 0`) never freezes the dialogue typewriter and eliminates per-character `WaitForSeconds` GC allocations.
* **Inspector Character Profiles & Per-Character Audio Voices**:
  * `CharacterProfile` (serializable) and `CharacterDatabase` ScriptableObject for zero-code Inspector mapping of Character ID -> Display Name, Portrait Sprite, Voice Blip AudioClip, and Voice Pitch offset.
  * Per-character audio playback: characters can speak with custom voice blips (e.g. deep grumble for a dwarf, high-pitched chirp for a fairy).
  * Robust portrait switching: portraits update reliably on every line change, cleanly deactivate on narrator lines, and support custom narrator voice profiles.
* **Serialized `UnityEvent` Suite**:
  * `DialogueRunner`: `onDialogueStarted`, `onDialogueEnded`, `onLineReady (UnityEvent<SimLine>)`, `onChoiceSelected (UnityEvent<string>)`.
  * `StandardDialogueUI`: `onDialogueOpened`, `onDialogueClosed`.
  * Allows designers to trigger Cinemachine cameras, character animations (`isTalking = true`), or audio cues directly in the Inspector without writing code.
* **In-Engine 1-Click Cloud Sync**:
  * Asynchronously downloads stories from web export URLs (`https://.../export/{hash}`) into local `.story` files via `HttpClient`.
  * Accessible via the `DialogueAsset` Inspector (`☁ Sync Latest Story`) and dedicated `Tools > Poetix > Cloud Sync...` window.
  * Automatically prompts to regenerate type-safe `StoryConstants.cs`.
* **Line-Level Voiceover & Localization (`SimLine.LineId`)**:
  * Preserves and propagates unique `LineId`s across all simulation output, router beats, and fast-forwarding, unblocking voiceover clip matching and localization.
* **Cross-Scene State Persistence & Singleton**:
  * `DialogueRunner.Instance` singleton with hardened duplicate destruction.
  * `dontDestroyOnLoad` support and static `s_globalBlackboardCache` to seamlessly preserve quest flags across `SceneManager.LoadScene()`.
  * `StartDialogue(DialogueAsset, string)` overload for dynamic story loading.
* **Dialogue Abort API**:
  * `DialogueRunner.StopDialogue()` and `StandardDialogueUI.CloseDialogue()` cleanly cancel active conversations, halt typewriter streaming, and notify all views.
* **First-Class View Abstraction (`DialogueViewBase`)**:
  * Connected `DialogueRunner` to maintain a `List<DialogueViewBase>` with polymorphic dispatch (`PresentLine`, `PresentChoices`, `OnDialogueStarted`, `OnDialogueEnded`).
  * Opened `StandardDialogueUI` state and lifecycle methods to `protected virtual` for clean subclassing.
* **Choice Input Safety & Accidental Skip Mitigation (`ChoiceInputSafety`)**:
  * Prevents accidental selection of option 1 when players mash Spacebar to skip dialogue lines.
  * Adds configurable `choiceInputDelay` (0.25s grace period buffer) during which confirmations are ignored.
  * Provides `allowSpaceToSubmitChoice` toggle to decouple Space from choice submission (Enter/Gamepad South required).
  * Enforces same-frame guards and optional `requireNavigationBeforeSubmit` requirement.
* **Production Safety (`DialogueDebugMode`)**:
  * `AutoDetect`, `AlwaysOn`, `AlwaysOff` automatically silences unmet condition reasons and dev HUD cheat keys in release builds.
* **Expanded Automated Test Suite**:
  * Test count expanded to **344 tests (100% passing)** with zero compiler warnings under `-warnaserror`.

## [1.0.0] - 2026-09-04

### Added
* **Core Simulation Engine (`Poetix.Core`)**:
  * Decoupled .NET Standard 2.1 narrative state machine with zero `UnityEngine` dependencies.
  * Graph traversal, beat resolution, and choice routing in `SceneSimulatorManager`.
  * `RuntimeBlackboard` supporting `Number`, `Boolean`, and `String` variables with type coercion and dynamic template string formatting (`{{var}}`).
  * Relational condition evaluation (`==`, `!=`, `<`, `>`, `<=`, `>=`) with `&&` and `||` logic conjunctions.
  * Result execution (`set`, `add`, `subtract`, `increment`, `decrement`).
  * Auto-choice beats (`autoChoice: true`) evaluating conditions sequentially with automatic progression and fallback handling.
  * Silent action lines (`txt: ""`) for instant fast-forwarding cutscenes and background state mutations.
  * Line-level conditional skips (`SimulatorTraceType.LineSkipped`).
  * `StoryValidator` diagnostics suite running automatic graph defect detection on import.
  * 1-line state persistence via `ExportStateJson()` and `ImportStateJson()`.
  * Complete XML documentation comments across all public APIs with `GenerateDocumentationFile` enabled for first-class IntelliSense and zero compiler warnings.
* **Unity Integration Layer (`Poetix`)**:
  * `DialogueRunner` orchestrator managing conversation lifecycle, blackboard caching, and dialogue history.
  * `DialogueAsset` ScriptableObject wrapper for `.story` JSON payloads.
  * `DialogueAssetEditor` rich custom inspector with story title banner, logline, stats, 1-click Story Graph validation, and 1-click Story Constants generation.
  * `[BeatPicker("storyAsset")]` custom property drawer providing a searchable beat dropdown in the Inspector.
  * Automatic `.story` asset importer with editor compilation validation.
* **Presentation & Diagnostics (`Poetix.UI`)**:
  * `DialogueViewBase` abstract contract for custom 2D/3D presentation layers.
  * `StandardDialogueUI` out-of-the-box uGUI window with typewriter text streaming, portrait presentation, dynamic choices, hotkeys (`1-4`), and static lifecycle events (`OnAnyDialogueOpened`, `OnAnyDialogueClosed`).
  * `DialogueAudioConfig` standalone audio configuration for dialogue opening/closing, choices, and pitch-jittered typewriter blips.
  * `DeveloperDebugHUD` runtime diagnostic suite toggled with `[F1]` / `[~]` featuring live variable inspection/editing, beat jumping, and real-time execution trace filters (All, Skips, Auto-Choices, and Vars).
* **Editor Tools & UI Creators (`Poetix.Editor`)**:
  * `DialogueCanvasCreator`: 1-click spawner (`GameObject > UI > Poetix > Standard Dialogue Canvas` or `Tools > Poetix > UI > Create Standard Dialogue Canvas`) creating a pre-styled Canvas with `StandardDialogueUI`, TextMesh Pro components, portrait box, choices container, EventSystem, and `DialogueRunner`.
  * Standalone `.unitypackage` Exporter (`PackageExporter.ExportReleasePackage`) and automated batchmode CI command `Poetix.Editor.PackageExporter.ExportCommandLine`.
* **Package & Release Distribution Kit**:
  * Self-contained **Quickstart Demo** sample (`Samples~/Quickstart Demo`) registered in `package.json` for 1-click import in Unity Package Manager.
  * Asset Store Publisher Portal listing documentation (`ASSET_STORE_LISTING.md`) with complete metadata, marketing copy, and compatibility matrix.
  * GitHub CI pipeline (`.github/workflows/ci.yml`) enforcing zero warnings, code style, and 100% test passage.
  * Community templates: `CONTRIBUTING.md`, bug report, and feature request issue templates.
* **Automated Test Suite**:
  * 214 comprehensive xUnit unit and integration tests validating sunny flows, edge cases, and rainy error handling.
  * **100.0% statement line coverage** (1,482 / 1,482) and **91.85% branch coverage** (720 / 784).
  * **34 / 34 engine classes (100.0%) at 100% line coverage**.
  * Ultra-fast headless execution in <100ms.
