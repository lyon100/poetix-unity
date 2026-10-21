# 🎨 Poetix Theming & Visual Styling Guide

This guide details how to customize, skin, and create visual themes for dialogue interfaces in **Poetix SDK** using the `DialogueTheme` ScriptableObject preset engine.

---

## 🌟 Overview

The `DialogueTheme` engine decouples visual styling from UI logic:
- **Zero-Code Customization**: Artists and UX designers can tweak colors, fonts, 9-slice borders, and audio SFX entirely in the Unity Inspector.
- **Live Scene Preview**: Changes made to a `DialogueTheme` in the Inspector or swapped on `StandardDialogueUI.activeTheme` immediately update in the Unity Scene View without entering Play Mode.
- **Dynamic Runtime Swapping**: Switch themes seamlessly during gameplay (e.g. swapping from *Modern Dark* to *Fantasy Parchment* when entering an ancient ruin, or providing Day/Night UI modes).

---

## 🏛️ Built-in Theme Presets

Poetix ships with 6 theme presets. Pick one from the **Presets** button next to the Theme field on `StandardDialogueUI`; the preset is saved to `Assets/Poetix/Themes/` so you can edit it freely.

> **Recommended:** Modern Minimal, Fantasy Parchment, and High Contrast. Retro 8-Bit, Cyber Gold, and Clean Minimal White are listed under *Legacy* in the Presets menu and will be replaced by fully art-directed themes in a future release.

### 1. Modern Minimal Dark / Silver
- **Aesthetic**: Sleek obsidian dark-mode interface with icy silver and golden typography. Perfect for contemporary RPGs, narrative thrillers, and sci-fi adventures.
- **Panel Background**: `#141926` (Translucent Slate Obsidian)
- **Speaker Name**: `#FFDF73` (Warm Gold, 1.1x size)
- **Body Text**: `#EBF0F5` (Icy Silver)
- **Choice Buttons**: `#1F293D` normal, `#3B82F6` hover highlight
- **Continue Indicator**: `▼` in `#60A5FA` (Electric Sky Blue)

### 2. Fantasy Parchment (Tree Brown)
- **Aesthetic**: Aged medieval manuscript with deep timber framing and dark ink lettering. Ideal for high-fantasy, tabletop RPGs, and historical fiction.
- **Panel Background**: `#F4E8D1` (Warm Aged Parchment) with `#3B2212` (Rich Walnut Border)
- **Speaker Name**: `#5A2D0C` (Deep Mahogany, 1.15x size)
- **Body Text**: `#241408` (Dark Iron Gall Ink)
- **Choice Buttons**: `#E6D5B8` normal, `#8B5A2B` parchment hover highlight
- **Continue Indicator**: `◆` in `#8B5A2B` (Polished Amber)

### 3. Retro 8-Bit Pixel
- **Aesthetic**: High-contrast, sharp arcade terminal reminiscent of NES/GameBoy classic RPGs.
- **Panel Background**: `#050814` (Deep Space Navy) with crisp 2px border
- **Speaker Name**: `#FFE600` (Arcade Lemon Yellow, 1.0x size)
- **Body Text**: `#FFFFFF` (Pure White Pixel Stream)
- **Choice Buttons**: `#0D1527` normal, `#4DEEEA` neon cyan active highlight
- **Continue Indicator**: `▶` in `#4DEEEA` (Neon Cyan)

### 4. Cyber Gold
- **Aesthetic**: High-tech augmented reality interface with carbon fiber backing and solar gold accents. Tailored for cyberpunk, space operas, and futuristic sims.
- **Panel Background**: `#0A0D14` (Carbon Matte) with `#F5C518` (Solar Flare Border)
- **Speaker Name**: `#F5C518` (Solar Flare Gold, 1.1x size)
- **Body Text**: `#DCE4F0` (Hologram Pale Cyan)
- **Choice Buttons**: `#131B2B` normal, `#F5C518` solar gold highlight
- **Continue Indicator**: `»` in `#F5C518` (Solar Flare Gold)

### 5. Clean Minimal White ("Clean Day")
- **Aesthetic**: Crisp, airy editorial layout with high legibility. Designed for cozy life-sims, visual novels, and bright modern games.
- **Panel Background**: `#F8FAFC` (Clean Cloud White, 95% opacity)
- **Speaker Name**: `#0284C7` (Vibrant Azure, 1.1x size)
- **Body Text**: `#0F172A` (Midnight Slate)
- **Choice Buttons**: `#FFFFFF` normal, `#E2E8F0` hover highlight, `#0F172A` text
- **Continue Indicator**: `▼` in `#0284C7` (Azure)

### 6. High Contrast (Accessibility)
- **Aesthetic**: Maximum legibility for players with low vision or in bright environments.
- **Panel Background**: `#000000` (fully opaque)
- **Speaker Name**: `#FFE600` (Yellow, 1.15x size)
- **Body Text**: `#FFFFFF` (White, 1.15x size)
- **Choice Buttons**: `#141414` normal, `#0045CC` highlight, white text (at least 4.5:1 contrast in every state)
- **Continue Indicator**: `▼` in `#FFE600`

