# 📖 DialogueSystem - Developer Integration & Quickstart Guide

A lightweight, high-performance, graph-based narrative simulation engine for Unity and pure .NET applications.

---

## 🚀 3-Minute Quickstart

### 1. Attach `DialogueRunner` to a GameObject
Attach the `DialogueRunner` component to any GameObject in your scene and assign your `.story` asset:

```csharp
using UnityEngine;
using DialogueSystem;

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

        // Start dialogue from root beat (or specific beat ID)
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
```

### Custom Presentation Views (`DialogueViewBase`)
Want to build custom 3D floating speech bubbles, a visual novel full-screen overlay, or a UI Toolkit interface? Simply inherit from `DialogueViewBase`:

```csharp
using DialogueSystem.UI;

public class FloatingSpeechBubbleView : DialogueViewBase
{
    public override void PresentLine(SimLine line, Action onContinue) {
        // Render custom floating text
    }

    public override void PresentChoices(IReadOnlyList<SimChoice> choices, Action<string> onChoiceSelected) {
        // Spawn custom 3D buttons
    }
}
```

---

## 🛠️ 6. In-Game Developer Debug Drawer (`F1` / `Tab`)

Attach `DeveloperDebugHUD` to any scene for an instant, story-agnostic diagnostic suite:

* **Toggle Shortcut:** Press **`[F1]`**, **`[Tab]`**, or **`[~]`** anytime in Play Mode.
* **Live Variable Editing:** Inspect all runtime variables and click `[+10]` / `[Toggle]` to test branching conditions on the fly.
* **Instant Beat Jumping:** Teleport and test dialogue beats without walking across levels.
* **Execution Trace Feed:** Inspect real-time execution logs with dedicated sub-filters for **Skips & Lines**, **Auto-Choices**, and **Vars** mutations.
* **QuickSave & QuickLoad:** Press **`[F5]`** to quick-save and **`[F9]`** to quick-load state.

---

## 🧪 7. Automated Testing

The core simulation engine is 100% decoupled from Unity and can be tested via standard .NET CLI in ~100ms:

```bash
dotnet test DemoCSLib.sln
```
