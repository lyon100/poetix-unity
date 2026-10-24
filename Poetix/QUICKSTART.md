# 📖 Poetix SDK - Developer Integration & Quickstart Guide

A lightweight, high-performance, graph-based narrative simulation engine for Unity and pure .NET applications.

---

## 🧭 Architectural Overview

```mermaid
sequenceDiagram
    autonumber
    actor Player
    participant Starter as DialogueStarter
    participant UI as DialogueBox
    participant Runner as DialogueManager
    participant Sim as SceneSimulatorManager
    participant BB as RuntimeBlackboard

    Player->>Starter: Enters Range & Presses [E / Gamepad South]
    Starter->>Runner: StartDialogue(startingBeatName)
    Runner->>Sim: Initialize Simulator with Story & Starting Beat Name
    Sim->>BB: Read Initial Blackboard Snapshot (by Name)
    Sim->>Sim: Evaluate Line Conditions & Results
    Sim-->>Runner: Return SimLine (Text, Choices, Evals)
    Runner-->>UI: OnLineReady(SimLine)
    UI->>Player: Stream Typewriter Text + Audio Blips (Natural Cadence)
    
    alt Spoken Line has Choices
        UI->>Player: Display Choice Buttons [1], [2], [3]
        Player->>UI: Select Choice [1]
        UI->>Runner: SelectChoice(choiceId)
        Runner->>Sim: GoToNextBeatAndApplyResults(choiceId)
        Sim->>BB: Apply Result (e.g. Gold -30, Sword Upgraded = true)
        BB-->>Sim: OnVarChanged
        Sim-->>Runner: SimulatorTraceEvent (VariableMutated)
        Sim-->>Runner: Advance to Target Beat
    else Spoken Line without Choices
        Player->>UI: Click Anywhere or Press [Space / Enter] to Continue
        UI->>Runner: Continue()
        Runner->>Sim: GetNextLineAndApplyResults()
    end
```

---

## 🛡️ Core Philosophy: Beat Names & Type Safety (No Fragile IDs!)

> [!IMPORTANT]
> **Never hardcode hex IDs into your game code!**
> In narrative authoring tools, internal hex IDs (like `66d02001a1b2c3d4e5f60001`) are unstable: they change across exports, refactors, and graph migrations.
> **Poetix SDK uses Human-Readable Beat Names, Variable Names, and Scene Names everywhere.**

### 1. Compile-Time Story Constants Code Generator
Generate strongly-typed C# constants with 1 click:
* In the Unity menu bar, select: **`Tools > Poetix > Generate Story Constants`**
* Or right-click any `.poetix` file in the Project view and select: **`Poetix > Generate Story Constants`**
* Or click the **Generate Story Constants** button in the custom **StoryAsset** Inspector!

This generates `Assets/Scripts/Generated/StoryConstants.cs`:
```csharp
namespace PoetixSDK.Generated
{
    public static class StoryVariables
    {
        public const string PlayerName = "Player Name";
        public const string Gold = "Gold";
        public const string HasAncientRelic = "Has Ancient Relic";
        public const string SwordUpgraded = "Sword Upgraded";
        public const string Karma = "Karma";
    }

    public static class StoryBeats
    {
        public const string KaelCampfireGreeting = "Kael - Campfire Greeting";
        public const string KaelExplainingTheSeal = "Kael - Explaining the Seal";
        public const string VarekForgeGreeting = "Varek - Forge Greeting";
        public const string GuardianTheCatacombsGate = "Guardian - The Catacombs Gate";
    }

    public static class StoryScenes
    {
        public const string CampfireIntro = "Campfire Intro";
        public const string CatacombsEntrance = "Catacombs Entrance";
    }

    public static class StoryCharacters
    {
        public const string OldHunterKael = "66d02001a1b2c3d4e5f60001";
        public const string BlacksmithVarek = "66d02001a1b2c3d4e5f60002";
    }
}
```

Now your scripts have **100% compile-time autocomplete and safety**—typos in beat or variable names are caught immediately by the C# compiler!

---

## 🚀 3-Minute Quickstart

### Step 1: 1-Click Dialogue Box Setup
In the Unity Editor menu bar, select:
> **`Tools > Poetix > Create Dialogue Box`**  
> *(or right-click in the Hierarchy: `Poetix > Dialogue Box`)*

This adds one object, **`PoetixDialogueBox`**, which is all a scene needs. Select it to set the **Story** at the top of the Inspector (assigned automatically when your project has only one), the theme, and how text is revealed. It holds:
- **Dialogue Manager**: plays the story. Its settings appear inside the Dialogue Box Inspector, so the component itself is hidden there.
- **Dialogue Box**: the on-screen dialogue window, with TextMesh Pro speaker name and dialogue body, a speaker portrait, a continue indicator, and choices using the built-in `ChoiceButton` prefab. The Canvas is on its child object.

