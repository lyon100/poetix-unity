# Poetix SDK & Web App Audit Feedback

Hey! We pulled your latest commits across both repositories (`poetix-unity` and `poetica-next`). The architectural refactoring is fantastic—moving to the static `Poetix` facade, headless `DialogueManager`, modular `DialogueBox`, and `.poetix` branding is a huge improvement for the SDK's ergonomics and clean design.

During our testing and code review, we spotted a few bugs, regressions, and configuration issues. Here is a breakdown for your AI agent to review and address. 

> **Note for the agent / developer:**  
> The proposed solutions below are recommendations based on our analysis. Feel free to adapt or choose an alternate architecture/implementation that fits your overall roadmap.

---

## 1. [High Priority] `.gitignore` Rule Ignores `BuiltIn/Library/` (Causes 12 Unit Test Failures)

- **Affected Repository**: `poetix-unity`
- **File**: [`.gitignore`](file:///d:/repos/DemoCSLib%20-%20Copy/.gitignore) (Line 29)
- **Failing Tests**: `PoetixSDK.Tests.CoreTests.BuiltInThemeTests.LibraryCategory_HasSeveralChoices` (12 test cases fail with `DirectoryNotFoundException`)

### The Problem
Line 29 in `.gitignore` contains:
```gitignore
[Ll]ibrary/
```
In Git ignore syntax, a directory pattern without a leading slash matches that folder name at **any depth**. While intended to ignore Unity's root project cache (`/Library/`), Git also ignored:
`Poetix/Runtime/UI/Themes/BuiltIn/Library/`

Because of this, only `Library.meta` was committed in `a2d89a7`, while the actual theme style assets (`Panels`, `NamePlates`, `Portraits`, `Markers`, `ContinuePrompts`, `Dimmers`, `Sounds`) remained untracked on your local machine and were never pushed to GitHub.

### Proposed Fix
1. In `.gitignore`, add a leading slash so it only ignores the root Unity Library folder:
   ```gitignore
   /[Ll]ibrary/
   ```
   *(Or alternatively, add an un-ignore rule: `!Poetix/Runtime/UI/Themes/BuiltIn/Library/`)*.
2. Run `git add Poetix/Runtime/UI/Themes/BuiltIn/Library/` and commit/push the missing assets.

---

## 2. [High Priority] `SampleSceneBuilder.cs` Throws `NullReferenceException` on Scene Rebuild

- **Affected Repository**: `poetix-unity`
- **File**: [`PoetixDemo/Assets/Scripts/Editor/SampleSceneBuilder.cs`](file:///d:/repos/DemoCSLib%20-%20Copy/PoetixDemo/Assets/Scripts/Editor/SampleSceneBuilder.cs) (Lines 377, 386–391, 397)
- **Menu Item**: `Tools > PoetixDemo > Development > Build The Forsaken Outpost Scene`

### The Problem
When executing the menu item to programmatically rebuild the demo scene, Unity throws an unhandled `NullReferenceException`:
1. **Renamed Serialized Field**: Lines 377 and 397 call:
   ```csharp
   dialSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
   debugSo.FindProperty("dialogueRunner").objectReferenceValue = runner;
   ```
   The field on `DialogueBox` was renamed to `dialogueManager`. `FindProperty("dialogueRunner")` returns `null`, causing an NRE when setting `objectReferenceValue`.
2. **Removed Properties on `audioConfig`**: Lines 386–391 search for:
   ```csharp
   dialSo.FindProperty("audioConfig.dialogueOpenClip").objectReferenceValue = sfxOpen;
   dialSo.FindProperty("audioConfig.dialogueCloseClip").objectReferenceValue = sfxClose;
   // ...
   ```
   These audio clip properties were moved from `DialogueAudioConfig` into `DialogueTheme` and no longer exist on `DialogueAudioConfig`.

### Proposed Fix
- Change `FindProperty("dialogueRunner")` to `FindProperty("dialogueManager")` on `DialogueBox` and `DeveloperDebugHUD`.
- Either assign a `DialogueTheme` asset that holds the SFX clips, or remove the obsolete `audioConfig.*Clip` serialized property lookups.

---

## 3. [Medium Priority] `DialogueBox.Instance` Singleton Nulled Out on Cross-Scene Load

- **Affected Repository**: `poetix-unity`
- **File**: [`Poetix/Runtime/UI/Views/DialogueBox.cs`](file:///d:/repos/DemoCSLib%20-%20Copy/Poetix/Runtime/UI/Views/DialogueBox.cs) (Lines 822 and 1003–1006)

### The Problem
In cross-scene workflows where `DialogueManager.dontDestroyOnLoad = true`:
1. Scene 1 keeps its `DialogueBox` across scene transitions.
2. Scene 2 loads, containing its own `DialogueBox` in the scene hierarchy.
3. In `DialogueBox.Awake()`:
   ```csharp
   Instance = this;
   ```
   Scene 2's new instance overwrites `Instance` with itself.
4. When Scene 2's `DialogueManager.Awake()` detects that a persistent manager already exists, it calls `Destroy(gameObject)` on the duplicate GameObject.
5. At the end of the frame, when Scene 2's duplicate is destroyed, its `OnDestroy()` runs:
   ```csharp
   if (Instance == this) Instance = null;
   ```
   This sets `DialogueBox.Instance = null`, wiping out the singleton even though Scene 1's `DialogueBox` is still alive and active!
6. Subsequent calls checking `DialogueBox.Instance` (like in `NPCInteractable2D.cs` line 157) fail.

### Proposed Fix
Guard `DialogueBox.Awake()` so it does not hijack `Instance` if one already exists, or check if its `DialogueManager` is marked for destruction:
```csharp
if (Instance == null)
{
    Instance = this;
}
else if (Instance != this)
{
    // A persistent DialogueBox already exists from a previous scene
    return;
}
```

---

## 4. [Medium Priority] Stale Demo Theme Assets in `PoetixDemo/Assets/Poetix/Themes/`

- **Affected Repository**: `poetix-unity`
- **Files**:
  - `PoetixDemo/Assets/Poetix/Themes/CleanMinimalWhite.asset`
  - `PoetixDemo/Assets/Poetix/Themes/CyberGold.asset`
  - `PoetixDemo/Assets/Poetix/Themes/FantasyParchment.asset`
  - `PoetixDemo/Assets/Poetix/Themes/ModernMinimal.asset`
  - `PoetixDemo/Assets/Poetix/Themes/Retro8Bit.asset`

### The Problem
These 5 theme assets still contain the obsolete flat YAML schema from an earlier commit (using fields like `panelBackgroundSprite`, `fontAsset`). The current `DialogueTheme` class uses a new nested structure, so when these assets are loaded in Unity, their styling properties deserialize as empty/default.

### Proposed Fix
Re-export or resave these 5 theme assets using the Theme Builder menu / inspector so they serialize under the current `DialogueTheme` layout.

---

## 5. [Low Priority] Domain Reload Cleanup in `DialogueBox.cs`

- **Affected Repository**: `poetix-unity`
- **File**: [`Poetix/Runtime/UI/Views/DialogueBox.cs`](file:///d:/repos/DemoCSLib%20-%20Copy/Poetix/Runtime/UI/Views/DialogueBox.cs) (Lines 336–341)

### The Problem
When "Enter Play Mode Options" has Domain Reload disabled in Unity Project Settings:
- The static event `PlayerSettingsChanged` is not cleared.
- Static fields `s_textScale` and `s_reduceMotion` retain values across play sessions.

### Proposed Fix
In `DialogueBox.ResetDomainReload()`, add:
```csharp
PlayerSettingsChanged = null;
s_textScale = 1f;
s_reduceMotion = false;
```

---

## 6. [Low Priority] Potential Memory Leak Risk in `Poetix.WatchVar`

- **Affected Repository**: `poetix-unity`
- **File**: [`Poetix/Runtime/Unity/Poetix.cs`](file:///d:/repos/DemoCSLib%20-%20Copy/Poetix/Runtime/Unity/Poetix.cs) (Lines 334–338)

### The Problem
`WatchVar` documents that watching stops automatically when the target object is destroyed by checking:
```csharp
if (_onChange.Target is UnityEngine.Object uo && uo == null)
```
However, if a developer passes a lambda that captures any local variable (`(prev, next) => myLocal = next`), the C# compiler generates a hidden closure class (`<>c__DisplayClass`) whose target is a plain C# object, not a `UnityEngine.Object`. As a result, the check never triggers and the watch callback stays registered in `s_watches`.

### Proposed Fix
Consider allowing callers to pass a `MonoBehaviour` lifecycle owner explicitly, or document that closure-capturing callbacks should store and call `.Dispose()` on the returned `IDisposable`.

---

## 7. [Notes for Web App: `poetica-next`]

1. **`Unity Testing.story` Semantic Issue**:
   - The file committed at the repository root contains a condition in beat `Moshe` comparing boolean variable `has_apple` to an empty string (`"value": ""`). This was exported before commit `f1dec1a` fixed default boolean values.
   - Also note that the file still uses the `.story` extension rather than `.poetix`.
2. **WebSocket Production Origin Check**:
   - In `server/ws.ts`, `getAllowedOrigins()` reads `process.env.NEXT_PUBLIC_BASE_URL`. If this environment variable is omitted in production, `allowedOrigins` is empty, causing WebSocket handshakes to be rejected with `403 Forbidden`. Make sure `NEXT_PUBLIC_BASE_URL` is set in the production deployment.
