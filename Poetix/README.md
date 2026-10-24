# Poetix SDK (`com.poetix.sdk`)

[![Unity Version](https://img.shields.io/badge/Unity-2021.3%20%E2%86%92%206.6-blue.svg)](https://unity.com/)
[![Target Framework](https://img.shields.io/badge/.NET%20Standard-2.1-purple.svg)](https://dotnet.microsoft.com/)
[![Tests](https://img.shields.io/badge/Tests-422%2F422%20Passed-brightgreen.svg)](Tests~)
[![Coverage](https://img.shields.io/badge/Coverage-100.0%25%20Line%20(34%2F34%20Classes)%20%7C%2091.9%25%20Branch-success.svg)](Tests~)
[![Code Style](https://img.shields.io/badge/Code%20Style-dotnet%20format%20verified-informational.svg)](../.editorconfig)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.md)

**Poetix SDK** is a high-performance, graph-based narrative dialogue and simulation engine for Unity and pure C# applications. Built for interactive fiction, RPG branching dialogue, quest tracking, and complex condition-based narrative trees authored with **Poetix**.

> 🎨 **Author your stories visually at [poetix.app](https://www.poetix.app)**
> **Poetix** is a non-linear story editor for game writers. Design branching dialogue and plot on one simple primitive &mdash; **the beat**. Co-write with an AI assistant, test every path in the browser simulator, and export straight into Unity. Free to use with full commercial rights.

---

## ✨ Features

* **Pure C# Core Simulation**: Zero engine bloat. All dialogue progression, conditions, and state mutations run in headless CLI unit tests, cloud functions, or game servers.
* **Drop-In `DialogueStarter`**: put it on an NPC, a doorway or a sign to say which story and beat it starts. It starts on an interact key in range (E, F, Enter or Space, plus Gamepad A), when the player walks in, or when your own code calls `Play()`. The Inspector points out missing setup (trigger collider, player tag, Rigidbody).
* **1-Click Dialogue Box**: Create a complete, pre-configured dialogue system in any scene instantly via `Tools > Poetix > Create Dialogue Box` (or right-click in the Hierarchy: `Poetix > Dialogue Box`).
* **Themes With Real Art, Fonts and Sounds**: six built-in `DialogueTheme`s (*Modern Minimal*, *Fantasy Parchment*, *Retro Pixel*, *Sci-Fi HUD*, *Comic Pop* and *High Contrast*). Pick one from the Dialogue Box's Theme menu, or click Customize to make your own with a live preview. See [THEMING.md](THEMING.md).
* **Fast-Forward / Skip Mode**: Hold `Ctrl`, `Tab`, or Gamepad Right Shoulder (`RB`/`R1`) to rapidly fast-forward through read dialogue with strict choice decision barrier safety.
* **Visual Story Inspector Editor Window**: Full-featured in-engine visual browser (`Tools > Poetix > Story Inspector`) with search, beat explorer with interactive jump links, scenes, character portrait directory, blackboard variables, and real-time graph validation.
* **Studio-Grade Typewriter with Natural Cadence**: Automatic breathing pauses on commas/semicolons and sentence terminals (`.!?`), math/decimal preservation, and dialogue that keeps running in a pause menu that stops time (or freezes with the game, if you prefer).
* **Character Portraits on the Story**: Each character's portrait is set on the story asset, and **Import Portraits from Poetix** downloads them from the app.
* **Serialized `UnityEvent` Suite**: Rich Inspector event hooks (`onDialogueStarted`, `onDialogueEnded`, `onLineShown` with the line text, `onChoicePicked` with the choice text) for triggering Cinemachine cameras, character animations (`isTalking`), and audio stings without writing glue code.
* **In-Engine 1-Click Cloud Sync**: Asynchronously sync and download stories from web export URLs (`https://.../export/{hash}`) directly into local `.poetix` assets.
* **One Entry Point for Game Code (`Poetix`)**: `Poetix.Play("Beat")`, `Poetix.GetVar` / `SetVar`, `Poetix.WatchVar`, `Poetix.BlockInput`, `Poetix.History` and `Poetix.SaveState()`, with no references to set up.
* **Cross-Scene Persistence**: Story variables carry over between scenes, and **Keep Between Scenes** keeps one Dialogue Box for the whole game.
* **Rich StoryAsset Inspector**: Custom Inspector with story title banner, logline, stats breakdown (beats, variables, characters), 1-click Story Graph validation, and 1-click Story Constants generation.
* **Strongly-Typed Code Generation (`StoryConstantsGenerator`)**: Generate compile-time C# constants for story beats, blackboard variables, characters, and scenes (`StoryScenes`). Eliminates magic strings completely.
* **Human-Readable Semantic Identifiers**: Target dialogue beats and blackboard variables by semantic names (`"Kael - Campfire Greeting"`, `"Gold"`) instead of fragile hex GUIDs.
* **Rich Condition & Result Evaluation**:
  * Relational Operators: `==`, `!=`, `<`, `>`, `<=`, `>=`.
  * Boolean Conjunctions: `"logic": "&&"` (all conditions met) and `"logic": "||"` (any condition met).
  * State Mutations: `set`, `increment`, `decrement`.
  * Typed variables: `Number`, `Boolean`, and `String` via `StoryValue` with strict type-checked evaluation matching the Poetix Web App (`formatVersion: 1`).
* **Auto-Choices (`autoChoice: true`)**: Beats that evaluate conditions and automatically branch without prompting the player with choice buttons.
* **Line-Level Conditions & Line IDs**: Individual dialogue lines that dynamically skip when conditions are unmet, preserving `SimLine.LineId` for voiceover matching and localization.
* **Dynamic Text Templating**: Interpolate any blackboard variable in lines or choices (`"You carry {{Gold}} coins with you."`).
* **Silent Lines & Fast-Forwarding**: Empty-text lines (`txt: ""`) execute results silently and fast-forward to subsequent lines or choices without interrupting gameplay.
* **Dialogue History & Backlog**: Read `Poetix.History` or listen to `Poetix.HistoryAdded` to build visual novel log screens.
* **1-Line Save & Load Persistence**: Save and restore every variable and the line being shown with `Poetix.SaveState()` and `Poetix.LoadState()`.
* **Out-of-the-Box Presentation UI**: Complete uGUI window (`DialogueBox`) with typewriter streaming, portrait display, click-anywhere advance, choice hotkeys (`1-9`), and gamepad navigation.
* **Your Own Dialogue UI**: Listen to `Poetix.LineReady` and `Poetix.ChoicesReady`, answer with `Poetix.Continue()` and `Poetix.Choose()`. Nothing to inherit, and the built-in box uses the same events.
* **`[BeatPicker]` Inspector Attribute**: Select story beats from a searchable Inspector dropdown populated directly from the `.poetix` asset.
* **Debug Features, Off by Default**: Show unmet choices with their failed conditions, and add an in-game debug menu, each from one switch in the Inspector. Neither ever appears in release builds.
* **In-Game Developer Debug Suite (`DeveloperDebugHUD`)**: Toggle live variable editing, snapshots, beat jumping, and an event log with `[F1]` or `[~]`.

---

## 📦 Requirements & Compatibility

| Requirement | Minimum Supported |
| :--- | :--- |
| **Unity Version** | `2021.3` or newer. Tested on `2021.3 LTS`, `2022.3 LTS`, `6.0 LTS`, `6.1`, `6.3 LTS` and `6.6` |
| **API Compatibility** | `.NET Standard 2.1` |
| **Render Pipelines** | Universal RP (URP), High Definition RP (HDRP), Built-in Render Pipeline |
| **Dependencies** | `com.unity.ugui` (1.0.0+), `com.unity.inputsystem` (1.0.0+) |
| **Platforms** | Windows, macOS, Linux, iOS, Android, WebGL, Consoles (IL2CPP safe) |

---

## 🚀 Installation

### Option 1: Unity Package Manager (Git URL)
1. In Unity, open **Window ➔ Package Manager**.
2. Click the **`+`** button in the top-left corner and select **Add package from git URL...**
3. Enter:
   ```text
   https://github.com/lyon100/poetix-unity.git?path=Poetix
   ```

### Option 2: Unity Package (.unitypackage)
Download `Poetix-v1.1.0.unitypackage` from GitHub Releases or the Unity Asset Store and drag it into your Unity project.

### Option 3: Local Package (Manifest JSON)
Add the path (relative to your project's `Packages/` folder) in your `Packages/manifest.json`:
```json
{
  "dependencies": {
    "com.poetix.sdk": "file:../../Poetix"
  }
}
```

---

## 🎁 Samples

Poetix includes a self-contained **Quickstart Demo** directly inside the package:
1. Open **Window > Package Manager**.
2. Select **In Project** and click on **Poetix SDK**.
3. Expand the **Samples** tab and click **Import** next to **Quickstart Demo**.
4. Open `Assets/Samples/Poetix SDK/1.1.0/Quickstart Demo/QuickstartDemo.unity` and press **Play**!

---

## 🛠️ Quick Integration (3 Steps)

### Step 1: Launch Dialogue via UI
In your scene, select **Tools > Poetix > Create Dialogue Box** (or attach `DialogueBox` to an existing Canvas). Start a conversation with a single call:
```csharp
using UnityEngine;
using PoetixSDK;

public class QuestNPC : MonoBehaviour
{
    [SerializeField] private StoryAsset storyAsset;

    // Automatically generates an Inspector dropdown of all beats in storyAsset!
    [SerializeField, BeatPicker("storyAsset")]
    private string startingBeatName;

    public void Talk()
    {
        // Opens the Dialogue Box and starts the conversation at this beat
        Poetix.Play(storyAsset, startingBeatName);
    }
}
```

### Step 2: Freeze Player Movement During Dialogue
Listen to static lifecycle events anywhere in your gameplay code:
```csharp
using UnityEngine;
using PoetixSDK;

public class PlayerMovement : MonoBehaviour
{
    private bool _canMove = true;

    private void OnEnable()
    {
        Poetix.Started += HandleDialogueStarted;
        Poetix.Ended += HandleDialogueEnded;
    }

    private void OnDisable()
    {
        Poetix.Started -= HandleDialogueStarted;
        Poetix.Ended -= HandleDialogueEnded;
    }

    private void HandleDialogueStarted() => _canMove = false;
    private void HandleDialogueEnded() => _canMove = true;
}
```

### Step 3: Mutate Variables from Code
```csharp
using PoetixSDK;
using PoetixSDK.Generated;

// Read with type safety and fallback (using generated constants or string names)
int gold = Poetix.GetVar<int>(StoryVariables.Gold, defaultValue: 0);

// Change variables
Poetix.SetVar(StoryVariables.Gold, gold + 50);
Poetix.SetVar(StoryVariables.SwordUpgraded, true);

// React whenever a variable changes, e.g. a HUD counter
Poetix.WatchVar<int>(StoryVariables.Gold, (before, after) => goldLabel.text = after.ToString(), callNow: true);
```

---

## 🧪 Testing & Verification

Run the entire test suite without opening Unity:

```bash
dotnet test Poetix.sln
```

```text
Passed!  - Failed: 0, Passed: 422, Skipped: 0, Total: 422, Duration: ~150 ms
Statement Line Coverage: 100.0% (1,482 / 1,482 lines)
Branch Coverage:         91.9% (720 / 784 branches)
Fully Covered Classes:   34 / 34 classes (100.0%)
```

---

## 📚 Comprehensive Documentation

* **[Poetix Web Editor Guides](https://www.poetix.app/docs)**: Official documentation for the visual web authoring tool, canvas, blackboard, and AI co-writer.
* **[Quickstart & Recipes Guide](QUICKSTART.md)**: Full API reference, JSON story syntax cheat-sheet, audio recipes, and custom view guides.
* **[Core C# Simulation Engine](Runtime/Core/README.md)**: Headless simulation, CLI testing, and server-side narrative validation.
* **[Changelog](CHANGELOG.md)**: Release history and version notes.
* **[Third Party Notices](Third%20Party%20Notices.md)**: Open-source component attributions.

---

## 📄 License
This package is licensed under the [MIT License](LICENSE.md).
