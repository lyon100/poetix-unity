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

## 🛠️ 5. In-Game Developer Debug Drawer (`F1` / `Tab`)

`SampleGame2D` includes an interactive in-game developer drawer component (`DeveloperDebugHUD.cs`):

* **Toggle Shortcut:** Press **`[F1]`**, **`[Tab]`**, or **`[~]`** anytime in Play Mode.
* **Live Variable Editing:** Inspect all runtime variables and click `[+10 Gold]` / `[Toggle Relic]` to test branching conditions on the fly.
* **Instant Beat Jumping:** Teleport and test NPC dialogues without walking across levels.
* **Live Condition Evaluation Trace:** Inspect real-time boolean logic (e.g. `[Gold >= 50] -> FALSE (Current: 40)`).
* **QuickSave & QuickLoad:** Press **`[F5]`** to quick-save and **`[F9]`** to quick-load state.

---

## 🧪 6. Automated Testing

The core simulation engine is 100% decoupled from Unity and can be tested via standard .NET CLI:

```bash
dotnet test Tests~/DialogueSystem.Tests.csproj
```