---

## 🛠️ Creating a Custom Dialogue Theme

### Step 1: Create the ScriptableObject Asset
1. In the Unity Project window, navigate to your themes folder (e.g. `Assets/Art/UI/Themes`).
2. Right-click and choose:  
   **`Create > Poetix > Dialogue Theme`**
3. Name your new asset (e.g. `GothicHorrorTheme`).

### Step 2: Configure Theme Properties in the Inspector

```
▼ GothicHorrorTheme (Dialogue Theme)
  ├─ Theme Metadata
  │    └─ Theme Name: "Gothic Horror"
  │
  ├─ Typography
  │    ├─ Font Asset: [GothicSerif_SDF (TMP_FontAsset)]
  │    ├─ Speaker Name Color: [RGBA: 220, 38, 38, 255] (Crimson Blood)
  │    ├─ Speaker Name Size Multiplier: 1.2
  │    ├─ Body Text Color: [RGBA: 243, 244, 246, 255] (Ash White)
  │    └─ Body Text Size Multiplier: 1.0
  │
  ├─ Panel & Frame Styling
  │    ├─ Panel Background Sprite: [OrnateIronFrame (Sprite, 9-Sliced)]
  │    ├─ Panel Image Type: Sliced
  │    ├─ Panel Tint Color: [RGBA: 17, 12, 18, 245] (Abyssal Violet)
  │    ├─ Portrait Frame Sprite: [PortraitBorder_Stone (Sprite)]
  │    └─ Portrait Frame Color: [RGBA: 50, 40, 55, 200]
  │
  ├─ Choice Button Styling
  │    ├─ Choice Button Sprite: [Button_GothicStone (Sprite, 9-Sliced)]
  │    ├─ Choice Normal Color: [RGBA: 26, 20, 29, 240]
  │    ├─ Choice Highlighted Color: [RGBA: 153, 27, 27, 255] (Blood Highlight)
  │    ├─ Choice Pressed Color: [RGBA: 127, 29, 29, 255]
  │    ├─ Choice Disabled Color: [RGBA: 40, 40, 40, 128]
  │    └─ Choice Text Color: [RGBA: 245, 245, 245, 255]
  │
  ├─ Continue Indicator
  │    ├─ Continue Indicator Text: "†"
  │    └─ Continue Indicator Color: [RGBA: 220, 38, 38, 255]
  │
  └─ Audio SFX Preset
       ├─ Typewriter Blip: [GothicChime_Short (AudioClip)]
       ├─ Pitch Jitter: 0.08
       ├─ Blip Frequency: 2 (every 2 characters)
       ├─ Choice Select SFX: [StoneClick (AudioClip)]
       └─ Dialogue Advance SFX: [PageTurn (AudioClip)]
```

### Step 3: Assign to StandardDialogueUI
1. Select your Dialogue Canvas in the hierarchy.
2. Locate the `StandardDialogueUI` component.
3. Drag your `GothicHorrorTheme` into the **`Active Theme`** property slot.
   *(Tip: You can also use the **Theme Preset Quick-Apply** dropdown at the bottom of the `StandardDialogueUI` inspector to preview and apply any built-in theme with 1 click without separate menu items!)*
4. The Canvas immediately reflects the new colors, fonts, and borders!

---

## 💻 Runtime Theme Swapping via C#

To dynamically switch themes at runtime (e.g. for accessibility contrast modes, day/night cycles, or distinct factions):

```csharp
using UnityEngine;
using Poetix.UI;
using Poetix.UI.Themes;

public class ThemeManager : MonoBehaviour
{
    [SerializeField] private DialogueTheme dayTheme;
    [SerializeField] private DialogueTheme nightTheme;
    [SerializeField] private DialogueTheme highContrastTheme;

    public void SetDayMode()
    {
        StandardDialogueUI.Instance.ApplyTheme(dayTheme);
    }

    public void SetNightMode()
    {
        StandardDialogueUI.Instance.ApplyTheme(nightTheme);
    }

    public void SetHighContrastMode()
    {
        StandardDialogueUI.Instance.ApplyTheme(highContrastTheme);
    }
}
```

---

## 💡 Best Practices for UI Artists

1. **9-Sliced Sprites**: For both dialogue window backgrounds and choice buttons, configure Sprite borders in Unity's Sprite Editor to ensure sharp corners and clean scaling regardless of screen resolution.
2. **TextMeshPro SDF Fonts**: Always generate TextMesh Pro Signed Distance Field (SDF) fonts for crisp typography at high display scaling (4K, Retina displays, Steam Deck).
3. **Choice Color Feedback**: Ensure the `Choice Highlighted Color` has at least a **3:1 contrast ratio** against the `Choice Normal Color` so players navigating with Gamepad or Keyboard can easily tell which choice is currently focused.
4. **Portrait Aspect Ratio**: In the Dialogue Canvas layout, the portrait box uses an `AspectRatioFitter` (1:1 square by default). You can adjust this to `3:4` or `9:16` for tall visual novel portraits.
