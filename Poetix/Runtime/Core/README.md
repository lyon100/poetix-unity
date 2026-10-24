# 🧠 Poetix.Core (.NET Standard 2.1)

The pure C# narrative simulation engine powering the Poetix SDK. Built with **zero dependencies on `UnityEngine`**, allowing the exact same narrative graph, state blackboard, and condition evaluation logic to run across Unity, CLI tools, automated test suites, dedicated game servers, or alternative C# game engines (like Godot 4).

---

## 🚀 Key Use Cases

1. **Lightning-Fast Automated Unit Testing**:
   - Run hundreds of story scenario tests in **~100 milliseconds** via `dotnet test` without spinning up Unity.
2. **Authoritative Game Servers & Anti-Cheat**:
   - Run story simulation server-side in ASP.NET Core or dedicated server processes to prevent client-side choice or gold manipulation.
3. **Standalone Authoring Tools & Linters**:
   - Build desktop story graph editors (Avalonia, WPF) or CLI story linters that validate `.poetix` files before they are committed to version control.
4. **Cross-Engine Portability**:
   - Use the same narrative engine in Godot 4 (C#), MonoGame, or custom engines.

---

## 🏛️ Key Classes

| Class | Description |
| :--- | :--- |
| **`SceneSimulatorManager`** | The core simulation driver. Evaluates active beats, advances lines, tests conditions, executes auto-choices, and emits trace events. |
| **`RuntimeBlackboard`** | High-performance state storage for story variables. Manages type coercion, `OnVarChanged` events, and `{{var}}` template formatting. |
| **`StoryValue`** | An immutable discriminated union representing typed runtime values (`Number`, `Boolean`, `String`) with zero garbage generation. |
| **`TypewriterCadenceCalculator`** | High-performance calculation engine for natural punctuation pauses (commas, sentence terminals) while ignoring rich text tags. |
| **`SimLine`** | Immutable spoken turn containing dialogue text, character ID, `LineId` (for voiceover matching and localization), and choices. |
| **`SimChoice`** | Branching choice option containing target beat name, text, and condition evaluation metadata. |
| **`StoryValidator`** | `Validate` checks for choices leading to missing beats, missing characters, scenes and variables, duplicate IDs and beat names, wrong value types in conditions and results, `{{name}}` text matching no variable, Auto beats with several choices without conditions, and choices with no text. `FindCleanup` lists unused variables, characters with no lines, and empty lines that change nothing. |
| **`JsonParser`** | High-speed JSON serializer/deserializer built on `System.Text.Json`. |

---

## 💻 15-Line Pure C# Simulation Example

```csharp
using System;
using System.IO;
using PoetixSDK.Core;

class Program
{
    static void Main()
    {
        // 1. Parse Story JSON
        string json = File.ReadAllText("sample_adventure.poetix");
        Story story = JsonParser.ParseStory(json);

        // 2. Validate Story Integrity
        var report = StoryValidator.Validate(story);
        if (!report.IsValid) throw new Exception("Story has syntax errors!");

        // 3. Initialize Simulator with designated beat
        var simulator = new SceneSimulatorManager(story, story.Beats[0].Name);
        simulator.OnTrace += trace => Console.WriteLine(trace);

        // Or query root beats with zero incoming edges dynamically:
        var roots = simulator.FindRootBeats();

        // 4. Simulate Dialogue Progression
        SimLine line1 = simulator.GetNextLineAndApplyResults();
        Console.WriteLine($"Spoken Text: {line1.Text} (LineId: {line1.LineId})");

        // 5. Select a Choice & Mutate Blackboard
        if (line1.Choices.Count > 0)
        {
            simulator.GoToNextBeatAndApplyResults(line1.Choices[0].Id);
        }

        // 6. Inspect Blackboard by Variable Name
        if (simulator.Blackboard.TryGetValueByName("Gold", out StoryValue gold))
        {
            Console.WriteLine($"Current Gold: {gold.NumberValue}");
        }
    }
}
```

---

## 🎙️ Natural Typewriter Cadence Calculation

`PoetixSDK.Core.Typewriter.TypewriterCadenceCalculator` computes character-by-character breathing timing without any Unity dependencies:

```csharp
using PoetixSDK.Core.Typewriter;

string dialogue = "Wait, traveler! Are you certain about this?";
var timings = TypewriterCadenceCalculator.CalculateTiming(
    dialogue,
    baseCharacterDelay: 0.03f,
    commaPauseMultiplier: 4f,
    sentencePauseMultiplier: 8f
);

foreach (var timing in timings)
{
    Console.WriteLine($"Char '{timing.Character}' delay: {timing.Delay:F3}s (Punctuation pause: {timing.IsPunctuationPause})");
}
```

---

## 💾 Headless Save & Load Persistence

Serialize and restore narrative progress across server sessions or CLI test harnesses with `JsonParser`:

```csharp
// Export full simulator state (active beat + all blackboard variables)
SimulatorStateDTO state = simulator.ExportState();
string saveJson = JsonParser.SerializeState(state);

// Restore simulation in a new process or session
SimulatorStateDTO loadedState = JsonParser.DeserializeState(saveJson);
simulator.ImportState(loadedState);
```

---

## 🛡️ CI/CD Quality Gates & StrictMode

Use `SimulatorOptions` to enforce strict narrative validation during automated CI runs:

```csharp
var options = new SimulatorOptions
{
    // StrictMode throws InvalidOperationException on choice starvation,
    // cyclic dead ends, or missing variables:
    StrictMode = true,
    DiagnosticLogger = diag => Console.WriteLine($"[{diag.Level}] {diag.Message}")
};

var simulator = new SceneSimulatorManager(story, startBeatName, options: options);
```

---

## 🧪 Testing

Run the test suite directly from your terminal:

```bash
dotnet test Poetix.sln
```
All **325 automated unit tests** execute in ~100ms with zero compiler warnings.
