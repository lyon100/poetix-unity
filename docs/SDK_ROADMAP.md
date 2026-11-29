# Poetix SDK Roadmap

Internal planning doc for the Poetix Unity SDK (`com.poetix.sdk`). It lists everything the package contains, what is done, and what is left before release, so work can resume without re-deriving context. It replaces `DIALOGUE_UI_ROADMAP.md`, which covered only the dialogue box. Not shipped with the package.

*Last updated: 2026-11-29. The SDK and the Unity docs are done; what's left before launch is in [7. Launch checklist](#7-launch-checklist).*

---

## Contents

1. [Goal and principles](#1-goal-and-principles)
2. [Decisions already made](#2-decisions-already-made)
3. [What the package contains](#3-what-the-package-contains)
4. [Done so far](#4-done-so-far)
5. [Work left](#5-work-left), one section per area (5.1 to 5.21)
6. [Not planned](#6-not-planned)
7. [Launch checklist](#7-launch-checklist)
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
- **"Narrator" is never a default.** A line with no character shows no name and no portrait, everywhere (dialogue box, Story Viewer, debug menu).
- **Debug features stay off by default**, as two separate switches (Show Failed Conditions, Debug Menu).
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
| **UI** (`Runtime/UI`) | `DialogueBox` and its internal pieces (animator, typewriter, input, choice list), `DialogueChoiceButton`, themes, layouts, `DialogueAudioConfig`, `PoetixDebugMenu`, built-in prefabs | Mostly done |
| **Editor** (`Editor`) | Inspectors for Dialogue Box, Dialogue Manager, Dialogue Starter, theme and story; Story Viewer window; story importer; portrait importer; constants menu; prefab and theme builders; hierarchy icons; TMP Essentials setup; package exporter | Dialogue Box Inspector and Story Viewer done, the rest not |
| **Around the package** | Quickstart sample, `PoetixDemo/` project, tests (`Tests~`), CI, README, QUICKSTART, THEMING, CHANGELOG, Asset Store listing | Mostly out of date |

### Menus today

| Menu | Items |
|---|---|
| **Tools > Poetix** | Create Dialogue Box, Story Viewer, Documentation, Developer > Rebuild Built-in UI Prefabs / Rebuild Built-in Themes |
| **GameObject > Poetix** (Hierarchy right-click) | Dialogue Box, Dialogue Manager, Dialogue Area |
| **Assets > Poetix** (Project right-click) | Open in Story Viewer |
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
  - The Story Viewer was fixed and reorganized.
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
- **Story follow-ups (2026-10-31).** Automatic character images, opt-in story constants, and the standalone Dialogue Manager (5.9, 5.14, 5.15), with edit-mode tests in `Tests/Editor`.

---

## 5. Work left

Each area lists what was found, the tasks and the open questions. Tasks are checkboxes; open questions need a decision from the user before work starts.

### 5.1 The two big passes

These are the two main remaining jobs on what is already built. They go one item at a time with the user, by eye, down to the small details.

**A. Inspector and menu detail pass.** Tooltips and labels match the app's wording, sections and order make sense, warnings help, nothing shows an ID. User-facing text says a story is *added* or *updated* rather than *imported*, since dropping a file in a folder isn't an import to the user (decided 2026-10-31).

- [ ] **Story asset Inspector** (5.14).
- [ ] **Dialogue Manager Inspector** (5.14).
- [ ] **Theme Inspector.**
- [ ] **Dialogue Box Inspector.** Audio and Text & Pacing (was Playback) are decluttered (5.12). Check every tooltip against the app's wording.
- [ ] **Story Viewer window.** Check how a character with an empty name is shown, and how lines with no character are shown (no name, never "Narrator"). Check a story with zero roots and a story with several roots.
- [ ] **Debug menu** (`PoetixDebugMenu`). Check it at small and large resolutions and with each theme, and check its keyboard focus against `DialogueInput`.
- [ ] **Menus** (5.14).

The Dialogue Starter Inspector is tuned with the starting helpers (5.4).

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

**Decided (2026-11-02):**
- **One component**, `DialogueStarter`, with modes. No separate Trigger or Area components: they would duplicate the story, beat, Play Once, events and manager lookup. The variety comes from ready-made objects in **GameObject > Poetix**, which are presets of the same component.
- **A new mode, When clicked** (mouse or touch). By default it works only while the player is in range (RPGs are the more common case). An option allows clicking from anywhere (point-and-click games).
- **No prompt label by default.** The Prompt slot stays. An optional default prompt can be added from the Inspector, with its text following the interact key.
- **Repeat visits are the story's job.** "The second time, start from…" is done with conditions and branches in the app, not a field on the starter.
- **Saving a starter's state is the game's job.** Saves hold story data and variables, not scene objects. Play Once stays as a within-session setting (a walk-in area shouldn't replay each time the player steps back in), and its tooltip says it resets on load. The no-code way to make it permanent is a story variable plus a condition on the beat. `HasPlayed` stays public for games that save it themselves.

**How a user adds it to their own character:** the NPC they built (sprite or model, Animator, solid collider) gets a child object with a trigger collider (the talking range) and the `DialogueStarter`. The child keeps the trigger separate from the solid collider. Animations hook into the starter's events (Dialogue Started → `Animator.SetBool("Talking", true)`). Two routes lead there:
- Right-click the NPC in the Hierarchy > **Poetix > Talking Character** adds the range as a child of it.
- **Add Component > Poetix > Dialogue Starter** on the NPC, and the Inspector's existing fix buttons add the trigger.

The ready-made objects created on their own are placeholders: the user drops their art under them, or drags the range object onto their character.

**Ready-made objects (GameObject > Poetix):**
```
Dialogue Box
Dialogue Manager            (for your own UI)
──────────
Talking Character           (Interact key in range)
Clickable Character         (When clicked)
Dialogue Area               (When the player enters, Play Once)
```
2D or 3D follows the Scene view, as Dialogue Area does today. When the right-clicked object is selected, the item adds the range as a child of it.

**When clicked, how it works:**
- **Its own raycast, once per frame for all starters** (like `PressWinner`), reading the pointer through `DialogueKeys`. `OnMouseDown` doesn't fire with the Input System only, and the Event System route needs a Physics Raycaster on the camera that users don't know to add.
- **A click doesn't count** when it's over UI (`IsPointerOverGameObject`), while `DialogueInput.IsBlocked` is on, or while a conversation is playing.
- **Trigger colliders are ignored**, so clicking inside the talking range doesn't count. The click has to hit the character's own collider: the starter's object, its parent or its children.
- **Pointer Enter / Pointer Exit events**, so games drive their own highlight or cursor. The SDK has no built-in highlight.

Tasks:
- [ ] Docs: open the "Starting a conversation" page with "your game decides". Show the code path first (`StartDialogue`), then the no-code helpers, then "adding it to your own character".
- [x] Add the **When clicked** mode, its **Only in Range** option (on by default), and the pointer events (done 2026-11-02, play-mode tests in `Tests/PlayMode/PoetixStarterTests.cs` with a simulated mouse, passing in Unity 6.6; compiles in 2021.3 with the old Input Manager). Still to check by hand: touch, the old Input Manager at play time, and a UI button over the character.
- [x] Ready-made objects: **Talking Character** and **Clickable Character**, and update **Dialogue Area** (done 2026-11-02, `DialogueStarterCreator`). A right-clicked object gets a **Talk Range** child; 2D or 3D follows what it already has, otherwise the Scene view. With nothing right-clicked, the placeholder has a solid collider but no visuals. Check by eye in the Editor.
- [ ] Optional default prompt: a **Create Prompt** button in the Inspector that adds a small world-space label whose text follows the interact key or action. Decide the wording and look.
- [ ] Scene view Gizmo: the range, the Poetix icon, and the beat name as a label.
- [ ] Review the Dialogue Starter Inspector like the Dialogue Box one: modes, setup warnings, events, the interact-key toggles matching the Dialogue Box key toggles, and the Play Once tooltip (resets on load).
- [ ] The Quickstart sample has its own trigger script that duplicates `DialogueStarter`. Replace it (see 5.17).
- [ ] Play-mode tests for the other modes (walk in, interact key). The click tests are done.
- [x] Fixed: the interact-key press that ends a conversation could start it again in the same frame, depending on script order. `DialogueState.LastEndedFrame` guards both the key and clicks (5.5 noted the same problem for the game's own interact).
- A simple player for trying things out belongs in a sample, not the package.

Open question:
- **Starting with the scene** stays on the Dialogue Manager (Play When Scene Starts) for now, with no matching starter mode, so there are no two ways to do the same thing. A starter always needs a Dialogue Manager in the scene. Revisit if a scene needs several intro conversations.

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
- [x] Story Viewer: "<empty line: not shown in the game; its results still apply>" (or "…not shown in the game"). Cleanup still lists empty lines that change nothing (a warning-level note, never an error).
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

**How it works (built 2026-10-31):**
- `StoryImportWatcher` notices imported `.poetix` files and `StoryAutoImport` processes them once the Editor is idle. An importer must not download anything, so `StoryImporter` only stores the result. Anything that writes a `.poetix` file takes the same path, so cloud sync (5.21) would too.
- The image goes to `Assets/Poetix/Portraits/<story file name>/<character ID>.png` (or `.jpg`) as a normal project asset, so it is committed with the project and included in builds. Nothing is fetched while the game runs.
- The link between character and sprite is in the story's `.meta` (`StoryImporter.portraits`). The image's source URL is in its own import settings (`userData`), so an unchanged image uses no network.
- An image changed in the app replaces the file and keeps settings changed on it. A removed image or deleted character removes the portrait and the downloaded file, but never a sprite this importer didn't save.
- `SetPortraits` re-imports only when something changed, so a second pass ends the loop. A fresh clone uses no network.
- Downloads run in the background (Unity's `Progress` API). A failure logs one Console warning, and the story Inspector shows the problem with **Try Again**.
- The queue is kept in `SessionState`, so work stopped by a script reload starts again. It waits while compiling or in Play Mode, and is skipped in batch mode.
- Images that aren't PNG or JPEG are requested again from Cloudinary as PNG (`f_png`). An image elsewhere in another format gets a clear message.
- File names keep the character ID (decided): it stays the same when a character is renamed, and these files aren't meant to be edited by hand.

Done:
- [x] Tests: `Tests/Editor/StoryAutoImportTests.cs`, using data URIs so they need no network. They pass in Unity 2021.3 and 6000.1. A one-off run with the real Cloudinary images in 6000.1 also passed (5 of 5 images, and a second pass changed nothing).
- [x] Removed the Dialogue Box's Import button, **Assets > Poetix > Import Character Portraits**, the sprite fields on the story, and the sprite-name lookup (the app's schema only allows an https link or empty). The `data:` branch stays because the tests use it.

Left:
- [ ] Check by eye in the Editor: import a story, watch the images arrive, and try it offline.
- [ ] Check the texture settings for a new image: max size, compression, and the sprite mesh type for portraits with masks.

Not needed: downloading the story thumbnail. The game doesn't use it, so it would only add a file to the project. The story Inspector keeps showing it from its link.

### 5.10 Cloud sync

Moved to 5.21, after launch. The section number stays free so other references keep their meaning.

### 5.11 Scene folders in the story file

**User's note:** add the basic structure for scene folders, even before knowing how many levels are allowed, so the JSON is ready.

**Finding:**
- `Scene` has only `id` and `name`, and beats have a `sceneId`.
- The app has story folders (`FolderList`) but no scene folders yet.

Tasks:
- [ ] Agree on the JSON with the app first. For example, `scenes[].parentId` (nested to any depth, tree built in code) or a `folders[]` list with `parentId` plus `scenes[].folderId`. Make the fields optional so current files still load.
- [ ] Parse them into `Scene` (and `Folder` if used); add `Story.GetSceneTree()` or similar.
- [ ] Use them in the Story Viewer and in the beat dropdown (`BeatPicker` grouped by folder > scene > beat).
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

- [x] **Text without a panel** (user's note: for subtitles and passing remarks; done 2026-11-02). Done as a layout setting, not a theme, so it works with every theme: **Show Panel** (off in the Subtitles preset) hides the panel, outlines the text with a dark halo (lightening text meant for a panel), and fits the invisible box to each line. Passing remarks themselves are left to the Dialogue Starter. Maybe a world-space "bark" option later (text above a character's head).
- [x] **Visual Novel portrait** fixed (done 2026-11-02): stands on the box's top edge, lined up with the text and sized to the image; the line keeps the full width and a name on the edge moves beside the portrait; box back to normal height.
- [ ] **Customizing theme pieces** (user's question: are the ribbon and similar parts customizable?). Each piece (name plate, decoration, corner ornaments, portrait overlay and backdrop, continue button) is a sprite + tint in the theme, so **Customize** and then replacing the sprite works. Check that every piece of every built-in theme can be replaced this way, and document it.
- [ ] **Style Library** (user's question: how is it used?). The theme Inspector has **Show Style Library**. Write how to use it: pick a panel or prompt, drag it into a theme slot, tint it.
- [ ] Drop cap (Fantasy mockup), which needs the first lines laid out in two passes. Low priority.
- [ ] Possible later themes: Sci-Fi Terminal, Cozy Storybook, Noir. Possible later: material presets (outline, shadow) for the built-in fonts, and a per-theme number-hint color.
- [ ] `DialogueBox.cs` is about 1,500 lines, most of it settings and tooltips. Split it further only if it gets in the way.

### 5.14 Remaining Inspectors and menus

These are the structural changes. The small details come in the Inspector pass (5.1).

- [x] **Dialogue Manager on its own** (confirmed and built 2026-10-31): a supported setup, mainly for custom UIs. Added **GameObject > Poetix > Dialogue Manager**. With no box, its Inspector now explains the custom UI calls instead of warning. The box and the manager Inspector already share their drawing code (`DialogueManagerGUI`), and the play-mode custom UI test uses a manager alone. Its wording gets tuned in the Inspector pass (5.1).
- [ ] **Dialogue Starter Inspector** (with the bundle in 5.4).
- [ ] **Story asset Inspector** (`StoryAssetEditor`): read-only characters and constants are in (5.9, 5.15). Still to do: use the same section style as the Dialogue Box, in the Inspector pass (5.1).
- [ ] **Menus** (user's note: clean the menus in the Hierarchy and Tools):
  - **Tools > Poetix**: Create Dialogue Box, Story Viewer, then Documentation. Nothing else (decided 2026-11-02).
  - [x] **Remove the Developer submenu** (decided and done 2026-11-02). Its two rebuild items are only for SDK maintainers, and they run in batch mode with `-executeMethod` (see 8), which doesn't need the menu. Keep the public static methods.
  - **Documentation** opens the hosted docs once they exist (5.18). It opens poetix.app/docs/unity-quickstart.
  - **GameObject > Poetix**: Dialogue Box, Dialogue Manager, a separator, then Talking Character, Clickable Character and Dialogue Area with the bundle in 5.4.
  - **Assets > Poetix**: Open in Story Viewer.
  - Check the menu order numbers so Poetix items group together.

### 5.15 Story constants generator

**What it's for:** beats and variables are named in the app, but code refers to them as text, and the C# compiler can't check text. `Poetix.Play("Boss Reveal")` with a typo, or after a writer renames the beat, only shows up when that line of code runs.

```csharp
Poetix.Play(StoryBeats.BossReveal);   // autocomplete, and a compile error if the beat is gone
```

**Decided (2026-10-31): keep it, opt-in.** It's a small feature that catches a real problem, because the names live outside the code. It only helps people writing code, so it stays out of everyone else's way.

**How it works (built 2026-10-31, `StoryConstantsFile`):**
- A project gets no file until someone clicks **Generate** under **Constants for Code** on a story. The file goes to `Assets/Poetix/Generated/<Story>Constants.cs`.
- From then on it updates through the same post-import step as images (5.9), and writes only when something changed, so an unchanged story causes no recompile.
- The file is tracked by GUID in the story's import settings, so it can be moved, for example next to an assembly definition. Deleting it stops the updates.
- Class names always start with the story's file name (`RubensBeats`) and are fixed when the file is created, so renaming the story or adding another one doesn't change them.
- **A beat renamed or removed in the app becomes a compile error**, which stops the project from entering Play Mode. That's the purpose of the feature, and the story Inspector says so.
- The story Inspector warns about beats with the same name, since `Play` can't tell them apart.
- Scene constants are gone, since nothing takes a scene ID. Character constants hold IDs, for comparing with `line.CharacterId`.

Done:
- [x] One code path. Removed **Tools > Generate Story Constants** and **Assets > Poetix > Generate Story Constants**.
- [x] Tests for following the story, an unchanged story, a moved file and a deleted file, and for names with emoji, leading digits and C# keywords.

Left:
- [ ] Duplicate beat or variable names get `_2` in story order, so reordering could swap which one a constant means. Consider a stable rule if this matters in practice.
- [x] Docs: QUICKSTART's examples still use a story called `Story` (`StoryBeats`) and say so. Fixed in the docs split (5.18): the guides use names, or constants named after the story file.

### 5.16 Authoring tools

- [ ] Creation wizard: layout, theme, behavior, editable copy, debug menu.
- [ ] A preview mode: play a story in the Scene/Game view without entering Play Mode, or a "play from this beat" button in the Story Viewer.
- [ ] Possibly behavior presets (for example "Visual Novel": auto-advance option, history; "Action RPG": no click to advance). They would be presets of settings, not a new asset to assign.

### 5.17 Samples and demo

- [ ] **Quickstart sample**: rebuild it on the current setup. Use `PoetixDialogueBox` + `DialogueStarter`, delete `QuickstartDialogueTrigger.cs` (it duplicates the starter, uses `PoetixDebugMenu.IsEditingTextField` instead of `DialogueInput`, and has a `speakerPortrait` field that portraits on the story replaced), and set portraits on the story.
- [ ] **Demo project** (`PoetixDemo/`): replace the separate runner and UI objects with the package prefab. Assign portraits. Stop building the dialogue hierarchy in `SampleSceneBuilder`; a scene rebuilt by it today uses the fallback theme's sounds, not the demo's own dialogue sounds. Keep its HUD and toasts separate, and ideally rebuild the HUD gold counter with Story Variable Event (5.3) as a showcase.
- [ ] Possibly a "Dialogue UI Gallery" sample: one story, every theme and layout, switchable at runtime.
- [ ] Possibly a "Custom UI" sample: the events example from the docs.

### 5.18 Docs

**Finding:**
- QUICKSTART is one 677-line file with marketing-style headings ("Studio-Grade", emoji).
- README test counts are out of date: CI says 344, there are about 420 tests.
- `package.json` `documentationUrl` is a relative path; the Package Manager probably needs a full web link.

Planned pages, on poetix.app/docs (slugs fixed in poetix-app's `app/(root)/docs/guides.ts`, since the editor links to them). The website is the documentation; QUICKSTART.md becomes a short offline start that links there.

| Page | Covers |
|---|---|
| `export-and-sync` (app section) | Download a `.poetix` file vs. a sync key; live draft vs. snapshots; replacing a key. Engine-agnostic. |
| `unity-quickstart` | Install, add the story, Create Dialogue Box, a Dialogue Starter on a character, play. Five minutes. |
| `unity-importing-and-syncing` | Add Story from Poetix, versions per file, updates, the story Inspector, constants for code. |
| `unity-dialogue-starter` | Triggers (key in range, click, area), picking a beat, Inspector events. Links to code for the rest. |
| `unity-dialogue-box` | Input keys, advancing and choices, skip, typewriter and auto advance, sounds, portraits, locked choices, events. |
| `unity-themes-and-layouts` | Built-in themes, making one, layouts, switching at runtime, player settings. Concepts; the Inspector covers each setting. |
| `unity-scripting` | The conversation's lifecycle, `Poetix`, starting and stopping, pausing the game (`DialogueState`, `BlockInput`), events. |
| `unity-variables-and-saving` | `GetVar` / `SetVar` / `WatchVar`, variables across conversations and scenes, save and load. |
| `unity-custom-ui` | Your own UI from `LineReady` / `ChoicesReady`, `Continue` / `Choose`, a full example. |
| `unity-debugging` | Story Viewer, Debug Menu, debug modes, validator warnings. |
| `unity-api-reference` | Generated from XML comments, or checked against them each release. |

Left to the Inspector and the reference for now: each theme setting, layout prefabs that work with themes, audio config details, typewriter timing, choice input safety, Poetix.Core in plain .NET, and the SDK's own tests. Writing rules (silent lines, auto-choice beats, templates, conditions) link to the app's guides.

Tasks:
- [x] Split QUICKSTART into the pages above. Plain headings, the app's wording, no IDs. QUICKSTART.md is now the five-minute start, offline, with links to the pages.
- [x] Rewrite the READMEs as short overviews with links (2026-11-29): no comparison table, no coverage or test-count badges, only claims that are checked. `CONTRIBUTING.md` and the changelog were tidied the same way.
- [x] Set `documentationUrl` to the hosted docs.
- [x] Add `[HelpURL]` to the components (Unity's **?** icon on the component opens the page), and point `PoetixDocs` and the Dialogue Manager's **Using Your Own UI** button at the web pages. The links are in `Runtime/Unity/PoetixDocsUrls.cs`; the slugs are fixed in poetix-app's `app/(root)/docs/guides.ts`.
- [ ] Review the XML doc comments of every public member (they show in IDE tooltips).
- [x] Update `Runtime/Core/README.md` for the pure C# use (2026-11-29, code samples checked against the API).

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
- [x] Rename the CI step "Run Automated Tests (344 Tests)" (now "Run Core Tests").

### 5.20 Release

- [x] Version: **1.0.0** (decided 2026-11-29). The changelog is one "first public release" entry; the earlier history is in git. Set its date when releasing.
- **Distribution (decided 2026-11-29):** the Git URL from the public GitHub repo, and a `.unitypackage` on itch and GitHub Releases. The Asset Store comes after launch.
- [ ] Check the bundled DLLs (`System.Text.Json`, `System.Memory`, etc. in `Runtime/Plugins`) for clashes with other packages that ship the same DLLs. This is a common Unity problem. Consider Unity's own Newtonsoft package or `overrideReferences` in the asmdef.
- [ ] Check every supported Unity version (2021.3 to 6.6), Built-in, URP and HDRP, Input System only, old Input Manager only, and both together.
- [ ] Build checks: IL2CPP with code stripping (`link.xml`), WebGL, mobile.
- [ ] Update the Asset Store listing (`ASSET_STORE_LISTING.md`), screenshots of all six themes, and `Third Party Notices.md`.
- [ ] `PackageExporter`: check the `.unitypackage` export and that `Samples~` and `Tests~` are handled correctly.

### 5.21 Cloud sync (after launch)

**Decided (2026-10-31):** this waits until after launch. Until then, stories reach Unity by exporting a `.poetix` file from the app. The old Cloud Sync window and the story's sync section were removed, because they only fetched a raw link that the app doesn't offer. They are in git history (`StoryCloudSyncWindow`, `StoryCloudSyncUtility`). Sync will be in the free tier for now.

**First plan (replaced below by one sync key per story): a code from the app, pasted into Unity** (the user's idea).
- The app offers a read-only code in two places: next to the current draft (always the latest) and next to a snapshot (that version). To switch versions, paste a different code.
- Only people who can edit the story can create a code. The app stores only a hash and lists codes so they can be revoked. A publication's token is a similar model to start from.
- Unity keeps the code on each machine (EditorPrefs), never in `Assets/`, because a public repo would expose the whole story. Each teammate pastes it once.
- Removing someone from a story doesn't stop a code they already have, so it has to be revoked.

**The sync itself:**
- A new plain route such as `GET /api/sdk/v1/story`, with the code in a header. tRPC wraps its responses and expects a browser login, so it can't be used. The route reuses `storyExportService.getExport` and returns the same JSON as the exported file.
- A hash of the export as its ETag, so Unity can show **Update available** cheaply. The story's `updatedAt` may not reflect beat edits, since beats are stored separately.
- Unity overwrites the `.poetix` file, and images and constants follow through the normal post-import step (5.9, 5.15).
- Updates are manual, so a writer's half-finished edit never reaches the game alone. A failed update changes nothing: if the story has errors or a newer `formatVersion` than the SDK supports, the file stays and the message says why.
- Sync only pulls, and the app stays the source. Dropping in a `.poetix` file keeps working with no code.

**Snapshots in the app, to keep in mind:** `refresh` overwrites a snapshot's content, so a snapshot is fixed only until someone presses it. They can be deleted, each story has a limit of 20, and they have only dates, no names.

**To decide later: connecting an account instead of, or as well as, codes.**
- Connect to Poetix in Unity, approve in the browser, and Unity receives a revocable read-only token stored on that machine.
- It adds a story list in Unity, one login for all stories, and access that stops as soon as someone is removed from a story.
- It costs more: a connection flow, an approval page, a settings page and more routes.
- Starting with codes doesn't block it, since the export route stays the same.

**Decided (2026-11-03):** codes, not account connection. Revoking is done by hand: when someone leaves, revoke the code they had and give the others a new one. Codes are stored hashed (one-way), so the app shows a code only once.

**Decided (2026-11-03, later): one sync key per story, the version pinned per file.** Per-version codes meant everyone pasted a new code to switch snapshots, and a teammate with an old code could roll a committed file back. Now each story has one key (`pxs_…`), kept per machine under the story's ID, and each `.poetix` file's committed link pins its version (`versionId`: `draft` or a snapshot). So a project can hold several versions of a story side by side, "Update" always gets the file's own version, and a key for another story (even one with the same title) is refused. The contract and the SDK changes are in [`CLOUD_SYNC_SDK_PLAN.md`](CLOUD_SYNC_SDK_PLAN.md); the app's side is in the app repo (`docs/CLOUD_SYNC_APP_PLAN.md`).

Tasks:
- **App side** (done in poetix-app): sync key per story (regenerate, turn off), `GET /api/sdk/v1/versions` and `GET /api/sdk/v1/story?version=…&engine=unity`, snapshot names.
  - [ ] Update `CLAUDE.md`'s note about Cloud Sync, which describes the removed SDK code.
- **SDK side** (`StorySyncClient`, `StorySync`, `StorySyncWindow`, the **Updates from Poetix** section in `StoryAssetEditor`, link fields in `StoryImporter`, `Tests/Editor/StorySyncTests.cs`)
  - [x] **Add Story from Poetix**: a known story or a pasted sync key, then **Get Versions**, a version (Live draft or a snapshot by name), a folder, and **Add to Project** as `{Title} - {Version}.poetix`, or **Update It** when that version is already in the project. Stories with the same title are told apart by the end of their key.
  - [x] On the story: version, last updated, **Up to date** or **Update available** (checked at most every 5 minutes), **Update**, **Check for Updates**, **Change Version...** (same file, renamed if it still has the automatic name), **Open in Poetix**. No key on this machine or a key that stopped working shows a key field (**Save Key**, checked against the story) in place of the buttons; a deleted snapshot leaves only **Change Version...**. An unlinked file is linked with a key and a version.
  - [x] Clear errors: offline, key changed or sync turned off, deleted story, deleted snapshot, no beats, rate limited, format version newer than the SDK, story with problems, key for another story. Each leaves the file unchanged.
  - [ ] Check by eye against the real app (steps in `CLOUD_SYNC_SDK_PLAN.md`, "Check by hand").
- [x] Docs: the workflow in `QUICKSTART.md` ("Before You Start: Add Your Story"), and that nothing changed locally is kept; the app is the source.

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

## 7. Launch checklist

Written 2026-11-29. The SDK and the Unity docs are done. **The product is ready, but how it's presented isn't yet**: the work left is mostly art, video and copy. The launch is an itch page and Reddit posts for indie Unity devs and game writers, who judge the landing page, the GitHub README and the itch page within seconds.

**Decided (2026-11-29):**
- No AI-made art on anything visible at launch. The demo, the sample and the landing hero use one consistent, credited CC0 art set. These audiences tend to react badly to AI art, and itch asks creators to disclose it.
- Version 1.0.0; Git URL and `.unitypackage` (itch, GitHub Releases); Asset Store after launch (5.20).
- Credibility comes from showing the real tool working, honest early-access framing and a visible person behind it, never from showcase projects or testimonials that don't exist.
- Present the AI co-writer as optional (it proposes edits you approve). Lead with beats, testing and Unity.

**A. SDK repo text**
- [x] Root `README.md`, `Poetix/README.md`, `CHANGELOG.md` (one 1.0.0 entry), `package.json` (1.0.0, plain description), `Runtime/Core/README.md`, `CONTRIBUTING.md`, the CI step name, `PackageExporter`'s file name (2026-11-29).
- [ ] Add the theme GIF at the top of the root README (placeholder comment there) and the itch link once the page exists.
- [ ] LICENSE holder: "Poetix SDK Contributors" → the real name or company.
- [ ] Set the 1.0.0 date in the changelog at release.

**B. Art, demo and sample** (art by the user; wiring by Claude)
- [x] (2026-11-29, still to check by eye in Play Mode) Re-skin `PoetixDemo/` with one CC0 pack: done with Gothicvania Town + Cemetery, Rangerfox portraits (Kael, Varek; the Guardian has none), and a hand-drawn campfire and anvil. Credits in the demo README and `Art/Gothicvania/CREDITS.md`. Originally planned: (a Kenney pixel set fits; the themes already credit Kenney): background, character sheets, gate, portraits. Upload the portraits to the demo story in the app so they import automatically, and remove the old `Assets/Poetix/Portraits/ForsakenOutpost/*`. Credit the pack in `Third Party Notices.md` and the demo README.
- [x] (2026-11-29, still to check by eye in Play Mode) Rewrite the demo story and rename the demo **The Tower**. The story is now made in the Poetix app and synced by sync key (`Assets/Stories/The Tower.poetix`, constants `TheTowerConstants.cs`). It has an opening narration (Play When Scene Starts → Intro - Nightfall), a clear goal (find the vanished townsfolk, Kael's grandson Tomas), two framed ways through the gate (silvered blade or kindness), Karma from a free promise, and a portcullis that lifts when Gate Open is set.
- [ ] Rebuild the Quickstart sample (5.17): Dialogue Box + Talking Character, delete `QuickstartDialogueTrigger.cs`, CC0 background in place of `dark_fantasy_background.jpg`, and a README that follows the docs' quickstart.
- [ ] A theme/layout switcher in the demo (keys or a corner menu) that cycles the six themes and layouts at runtime. It makes the demo the theme gallery too (5.17).
- [ ] Retake the docs' theme screenshots with real portraits instead of grey silhouettes (`unity-comic-theme.png`, `unity-visual-novel-layout.png`, ...).

**C. Video and WebGL** (recorded by the user)
- [ ] A 15-second loop: one line in all six themes and a few layouts. For the README, itch, Reddit and the landing page.
- [ ] A 60–90 second workflow video, real screen capture with captions and no AI voice: write a beat in Poetix → sync key → Add Story from Poetix → Create Dialogue Box → Talking Character → Play → edit the line in Poetix → Update → the line changes. Upload it natively to Reddit, and to itch and YouTube; a muted loop on the landing page.
- [ ] A 5-minute quickstart tutorial on YouTube that follows `unity-quickstart` step for step, embedded at the top of that page.
- [ ] A WebGL build of the re-skinned demo for itch: Gzip with Decompression Fallback (or no compression), a 16:9 canvas with a fullscreen button, tested in Chrome, Firefox and Safari. Mention F1 (Debug Menu) on the page.

**D. Landing page and app** (poetix-app)
- [ ] Hero: replace the AI image `public/hero/game-screenshot.png` (it also has a typo, "heading the old tunnels", and comes from a different story than the graph) with a real Unity capture of the demo, from the same story as the graph, or a muted video loop. Consider moving AI after beats, testing and Unity in the subtitle.
- [ ] `UnitySection`: **Get the Unity SDK** (→ `/docs/unity-quickstart`), **Try the demo** (→ itch) and **GitHub** buttons, the theme loop, and the facts: an MIT SDK, sync, six themes and six layouts.
- [ ] FAQ: update the Unity answer (sync key or file, MIT SDK); add "Is the Unity SDK free / open source?", "Do I have to use the AI?" and "Which Unity versions?" (verified ones only).
- [ ] Footer: GitHub, itch and the community link. A short About or founder note.
- [ ] `EarlyAccessBanner`: "Early access: tell us what you're building", linking to the community.
- [ ] `unity-quickstart.tsx`: fix "from the app. drop the"; embed the tutorial video; "works with every render pipeline" only if HDRP is checked in E.
- [ ] Analytics: a server-side PostHog event when `/api/sdk/v1/story` serves a story (`sdk_story_synced`, first time or not), the real "started using Unity" signal. UTM-tagged links per channel (itch, each Reddit post).

**E. Pre-launch QA** (5.20)
- [ ] A clean-install matrix, following only the docs: Unity 2021.3, 2022.3 and 6.x LTS; Built-in and URP (HDRP only if checked, otherwise not claimed); Input System only / old Input Manager only / both. The README's Requirements list only what passes.
- [ ] Builds: IL2CPP with stripping, and WebGL. Mobile and consoles aren't claimed unless tested.
- [ ] DLL clash check next to `com.unity.nuget.newtonsoft-json` and a package bundling `System.Text.Json` / `System.Memory`.
- [ ] Install from the public Git URL on a clean machine path, and import the `.unitypackage` from `PackageExporter` into a fresh project, with the sample.
- [ ] End to end on production as a brand-new account: sign up → tutorial → sync key → Unity → Update.
- [ ] Cloud sync checked by hand against the real app (5.21).
- [ ] Before making the repo public: no secrets, `PoetixTest/` and `ThemeSources/` ignored, issue templates current. Then a GitHub Release `v1.0.0` with the `.unitypackage`.

**F. Launch** (the user)
- [ ] A soft launch to a few devs or one Discord; fix what they trip on (2–3 days).
- [ ] Itch page: the WebGL demo, the `.unitypackage`, the video, theme screenshots, a short install block, and links to the app and the docs. Listed as a Tool; the AI-disclosure field answered honestly (the app has an optional AI feature; the art isn't AI).
- [ ] Reddit, 2–3 days apart so fixes land between posts: r/Unity3D (Show-Off flair, native video), r/IndieDev, r/Unity2D, r/gamedev only in its self-promotion threads or as a "how I built it" post, and r/gamewriting. Write in first person, lead with the video, and answer every comment on the first day.
- [ ] A 1.0.1 in launch week, then the Asset Store (update `ASSET_STORE_LISTING.md` first; it still says 4 themes).

**Order:** A and the small D items now → B (it blocks C and the hero) → E → C, then the rest of D → F.

**After launch:** Story Variable Event and beat events (5.3), the history panel (5.8), scene folders (5.11), theme extras (5.13), authoring tools (5.16), Unity tests in CI (5.19), and the remaining Inspector and theme passes (5.1) if they haven't been done.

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
