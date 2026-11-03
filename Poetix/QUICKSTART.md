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
Beats and variables are named in the Poetix app, and the compiler can't check text like `Poetix.Play("Boss Reveal")`. If you write code, a constants file gives you autocomplete, and a compile error when a beat or variable is renamed or removed in the app.

Select your story and click **Generate** under **Constants for Code**. Nothing is generated until you do. The file is created in `Assets/Poetix/Generated/` and updates by itself when the story does. You can move it, for example next to an assembly definition, and deleting it stops the updates.

Class names start with the story's file name, fixed when the file is created: `RubensDagger.poetix` gives `RubensDaggerBeats` and `RubensDaggerVariables`. The examples in this guide use a story called `Story`:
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

### Before You Start: Add Your Story

Stories are written in the Poetix app. There are two ways to get one into Unity:

- **With a sync key (recommended).** In the app, open the story's settings and copy the sync key (**Game engines**). In Unity, select **`Tools > Poetix > Add Story from Poetix...`**, paste the key, click **Get Versions**, choose the **Live draft** or a snapshot, and click **Add to Project**. The story is saved in `Assets/Stories/` as a `.poetix` file named after the story and its version, for example `Ruben's_Dagger_-_Live_draft.poetix`.
- **As a file.** Export the story from the app and drop the `.poetix` file into your project. To get updates for it later, select it, paste the sync key under **Updates from Poetix** and choose a version.

#### Keeping a story up to date

Select the story to see **Updates from Poetix**: the version it follows, when it was last updated, and whether the app has changes (**Up to date** or **Update available**). Click **Update** to bring them in. Updates happen only when you ask, so a half-finished edit never reaches your game by itself. Images and constants follow on their own.

- **The app is the source.** An update replaces the whole file, so make story changes in the app, not in the file.
- **One sync key per story.** Paste it once on each computer, and it works for every file of that story. To add another version, open **Add Story from Poetix** again and pick the story from the list, with no need to paste the key again.
- **Several versions side by side.** Each file follows one version, for example the Live draft for writing and a snapshot named "Alpha" for a build. **Update** always gets that file's own version, whoever clicks it, so nobody moves a file to another version by accident.
- **Change Version...** makes a file follow another version. The file is updated in place, so scenes that use it keep working. A file still named after its old version is renamed after the new one.
- **Working with a team.** Commit the `.poetix` files: the version each one follows is saved with the project. The sync key stays on your computer and is never saved in the project, because anyone with it can read the whole story. Each teammate pastes the key once, in the Inspector of any file of the story.
- **A failed update changes nothing.** With no internet, a key that stopped working, or a story with problems, the file stays as it was and the Inspector says why.
- **Regenerating the key** or **turning off sync** in the app stops the old key. Unity then asks for the key again: paste the new one once, and every file of the story works again.
- **If a snapshot is deleted** in the app, its file says so. Use **Change Version...** to follow another version.

### Step 1: 1-Click Dialogue Box Setup
In the Unity Editor menu bar, select:
> **`Tools > Poetix > Create Dialogue Box`**  
> *(or right-click in the Hierarchy: `Poetix > Dialogue Box`)*

This adds one object, **`PoetixDialogueBox`**, which is all a scene needs. Select it to set the **Story** at the top of the Inspector (assigned automatically when your project has only one), the theme, and how text is revealed. It holds:
- **Dialogue Manager**: plays the story. Its settings appear inside the Dialogue Box Inspector, so the component itself is hidden there.
- **Dialogue Box**: the on-screen dialogue window, with TextMesh Pro speaker name and dialogue body, a speaker portrait, a continue indicator, and choices using the built-in `ChoiceButton` prefab. The Canvas is on its child object.

No `EventSystem` is needed in the scene: if there is none when the game runs, the Dialogue Box creates one for its choice buttons.

You can move, resize and restyle the box's parts right in the scene (turn on **Layout > Arrange Pieces by Hand** so the layout leaves them where you put them). To use your changed box in several scenes, or to rearrange or remove its parts, click **Save as My Prefab** under **Layout**. This saves your own prefab variant in `Assets/Poetix/UI/`. Edit that, never the package prefab: package updates still reach it.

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

### Pattern B: Starting Conversations from Code
Game code talks to Poetix through one class, `Poetix`, with no references to set up. Start a conversation from any script, for example to pick the beat from quest progress:

```csharp
using UnityEngine;
using PoetixSDK;
using PoetixSDK.Generated;

