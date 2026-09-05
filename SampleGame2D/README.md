# 🎮 The Forsaken Outpost (A Poetix Showcase)

A complete 2D top-down / platformer showcase game built with Unity to demonstrate how to integrate and use the **Poetix SDK (`com.poetix.sdk`)** in a commercial project.

---

## 🚀 Quick Setup & Scene Entrypoint

1. Open the project in Unity `2021.3+`.
2. Open the main showcase scene:
   ```text
   Assets/Scenes/SampleGameScene.unity
   ```
3. Press **Play**!

> [!TIP]
> **1-Click Scene Rebuilder**: If you ever want to regenerate all procedural art, audio, and the level hierarchy from scratch, click **`Tools > Poetix > Samples > Build The Forsaken Outpost Scene`** in the Unity menu bar.

---

## 🕹️ Controls & Keybindings

| Action | Primary Key | Alternate Key |
| :--- | :--- | :--- |
| **Move Left / Right** | `A` / `D` | `Left` / `Right` Arrows |
| **Jump** | `Space` | `W` / `Up` Arrow |
| **Interact with NPC** | `E` | `Space` / `Enter` |
| **Pick Dialogue Choice** | `1`, `2`, `3`, `4` | Left Mouse Click |
| **Advance Dialogue Line** | `Space`, `Enter`, `E` | Left Mouse Click |
| **Toggle Developer Debug HUD**| `F1` | `Tab` or `~` |
| **QuickSave State** | `F5` | HUD Button |
| **QuickLoad State** | `F9` | HUD Button |

---

## 🗺️ The Story & Quests (`sample_adventure.story`)

The sample game features a branching quest with state-tracking and secret endings:

### 1. Hunter Kael (Campfire Outpost)
* **Greetings**: Introduces the world and observes the player's gold (`Few dare venture... You still carry {{Gold}} gold pieces.`).
* **Karma Offering**: Give Kael 10 gold to earn his blessing (`Gold -10`, `Karma +2`).
* **Identity Choice**: Choose to introduce yourself as **Dawnseeker** (`Player Name = "Dawnseeker"`), unlocking custom Guardian Spirit reactions.

### 2. Blacksmith Varek (Sunken Forge)
* **Reforge Rusty Blade**: Pay 30 gold (`{{Reforge Cost}}`) to forge a tempered blade (`Sword Upgraded = true`, `Gold -30`).
* **Dynamic Advice**: Varek gives dynamic dialogue if you don't have enough gold or if your sword is already upgraded.

### 3. Guardian Spirit (Gate of Shadows)
* **Auto-Choice Assessment (`autoChoice: true`)**:
  * Approaching the gate triggers an automated ward test without manual choice buttons.
  * **Disjunctive Logic (`||`)**: If you carry the sacred relic **OR** the tempered blade, the barrier dissolves and grants entry.
* **Secret Ascended Ending**:
  * If you donated to Hunter Kael (`Karma >= 2`), a hidden choice `[Seek Sanctuary]` unlocks, dissolving the barrier with compassion rather than force of arms!

---

## 🛠️ Architecture & Integration Points

This sample game demonstrates clean, decoupled architecture:

```text
SampleGame2D/Assets/Scripts/
├── Gameplay/
│   └── PlayerController2D.cs      <-- Listens to StandardDialogueUI.OnAnyDialogueOpened to freeze movement
├── Interaction/
│   ├── NPCInteractable2D.cs       <-- Displays floating prompt; triggers StandardDialogueUI.StartConversation
│   └── FloatingPrompt2D.cs        <-- World-space prompt hovering over NPCs
├── Audio/
│   └── AudioSFXManager.cs         <-- Sound effects for footsteps, jump, dialogue open, and coin chimes
└── UI/
    ├── DialogueUI.cs              <-- Subclasses package StandardDialogueUI (preserves scene GUIDs)
    ├── DeveloperDebugHUD.cs       <-- Subclasses package DeveloperDebugHUD (preserves scene GUIDs)
    ├── BlackboardHUD.cs           <-- On-screen HUD displaying live Gold, Blade, Relic, and Karma
    └── NotificationToastUI.cs     <-- Toast popups when quest variables change
```

### 1. Freezing Movement Cleanly
In [`PlayerController2D.cs`](Assets/Scripts/Gameplay/PlayerController2D.cs), the player freezes without any direct reference to UI gameobjects:

```csharp
private void OnEnable()
{
    StandardDialogueUI.OnAnyDialogueOpened += () => CanMove = false;
    StandardDialogueUI.OnAnyDialogueClosed += () => CanMove = true;
}
```

### 2. Triggering NPC Conversations
In [`NPCInteractable2D.cs`](Assets/Scripts/Interaction/NPCInteractable2D.cs), starting dialogue is a single line with `[BeatPicker]` support and human-readable beat names:

```csharp
StandardDialogueUI.Instance.StartConversation(storyAsset, startingBeatName, portraitSprite);
```

### 3. Reactive HUD & Audio SFX
In [`BlackboardHUD.cs`](Assets/Scripts/UI/BlackboardHUD.cs), gameplay HUD badges and audio chimes react to blackboard events without polling, using strongly-typed `StoryVariables` constants:

```csharp
using Poetix.Generated;

private void Start()
{
    dialogueRunner.OnVarChanged += details =>
    {
        if (string.Equals(details.Name, StoryVariables.Gold, StringComparison.OrdinalIgnoreCase))
        {
            SetGold((int)details.NewValue.NumberValue);
            AudioSFXManager.PlayGoldChange(); // Plays coin chime
        }
    };
}
```

### 4. Compile-Time Story Constants (`StoryConstants.cs`)
Run **`Tools > Poetix > Generate Story Constants`** (or click the button in the `.story` Inspector) anytime your `.story` file is updated. This auto-generates `Assets/Scripts/Generated/StoryConstants.cs`:
* `StoryVariables`: `StoryVariables.Gold`, `StoryVariables.SwordUpgraded`, `StoryVariables.HasAncientRelic`, `StoryVariables.Karma`
* `StoryBeats`: `StoryBeats.KaelCampfireGreeting`, `StoryBeats.VarekForgeGreeting`, `StoryBeats.GuardianTheCatacombsGate`
* `StoryCharacters`: `StoryCharacters.OldHunterKael`, `StoryCharacters.BlacksmithVarek`, `StoryCharacters.GuardianSpirit`

In [`SampleSceneBuilder.cs`](Assets/Scripts/Editor/SampleSceneBuilder.cs), NPCs are wired up using these compile-time constants:
```csharp
CreateNPC(npcsParent, "NPC_Kael_Campfire", new Vector3(2f, 0, 0), allKaelSprites, kaelPortrait,
    storyAsset, StoryBeats.KaelCampfireGreeting, "Old Hunter Kael");
```

---

## 🧪 Testing

The package powering this game includes 59 automated unit tests covering the core simulator, blackboard, relational operators, and code generation:

```bash
dotnet test ../Poetix.sln
```
