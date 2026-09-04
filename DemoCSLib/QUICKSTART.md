# 📖 DialogueSystem - Developer Integration & Quickstart Guide

A lightweight, high-performance, graph-based narrative simulation engine for Unity and pure .NET applications.

---

## 🧭 Architectural Overview

```mermaid
sequenceDiagram
    autonumber
    actor Player
    participant UI as StandardDialogueUI
    participant Runner as DialogueRunner
    participant Sim as SceneSimulatorManager
    participant BB as RuntimeBlackboard

    Player->>UI: Press [Interact / E] on NPC
    UI->>Runner: StartDialogue(beatId)
    Runner->>Sim: Initialize Simulator with Story & Starting Beat
    Sim->>BB: Read Initial Blackboard Snapshot
    Sim->>Sim: Evaluate Line Conditions & Results
    Sim-->>Runner: Return SimLine (Text, Choices, Evals)
    Runner-->>UI: OnLineReady(SimLine)
    UI->>Player: Stream Typewriter Text + Audio Blips
    
    alt Spoken Line has Choices
        UI->>Player: Display Choice Buttons [1], [2], [3]
        Player->>UI: Select Choice [1]
        UI->>Runner: SelectChoice(choiceId)
        Runner->>Sim: GoToNextBeatAndApplyResults(choiceId)
        Sim->>BB: Apply Result (e.g. Gold -30, Sword Upgraded = true)
        BB-->>Sim: OnVarChanged
        Sim-->>Runner: SimulatorTraceEvent (VariableMutated)
        Sim-->>Runner: Advance to Target Beat
    else Spoken Line without Choices
        Player->>UI: Press [Space / Enter] to Continue
        UI->>Runner: Continue()
        Runner->>Sim: GetNextLineAndApplyResults()
    end
```

---

## 🚀 3-Minute Quickstart

### 1. Scene Setup
Attach `DialogueRunner` to a GameObject in your scene and assign your `.story` asset:

```csharp
using UnityEngine;
using DialogueSystem;
using DialogueSystem.Core;

public class MyGameDialogue : MonoBehaviour
{
    [SerializeField] private DialogueRunner dialogueRunner;
    [SerializeField] private DialogueAsset storyAsset;

    private void Start()
    {
        dialogueRunner.storyAsset = storyAsset;
        
        // Subscribe to dialogue lifecycle events
        dialogueRunner.OnLineReady += HandleLineReady;
        dialogueRunner.OnDialogueEnded += HandleDialogueEnded;
        dialogueRunner.OnVarChanged += HandleVariableChanged;

        // Start dialogue from root beat (or pass a specific beat ID)
        dialogueRunner.StartDialogue();
    }

    private void HandleLineReady(SimLine line)
    {
        Debug.Log($"[{line.CharId}]: {line.Text}");

        // If line contains choices, present them to the player
        if (line.IsLastLine && line.Choices.Count > 0)
        {
            foreach (var choice in line.Choices)
            {
                Debug.Log($"Choice [{choice.Id}]: {choice.Text}");
            }
        }
    }

    private void HandleDialogueEnded()
    {
        Debug.Log("Dialogue sequence completed!");
    }

    private void HandleVariableChanged(OnVarChangedDetails details)
    {
        Debug.Log($"Variable '{details.Name}' changed from '{details.PrevValue}' to '{details.NewValue}'");
    }
}
```

---

## ⚡ 2. Advancing & Selecting Choices

```csharp
// Advance to the next line in the current beat
dialogueRunner.Continue();

// Select a branching choice by ID
dialogueRunner.SelectChoice("choice_guid_or_id");
```

---

## 📊 3. Type-Safe Blackboard Variable Access

Read and mutate story variables (Gold, Quest flags, Karma, Player Name) from any gameplay script with full type safety:

```csharp
// Read variables with type casting and fallbacks
int gold = dialogueRunner.GetVar<int>("Gold", defaultValue: 0);
bool hasRelic = dialogueRunner.GetVar<bool>("Has Ancient Relic", defaultValue: false);
string playerName = dialogueRunner.GetVar<string>("Player Name", defaultValue: "Hero");

// Mutate variables from gameplay code
dialogueRunner.SetVar("Gold", gold + 50);
dialogueRunner.SetVar("Sword Upgraded", true);
```

---

## 💾 4. 1-Line Save & Load Persistence

Easily integrate dialogue and quest state into your game's save system (`PlayerPrefs`, JSON files, Cloud Saves):

```csharp
// Save Game: Export all variables and active beat as JSON
string saveStateJson = dialogueRunner.ExportStateJson();
PlayerPrefs.SetString("Player_SaveGame_Dialogue", saveStateJson);
PlayerPrefs.Save();

// Load Game: Restore dialogue state and variables instantly
string loadedJson = PlayerPrefs.GetString("Player_SaveGame_Dialogue");
dialogueRunner.ImportStateJson(loadedJson);
```

---

## 🎨 5. Adaptable UI & Presentation Layer (`DialogueSystem.UI`)

The package includes a complete, out-of-the-box presentation suite that requires zero coding to get started:

### Standard uGUI Window (`StandardDialogueUI`)
Attach `StandardDialogueUI` to a Canvas to get:
* Typewriter text streaming with configurable speed and pitch-jittered audio blips.
* Character portrait presentation and speaker nameplates.
* Dynamic branching choice buttons with keyboard hotkeys (`1`, `2`, `3`, `4`).
* Decoupled audio configuration (`DialogueAudioConfig`).
* Global freeze/unfreeze events (`StandardDialogueUI.OnAnyDialogueOpened`, `OnAnyDialogueClosed`).

```csharp
// Freeze gameplay when any conversation opens:
void OnEnable() {
    StandardDialogueUI.OnAnyDialogueOpened += () => player.CanMove = false;
    StandardDialogueUI.OnAnyDialogueClosed += () => player.CanMove = true;
}
void OnDisable() {
    StandardDialogueUI.OnAnyDialogueOpened -= () => player.CanMove = false;
    StandardDialogueUI.OnAnyDialogueClosed -= () => player.CanMove = true;
}
```

### Custom Presentation Views (`DialogueViewBase`)
Want to build custom 3D floating speech bubbles, a visual novel full-screen overlay, or a UI Toolkit interface? Simply inherit from `DialogueViewBase`:

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using DialogueSystem.Core;
using DialogueSystem.UI;

public class FloatingSpeechBubbleView : DialogueViewBase
{
    [SerializeField] private TMPro.TMP_Text bubbleText;

    public override void PresentLine(SimLine line, Action onContinue)
    {
        bubbleText.text = line.Text;
        // Call onContinue() when player clicks or timer expires
    }

    public override void PresentChoices(IReadOnlyList<SimChoice> choices, Action<string> onChoiceSelected)
    {
        // Spawn custom 3D buttons and invoke onChoiceSelected(choice.Id) on click
    }
}
```

---

## 🎯 6. Practical Code Recipes

### Recipe A: NPC Interaction with `[BeatPicker]`
The `[BeatPicker]` attribute inspects your `.story` asset and turns plain string fields into a searchable dropdown of human-readable beat names in the Inspector—eliminating broken GUID copy-pasting:

```csharp
using UnityEngine;
using DialogueSystem;
using DialogueSystem.UI;

public class NPCInteraction : MonoBehaviour
{
    [SerializeField] private DialogueAsset storyAsset;

    // Searches storyAsset for all available beats and renders a dropdown
    [SerializeField, BeatPicker("storyAsset")]
    private string startingBeatId;

    [SerializeField] private Sprite npcPortrait;

    public void Interact()
    {
        // Opens dialogue window, displays portrait, and starts conversation
        StandardDialogueUI.Instance.StartConversation(storyAsset, startingBeatId, npcPortrait);
    }
}
```

### Recipe B: Visual Novel Dialogue Backlog / History Reader
`DialogueRunner` maintains an immutable rolling history buffer (`maxHistoryCapacity`, default 100 turns). Use this to render a visual novel log or review window:

```csharp
using UnityEngine;
using DialogueSystem;
using TMPro;