public class QuestNPC : MonoBehaviour
{
    public void Talk()
    {
        if (Poetix.GetVar<bool>(StoryVariables.HasAncientRelic))
            Poetix.Play(StoryBeats.GuardianTheCatacombsGate);
        else if (Poetix.GetVar<bool>(StoryVariables.SwordUpgraded))
            Poetix.Play(StoryBeats.KaelExplainingTheSeal);
        else
            Poetix.Play(StoryBeats.KaelCampfireGreeting);
    }
}
```

`Poetix.Play()` with no beat starts from the story's root beat, and `Poetix.Play(storyAsset, "Beat")` plays another story. Starting a conversation while one is playing does nothing (it returns `false`), so pressing your interact key again cannot restart it. Pass `restart: true` to replace the current conversation on purpose.

### Pattern C: Pausing Your Game During Dialogue
Poetix does not stop the player, the camera or your own input while a conversation is open, because games differ: some freeze the player, others let them keep walking while characters talk. Your game decides:

```csharp
using UnityEngine;
using PoetixSDK;

public class PlayerController : MonoBehaviour
{
    private void Update()
    {
        if (Poetix.IsPlaying) return; // no walking (or interacting) while a conversation is open
        // ... movement ...
    }
}
```

Or react when conversations start and end:

```csharp
private void OnEnable()
{
    Poetix.Started += HideHud;
    Poetix.Ended += ShowHud;
}

private void OnDisable()
{
    Poetix.Started -= HideHud;
    Poetix.Ended -= ShowHud;
}
```

Without code: in the Dialogue Box's **Events** section, add your movement script to **On Dialogue Started** with `enabled` unticked, and to **On Dialogue Ended** with `enabled` ticked.

### Reacting to Story Variables
`Poetix.WatchVar` calls your code whenever a variable changes, with the old and the new value: from the story, from `Poetix.SetVar`, after loading a save or resetting, and when a new scene starts. `callNow: true` also calls it once right away, so a HUD shows the current value from the start:

```csharp
using TMPro;
using UnityEngine;
using PoetixSDK;
using PoetixSDK.Generated;

public class GoldCounter : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    private void Start()
    {
        Poetix.WatchVar<int>(StoryVariables.Gold, (before, after) => label.text = after.ToString(), callNow: true);
    }
}
```

Watching stops by itself when the object is destroyed, as long as the callback only uses the object's own fields, like this one. If it uses a local variable or method parameter, pass the object as well (`owner: this`). To stop earlier, keep what `WatchVar` returns and call `Dispose()` on it. Read and change variables with `Poetix.GetVar<T>(name)` and `Poetix.SetVar(name, value)`.

---

## ⚡ 5. Advancing, Choices, Fast-Forward & Cancellation

### Advancing & Selecting Choices
The Dialogue Box handles this with its keys and buttons. From code (for example a cutscene, or your own UI):
```csharp
Poetix.Continue();          // move on from the line being shown
Poetix.Choose(0);           // pick the first choice the player can pick
Poetix.Choose(choice);      // or a choice from Poetix.CurrentChoices
```

### Choosing Keys (Dialogue Box > Input & Choices)
Each action has a row of toggles, so you pick which keys players use without code:

| Row | Keys (default) |
| :--- | :--- |
| **Advance** | Space ✔, Enter ✔, E ✘, Click / Tap ✔, Gamepad A ✔ |
| **Fast Forward** (hold) | Ctrl ✔, Tab ✔, Gamepad RB ✔ |
| **Move Highlight** | Arrows ↑↓ ✔, W / S ✔, Gamepad (D-pad / stick) ✔ |
| **Pick Choice** | Enter ✔, Space ✔, Gamepad A ✔ (pick the highlighted choice), Number Keys 1–9 ✔ (pick by number). Clicking a choice always works. |

E is off by default because the Dialogue Starter starts conversations with E. Only up and down move between choices, so left and right always stay free for your game; if the arrows or W / S also move your player, turn that group off and the player keeps them. Below these rows:
- **Highlight First Choice**: the first choice is highlighted when choices appear, so a pick key picks it right away. When off, nothing is highlighted until the player moves, and the first press of a pick key highlights the first choice instead of picking it.
- **Choice Input Delay**: how long choices ignore input after they appear (keys, mouse, gamepad), so a player skipping lines doesn't pick one by accident.

The number shown before each choice (`[1]`) comes from the theme: its **Number Style** (Prefix, Badge or None) and **Number Format**. Numbers show only while Number Keys is on.

Projects using the Input System also get **Custom Input Actions** for full rebinding: **Advance**, **Fast Forward**, **Move Highlight** (a Vector2 such as the UI Navigate action, or an axis) and **Pick Choice**. An assigned action replaces that row's keys; Click / Tap and the number keys always stay. The Dialogue Box switches assigned actions on when it starts; after that, switching their action map off (for example while your menu is open) also turns these keys off. The Dialogue Starter has an **Interact Action** too, which replaces its Interact Key and Gamepad A.

### Fast-Forward / Skip Mode
Holding a Fast Forward key shows each line briefly (**Text & Pacing > Fast Forward > Time per Line**, default 0.12 s) and **always stops at the next choice**, so a choice is never picked by accident. Turning **Fast Forward** off disables it entirely; its keys are under Input & Choices.

```csharp
dialogueBox.EnableFastForward = true;
dialogueBox.FastForwardLineDelay = 0.08f;
dialogueBox.FastForwardWithTab = false; // keep Tab for something else
```

### Keeping Dialogue Quiet During Your Menus
Every Unity script reads the keyboard on its own, so while your pause menu is open, Space would also advance the dialogue behind it. Pausing your game during dialogue is the other direction, covered in Pattern C.

The Dialogue Box and Dialogue Starter already ignore keys and clicks while the player types in a UI text field (TextMesh Pro or legacy) or uses the Debug Menu. For your own menus, block dialogue input while the menu is open. Put these two lines in your menu panel's script, so input is blocked exactly while the panel is shown:

```csharp
using PoetixSDK;

