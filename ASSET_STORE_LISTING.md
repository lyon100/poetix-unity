# 📦 Unity Asset Store Publisher Portal Listing: Poetix SDK

Use the text, tags, and technical specs below when submitting **Poetix SDK** to the [Unity Asset Store Publisher Portal](https://publisher.unity.com/).

---

## 🏷️ Metadata & Overview

- **Asset Title:** Poetix - Narrative Dialogue & Visual Fiction Engine
- **Short Description (max 255 chars):**  
  High-performance dialogue & narrative engine for Unity. Pure C# core, compile-time typed constants, rich conditions, dynamic {{variable}} interpolation, auto-choices, in-game debug HUD, and 1-line save/load persistence.
- **Category:** Tools / Visual Scripting & Narrative
- **Keywords / Tags:** `dialogue`, `narrative`, `story`, `rpg`, `branching`, `visual-novel`, `quest`, `typewriter`, `save-system`, `poetix`
- **Supported Unity Versions:** `2021.3.0` or higher (tested on `2021.3 LTS`, `2022.3 LTS`, and `Unity 6`)
- **License:** Standard Unity Asset Store EULA / MIT

---

## 📝 Store Description (Markdown / Rich Text)

```markdown
# ⚔️ Poetix: Narrative Dialogue & Visual Fiction Engine

**Poetix** is a high-performance, graph-based narrative dialogue and simulation engine built for commercial RPGs, visual novels, adventure games, and story-rich interactive experiences.

Whether you're developing branching NPC dialogue, complex quest condition trees, or procedural narrative logic, Poetix provides a rock-solid, decoupled foundation that runs both inside Unity and in headless C# server environments.

---

### ✨ Key Features

* **Decoupled Pure C# Core**: The entire simulation engine (`Poetix.Core`) is pure `.NET Standard 2.1` with zero `UnityEngine` dependencies. Run automated CLI tests or cloud game server simulations in ~100ms.
* **Compile-Time Code Generation (`StoryConstantsGenerator`)**: Say goodbye to fragile string IDs. 1-click generation creates strongly-typed C# constants for all story beats, characters, and blackboard variables.
* **Rich Condition & Result Evaluator**:
  * Relational Operators: `==`, `!=`, `<`, `>`, `<=`, `>=`.
  * Boolean Conjunctions: `&&` (All) and `||` (Any).
  * Numeric Mutations: `=`, `+=`, `-=`, `*=`, `/=`.
  * Typed variables with automatic coercion (`Number`, `Boolean`, `String`).
* **Auto-Choices (`autoChoice: true`)**: Beats that evaluate conditions and automatically branch without prompting the player with choice buttons (perfect for locked gates, skill checks, and stealth detection).
* **Dynamic Text Templating**: Seamlessly interpolate live blackboard variables anywhere in lines or choices (`"You carry {{Gold}} gold pieces with you."`).
* **Silent Lines & Fast-Forwarding**: Execute state results behind the scenes and advance immediately without jarring UI hiccups.
* **1-Line Save & Load Persistence**: Full serializable state snapshots (`ExportStateJson()` / `ImportStateJson()`) for instant save-game integration.
* **Out-of-the-Box Presentation UI**: Drop-in uGUI window (`StandardDialogueUI`) with customizable typewriter streaming, speaker portrait display, choice hotkeys (`1-4`), and pitch-jittered audio blips.
* **Extensible View Abstraction (`DialogueViewBase`)**: Create custom 3D speech bubbles, visual novel panels, or UI Toolkit views by inheriting from one base class.
* **`[BeatPicker]` Inspector Attribute**: Pick story beats directly from searchable dropdown menus in the Unity Inspector.
* **Static Story Graph Validator**: Catches broken transitions, missing variables, and orphaned beats at design time.
* **Live In-Game Developer Debug HUD**: Press `[F1]` or `[Tab]` during play to inspect live variables, teleport to any story beat, and trace narrative state mutations.

---

### 📦 What’s in the Box?

1. **Poetix Core & Runtime Engine**: Complete source code with full XML documentation.
2. **Standard Presentation UI & Audio Blip System**: Ready-to-use dialogue canvas with TextMesh Pro support.
3. **In-Game Developer Debug Suite (`DeveloperDebugHUD`)**: Live runtime debugger.
4. **Editor Tools**:
   * **1-Click Dialogue Canvas Creator** (`GameObject > UI > Poetix > Standard Dialogue Canvas`).
   * Custom `DialogueAsset` Inspector with Story Graph statistics and 1-click verification.
   * `[BeatPicker]` drawer.
   * C# Story Constants Generator menu.
   * 1-click `.unitypackage` Exporter.
5. **Quickstart Sample**: Self-contained sample scene, scripts, and multi-beat branching story accessible directly via Unity's Package Manager **Samples** tab.
6. **214 Automated Unit Tests**: Comprehensive test suite covering sunny flows, edge cases, and rainy error handling with **100.0% statement line coverage across all 34 classes**.

---

### ⚙️ Technical Details

* **Target API:** `.NET Standard 2.1` / C# 9.0+
* **Render Pipeline Compatibility:**
  * Universal Render Pipeline (URP) ✅
  * High Definition Render Pipeline (HDRP) ✅
  * Built-in Render Pipeline ✅
* **Platform Compatibility:**
  * Windows, macOS, Linux Standalone ✅
  * iOS, Android, WebGL ✅
  * Consoles: Nintendo Switch, PlayStation, Xbox (IL2CPP Safe) ✅
* **Dependencies:**
  * `com.unity.ugui` (1.0.0 or higher)
  * `com.unity.inputsystem` (1.0.0 or higher)
* **Performance:** Zero garbage allocation during steady-state dialogue playback.
```

---

## 📋 Publisher Submission Checklist

- [x] Package compiles with **0 errors and 0 warnings** under Unity 2021.3 LTS, 2022.3 LTS, and Unity 6.
- [x] No hardcoded third-party DLLs or unauthorized GPL dependencies.
- [x] All public methods, properties, and fields have thorough XML doc comments (`/// <summary>`).
- [x] Includes clean `.meta` files for all assets and scripts.
- [x] Contains `LICENSE.md`, `CHANGELOG.md`, `QUICKSTART.md`, and `Third Party Notices.md`.
- [x] Verified sample included in `Samples~/Quickstart Demo` with Package Manager manifest registration.
- [x] 100% passing automated test suite (214/214 passed).