No `EventSystem` is needed in the scene: if there is none when the game runs, the Dialogue Box creates one for its choice buttons.

To change the layout (move, resize or restyle its parts), click **Create Editable Copy** in the `Dialogue Box` Inspector. This saves your own prefab variant in `Assets/Poetix/UI/`. Edit that, never the package prefab: package updates still reach your copy.

### Step 2: Zero-Code NPC Interaction (`DialogueStarter`)
To make any 2D or 3D NPC talk with zero code:
1. Select your NPC GameObject and click **Add Component > Poetix > Dialogue Starter** (in the Inspector).
2. Assign your compiled `.poetix` asset in the **Story** field.
3. Use the searchable **Start From** dropdown to select the starting beat (e.g. `Kael - Campfire Greeting`), or leave it on **Root Beat** to start from the beginning of the story.
4. Leave **Start On** at **Interact key in range** and pick the **Interact Key** (E, F, Enter or Space; Gamepad A works too).
5. The Inspector checks the rest of the setup and says what is missing: a trigger collider covering the talking range (**Add Sphere Trigger (3D)** / **Add Circle Trigger (2D)** add one), a player tagged `Player`, a Rigidbody (or Character Controller) on the player, and 2D/3D colliders that match.
6. (Optional) Assign a floating child GameObject (e.g. a `[E] Talk` label) to **Prompt**.

Press **Play** in Unity, walk up to your NPC, and press **[E]**. Your dialogue starts immediately!

For a cutscene that plays when the player walks somewhere, right-click in the Hierarchy and choose **Poetix > Dialogue Area**: an invisible trigger box set to **When the player enters** and **Play Once**. Move and resize it, then pick its story and beat.

---

## 🎯 4. NPC Interaction Patterns: Zero-Code vs Custom Scripting

Poetix supports both zero-code level design and high-level C# scripting.

### Pattern A: Drop-In `DialogueStarter`
A `DialogueStarter` remembers which story and beat an object starts. **Start On** picks what starts it:

| Start On | Starts when | Needs |
| :--- | :--- | :--- |
| **Manually (call Play)** | Your code, a UnityEvent, a UI button or a Timeline signal calls `Play()` | Nothing else |
| **When the player enters** | The player walks into the trigger collider | A trigger collider on this object |
| **Interact key in range** | The player presses the Interact Key inside the trigger collider | A trigger collider on this object |

Games with their own interaction system (raycasts, mouse hover, controller focus) use **Manually** and call `Play()` from it, so the Dialogue Starter never reads keys or colliders:

```csharp
// Your own interact code decides when; the Dialogue Starter knows what to play.
GetComponent<DialogueStarter>().Play();
```

With **Interact key in range**, one key press starts only the nearest Dialogue Starter in range, and the key is ignored while any conversation is playing. **Play Once** (both automatic modes) starts the conversation only the first time; set `HasPlayed = false` to allow it again, e.g. after loading a save.

All settings are also available from C#:

```csharp
var starter = npcObject.GetComponent<DialogueStarter>();
starter.StoryAsset = myStoryAsset;
starter.StartingBeatName = StoryBeats.KaelCampfireGreeting;
starter.StartOn = DialogueStarter.StartMode.InteractKeyInRange;
```

#### Inspector Events on `DialogueStarter`
- **On Player Entered / On Player Exited**: the player comes into or leaves range (both automatic modes). Use them for highlight effects or sounds.
- **On Dialogue Started / On Dialogue Ended**: this object's conversation begins or ends. Hook up Cinemachine virtual cameras or NPC talking animations.

---

### Pattern B: Custom C# Interaction & Dynamic Routing
When you need programmatic control or complex quest-driven branching before launching dialogue:

```csharp
using UnityEngine;
using PoetixSDK;
using PoetixSDK.UI;
using PoetixSDK.Generated;

public class QuestNPC : MonoBehaviour
{
    [SerializeField] private StoryAsset storyAsset;
    [SerializeField, BeatPicker("storyAsset")]
    private string defaultBeatName = StoryBeats.KaelCampfireGreeting;
    [SerializeField] private Sprite npcPortrait;

    public void Talk()
    {
        var runner = DialogueManager.Instance;
        string targetBeat = defaultBeatName;

        // Dynamic quest stage routing:
        if (runner.GetVar<bool>(StoryVariables.HasAncientRelic, false))
        {
            targetBeat = StoryBeats.GuardianTheCatacombsGate;
        }
        else if (runner.GetVar<bool>(StoryVariables.SwordUpgraded, false))
        {
            targetBeat = StoryBeats.KaelExplainingTheSeal;
        }

        // Launch conversation with chosen starting beat and portrait
        DialogueBox.Instance.StartConversation(storyAsset, targetBeat, npcPortrait);
    }
}
```