private void OnEnable()  => Poetix.BlockInput(this);   // menu shown
private void OnDisable() => Poetix.UnblockInput(this); // menu hidden
```

Each menu passes itself (`this`), so several menus can be open at once: dialogue input comes back only when the last one closes. A destroyed menu stops blocking on its own. While blocked, the Dialogue Box ignores its keys, clicks on it and its choices, and pauses Auto Advance; the Dialogue Starter ignores its interact key. The conversation itself stays where it is, and `Poetix.Continue()` from code still works. `Poetix.IsInputBlocked` tells your scripts whether dialogue input is blocked right now.

### Building Your Own Dialogue UI
The Dialogue Box covers most games. For something different (speech bubbles, a phone chat, UI Toolkit), write your own UI: listen to two events, show what they give you, and answer with two calls. Poetix still does the story logic: it checks conditions, applies results, fills in `{{variables}}`, skips empty lines and picks the next line and beat.

1. Add a **Dialogue Manager** to the scene (**Add Component > Poetix > Dialogue Manager**) and set its story. No Dialogue Box is needed.
2. Add a script like this one, which shows lines and numbered choices in one text field:

```csharp
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using PoetixSDK;
using PoetixSDK.Core;

public class SimpleDialogueUI : MonoBehaviour
{
    [SerializeField] private TMP_Text text;

    private void OnEnable()
    {
        Poetix.LineReady += ShowLine;
        Poetix.ChoicesReady += ShowChoices;
        Poetix.Ended += Clear;
    }

    private void OnDisable()
    {
        Poetix.LineReady -= ShowLine;
        Poetix.ChoicesReady -= ShowChoices;
        Poetix.Ended -= Clear;
    }

    // Called for every line, ready to show.
    private void ShowLine(SimLine line)
    {
        text.text = line.SpeakerName != "" ? $"<b>{line.SpeakerName}:</b> {line.Text}" : line.Text;
    }

    // Called after the last line of a beat. Each choice's condition is already checked.
    private void ShowChoices(IReadOnlyList<SimChoice> choices)
    {
        // Leaves out choices whose condition failed and numbers the rest: "1. ", "2. ", ...
        foreach (var choice in ChoiceDisplayBuilder.Build(choices, includeLocked: false, numberFormat: "{0}. "))
            text.text += "\n" + choice.Label;
    }

    private void Clear() => text.text = string.Empty;

