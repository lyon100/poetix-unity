# ⚔️ Poetix SDK & The Forsaken Outpost

[![Unity Version](https://img.shields.io/badge/Unity-2021.3%20%7C%202022.3%20%7C%20Unity%206-blue.svg)](https://unity.com/)
[![Target Framework](https://img.shields.io/badge/.NET%20Standard-2.1-purple.svg)](https://dotnet.microsoft.com/)
[![CI Build & Tests](https://img.shields.io/badge/CI-344%2F344%20Passed-brightgreen.svg)](.github/workflows/ci.yml)
[![Coverage](https://img.shields.io/badge/Coverage-100.0%25%20Line%20(34%2F34%20Classes)%20%7C%2091.9%25%20Branch-success.svg)](Poetix/Tests~)
[![Code Style](https://img.shields.io/badge/Code%20Style-dotnet%20format%20verified-informational.svg)](.editorconfig)
[![License](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.md)

**Poetix SDK** is a high-performance, graph-based narrative dialogue and simulation engine for **Unity** and **pure C# applications**. Built from the ground up for commercial games requiring branching dialogue, stateful blackboards, conditional logic trees, auto-choice evaluation, and instant 1-line save/load persistence.

---

## ⚖️ Why Poetix? (Feature Comparison)

| Feature | **Poetix SDK** | **Yarn Spinner** | **Ink (inkle)** | **Dialogue System for Unity** |
| :--- | :---: | :---: | :---: | :---: |
| **Pure C# Decoupled Core** | ✅ **Yes** (`.NET Standard 2.1`) | ⚠️ Partial (Custom VM) | ⚠️ Partial (C# Port of Ink VM) | ❌ No (Tied to `UnityEngine`) |
| **Universal Zero-Code Trigger** | ✅ **Yes** (`DialogueTrigger` 2D/3D/Keys) | ⚠️ Sample scripts only | ❌ Manual C# coding | ⚠️ Complex component |
| **ScriptableObject Theming** | ✅ **Yes** (5 Presets + Live Preview) | ❌ Manual UI styling | ❌ Manual UI styling | ⚠️ Template swapping |
| **Visual In-Engine Story Inspector** | ✅ **Yes** (Beats, Scenes, Vars, Jump Links) | ⚠️ Graph view window | ❌ Inky external app only | ⚠️ Heavy DB window |
| **1-Click Web Cloud Sync** | ✅ **Yes** (Async sync from web URL) | ❌ Manual file copy | ❌ Inky export required | ❌ None |
| **Headless CI / Server Simulation** | ✅ **Yes** (`dotnet test` in ~100ms) | ⚠️ Complex setup | ⚠️ Complex setup | ❌ Requires Unity Editor |
| **Statement Line Coverage** | ✅ **100.0% (34/34 classes)** | ⚠️ Unspecified | ⚠️ Partial | ❌ No automated tests |
| **Compile-Time Typed Code Generation** | ✅ **Yes** (Beats, Vars, Scenes constants) | ❌ String-based / Roslyn parser | ❌ String-based queries | ❌ Lua strings / Magic strings |
| **Out-of-the-Box In-Game Debug HUD** | ✅ **Yes** (`[F1]`/`[Tab]` beat teleport & live vars) | ❌ Custom UI needed | ❌ Custom UI needed | ⚠️ Separate window |
| **Fast-Forward & Typewriter Cadence** | ✅ **Yes** (Punctuation cadence + Ctrl/Tab skip) | ⚠️ Basic skip | ⚠️ Basic skip | ⚠️ Basic skip |
| **Single-Line Save & Load** | ✅ **Yes** (`ExportStateJson` / `ImportStateJson`) | ⚠️ Manual variable storage | ⚠️ JSON snapshot string | ⚠️ Complex database system |
| **1-Click Dialogue Canvas Setup** | ✅ **Yes** (`GameObject > UI > Poetix`) | ❌ Manual setup | ❌ Manual setup | ⚠️ Wizard menu |
| **Static Design-Time Graph Validation** | ✅ **Yes** (`StoryValidator` with error logs) | ⚠️ Compiler diagnostics | ⚠️ Inky compiler warnings | ⚠️ Inspector checks |
| **Lightweight Footprint** | ✅ **Yes** (<250 KB runtime dll) | ⚠️ Medium | ⚠️ Medium | ❌ Heavy (100+ MB) |
| **Architecture** | Clean MVC + Polymorphic Views | Node-based Script | Narrative Scripting Language | Database / Lua-driven Engine |
| **License** | **MIT License** | MIT License | MIT License | Commercial ($85+) |

---

## 🏛️ Project Architecture: The 3 Pillars

This repository is structured into three cleanly decoupled tiers:

```mermaid
graph TD
    subgraph "Pillar 1: Core Engine SDK (UPM Package)"
        Core["<b>Poetix.Core (.NET Standard 2.1)</b><br/>────────────────────────────────────────────────────────────<br/>• SceneSimulatorManager & Graph Traversal<br/>• RuntimeBlackboard & Stateful Variables<br/>• Condition & Result Evaluator<br/>• StoryValidator Diagnostics<br/>• Type-Safe StoryConstantsGenerator<br/>• Natural Punctuation Typewriter Cadence"]
        UnityBridge["<b>Poetix.Runtime (Unity Bridge)</b><br/>────────────────────────────────────────────────────────────<br/>• DialogueRunner (MonoBehaviour Singleton)<br/>• DialogueTrigger (2D / 3D / Keys Drop-In)<br/>• DialogueAsset (ScriptableObject Wrapper)<br/>• BeatPickerAttribute (Inspector Drawer)"]
    end

    subgraph "Pillar 2: Adaptable Presentation, Theming & Tools"
        UI["<b>Poetix.UI & Presentation</b><br/>────────────────────────────────────────────────────────────<br/>• DialogueViewBase (Polymorphic Views)<br/>• StandardDialogueUI (uGUI / TextMesh Pro)<br/>• DialogueTheme (5 Visual Theme Presets)<br/>• Character Profiles & Audio Voice Config<br/>• Fast-Forward & Skip Mode (Choice Guarded)<br/>• DialogueChoiceButton & Pitch Typewriter SFX"]
        DevTools["<b>Poetix.UI.Debug & Poetix.Editor</b><br/>────────────────────────────────────────────────────────────<br/>• StoryInspectorWindow (Visual Story Browser)<br/>• StoryCloudSyncUtility (Async Web Sync)<br/>• DeveloperDebugHUD (F1 / Tab Beat Jumper)<br/>• Live Execution & Var Mutation Logger"]
    end

    subgraph "Pillar 3: Showcase Sample Game"
        Sample["<b>The Forsaken Outpost (PoetixDemo)</b><br/>────────────────────────────────────────────────────────────<br/>• 2D Top-Down Adventure Demo Showcase<br/>• Hunter Kael, Blacksmith Varek & Guardian<br/>• Decoupled PlayerController2D Interaction<br/>• Stateful Quests, Karma & Narrative Branching"]
    end

    Core --> UnityBridge
    UnityBridge --> UI
    UnityBridge --> DevTools
    UI -.->|"Sample Scene"| Sample
    DevTools -.->|"Authoring & Debugging"| Sample
```

1. **[Poetix SDK (`Poetix`)](Poetix/README.md)**:
   - **Pure .NET Standard 2.1**: Zero `UnityEngine` dependencies in `Poetix.Core`. Evaluates dialogue graphs, conditions, mathematical comparisons, and auto-choices.
   - Includes **DialogueTrigger** for zero-code 2D/3D interaction, **StoryConstantsGenerator** for compile-time constants (`StoryVariables`, `StoryBeats`, `StoryScenes`), **StoryInspectorWindow** for visual story browsing, **StoryCloudSyncUtility** for 1-click web sync, and `[BeatPicker]` dropdowns.
   - **344 Automated Unit Tests**: Runs in **<100ms** via CLI (`dotnet test`).
2. **[Adaptable UI, Theming & Developer Suite (`Poetix/Runtime/UI`)](Poetix/QUICKSTART.md#6-adaptable-ui--presentation-layer-poetixui)**:
   - Drop-in presentation layer with studio-grade typewriter streaming, natural punctuation cadence, unscaled time support, portrait presentation, character voices, and fast-forward skipping (`Ctrl`/`Tab`/Gamepad `RB`).
   - **5 Predefined Visual Themes**: Modern Minimal Dark/Silver, Fantasy Parchment, Retro 8-Bit Pixel, Cyber Gold, and Clean Minimal White.
   - **1-Click Dialogue Canvas Spawner**: In any scene, select **GameObject > UI > Poetix > Standard Dialogue Canvas** to spawn a complete dialogue system instantly.
   - Full diagnostic suite (`DeveloperDebugHUD`) toggled via `[F1]` or `[Tab]` with production safety modes (`DialogueDebugMode`).
3. **[Showcase Sample Game (`PoetixDemo`)](PoetixDemo/README.md)**:
   - Playable 2D adventure: *The Forsaken Outpost*, demonstrating quests, karma mechanics, variable interpolation (`{{Gold}}`), sound effects, and NPC interactions.

---

## ⚡ 60-Second Quickstart

### 1. Installation

#### Option A: Unity Package Manager (Git URL)
Add directly via Unity's Package Manager (**Window > Package Manager > [+] > Add package from git URL...**):
```text
https://github.com/lyon100/poetix-unity.git?path=Poetix
```

#### Option B: Manifest JSON
Add to your project's `Packages/manifest.json`:
```json
{
  "dependencies": {
    "com.poetix.sdk": "https://github.com/lyon100/poetix-unity.git?path=Poetix",
    "com.unity.ugui": "1.0.0",
    "com.unity.inputsystem": "1.0.0"
  }
}
```

#### Option C: Unity Package (.unitypackage)
Download the latest `Poetix-v1.1.0.unitypackage` from [GitHub Releases](https://github.com/lyon100/poetix-unity/releases) or the [Unity Asset Store](https://assetstore.unity.com).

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

# Run all 344 automated unit tests
dotnet test Poetix.sln -c Release
```

```text
Passed!  - Failed: 0, Passed: 344, Skipped: 0, Total: 344, Duration: ~100 ms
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
| └── [`Tests~/`](Poetix/Tests~) | 344 automated unit and integration tests. | `.NET 8.0` / xUnit |
| **[`PoetixDemo/`](PoetixDemo/)** | *The Forsaken Outpost* 2D top-down showcase game demonstrating the SDK. | Unity 2021.3+ |
| **[`.github/`](.github/)** | GitHub Actions CI workflow, issue templates, and pull request configs. | GitHub |

---

## 🤝 Contributing
Contributions are welcome! Please review [CONTRIBUTING.md](CONTRIBUTING.md) for architectural guidelines, coding style, and testing instructions.

---

## 📄 License
This project is licensed under the [MIT License](LICENSE.md).
