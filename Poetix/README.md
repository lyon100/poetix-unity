# Poetix SDK

Play stories written in [Poetix](https://www.poetix.app) inside your Unity game: a ready-made dialogue box with six themes and six layouts, conversations that start without code, story variables that carry across scenes and saves, and updates straight from the Poetix app.

## Get started

- **[Unity Quickstart](https://www.poetix.app/docs/unity-quickstart):** a character talking in your game in about five minutes. The same steps are in [QUICKSTART.md](QUICKSTART.md), for reading offline.
- **[All Unity guides](https://www.poetix.app/docs/unity-quickstart)** and the **[API Reference](https://www.poetix.app/docs/unity-api-reference)**. **Tools > Poetix > Documentation** opens them, and the **?** icon on each Poetix component opens its guide.

## Install

In **Window > Package Manager**, click **+**, choose **Add package from git URL...** and paste:

```text
https://github.com/lyon100/poetix-unity.git?path=Poetix
```

Or download `com.poetix.sdk-<version>.tgz` from [Releases](https://github.com/lyon100/poetix-unity/releases), put it in your project folder (next to `Assets`), and in the Package Manager choose **+ > Add package from tarball...**. Keep the file there: Unity installs the package from it.

## Sample

**Quickstart Demo**: select **Poetix SDK** in the Package Manager and import it from the **Samples** tab. Open its scene and press Play.

## Requirements

- Unity 2021.3 or newer
- The Built-in Render Pipeline or URP, in 2D or 3D
- The Input System, the old Input Manager, or both
- uGUI and TextMesh Pro (installed with the package; the SDK imports the TextMesh Pro essentials when they're missing)

## More

- [CHANGELOG.md](CHANGELOG.md)
- [THEMING.md](THEMING.md): every theme setting
- [Runtime/Core/README.md](Runtime/Core/README.md): the story engine in plain C#, outside Unity
- [Third Party Notices.md](Third%20Party%20Notices.md): fonts, art and sounds in the built-in themes

Released under the [MIT License](LICENSE.md).