    // Call these from your own buttons or input code.
    public void Next() => Poetix.Continue();             // does nothing while choices wait
    public void Pick(int index) => Poetix.Choose(index); // 0 is the first choice the player can pick
}
```

- To show locked choices too, check `choice.ConditionEval?.Result == false` and draw them greyed out; `Poetix.Choose` refuses them.
- A UI turned on in the middle of a conversation can catch up with `Poetix.CurrentLine` and `Poetix.CurrentChoices`.
- A `Continue` or `Choose` in the same frame the line or choices appeared is ignored, so one key press handled by two scripts answers only once.
- `Poetix.History` lists the lines shown so far and the choices picked (for a backlog screen; `IsChoice` tells them apart, `BeatName` says where they were), and `Poetix.HistoryAdded` fires for each new one.

### Stopping a Conversation
Stop a conversation at any time, for example when the NPC is attacked or the player walks away:
```csharp
Poetix.Stop();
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
| **Visual Novel** | A large portrait standing on a full-width box, with the name beside it on the box's edge; choices in the middle of the screen. |
| **Subtitles** | Centered text at the bottom of the screen, without a panel or portrait. |

The settings: **Box Position** (bottom, top, center), **Box Width** (wide, compact, full), **Box Height**, **Choices** (above the box, side list, inside the box in place of the line, center of the screen), **Portrait** (left, right, none, large left, large right), **Speaker Name** (inside, on the edge at the left, centered on the edge), **Line Alignment** and **Show Panel**. With Show Panel off, only the name and line are shown, with a dark outline so they read over the game; text the theme colored dark for its panel is lightened, and the theme's name plate and continue prompt stay. **Arrange Pieces by Hand** turns the layout off, so pieces you drag in the Scene view (or in your own prefab of the box) stay where you put them; the theme still styles them. Turning it off puts them back where the settings say. From code this is `LayoutPreset.Manual`.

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
**Input & Choices > Locked Choices** decides how choices whose condition is not met are shown to players: **Hidden** (default), **Greyed Out**, or **Greyed Out With Lock** (the theme's lock icon). The failed condition itself is only shown while **Show Failed Conditions** (Debugging) is on, and only while testing.

For every theme setting, see [THEMING.md](THEMING.md).

---

## 🎙️ 7. Text, Pacing & Sounds

The Dialogue Box's **Text & Pacing** section sets how lines appear and move on. Each setting sits under the feature it belongs to and shows only while that feature is on.

| Setting | Default | What it does |
| :--- | :--- | :--- |
| **Text Reveal** | Typewriter | **Typewriter** types each line letter by letter; **Instant** shows it in full. |
| ↳ **Speed** | 0.025 s | Seconds per letter. Lower is faster. |
| ↳ **Pause After Commas** | 0.1 s | Extra pause after `,` `;` `:` and dashes. 0 for none. |
| ↳ **Pause After Sentences** | 0.2 s | Extra pause after `.` `!` `?`. 0 for none. |
| **Auto Advance** | off | Lines move on by themselves (below). |
| ↳ **Wait After Line** | 1 s | How long a finished line stays up. |
| ↳ **+ Per Letter** | 0.05 s | Extra wait per letter, so long lines stay up longer. |
| **Fast Forward** | on | Holding a Fast Forward key skips through lines ([above](#fast-forward--skip-mode)). |
| ↳ **Time per Line** | 0.12 s | How long each line shows while skipping. |

Punctuation pauses skip numbers (`3.14`, `10,000`), pause once at the end of `...` or `?!`, and ignore rich-text tags such as `<b>` or `<color=red>`.

### Auto-Advance
Turn on **Auto Advance** to move to the next line by itself, for cutscenes or hands-off playback. A line waits until it has finished typing, then for **Wait After Line** (default 1 s) plus **Per Letter** (default 0.05 s) for each letter, so a 40-letter line stays up 3 s.
- Choices always wait for the player.
- An Advance key still moves on right away.
- The wait pauses while dialogue input is blocked (`Poetix.BlockInput`, e.g. a pause menu).

```csharp
dialogueBox.AutoAdvance = true;   // e.g. only during a cutscene
```

### When the Game Stops Time
Dialogue keeps running while `Time.timeScale` is 0, so a pause menu that stops time can still show a conversation. To freeze dialogue along with the game instead (typing, auto-advance and fast-forward wait until time runs again), turn on **Advanced > Pause With Game Time** (`dialogueBox.PauseWithGameTime`). Blocking input (`Poetix.BlockInput`) never stops typing; it only stops keys and clicks.

### Sounds
The sounds themselves (open, close, next line, choice highlight, choice pick, typing) and each one's volume are part of the **theme**: select the theme (**Audio > Open Theme**) and look under **Sounds**. The Dialogue Box's **Audio** section has:
- **Volume**: all dialogue sounds, multiplied with each sound's own volume.
- **Output**: an Audio Mixer group, e.g. your SFX group, so your game's sound volume setting applies to dialogue.
- **Typing Sound** and **Every N Letters**: the typing sound plays once every N letters (spaces are skipped). Shown only with the typewriter.

The box plays sounds from a 2D Audio Source it adds to itself. For 3D sound or effects, assign your own in code: `dialogueBox.AudioConfig.AudioSource = mySource;`.

**Using FMOD, Wwise or your own audio code:** set a hook and the box calls it instead of playing the theme's sound.

```csharp
var audio = dialogueBox.AudioConfig;
audio.CustomPlayOpen = () => FMODUnity.RuntimeManager.PlayOneShot("event:/UI/DialogueOpen");
audio.CustomPlayTypewriterBlip = () => myVoices.PlayBlip(Poetix.CurrentLine?.CharacterId);
// Also: CustomPlayClose, CustomPlayNext, CustomPlayChoiceHover, CustomPlayChoiceSelect. Set one to null to go back to the theme's sound.
```

---

## 👤 8. Character Portraits

Characters, their names and their images come from the Poetix app, and belong to a story. To change a character's image, change it in the app and update the story file.

When a story is added or updated, Unity downloads its characters' images by itself into `Assets/Poetix/Portraits/<story name>/`. They are normal project files: commit them with your project, and they are included in builds, with nothing downloaded while the game runs. An image changed in the app replaces the file, and settings you changed on it (such as Filter Mode for pixel art) stay. An image removed in the app is removed here too.

Select your story to see its characters and their images. If a download fails, for example with no internet, your work isn't blocked: the Console has a warning, and the story has a **Try Again** button. Images must be PNG or JPEG; other formats uploaded to the app are converted when downloaded.

The Dialogue Box shows portraits automatically. To show a different portrait while the game runs, for example one that follows a character's equipment, use `DialogueBox.SetPortraitResolver`. From code, read one with `storyAsset.GetPortrait(characterId)`.

A line with no character shows no name and no portrait.

---

## 🎬 9. Inspector Events

Run things in your game at key moments of a conversation. You connect them in the Inspector, so common cases need no code, but each one needs something in your scene or project to call.

### The Events (Dialogue Box > Events, or Dialogue Manager > Events)
- **On Dialogue Started**: a conversation begins.
- **On Dialogue Ended**: a conversation ends.
- **On Line Shown (text)**: every line shown, with its text.
- **On Choice Picked (text)**: the player picks a choice, with the choice's text as shown.

### Connecting One
1. Press **+** on the event.
2. Drag an object from your scene into the empty slot.
3. In the **No Function** dropdown, pick a component and what it should do.
4. Fill in the value, if it has one.

| To do this | Pick this | Value |
| :--- | :--- | :--- |
| Turn off player movement | `YourMovementScript > enabled` | Unticked (and ticked on **On Dialogue Ended**) |
| Show or hide an object, such as a HUD or a camera | `GameObject > SetActive` | Ticked or unticked |
| Play a sound | `AudioSource > Play ()` | None |
| Start an animation | `Animator > SetTrigger (string)` | The trigger's name |
| Write each line to a text field | `TMP_Text > text`, under **Dynamic string** on On Line Shown | Filled in for you |

### When You Need Code
- **Methods with more than one value can't be picked.** `Animator.SetBool("isTalking", true)` is one: use a trigger, or a small script of your own.
- **These events don't tell you who is speaking or which beat is playing.** They fire the same way for every line. To react to one character, beat or variable, use `Poetix.LineReady` (the whole `SimLine`: text, speaker, choices), `Poetix.ChoicesReady` and `Poetix.WatchVar` (section 4).
- **With Keep Between Scenes, connect only to objects that stay too.** A connection to an object in the old scene stops working when that scene is gone.

The same moments exist in code: `Poetix.Started`, `Poetix.Ended`, `Poetix.LineReady` and `Poetix.ChoicesReady`. See Pattern C in section 4.

Each **Dialogue Starter** also has **On Dialogue Started** / **On Dialogue Ended** for that NPC's conversation, plus **On Player Entered** / **On Player Exited** when the player comes in or out of range.

---

## 🔍 10. Visual Story Viewer (`Tools > Poetix > Story Viewer`)

A read-only view of a whole story, in the same words as the Poetix app's tester. It never runs the story: variables always show their starting values.

### How to Open:
- In the Unity menu, select **`Tools > Poetix > Story Viewer`**
- Double-click any `.poetix` asset in your Project view
- Or select a story and click **Open in Story Viewer**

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

## 🔒 11. Debug Features (Off by Default)

Both debug features are switched in the **Debugging** section of the `Dialogue Box` Inspector. Both are off by default. Show Failed Conditions never appears in release builds; the Debug Menu only does with its **Also in Release Builds** setting.

| Switch | What it does |
| :--- | :--- |
| **Show Failed Conditions** | Shows every locked choice with the condition it failed (e.g. `[Unmet: gold >= 50]`), whatever **Locked Choices** is set to. |
| **Debug Menu** | Adds the in-game Debug Menu (`PoetixDebugMenu`, see section 14). Its settings appear under the toggle: **Open Key**, **Size** and **Also in Release Builds**. |

From code: `DialogueBox.ShowFailedConditions = true;`. Turn on **Also in Release Builds** only for builds that go to testers: players of such a build can open the menu and change variables.

**Stop on Story Errors**, in the same section, sets what happens when a story has an error, such as a missing variable. On, the conversation stops at the error. Off, the conversation continues if possible. Errors are always logged, and in game builds this is always off.

---

## 💾 12. Saving, Loading & Scene Changes

### Variables Between Conversations and Scenes
Story variables (gold, karma, quest flags) carry over by themselves between conversations and between scenes, as long as the game runs. Each scene can have its own Dialogue Box: the next scene's box starts from the same values. You don't need to save at a scene change.

Each story keeps its own variables. A game with one `.poetix` story per chapter never mixes them up, even when two stories both have a variable called "Gold".

**Keep Between Scenes** (in the Dialogue Manager's **Advanced** section, off by default) keeps the Dialogue Box itself when a new scene loads, so one dialogue box serves the whole game. Each scene can still contain its own Dialogue Box for testing it on its own: when a kept box already exists, the new scene's box is removed and its triggers use the kept one. A conversation that is playing during the scene change continues where it was.

### Save and Load
Poetix does not write files. It gives you the story state as text, and you store it with the rest of your save:

```csharp
// Save game: every story's variables, plus the beat and line if a conversation is playing
PlayerPrefs.SetString("SaveGame_Dialogue", Poetix.SaveState());
PlayerPrefs.Save();

// Load game: the variables, and the conversation if the save was made during one
Poetix.LoadState(PlayerPrefs.GetString("SaveGame_Dialogue"));

// New game: every variable of every story back to its starting value
Poetix.ResetState();
```

- A save made between conversations holds only the variables. Loading it ends any conversation that is playing and opens none.
- A save made during a conversation reopens it at the saved line, with its choices.
- **Saves survive story edits.** If you change the story in the Poetix app after players have saved:
  - values of variables the story no longer has (or whose type changed) are left out, with one warning in the Console
  - new variables start at their starting values
  - a conversation whose beat was deleted is not resumed; the variables still load
- Saves carry a format version, so a future SDK can read today's saves.

---

## 📊 13. Deep Dive: Simulator & Blackboard Capabilities

### Variable Types & Name-Based Resolution
The blackboard supports three strongly-typed data kinds:
* **Number** (`int` / `float`): e.g. `Gold`, `Karma`, `Reforge Cost`.
* **Boolean** (`bool`): e.g. `Sword Upgraded`, `Has Ancient Relic`.
* **String** (`string`): e.g. `Player Name`, `Selected Faction`.

All variable lookups resolve transparently by **Variable Name** (case-insensitive) or by internal ID:

```csharp
// Read variables with automatic type conversion & default fallbacks
int gold = Poetix.GetVar<int>(StoryVariables.Gold, defaultValue: 0);
bool hasRelic = Poetix.GetVar<bool>(StoryVariables.HasAncientRelic, defaultValue: false);
string playerName = Poetix.GetVar<string>(StoryVariables.PlayerName, defaultValue: "Hero");

// Mutate variables directly from C# gameplay code
Poetix.SetVar(StoryVariables.Gold, gold + 50);
Poetix.SetVar(StoryVariables.SwordUpgraded, true);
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

### What Happens When a Line Plays
For each line, in order:
1. Its **condition** is checked. If it fails, the line is skipped and nothing else happens.
2. Its **results** are applied (`Gold +5`), before anything is shown, so the line's own text and the beat's choices already see the new values.
3. Its `{{variables}}` are filled in.
4. It is shown (`Poetix.LineReady`, the Dialogue Box types it).
5. The player continues, and the next line starts at step 1. After the last line come the beat's choices.

So a variable changes when its line **appears**, not when the player clicks past it. The Poetix app's Play and Test work the same way.

### Empty Lines (No Text)
A line with no text is **not shown**: the game moves straight to the next line or the choices. Its results still apply when the story reaches it, so an empty line is a way to change variables without saying anything (deduct gold behind the scenes, set a quest flag). The Story Viewer marks empty lines, and lists the ones that change nothing under Cleanup. The developer log records them as skipped (`SimulatorTraceType.LineFastForwarded`).

### Auto-Choice Beats (`autoChoice: true`)
A beat flagged with `"autoChoice": true` functions as an automated state router:
* The simulator evaluates all outgoing choices and requires at most 1 choice to have its conditions evaluate to true (`validChoices.Count > 1` at runtime raises an `InvalidOperationException` matching `manager.ts`).
* The valid branch is taken automatically without prompting the player with choice buttons.

---

## 🛠️ 14. In-Game Developer Debug Suite (`F1`)

Turn on **Debug Menu** in the Debugging section of `Dialogue Box` (or add **Poetix > Debug Menu** to another object) for an instant diagnostic suite:
* **Toggle Shortcut:** Press **`[F1]`** anytime in Play Mode, or click the on-screen **Dev Tools** button. Change the key with **Open Key** (F1–F4, F12, `` ` ``, or None for the button only) if your game uses F1.
* **Live Variable Editing:** Inspect all runtime variables and click `[-10]`, `[-1]`, `[+1]`, `[+10]`, or toggle booleans to test branching conditions on the fly.
* **Snapshots:** **Take Snapshot**, try changes, then **Restore Snapshot** to return to the same variables and the same point in the conversation. **Reset Variables** sets every variable back to its starting value. Snapshots last for the play session.
* **Instant Beat Jumping:** Teleport and test dialogue beats without walking across levels.
* **Log:** What the story did and why, newest first, filtered by **All**, **Lines** (shown and skipped, with the condition that failed), **Choices** (player and automatic, with the beat they lead to) and **Variables** (old and new value, and the line or choice that changed it). Separators mark where conversations start and end, and where a snapshot was restored or the variables were reset.

---

## 📋 15. Comprehensive API Reference Tables

### `Poetix` (start here)
Everything game code usually needs, with no references to set up. Works with the built-in Dialogue Box and with your own UI.

| Member | Type | Description |
| :--- | :--- | :--- |
| `Play(beat, restart)` / `Play(story, beat, restart)` | Method | Starts a conversation from a beat name, or the root beat. Returns `false` while one is playing, unless `restart` is true. |
| `Stop()` | Method | Ends the conversation that is playing. |
| `IsPlaying` | `static bool` | True while a conversation is playing. |
| `Started` / `Ended` | `static event Action` | A conversation starts or ends. |
| `GetVar<T>(name, default)` / `SetVar(name, value)` | Method | Reads or changes a story variable by name. |
| `WatchVar<T>(name, (before, after) => …, callNow)` | Method | Calls you whenever the variable changes; returns a handle to `Dispose()`. |
| `BlockInput(owner)` / `UnblockInput(owner)` / `IsInputBlocked` | Method / `bool` | Makes dialogue ignore the player's keys and clicks, e.g. while your pause menu is open. |
| `History` / `HistoryAdded` / `ClearHistory()` | List / event / Method | The lines shown so far, for a backlog screen. |
| `SaveState()` / `LoadState(state)` / `ResetState()` | Method | Story state as text for your save game; reset for a new game. |
| `LineReady` / `ChoicesReady` | `static event` | Your own UI: a line, or the beat's choices, are ready to show. |
| `ChoicePicked` | `static event Action<SimChoice>` | The player picked a choice (any UI), before its results apply. |
| `CurrentLine` / `CurrentChoices` | `SimLine` / list | What is showing now, for a UI turned on mid-conversation. |
| `Continue()` / `Choose(choice)` / `Choose(index)` | Method | Your own UI: move on, or pick a choice. |

### `DialogueManager`
For games with several Dialogue Managers at once, or settings `Poetix` does not cover.

| Member | Type | Description |
| :--- | :--- | :--- |
| `Instance` | `static DialogueManager` | Global singleton accessor. |
| `IsDialogueActive` | `bool` | True while a conversation is currently in progress. |
| `CurrentLine` | `SimLine` | The currently active line being presented (includes `LineId`). |
| `StartingBeatName` | `string` | Human-readable name of the beat to start playback from. |
| `StoryAsset`, `PlayOnStart`, `StrictMode`, `MaxHistoryCapacity` | Properties | The Inspector settings (setting `StoryAsset` takes effect at the next conversation). |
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
| `OnChoicesReady` | `Action<IReadOnlyList<SimChoice>>` | Raised with the beat's choices after its last line. |
| `CurrentChoices` | `IReadOnlyList<SimChoice>` | The choices waiting for the player. |
| `OnChoiceSelected` | `Action<SimChoice>` | Raised when the player picks a choice, before its results apply. |
| `OnVarChanged` | `Action<OnVarChangedDetails>` | Raised after any blackboard variable value mutates. |
| `OnDialogueEnded` | `Action` | Raised when conversation finishes or is stopped. |
| `OnDialogueStartedEvent` | `UnityEvent` | Serialized Inspector event fired when dialogue starts. |
| `OnDialogueEndedEvent` | `UnityEvent` | Serialized Inspector event fired when dialogue ends. |

### `DialogueBox`
| Member | Type | Description |
| :--- | :--- | :--- |
| `Instance` | `static DialogueBox` | Global singleton instance accessor. |
| `SetPortrait(sprite)` | Method | Portrait for lines whose character has none on the story. |
| `StopDialogue()` | Method | Ends the conversation and closes the window. |
| `ActiveTheme` | `DialogueTheme` | The theme in use; set it to switch themes at runtime (null for none). |
| `TextScale` | `static float` | Player setting: text size of every dialogue box (0.75 to 2). |
| `ReduceMotion` | `static bool` | Player setting: turns off theme animations. |
| `AdvanceOrCompleteTyping()`| Method | Skips typewriter if running, or continues dialogue. |
| `SelectChoiceByIndex(int)` | Method | Selects an active choice by 0-based index (e.g. keyboard hotkey). |
| `UseTypewriter` / `TypingSpeed` | `bool` / `float` | Type lines letter by letter, and how fast. |
| `PauseAfterCommas` / `PauseAfterSentences` | `float` | Extra seconds after punctuation while typing (0 for none). |
| `AutoAdvance` / `AutoAdvanceDelay` / `AutoAdvancePerCharacter` | `bool` / `float` | Lines move on by themselves, e.g. during a cutscene. |
| `EnableFastForward` / `FastForwardLineDelay` | `bool` / `float` | Hold-to-skip fast-forward mode. |
| `PlayTypingSound` / `TypingSoundEvery` | `bool` / `int` | The typing sound, and how many letters apart it plays. |
| `AudioConfig` | `DialogueAudioConfig` | `Volume`, `Output` (Audio Mixer group), `AudioSource`, and the `CustomPlay*` hooks. |
| `AdvanceWithSpace`, `NavigateWithArrows`, `ChooseWithNumberKeys`, … | `bool` | The key toggles of the Input & Choices section, one property each. |
| `LockedChoices` | `LockedChoiceDisplay` | How choices whose condition failed are shown. |
| `PauseWithGameTime` | `bool` | When true, dialogue stops while `Time.timeScale` is 0. |

### `DialogueState`
`Poetix.IsPlaying`, `Started` and `Ended` are the same; `DialogueState` also counts several Dialogue Managers playing at once.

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

## 🧪 16. Automated Testing

Run the entire test suite via standard .NET CLI in ~100ms without opening Unity:

```bash
dotnet test Poetix.sln
```
The tests cover the pure C# simulation, auto-choices, typewriter cadence, choice safety, serialization, theming, Web App conformance and edge cases. Play-mode tests for the Dialogue Box and the `Poetix` API are in `Tests/PlayMode`; add `"testables": ["com.poetix.sdk"]` to a project's `Packages/manifest.json` to run them in Unity's Test Runner.
