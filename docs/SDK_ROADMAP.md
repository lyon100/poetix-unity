# Poetix SDK Roadmap

Internal planning doc for the Poetix Unity SDK (`com.poetix.sdk`). It lists everything the package contains, what is done, and what is left before release, so work can resume without re-deriving context. It replaces `DIALOGUE_UI_ROADMAP.md`, which covered only the dialogue box. Not shipped with the package.

*Last updated: 2026-10-31.*

---

## Contents

1. [Goal and principles](#1-goal-and-principles)
2. [Decisions already made](#2-decisions-already-made)
3. [What the package contains](#3-what-the-package-contains)
4. [Done so far](#4-done-so-far)
5. [Work left](#5-work-left), one section per area (5.1 to 5.20)
6. [Not planned](#6-not-planned)
7. [Suggested order](#7-suggested-order)
8. [Working notes](#8-working-notes)

---

## 1. Goal and principles

A dialogue box that users can drop into a scene and style without writing code, backed by the Poetix runtime. Users who need something different can build their own UI on the same API.

- **One behavior system, a few intentional layouts, many reusable themes.**

  | Difference | Where it belongs |
  |---|---|
  | Same structure, different look | Theme (`DialogueTheme`) |
  | Different positions of the pieces | Layout (`DialogueLayoutSettings`) |
  | Different typing or input behavior | Dialogue Box settings |
  | Game-specific feature | Game code, using the API and events |

- **The SDK does not make gameplay decisions.** It reports state (`DialogueState`, events) and offers optional helpers. It never pauses the game, freezes the player or decides how a conversation starts.
- **The user sees one component per object.** Internal pieces are plain C# classes or hidden components, drawn by the visible component's Inspector.
- **The Poetix app defines the wording.** Inspector and docs use the app's terms (beat, line, choice, variable, character). IDs are never shown to users.

---

## 2. Decisions already made

Do not re-open these without a reason. Items marked **(re-opened)** are being discussed again in section 5.

- **No localization feature.** The Poetix app has no multi-language support. `Story.EnableI18n` is parsed but unused.
- **No portrait variants or emotions.** The app allows one image per character. Game code can still set a portrait from code.
- **"Narrator" is never a default.** A line with no character shows no name and no portrait, everywhere (dialogue box, Story Inspector, debug menu).
- **Debug features stay off by default**, as two separate switches (Show Debug Info, Debug Menu).
- **No inline text tags** (`{w=0.5}`, `{speed=2}`). The app does not support them. Punctuation pauses stay.
- **No line hooks by line ID.** Line IDs are not visible in the app, so code cannot target a line.
- **No per-character colors.** The app has none.
- **Themes and layouts stay independent.** Every theme works with every layout; a theme only *suggests* a layout.
- **Six built-in themes:** Modern Minimal (default), Fantasy Parchment, Retro Pixel, Sci-Fi HUD, Comic Pop, High Contrast. **Six layout presets:** Classic, Side Choices, Storybook, JRPG, Visual Novel, Subtitles (plus Custom, and Manual for arranging pieces by hand).
- **Vocabulary:** *Story* (`StoryAsset`, the `.poetix` file), *Dialogue Box* (`DialogueBox`), *Dialogue Manager* (`DialogueManager`), *Dialogue Starter* (`DialogueStarter`, formerly Dialogue Trigger). Scene objects and prefabs have a `Poetix` prefix (`PoetixDialogueBox`); C# classes do not.
- **Nobody uses the SDK yet.** Renames and changes to saved fields are free until release. Only the built-in prefab (regenerate it), the demo (keep it compiling) and the local test project need to keep working. `FormerlySerializedAs` is optional.
- **Character images are managed in the app and import automatically** (decided 2026-10-31, replaces the manual button; see 5.9). The Inspector has no portrait override. Game code can still change a portrait with `SetPortraitResolver` / `SetPortrait`.
- **Story constants stay, and are opt-in** (decided 2026-10-31, see 5.15). Nothing is generated until the user asks for it on a story. After that, the file updates by itself.
- **A Dialogue Manager without a Dialogue Box is a supported setup**, mainly for custom UIs (confirmed 2026-10-31, see 5.14).
- **No new events for now.** **(re-opened, see 5.3)**

---

## 3. What the package contains

| Layer | Contents | Review status |
|---|---|---|
| **Core** (`Runtime/Core`, pure C#, .NET Standard 2.1) | JSON parser and models, simulator (`SceneSimulatorManager`), variables (`RuntimeBlackboard`, `StoryValue`), conditions, `{{var}}` templates, `StoryValidator`, story constants generator, typewriter and auto-advance timing, layout math (`DialogueLayoutCalculator`), save state (`SimulatorStateDTO`), `ChoiceDisplayBuilder`, `ColorContrast` | Well tested; API not reviewed recently |
| **Unity runtime** (`Runtime/Unity`) | `DialogueManager`, `DialogueStarter`, `DialogueState`, `DialogueInput`, `DialogueKeys`, `StoryAsset`, `BeatPicker` | Partly reviewed |
| **UI** (`Runtime/UI`) | `DialogueBox` and its internal pieces (animator, typewriter, input, choice list), `DialogueChoiceButton`, themes, layouts, `DialogueAudioConfig`, `DeveloperDebugHUD`, built-in prefabs | Mostly done |
| **Editor** (`Editor`) | Inspectors for Dialogue Box, Dialogue Manager, Dialogue Starter, theme and story; Story Inspector window; Cloud Sync window; story importer; portrait importer; constants menu; prefab and theme builders; hierarchy icons; TMP Essentials setup; package exporter | Dialogue Box Inspector and Story Inspector done, the rest not |
| **Around the package** | Quickstart sample, `PoetixDemo/` project, tests (`Tests~`), CI, README, QUICKSTART, THEMING, CHANGELOG, Asset Store listing | Mostly out of date |

### Menus today

| Menu | Items |
|---|---|
| **Tools > Poetix** | Create Dialogue Box, Story Inspector, Cloud Sync..., Generate Story Constants, Developer > Rebuild Built-in UI Prefabs / Rebuild Built-in Themes |
| **GameObject > Poetix** (Hierarchy right-click) | Dialogue Box, Dialogue Area |
| **Assets > Poetix** (Project right-click) | Inspect in Story Inspector, Import Character Portraits, Generate Story Constants |
| **Assets > Create > Poetix** | New Story Template (.poetix) |

---

## 4. Done so far

A short record. The CHANGELOG `[Unreleased]` section has the details.

- **Baseline (Phase 1).** Themes no longer change the choice prefab or the Inspector's audio clips. `DialogueThemeBaseline` makes theme changes reversible. No "Narrator" anywhere. Single-use continue and choice callbacks. Hardcoded strings moved to settings. `PackageIsolationTests` keeps demo references out of the package.
- **Prefab-based box (Phase 2).** `PoetixDialogueBox.prefab` and `ChoiceButton.prefab`, generated by `DialoguePrefabBuilder`. **Create Dialogue Box** places a linked prefab; **Create Editable Copy** saves a prefab variant. `BuiltInPrefabTests` checks both prefabs.
- **Inspector simplification.**
  - Renames: `DialogueRunner` → `DialogueManager`, `StandardDialogueUI` → `DialogueBox`, `DialogueAsset` → `StoryAsset`, `.story` → `.poetix`.
  - One visible component: the Dialogue Manager is hidden on the prefab root and drawn by the Dialogue Box Inspector.
  - The story is assigned automatically when the project has only one; the starting beat defaults to the root beat.
  - Portraits live on the story. `CharacterDatabase` was deleted.
  - Events are on the manager. An Event System is created at play time when the scene has none. Poetix icons were added.
- **Behavior split (Phase 3).**
  - `DialogueInput` (`Block`/`Unblock`, text fields, overlays) and key toggles read by `DialogueKeys`.
  - `DialogueTypewriter`, Auto Advance, `DialogueChoiceList`, `DialogueBoxInput`.
  - Choice Input Delay applies to every way of picking a choice.
  - `ResolvePortrait` / `ResolveSpeakerName` can be overridden.
- **Theme V2 (Phase 4).** Text styles per role, panel layers, name plate, portrait frame and mask, choice states, continue prompt, dimmer, motion and sounds. `DialogueThemeApplier`, `DialogueBoxParts`, theme Inspector with live preview, **Customize**, player settings (`TextScale`, `ReduceMotion`), locked choice display, font files turned into fonts in memory (`ThemeFonts`), Style Library, fallback to Modern Minimal when a theme is missing.
- **Layouts (Phase 5).** Layout math in Core plus `DialogueLayoutApplier` on the one prefab, the six presets, the theme's Suggested Layout with **Use It**, and a Preview in the Dialogue Box Inspector.
- **Theme details and six themes (Phase 6).** Number badges and Roman numerals, markers, corner ornaments, drop shadows, continue label and key hint, tiled images. Sci-Fi HUD and Comic Pop added; Fantasy Parchment and Retro Pixel redrawn.
- **Last few days.**
  - The Dialogue Box Inspector was consolidated: sections moved and removed, the Arrange Pieces by Hand toggle added, UI References moved to the bottom.
  - The debug menu was cleaned, its log tabs reorganized and unneeded UI removed.
  - The Story Inspector was fixed and reorganized.
  - Themes became customizable, with more themes and layouts.
  - Lines advance on their own when there's no player input (empty-line fast-forward).
  - `DialogueInput.Block`/`Unblock` was confirmed working in the test project.
- **API cleanup (2026-10-24).** The static `Poetix` entry point, `WatchVar`, custom UIs through events and calls, and the removal of obsolete members and duplicates. `API_INVENTORY.md` section 4 has the list.
- **Audit fixes (2026-10-31).**
  - The Style Library is now tracked in git (`.gitignore` was hiding it).
  - `SampleSceneBuilder` works again.
  - `DialogueBox.Instance` survives a replaced box.
  - Player settings reset when domain reload is off.
  - `WatchVar` takes an optional `owner`.
  - The demo's old theme assets were deleted.

---

## 5. Work left

Each area lists what was found, the tasks and the open questions. Tasks are checkboxes; open questions need a decision from the user before work starts.

### 5.1 The two big passes

These are the two main remaining jobs on what is already built. Do them after the decisions in 5.9, 5.14 and 5.15 are built, so nothing gets tuned twice. They go one item at a time with the user, by eye, down to the small details.

**A. Inspector and menu detail pass.** Tooltips and labels match the app's wording, sections and order make sense, warnings help, nothing shows an ID.

- [ ] **Story asset Inspector** (5.14).
- [ ] **Dialogue Manager Inspector** (5.14).
- [ ] **Theme Inspector.**
- [ ] **Dialogue Box Inspector.** Audio and Text & Pacing (was Playback) are decluttered (5.12). Check every tooltip against the app's wording.
- [ ] **Story Inspector window.** Check how a character with an empty name is shown, and how lines with no character are shown (no name, never "Narrator"). Check a story with zero roots and a story with several roots.
- [ ] **Debug menu** (`DeveloperDebugHUD`). Check it at small and large resolutions and with each theme, and check its keyboard focus against `DialogueInput`.
- [ ] **Menus** (5.14).

The Dialogue Starter Inspector is tuned with the starting helpers (5.4), and the Cloud Sync window with its rebuild (5.10).

**B. Theme tuning pass.** Go through the six themes one by one, in every layout, and decide what each still needs.

- [ ] Look at each theme in each layout: long names, long lines, four choices with one locked, with and without a portrait.
- [ ] Listen to every theme's sounds and replace any that don't fit (they were picked by file name).
- [ ] Check the theme Inspector preview by eye in Unity 6.6 + URP. Batch renders show faint marks under TMP letters.
- [ ] Leftover art: Fantasy Parchment's old Kenney sprites (wood panel, plaque, buttons, arrows) and Retro Pixel's `PixelBox` aren't used any more. Move them to the Style Library or delete them.
- [ ] Regenerate the built-in themes so they store the per-sound volumes (5.12).

New themes and theme features are in 5.13.

### 5.2 Using the API without the built-in Dialogue Box

**The full list of what the API offers**, grouped by task, is in [`API_INVENTORY.md`](API_INVENTORY.md). Its cleanup checklist (section 4) is finished: obsolete members, duplicates, `StartingBeatSelector` and `DialogueViewBase` are gone, settings are private fields with properties, and `Poetix` is the one entry point.

Custom UIs use events and calls: subscribe to `Poetix.LineReady` / `ChoicesReady` and call `Poetix.Continue()` / `Choose(choice or index)`. There is no subclassing; `DialogueBox` is `sealed`, and `SetSpeakerNameResolver` / `SetPortraitResolver` change what is shown for a character.

Left:
- [ ] Prove the custom-UI path by building a small UI on the events + `ChoiceDisplayBuilder` from the docs alone. Fix whatever is awkward.
- [ ] Decide whether `DialogueManager.Instance` stays public now that `Poetix` exists.
- [ ] Decide whether `Poetix` should hold the variables itself (noted in `API_INVENTORY.md` section 3). They already carry over between scenes (5.7), so this is only worth doing if it makes the code simpler.

### 5.3 Story events and watching variables **(re-opened)**

**Today:**
- `DialogueManager` has code events: `OnDialogueStarted`, `OnLineReady`, `OnChoiceSelected`, `OnVarChanged`, `OnConditionEvaluated`, `OnTrace`, `OnDiagnostic`, `OnDialogueEnded`, `OnHistoryEntryAdded`, `OnStateRestored`.
- It also has four Inspector events: Dialogue Started, Dialogue Ended, Line Shown, Choice Picked.
- `OnVarChanged` is one global event, so to react to one variable, game code has to filter by name itself.
- There is no event for "a result was applied", "a beat was entered" or "the speaker changed".

**Proposal (from the user's notes):**

**`WatchVar` in code**, working with the generated story constants:
```csharp
manager.WatchVar<int>("Gold", (before, after) => goldLabel.text = after.ToString());
manager.WatchVar<int>(StoryVars.Gold, (before, after) => ...);
```

**A Story Variable Event component** you add to any object, for example the gold counter:
```
Story Variable Event
  Variable   [Gold ▼]              ← dropdown of the story's variables
  When       [Changes ▼]           Changes / Increases / Decreases / Becomes… / Condition…
  ☑ Also run on start              ← so the HUD shows the current value immediately
  Response (value as text)
     GoldLabel → TMP_Text.text     ← receives "150"
     CoinPopup → Play()            ← or call anything without the value
```
- **It lives where it's used.** The response sits next to the thing that reacts, so nobody has to edit one long list on the Dialogue Box.
- **It isn't limited to dialogue.** It fires for changes made by game code (`SetVar`) as well as by the story, and keeps working across scenes.
- **Variable types:**
  - Number variables get an optional number response, for sliders and progress bars.
  - True/false variables get **Becomes true**, for one-off moments such as playing an explosion when the story sets `BridgeDestroyed`.
- **Condition events** are a **When: Condition…** option in the same component, not a separate component. They fire when a combination becomes true, for example Gold ≥ 100 and Has Sword. The engine already evaluates conditions like this.

**Possibly later:**
- **Beat events:** "when the story reaches beat Boss Reveal, play this music." They'd use the same beat dropdown as the Dialogue Starter, for music, camera and lighting changes tied to story moments.
- **Speaker events:** "when Kael starts speaking, focus the camera on him." Mostly for cinematic games, so they can wait.

Tasks:
- [x] `Poetix.WatchVar<T>(name, (before, after) => ..., callNow)` returning an `IDisposable` (done 2026-10-24). It watches the value, so it also reports changes from `LoadState`, `ResetState` and a new scene's manager; it stops when the callback's object is destroyed; callback exceptions are logged, not thrown into the story. The generated constants are plain strings, so they work as names.
- [ ] Make sure `OnVarChanged` fires for `SetVar` from game code, for story results and after a load. Decide whether it fires for restored values (currently `notify: false` on restore).
- [ ] **Story Variable Event** component, with a variable dropdown (like `BeatPicker`), the When modes and Also run on start.
- [ ] Decide where watchers live when the manager is kept between scenes or recreated: a static registry like `DialogueState`, or per manager.
- [ ] Decide whether to add `OnResultApplied` (with the variable, action, value, and whether a line or a choice applied it) or whether `OnVarChanged` is enough.
- [ ] Later: beat events (`OnBeatEntered` + a component), speaker events.
- [ ] Docs: "Reacting to the story from your game", with code and no-code versions.

Notes:
- **Also run on start** isn't related to Play When Scene Starts. It means the component runs its response once when the scene loads, with the variable's current value. That way a gold label shows "150" straight away instead of staying empty until gold next changes. It should be on by default. It needs the variables to be readable before the first conversation, which the static entry point would give (5.2).
- Build the code version (`WatchVar`) first. The component is a thin wrapper around it, so its design can be settled once `WatchVar` can be tried in the test project.

Open question (later):
- One component with modes (variable, condition, beat), or separate components for variables and beats?

### 5.4 Starting conversations: Dialogue Starter and Dialogue Area

**Do this later, as one bundle** (decided 2026-10-31): the click/tap mode, the ready-made objects, the Dialogue Starter Inspector tuning and the **GameObject > Poetix** menu items. They all shape the same helpers, so doing them together means tuning them once.

**User's question:** isn't starting a conversation up to the game (entering an area, clicking an NPC, anything else)? Why does Poetix suggest specific triggers?

**Answer and position:**
- Starting is the game's decision. The SDK only needs `DialogueManager.StartDialogue(...)` or `DialogueStarter.Play()`.
- `DialogueStarter` is an **optional no-code helper** for the two most common cases, so a designer can get a conversation running without writing a script:
  - talk to an NPC with an interact key
  - walk into an area
- It has three modes:
  - **Manually (call Play)**, for games with their own interaction system, UnityEvents, UI buttons or Timeline signals
  - **When the player enters**
  - **Interact key in range**
- It also has Play Once, an interaction prompt, and events (player entered/exited, dialogue started/ended).
- **"Dialogue Area"** (the user called it "DialogueZone") is not a separate component. It's a menu item (**GameObject > Poetix > Dialogue Area**) that creates an object with a trigger collider (2D or 3D, following the Scene view) and a `DialogueStarter` set to *When the player enters* + *Play Once*. It's a preset, not a feature.
- The SDK should keep both as optional helpers and say clearly in the docs that games can ignore them.

Tasks:
- [ ] Docs: open the "Starting a conversation" page with "your game decides". Show the code path first (`StartDialogue`), then the no-code helpers.
- [ ] Make the relationship visible. The Dialogue Area object could be named after its role, and its Inspector could say "Dialogue Starter (starts when the player walks in)".
- [ ] Review the Dialogue Starter Inspector like the Dialogue Box one: modes, setup warnings, events, and the interact-key toggles matching the Dialogue Box key toggles.
- [ ] Add an "on click / tap" mode to the Dialogue Starter (click an NPC with the mouse or finger, `OnMouseDown` or an Event System pointer), since it's the third common case. Check that it works with the Input System only, where `OnMouseDown` may not fire.
- [ ] The Quickstart sample has its own trigger script that duplicates `DialogueStarter`. Replace it (see 5.17).
- [ ] **Starter objects for 2D and 3D.** Ready-made objects a user drops in to get going, for example:
  - a "Talking NPC (2D)" with a circle trigger, `DialogueStarter` on Interact Key and a prompt
  - the same for 3D
  - the Dialogue Area for both
  
  Make them menu items under **GameObject > Poetix**, like Dialogue Area, since those need no extra prefab files and follow the Scene view for 2D or 3D. A simple player for trying things out belongs in a sample, not the package.

### 5.5 Game input while a conversation is open

**Background:** in Unity every script reads the keyboard on its own, and no script can "eat" a key press. So when dialogue and the game want the same keys, one side has to be told to ignore them. Poetix never decides this by itself; it offers the tools.

There are two directions:
- **A. Dialogue keys also control the game** (arrows pick a choice *and* move the player). The game reacts to dialogue: `Poetix.IsPlaying`, `Poetix.Started` / `Ended`.
- **B. Game menus also control dialogue** (Space in the pause menu advances a line). Dialogue is told to ignore input: `Poetix.BlockInput(this)` / `UnblockInput(this)`. Owners exist so several menus open at once work, and a destroyed owner releases its block on its own.

**Decided (2026-10-24):**
- **Choice navigation keys are a setting:** Arrows, W/S, Gamepad (D-pad / stick), any combination, or none. Mouse and number keys still work. Games where arrows move the player pick W/S or none.
- `BlockInput` stays on `Poetix`. Not done automatically when `Time.timeScale` is 0 (many games set it to 0 *because* dialogue is open), and not guessed from the Event System's selection (a HUD button click would freeze dialogue).

Tasks:
- [x] (done 2026-10-24, with simulated-input play-mode tests) **Navigation key setting** on the Dialogue Box (Input & Choices): Arrows / W/S / Gamepad toggles, replacing the single Keyboard / Gamepad Navigation toggle. Unity's Event System navigation must follow it (it moves selection with arrows and the stick on its own), so the box drives choice selection itself.
- [x] **Fix: clicks and Submit ignore `BlockInput`** (done 2026-10-24, covered by a play-mode test). The continue button, the panel click and the choice buttons are Unity buttons that don't check the block, and the Event System can press a highlighted choice with Enter while a menu is open. Check the block in the box's button handlers and in `CanPickChoiceFromButton`.
- [x] **Custom Input Actions for choices** (done 2026-10-24): **Move Highlight** and **Pick Choice** slots next to Advance and Fast Forward, so with actions assigned all of the box's input follows the game's action maps. Unity's Event System Submit can no longer pick with keys the box does not allow.
- [x] Decided: the box keeps switching assigned actions on once when it starts (otherwise "I assigned an action and nothing happens"); documented that switching the map off later turns the keys off.
- [x] No helper components (decided 2026-10-24): the two-line `OnEnable` / `OnDisable` recipe for `BlockInput` and the `Poetix.IsPlaying` / `Started` / `Ended` recipes are in QUICKSTART instead.
- [ ] Check the game's own Space/E/Enter bindings firing on the same press that advances a line (for example the press that ends a conversation also triggers the game's interact). Document the `Poetix.IsPlaying` check, and consider ignoring the game's interact for one frame after `Ended`.
- [ ] Docs: "Pausing your game during dialogue" (events first), "Keeping dialogue quiet during your menus" (`BlockInput`, the helper), and "Using your own Input Actions" (advanced).

### 5.6 How the story plays: empty lines, results and beats

**Decided (2026-10-24):** empty lines are a feature. The game skips them, and their results apply when the story reaches them. They are never an error: at most a warning (an empty line that changes nothing) or a note. **The app changes to match** (see below).

**Findings:**
- The app's simulator (`manager.ts`, `getNextLineAndApplyResults`) and the SDK both apply a line's results **when the line is reached**, before choices are computed. A variable changes when its line appears, not when it is clicked.
- The app's **public player** (`/play`) showed an empty line as a blank box to click through, and the **tester** flagged it as an error ("This line has no text."). The SDK skips it.

Done (2026-10-24):
- [x] Conformance case `Tests~/Conformance/04_empty_lines.json`: an empty line's results apply, a later `{{Gold}}` sees them, an empty last line still leads to the choices, and a beat with only an empty line ends after applying its results. The app's simulator tests can run the same file.
- [x] Story Inspector: "<empty line: not shown in the game; its results still apply>" (or "…not shown in the game"). Cleanup still lists empty lines that change nothing (a warning-level note, never an error).
- [x] QUICKSTART: "What Happens When a Line Plays" (condition → results → `{{variables}}` → shown → continue) and "Empty Lines".

App side (the user):
- [ ] `/play` (`app/play/[token]/StoryPlayer.tsx`): skip a line whose text is empty after its condition passes, like a skipped line, instead of showing it.
- [ ] Tester (`StoryTestPlayer.tsx`): show an empty line as a note, a warning only when it changes no variables, never "error".

### 5.7 Variables across Unity scenes, and save/load

Done (2026-10-24, play-mode tests in `Tests/PlayMode/PoetixSceneTests.cs`, Unity 2021.3 and 6.6):
- [x] Variables carry over between scenes with a Dialogue Box in each scene, in both orders (the old scene unloads first, or the new one loads first), and with Keep Between Scenes (the conversation keeps playing).
- [x] **Each story keeps its own variables** (decided), keyed by the story's ID. Switching stories no longer copies one story's values into another; `ResetState` resets every story (New Game), `ResetBlackboard` the current one.
- [x] Saves hold every story's variables, the conversation point and a format version (`SavedGameState`). Loading after a story edit keeps what still fits, starts new variables at their starting values, leaves out deleted ones with one warning, and does not resume a conversation whose beat is gone.
- [x] `WatchVar` keeps working across a scene change.
- [x] QUICKSTART: "Saving, Loading & Scene Changes".

Left:
- [x] Removed Persist Blackboard State (decided 2026-10-24): variables always carry over; `ResetState` starts a new game.

### 5.8 Dialogue history

**Finding:** history is already available from code:
- `GetHistory()`, `ClearHistory()` and `OnHistoryEntryAdded`
- `DialogueHistoryEntry`
- **History Size** in Advanced

There's no history (backlog) panel in the UI.

Tasks:
- [ ] Docs: "Showing past lines" with `GetHistory()` and `OnHistoryEntryAdded`.
- [ ] Check what an entry contains: speaker name, text with templates filled in, the choice picked, beat name. Check whether history is saved by `ExportStateJson`.
- [ ] Optional: a history panel on the built-in box (a scrollable list, opened with a key), at least for the Visual Novel layout. Lines with no speaker show no name.

### 5.9 Character images

**Decided (2026-10-31):**
- **Automatic.** Adding or updating a `.poetix` file brings in its character images, with no button to remember.
- **The app is the source.** A character's image is changed in the app, so the Inspector shows portraits read-only and has no override. This removes the "assigned by hand" rule and the question of how to go back to the app's image.
- **Game code can still change a portrait at play time**, with `SetPortraitResolver` / `SetPortrait`, for things like a character's portrait following their equipment. This is the way out for a game whose art doesn't come from the app. No new API is needed.
- **Accepted limit:** a game's final art has to be uploaded to the app or set from code. If real users find this too limiting, the override can come back.

**How it works today:**
- The image is downloaded to `Assets/Poetix/Portraits/<story file name>/<character ID>.png` (or `.jpg`) as a normal project asset, so it is committed with the project and included in builds. It is not fetched while the game runs.
- The link between character and sprite is in the story's `.meta` (`StoryImporter.portraits`), so it survives re-importing the story.
- The texture's import settings remember the image's URL (`userData`), so an unchanged image is not downloaded again and a changed one replaces the file. `SavePortrait` only sets a few settings, so settings like Filter Mode should survive an update (to confirm).
- Import starts from a button on the story, a button on the Dialogue Box, or **Assets > Poetix > Import Character Portraits**.
- An image removed in the app stays in Unity.
- The story thumbnail is only shown in the story Inspector, from its link.

**How automatic import works:**
- A `ScriptedImporter` must not download anything, so `StoryImporter` stays as it is. A new `AssetPostprocessor` notices imported `.poetix` files and starts the import through `EditorApplication.delayCall`. Cloud sync writes a `.poetix` file, so it uses the same path.
- **No import loop.** `ImportAsync` calls `SetPortraits`, which re-imports the story and triggers the postprocessor again. `SetPortraits` must only run when something actually changed. A second pass then finds nothing to do and uses no network.
- **Quiet.** No dialogs or modal progress bar. Use Unity's background `Progress` API, and log one console warning per story on failure.
- **Offline or a failed download never blocks work.** The existing portraits stay, and the story Inspector shows the problem with a **Try Again** button.
- **Interruptions.** Entering Play Mode or a script reload can stop a download midway. Wait until the Editor is idle before starting, and pick unfinished work up again on the next load. The check is local, so it costs nothing when everything is in place.
- **Skip in batch mode**, so build servers don't download. The images are already committed.

Tasks:
- [ ] Add the postprocessor as above, with no-op checks so a fresh clone (which re-imports everything) uses no network.
- [ ] Story Inspector: show portraits read-only, with the import status and **Try Again**. Remove the sprite fields, `KeptManual` and the manual-portrait check.
- [ ] Remove the other ways in: the Dialogue Box button and **Assets > Poetix > Import Character Portraits**. Keep **Try Again** as the only manual action.
- [ ] Follow the app: an image removed there, or a deleted character, removes the portrait and the downloaded file.
- [ ] Renaming a story file must not count as a missing image or download a second copy. Use the stored sprite link rather than the folder name to find an existing image.
- [ ] **Image formats.** The app accepts any `image/*` upload and any https link, but the SDK only imports PNG and JPEG, so a WebP or GIF character fails. Pick one fix: convert when downloading (Cloudinary can serve PNG through its URL, for example `f_png`), limit uploads in the app, or both. Links outside Cloudinary still need a clear message.
- [ ] Remove the sprite-name lookup (`FindProjectSprite`) if nothing needs it. The app's schema only allows an https link or empty, so it only serves hand-written story files. Check the `data:` branch the same way.
- [ ] Check the texture settings applied on import: max size, compression and the sprite mesh type for portraits with masks. Don't overwrite settings the user changed on the image, such as Filter Mode for pixel art.
- [ ] Decide on the file names. Character IDs are stable when a character is renamed, but users see them in the Project window, against the "no IDs" principle.
- [ ] Docs: where images are stored, that they should be committed, that the app is where they change, and the code way to change one at play time.

Not needed: downloading the story thumbnail. The game doesn't use it, so it would only add a file to the project. The story Inspector keeps showing it from its link.

### 5.10 Cloud sync

**Finding:**
- `StoryCloudSyncUtility` only fetches a raw link (`HttpClient` GET) or a local file, then writes a `.poetix` file.
- `poetix-app/app/api` has no story export endpoint (only `auth`, `invitations`, `trpc`, `webhooks`). There's no sign-in from Unity and no story list.
- The app does have **snapshots** (`entities/snapshot`) and **publications** with a token (`entities/publication`, `/play/[token]`, `PublicPlayDataSchema`), which could be the starting point.

Tasks:
- **App side**
  - [ ] A way to sign in from Unity: a personal API token from the app's settings, or a device-code login.
  - [ ] Endpoints: list my stories; get a story's latest export (same JSON as the file export, `formatVersion`); get its updated time for "update available". Character images need no endpoint, since the export already has their links (5.9).
  - [ ] Decide whether sync pulls the live story or a snapshot/publication (snapshots give fixed versions, which suits releases).
- **SDK side**
  - [ ] Cloud Sync window: sign in, pick a story, sync. Store the story's cloud ID on the `StoryAsset` so it can **Sync** again from its Inspector.
  - [ ] Show "update available" on the story Inspector. Portraits (5.9) and constants (5.15) update through the normal story import, so sync needs no code or options for them. Remove the window's **Auto-generate C# Constants** toggle and the question after syncing.
  - [ ] Tune the Cloud Sync window as part of this rebuild, not in the Inspector pass (5.1).
  - [ ] Keep the token out of the project (EditorPrefs or user settings, never in `Assets/`).
  - [ ] Show clear errors: offline, token expired, story deleted, format version newer than the SDK.
- [ ] Docs: the cloud sync workflow, and what happens to local changes (none are kept; the app is the source).

### 5.11 Scene folders in the story file

**User's note:** add the basic structure for scene folders, even before knowing how many levels are allowed, so the JSON is ready.

**Finding:**
- `Scene` has only `id` and `name`, and beats have a `sceneId`.
- The app has story folders (`FolderList`) but no scene folders yet.

Tasks:
- [ ] Agree on the JSON with the app first. For example, `scenes[].parentId` (nested to any depth, tree built in code) or a `folders[]` list with `parentId` plus `scenes[].folderId`. Make the fields optional so current files still load.
- [ ] Parse them into `Scene` (and `Folder` if used); add `Story.GetSceneTree()` or similar.
- [ ] Use them in the Story Inspector and in the beat dropdown (`BeatPicker` grouped by folder > scene > beat).
- [ ] Add a conformance test with nested folders.

### 5.12 Audio and Playback sections of the Dialogue Box

**Finding:**
- Sound clips live in the theme. The box keeps the audio source, master volume, typing sound on/off and blip frequency.
- The per-character voice blip was dropped with `CharacterDatabase`.
- There's no AudioMixer group output setting.
- `DialogueAudioConfig` has `CustomPlay*` hooks for custom audio.

Tasks:
- [x] Declutter the Audio and Playback sections (done 2026-10-24). Playback is now **Text & Pacing**, open by default: Text Reveal (Speed, Pause After Commas, Pause After Sentences), Auto Advance (Wait After Line, + Per Letter), Fast Forward (Time per Line), each shown only while on. Punctuation pauses are seconds instead of multipliers. `useUnscaledTime` became **Pause With Game Time** under Advanced (off = keeps running, as before). Audio has Volume, Output, Typing Sound (Every N Letters), a no-typing-sound note and **Open Theme**; the Audio Source field is hidden (code only).
- [x] Add an output AudioMixer group (**Audio > Output**, done 2026-10-24).
- [x] Per-sound volumes moved from code into the theme, next to each clip (done 2026-10-24). Built-in theme assets don't store them yet, so they use the field defaults (the old fixed volumes); regenerating the themes writes them out.
- [ ] **Later:** per-character typing sounds (a blip clip and pitch per character, on the story's Characters list next to the portrait). Do it with the Story asset Inspector (5.14).
- [x] Document the `CustomPlay*` hooks for audio middleware (QUICKSTART section 7, done 2026-10-24).
- [ ] `Story.EnableVoiceover` is parsed but unused. Leave it until the app supports voice lines (see 6).

### 5.13 Themes and layouts: what's left

- [ ] **A minimal theme** (user's note): words with almost nothing behind them, or a faint panel. For subtitles and for passing remarks from someone in town. Pairs with the Subtitles layout. Maybe also a world-space "bark" option later (text above a character's head).
- [ ] **Customizing theme pieces** (user's question: are the ribbon and similar parts customizable?). Each piece (name plate, decoration, corner ornaments, portrait overlay and backdrop, continue button) is a sprite + tint in the theme, so **Customize** and then replacing the sprite works. Check that every piece of every built-in theme can be replaced this way, and document it.
- [ ] **Style Library** (user's question: how is it used?). The theme Inspector has **Show Style Library**. Write how to use it: pick a panel or prompt, drag it into a theme slot, tint it.
- [ ] Drop cap (Fantasy mockup), which needs the first lines laid out in two passes. Low priority.
- [ ] Possible later themes: Sci-Fi Terminal, Cozy Storybook, Noir. Possible later: material presets (outline, shadow) for the built-in fonts, and a per-theme number-hint color.
- [ ] `DialogueBox.cs` is about 1,500 lines, most of it settings and tooltips. Split it further only if it gets in the way.

### 5.14 Remaining Inspectors and menus

These are the structural changes. The small details come in the Inspector pass (5.1).

- [ ] **Dialogue Manager on its own** (confirmed 2026-10-31: a supported setup, mainly for custom UIs). On the prefab the manager stays hidden and the Dialogue Box draws its settings. No support for older scenes is needed, since nobody uses the SDK yet.
  - Its Inspector is written for someone using `Poetix` from code: story, starting beat, Play When Scene Starts, Keep Between Scenes, history size, debug settings and the Inspector events, plus a short pointer to the custom UI docs.
  - Add **GameObject > Poetix > Dialogue Manager**, since today the only way to get one alone is Add Component.
  - Check whether the box and the manager Inspector can share their drawing code, so a setting can't differ between them.
  - Add a play-mode test for the manager alone with `Poetix.Play`, `LineReady` and `Continue`, if the custom UI test doesn't already cover it.
- [ ] **Dialogue Starter Inspector** (with the bundle in 5.4).
- [ ] **Story asset Inspector** (`StoryAssetEditor`): read-only characters and portraits (5.9), thumbnail, variables, sync, constants (5.15). Use the same section style as the Dialogue Box.
- [ ] **Menus** (user's note: clean the menus in the Hierarchy and Tools). After 5.9 and 5.15:
  - **Tools > Poetix**: Create Dialogue Box, Story Inspector, Cloud Sync, then Developer at the bottom. Hide Developer outside the SDK repo (a define or EditorPrefs switch).
  - **GameObject > Poetix**: Dialogue Box, Dialogue Manager, then Dialogue Starter (talk to NPC) and Dialogue Area (walk in) with the bundle in 5.4.
  - **Assets > Poetix**: Open in Story Inspector, Sync from Poetix.
  - Check the menu order numbers so Poetix items group together.

### 5.15 Story constants generator

**What it's for:** beats and variables are named in the app, but code refers to them as text, and the C# compiler can't check text. `Poetix.Play("Boss Reveal")` with a typo, or after a writer renames the beat, only shows up when that line of code runs.

```csharp
Poetix.Play(StoryBeats.BossReveal);   // autocomplete, and a compile error if the beat is gone
```

**Decided (2026-10-31): keep it, opt-in.** It's a small feature that catches a real problem, because the names live outside the code. It only helps people writing code, so it stays out of everyone else's way:
- A project gets no generated file until someone clicks **Generate** on a story.
- From then on, the file updates by itself when the story is imported, including through cloud sync.

**Findings:**
- **There are several code paths with different rules.** **Tools** writes `StoryConstants.cs` or `<Story>StoryConstants.cs`, the story Inspector writes `<Story>Constants.cs`, **Assets** always writes `StoryConstants.cs`, and cloud sync has its own.
- **They can break a project.** With several stories, **Tools** and the Inspector both create classes such as `<Story>Variables`, in different files, which is a duplicate-type compile error. **Assets** with several stories overwrites one story's constants with another's.
- **The Cloud Sync window generates by default**, which goes against opt-in.
- **The default folder `Assets/Scripts/Generated` can be out of reach.** It compiles into `Assembly-CSharp`, and code in an assembly definition can't reference that.
- **Beats and variables hold names; characters and scenes hold IDs.** Character IDs are useful for comparing with `line.CharacterId`. Scene constants may have no use, since `Poetix` may not take scenes.
- **Duplicate names get `_2`**, in story order, so reordering could swap which beat a constant means. `Play` looks beats up by name, so two beats with one name are ambiguous either way.

**Design:**
- **One code path, per story.** The story Inspector has a short explanation ("Use beat and variable names in code without typos") and a **Generate** button. Once generated, it shows the file's location.
- **The file is tracked by its GUID**, kept with the story's import settings, so the user can move it, for example next to an assembly definition, and it keeps updating there. Deleting the file turns the feature off for that story.
- **Stable class names.** Always use the story's name as the prefix (`RubensDaggerBeats`), fixed when the file is first created, so adding a second story or renaming a story file doesn't change them. The docs' `StoryBeats` examples change to match.
- **Updates in the postprocessor from 5.9.** Write only when the content differs, so an unchanged story causes no recompile.
- **A deleted or renamed beat becomes a compile error.** That's the purpose of the feature, but it stops the project from entering Play Mode. The story Inspector and docs should say which file it comes from and why.

Tasks:
- [ ] Build the design above. Remove **Tools > Generate Story Constants**, **Assets > Poetix > Generate Story Constants**, and the cloud sync option and code path.
- [ ] Decide what to do with duplicate beat names: at least warn in the story Inspector, since `Play` can't tell them apart.
- [ ] Remove the scene constants if nothing takes a scene ID.
- [ ] Check the names generated for beats and variables with spaces, emoji, leading digits and C# keywords.
- [ ] Show an example of the generated file in the docs, together with `WatchVar` and `Play`.

### 5.16 Authoring tools

- [ ] Creation wizard: layout, theme, behavior, editable copy, debug menu.
- [ ] A preview mode: play a story in the Scene/Game view without entering Play Mode, or a "play from this beat" button in the Story Inspector.
- [ ] Possibly behavior presets (for example "Visual Novel": auto-advance option, history; "Action RPG": no click to advance). They would be presets of settings, not a new asset to assign.

### 5.17 Samples and demo

- [ ] **Quickstart sample**: rebuild it on the current setup. Use `PoetixDialogueBox` + `DialogueStarter`, delete `QuickstartDialogueTrigger.cs` (it duplicates the starter, uses `DeveloperDebugHUD.IsEditingTextField` instead of `DialogueInput`, and has a `speakerPortrait` field that portraits on the story replaced), and set portraits on the story.
- [ ] **Demo project** (`PoetixDemo/`): replace the separate runner and UI objects with the package prefab. Assign portraits. Stop building the dialogue hierarchy in `SampleSceneBuilder`; a scene rebuilt by it today uses the fallback theme's sounds, not the demo's own dialogue sounds. Keep its HUD and toasts separate, and ideally rebuild the HUD gold counter with Story Variable Event (5.3) as a showcase.
- [ ] Possibly a "Dialogue UI Gallery" sample: one story, every theme and layout, switchable at runtime.
- [ ] Possibly a "Custom UI" sample: the events example from the docs.

### 5.18 Docs

**Finding:**
- QUICKSTART is one 677-line file with marketing-style headings ("Studio-Grade", emoji).
- README test counts are out of date: CI says 344, there are about 420 tests.
- `package.json` `documentationUrl` is a relative path; the Package Manager probably needs a full web link.

Planned pages:

| Page | Covers |
|---|---|
| Getting started | Install, Create Dialogue Box, assign the story, play. Five minutes. |
| The Dialogue Box | Every Inspector section, themes and layouts, player settings, locked choices, auto advance, input keys. |
| Themes | THEMING.md, plus customizing pieces and the Style Library (5.13). |
| Starting a conversation | Code first, then Dialogue Starter and Dialogue Area (5.4). |
| Pausing your game | `DialogueState`, `DialogueInput` (5.5). |
| Reacting to the story | Events, `WatchVar`, Story Variable Event, constants (5.3, 5.15). |
| Building your own dialogue UI | The Dialogue Manager on its own, `Poetix` events and calls, `ChoiceDisplayBuilder`, a full example (5.2, 5.14). |
| Saving, loading and scenes | 5.7. |
| Characters and images | Portraits, storage, replacing, sync (5.9). |
| Cloud sync | 5.10. |
| Debugging | Debug menu, Show Debug Info, strict mode, validator, Story Inspector. |
| Writing stories for Unity | Silent lines, auto-choice beats, templates, conditions (for writers, links to the app docs) (5.6). |
| API reference | Generated from XML comments, or a maintained table. |

Tasks:
- [ ] Split QUICKSTART into the pages above. Plain headings, the app's wording, no IDs.
- [ ] Rewrite the README as a short overview with links, and fix the test counts (or remove them).
- [ ] Set `documentationUrl` to the hosted docs.
- [ ] Review the XML doc comments of every public member (they show in IDE tooltips).
- [ ] Update `Runtime/Core/README.md` for the pure C# use.

### 5.19 Tests and CI

**Finding:**
- CI (`.github/workflows/ci.yml`) runs only the Core tests with .NET 8.
- Unity play-mode and prefab tests are never run automatically.
- Version checks across Unity 2021.3 to 6.6 are done by hand.

Tasks:
- [ ] Run Unity tests in CI (for example game-ci), with at least 2021.3 and the newest 6.x.
- [x] First play-mode tests in `Poetix/Tests/PlayMode` (2026-10-24): the built-in box through the public events, a custom UI with events only, `WatchVar`, `BlockInput` with clicks. They pass in Unity 2021.3.45f1 and 6000.6.6f1 (throwaway projects with `"testables": ["com.poetix.sdk"]`).
- [ ] More play-mode tests: portraits, locked choices shown greyed out, input devices, resolutions, reduced motion, Keep Between Scenes.
- [ ] Tests for the new work: `WatchVar`, Story Variable Event, scene changes, save/load after a story edit, scene folders.
- [ ] Rename the CI step "Run Automated Tests (344 Tests)".

### 5.20 Release

- [ ] Version: decide between 1.0.0 and 2.0.0 (`package.json` says 2.0.0 and the `[Unreleased]` changelog is very large). Then tidy the changelog for the first public release.
- [ ] Check the bundled DLLs (`System.Text.Json`, `System.Memory`, etc. in `Runtime/Plugins`) for clashes with other packages that ship the same DLLs. This is a common Unity problem. Consider Unity's own Newtonsoft package or `overrideReferences` in the asmdef.
- [ ] Check every supported Unity version (2021.3 to 6.6), Built-in, URP and HDRP, Input System only, old Input Manager only, and both together.
- [ ] Build checks: IL2CPP with code stripping (`link.xml`), WebGL, mobile.
- [ ] Update the Asset Store listing (`ASSET_STORE_LISTING.md`), screenshots of all six themes, and `Third Party Notices.md`.
- [ ] `PackageExporter`: check the `.unitypackage` export and that `Samples~` and `Tests~` are handled correctly.

---

## 6. Not planned

Until the Poetix app supports these:
- Localization (`enableI18n`).
- Voice lines (`enableVoiceover`).
- Portrait variants and emotions.
- Inline text tags.
- Per-character colors.
- Requirement tags on locked choices ("NEED 50G"). The user decided the debug display is enough.

---

## 7. Suggested order

Updated 2026-10-31. API cleanup (5.2), `WatchVar` (5.3) and the SDK side of 5.6 and 5.7 are done.

1. **Build the decisions that change the Inspectors:** automatic character images (5.9), story constants (5.15) and the standalone Dialogue Manager (5.14). They share one story postprocessor, so build 5.9 and 5.15 together.
2. **Inspector and menu detail pass** (5.1 A).
3. **Theme tuning pass** (5.1 B), then the **minimal theme** and any other new themes (5.13).
4. **Starting helpers bundle** (5.4): click/tap mode, ready-made objects, Dialogue Starter Inspector.
5. **Story Variable Event** and the rest of 5.3, and what's left of the API (5.2).
6. **Samples and demo** (5.17).
7. **Docs** (5.18), written once the API and Inspectors are stable.
8. **Cloud sync** (5.10) and **scene folders** (5.11), which need app work, so they can be designed alongside.
9. **Authoring tools** (5.16), **CI** (5.19), **release** (5.20).

---

## 8. Working notes

### Local test project
`PoetixTest/` (git-ignored) is a Unity **6000.6.6f1** URP project that references the package with `file:../../Poetix`. It uses the **Input System only** (`activeInputHandler: 1`) and has one story, `Assets/PoetixTest.poetix`. Use it for quick visual checks; batch verification still runs in throwaway projects.

### Regenerating the built-in prefabs and themes
Prefabs must be generated with the **oldest supported Unity (2021.3.45f1)**, because newer versions upgrade older assets but not the reverse.
1. Create a throwaway project **outside the repo, on a short path** (Unity 6 fails on long Windows paths).
2. Write its `Packages/manifest.json` to reference `file:<repo>/Poetix`, `com.unity.ugui`, `com.unity.textmeshpro` 3.0.6, and `com.unity.inputsystem`.
3. Add TMP Essential Resources by extracting `Library/PackageCache/com.unity.textmeshpro@3.0.6/Package Resources/TMP Essential Resources.unitypackage` (a gzipped tar) into `Assets/`. `AssetDatabase.ImportPackage` finishes too late in batch mode.
4. Run the themes first (the prefab starts with Modern Minimal applied), then the prefabs:
   ```
   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod PoetixSDK.Editor.DialogueThemeBuilder.RebuildBuiltInThemes -logFile <log>
   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod PoetixSDK.Editor.DialoguePrefabBuilder.RebuildBuiltInPrefabs -logFile <log>
   ```
   Theme previews (`DialogueThemePreview.SaveBuiltInPreviews`) need a graphics device, so leave out `-nographics`.
5. Existing prefab files are overwritten in place, so their GUIDs stay the same. For a **new** prefab, copy the GUID from its `.meta` into a constant in `DialoguePrefabBuilder` and add it to `BuiltInPrefabTests`.
6. The builder clears the manager's story so the package prefab never points at a project's story (`BuiltInPrefabTests` checks this).

### Theme art
- Theme art comes from re-runnable Python scripts in an earlier session's scratchpad (`prep_theme_assets.py`, `prep_library.py`, `prep_theme_details.py`, `prep_new_themes.py`). Copy them into the repo (for example `tools/theme-art/`) before that scratchpad is lost.
- Sources, including fonts, are in the git-ignored `ThemeSources/`.
- No Unity Asset Store assets (their license forbids redistribution). Kenney art and sounds are CC0, fonts are SIL OFL, and all of them are listed in `Third Party Notices.md`.

### Useful facts
- TMP script GUIDs and the LiberationSans SDF font GUID (`8f586378b4e144a9851e7b34d9b748ee`) are identical in Unity 2021 (TMP 3.0.6) and Unity 6 (ugui 2.x), so prefabs referencing them work in both.
- Shipped TMP font assets were rewritten by Unity 6.6 in a format 2021.3 can't read. Themes therefore reference font files, and `ThemeFonts` builds the font assets in memory. `NoTextMeshProFontAssets_AreShipped` guards this.
- `[Header]` attributes were removed from `DialogueBox` because the custom Inspector draws its own sections.
- Unity 6.5+ turns instance-ID APIs into compile errors. Use `#if UNITY_6000_5_OR_NEWER` with the EntityId APIs (see `PoetixHierarchyIcons`).
- Core tests run with `dotnet test "Poetix/Tests~/Poetix.Tests.csproj"`. They cover Core only. `PackageIsolationTests` and `BuiltInPrefabTests` read package files directly.
- To compile the Unity assemblies without opening Unity, copy the Unity-generated `.csproj` files from `PoetixDemo/` and make their relative `HintPath`/`Compile` paths absolute.
- The app's simulator is `poetix-app/features/sceneSimulator/manager.ts` (with `interpolateText.ts`). The SDK's `SceneSimulatorManager` mirrors it, and `Tests~/Conformance` checks both against the same cases.
