# 📖 Poetix SDK - Developer Integration & Quickstart Guide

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
    UI->>Runner: StartDialogue(startingBeatName)
    Runner->>Sim: Initialize Simulator with Story & Starting Beat Name
    Sim->>BB: Read Initial Blackboard Snapshot (by Name)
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

## 🛡️ Core Philosophy: Beat Names & Type Safety (No Fragile IDs!)

> [!IMPORTANT]
> **Never hardcode hex IDs into your game code!**
> In narrative authoring tools, internal hex IDs (like `66d02001a1b2c3d4e5f60001`) are unstable: they change across exports, refactors, and graph migrations.
> **Poetix SDK uses Human-Readable Beat Names and Variable Names everywhere.**

### 1. Compile-Time Story Constants Code Generator
Generate strongly-typed C# constants with 1 click:
* In the Unity menu bar, select: **`Tools > Poetix > Generate Story Constants`**
* Or right-click any `.story` file in the Project view and select: **`Poetix > Generate Story Constants`**
* Or click the **Generate Story Constants** button in the custom **DialogueAsset** Inspector!

This generates `Assets/Scripts/Generated/StoryConstants.cs`:
```csharp
namespace Poetix.Generated
{
    public static class StoryVariables
    {
        public const string PlayerName = "Player Name";
        public const string Gold = "Gold";
        public const string HasAncientRelic = "Has Ancient Relic";
        public const string SwordUpgraded = "Sword Upgraded";
        public const string Karma = "Karma";
    }

    public static class StoryBeats
    {
        public const string KaelCampfireGreeting = "Kael - Campfire Greeting";
        public const string KaelExplainingTheSeal = "Kael - Explaining the Seal";
        public const string VarekForgeGreeting = "Varek - Forge Greeting";
        public const string GuardianTheCatacombsGate = "Guardian - The Catacombs Gate";
    }

    public static class StoryCharacters
    {
        public const string OldHunterKael = "66d02001a1b2c3d4e5f60001";
        public const string BlacksmithVarek = "66d02001a1b2c3d4e5f60002";
    }
}
```

Now your scripts have **100% compile-time autocomplete and safety**—typos in beat or variable names are caught immediately by the C# compiler!

---

## 🚀 3-Minute Quickstart

### 1. Scene Setup

> [!TIP]
> **Fastest Setup (1-Click)**: In Unity, select **`GameObject > UI > Poetix > Standard Dialogue Canvas`** (or **`Tools > Poetix > UI > Create Standard Dialogue Canvas`**). This instantly creates a pre-configured Canvas, `StandardDialogueUI`, TextMesh Pro text components, portrait box, choice container, and `DialogueRunner` in your scene!

Alternatively, attach `DialogueRunner` manually to any GameObject in your scene and assign your `.story` asset:

```csharp
using UnityEngine;
using Poetix;
using Poetix.Core;
using Poetix.Generated;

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

        // Start dialogue from root beat (or pass a specific beat name)
        dialogueRunner.StartDialogue(StoryBeats.KaelCampfireGreeting);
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
dialogueRunner.SelectChoice(choiceId);
```

---

## 📊 3. Deep Dive: Simulator & Blackboard Capabilities

The `SceneSimulatorManager` and `RuntimeBlackboard` form the reactive core of the dialogue engine.

### Variable Types & Name-Based Resolution
The blackboard supports three strongly-typed data kinds:
* **Number** (`int` / `float`): e.g. `Gold`, `Karma`, `Reforge Cost`.
* **Boolean** (`bool`): e.g. `Sword Upgraded`, `Has Ancient Relic`.
* **String** (`string`): e.g. `Player Name`, `Selected Faction`.

All variable lookups resolve transparently by **Variable Name** (case-insensitive) or by internal ID:

```csharp
// Read variables with automatic type conversion & default fallbacks
int gold = dialogueRunner.GetVar<int>(StoryVariables.Gold, defaultValue: 0);
bool hasRelic = dialogueRunner.GetVar<bool>(StoryVariables.HasAncientRelic, defaultValue: false);
string playerName = dialogueRunner.GetVar<string>(StoryVariables.PlayerName, defaultValue: "Hero");

// Mutate variables directly from C# gameplay code
dialogueRunner.SetVar(StoryVariables.Gold, gold + 50);
dialogueRunner.SetVar(StoryVariables.SwordUpgraded, true);
```

### Dynamic Text Templating (`{{variable}}`)
Any text in dialogue lines or choice prompts can include `{{VariableName}}` tags:
```text
"Greetings {{Player Name}}. You carry {{Gold}} gold pieces with you."
"[Pay {{Reforge Cost}} Gold] Reforge my rusty sword."
```
At runtime, the simulator automatically interpolates current blackboard values before emitting `OnLineReady`.

