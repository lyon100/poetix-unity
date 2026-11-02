# Poetix SDK API Inventory

Internal working doc for roadmap section 5.2 (API cleanup). It lists everything a game developer can use from code today, grouped by what they want to do, and marks problems with ease of use. Not shipped with the package.

*Snapshot of the API on 2026-10-24, before the cleanup. Sections 1 and 2 describe it as it was; section 4 tracks what has changed since (several members listed in section 2 are gone).*

Markers: ⚠️ ease-of-use problem · 🔁 duplicate of something else · 🗑️ obsolete or probably unneeded · 🔒 should probably not be public.

---

## 1. How code reaches Poetix today

A developer needs a different entry point for each kind of task:

| Entry point | Kind | Used for |
|---|---|---|
| `DialogueManager.Instance` or a serialized `DialogueManager` reference | Static singleton / reference | Start and stop, variables, history, save/load, most events |
| `DialogueBox.Instance` or a reference | Static singleton / reference | Box-only things: theme, layout, portraits, typing |
| `DialogueBox` statics | Static | Player settings (`TextScale`, `ReduceMotion`) 🔁 old "is open" API (`IsDialogueOpen`, `OnAnyDialogueOpened/Closed`) |
| `DialogueState` | Static class | Is a conversation playing, Started and Ended |
| `DialogueInput` | Static class | Blocking dialogue input |
| `DialogueStarter` | Component | Starting from a trigger or a key |
| `StoryAsset` | Asset | Story file and portraits |
| `SceneSimulatorManager` (Core) | Plain C# | Running a story without Unity (tools, servers, tests) |

⚠️ **Main problem.** To change one variable from a pickup script, a developer has to know about `DialogueManager`, then find it (`Instance` can be null before the box exists, or after a scene change while a replacement is coming), and only then call `SetVar`. The "is dialogue playing" question has three answers (`DialogueState.IsActive`, `DialogueManager.Instance.IsDialogueActive`, `DialogueBox.IsDialogueOpen`).

---

## 2. Everything, by task

### 2.1 Start, continue, stop

| API | On | Notes |
|---|---|---|
| `StartDialogue(StoryAsset story, string? beat = null, bool restart = false)` | DialogueManager | Returns false if a conversation is already playing |
| `StartDialogue(string? beat = null, bool restart = false)` | DialogueManager | Uses the assigned story; no beat means the root beat |
| `StartDialogue(IStartingBeatProvider provider, bool restart = false)` | DialogueManager | 🗑️ Only used by `StartingBeatSelector` |
| `StartConversation(StoryAsset, string? beat, Sprite? customPortrait, ...)` | DialogueBox | 🔁 Same as the manager's `StartDialogue`, plus a portrait |
| `Continue()` | DialogueManager | Advances to the next line |
| `SelectChoice(string choiceId)` | DialogueManager | ⚠️ Takes an ID, but IDs are never shown to users. Custom UIs get the IDs from `SimChoice`, so this works, but it should also accept an index |
| `SelectChoiceByIndex(int)` | DialogueBox | Only on the box |
| `AdvanceOrCompleteTyping()`, `CompleteTypingImmediately()` | DialogueBox | For a custom "next" button |
| `StopDialogue()` | DialogueManager, DialogueBox | 🔁 Both have one; the box also has `CloseDialogue()` |
| `PresentChoices(IReadOnlyList<SimChoice>)` | DialogueManager | 🔒 Internal step |
| `playOnStart`, `startingBeatName`, `storyAsset` | DialogueManager | ⚠️ Public fields |
| `Play()`, `TryPlay()`, `StoryAsset`, `StartingBeatName`, `StartOn`, `PlayOnce`, `HasPlayed`, `TargetManager`, `InteractionPrompt`, `IsPlayerInRange` | DialogueStarter | Fine |
| `StartingBeatSelector.StartDialogue(manager)`, `GetStartingBeatName()` | StartingBeatSelector | 🔁 Same as `DialogueStarter` in Manual mode. See roadmap 5.4 |

