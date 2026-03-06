# Lunar Task

An open-source Windows desktop application that automates "startup sequences" for different work modes — coding, studying, publishing to GitHub, and more. Define workflows with steps like creating folders, opening VS Code, launching browser tabs, and running Git commands, then execute them with a single click or hotkey.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4) ![WPF](https://img.shields.io/badge/UI-WPF-0078D7) ![License](https://img.shields.io/badge/License-MIT-green)

## Features

- **Workflow Builder** — Create and edit multi-step automation workflows with a visual editor
- **7 Built-in Step Types** — Create Folder, Open Explorer, Open VS Code, Open URLs, Run Command, Git Init & Commit, GitHub Create Repo & Push
- **Variable System** — Define `{VariableName}` placeholders that are prompted at runtime
- **Dry Run Mode** — Preview what a workflow will do before executing
- **Template Gallery** — 4 built-in templates (New Project, Open Existing, Study Mode, Publish to GitHub)
- **Import/Export** — Share workflows as JSON files
- **System Tray Integration** — Minimize to tray, launch workflows from tray menu
- **Global Hotkeys** — Assign keyboard shortcuts like `Ctrl+Alt+1` to trigger workflows
- **CLI Support** — Run workflows headlessly via `LunarTask.exe --run <workflowId>`
- **Security-First** — No shell concatenation, input validation, dangerous command confirmation
- **Dark Theme** — Modern dark UI with navy blue accents

## Screenshots

*(Run the app to see the dark-themed interface with sidebar navigation)*

## Quick Start

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10 or later
- Optional: [Git](https://git-scm.com/), [GitHub CLI](https://cli.github.com/), [VS Code](https://code.visualstudio.com/)

### Build & Run

```bash
# Clone the repo
git clone https://github.com/youruser/LunarTask.git
cd "Task Automation"

# Build
dotnet build

# Run
dotnet run --project src/TaskAutomation.App
```

### Run Tests

```bash
dotnet test
```

### Publish a Self-Contained Executable

```bash
dotnet publish src/TaskAutomation.App -c Release -r win-x64 --self-contained -o publish/
```

This produces a portable `publish/` folder with `LunarTask.exe` that can run on any Windows 10+ machine without .NET installed.

## Download & Install (No Dev Tools Required)

If you just want to **use** the app (no Git, no .NET SDK needed):

### Option 1: Portable ZIP (Recommended)

1. Download `LunarTask-1.0.0-portable-win-x64.zip` from the [Releases](https://github.com/youruser/LunarTask/releases) page
2. Extract the ZIP to any folder (e.g., `C:\Tools\LunarTask\`)
3. Double-click `LunarTask.exe` — that's it!

### Option 2: Windows Installer

1. Download `LunarTask-Setup-1.0.0.exe` from the [Releases](https://github.com/youruser/LunarTask/releases) page
2. Run the installer — it will:
   - Install to `Program Files`
   - Create Start Menu shortcuts
   - Optionally add a Desktop shortcut
   - Optionally start with Windows
3. Launch from Start Menu → **Lunar Task**

### Building the Installer Yourself

```powershell
# Build everything (portable ZIP + installer if Inno Setup is installed)
.\installer\build-release.ps1 -Version "1.0.0"
```

Requires [Inno Setup 6](https://jrsoftware.org/isinfo.php) for the installer `.exe`. The portable ZIP is always created.

### CLI Usage

```bash
# Run a workflow by ID (headless, uses variable defaults)
LunarTask.exe --run <workflowId>
```

## Architecture

```
TaskAutomation.sln
├── src/
│   ├── TaskAutomation.Core/        # Models, engine, services (no UI dependency)
│   │   ├── Models/                  # Workflow, WorkflowStep, WorkflowRun, etc.
│   │   ├── Steps/                   # 7 concrete step types
│   │   ├── Engine/                  # WorkflowEngine + IStepExecutor implementations
│   │   ├── Services/                # VariableResolver, WorkflowStore, DependencyChecker
│   │   ├── Validation/              # InputValidator (security)
│   │   └── Serialization/           # JSON config with polymorphic type support
│   │
│   └── TaskAutomation.App/         # WPF application
│       ├── ViewModels/              # MVVM ViewModels (CommunityToolkit.Mvvm)
│       ├── Views/                   # XAML views
│       ├── Converters/              # WPF value converters
│       ├── Triggers/                # Global hotkey manager (Win32)
│       └── Resources/               # Theme, icons
│
├── tests/
│   └── TaskAutomation.Tests/       # xUnit tests (40 tests)
│
├── examples/                        # Example workflow JSON files
│   ├── new-project-setup.json
│   ├── open-existing-project.json
│   ├── study-mode.json
│   └── publish-to-github.json
│
└── docs/                            # Documentation
    ├── ARCHITECTURE.md
    └── SECURITY.md
```

### Key Design Decisions

| Decision | Rationale |
|----------|-----------|
| **Polymorphic JSON** (`$type` discriminator) | Steps serialize/deserialize correctly without custom converters |
| **ProcessStartInfo.ArgumentList** | Arguments are passed individually, never concatenated into a shell string |
| **IStepExecutor strategy pattern** | Each step type has a dedicated executor; easy to add new step types |
| **Single-runner model** | Prevents concurrent workflow execution conflicts |
| **File-based storage** (`%APPDATA%`) | No database dependency; workflows are portable JSON files |
| **CommunityToolkit.Mvvm** | Source generators for `[ObservableProperty]` and `[RelayCommand]` reduce boilerplate |

## Step Types

| Step | Description | Key Properties |
|------|-------------|---------------|
| **Create Folder** | Creates a directory | `FolderPath`, `CreateParents` |
| **Open Explorer** | Opens File Explorer at a path | `FolderPath` |
| **Open VS Code** | Opens VS Code workspace | `FolderPath`, `NewWindow` |
| **Open URLs** | Opens browser tabs | `Urls[]`, `DelayBetweenUrlsMs` |
| **Run Command** | Executes a process safely | `Executable`, `Arguments[]`, `TimeoutSeconds`, `RequiresConfirmation` |
| **Git Init & Commit** | Initializes repo and commits | `FolderPath`, `CommitMessage`, `BranchName` |
| **GitHub Create Repo & Push** | Creates GitHub repo via `gh` CLI | `FolderPath`, `RepoName`, `IsPrivate` |

## Variable System

Define variables in workflows using `{VariableName}` syntax:

```json
{
  "variables": [
    {
      "name": "ProjectName",
      "description": "Name of the new project",
      "defaultValue": "",
      "promptAtRuntime": true,
      "type": "text"
    }
  ]
}
```

Variables are resolved in all step properties before execution. If `promptAtRuntime` is true, the user is asked to provide a value before the workflow runs.

## Data Storage

All data is stored in `%APPDATA%/LunarTask/`:

```
%APPDATA%/LunarTask/
├── workflows/          # Individual workflow JSON files
├── runs/               # Execution history
└── settings.json       # Application settings
```

## Security

- **No shell concatenation** — All commands use `ProcessStartInfo.ArgumentList`, never `cmd /c` with string concatenation
- **Input validation** — Paths are checked for traversal (`..`), UNC shares, and forbidden characters
- **URL validation** — Only `http://` and `https://` schemes allowed
- **Executable validation** — Shell metacharacters (`;`, `|`, `&`, `` ` ``, `$`) are rejected
- **Confirmation dialogs** — Steps marked as `RequiresConfirmation` or `IsDangerous` require explicit user approval
- **Dry run mode** — Preview all actions without executing them

## Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/my-feature`)
3. Commit your changes (`git commit -am 'Add my feature'`)
4. Push to the branch (`git push origin feature/my-feature`)
5. Open a Pull Request

## License

MIT License — see [LICENSE](LICENSE) for details.
#   L u n a r _ T a s k  
 