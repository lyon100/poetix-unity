# Poetix SDK for Unity

[![CI](https://github.com/lyon100/poetix-unity/actions/workflows/ci.yml/badge.svg)](https://github.com/lyon100/poetix-unity/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE.md)
![Unity 2021.3+](https://img.shields.io/badge/Unity-2021.3%2B-blue.svg)

<!-- TODO before launch: a 15-second GIF of one line shown in all six themes. -->

Play stories written in [Poetix](https://www.poetix.app) inside your Unity game. Write branching dialogue in the browser, test every path there, then bring it into Unity with a ready-made dialogue box, or drive your own UI from code.

**[Documentation](https://www.poetix.app/docs/unity-quickstart)** · **[Get Poetix (free)](https://www.poetix.app)** · **[API Reference](https://www.poetix.app/docs/unity-api-reference)**

## What you get

- **A Swiss army dialogue box that does everything for you.** One customizable object in the scene shows names, portraits, lines and choices, with typing, fast-forward, auto-advance and sounds.
- **Six themes and six layouts.** Modern Minimal, Fantasy Parchment, Retro Pixel, Sci-Fi HUD, Comic Pop and High Contrast, in Classic, Side Choices, Storybook, JRPG, Visual Novel or Subtitles layouts. Any theme works with any layout, and **Customize** makes one your own.
- **Conversations without code.** Right-click a character, choose **Poetix > Talking Character**, and it talks when the player presses **E** nearby. Clicking a character and walking into an area work the same way.
- **The story plays by the same rules as in Poetix.** Conditions, results, variables and `{{variable}}` text behave as in the app's simulator, and a shared test suite checks both.
- **Stories stay up to date.** Add a story with its sync key and click **Update** when the writer changes it. Character images come along. Or drop in an exported `.poetix` file.
- **A small API for game code.** `Poetix.Play`, `IsPlaying`, `GetVar` / `SetVar` / `WatchVar`, `SaveState` / `LoadState`, and events for building your own dialogue UI.
- **Tools for finding problems.** A Story Viewer window, an in-game debug menu (F1) for changing variables and jumping between beats, and story warnings that name the beat and line.

## Install

In Unity, open **Window > Package Manager**, click **+**, choose **Add package from git URL...** and paste:

```text
https://github.com/lyon100/poetix-unity.git?path=Poetix
```

Or download `com.poetix.sdk-<version>.tgz` from [Releases](https://github.com/lyon100/poetix-unity/releases), put it in your project folder (next to `Assets`), and in the Package Manager choose **+ > Add package from tarball...**. Keep the file there: Unity installs the package from it.

## Quickstart

1. In Poetix, open your story's **Settings > Game engines**, turn on sync and copy the sync key.
2. In Unity, open **Tools > Poetix > Add Story from Poetix...**, paste the key and add the **Live draft**.
3. Choose **Tools > Poetix > Create Dialogue Box**.
4. Right-click your character in the Hierarchy and choose **Poetix > Talking Character**. Pick the beat it starts from.
5. Press Play, walk up to the character and press **E**.

The [Unity Quickstart](https://www.poetix.app/docs/unity-quickstart) walks through each step with screenshots. [QUICKSTART.md](Poetix/QUICKSTART.md) has the same steps offline.

## From code

```csharp
using PoetixSDK;

Poetix.Play("Campfire Greeting");          // start a conversation from a beat
if (Poetix.IsPlaying) return;              // in Update: let your game decide what pauses
int gold = Poetix.GetVar<int>("Gold");     // read a story variable
Poetix.SetVar("Gold", gold + 10);          // change it
string save = Poetix.SaveState();          // store this with your save game
```

Poetix never pauses your game or freezes your player by itself. It tells you when a conversation is playing, and your game decides. See [Controlling Dialogue from Code](https://www.poetix.app/docs/unity-scripting) and [Building Your Own Dialogue UI](https://www.poetix.app/docs/unity-custom-ui).

## Requirements

- Unity 2021.3 or newer
- The Built-in Render Pipeline or URP, in 2D or 3D
- The Input System, the old Input Manager, or both
- uGUI and TextMesh Pro (installed with the package; the SDK imports the TextMesh Pro essentials when they're missing)

## Samples and demo

- **Quickstart Demo** (in the package): open **Window > Package Manager**, select **Poetix SDK**, and import it from the **Samples** tab.
- **[The Tower](PoetixDemo/README.md)** (in this repository): a small 2D game with three characters, items, gold and several endings, all from one Poetix story. Open `PoetixDemo/` in Unity 6000.1 or newer.

## Repository layout

| Folder | Contents |
| :--- | :--- |
| [`Poetix/`](Poetix/) | The Unity package (`com.poetix.sdk`) |
| [`Poetix/Runtime/Core/`](Poetix/Runtime/Core/) | The story engine in plain C# (.NET Standard 2.1), with no Unity dependency |
| [`Poetix/Runtime/`](Poetix/Runtime/) | The Unity components, the Dialogue Box, themes and layouts |
| [`Poetix/Editor/`](Poetix/Editor/) | Inspectors, the Story Viewer, story import and sync |
| [`Poetix/Tests~/`](Poetix/Tests~/) | Core tests, run with `dotnet test` |
| [`PoetixDemo/`](PoetixDemo/) | The demo game |

## Development

The Core tests run without Unity:

```bash
dotnet test Poetix.sln -c Release
```

The Unity tests are in `Poetix/Tests/`. Add `"testables": ["com.poetix.sdk"]` to a project's `Packages/manifest.json` to run them in Unity's Test Runner. See [CONTRIBUTING.md](CONTRIBUTING.md) for the rest.

## Feedback

Found a bug or missing something? [Open an issue](https://github.com/lyon100/poetix-unity/issues). The SDK is new, and reports from real projects shape what comes next.

## License

The SDK is released under the [MIT License](LICENSE.md). Stories you write in Poetix and games you make with them are yours.