### 2.2 Is a conversation playing?

| API | Notes |
|---|---|
| `DialogueState.IsActive`, `DialogueState.Started`, `DialogueState.Ended` | The intended API. Works with any UI and several managers |
| `DialogueManager.IsDialogueActive`, `OnDialogueStarted`, `OnDialogueEnded` | Per manager |
| `DialogueBox.OnDialogueOpened`, `OnDialogueClosed` | 🔁 Fire together with the manager's events |
| `DialogueBox.IsDialogueOpen`, `OnAnyDialogueOpened`, `OnAnyDialogueClosed` | 🗑️ Obsolete, replaced by `DialogueState` |

### 2.3 Lines and choices (for reacting or custom UIs)

| API | Notes |
|---|---|
| `DialogueManager.OnLineReady` (`SimLine`) | ⚠️ `SimLine` has `CharId` but no speaker name or portrait. Code has to call `GetCharacterName(CharId)` and `StoryAsset.GetPortrait(CharId)` itself |
| `DialogueManager.CurrentLine` | |
| `DialogueManager.OnChoiceSelected` (`string`) | ⚠️ Passes the choice ID, which game code can't relate to anything (the Inspector's Choice Picked passes the text). Should pass the `SimChoice` |
| `SimLine`: `LineId`, `CharId`, `Text`, `IsLastLine`, `Choices`, `Results`, `ResultsExpressions`, `InterpolationIssues` | ⚠️ `CharId` vs `CharacterId` elsewhere. `ResultsExpressions` is debug text |
| `SimChoice`: `Id`, `Text`, condition result, `NextBeatId`, `ResultsExpressions` | |
| `ChoiceDisplayBuilder` (Core) | Which choices to show and their numbers, for custom UIs |
| `DialogueViewBase`: `OnDialogueStarted()`, `PresentLine(line, onContinue)`, `PresentChoices(choices, onSelected)`, `OnDialogueEnded()` | The custom-UI contract |
| `AddDialogueView`, `RemoveDialogueView`, `DialogueViews` | On DialogueManager |
| `GetCharacterName(id)`, `TryGetCharacterName(id, out name)` | On DialogueManager |
| Inspector events: Dialogue Started, Dialogue Ended, Line Shown (`string`), Choice Picked (`string`) | On DialogueManager, drawn in the Dialogue Box Inspector |

### 2.4 Variables

| API | Notes |
|---|---|
| `GetVar<T>(string name, T defaultValue = default)` | On DialogueManager. By name or ID |
| `SetVar(string name, object value)` | On DialogueManager. Converts the value to the variable's type |
| `GetAllVariables()` | On DialogueManager. Returns `List<StoryVarSnapshot>` (`Id`, `Name`, `Type`, `Value`) |
| `OnVarChanged` (`OnVarChangedDetails`: `Id`, `Name`, `PrevValue`, `NewValue`) | On DialogueManager. ⚠️ One global event; code filters by name itself. Values are `StoryValue`, not `int`/`bool`/`string` |
| `ResetBlackboard()`, `ResetState()` | On DialogueManager. ⚠️ The difference between the two isn't clear from the names |
| `persistBlackboardState`, `GlobalBlackboardCache`, `ClearGlobalBlackboardCache()` | On DialogueManager. ⚠️ "Blackboard" isn't the app's word; the app says variables |
| Generated constants (`StoryBeats.*`, `StoryVars.*`) | From Generate Story Constants. Plain strings, so they work with every name-based API |
| 🆕 `WatchVar<T>` | Planned (roadmap 5.3) |

### 2.5 Input