### Pattern C: Pausing Your Game During Dialogue
Poetix does not stop the player, the camera or your own input while a conversation is open, because games differ: some freeze the player, others let them keep walking while characters talk. Your game decides, using `DialogueState`:

```csharp
using UnityEngine;
using PoetixSDK;

public class PlayerController : MonoBehaviour
{
    private void Update()
    {
        if (DialogueState.IsActive) return; // no walking (or interacting) while a conversation is open
        // ... movement ...
    }
}
```

Or react when conversations start and end:

```csharp
private void OnEnable()
{
    DialogueState.Started += HideHud;
    DialogueState.Ended += ShowHud;
}

private void OnDisable()
{
    DialogueState.Started -= HideHud;
    DialogueState.Ended -= ShowHud;
}
```

Without code: in the Dialogue Box's **Events** section, add your movement script to **On Dialogue Started** with `enabled` unticked, and to **On Dialogue Ended** with `enabled` ticked.

Starting a conversation while one is playing does nothing (`StartDialogue` and `StartConversation` return `false`), so pressing your own interact key again cannot restart it. Pass `restart: true` to replace the current conversation on purpose.

---

## ⚡ 5. Advancing, Choices, Fast-Forward & Cancellation

### Advancing & Selecting Choices
```csharp
// Advance to the next line in the active beat
dialogueManager.Continue();

// Select a branching choice by ID
dialogueManager.SelectChoice(choiceId);
```

### Choosing Keys (Dialogue Box > Input & Choices)
Each action has a row of toggles, so you pick which keys players use without code:

| Row | Keys (default) |
| :--- | :--- |
| **Advance** | Space ✔, Enter ✔, E ✘, Click / Tap ✔, Gamepad A ✔ |
| **Fast Forward** (hold) | Ctrl ✔, Tab ✔, Gamepad RB ✔ |
| **Choices** | Number Keys 1–9 ✔, Keyboard / Gamepad Navigation ✔ (arrows, W/S, Tab, D-pad, stick to move; Enter or gamepad A to pick) |

E is off by default because the Dialogue Starter starts conversations with E. Below the Choices row:
- **Number Hint Format**: the `[1]` shown before each choice while number keys are on.
- **Highlight First Choice**: Enter or gamepad A picks the first choice right away.
- **Space Picks a Choice**: turn off if players skip lines with Space and might pick a choice by accident.
- **Must Move Before Picking**: a key only picks a choice after the player has moved between choices.
- **Choice Input Delay**: seconds after choices appear during which every way of picking one (keys, mouse, gamepad) is ignored.

Projects using the Input System also get **Custom Input Actions**: assign an action for Advance or Fast Forward to replace that row's keys (for full rebinding). The Dialogue Starter has an **Interact Action** too, which replaces its Interact Key and Gamepad A.

### Fast-Forward / Skip Mode
Holding a Fast Forward key shows each line briefly (`fastForwardLineDelay`, default 0.12 s) and **always stops at the next choice**, so a choice is never picked by accident. **Allow Fast Forward** turns it off entirely.

```csharp
ui.enableFastForward = true;
ui.fastForwardLineDelay = 0.08f;
ui.fastForwardWithTab = false; // keep Tab for something else
```

### Blocking Dialogue Input (Pause Menus, Text Fields)
The Dialogue Box and Dialogue Starter ignore keys and clicks while the player is typing in a UI text field (TextMesh Pro or legacy) or in the Debug Menu. No setup is needed for that.

To block dialogue input yourself, for example while a pause menu is open, block it with any owner object and unblock it with the same one:
```csharp
using PoetixSDK;

void OpenPauseMenu()  => DialogueInput.Block(this);
void ClosePauseMenu() => DialogueInput.Unblock(this);
```
A destroyed owner stops blocking on its own. `DialogueInput.IsBlocked` tells your own scripts whether dialogue input is blocked right now.

### Building Your Own Dialogue UI
The Dialogue Box covers most games. For something different (speech bubbles, a phone chat, a custom layout), inherit from `DialogueViewBase` and connect it to the Dialogue Manager. This complete example shows lines and numbered choices in one text field; call `Continue()` and `Choose(n)` from your own buttons or input code:

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using PoetixSDK;
using PoetixSDK.Core;
using PoetixSDK.UI;

public class SimpleDialogueView : DialogueViewBase
{
    [SerializeField] private DialogueManager manager;
    [SerializeField] private TMP_Text text;

    private Action onContinue;
    private Action<string> onChoice;
    private List<ChoiceDisplayEntry> choices = new();

    private void Start() => manager.AddDialogueView(this);
    private void OnDestroy() { if (manager != null) manager.RemoveDialogueView(this); }

