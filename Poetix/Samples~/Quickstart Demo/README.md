# Poetix Quickstart Demo

This sample demonstrates a clean, out-of-the-box integration of **Poetix SDK** in Unity.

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
   - Triggers via `[E]` key or proximity trigger (or drop in `DialogueTrigger` for zero-code interaction)
3. **`QuickstartPlayerMovement.cs`**:
   - Demonstrates freezing and unfreezing player movement during dialogue via static events:
     - `StandardDialogueUI.OnAnyDialogueOpened`
     - `StandardDialogueUI.OnAnyDialogueClosed`

---

## 🚀 Instant Play (Double-Click & Play!)

If you imported this sample from the Unity Package Manager:

1. In the Project window, navigate to:  
   `Assets/Samples/Poetix SDK/1.1.0/Quickstart Demo/QuickstartDemo.unity` *(or your imported sample directory)*
2. Double-click **`QuickstartDemo.unity`** to open the pre-configured demo scene.
3. Press **Play** in the Unity Editor:
   - Walk up to the Village Elder using **WASD** or arrow keys.
   - Press **[E]** or **[Space]** to begin the conversation.
   - Notice the **natural punctuation cadence** (subtle breathing pauses on commas and periods).
   - Try holding **[Left Control]**, **[Tab]**, or Gamepad **[RB]** to test **Fast-Forward / Skip mode** (stops safely at choices!).
   - Select branching dialogue choices using mouse clicks, screen taps, or keyboard hotkeys **[1-4]**.
   - To inspect live blackboard variables (`Gold`, `Accepted Quest`), select **DialogueCanvas**, turn on **Developer Debug Menu** under **Debugging**, then press **[F1]** during play.

---

## 🛠️ Adding Dialogue to Your Own Scenes

To add Poetix dialogue to your own custom scenes in seconds:
1. Select **GameObject > UI > Poetix > Standard Dialogue Canvas** (or **Tools > Poetix > UI > Create Standard Dialogue Canvas**).
2. Attach a **`DialogueTrigger`** component to any NPC or trigger volume GameObject.
3. Assign your `.story` asset and pick your starting beat from the dropdown.
4. (Optional) Drag a `DialogueTheme` preset (Fantasy, Retro, Dark, Cyber Gold, Clean White) onto `StandardDialogueUI` to re-skin your UI instantly.