| API | Notes |
|---|---|
| `DialogueInput.Block(owner)`, `Unblock(owner)` | Confirmed working. Destroyed owners stop blocking on their own |
| `DialogueInput.IsBlocked`, `HasBlockers`, `IsTypingInTextField`, `IsPointerOverOverlay` | |
| Key toggles (`advanceWithSpace`, `advanceWithEnter`, `advanceWithE`, `enableClickToAdvance`, `advanceWithGamepad`, `fastForwardWith*`, `chooseWithNumberKeys`, `enableChoiceNavigation`, …) | On DialogueBox. ⚠️ Public fields |
| `PickWithEnter`, `PickWithSpace`, `PickWithGamepad` | On DialogueBox. Keys that pick the highlighted choice |
| `ChoiceInputDelay`, `AutoFocusFirstChoice` | On DialogueBox |
| `IsFastForwarding`, `ContinueKeyName` | On DialogueBox |

### 2.6 History

| API | Notes |
|---|---|
| `GetHistory()`, `ClearHistory()`, `OnHistoryEntryAdded` | On DialogueManager |
| `maxHistoryCapacity` | On DialogueManager. ⚠️ Public field |
| `DialogueHistoryEntry`: `CharacterId`, `SpeakerName`, `Speaker`, `Text`, time | 🔁 `Speaker` and `SpeakerName` are the same. ⚠️ No beat name, and only lines are recorded, not the choices picked |
| `RecordHistoryEntry(SimLine)` | 🔒 Called by the manager itself |

### 2.7 Save, load, scenes

| API | Notes |
|---|---|
| `ExportStateJson()`, `ImportStateJson(json)`, `OnStateRestored` | On DialogueManager. The game stores the string |
| `DontDestroyOnLoadEnabled` (Inspector: Keep Between Scenes) | On DialogueManager |
| `persistBlackboardState` + global cache | See 2.4. Roadmap 5.7 checks how this behaves between scenes |
| `SceneSimulatorManager.ExportState()` / `ImportState(dto)` | Core |

### 2.8 Look: theme, layout, portraits, typing, audio

| API | Notes |
|---|---|
| `ActiveTheme`, `EffectiveTheme`, `ApplyTheme(theme)`, `ClearTheme()` | On DialogueBox |
| `Layout`, `ApplyLayout(preset)`, `RefreshLayout()` | On DialogueBox |
| `DialogueBox.TextScale`, `DialogueBox.ReduceMotion`, `PlayerSettingsChanged` | Static. For a game's options menu |
| `SetPortrait(sprite)`, `SetPortraitResolver(func)`, `FindPortrait(id)` | On DialogueBox |
| `StoryAsset.GetPortrait(id)`, `CharacterPortraits`, `SetPortraits(...)` | On StoryAsset |
| `UseTypewriter`, `TypingSpeed`, `PauseAfterCommas`, `PauseAfterSentences`, `PauseWithGameTime` | On DialogueBox (renamed 2026-10-24 from `UseUnscaledTime`, `UsePunctuationPauses` and the pause multipliers) |
| `autoAdvance`, `autoAdvanceDelay`, `autoAdvancePerCharacter` | On DialogueBox. ⚠️ Public fields |
| `AudioConfig`: `AudioSource`, `Volume`, `Output`, `CustomPlayOpen/Close/Next/ChoiceHover/ChoiceSelect/TypewriterBlip`; `PlayTypingSound`, `TypingSoundEvery` | On DialogueBox. Clips and per-sound volumes are in the theme |
| `Parts`, `ContinueButton`, `ChoiceButtonPrefab` | On DialogueBox. For editable copies |
| `ResolveSafeIndicatorText(...)` | 🔒 Static helper |

### 2.9 Debugging