    public override void PresentLine(SimLine line, Action continueLine)
    {
        bool hasSpeaker = manager.TryGetCharacterName(line.CharId, out string speaker);
        text.text = hasSpeaker ? $"<b>{speaker}:</b> {line.Text}" : line.Text;
        onContinue = continueLine;
        choices.Clear();
    }

    public override void PresentChoices(IReadOnlyList<SimChoice> available, Action<string> pickChoice)
    {
        // Leaves out choices whose condition failed and numbers the rest: "1. ", "2. ", ...
        choices = ChoiceDisplayBuilder.Build(available, includeLocked: false, numberFormat: "{0}. ");
        foreach (var choice in choices) text.text += "\n" + choice.Label;
        onChoice = pickChoice;
    }

    public override void OnDialogueEnded() => text.text = string.Empty;

    public void Continue() { if (choices.Count == 0) onContinue?.Invoke(); }

    public void Choose(int number)
    {
        if (number >= 1 && number <= choices.Count) onChoice?.Invoke(choices[number - 1].Id);
    }
}
```

### Dialogue Cancellation & Abort API
Interrupt or terminate dialogue at any time (e.g. when an NPC is attacked or the player walks away):
```csharp
// Halts dialogue simulation, closes presentation views, and fires OnDialogueEnded
DialogueManager.Instance.StopDialogue();

// Or close the UI window directly:
DialogueBox.Instance.CloseDialogue();
```

---

## 🎨 6. Themes (`DialogueTheme`)

A theme is the complete look and feel of the dialogue box: fonts, panel, name plate, portrait frame, choice buttons, continue prompt, background dimmer, animations and sounds. The layout (where things are) comes from the dialogue box prefab, so every theme works with every layout.

### Built-in Themes
| Theme | Look |
| :--- | :--- |
| **Modern Minimal** (default) | Dark rounded panel, accent-colored name pill, round portrait, number badges, soft gradient behind the box, slide-up animation. Font: Inter. |
| **Fantasy Parchment** | Parchment in a wooden frame with brass rivets, red ribbon banner, arched portrait, Roman-numbered choices with gold diamonds, a wax-seal continue button, book and page sounds. Fonts: Cinzel and Alegreya. |
| **Retro Pixel** | Classic RPG text box with a rounded white pixel border, all choices in one box with a yellow cursor, 8-bit sounds, no animation. Font: Pixelify Sans. |
| **Sci-Fi HUD** | Cyan outline panel with cut corners, slanted name tab, bracketed portrait, square number badges, "CONTINUE [SPACE]", a grid behind the box, synth sounds. Fonts: Chakra Petch and IBM Plex Sans. |
| **Comic Pop** | Comic panels with thick outlines and hard shadows, tilted yellow name banner and portrait, circled numbers, a tilted highlighted choice, a "NEXT" button, pop sounds. Fonts: Bangers and Archivo. |
| **High Contrast** | Solid black panel with a yellow border, large text, square number badges, yellow highlighted choice with black text, "CONTINUE [SPACE]", no animation. Every text meets a 7:1 contrast ratio. Font: Atkinson Hyperlegible. |

### Choosing a Theme
On the Dialogue Box, open the **Theme** menu and pick one; the Scene view updates right away. **None** removes the theme.

### Making Your Own
Built-in themes cannot be changed (package updates replace them). Click **Customize** next to the Theme menu: a copy is saved in `Assets/Poetix/Themes/` and used by the box. Select it (or click **Edit**) to change anything; the theme Inspector shows a live preview with a long name, a long line, four choices (one locked) and a portrait. Common changes: your game's font (drop a `.ttf` or `.otf` into **Font File**), the accent color, the sounds. The **Style Library** (button in the theme Inspector) has extra panels, name plates, portrait shapes, markers, dimmers and sounds to mix in.

You can also start from scratch with **Create > Poetix > Dialogue Theme**. To delete a theme, delete its asset; dialogue boxes that used it switch to Modern Minimal.

### Layouts
A theme decides how the dialogue box looks; the **Layout** decides where its parts go. Open **Layout** on the Dialogue Box and pick a preset, then change any setting (the preset then shows *Custom*):

| Preset | Looks like |
| :--- | :--- |
| **Classic** (default) | Box at the bottom, portrait left, name above the line, choices above the box. |
| **Side Choices** | Name on the box's top edge, choices in a list at the right. |
| **Storybook** | Name centered on the box's top edge. |
| **JRPG** | Full-width box, name on its edge, choices in a list at the right. |
| **Visual Novel** | A large standing portrait in front of a tall full-width box, with the name and line beside it; choices in the middle of the screen. |
| **Subtitles** | A small box without a portrait, with centered text. |

The settings: **Box Position** (bottom, top, center), **Box Width** (wide, compact, full), **Box Height**, **Choices** (above the box, side list, inside the box in place of the line, center of the screen), **Portrait** (left, right, none, large left, large right), **Speaker Name** (inside, on the edge at the left, centered on the edge) and **Line Alignment**. **Arrange Pieces by Hand** turns the layout off, so pieces you drag in the Scene view (or in an editable copy of the prefab) stay where you put them; the theme still styles them. Turning it off puts them back where the settings say. From code this is `LayoutPreset.Manual`.

Each theme names a layout it is designed for (Fantasy Parchment: Storybook; Retro Pixel: JRPG; Sci-Fi HUD and Comic Pop: Side Choices). When the box uses another one, a **Use It** button appears under the Theme menu. The **Preview** foldout on the Dialogue Box shows the box with its theme and layout.

From code: `dialogueBox.ApplyLayout(LayoutPreset.VisualNovel)`, or change `dialogueBox.Layout` and call `dialogueBox.RefreshLayout()`.

### Switching Themes at Runtime
```csharp
[SerializeField] private DialogueTheme dreamTheme;

