# ⚔️ Poetix SDK & The Forsaken Outpost

[![Unity Version](https://img.shields.io/badge/Unity-2021.3%20%7C%202022.3%20%7C%20Unity%206-blue.svg)](https://unity.com/)
[![Target Framework](https://img.shields.io/badge/.NET%20Standard-2.1-purple.svg)](https://dotnet.microsoft.com/)
[![CI Build & Tests](https://img.shields.io/badge/CI-214%2F214%20Passed-brightgreen.svg)](.github/workflows/ci.yml)
[![Coverage](https://img.shields.io/badge/Coverage-100.0%25%20Line%20(34%2F34%20Classes)%20%7C%2091.9%25%20Branch-success.svg)](Poetix/Tests~)
[![Code Style](https://img.shields.io/badge/Code%20Style-dotnet%20format%20verified-informational.svg)](.editorconfig)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.md)

**Poetix SDK** is a high-performance, graph-based narrative dialogue and simulation engine for **Unity** and **pure C# applications**. Built from the ground up for commercial games requiring branching dialogue, stateful blackboards, conditional logic trees, auto-choice evaluation, and instant 1-line save/load persistence.

---

## ⚖️ Why Poetix? (Feature Comparison)

| Feature | **Poetix SDK** | **Yarn Spinner** | **Ink (inkle)** | **Dialogue System for Unity** |
| :--- | :---: | :---: | :---: | :---: |
| **Pure C# Decoupled Core** | ✅ **Yes** (`.NET Standard 2.1`) | ⚠️ Partial (Custom VM) | ⚠️ Partial (C# Port of Ink VM) | ❌ No (Tied to `UnityEngine`) |
| **Headless CI / Server Simulation** | ✅ **Yes** (`dotnet test` in ~100ms) | ⚠️ Complex setup | ⚠️ Complex setup | ❌ Requires Unity Editor |
| **Statement Line Coverage** | ✅ **100.0% (34/34 classes)** | ⚠️ Unspecified | ⚠️ Partial | ❌ No automated tests |
| **Compile-Time Typed Code Generation** | ✅ **Yes** (Beats & Vars typed constants) | ❌ String-based / Roslyn parser | ❌ String-based queries | ❌ Lua strings / Magic strings |
| **Out-of-the-Box In-Game Debug HUD** | ✅ **Yes** (`[F1]`/`[Tab]` beat teleport & live vars) | ❌ Custom UI needed | ❌ Custom UI needed | ⚠️ Separate window |
| **Single-Line Save & Load** | ✅ **Yes** (`ExportStateJson` / `ImportStateJson`) | ⚠️ Manual variable storage | ⚠️ JSON snapshot string | ⚠️ Complex database system |
| **1-Click Dialogue Canvas Setup** | ✅ **Yes** (`GameObject > UI > Poetix`) | ❌ Manual setup | ❌ Manual setup | ⚠️ Wizard menu |
| **Static Design-Time Graph Validation** | ✅ **Yes** (`StoryValidator` with error logs) | ⚠️ Compiler diagnostics | ⚠️ Inky compiler warnings | ⚠️ Inspector checks |
| **Lightweight Footprint** | ✅ **Yes** (<250 KB runtime dll) | ⚠️ Medium | ⚠️ Medium | ❌ Heavy (100+ MB) |
| **Architecture** | Clean MVC + Abstract Views | Node-based Script | Narrative Scripting Language | Database / Lua-driven Engine |
| **License** | **MIT License** | MIT License | MIT License | Commercial ($85+) |

---

## 🏛️ Project Architecture: The 3 Pillars

This repository is structured into three cleanly decoupled tiers:

```mermaid
graph TD
    subgraph "Pillar 1: Core Engine SDK (UPM Package)"
        Core["Poetix.Core (.NET Standard 2.1)<br/>• SceneSimulatorManager<br/>• RuntimeBlackboard & StoryValue<br/>• Condition & Result Evaluator<br/>• StoryValidator<br/>• StoryConstantsGenerator"]
        UnityBridge["Poetix.Runtime (Unity)<br/>• DialogueRunner (MonoBehaviour)<br/>• DialogueAsset (ScriptableObject)<br/>• BeatPickerAttribute"]
    end

    subgraph "Pillar 2: Adaptable Presentation & Diagnostics"
        UI["Poetix.UI<br/>• DialogueViewBase (Abstract View)<br/>• StandardDialogueUI (uGUI / TMP)<br/>• DialogueChoiceButton<br/>• DialogueAudioConfig"]
        DevTools["Poetix.UI.Debug<br/>• DeveloperDebugHUD (F1/Tab)<br/>• Live Trace & Var Mutation Logger<br/>• Interactive Beat Graph Teleport"]
    end

    subgraph "Pillar 3: Showcase Sample Game"
        Sample["The Forsaken Outpost (SampleGame2D)<br/>• 2D Top-Down Adventure Demo<br/>• Hunter Kael, Blacksmith Varek, Guardian<br/>• Decoupled PlayerController2D<br/>• Quest & Karma Mechanics"]
    end

    UnityBridge --> Core
    UI --> UnityBridge
    DevTools --> UnityBridge
    Sample -.->|"Installed via UPM"| UI
    Sample -.->|"Installed via UPM"| UnityBridge
```

1. **[Poetix SDK (`Poetix`)](Poetix/README.md)**:
   - **Pure .NET Standard 2.1**: Zero `UnityEngine` dependencies in `Poetix.Core`. Evaluates dialogue graphs, string/numeric/boolean conditions, relational comparisons (`==, !=, <, >, <=, >=`), and arithmetic results.
   - Includes **StoryConstantsGenerator** for 1-click compile-time C# constants (`StoryVariables`, `StoryBeats`), custom **DialogueAssetEditor** inspector, `[BeatPicker]` inspector attribute, silent line fast-forwarding, and automated design-time `.story` validation.
   - **100% Statement Line Coverage**: 214 unit tests run in **<100ms** via CLI (`dotnet test`) achieving **100.0% line coverage (1,482 / 1,482 lines) across all 34 classes**.
2. **[Adaptable UI & Developer Suite (`Poetix/Runtime/UI`)](Poetix/QUICKSTART.md#6-adaptable-ui--presentation-layer-poetixui)**:
   - Drop-in presentation layer with typewriter text streaming, portrait presentation, dynamic choices, hotkeys (`1-4`), and pitch-jittered typewriter blips.
   - **1-Click Dialogue Canvas Spawner**: In any scene, select **GameObject > UI > Poetix > Standard Dialogue Canvas** to spawn a complete, pre-styled dialogue window instantly.
   - Full diagnostic suite (`DeveloperDebugHUD`) toggled via `[F1]` or `[Tab]` with live variable editing and dialogue trace feeds.
3. **[Showcase Sample Game (`SampleGame2D`)](SampleGame2D/README.md)**:
   - Playable 2D adventure: *The Forsaken Outpost*, demonstrating quests, karma mechanics, variable interpolation (`{{Gold}}`), sound effects, and NPC interactions.

---

## ⚡ 60-Second Quickstart

### 1. Installation

#### Option A: Unity Package Manager (Git URL)
Add directly via Unity's Package Manager (**Window > Package Manager > [+] > Add package from git URL...**):
```text
https://github.com/your-org/poetix-unity-sdk.git?path=Poetix
```

#### Option B: Manifest JSON
Add to your project's `Packages/manifest.json`:
```json
{
  "dependencies": {
    "com.poetix.sdk": "https://github.com/your-org/poetix-unity-sdk.git?path=Poetix",
    "com.unity.ugui": "1.0.0",
    "com.unity.inputsystem": "1.0.0"
  }
}
```

#### Option C: Unity Package (.unitypackage)
Download the latest `Poetix-v1.0.0.unitypackage` from [GitHub Releases](https://github.com/your-org/poetix-unity-sdk/releases) or the [Unity Asset Store](https://assetstore.unity.com).

---

### 2. Scene Setup (1-Click)

1. In your scene, select **GameObject > UI > Poetix > Standard Dialogue Canvas**.
   - This automatically creates the Canvas, `StandardDialogueUI`, text components, choices container, EventSystem, and `DialogueRunner`!
2. Assign your `.story` asset (e.g. `sample_adventure.story`) to `DialogueRunner`.
3. Trigger conversation from your NPC or quest script:

```csharp
using UnityEngine;
using Poetix;
using Poetix.UI;

public class QuestNPC : MonoBehaviour
{
    [SerializeField] private DialogueAsset storyAsset;
    [SerializeField, BeatPicker("storyAsset")] private string startingBeat = "Greeting";
    [SerializeField] private Sprite npcPortrait;

    public void OnInteract()
    {
        StandardDialogueUI.Instance.StartConversation(storyAsset, startingBeat, npcPortrait);
    }
}
```

4. Lock player movement while dialogue is open with static events:

```csharp
private void OnEnable()
{
    StandardDialogueUI.OnAnyDialogueOpened += () => canMove = false;
    StandardDialogueUI.OnAnyDialogueClosed += () => canMove = true;
}

private void OnDisable()
{
    StandardDialogueUI.OnAnyDialogueOpened -= () => canMove = false;
    StandardDialogueUI.OnAnyDialogueClosed -= () => canMove = true;
}
```

5. Press Play! Press `[F1]` or `[Tab]` anytime during playmode to open the in-game debug HUD.

👉 **[Read the Complete 3-Minute Quickstart & Recipe Guide](Poetix/QUICKSTART.md)**

---

## 🧪 Testing & Quality Assurance

Poetix enforces strict software engineering standards with zero compiler warnings and 100% line coverage:

```bash
# Verify formatting
dotnet format Poetix.sln --verify-no-changes

# Build with zero warnings as errors
dotnet build Poetix.sln -c Release /p:TreatWarningsAsErrors=true

# Run all 214 automated unit tests
dotnet test Poetix.sln -c Release
```

```text
Passed!  - Failed: 0, Passed: 214, Skipped: 0, Total: 214, Duration: ~90 ms
Statement Line Coverage: 100.0% (1,482 / 1,482 lines)
Branch Coverage:         91.9% (720 / 784 branches)
Fully Covered Classes:   34 / 34 classes (100.0%)
```

---

## 📁 Repository Directory Layout

| Folder | Description | Target Profile |
| :--- | :--- | :--- |
| **[`Poetix/`](Poetix/)** | Standalone UPM package ready for Unity Package Manager & Asset Store. | Unity 2021.3+ |
| ├── [`Runtime/Core/`](Poetix/Runtime/Core/) | Pure C# simulation engine, blackboard state & code generator. | `.NET Standard 2.1` |
| ├── [`Runtime/Unity/`](Poetix/Runtime/Unity/) | MonoBehaviour runner, ScriptableObject wrapper, and beat pickers. | Unity Runtime |
| ├── [`Runtime/UI/`](Poetix/Runtime/UI/) | Adaptable presentation views, choice buttons, and Developer Suite. | Unity uGUI / TMP |
| ├── [`Editor/`](Poetix/Editor/) | Custom property drawers, DialogueAsset inspector, code generator & package exporter. | Unity Editor |
| ├── [`Samples~/`](Poetix/Samples~) | Self-contained Quickstart Demo imported via Package Manager. | Unity Runtime |
| └── [`Tests~/`](Poetix/Tests~) | 214 automated unit and integration tests. | `.NET 8.0` / xUnit |
| **[`SampleGame2D/`](SampleGame2D/)** | *The Forsaken Outpost* 2D top-down showcase game demonstrating the SDK. | Unity 2021.3+ |
| **[`.github/`](.github/)** | GitHub Actions CI workflow, issue templates, and pull request configs. | GitHub |

---

## 🤝 Contributing
Contributions are welcome! Please review [CONTRIBUTING.md](CONTRIBUTING.md) for architectural guidelines, coding style, and testing instructions.

---

## 📄 License
This project is licensed under the [MIT License](LICENSE.md).
