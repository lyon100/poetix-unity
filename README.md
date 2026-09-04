# ⚔️ Dialogue Engine SDK & 2D Adventure Showcase

[![Unity Version](https://img.shields.io/badge/Unity-2021.3%20%7C%202022.3%20%7C%20Unity%206-blue.svg)](https://unity.com/)
[![Target Framework](https://img.shields.io/badge/.NET%20Standard-2.1-purple.svg)](https://dotnet.microsoft.com/)
[![Tests](https://img.shields.io/badge/Tests-56%2F56%20Passed-brightgreen.svg)](DemoCSLib/Tests~)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.md)

A high-performance, graph-based narrative dialogue engine for **Unity** and **pure C# applications**. Built from the ground up for commercial games requiring branching dialogue, stateful blackboards, conditional logic trees, auto-choice evaluation, and instant 1-line save/load persistence.

---

## 🏛️ Project Architecture: The 3 Pillars

This repository is structured into three decoupled tiers:

```mermaid
graph TD
    subgraph "Pillar 1: Core Engine SDK (UPM Package)"
        Core["DialogueSystem.Core (.NET Standard 2.1)<br/>• SceneSimulatorManager<br/>• RuntimeBlackboard & StoryValue<br/>• Condition & Result Evaluator<br/>• StoryValidator<br/>• StoryConstantsGenerator"]
        UnityBridge["DialogueSystem.Runtime (Unity)<br/>• DialogueRunner (MonoBehaviour)<br/>• DialogueAsset (ScriptableObject)<br/>• BeatPickerAttribute"]
    end

    subgraph "Pillar 2: Adaptable Presentation & Diagnostics"
        UI["DialogueSystem.UI<br/>• DialogueViewBase (Abstract View)<br/>• StandardDialogueUI (uGUI / TMP)<br/>• DialogueChoiceButton<br/>• DialogueAudioConfig"]
        DevTools["DialogueSystem.UI.Debug<br/>• DeveloperDebugHUD (F1/Tab)<br/>• Live Trace & Var Mutation Logger<br/>• Interactive Beat Graph Teleport"]
    end

    subgraph "Pillar 3: Showcase Sample Game"
        Sample["SampleGame2D<br/>• 2D Top-Down Adventure Demo<br/>• Hunter Kael, Blacksmith Varek, Guardian<br/>• Decoupled PlayerController2D<br/>• Quest & Karma Mechanics"]
    end

    UnityBridge --> Core
    UI --> UnityBridge
    DevTools --> UnityBridge
    Sample -.->|"Installed via UPM"| UI
    Sample -.->|"Installed via UPM"| UnityBridge
```

1. **[Core Engine SDK (`DemoCSLib`)](DemoCSLib/README.md)**:
   - **Pure .NET Standard 2.1**: Zero `UnityEngine` dependencies in `Core`. Evaluates dialogue graphs, string/numeric/boolean conditions, relational comparisons (`==, !=, <, >, <=, >=`), and arithmetic results.
   - Includes **StoryConstantsGenerator** for 1-click compile-time C# constants (`StoryVariables`, `StoryBeats`), `[BeatPicker]` inspector attribute, silent line fast-forwarding, and automated design-time `.story` validation.
   - Runs unit tests in **~100ms** via CLI (`dotnet test`).
2. **[Adaptable UI & Developer Suite (`DemoCSLib/Runtime/UI`)](DemoCSLib/QUICKSTART.md#5-adaptable-ui--presentation-layer-dialoguesystemui)**:
   - Drop-in presentation layer with typewriter text streaming, portrait presentation, dynamic choices, hotkeys (`1-4`), and pitch-jittered typewriter blips.
   - Built on `DialogueViewBase` so developers can build custom 3D floating speech bubbles, visual novels, or UI Toolkit views.
   - Full diagnostic suite (`DeveloperDebugHUD`) toggled via `[F1]` or `[Tab]` with live variable editing and dialogue trace feeds.
3. **[Showcase Sample Game (`SampleGame2D`)](SampleGame2D/README.md)**:
   - Playable 2D adventure demonstrating quests, karma mechanics, variable interpolation (`{{Gold}}`), sound effects, and NPC interactions.

---

## ⚡ Quick Start (Unity Package Manager)

### Installation
Add the package to your Unity project's `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.democslib.dialogue": "https://github.com/your-org/dialogue-engine-sdk.git?path=DemoCSLib",
    "com.unity.ugui": "1.0.0",
    "com.unity.inputsystem": "1.0.0"
  }
}
```

Or for local development (relative to your project's `Packages/` folder):
```json
"com.democslib.dialogue": "file:../../DemoCSLib"
```

### 30-Second Scene Setup
1. Add a **`DialogueRunner`** component to your scene.
2. Assign your `.story` asset (e.g. `sample_adventure.story`).
3. Add **`StandardDialogueUI`** to your Canvas.
4. Freeze player movement during dialogue with one line:
   ```csharp
   using UnityEngine;
   using DialogueSystem.UI;

   public class PlayerMovement : MonoBehaviour
   {
       [SerializeField] private PlayerController2D controller;

       private void OnEnable()
       {
           StandardDialogueUI.OnAnyDialogueOpened += () => controller.CanMove = false;
           StandardDialogueUI.OnAnyDialogueClosed += () => controller.CanMove = true;
       }

       private void OnDisable()
       {
           StandardDialogueUI.OnAnyDialogueOpened -= () => controller.CanMove = false;
           StandardDialogueUI.OnAnyDialogueClosed -= () => controller.CanMove = true;
       }
   }
   ```
5. Press Play!

👉 **[Read the complete 3-Minute Quickstart & Recipe Guide](DemoCSLib/QUICKSTART.md)**.

---

## 🧪 Testing & Verification

Run the entire test suite without opening Unity:

```bash
dotnet test DemoCSLib.sln
```

```text
Passed!  - Failed: 0, Passed: 56, Skipped: 0, Total: 56, Duration: 104 ms
```

---

## 📁 Repository Directory Layout

| Folder | Description | Target Profile |
| :--- | :--- | :--- |
| **[`DemoCSLib/`](DemoCSLib/)** | The standalone UPM package ready for Unity Package Manager & Asset Store. | Unity 2021.3+ |
| ├── [`Runtime/Core/`](DemoCSLib/Runtime/Core/) | Pure C# simulation engine, blackboard state & code generator. | `.NET Standard 2.1` |
| ├── [`Runtime/Unity/`](DemoCSLib/Runtime/Unity/) | MonoBehaviour runner, ScriptableObject wrapper, and beat pickers. | Unity Runtime |
| ├── [`Runtime/UI/`](DemoCSLib/Runtime/UI/) | Adaptable presentation views, choice buttons, and Developer Suite. | Unity uGUI / TMP |
| ├── [`Editor/`](DemoCSLib/Editor/) | Custom property drawers, code generator menu, and `.story` JSON importers. | Unity Editor |
| └── [`Tests~/`](DemoCSLib/Tests~) | 56 automated unit and integration tests. | `.NET 8.0` / xUnit |
| **[`SampleGame2D/`](SampleGame2D/)** | The complete 2D top-down sample game demonstrating the SDK. | Unity 2021.3+ |

---

## 📄 License
This project is licensed under the [MIT License](LICENSE.md).