void EnterDream() => DialogueBox.Instance.ActiveTheme = dreamTheme;
```

### Player Settings
Two static settings apply to every dialogue box; offer them in your game's options menu:
```csharp
DialogueBox.TextScale = 1.25f;    // text size, 0.75 to 2 (1 = the theme's size)
DialogueBox.ReduceMotion = true;  // no open/close, choice or continue-prompt animations
```
Save them with your game's settings; Poetix does not store them.

### Locked Choices
**Input & Choices > Locked Choices** decides how choices whose condition is not met are shown to players: **Hidden** (default), **Greyed Out**, or **Greyed Out With Lock** (the theme's lock icon). The failed condition itself is only shown while **Show Debug Info** is on.

For every theme setting, see [THEMING.md](THEMING.md).

---

## 🎙️ 7. Studio-Grade Typewriter & Natural Cadence

Poetix includes a specialized typewriter cadence engine (`TypewriterCadenceCalculator`) that breathes life into dialogue text:

### Natural Punctuation Breathing Pauses
- **Short Pauses (`commaPauseMultiplier`, default 4x)**: Automatically pauses on commas (`,`), semicolons (`;`), and colons (`:`).
- **Long Pauses (`sentencePauseMultiplier`, default 8x)**: Automatically pauses on sentence terminals (`.`, `!`, `?`) and ellipses (`...`).
- **Mathematical & Decimal Protection**: Does **not** pause inside numbers like `3.14` or `$10.50`.
- **Rich Text Tag Stripping**: Ignores formatting tags (e.g. `<color=#FF0000>`, `<b>`, `<i>`, `<size=20>`), calculating timing strictly based on visible characters.

### Unscaled Time Support (`useUnscaledTime`)
When `useUnscaledTime = true` (default), the typewriter remains completely responsive even if gameplay is paused (`Time.timeScale = 0f`), allowing pause-menu conversations or cinematic freeze-frames to play naturally.

### Auto-Advance (Dialogue Box > Playback)
Turn on **Auto Advance** to move to the next line by itself, for cutscenes or hands-off playback. A line waits until it has finished typing, then for **Delay** (default 1 s) plus **Per Letter** (default 0.05 s) for each letter, so a 40-letter line stays up 3 s.
- Choices always wait for the player.
- An Advance key still moves on right away.
- The wait pauses while dialogue input is blocked (`DialogueInput.Block`, e.g. a pause menu).

```csharp
dialogueBox.autoAdvance = true;   // e.g. only during a cutscene
```

---

## 👤 8. Character Portraits

Characters, their names and their images come from the Poetix app, and belong to a story. In Unity, each character's portrait is set on the story itself:

1. Select your story (`.poetix` file) in the Project window. Its **Characters** list shows every character with a portrait slot.
2. Click **Import Portraits from Poetix** to download each character's image from the app (saved under `Assets/Poetix/Portraits/<story name>/`), or drag any sprite into a slot.

Portraits you assign yourself are never replaced by an import, and all portraits are kept when you re-import an updated `.poetix` file. The Dialogue Box shows them automatically; selecting it shows how many characters have portraits, with **Edit** and **Import** shortcuts. From code, read one with `storyAsset.GetPortrait(characterId)`.

A line with no character shows no name and no portrait.

---

## 🎬 9. Serialized `UnityEvent` Suite (Visual Scripting)

Connect dialogue progression directly to Cinemachine virtual cameras, Animator states, and audio stings without writing glue code!

### Inspector Events (Dialogue Box > Events)
- **On Dialogue Started**: a conversation begins. Connect to camera switching or HUD fade-outs.
- **On Dialogue Ended**: a conversation ends. Connect to quest progress or resuming player input.
- **On Line Shown (text)**: every line shown, with its text. Bind it to a text field (e.g. a subtitle log), or to a method that takes no value, such as `AudioSource.Play()` for a page-turn sound.
- **On Choice Picked (text)**: the player picks a choice, with the choice's text as shown.