| API | Notes |
|---|---|
| `OnDiagnostic`, `OnTrace`, `OnConditionEvaluated`, `TraceHistory`, `LastConditionEval` | On DialogueManager. ⚠️ `TraceHistory` is a public mutable `List` |
| `strictMode`, `IsStrict` | On DialogueManager |
| `logDiagnosticsToConsole` | 🗑️ Obsolete |
| `ShowFailedConditions`, `AreFailedConditionsShown` | On DialogueBox (were `ShowDebugInfo`, `IsDebugInfoActive`) |
| `PoetixDebugMenu.MenuKey` (`OpenKey`, F1 by default), `Size`, `AlsoInReleaseBuilds` | The Debug Menu's settings (was `DeveloperDebugHUD`, with `DebugMode`) |
| `PoetixDebugMenu.Instance`, `IsOpen`, `Opened/Closed`, `IsAnyOpen`, `IsEditingTextField`, `TakeSnapshot()`, `RestoreSnapshot()` | ⚠️ `IsEditingTextField` is still public. `DialogueInput` covers it now, and the Quickstart sample still uses it |

### 2.10 Story data and tools

| API | Notes |
|---|---|
| `GetOrParseStory()`, `InvalidateStoryCache()`, `Simulator` | On DialogueManager. 🔒 `Simulator` gives full access to the engine; fine for advanced use, but name it as such |
| `StoryAsset.JsonPayload`, `GetStoryJson()`, `SetPayload(json)` | 🔁 `JsonPayload` and `GetStoryJson()` are the same |
| `JsonParser`, `StoryValidator`, `StoryConstantsGenerator` (Core) | For tools and tests |
| `SceneSimulatorManager`, `RuntimeBlackboard` (Core) | Engine, usable without Unity |
| `DialogueManager.Resolve(preferred)` | 🔒 Internal helper for components |

---

## 3. Three ways to use Poetix, and what each one touches

| Way | The user writes | Poetix does | API they use |
|---|---|---|---|
| **1. Dialogue Box** | Nothing, or `Play("Beat")` | Everything: story logic and display | Static entry point (below), Dialogue Box Inspector |
| **2. Own UI** | The drawing: show a line, show choices | Story logic: conditions, results, next line, next beat, variables | Static entry point, plus a `DialogueViewBase` subclass with `PresentLine` and `PresentChoices` |
| **3. Own engine loop** | Everything, including when to step | Only the rules, on request | Core: `SceneSimulatorManager` (`GetNextLineAndApplyResults`, `GoToNextBeatAndApplyResults`, `ExportState`), `RuntimeBlackboard`, `StoryValidator` |

- Way 2 is the normal "own dialogue box" path. It never applies results or checks conditions itself: the manager does that and hands the view a finished line (text with templates filled in, choices with their conditions already checked, so the view only decides whether to hide a failed one or show it locked; `ChoiceDisplayBuilder` does that in one call).
- Way 3 is for unusual cases: tools, servers, tests, or a UI that doesn't follow the line-by-line flow at all (for example a chat log that shows several lines at once). The Core README covers it.
- The static entry point is shared by ways 1 and 2. It holds nothing about display.

## 3a. The entry point: `Poetix` (added 2026-10-24)

Most game code only needs a dozen calls. Today they are spread over `DialogueManager.Instance`, `DialogueState` and `DialogueInput`. A single static class would cover the common cases with no `Instance` and no references:

```csharp
// Start and state
Poetix.Play("Boss Reveal");                // root beat if no name; returns false if one is playing
Poetix.Play(storyAsset, "Boss Reveal");
Poetix.Stop();
bool open = Poetix.IsPlaying;
Poetix.Started += OnTalk;  Poetix.Ended += OnDone;

// Variables
int gold = Poetix.GetVar<int>("Gold");
Poetix.SetVar("Gold", gold + 10);
Poetix.WatchVar<int>("Gold", (before, after) => label.text = after.ToString());

// Input
Poetix.BlockInput(this);  Poetix.UnblockInput(this);

// History and saving
IReadOnlyList<DialogueHistoryEntry> lines = Poetix.History;
string save = Poetix.SaveState();  Poetix.LoadState(save);
Poetix.ResetState();               // New Game
```