### Relational Condition Evaluation
Conditions can be attached to dialogue lines (skipped if condition is false) and choices (hidden or disabled):
* **Comparison Operators:** `==`, `!=`, `<`, `<=`, `>`, `>=`
* **Conjunction Logic:**
  * `"logic": "&&"` (Default): **ALL** conditions in the list must be true.
  * `"logic": "||"`: **ANY** condition in the list is sufficient.

Example JSON condition:
```json
{
  "logic": "||",
  "conditions": [
    { "storyVarId": "Has Ancient Relic", "operator": "==", "value": "true" },
    { "storyVarId": "Sword Upgraded", "operator": "==", "value": "true" }
  ]
}
```

### Result Actions & State Mutations
Mutations execute automatically when a line completes or a choice is selected:
* `set`: Assigns a new value (`{"action": "set", "value": "true"}`).
* `add` / `increment`: Increases a numeric variable (`{"action": "add", "value": "10"}`).
* `subtract` / `decrement`: Decreases a numeric variable (`{"action": "subtract", "value": "30"}`).

### Silent Lines (`txt: ""`) for Background Logic
Lines with empty text (`"txt": ""`) execute their `results` immediately and fast-forward to subsequent content without halting the UI or requiring player input:
* Update quest stages or deduct currency behind the scenes.
* Route branching cutscenes based on prior choices.
* Recorded in developer trace logs as `SimulatorTraceType.LineFastForwarded`.

### Auto-Choice Beats (`autoChoice: true`)
A beat flagged with `"autoChoice": true` functions as an automated state router:
* The simulator tests each choice's conditions in order from top to bottom.
* The first branch whose conditions evaluate to `true` is taken automatically without prompting the player.
* **Pro-Tip**: Always place an unconditional fallback choice at the bottom of an auto-choice beat!

---

## 🤝 4. Deep Dive: NPC Interaction & Starting from the Correct Beat

In any RPG or adventure game, talking to an NPC requires two primary patterns: **Static Beat Selection** (simple conversations) and **Dynamic State-Driven Routing** (advancing quest lines).

### Step 1: Physical Trigger Setup
Create an NPC GameObject in your scene:
1. Add a `SpriteRenderer` and a `BoxCollider2D` (or `CircleCollider2D`) with **`Is Trigger = true`**.
2. Attach an interaction component (e.g. `NPCInteractable2D`).
3. (Optional) Attach a world-space UI prompt (e.g. `FloatingPrompt2D`) showing `[E] Talk`.

```csharp
using UnityEngine;
using Poetix;
using Poetix.UI;
using Poetix.Generated;

public class QuestNPC : MonoBehaviour
{
    [Header("Story Configuration")]
    [SerializeField] private DialogueAsset storyAsset;

    // Use [BeatPicker] to get a searchable Inspector dropdown of all beats in the story asset!
    [SerializeField, BeatPicker("storyAsset")]
    private string startingBeatName = StoryBeats.KaelCampfireGreeting;

    [Header("Visuals")]
    [SerializeField] private Sprite npcPortrait;
    [SerializeField] private string npcName = "Old Hunter Kael";

    private bool _playerInRange = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) _playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) _playerInRange = false;
    }

    private void Update()
    {
        if (_playerInRange && Input.GetKeyDown(KeyCode.E) && !StandardDialogueUI.IsDialogueOpen)
        {
            Interact();
        }
    }

    public void Interact()
    {
        // Launches the dialogue window with speaker portrait and starting beat
        StandardDialogueUI.Instance.StartConversation(storyAsset, startingBeatName, npcPortrait);
    }
}
```

### Step 2: Dynamic Starting Beat Routing (Quest-Driven)
When an NPC has multiple conversation stages depending on world progression, determine the starting beat dynamically before calling `StartConversation`:

```csharp
public void InteractWithDynamicRouting()
{
    var runner = FindFirstObjectByType<DialogueRunner>();
    string targetBeatName = StoryBeats.KaelCampfireGreeting;

    // Route 1: Did the player already obtain the Relic?
    if (runner.GetVar<bool>(StoryVariables.HasAncientRelic, false))
    {
        targetBeatName = StoryBeats.KaelGiftReceived;
    }
    // Route 2: Did the player reforge the blade?
    else if (runner.GetVar<bool>(StoryVariables.SwordUpgraded, false))
    {
        targetBeatName = StoryBeats.KaelExplainingTheSeal;
    }

    // Launch conversation directly into the appropriate quest beat
    StandardDialogueUI.Instance.StartConversation(storyAsset, targetBeatName, npcPortrait);
}
```

### Step 3: Freezing Player Movement During Dialogue
Listen to static lifecycle events anywhere in your gameplay code without tightly coupling to UI objects:

