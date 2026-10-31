# 📦 Unity Asset Store Publisher Portal Listing: Poetix SDK

Use the text, tags, and technical specs below when submitting **Poetix SDK** to the [Unity Asset Store Publisher Portal](https://publisher.unity.com/).

---

## 🏷️ Metadata & Overview

- **Asset Title:** Poetix - Narrative Dialogue & Visual Fiction Engine
- **Short Description (max 255 chars):**
  High-performance dialogue engine for Unity. Pure C# core, zero-code triggers, 4 art-directed themes, story inspector, cloud sync, typewriter cadence, skip mode, typed constants, rich conditions, and 1-line save/load persistence.
- **Category:** Tools / Visual Scripting & Narrative
- **Keywords / Tags:** `dialogue`, `narrative`, `story`, `rpg`, `branching`, `visual-novel`, `quest`, `typewriter`, `save-system`, `theming`, `fast-forward`, `poetix`
- **Supported Unity Versions:** `2021.3.0` or higher (tested on `2021.3 LTS`, `2022.3 LTS`, `6.0 LTS`, `6.1`, `6.3 LTS` and `6.6`)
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
* **Universal Zero-Code Interaction (`DialogueStarter`)**: Drop-in 2D/3D component that starts a conversation on an interact key in range (`E`, `F`, `Enter`, `Space`, Gamepad South), when the player walks in, or from your own code, with floating prompts, UnityEvents and Inspector setup checks.
* **Themes With Real Art, Fonts and Sounds**: four built-in `DialogueTheme`s (*Modern Minimal*, *Fantasy Parchment*, *Retro Pixel* and *High Contrast*), each with its own fonts, panel art, choice style, animations and sounds. Customize any of them in one click, with a live preview. Player text size and reduced-motion settings included.
* **Visual Story Inspector Editor Window**: Full-featured in-engine visual browser (`Tools > Poetix > Story Inspector`) with global search, beat explorer with interactive jump links, scenes, character portrait directory, blackboard variables, and real-time graph validation.
* **Fast-Forward / Skip Mode**: Hold `Ctrl`, `Tab`, or Gamepad Right Shoulder (`RB`/`R1`) to rapidly fast-forward through read dialogue with strict choice decision barrier safety.
* **Studio-Grade Typewriter with Natural Cadence**: Automatic breathing pauses on commas/semicolons and sentence terminals (`.!?`), math/decimal preservation, and dialogue that keeps running in a pause menu that stops time (or freezes with the game, if you prefer).
* **Inspector Character Profiles & Audio Voices**: Map Character IDs directly to display names, portraits, voice blip audio clips, and pitch offsets right inside the Inspector with zero code.
* **Serialized `UnityEvent` Suite**: Rich Inspector event hooks (`onDialogueStarted`, `onDialogueEnded`, `onLineReady`, `onChoiceSelected`) for triggering Cinemachine cameras, character animations (`isTalking`), and audio stings without writing glue code.
* **In-Engine 1-Click Cloud Sync**: Asynchronously sync and download stories from web export URLs (`https://.../export/{hash}`) directly into local `.poetix` assets with automatic C# constants generation.
* **Compile-Time Code Generation (`StoryConstantsGenerator`)**: Say goodbye to fragile string IDs. 1-click generation creates strongly-typed C# constants for all story beats, characters, and variables, and keeps them up to date with the story.
* **Rich Condition & Result Evaluator**:
  * Relational Operators: `==`, `!=`, `<`, `>`, `<=`, `>=`.
  * Boolean Conjunctions: `&&` (All) and `||` (Any).
  * Numeric Mutations: `=`, `+=`, `-=`, `*=`, `/=`.
  * Typed variables with automatic coercion (`Number`, `Boolean`, `String`).
* **Auto-Choices (`autoChoice: true`)**: Beats that evaluate conditions and automatically branch without prompting the player with choice buttons (perfect for locked gates, skill checks, and stealth detection).
* **Line-Level Conditions & Line IDs**: Individual dialogue lines that dynamically skip when conditions are unmet, preserving `SimLine.LineId` for voiceover matching and localization.
* **Dynamic Text Templating**: Seamlessly interpolate live blackboard variables anywhere in lines or choices (`"You carry {{Gold}} gold pieces with you."`).
* **Silent Lines & Fast-Forwarding**: Execute state results behind the scenes and advance immediately without jarring UI hiccups.
* **1-Line Save & Load Persistence**: Full serializable state snapshots (`ExportStateJson()` / `ImportStateJson()`) with cross-scene persistence and static blackboard caching.
* **Dialogue Cancellation / Abort API**: Cancel or interrupt conversations cleanly with `StopDialogue()` and `CloseDialogue()`.
* **Production Safety (`DialogueDebugMode`)**: `AutoDetect`, `AlwaysOn`, `AlwaysOff` automatically silences unmet condition reasons and dev HUD cheat keys in release builds.
* **Out-of-the-Box Presentation UI**: Drop-in uGUI window (`DialogueBox`) with customizable typewriter streaming, speaker portrait display, choice hotkeys (`1-9`), and click-anywhere advance.
* **Your Own Dialogue UI in a Few Lines**: Build speech bubbles, visual novel panels or UI Toolkit views by listening to `Poetix.LineReady` and `Poetix.ChoicesReady`. Nothing to inherit; Poetix still runs the story logic.
* **`[BeatPicker]` Inspector Attribute**: Pick story beats directly from searchable dropdown menus in the Unity Inspector.
* **Static Story Graph Validator**: Catches broken transitions, missing variables, and orphaned beats at design time.
* **Live In-Game Developer Debug HUD**: Press `[F1]` or `[Tab]` during play to inspect live variables, teleport to any story beat, and trace narrative state mutations.

---

### 📦 What’s in the Box?

1. **Poetix Core & Runtime Engine**: Complete source code with full XML documentation.
2. **Standard Presentation UI, Theming & Audio Blip System**: Ready-to-use dialogue box with TextMesh Pro support, 4 built-in themes, and studio typewriter cadence.
3. **Zero-Code `DialogueStarter`**: 2D/3D drop-in interaction component.
4. **Visual Story Inspector**: In-engine narrative browser (`Tools > Poetix > Story Inspector`).
5. **In-Engine Cloud Sync**: 1-click web narrative importer (`Tools > Poetix > Cloud Sync...`).
6. **In-Game Developer Debug Suite (`DeveloperDebugHUD`)**: Live runtime debugger with production safety modes.
7. **Editor Tools**:
   * **1-Click Dialogue Box** (`Tools > Poetix > Create Dialogue Box`).
   * Custom `StoryAsset` Inspector with Story Graph statistics, cloud sync, and 1-click verification.
   * `[BeatPicker]` drawer.
   * C# Story Constants Generator menu.
   * 1-click `.unitypackage` Exporter.
8. **Quickstart Sample**: Self-contained sample scene, scripts, and multi-beat branching story accessible directly via Unity's Package Manager **Samples** tab.
9. **344 Automated Unit Tests**: Comprehensive test suite covering sunny flows, edge cases, and rainy error handling with **100.0% statement line coverage across all 34 classes**.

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

- [x] Package compiles with **0 errors and 0 warnings** under Unity 2021.3 LTS, 2022.3 LTS, 6.0 LTS, 6.1, 6.3 LTS and 6.6, with both the legacy Input Manager and the Input System.
- [x] No hardcoded third-party DLLs or unauthorized GPL dependencies.
- [x] All public methods, properties, and fields have thorough XML doc comments (`/// <summary>`).
- [x] Includes clean `.meta` files for all assets and scripts.
- [x] Contains `LICENSE.md`, `CHANGELOG.md`, `QUICKSTART.md`, `THEMING.md`, and `Third Party Notices.md`.
- [x] Verified sample included in `Samples~/Quickstart Demo` with Package Manager manifest registration.
- [x] 100% passing automated test suite (344/344 passed).