public class DialogueBacklogUI : MonoBehaviour
{
    [SerializeField] private DialogueRunner runner;
    [SerializeField] private TMP_Text backlogText;

    private void OnEnable()
    {
        runner.OnHistoryEntryAdded += HandleNewHistoryEntry;
        RebuildFullBacklog();
    }

    private void OnDisable()
    {
        runner.OnHistoryEntryAdded -= HandleNewHistoryEntry;
    }

    private void HandleNewHistoryEntry(DialogueHistoryEntry entry)
    {
        backlogText.text += $"<b>{entry.SpeakerName}</b>: {entry.Text}\n\n";
    }

    private void RebuildFullBacklog()
    {
        backlogText.text = string.Empty;
        foreach (var entry in runner.GetHistory())
        {
            backlogText.text += $"<b>{entry.SpeakerName}</b>: {entry.Text}\n\n";
        }
    }
}
```

---

## 🛠️ 7. In-Game Developer Debug Suite (`F1` / `Tab`)

Attach `DeveloperDebugHUD` to any scene for an instant, story-agnostic diagnostic suite:

* **Toggle Shortcut:** Press **`[F1]`**, **`[Tab]`**, or **`[~]`** anytime in Play Mode.
* **Live Variable Editing:** Inspect all runtime variables and click `[-10]`, `[-1]`, `[+1]`, `[+10]`, or toggle booleans to test branching conditions on the fly.
* **Instant Beat Jumping:** Teleport and test dialogue beats without walking across levels.
* **Execution Trace Feed:** Inspect real-time execution logs with dedicated sub-filters:
  * **All**: Full chronological event timeline.
  * **Skips & Lines**: Lines executed, skipped, or fast-forwarded.
  * **Auto-Choices**: Automatic transitions and condition reasons.
  * **Vars**: Complete variable mutation history (`Gold: 40 ➔ 30`).
* **QuickSave & QuickLoad:** Press **`[F5]`** to quick-save and **`[F9]`** to quick-load state.

---

## 📝 8. Story JSON Specification & Syntax Reference

The `.story` format is a clean, declarative JSON graph:

### Condition Operators
| Operator | Valid Types | Description | Example |
| :--- | :--- | :--- | :--- |
| `==` | Number, Bool, String | Equality comparison | `{"storyVarId": "...", "operator": "==", "value": "true"}` |
| `!=` | Number, Bool, String | Inequality comparison | `{"storyVarId": "...", "operator": "!=", "value": "Vagrant"}` |
| `<` | Number | Less than | `{"storyVarId": "...", "operator": "<", "value": "30"}` |
| `<=` | Number | Less than or equal to | `{"storyVarId": "...", "operator": "<=", "value": "100"}` |
| `>` | Number | Greater than | `{"storyVarId": "...", "operator": ">", "value": "0"}` |
| `>=` | Number | Greater than or equal to | `{"storyVarId": "...", "operator": ">=", "value": "10"}` |

### Boolean Conjunction Logic
* `"logic": "&&"`: Conjunction — **ALL** conditions in the list must be true (default).
* `"logic": "||"`: Disjunction — **ANY** condition in the list is sufficient to succeed.

### Result Actions
| Action | Synonyms | Valid Types | Effect | Example |
| :--- | :--- | :--- | :--- | :--- |
| `set` | — | Number, Bool, String | Replaces the variable's value | `{"action": "set", "value": "true"}` |
| `add` | `increment` | Number | Increments numeric variable | `{"action": "add", "value": "10"}` |
| `subtract` | `decrement` | Number | Decrements numeric variable | `{"action": "subtract", "value": "30"}` |

### Silent Lines & Fast-Forwarding (`"txt": ""`)
Lines containing empty text (`"txt": ""` or whitespace) automatically execute their associated `results` silently and immediately fast-forward to the next spoken line or choice prompt without opening UI popups or waiting for player input:
* **Silent Quest Updates:** Trigger state changes or objective counters without halting conversation.
* **Cutscene Routing:** Evaluate state or mutate flags mid-dialogue seamlessly.
* **Traceable:** Emits `SimulatorTraceType.LineFastForwarded` to the debug trace feed.

### Auto-Choice Beats (`"autoChoice": true`)
Beats marked with `"autoChoice": true` automatically test their choices sequentially from top to bottom. The first choice whose conditions evaluate to `true` is selected automatically without prompting the user. Use an unconditional choice at the end as a fallback!

---

## 📋 9. API & Event Reference Table

### `DialogueRunner`
| Member | Type | Description |
| :--- | :--- | :--- |
| `IsDialogueActive` | `bool` | True while a conversation is currently in progress. |
| `CurrentLine` | `SimLine` | The currently active line being presented. |
| `OnLineReady` | `Action<SimLine>` | Raised when a new dialogue line is prepared. |
| `OnVarChanged` | `Action<OnVarChangedDetails>` | Raised after any blackboard variable value mutates. |
| `OnConditionEvaluated` | `Action<ConditionEval>` | Raised whenever a condition is evaluated during line or choice filtering. |
| `OnTrace` | `Action<SimulatorTraceEvent>` | Raised whenever a line, skip, auto-choice, or variable trace occurs. |
| `OnHistoryEntryAdded` | `Action<DialogueHistoryEntry>` | Raised when a spoken dialogue line is appended to history. |
| `OnDialogueEnded` | `Action` | Raised when conversation finishes. |
| `StartDialogue(beatId)` | Method | Starts conversation from root or designated beat. |
| `Continue()` | Method | Advances to next line in the current beat. |
| `SelectChoice(choiceId)` | Method | Selects a choice branch. |
| `GetVar<T>(name, default)` | Method | Reads variable with type conversion. |
| `SetVar(name, value)` | Method | Sets variable from code. |
| `GetAllVariables()` | Method | Returns all blackboard variables and their current values. |
| `GetHistory()` | Method | Returns read-only snapshot of all dialogue lines in the backlog. |
| `ClearHistory()` | Method | Clears all recorded dialogue history backlog entries. |
| `ResetState()` | Method | Resets runtime blackboard back to default values. |
| `ExportStateJson()` | Method | Serializes dialogue state to JSON. |
| `ImportStateJson(json)` | Method | Restores dialogue state from JSON. |
| `maxHistoryCapacity` | `int` | Maximum backlog entries retained in buffer (default: 100). |

### `StandardDialogueUI`
| Member | Type | Description |
| :--- | :--- | :--- |
| `Instance` | `static StandardDialogueUI` | Global singleton instance accessor. |
| `IsDialogueOpen` | `static bool` | True while the dialogue UI window is visible and active. |
| `OnAnyDialogueOpened` | `static event Action` | Global hook fired when any dialogue UI opens. |
| `OnAnyDialogueClosed` | `static event Action` | Global hook fired when any dialogue UI closes. |
| `OnDialogueOpened` | `event Action` | Instance hook fired when this dialogue UI opens. |
| `OnDialogueClosed` | `event Action` | Instance hook fired when this dialogue UI closes. |
| `StartConversation(...)` | Method | Opens window and starts conversation with optional starting beat and portrait. |
| `SetPortrait(Sprite)` | Method | Sets or clears the active speaker portrait sprite. |
| `SetPortraitResolver(...)` | Method | Registers a delegate `Func<string, Sprite>` to dynamically map portraits. |
| `AdvanceOrCompleteTyping()`| Method | Skips typewriter if running, or continues dialogue. |
| `CompleteTypingImmediately()` | Method | Instantly completes typewriter text display. |
| `SelectChoiceByIndex(int)` | Method | Selects an active choice by 0-based index (e.g. keyboard hotkey). |

---

## 🧪 10. Automated Testing

Run the entire test suite via standard .NET CLI in ~100ms without opening Unity:

```bash
dotnet test DemoCSLib.sln
```
