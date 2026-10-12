# 2D Side-Scroller Sample Game (`SampleGame2D`)

This is the complete, official 2D Metroidvania sample project showcasing the **Dialogue Engine SDK** (`DemoCSLib`).

---

## 🎮 Features Demonstrated

1. **2D Platformer Gameplay:**
   * Responsive running (`A` / `D` or Arrow keys) and jumping (`Space` or `W`).
   * Smooth camera tracking with level clamping (`CameraFollow2D`).
   * Automatic player freeze while dialogue is active.

2. **NPC Proximity Interaction:**
   * Floating, animated `[E] Talk` speech bubbles above NPCs.
   * Press `E` / `Space` / `Enter` near an NPC to begin conversation.

3. **Dynamic uGUI Dialogue Canvas:**
   * Character portrait frames that update automatically per speaker.
   * Speaker name banner.
   * Typewriter text effect with fast-skip on click/Space.
   * Dynamic choice button layout for branching dialogue options.

4. **Live Blackboard HUD:**
   * Top-left widget displaying live state variables (**Gold**, **Blade Upgrade**, **Ancient Relic**, **Karma**).
   * Subscribes to `DialogueRunner.OnVarChanged` to update seamlessly in real time when player makes choices.

5. **Dynamic String Interpolation (`{{var_name}}`):**
   * Story text automatically resolves `{{Player Name}}` and `{{Gold}}` at runtime.

---

## 🚀 Quickstart: How to Run the Game

1. Open **`SampleGame2D`** in Unity (Unity 6 / 2021.3+).
2. If the scene is not already open, click **`Tools > Build 2D Sample Scene`** in the top menu bar, then open **`Assets/Scenes/SampleGameScene.unity`**.
3. Press **Play** in Unity!
4. Run over to the 3 NPCs:
   * 🏕️ **Old Hunter Kael (Left - Campfire):** Give 10 gold for hospitality to gain the *Ancient Relic* and +2 Karma.
   * 🔨 **Blacksmith Varek (Middle - Forge):** Pay 30 gold to reforge your rusty blade into an upgraded blade.
   * 👻 **Guardian Spirit (Right - Gate):** Use either the *Relic* or the *Upgraded Blade* to shatter the Catacombs seal!

---

## 🛠️ How to Add Your Own NPC or Story

1. Export your story from the Web Editor as a `.story` file and place it into `Assets/Story/`.
2. Select any NPC in the Hierarchy (or add `NPCInteractable2D` to a new GameObject).
3. Drag your `.story` asset into the **Story Asset** field.
4. Set the **Starting Beat ID** (or leave empty to start from the root beat).
5. Set the **NPC Name** and assign a **Portrait Sprite**.
6. That's it! The dialogue system handles everything else automatically.