```csharp
using UnityEngine;
using Poetix.UI;

public class PlayerController : MonoBehaviour
{
    public bool CanMove { get; set; } = true;

    private void OnEnable()
    {
        StandardDialogueUI.OnAnyDialogueOpened += FreezeMovement;
        StandardDialogueUI.OnAnyDialogueClosed += UnfreezeMovement;
    }

    private void OnDisable()
    {
        StandardDialogueUI.OnAnyDialogueOpened -= FreezeMovement;
        StandardDialogueUI.OnAnyDialogueClosed -= UnfreezeMovement;
    }

    private void FreezeMovement() => CanMove = false;
    private void UnfreezeMovement() => CanMove = true;
}
```

---

## 💾 5. 1-Line Save & Load Persistence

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

## 🎨 6. Adaptable UI & Presentation Layer (`Poetix.UI`)

The package includes a complete, out-of-the-box presentation suite that requires zero coding to get started:

### 1-Click Dialogue Canvas Spawner
To instantly create a ready-to-run dialogue canvas in your scene:
1. In the Unity menu, select **GameObject > UI > Poetix > Standard Dialogue Canvas** (or **Tools > Poetix > UI > Create Standard Dialogue Canvas**).
2. The editor immediately creates an optimized Canvas with `StandardDialogueUI`, TextMesh Pro speaker name, dialogue body text, continue indicator, choices container, portrait box, and a pre-wired `DialogueRunner`.

### Standard uGUI Window (`StandardDialogueUI`)
Attach `StandardDialogueUI` to a Canvas to get:
* Typewriter text streaming with configurable speed and pitch-jittered audio blips.
* Character portrait presentation and speaker nameplates.
* Dynamic branching choice buttons with keyboard hotkeys (`1`, `2`, `3`, `4`).
* Decoupled audio configuration (`DialogueAudioConfig`).
* Global freeze/unfreeze events (`StandardDialogueUI.OnAnyDialogueOpened`, `OnAnyDialogueClosed`).

### Custom Presentation Views (`DialogueViewBase`)
Want to build custom 3D floating speech bubbles, a visual novel full-screen overlay, or a UI Toolkit interface? Simply inherit from `DialogueViewBase`:

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using Poetix.Core;
using Poetix.UI;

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

## 📚 7. Visual Novel Dialogue Backlog / History Reader

`DialogueRunner` maintains an immutable rolling history buffer (`maxHistoryCapacity`, default 100 turns). Use this to render a visual novel log or review window:

```csharp
using UnityEngine;
using Poetix;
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

## 🛠️ 8. In-Game Developer Debug Suite (`F1` / `Tab`)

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

## 📝 9. Story JSON Specification & Syntax Reference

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

---

## 📋 10. API & Event Reference Table

### `DialogueRunner`
| Member | Type | Description |
| :--- | :--- | :--- |
| `IsDialogueActive` | `bool` | True while a conversation is currently in progress. |
| `CurrentLine` | `SimLine` | The currently active line being presented. |
| `StartingBeatName` | `string` | Human-readable name of the beat to start playback from. |
| `OnLineReady` | `Action<SimLine>` | Raised when a new dialogue line is prepared. |
| `OnVarChanged` | `Action<OnVarChangedDetails>` | Raised after any blackboard variable value mutates. |
| `OnConditionEvaluated` | `Action<ConditionEval>` | Raised whenever a condition is evaluated during line or choice filtering. |
| `OnTrace` | `Action<SimulatorTraceEvent>` | Raised whenever a line, skip, auto-choice, or variable trace occurs. |
| `OnHistoryEntryAdded` | `Action<DialogueHistoryEntry>` | Raised when a spoken dialogue line is appended to history. |
| `OnDialogueEnded` | `Action` | Raised when conversation finishes. |
| `StartDialogue(beatName = null)` | Method | Starts conversation from root or designated human-readable beat name. |
| `Continue()` | Method | Advances to next line in the current beat. |
| `SelectChoice(choiceId)` | Method | Selects a choice branch. |
| `GetVar<T>(name, default)` | Method | Reads variable with type conversion by name. |
| `SetVar(name, value)` | Method | Sets variable from code by name. |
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
| `StartConversation(...)` | Method | Opens window and starts conversation with optional starting beat name and portrait. |
| `SetPortrait(Sprite)` | Method | Sets or clears the active speaker portrait sprite. |
| `SetPortraitResolver(...)` | Method | Registers a delegate `Func<string, Sprite>` to dynamically map portraits. |
| `AdvanceOrCompleteTyping()`| Method | Skips typewriter if running, or continues dialogue. |
| `CompleteTypingImmediately()` | Method | Instantly completes typewriter text display. |
| `SelectChoiceByIndex(int)` | Method | Selects an active choice by 0-based index (e.g. keyboard hotkey). |

---

## 🧪 11. Automated Testing

Run the entire test suite via standard .NET CLI in ~100ms without opening Unity:

```bash
dotnet test Poetix.sln
```
