# The Tower: a Poetix demo

A small 2D side-scroller that shows the **Poetix SDK** (`com.poetix.sdk`) in a real game. You walk through a town at night, talk to three characters, pay gold, get items, and reach one of several endings at the gate under the old tower. All the dialogue comes from one Poetix story.

Use it to see what the SDK does by itself, and how little game code is needed around it.

---

## Run it

1. Open this folder (`PoetixDemo/`) in **Unity 6000.1** or newer. The SDK is linked from `../Poetix`.
2. Open `Assets/Scenes/SampleGameScene.unity`. The first time, Unity starts with an empty untitled scene, so double-click this one in the Project window.
3. Press **Play**.

## Controls

| Action | Keys |
| :--- | :--- |
| Move | `A` / `D` or `←` / `→` |
| Jump | `Space`, `W` or `↑` |
| Talk (when **[E] Talk** shows above a character) | `E` |
| Next line | `Space`, `Enter` or click |
| Pick a choice | `1`–`9`, or `↑` / `↓` and `Enter`, or click |
| Skip through lines (stops at choices) | Hold `Ctrl` or `Tab` |
| Debug Menu | `F1` |

## The story

`Assets/Stories/The Tower.poetix`, synced from the Poetix app. Double-click it to open it in the **Story Viewer**.

For a month, people in the town have vanished in the night, and every trail ends at the catacombs beneath the old tower. You are a hunter who has come to end it, with a rusty blade and **40 gold**. The Guardian Spirit lets through only those it judges worthy: those with steel worthy of the dark, or those with a heart that gives without asking. There is coin for only one of them:

- **When the game starts**, a short narration says why you are here.
- **Blacksmith Varek** (forge) silvers your blade for **30 gold**. He answers differently if you can't afford it, already did, or gave your coin to Kael.
- **Old Hunter Kael** (campfire) lost his grandson Tomas to the catacombs. Give him **20 gold** and he gives you an amulet (Karma +2). Promise to find Tomas and the kindness costs nothing (Karma +1). You can also tell him your name.
- **On the way to the gate**, the Guardian warns you once as you walk past.
- **At the gate**, an *auto-choice* beat checks what you carry: the blade breaks the lock, the amulet opens the way, and with neither you are turned back. Either way through sets the story variable **Gate Open**: the portcullis lifts, the doorway opens, and Kael and the Guardian talk about it afterwards.
- **Through the gate**, a short epilogue plays and the game is complete. **Play Again** starts a new game.

| SDK feature | Where in the story |
| :--- | :--- |
| `{{variables}}` in text | "You carry a rusty blade and {{Gold}} gold", "Stand tall, {{Player Name}}" |
| Conditions on lines | Varek's greeting changes with your gold, your blade and the amulet |
| Conditions on choices | The gift to Kael disappears once you can't afford it, or already gave it |
| Results | Choices and lines change Gold, Karma, Sword Upgraded, Has Ancient Relic, Gate Open |
| Auto-choice beat | "Guardian - Gate Assessment" picks the ending by itself |
| Lines with no character | The opening narration, and lines such as "The furnace roars..." show without a name or portrait |
| A variable driving gameplay | `Gate Open` opens the gate (`CatacombGate2D.cs`) |
| An Inspector event | The epilogue's Dialogue Area calls the end screen from **On Dialogue Ended** |
| A story synced from the app | Select `The Tower.poetix` and click **Update** to bring in edits made in Poetix |

---

## What the SDK does, and what the demo does

Everything about dialogue is the SDK, set up from its menus and Inspectors. The demo's own code only does game things.

| Poetix SDK (no demo code) | Where to look |
| :--- | :--- |
| Dialogue box: text, typing, choices, keys, fast-forward | `PoetixDialogueBox` in the scene, the package prefab (**Tools > Poetix > Create Dialogue Box**) |
| Look and sounds | The demo's theme, **The Tower** (`Assets/Poetix/Themes/`), a customized copy of Modern Minimal |
| Where things go on screen | **Layout** on the Dialogue Box (Classic) |
| Character portraits and names | From the story. Downloaded into `Assets/Poetix/Portraits/` when the story was added |
| The opening narration | **Play When Scene Starts** on the Dialogue Box's Dialogue Manager, starting from **Intro - Nightfall** |
| Talking to characters with **E** | A **Dialogue Starter** on each character's `Talk Range` child, which also shows and hides **[E] Talk** |
| The gate cutscene | `GateApproachArea`: a Dialogue Starter set to **When the player enters** and **Play Once** (**GameObject > Poetix > Dialogue Area**) |
| Debug Menu (`F1`) | **Debugging > Debug Menu** on the Dialogue Box |
| Constants for beat and variable names | `Assets/Poetix/Generated/TheTowerConstants.cs`, made with **Generate** on the story |

