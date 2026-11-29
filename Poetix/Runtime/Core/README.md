# PoetixSDK.Core

The story engine behind the Poetix SDK, in plain C# (.NET Standard 2.1) with no dependency on `UnityEngine`. It reads `.poetix` files, plays them line by line, checks conditions, applies results and keeps the variables. It follows the same rules as the Poetix app's simulator, and the shared cases in `Tests~/Conformance` check both.

In Unity you normally don't use it directly: the `Poetix` class and the Dialogue Manager wrap it. Use it on its own for:

- **Tests of your stories**, run with `dotnet test` and no Unity: play a path and check the variables at the end.
- **Tools** that check `.poetix` files, for example before they are committed.
- **Other C# programs** that need to play a Poetix story.

## Main classes

| Class | What it does |
| :--- | :--- |
| `JsonParser` | Reads a `.poetix` file into a `Story`, and saves and loads the simulator's state. |
| `StoryValidator` | `Validate` finds problems: choices leading to missing beats, unknown variables, wrong value types, `{{name}}` text matching no variable, Auto beats with several unconditioned choices. `FindCleanup` lists unused variables, characters with no lines, and empty lines that change nothing. |
| `SceneSimulatorManager` | Plays a story from a beat: returns lines, applies results, takes the player's choice and moves to the next beat. |
| `RuntimeBlackboard` | The story's variables, `OnVarChanged`, and `{{variable}}` text. |
| `StoryValue` | A variable's value: a number, true/false, or text. |
| `SimLine` / `SimChoice` | A line ready to show (text with variables filled in, speaker, choices) and a choice. |
| `TypewriterCadenceCalculator` | How long each letter waits when text is typed out, with pauses after punctuation. |

## Playing a story

```csharp
using System;
using System.IO;
using PoetixSDK.Core;

string json = File.ReadAllText("my_story.poetix");
Story story = JsonParser.ParseStory(json);

var report = StoryValidator.Validate(story);
if (!report.IsValid) throw new Exception("The story has problems.");

var simulator = new SceneSimulatorManager(story, "Campfire Greeting");   // the beat to start from
simulator.OnTrace += trace => Console.WriteLine(trace.Message);

SimLine line = simulator.GetNextLineAndApplyResults();
Console.WriteLine(line.Text);

if (line.Choices.Count > 0)
{
    simulator.GoToNextBeatAndApplyResults(line.Choices[0].Id);
}

if (simulator.Blackboard.TryGetValueByName("Gold", out StoryValue gold))
{
    Console.WriteLine($"Gold: {gold.NumberValue}");
}
```

`simulator.FindRootBeats()` lists the beats nothing leads to, which are a story's usual starting points.

## Saving and loading

```csharp
string save = JsonParser.SerializeState(simulator.ExportState());

simulator.ImportState(JsonParser.DeserializeState(save));
```

## Strict mode

`SimulatorOptions.StrictMode` (on by default) throws when the story data is broken, for example an Auto beat where more than one choice passes. That's useful in tests. `DiagnosticLogger` receives every warning and error:

```csharp
var options = new SimulatorOptions
{
    StrictMode = true,
    DiagnosticLogger = d => Console.WriteLine($"[{d.Level}] {d.Message}")
};
var simulator = new SceneSimulatorManager(story, "Campfire Greeting", options: options);
```

## Typing speed

```csharp
using PoetixSDK.Core.Typewriter;

var timings = TypewriterCadenceCalculator.CalculateTimings(
    "Wait, traveler! Are you certain?",
    secondsPerLetter: 0.03f,
    pauseAfterCommas: 0.1f,
    pauseAfterSentences: 0.2f);
```

## Tests

```bash
dotnet test Poetix.sln
```