The same events exist in code with full details: `OnLineReady` passes the whole `SimLine` (speaker, choices, IDs) and `OnChoiceSelected` passes the choice ID. To react to conversations from code (e.g. to freeze the player), use the static `DialogueState.IsActive`, `DialogueState.Started` and `DialogueState.Ended`.

Each **Dialogue Starter** also has **On Dialogue Started** / **On Dialogue Ended** for that NPC's conversation, plus **On Player Entered** / **On Player Exited** when the player comes in or out of range.

---

## 🔍 10. Visual Story Inspector (`Tools > Poetix > Story Inspector`)

A read-only view of a whole story, in the same words as the Poetix app's tester. It never runs the story: variables always show their starting values.

### How to Open:
- In the Unity menu, select **`Tools > Poetix > Story Inspector`**
- Double-click any `.poetix` asset in your Project view
- Or select a story and click **Open in Story Inspector**

### Tabs:
1. **Story picker and Search**: every story in the project (a file that failed to import is marked **(not imported)**). Search matches beat names, line and choice text, and character names.
2. **Beats**: each beat with its line and choice counts, an **Auto** tag, and an icon when it has a problem. Selecting a beat shows:
   - each line with its speaker, its condition (`Plays if · gold >= 3`, or `needs all of` / `needs any of` for several), its text and its results (`gold +5`, `hasMap → true`)
   - each choice with its condition (`Available if · …`), text, results, and a button to its target beat, or "No target beat — picking it ends this path."
   - problems shown right under the line, choice or beat they belong to
3. **Scenes**: beats grouped by scene, with a **View** button for each.
4. **Characters**: portrait (the one assigned on the story), name and description.
5. **Blackboard**: each variable's type and starting value, and a note when no line or choice uses it.
6. **Issues**: everything at once, grouped by beat, with **View beat** buttons.
   - **Problems** break or look wrong in the game: a choice leading to a beat that doesn't exist, `{{name}}` text that matches no variable (or several), conditions and results on missing variables or the wrong type, two beats with the same name (dialogues start by beat name), an Auto beat with more than one choice without conditions, and a choice with no text. A story with errors can't be imported until they are fixed in the Poetix app.
   - **Cleanup** is harmless but worth tidying up: variables no line or choice uses (your game code may still use them), characters with no lines, and empty lines that change no variables.

---

## ☁️ 11. In-Engine 1-Click Cloud Sync (`Tools > Poetix > Cloud Sync...`)

Download and synchronize stories directly from web authoring tools, narrative CMS backends, or raw Git repositories:
1. In the Unity menu, select **`Tools > Poetix > Cloud Sync...`**.
2. Enter your export URL (e.g. `https://poetix-editor.example.com/export/{hash}`).
3. Choose the target folder (default: `Assets/Stories`).
4. Click **`Sync Now`**.
5. Poetix asynchronously downloads the payload, validates graph integrity, saves the asset, imports it into Unity, and automatically generates strongly-typed `StoryConstants.cs`!

---

## 🔒 12. Debug Features (Off by Default)

Both debug features are switched in the **Debugging** section of the `Dialogue Box` Inspector. Both are off by default, and neither ever appears in release builds.

| Switch | What it does |
| :--- | :--- |
| **Show Debug Info** | Shows choices whose conditions are not met, greyed out with the failed condition (e.g. `[Unmet: gold >= 50]`). When off, unmet choices are hidden. |
| **Developer Debug Menu** | Adds the in-game `DeveloperDebugHUD` panel (see section 15). |

From code: `DialogueBox.ShowDebugInfo = true;`. The menu component keeps its own **Debug Mode** (`AutoDetect`, `AlwaysOn`, `AlwaysOff`); use `AlwaysOn` only for internal QA release builds.

---

## 💾 13. State Persistence & Cross-Scene Singleton

### Cross-Scene Persistence
Story variables (choices, gold, karma, quest flags) always carry over between conversations and scenes. To start a new game, call `DialogueManager.Instance.ResetBlackboard()`.

