# Contributing to the Poetix SDK

Thanks for helping. Bug reports, ideas and pull requests are all welcome. For anything larger than a small fix, please open an issue first so we can agree on the approach.

## How the code is split

1. **`PoetixSDK.Core`** (`Poetix/Runtime/Core/`): plain C# (.NET Standard 2.1) with no `UnityEngine` dependency. Parsing, the simulator, variables, conditions and validation belong here. It builds and runs its tests anywhere `dotnet` runs.
2. **Unity runtime** (`Poetix/Runtime/Unity/`, `Poetix/Runtime/UI/`): the `Poetix` entry point, Dialogue Manager, Dialogue Starter, Dialogue Box, themes and layouts. The built-in Dialogue Box uses only the public events and calls (`OnLineReady`, `OnChoicesReady`, `Continue`, `SelectChoice`), the same ones a custom UI uses through `Poetix`.
3. **Editor** (`Poetix/Editor/`): Inspectors, the Story Viewer, story import and sync, menus. Editor-only code stays in the editor assembly.

The story rules must match the Poetix app's simulator. A change to how stories play needs a case in `Poetix/Tests~/Conformance/`.

## Setup

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), and Unity 2021.3 or newer for changes outside Core.

```bash
git clone https://github.com/lyon100/poetix-unity.git
cd poetix-unity
dotnet test Poetix.sln -c Release
```

To work on the package in a Unity project, reference your clone in that project's `Packages/manifest.json` (the path is relative to the `Packages/` folder):

```json
{
  "dependencies": {
    "com.poetix.sdk": "file:../../poetix-unity/Poetix"
  }
}
```

The Unity tests are in `Poetix/Tests/` (edit mode and play mode). Add `"testables": ["com.poetix.sdk"]` to the same manifest to run them in Unity's Test Runner.

## Before opening a pull request

```bash
dotnet format Poetix.sln --verify-no-changes
dotnet build Poetix.sln -c Release /p:TreatWarningsAsErrors=true
dotnet test Poetix.sln -c Release
```

- Add tests for new behavior and bug fixes: in `Poetix/Tests~/` for Core, in `Poetix/Tests/` for Unity code.
- Public members need XML doc comments; they show in IDE tooltips.
- Inspector text uses the Poetix app's words (story, beat, line, choice, variable, character) and never shows IDs.
- Branch from `main` and open the pull request against `main`.

## Questions

Open an [issue](https://github.com/lyon100/poetix-unity/issues) using one of the templates.

## Making a release

1. Set the version in `Poetix/package.json` and add its entry, with the date, to `Poetix/CHANGELOG.md`.
2. Commit, and tag the commit `v<version>` (for example `v1.0.0`).
3. Run `python scripts/pack_release.py`. It writes `Releases/com.poetix.sdk-<version>.tgz`.
4. On GitHub, create a release from the tag and attach the `.tgz`.