- Named `Poetix`; the namespaces became `PoetixSDK` so `Poetix.Play()` compiles in game code (`using PoetixSDK;`). As built, saving is `SaveState()` / `LoadState(state)`, input is `BlockInput` / `UnblockInput` / `IsInputBlocked`, history is `History`, `HistoryAdded`, `ClearHistory()`, and the custom-UI path is `LineReady`, `ChoicesReady`, `CurrentLine`, `CurrentChoices`, `Continue()`, `Choose(choice)`, `Choose(index)`. `WatchVar` comes with roadmap 5.3.
- It talks to the current manager, so it works when the box was created later or kept between scenes. Calls that need a manager before one exists give a clear error naming the fix ("Add a Dialogue Box to the scene").
- `DialogueState` and `DialogueInput` become part of it, or stay as the detailed versions it forwards to.
- The component APIs (`DialogueManager`, `DialogueBox`) stay for advanced cases: several managers, custom UIs, per-box themes.
- **Variables could live in this static layer** instead of on each manager. Variables would then survive scene changes on their own, `WatchVar` would keep working when the box is replaced, and the "global cache" and "Keep Variables" settings could go. This is worth deciding together with roadmap 5.7.

---

## 4. Cleanup list (from the markers above)

- [x] Delete obsolete members (done 2026-10-24): `DialogueBox.IsDialogueOpen`, `OnAnyDialogueOpened`, `OnAnyDialogueClosed`, `showLockedChoicesInDebug`, `DebugMode`; `DialogueManager.logDiagnosticsToConsole`; the no-op `SimulatorOptions` option.
- [x] Remove duplicates (done 2026-10-24):
  - `DialogueBox.StartConversation` (portrait: `SetPortrait`)
  - `DialogueBox.OnDialogueOpened/Closed`
  - `CloseDialogue` removed, `StopDialogue` kept on the box
  - ~~`DialogueHistoryEntry.Speaker`~~ (done)
  - ~~`StoryAsset.JsonPayload` vs `GetStoryJson()`~~ (done, `JsonPayload` kept)
  - the field + property pairs on `DialogueBox` (`choiceInputDelay` / `ChoiceInputDelay` …): the fields are protected now
- [x] Remove `StartingBeatSelector`, `IStartingBeatProvider` and `StartingBeatResolver` (done 2026-10-24).
- [x] Make internal: `RecordHistoryEntry` (private), `Resolve`, `ResolveSafeIndicatorText`, `DeveloperDebugHUD.IsEditingTextField`; `TraceHistory` read-only (done 2026-10-24).
- [x] `PresentChoices` is private; `DialogueViewBase`, the view list, `StartConversation` and the box's `OnDialogueOpened/Closed` are gone (done 2026-10-24).
- [x] (done 2026-10-24) Public fields → private serialized fields + properties (manager: `storyAsset`, `startingBeatName`, `playOnStart`, `persistBlackboardState`, `strictMode`, `maxHistoryCapacity`; box: key toggles, auto advance, typing speed).
- [x] Naming (2026-10-24):
  - `CharId` → `CharacterId` (done)
  - "Blackboard" stays: it is the Poetix app's word (decided)
  - `ResetBlackboard` (variables only, the conversation keeps playing) and `ResetState` (also ends the conversation) both stay; their docs say the difference
  - `OnLineReady` stays for code (the line is ready, it may still be typing); the Inspector's "Line Shown" stays for designers
- [x] Richer event data (done 2026-10-24):
  - ~~`SimLine` gets the speaker name~~ (done: `SimLine.SpeakerName`)
  - `OnChoiceSelected` passes the choice (and `Poetix.ChoicePicked`)
  - choosing by index: `Poetix.Choose(index)`
  - history records beat names and picked choices
  - names never fall back to IDs (`GetCharacterName`, history, the box's name plate)
- [x] Add the static entry point `Poetix` (done 2026-10-24).
- [x] `WatchVar` (done 2026-10-24).