| Demo code | What it does |
| :--- | :--- |
| `Gameplay/PlayerController2D.cs` | Movement. Stops while a conversation is open |
| `UI/BlackboardHUD.cs` | The Gold / Blade / Relic / Karma panel |
| `UI/NotificationToastUI.cs` | "+10 Gold" and "Item acquired" banners, with coin and item sounds |
| `Gameplay/CatacombGate2D.cs` | Lifts the portcullis when the story sets **Gate Open** |
| `UI/EndScreenUI.cs` | The "Complete" screen; **Play Again** calls `Poetix.ResetState()` and reloads the scene |
| `Interaction/FloatingPrompt2D.cs` | Makes the **[E] Talk** label bob |
| `Audio/`, `Gameplay/CameraFollow2D.cs`, `ParallaxBackground2D.cs`, `SpriteAnimator2D.cs` | Music, game sounds, camera, background, sprite animation. They don't use Poetix |

---

## The code that talks to Poetix

### Stopping the player during a conversation
Poetix doesn't pause your game; your game decides. [`PlayerController2D.cs`](Assets/Scripts/Gameplay/PlayerController2D.cs):

```csharp
private void OnEnable()
{
    Poetix.Started += HandleConversationStarted;
    Poetix.Ended += HandleConversationEnded;
}
```

It also ignores jump input in the frame a conversation ends, because `Space` both closes the last line and jumps.

### Showing story variables in a HUD
[`BlackboardHUD.cs`](Assets/Scripts/UI/BlackboardHUD.cs) watches each variable. `callNow: true` shows the starting value right away. Later changes arrive from the story, the Debug Menu or a loaded save:

```csharp
Poetix.WatchVar<int>(TheTowerVariables.Gold, (before, after) => SetGold(after), callNow: true);
```

### Reacting to what the story gives you
[`NotificationToastUI.cs`](Assets/Scripts/UI/NotificationToastUI.cs) watches the same variables, but only shows a banner while a conversation is playing. Edits from the Debug Menu or a loaded save update the HUD without a banner:

```csharp
private void OnGoldChanged(int before, int after)
{
    if (!Poetix.IsPlaying) return;
    // ... show "+10 GOLD" and play the coin sound
}
```

### Names checked by the compiler
`TheTowerVariables.Gold` and `TheTowerBeats.KaelCampfireGreeting` come from the generated constants file. Rename a beat or variable in the Poetix app, update the story, and the compiler shows every place that needs changing.

---

## Try this

- **Switch the look.** Select `PoetixDialogueBox` and pick another **Theme** (Retro Pixel, Sci-Fi HUD, …) or **Layout** (Visual Novel, Subtitles, …). This also works during Play.
- **Edit the theme.** Select `Assets/Poetix/Themes/TheTower.asset`; its Inspector shows a live preview.
- **Read the story.** Double-click `The Tower.poetix`. The **Issues** tab checks the whole story.
- **Cheat with the Debug Menu.** Press `F1` during Play to set Gold to 100, jump to any beat, or take a snapshot and restore it.
- **Try both endings.** Pay Varek for the blade, or give Kael your gold for the amulet: you can't afford both, and the Guardian answers each differently. Promise Kael to find Tomas on the blade path, and the Guardian notices. The Debug Menu's **Reset Variables** starts over.

---

## Where things are

| Folder | What's in it |
| :--- | :--- |
| `Assets/Stories/` | The story, `The Tower.poetix`, synced from the Poetix app |
| `Assets/Poetix/Portraits/` | Character images, downloaded by the SDK when the story was added |
| `Assets/Poetix/Generated/` | The story's constants file (**Generate** on the story) |
| `Assets/Poetix/Themes/` | The Tower theme (**Customize** on the Dialogue Box) |
| `Assets/Scenes/` | `SampleGameScene`, the whole game |
| `Assets/Scripts/` | The game's own code: movement, camera, HUD, banners, the gate |
| `Assets/Art/Gothicvania/` | Characters, town, tower and props (see Credits) |
| `Assets/Art/Handmade/` | The campfire and anvil, drawn for this demo |
| `Assets/Art/Sprites/` | The dialogue theme's panel, choice and portrait frames, and the light glows |
| `Assets/Audio/` | Music and sound effects |

---

## Credits

- **Characters, town, tower and props:** [Gothicvania Town](https://ansimuz.itch.io/gothicvania-town) and [Gothicvania Cemetery](https://ansimuz.itch.io/gothicvania-cemetery) by Luis Zuno ([ansimuz](https://ansimuz.itch.io)), CC0. The tower is from the Cemetery add-on.
- **Character portraits:** [64x64 Fantasy Pixel Portraits](https://rangerfox.itch.io/64x64-fantasy-pixel-portraits) by Rangerfox. They are set on the story's characters in the Poetix app, and the SDK downloads them into `Assets/Poetix/Portraits/`.
- **Campfire and anvil:** drawn for this demo, under the repository's license.
