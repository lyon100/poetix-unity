# Changelog

All notable changes to the Poetix SDK (`com.poetix.sdk`) are listed here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/), and the SDK follows [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - Unreleased

The first public release.

### Stories and sync
- Add a story from the Poetix app with its sync key (**Tools > Poetix > Add Story from Poetix...**), choosing the Live draft or a named snapshot. Several versions of one story can sit side by side.
- The story's Inspector shows **Up to date** or **Update available**, with **Update**, **Change Version...** and **Open in Poetix**. Updates happen only when you ask, and a failed update changes nothing.
- Sync keys are kept on each computer, never in the project. A teammate who opens a synced story is asked for the key once.
- Exported `.poetix` files still work: drop one anywhere under `Assets/`.
- Character images set in the app are downloaded into the project when a story is added or updated.
- Opt-in **Constants for Code**: generated C# names for beats, variables and characters, so a renamed beat becomes a compile error instead of a silent bug.

### Dialogue Box
- **Tools > Poetix > Create Dialogue Box** adds one object that shows names, portraits, lines and choices.
- Six themes, each with its own fonts, art, motion and sounds: Modern Minimal, Fantasy Parchment, Retro Pixel, Sci-Fi HUD, Comic Pop and High Contrast. **Customize** copies one to edit, with a live preview, and the Style Library has extra pieces to mix in.
- Six layouts: Classic, Side Choices, Storybook, JRPG, Visual Novel and Subtitles. Any theme works with any layout.
- Typewriter text with pauses after punctuation, fast-forward, auto-advance, and choice keys you can choose (number keys, arrows, W/S, gamepad, or your own Input Actions).
- Locked choices can be hidden, greyed out, or shown with a lock.
- Player settings for text size and reduced motion.
- Sounds come from the theme, with a volume per sound and an Audio Mixer output.
- Inspector events: Dialogue Started, Dialogue Ended, Line Shown and Choice Picked.

### Starting conversations
- **Dialogue Starter**: start a conversation on an interact key in range, a click, entering an area, or a call from your own code.
- Ready-made objects under **GameObject > Poetix**: Talking Character, Clickable Character and Dialogue Area. Right-clicking your own character adds them to it.
- The Inspector points out setup mistakes (no trigger, no player tag, no Rigidbody, 2D and 3D mixed) and usually offers a fix.

### Code
- One entry point, `Poetix`: `Play`, `Stop`, `IsPlaying`, `Started` / `Ended`, `GetVar` / `SetVar` / `WatchVar`, `BlockInput` / `UnblockInput`, `History`, and `SaveState` / `LoadState` / `ResetState`.
- Build your own dialogue UI with `Poetix.LineReady` / `ChoicesReady`, `Continue` and `Choose`. The built-in Dialogue Box uses the same events.
- Each story keeps its own variables. They carry over between conversations and scenes, and saves survive story edits.
- The story engine (`PoetixSDK.Core`) is plain C# with no Unity dependency. It follows the same rules as the Poetix app's simulator, and a shared conformance suite checks both.

### Tools
- **Story Viewer** (**Tools > Poetix > Story Viewer**): browse beats, scenes, characters and variables, with story problems shown where they are.
- An in-game **Debug Menu** (F1, off by default): change variables, take snapshots, jump to a beat, and read a log of lines, choices and variable changes.
- **Show Failed Conditions** shows why a choice is locked, in the Editor and development builds only.
- Links from the Editor to the guides at [poetix.app/docs](https://www.poetix.app/docs/unity-quickstart): **Tools > Poetix > Documentation** and the **?** icon on each component.

### Compatibility
- Unity 2021.3 to 6.6.
- The Input System, the old Input Manager, or both.
