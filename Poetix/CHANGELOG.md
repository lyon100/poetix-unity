# Changelog

All notable changes to the **Poetix SDK** (`com.poetix.sdk`) will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [1.0.0] - 2026-09-04

### Added
* **Core Simulation Engine (`Poetix.Core`)**:
  * Decoupled .NET Standard 2.1 narrative state machine with zero `UnityEngine` dependencies.
  * Graph traversal, beat resolution, and choice routing in `SceneSimulatorManager`.
  * `RuntimeBlackboard` supporting `Number`, `Boolean`, and `String` variables with type coercion and dynamic template string formatting (`{{var}}`).
  * Relational condition evaluation (`==`, `!=`, `<`, `>`, `<=`, `>=`) with `&&` and `||` logic conjunctions.
  * Result execution (`set`, `add`, `subtract`, `increment`, `decrement`).
  * Auto-choice beats (`autoChoice: true`) evaluating conditions sequentially with automatic progression and fallback handling.
  * Silent action lines (`txt: ""`) for instant fast-forwarding cutscenes and background state mutations.
  * Line-level conditional skips (`SimulatorTraceType.LineSkipped`).
  * `StoryValidator` diagnostics suite running automatic graph defect detection on import.
  * 1-line state persistence via `ExportStateJson()` and `ImportStateJson()`.
* **Unity Integration Layer (`Poetix`)**:
  * `DialogueRunner` orchestrator managing conversation lifecycle, blackboard caching, and dialogue history.
  * `DialogueAsset` ScriptableObject wrapper for `.story` JSON payloads.
  * `DialogueAssetEditor` rich custom inspector with story title banner, logline, stats, 1-click Story Graph validation, and 1-click Story Constants generation.
  * `[BeatPicker("storyAsset")]` custom property drawer providing a searchable beat dropdown in the Inspector.
  * Automatic `.story` asset importer with editor compilation validation.
* **Presentation & Diagnostics (`Poetix.UI`)**:
  * `DialogueViewBase` abstract contract for custom 2D/3D presentation layers.
  * `StandardDialogueUI` out-of-the-box uGUI window with typewriter text streaming, portrait presentation, dynamic choices, hotkeys (`1-4`), and static lifecycle events (`OnAnyDialogueOpened`, `OnAnyDialogueClosed`).
  * `DialogueAudioConfig` standalone audio configuration for dialogue opening/closing, choices, and pitch-jittered typewriter blips.
  * `DeveloperDebugHUD` runtime diagnostic suite toggled with `[F1]` / `[Tab]` featuring live variable inspection/editing, beat jumping, and real-time execution trace filters (All, Skips, Auto-Choices, and Vars).
* **Automated Test Suite**:
  * 59 comprehensive xUnit integration and unit tests passing in ~130ms.
