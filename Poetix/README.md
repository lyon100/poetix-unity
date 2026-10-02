# Poetix SDK (`com.poetix.sdk`)

[![Unity Version](https://img.shields.io/badge/Unity-2021.3%20%7C%202022.3%20%7C%20Unity%206-blue.svg)](https://unity.com/)
[![Target Framework](https://img.shields.io/badge/.NET%20Standard-2.1-purple.svg)](https://dotnet.microsoft.com/)
[![Tests](https://img.shields.io/badge/Tests-214%2F214%20Passed-brightgreen.svg)](Tests~)
[![Coverage](https://img.shields.io/badge/Coverage-100.0%25%20Line%20(34%2F34%20Classes)%20%7C%2091.9%25%20Branch-success.svg)](Tests~)
[![Code Style](https://img.shields.io/badge/Code%20Style-dotnet%20format%20verified-informational.svg)](../.editorconfig)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.md)

**Poetix SDK** is a high-performance, graph-based narrative dialogue and simulation engine for Unity and pure C# applications. Built for interactive fiction, RPG branching dialogue, quest tracking, and complex condition-based narrative trees authored with **Poetix**.

---

## ✨ Features

* **Pure C# Core Simulation**: Zero engine bloat. All dialogue progression, conditions, and state mutations run in headless CLI unit tests, cloud functions, or game servers.
* **1-Click Dialogue Canvas Spawner**: Create a complete, pre-configured dialogue system in any scene instantly via `GameObject > UI > Poetix > Standard Dialogue Canvas` or `Tools > Poetix > UI > Create Standard Dialogue Canvas`.
* **Rich DialogueAsset Inspector**: Custom Inspector with story title banner, logline, stats breakdown (beats, variables, characters), 1-click Story Graph validation, and 1-click Story Constants generation.
* **Strongly-Typed Code Generation (`StoryConstantsGenerator`)**: Generate compile-time C# constants for all story beats, blackboard variables, and characters via `Tools > Poetix > Generate Story Constants` or directly from the asset Inspector. Eliminates magic strings completely.
* **Human-Readable Semantic Identifiers**: Target dialogue beats and blackboard variables by semantic names (`"Kael - Campfire Greeting"`, `"Gold"`) instead of fragile hex GUIDs.
* **Rich Condition & Result Evaluation**:
  * Relational Operators: `==`, `!=`, `<`, `>`, `<=`, `>=`.
  * Boolean Conjunctions: `"logic": "&&"` (all conditions met) and `"logic": "||"` (any condition met).
  * Arithmetic Mutations: `=`, `+=`, `-=`, `*=`, `/=`.
  * Typed variables: `Number`, `Boolean`, and `String` comparisons with automatic type coercion.
* **Auto-Choices (`autoChoice: true`)**: Beats that evaluate conditions and automatically branch without prompting the player with choice buttons (e.g. gates that open only if you hold a sacred relic or blade).
* **Line-Level Conditions**: Individual dialogue lines that dynamically skip when conditions are unmet.
* **Dynamic Text Templating**: Interpolate any blackboard variable in lines or choices (`"You carry {{Gold}} coins with you."`).
* **Silent Lines & Fast-Forwarding**: Empty-text lines (`txt: ""`) execute results silently and fast-forward to subsequent lines or choices without interrupting gameplay.
* **Dialogue History & Backlog**: Query conversation history or hook into `OnHistoryEntryAdded` to build visual novel log screens.
* **1-Line Save & Load Persistence**: Export and restore all blackboard variables and the active story beat with `ExportStateJson()` and `ImportStateJson()`.
* **Out-of-the-Box Presentation UI**: Complete uGUI window (`StandardDialogueUI`) with typewriter streaming, portrait display, choice hotkeys (`1-4`), and pitch-jittered audio blips.
* **View Abstraction (`DialogueViewBase`)**: Write custom 3D floating speech bubbles, visual novels, or UI Toolkit views by inheriting from one base class.
* **`[BeatPicker]` Inspector Attribute**: Select story beats from a searchable Inspector dropdown populated directly from the `.story` asset.
* **Automatic Design-Time Asset Validation**: Unity importer automatically runs `StoryValidator` on `.story` files to catch missing variables, unreachable beats, and broken links at design time.
* **In-Game Developer Debug Suite (`DeveloperDebugHUD`)**: Toggle live variable editing, beat jumping, and trace diagnostics with `[F1]` or `[Tab]`.

---

## 📦 Requirements & Compatibility

| Requirement | Minimum Supported |
| :--- | :--- |
| **Unity Version** | `2021.3 LTS`, `2022.3 LTS`, `Unity 6` |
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
   https://github.com/your-org/poetix-unity-sdk.git?path=Poetix
   ```

### Option 2: Unity Package (.unitypackage)
Download `Poetix-v1.0.0.unitypackage` from GitHub Releases or the Unity Asset Store and drag it into your Unity project.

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
4. Open `Assets/Samples/Poetix SDK/1.0.0/Quickstart Demo/QuickstartDemo.unity` and press **Play**!

---

## 🛠️ Quick Integration (3 Steps)

### Step 1: Launch Dialogue via UI
In your scene, select **GameObject > UI > Poetix > Standard Dialogue Canvas** (or attach `StandardDialogueUI` to an existing Canvas). Start a conversation with a single call:
```csharp
using UnityEngine;
using Poetix;
using Poetix.UI;

public class QuestNPC : MonoBehaviour
{
    [SerializeField] private DialogueAsset storyAsset;
    
    // Automatically generates an Inspector dropdown of all beats in storyAsset!
    [SerializeField, BeatPicker("storyAsset")]
    private string startingBeatName;

    [SerializeField] private Sprite npcPortrait;

    public void Talk()
    {
        // Opens dialogue window, sets speaker portrait, and begins typewriter playback
        StandardDialogueUI.Instance.StartConversation(storyAsset, startingBeatName, npcPortrait);
    }
}
```

### Step 2: Freeze Player Movement During Dialogue
Listen to static lifecycle events anywhere in your gameplay code:
```csharp
using UnityEngine;
using Poetix.UI;

public class PlayerMovement : MonoBehaviour
{
    private bool _canMove = true;

    private void OnEnable()
    {
        StandardDialogueUI.OnAnyDialogueOpened += HandleDialogueOpened;
        StandardDialogueUI.OnAnyDialogueClosed += HandleDialogueClosed;
    }

    private void OnDisable()
    {
        StandardDialogueUI.OnAnyDialogueOpened -= HandleDialogueOpened;
        StandardDialogueUI.OnAnyDialogueClosed -= HandleDialogueClosed;
    }

    private void HandleDialogueOpened() => _canMove = false;
    private void HandleDialogueClosed() => _canMove = true;
}
```

### Step 3: Mutate Variables from Code
```csharp
using Poetix;
using Poetix.Generated;

// Access DialogueRunner in your scene
DialogueRunner runner = FindFirstObjectByType<DialogueRunner>();

// Read with type safety and fallback (using generated constants or string names)
int gold = runner.GetVar<int>(StoryVariables.Gold, defaultValue: 0);

// Mutate blackboard variables
runner.SetVar(StoryVariables.Gold, gold + 50);
runner.SetVar(StoryVariables.SwordUpgraded, true);
```

---

## 🧪 Testing & Verification

Run the entire test suite without opening Unity:

```bash
dotnet test Poetix.sln
```

```text
Passed!  - Failed: 0, Passed: 214, Skipped: 0, Total: 214, Duration: ~90 ms
Statement Line Coverage: 100.0% (1,482 / 1,482 lines)
Branch Coverage:         91.9% (720 / 784 branches)
Fully Covered Classes:   34 / 34 classes (100.0%)
```

---

## 📚 Comprehensive Documentation

* **[Quickstart & Recipes Guide](QUICKSTART.md)**: Full API reference, JSON story syntax cheat-sheet, audio recipes, and custom view guides.
* **[Core C# Simulation Engine](Runtime/Core/README.md)**: Headless simulation, CLI testing, and server-side narrative validation.
* **[Changelog](CHANGELOG.md)**: Release history and version notes.
* **[Third Party Notices](Third%20Party%20Notices.md)**: Open-source component attributions.

---

## 📄 License
This package is licensed under the [MIT License](LICENSE.md).
