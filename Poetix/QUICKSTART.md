# Poetix SDK Quickstart

Get a character talking in your game in about five minutes, without writing code. This file ships with the package so it works offline. The full documentation is on the Poetix website: **[poetix.app/docs](https://www.poetix.app/docs/unity-quickstart)**. **Tools > Poetix > Documentation** opens it.

You need a story written in [Poetix](https://www.poetix.app) with at least one scene, and Unity 2021.3 or newer. The SDK works in 2D and 3D, and with both the Input System and the old Input Manager.

Want to see it working first? After installing, select **Poetix SDK** in the Package Manager, import the **Quickstart Demo** from the **Samples** tab, open its scene and press Play.

## 1. Install the SDK

1. In Unity, open **Window > Package Manager**.
2. Click **+** and choose **Add package from git URL...**
3. Paste this address and click **Add**:

```text
https://github.com/lyon100/poetix-unity.git?path=Poetix
```

A **Poetix** menu appears under **Tools**.

## 2. Add your story

In Poetix, open your story's **Settings** and, under **Game engines**, turn on sync and copy the **sync key**. Then in Unity:

1. Open **Tools > Poetix > Add Story from Poetix...**
2. Paste the key and click **Get Versions**.
3. Choose **Live draft** (or a snapshot) and click **Add to Project**.

The story is saved as a `.poetix` file in `Assets/Stories/`. When you change the story in Poetix, select the file and click **Update**.

Prefer a file? Choose **Download...** in the same section of Poetix and drop the `.poetix` file anywhere under `Assets/`.

## 3. Add a Dialogue Box

Open your scene and choose **Tools > Poetix > Create Dialogue Box**. This adds one **PoetixDialogueBox** object, the only thing a scene needs to show dialogue.

Select it to see its settings. If your project has one story, it is already set as the **Story**; otherwise pick yours. **Theme** changes the whole look of the box.

## 4. Make a character talk

In the Hierarchy, right-click your character and choose **Poetix > Talking Character**. This adds a **Talk Range** child with an invisible trigger and a **Dialogue Starter**, set to start the conversation when the player presses **E** nearby.

Select **Talk Range** and set **Start From** to the beat this character's conversation begins with. Leave **Story** empty to use the Dialogue Box's story.

The player needs the **Player** tag and a Rigidbody or Character Controller. If anything is missing, the Dialogue Starter's Inspector says what, usually with a button to fix it.

## 5. Press Play

Walk up to the character and press **E**. **Space**, **Enter**, a click or **Gamepad A** moves to the next line, and choices appear as buttons you can click or pick with the arrow keys.

## If nothing happens

- **Pressing E does nothing:** check the player has the **Player** tag and a Rigidbody or Character Controller, and that the player and the range are both 2D or both 3D.
- **The box never appears:** the scene needs a Dialogue Box. Select the Dialogue Starter; if there is none, its Inspector offers **Create Dialogue Box**.
- **The story stops early or reports problems:** select the story and click **Open in Story Viewer**, or playtest the same beat in Poetix.

## From code

Everything goes through one static class, `Poetix`, with nothing to set up. Make your first calls in `Start`, not `Awake`.

```csharp
using PoetixSDK;

Poetix.Play("Campfire Greeting");          // start a conversation from a beat
if (Poetix.IsPlaying) return;              // in Update: freeze the player during dialogue
int gold = Poetix.GetVar<int>("Gold");     // read a story variable
Poetix.SetVar("Gold", gold + 10);          // change it
string save = Poetix.SaveState();          // store this with your save game
```

## Where to go next

| Guide | Covers |
| :--- | :--- |
| [Exporting & Syncing](https://www.poetix.app/docs/export-and-sync) | Download vs. sync key, the live draft and snapshots, keeping the key safe |
| [Importing & Syncing Stories](https://www.poetix.app/docs/unity-importing-and-syncing) | Updating stories, several versions side by side, working with a team |
| [Starting Dialogues Without Code](https://www.poetix.app/docs/unity-dialogue-starter) | The Dialogue Starter: keys, clicks, areas, buttons, and its events |
| [The Dialogue Box](https://www.poetix.app/docs/unity-dialogue-box) | Pacing, keys, locked choices, sounds, portraits, Inspector events |
| [Themes & Layouts](https://www.poetix.app/docs/unity-themes-and-layouts) | Built-in themes, making your own, layout presets, player settings |
| [Controlling Dialogue from Code](https://www.poetix.app/docs/unity-scripting) | Starting, stopping, pausing your game, menus, events, history |
| [Variables, Saving & Scene Changes](https://www.poetix.app/docs/unity-variables-and-saving) | Reading, changing and watching variables, scenes, save and load |
| [Building Your Own Dialogue UI](https://www.poetix.app/docs/unity-custom-ui) | Showing lines and choices in your own UI, with a full example |
| [Debugging & Tools](https://www.poetix.app/docs/unity-debugging) | The Story Viewer, the Debug Menu (F1), failed conditions |
| [API Reference](https://www.poetix.app/docs/unity-api-reference) | Every public class, method and event, searchable |

Theme settings are described in [THEMING.md](THEMING.md), next to this file.
