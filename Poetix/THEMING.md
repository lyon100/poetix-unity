# 🎨 Poetix Themes

A **theme** (`DialogueTheme`) is the complete look and feel of a dialogue box: fonts, panel, name plate, portrait frame, choice buttons, continue prompt, background dimmer, animations and sounds. It is a ScriptableObject asset, so artists can build one without code, and a game can switch themes at any time.

A theme only styles the parts of a layout; it never moves them. Where things are on screen comes from the dialogue box prefab (the layout). That is why every theme works with every layout.

---

## Built-in Themes

| Theme | Fonts | Look | Motion | Sounds |
|---|---|---|---|---|
| **Modern Minimal** (default) | Inter | Dark rounded panel, accent-blue name pill, round portrait, gradient behind the box, rounded choices that fill with the accent color | Slides up and fades; chevron bounces; choices appear one by one | Soft clicks and ticks |
| **Fantasy Parchment** | Cinzel (names), Alegreya (text) | Parchment inside a wooden frame, carved name plaque on the top edge, parchment choices that turn to wood with a cream arrow when highlighted | Fades; arrow pulses | Book opening and closing, page turns, a latch click |
| **Retro Pixel** | Pixelify Sans | Classic RPG text box: navy with a white pixel border, name box on the top edge, blinking pixel cursor on the highlighted choice | None (instant, like the classics) | Synthesized 8-bit blips |
| **High Contrast** | Atkinson Hyperlegible | Solid black panel with a yellow border, larger text, yellow highlighted choice with black text and a ▶ marker | None | Clear, distinct clicks |

High Contrast keeps every text at a 7:1 contrast ratio or better (locked choices at 4.5:1); a test checks this.

The built-in themes live in the package (`Runtime/UI/Themes/BuiltIn/`) and cannot be edited: package updates replace them. Make a copy to change one (see below).

---

## Using a Theme

**In the editor:** on the Dialogue Box, open the **Theme** menu and pick a theme. The Scene view updates right away, and the change can be undone. **None** removes the theme and restores the layout's own look.

**At runtime:**
```csharp
DialogueBox.Instance.ActiveTheme = dreamTheme;   // switch (e.g. for a flashback)
DialogueBox.Instance.ActiveTheme = null;         // back to the layout's own look
```
Switching back and forth never leaves styling from the previous theme behind: the un-themed look is captured once and restored before each theme is applied.

---

## Making Your Own Theme

1. Pick the built-in theme closest to what you want and click **Customize** next to the Theme menu. A copy is saved in `Assets/Poetix/Themes/` and used by the box. The copy keeps using the built-in fonts, sprites and sounds until you replace them.
2. Select the copy (or click **Edit**). The theme Inspector shows a live preview at the top: a long name, a long line, four choices with one locked and one highlighted, and a sample portrait.
3. Change what you need. Dialogue boxes using the theme update in the Scene view as you edit.

To start from nothing instead, use **Create > Poetix > Dialogue Theme**.

**Deleting a theme:** delete its asset (in `Assets/Poetix/Themes/`). Dialogue boxes that used it switch to **Modern Minimal**; boxes set to **None** on purpose stay without a theme. The built-in themes cannot be deleted.

### Fonts
Drop a font file (`.ttf` or `.otf`) into a text style's **Font File** slot. The theme makes a TextMesh Pro font asset from it automatically when it is applied: it adds letters as text needs them, so names and words in any language work, and nothing is saved to your project. To use an existing TextMesh Pro font asset instead (for example to use its outline or shadow material presets), put it in **Font** (it wins over the font file).

### Sprites
Panels, the name plate, frames and choice buttons look best with **9-slice sprites**: set the borders in the Sprite Editor, and the corners stay crisp however large the part is. Two tips:
- Draw sprites **white** and color them with the theme's tint, so one sprite can serve many color variants.
- For **pixel art**, set the texture's Filter Mode to *Point* and raise the part's **Border Scale** (3 or 4) so each pixel stays crisp and visible.

---

## Style Library

Extra pieces to mix into your own themes, beyond what the four built-in themes use. They are in the package under `Runtime/UI/Themes/BuiltIn/Library` (the theme Inspector has a **Show Style Library** button). Sprites are white, so the theme's tint colors them.

| Folder | Pieces | Use in |
|---|---|---|
| Panels | Sharp corners, soft rounded, thin outline, classic double border, sci-fi cut corners, bevelled pixel panel | Panel, Panel Inner, Choice Background, Name Plate, Portrait Frame |
| NamePlates | Tab (rounded top), underline | Name Plate |
| Portraits | Rounded square, hexagon | Portrait Frame or Portrait Mask |
| Markers | Dot, arrow, pointing hand, sword | Choice Marker Sprite |
| ContinuePrompts | Down arrow, three dots | Continue Sprite |
| Dimmers | Vignette, cinematic letterbox bars | Background Dimmer |
| Sounds/Typing | Soft tick, key click, tap, pluck, glass, beep, **voice** and **low voice** (a murmur like *Animal Crossing* or *Undertale*; raise Typing Pitch Variation for more expression) | Typing Sound |
| Sounds/Open, Close | Chime, bong, creaking door, scroll, pop, soft close | Open / Close Sound |
| Sounds/NextLine | Click, page turn, switch, drop, tap | Next Line Sound |
| Sounds/Hover | Tick, glass, rollover, cloth | Choice Hover Sound |
| Sounds/Select | Confirm, coins, latch, select, question | Choice Select Sound |

Every built-in theme's own sprites and sounds can be used the same way (in `BuiltIn/<Theme>/`).

---

## Theme Settings

