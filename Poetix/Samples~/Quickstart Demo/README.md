# Quickstart Demo

The [Unity Quickstart](https://www.poetix.app/docs/unity-quickstart) with every step already done: a village at dusk, a traveler, and an elder to talk to. It needs no Poetix account, because the story file is included.

## Try it

1. Open `QuickstartDemo.unity` in this folder (Unity puts it under `Assets/Samples/Poetix SDK/<version>/Quickstart Demo/`).
2. Press **Play**.
3. Walk with **A** / **D** or the arrow keys. Walk up to the elder and press **E** when **[E] Talk** appears.
4. **Space**, **Enter** or a click shows the next line. Pick a choice with a click, the arrow keys and **Enter**, or the number keys.

If Unity asks to import the **TMP Essentials**, click **Import TMP Essentials**. TextMesh Pro needs them once per project.

## What's in the scene

| Object | What it is |
| :--- | :--- |
| **PoetixDialogueBox** | Made with **Tools > Poetix > Create Dialogue Box**. Its **Story** is `quickstart_adventure.poetix`, and its **Theme** is Retro Pixel. |
| **Village Elder** > **Talk Range** | Made with **GameObject > Poetix > Talking Character** on the elder. **Start From** is "Elder - Welcome", and **[E] Talk** is its interaction prompt. |
| **Player** | Has the **Player** tag and a Rigidbody 2D, so the Talk Range notices it. |

The only code is `QuickstartPlayerMovement.cs`. It walks the player and keeps them still while a conversation is open:

```csharp
_input = Poetix.IsPlaying ? 0f : ReadHorizontal();
```

Poetix never pauses your game by itself. Your game decides what stops during a conversation.

## The story

`quickstart_adventure.poetix` is a small story with one character, two variables (**Gold** and **Accepted Quest**) and five beats. Double-click it to open it in the **Story Viewer**. It shows:

- `{{Gold}}` in a line, filled in with the variable's value
- a choice that disappears once you've used it ("Could you spare some coin?" needs Gold below 75)
- results that change Gold and Accepted Quest
- a line with no character, shown without a name or portrait
- lines that change with Accepted Quest when you ask about the road a second time

## Next steps

- **Change the look:** select **PoetixDialogueBox** and pick another **Theme** or **Layout**. This works during Play too.
- **Use your own story:** add it with **Tools > Poetix > Add Story from Poetix...**, set it as the Dialogue Box's **Story**, and pick a beat in the Talk Range's **Start From**.
- **Read the guides:** [poetix.app/docs](https://www.poetix.app/docs/unity-quickstart), or **Tools > Poetix > Documentation**.

## Credits

The village, the characters and the ground are from [Gothicvania Town](https://ansimuz.itch.io/gothicvania-town) and [Gothicvania Cemetery](https://ansimuz.itch.io/gothicvania-cemetery) by Luis Zuno ([ansimuz](https://ansimuz.itch.io)), CC0.
