# Contributing to Poetix SDK

Thank you for your interest in contributing to **Poetix SDK**! We welcome contributions, bug reports, and feature proposals to make Poetix the premier narrative dialogue engine for Unity and pure C# projects.

---

## 🏛️ Architecture & Clean Separation

Poetix is designed with a strict three-tier architecture:

1. **`Poetix.Core` (`Poetix/Runtime/Core/`)**:
   - Pure `.NET Standard 2.1`.
   - **Zero dependencies on `UnityEngine`**.
   - Must build and run completely headless on Linux, macOS, Windows, and CI runners.
   - Any state mutations, condition evaluations, parsing, and graph simulations belong here.

2. **`Poetix.Runtime` & `Poetix.UI` (`Poetix/Runtime/Unity/` & `Poetix/Runtime/UI/`)**:
   - Unity MonoBehaviour runners, ScriptableObjects, and presentation views.
   - The built-in `DialogueBox` uses only the public events and calls (`OnLineReady`, `OnChoicesReady`, `Continue`, `SelectChoice`), the same ones custom UIs use through `Poetix`.
   - Contains `DeveloperDebugHUD` for runtime diagnostic visualization.

3. **`Poetix.Editor` (`Poetix/Editor/`)**:
   - Custom PropertyDrawers, StoryAsset inspectors, code generators, and menu commands.
   - Must be wrapped in `#if UNITY_EDITOR` or isolated in editor assembly definitions.

---

## 🛠️ Development Setup & Workflow

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (for testing and code formatting)
- Unity 2021.3 LTS or newer (if modifying Unity presentation views or editor drawers)
- Git

### Build & Run Tests Locally
Poetix unit tests run via the standard .NET CLI without needing to open the Unity Editor:

```bash
# Clone the repository
git clone https://github.com/lyon100/poetix-unity.git
cd poetix-unity

# Restore dependencies
dotnet restore Poetix.sln

# Build with zero warnings
dotnet build Poetix.sln -c Release /p:TreatWarningsAsErrors=true

# Run all 344 automated tests (~100ms execution)
dotnet test Poetix.sln -c Release
```

### Code Formatting & Quality Standards
Before opening a pull request, verify that your code adheres to project conventions:

```bash
# Verify formatting
dotnet format Poetix.sln --verify-no-changes

# Auto-format if discrepancies are detected
dotnet format Poetix.sln
```

We enforce:
- **Zero compiler warnings** (`TreatWarningsAsErrors=true`).
- **Zero format violations** (`.editorconfig`).
- **High test coverage**: Any new feature or bug fix must include corresponding tests in `Poetix/Tests~/` verifying sunny, edge, and rainy scenarios.

---

## 🔀 Submitting a Pull Request

1. Fork the repository and create a branch from `master`:
   ```bash
   git checkout -b feature/your-feature-name
   # or
   git checkout -b fix/your-bugfix-name
   ```
2. Write clean, readable code with comprehensive XML documentation (`/// <summary>`) for public APIs.
3. Add unit tests in `Poetix/Tests~/CoreTests/` to validate your changes.
4. Run `dotnet format` and `dotnet test` to ensure all tests pass and formatting is spotless.
5. Commit using descriptive semantic messages:
   - `feat(core): add support for bitwise conditions`
   - `fix(ui): prevent typewriter audio clipping on fast-skip`
   - `docs: update quickstart guide with custom view example`
6. Push to your fork and submit a Pull Request against `master`.

---

## 💬 Community & Questions
- Open a GitHub Issue for bug reports or feature proposals using our issue templates.
- Join the discussions on our GitHub Discussions board.