### Text
`Speaker Name`, `Body` (the line) and `Choice Text` each have:

| Setting | What it does |
|---|---|
| Font File | `.ttf` or `.otf` font. Empty (with no Font either) keeps the layout's font. |
| Font | Optional TextMesh Pro font asset, used instead of the font file. |
| Material | Optional material preset of that font asset, for an outline, shadow or glow. |
| Color | Text color. |
| Size | Compared with the layout's size (1 = unchanged). |
| Character Spacing | Extra space between letters. |
| Font Style | Bold, italic, all caps, small caps... |

### Panel
| Setting | What it does |
|---|---|
| Panel | Background sprite, tint and border scale. |
| Panel Inner | A second layer on the panel: a parchment inside a wooden frame, or a border. Alpha 0 turns it off. |
| Panel Inner Inset | How far the second layer sits inside the panel's edges. |
| Content Padding | Space between the panel's edges and its contents, e.g. to clear a thick frame. |

### Name Plate
| Setting | What it does |
|---|---|
| Name Plate | Background behind the speaker's name (a pill, a plaque, a ribbon). Alpha 0 shows the name without one. The plate grows with the name and is hidden on lines with no speaker. |
| Name Plate Padding | Space between the plate's edges and the name. |
| Name Plate Offset | Moves the plate, e.g. up so it sits on the panel's top edge. |

### Portrait
| Setting | What it does |
|---|---|
| Portrait Frame | Shape behind the portrait. Hidden on lines without a portrait; the name and line then use the frame's space. |
| Portrait Mask | Shape the portrait is cut to (e.g. a circle). Empty keeps it rectangular. |
| Portrait Padding | Space between the frame's edges and the portrait. |

### Choices
| Setting | What it does |
|---|---|
| Choice Background | Sprite, tint and border scale of a choice in its normal state. |
| Highlighted Sprite / Color | The choice under the mouse or selected with the keyboard or gamepad. |
| Pressed Sprite / Color | While a choice is pressed. |
| Locked Color | Background of a locked choice (when **Locked Choices** on the Dialogue Box is not Hidden). |
| Highlighted / Locked Text Color | Choice text in those states. |
| Choice Height, Spacing, Text Inset | Button height, space between buttons, and space before the text (which holds the marker). |
| Highlight Scale | Grows the highlighted choice slightly (1 = no change). |
| Marker Text / Sprite | Shown before the highlighted choice, e.g. ▶ or a pixel cursor. |
| Lock Icon | Shown on locked choices when **Locked Choices** is *Greyed Out With Lock*. |

The number hints (`[1]`, `[2]`...) are set on the Dialogue Box (**Input & Choices > Number Hint Format**) and use the choice text color.

### Continue Prompt
| Setting | What it does |
|---|---|
| Continue Text / Sprite | Shown when the player can continue. A sprite is used when set; otherwise the text, in the line's font when it has the symbol. |
| Continue Color | Tint of the prompt. |
| Continue Animation | None, Pulse, Bounce or Blink. |

### Background Dimmer
A full-screen layer behind the dialogue box while it is open, e.g. a dark gradient that keeps text readable over busy scenes. Alpha 0 turns it off.

### Motion
| Setting | What it does |
|---|---|
| Open Animation | None, Fade, Slide Up or Pop, used for opening and closing. |
| Open / Close Duration | Seconds. |
| Choice Stagger | Delay between choices appearing one after another (0 shows them together). |

### Sounds
Open, close, next line, choice hover, choice picked and typing, plus **Typing Pitch Variation** so the typing sound does not sound mechanical. The Dialogue Box keeps the volume and whether the typing sound plays (**Audio** section). Code can replace any sound through `dialogueBox.AudioConfig.CustomPlay*`.

---

## Player Settings

Two static settings apply to every dialogue box. Offer them in your game's options menu and save them with your game's settings:
```csharp
DialogueBox.TextScale = 1.25f;    // 0.75 to 2; 1 = the theme's size
DialogueBox.ReduceMotion = true;  // no open/close, choice, continue-prompt or highlight animations
```
Changing either updates open dialogue boxes immediately (`DialogueBox.PlayerSettingsChanged` is raised).

---

## Making a Layout Work With Themes

A theme finds the optional parts of a layout by name. A custom layout (e.g. an editable copy of the dialogue box with things moved around) keeps working with every theme as long as it keeps these names:

| Name | What it is |
|---|---|
| `Dimmer` | Full-screen Image next to the panel. |
| `PanelInner` | Image inside the panel, stretched (the second layer). |
| `Content` | Stretched rect holding the panel's contents (moved by Content Padding). |
| `TextArea` | Holds the name and the line; moves left when there is no portrait. |
| `NamePlate` | Image with a Horizontal Layout Group, parent of the speaker name. |
| `PortraitMask` | Image with a Mask, parent of the portrait; its parent Image is the portrait frame. |
| `Glyph` / `Icon` | Text and Image children of the continue prompt. |

Missing parts are simply not styled.

---

## For SDK Maintainers

The built-in themes are generated from code: **Tools > Poetix > Developer > Rebuild Built-in Themes** (`DialogueThemeBuilder`) sets the import settings of the theme and library sprites and sounds, and writes the four theme assets in place (their GUIDs are kept). Rebuild the prefab afterwards (**Rebuild Built-in UI Prefabs**), since new dialogue boxes start with Modern Minimal applied.

The package ships font files, not TextMesh Pro font assets: those are made in memory (`ThemeFonts`). A saved dynamic font asset would change whenever text is shown in the editor, and Unity 6 saves it in a format Unity 2021.3 cannot read; a Core test fails if one is added to the built-in themes.
