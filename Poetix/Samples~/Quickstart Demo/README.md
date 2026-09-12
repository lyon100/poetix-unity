# Poetix Quickstart Demo

This sample demonstrates a clean, minimal integration of **Poetix SDK** in Unity.

---

## 📁 Sample Contents

1. **`quickstart_adventure.story`**:
   - A multi-beat narrative featuring:
     - Branching choices
     - Dynamic text interpolation (`{{Gold}}`)
     - Conditional choices (`Gold <= 100`)
     - Variable mutations (adding 25 gold on gift, setting boolean quest flags)
2. **`QuickstartDialogueTrigger.cs`**:
   - Demonstrates calling `StandardDialogueUI.Instance.StartConversation(storyAsset, startingBeat, portraitSprite)`
   - Uses the `[BeatPicker("storyAsset")]` attribute for Inspector beat selection
   - Triggers via `[E]` key or proximity trigger
3. **`QuickstartPlayerMovement.cs`**:
   - Demonstrates freezing and unfreezing player movement during dialogue via static events:
     - `StandardDialogueUI.OnAnyDialogueOpened`
     - `StandardDialogueUI.OnAnyDialogueClosed`

---

## 🚀 Instant Play (Double-Click & Play!)

If you imported this sample from the Unity Package Manager:

1. In the Project window, navigate to:  
   `Assets/Samples/Poetix SDK/1.0.0/Quickstart Demo/QuickstartDemo.unity`
2. Double-click **`QuickstartDemo.unity`** to open the pre-configured demo scene.
3. Press **Play** in the Unity Editor:
   - Walk up to the Village Elder using **WASD** or arrow keys.
   - Press **[E]** or **[Space]** to begin the conversation.
   - Select branching dialogue choices using mouse clicks or keyboard hotkeys **[1-4]**.
   - Press **[F1]** or **[Tab]** anytime during play to open the Developer Debug HUD and inspect live blackboard variables (`Gold`, `Accepted Quest`).

---

## 🛠️ Adding Dialogue to Your Own Scenes

To add Poetix dialogue to your own custom scenes in seconds:
1. Select **GameObject > UI > Poetix > Standard Dialogue Canvas** (or **Tools > Poetix > UI > Create Standard Dialogue Canvas**).
2. Assign your `.story` asset to the scene's `DialogueRunner`.
3. Call `StandardDialogueUI.Instance.StartConversation(storyAsset, startingBeat, portrait)` from any interaction script.