**Keep Between Scenes** (in the Dialogue Manager's **Advanced** section, off by default) keeps the Dialogue Box itself when a new scene loads, so one dialogue box serves the whole game. Each scene can still contain its own Dialogue Box for testing it on its own: when a kept box already exists, the new scene's box is removed and its triggers use the kept one. A conversation that is playing during the scene change continues where it was.

### 1-Line Save & Load Integration
```csharp
// Save Game: Export all variables, plus the beat and line if a conversation is playing
string saveStateJson = DialogueManager.Instance.ExportStateJson();
PlayerPrefs.SetString("SaveGame_Dialogue", saveStateJson);
PlayerPrefs.Save();

// Load Game: Restore the variables, and the conversation if the save was made during one
string loadedJson = PlayerPrefs.GetString("SaveGame_Dialogue");
DialogueManager.Instance.ImportStateJson(loadedJson);
```

A save made between conversations holds only the variables; loading it ends any conversation that is playing and opens none. `ResetState()` resets the variables and ends any conversation; `ResetBlackboard()` resets only the variables.

---

## 📊 14. Deep Dive: Simulator & Blackboard Capabilities

### Variable Types & Name-Based Resolution
The blackboard supports three strongly-typed data kinds:
* **Number** (`int` / `float`): e.g. `Gold`, `Karma`, `Reforge Cost`.
* **Boolean** (`bool`): e.g. `Sword Upgraded`, `Has Ancient Relic`.
* **String** (`string`): e.g. `Player Name`, `Selected Faction`.

All variable lookups resolve transparently by **Variable Name** (case-insensitive) or by internal ID:

```csharp
// Read variables with automatic type conversion & default fallbacks
int gold = dialogueRunner.GetVar<int>(StoryVariables.Gold, defaultValue: 0);
bool hasRelic = dialogueRunner.GetVar<bool>(StoryVariables.HasAncientRelic, defaultValue: false);
string playerName = dialogueRunner.GetVar<string>(StoryVariables.PlayerName, defaultValue: "Hero");

// Mutate variables directly from C# gameplay code
dialogueRunner.SetVar(StoryVariables.Gold, gold + 50);
dialogueRunner.SetVar(StoryVariables.SwordUpgraded, true);
```

### Dynamic Text Templating (`{{variable}}`)
Any text in dialogue lines or choice prompts can include `{{VariableName}}` tags (matched by exact case-sensitive variable name, with interior whitespace trimmed):
```text
"Greetings {{Player Name}}. You carry {{Gold}} gold pieces with you."
"[Pay {{Reforge Cost}} Gold] Reforge my rusty sword."
```
At runtime, the simulator automatically interpolates current blackboard values before emitting `OnLineReady`.

### Relational Condition Evaluation
Conditions can be attached to dialogue lines (skipped if condition is false) and choices (hidden or disabled):
* **Comparison Operators:** `==`, `!=`, `<`, `<=`, `>`, `>=`
* **Conjunction Logic:**
  * `"logic": "&&"` (Default): **ALL** conditions in the list must be true.
  * `"logic": "||"`: **ANY** condition in the list is sufficient.

### Result Actions & State Mutations
Mutations execute automatically when a line completes or a choice is selected:
* `set`: Assigns a new typed value (`{"action": "set", "value": true}`).
* `increment`: Increases a numeric variable (`{"action": "increment", "value": 10}`).
* `decrement`: Decreases a numeric variable (`{"action": "decrement", "value": 30}`).

### Silent Lines (`txt: ""`) for Background Logic
Lines with empty text (`"txt": ""`) execute their `results` immediately and fast-forward to subsequent content in standard mode (or step individually when `SimulatorOptions.StepSingleLine = true`):
* Update quest stages or deduct currency behind the scenes.
* Recorded in developer trace logs as `SimulatorTraceType.LineFastForwarded`.

### Auto-Choice Beats (`autoChoice: true`)
A beat flagged with `"autoChoice": true` functions as an automated state router:
* The simulator evaluates all outgoing choices and requires at most 1 choice to have its conditions evaluate to true (`validChoices.Count > 1` at runtime raises an `InvalidOperationException` matching `manager.ts`).
* The valid branch is taken automatically without prompting the player with choice buttons.

---

## 🛠️ 15. In-Game Developer Debug Suite (`F1` / `~`)

Turn on **Developer Debug Menu** in the Debugging section of `Dialogue Box` (or add the `DeveloperDebugHUD` component yourself) for an instant diagnostic suite:
* **Toggle Shortcut:** Press **`[F1]`** or **`[~]`** anytime in Play Mode.
* **Live Variable Editing:** Inspect all runtime variables and click `[-10]`, `[-1]`, `[+1]`, `[+10]`, or toggle booleans to test branching conditions on the fly.
* **Snapshots:** **Take Snapshot**, try changes, then **Restore Snapshot** to return to the same variables and the same point in the conversation. **Reset Variables** sets every variable back to its starting value. Snapshots last for the play session.
* **Instant Beat Jumping:** Teleport and test dialogue beats without walking across levels.
* **Log:** What the story did and why, newest first, filtered by **All**, **Lines** (shown and skipped, with the condition that failed), **Choices** (player and automatic, with the beat they lead to) and **Variables** (old and new value, and the line or choice that changed it). Separators mark where conversations start and end, and where a snapshot was restored or the variables were reset.

---

## 📋 16. Comprehensive API Reference Tables

### `DialogueManager`
| Member | Type | Description |
| :--- | :--- | :--- |
| `Instance` | `static DialogueManager` | Global singleton accessor. |
| `IsDialogueActive` | `bool` | True while a conversation is currently in progress. |
| `CurrentLine` | `SimLine` | The currently active line being presented (includes `LineId`). |
| `StartingBeatName` | `string` | Human-readable name of the beat to start playback from. |
| `StartDialogue(beatName, restart)` | Method | Starts conversation from root or designated human-readable beat name. Returns `false` and does nothing while one is playing, unless `restart` is true. |
| `Continue()` | Method | Advances to next line in the current beat. |
| `SelectChoice(choiceId)` | Method | Selects a choice branch. |
| `StopDialogue()` | Method | Halts active dialogue simulation and fires `OnDialogueEnded`. |
| `GetVar<T>(name, default)` | Method | Reads variable with type conversion by name. |
| `SetVar(name, value)` | Method | Sets variable from code by name. |
| `GetAllVariables()` | Method | Returns all blackboard variables and their current values. |
| `ExportStateJson()` | Method | Serializes dialogue state to JSON. |
| `ImportStateJson(json)` | Method | Restores dialogue state from JSON. |
| `OnLineReady` | `Action<SimLine>` | Raised when a new dialogue line is prepared. |
| `OnChoiceSelected` | `Action<string>` | Raised when a choice is selected by ID. |
| `OnVarChanged` | `Action<OnVarChangedDetails>` | Raised after any blackboard variable value mutates. |
| `OnDialogueEnded` | `Action` | Raised when conversation finishes or is stopped. |
| `OnDialogueStartedEvent` | `UnityEvent` | Serialized Inspector event fired when dialogue starts. |
| `OnDialogueEndedEvent` | `UnityEvent` | Serialized Inspector event fired when dialogue ends. |

### `DialogueBox`
| Member | Type | Description |
| :--- | :--- | :--- |
| `Instance` | `static DialogueBox` | Global singleton instance accessor. |
| `StartConversation(...)` | Method | Opens window and starts conversation with optional starting beat and portrait. Returns `false` while one is playing, unless `restart` is true. |
| `CloseDialogue()` | Method | Closes the dialogue window immediately. |
| `ActiveTheme` | `DialogueTheme` | The theme in use; set it to switch themes at runtime (null for none). |
| `TextScale` | `static float` | Player setting: text size of every dialogue box (0.75 to 2). |
| `ReduceMotion` | `static bool` | Player setting: turns off theme animations. |
| `AdvanceOrCompleteTyping()`| Method | Skips typewriter if running, or continues dialogue. |
| `SelectChoiceByIndex(int)` | Method | Selects an active choice by 0-based index (e.g. keyboard hotkey). |
| `enableFastForward` | `bool` | Enables hold-to-skip fast-forward mode. |
| `useUnscaledTime` | `bool` | When true, dialogue remains interactive during game pauses. |
| `usePunctuationPauses` | `bool` | Enables natural punctuation breathing pauses. |

### `DialogueState`
| Member | Type | Description |
| :--- | :--- | :--- |
| `IsActive` | `static bool` | True while any Dialogue Manager is playing a conversation. |
| `Started` | `static event Action` | Fired when any conversation starts. |
| `Ended` | `static event Action` | Fired when a conversation ends, or its Dialogue Manager is destroyed. |

### `DialogueStarter`
| Member | Type | Description |
| :--- | :--- | :--- |
| `Play()` / `TryPlay()` | Method | Starts this object's conversation (`TryPlay` returns whether it started). Does nothing while one is playing or after **Play Once** played it. |
| `StoryAsset` | `StoryAsset` | The story to play; null uses the Dialogue Manager's story. |
| `StartingBeatName` | `string` | Target starting beat name (supports `[BeatPicker]`). |
| `StartOn` | `StartMode` | `Manually`, `WhenPlayerEnters` or `InteractKeyInRange`. |
| `PlayOnce` / `HasPlayed` | `bool` | Start only the first time; set `HasPlayed = false` to allow another play. |
| Interact Key / Also Gamepad A | Inspector | The key (E, F, Enter, Space) and gamepad button for **Interact key in range**. |
| Interact Action | `InputActionReference` (Inspector) | Optional Input System action that replaces the key and button. |
| `InteractionPrompt` | `GameObject` | Shown while the player is in range and the conversation can start. |
| `IsPlayerInRange` | `bool` | True while the player is inside the trigger collider. |
| `OnPlayerEntered` / `OnPlayerExited` | `event Action` | The player comes into or leaves range. |
| `OnDialogueStarted` / `OnDialogueEnded` | `event Action` | This object's conversation begins or ends. |

---

## 🧪 17. Automated Testing

Run the entire test suite via standard .NET CLI in ~100ms without opening Unity:

```bash
dotnet test Poetix.sln
```
All **422 automated unit tests** run across pure C# simulation, auto-choices, typewriter cadence, choice safety, serialization, theming, Web App conformance, and edge cases.
