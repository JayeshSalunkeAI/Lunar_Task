# Lunar Task

**Stop repeating yourself.** Every time you start a coding session, study block, or new project, you probably do the same 5–10 things: create a folder, open VS Code, launch a browser with your favorite tabs, open File Explorer, maybe run `git init`. Lunar Task lets you bundle all of that into a single workflow and run it with one click — or one hotkey.

Lunar Task is a free, open-source Windows desktop app that automates your repetitive startup sequences. It's built for developers, students, and anyone who sets up the same environment over and over again.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4) ![WPF](https://img.shields.io/badge/UI-WPF-0078D7) ![License](https://img.shields.io/badge/License-MIT-green) ![Windows](https://img.shields.io/badge/Platform-Windows%2010%2B-0078D6)

---

## Why Lunar Task?

| Problem | How Lunar Task Solves It |
|---------|--------------------------|
| You manually open 5+ apps every time you sit down to code | Define a workflow once, run it forever with a single click |
| Setting up a new project involves the same 8 steps every time | Use the "New Project Setup" template — folder creation, VS Code, browser tabs, Git init, all automated |
| You want to start studying but waste 10 minutes getting your environment ready | "Study Mode" opens your course URL, note-taking folder, and lo-fi music in one action |
| Publishing a project to GitHub requires remembering CLI commands | One workflow handles `git init`, commit, `gh repo create`, and push |
| You want to trigger your setup without even opening the app | Assign a global hotkey like `Ctrl+Alt+1` — it works system-wide |

**In short:** if you do the same sequence of actions more than twice, Lunar Task can do it for you.

---

## Features

### Core Automation
- **Visual Workflow Builder** — Create multi-step automation workflows with a drag-and-drop editor. Add steps, reorder them, configure each one independently.
- **11 Step Types** — Open applications, files, folders, URLs, VS Code workspaces. Run commands, send keyboard shortcuts, create directories, manage Git repos, and push to GitHub.
- **Variable System** — Use `{ProjectName}` placeholders in any step property. Variables can be prompted at runtime, have default values, and remember the last value you used.
- **Dry Run Mode** — Preview exactly what a workflow will do before executing. Every action is logged without actually running.

### Productivity
- **Global Hotkeys** — Assign keyboard shortcuts like `Ctrl+Alt+1` to trigger any workflow instantly, even when Lunar Task is minimized.
- **System Tray** — Minimize to the system tray and access your workflows from the tray context menu.
- **Sequence Recorder** — Click "Record", do your thing (launch apps, open browser tabs, create folders), then click "Stop". Lunar Task captures your actions and generates a workflow automatically.
- **App Snapshot** — Capture all currently open applications and convert them into workflow steps with one click.
- **Template Gallery** — Get started instantly with 4 built-in templates: New Project Setup, Open Existing Project, Study Mode, and Publish to GitHub.

### Sharing & Integration
- **Import/Export** — Share workflows as JSON files with teammates or across machines.
- **CLI Support** — Run any workflow from the command line: `LunarTask.exe --run <workflowId>`. Works with scheduled tasks, scripts, and automation pipelines.
- **Execution Logs** — Complete history of every workflow run with step-by-step results, timing, and status.

### Design & Security
- **Dark Theme** — Modern dark UI with navy blue accents, designed for extended use.
- **Security-First** — No shell concatenation, full input validation, confirmation dialogs for dangerous commands. See [Security](#security) for details.

---

## How to Use It

### 1. Create a Workflow

Open Lunar Task and click **New Workflow** (or pick a template from the gallery). Give your workflow a name and description, then start adding steps:

**Example: "Morning Coding Session"**
1. **Create Folder** → `D:\Projects\{ProjectName}`
2. **Open VS Code** → `D:\Projects\{ProjectName}`
3. **Open Explorer** → `D:\Projects\{ProjectName}`
4. **Open URLs** → GitHub, Stack Overflow, your project's docs (with 500ms delay between tabs)
5. **Wait** → 2 seconds (let VS Code finish loading)
6. **Keyboard Shortcut** → `Ctrl+Shift+E` (open VS Code file explorer)

Each step has its own configuration panel where you set paths, URLs, arguments, timeouts, and more.

### 2. Add Variables

Instead of hardcoding paths, use variables:

- `{ProjectName}` — type: `text`, prompted at runtime
- `{RootFolder}` — type: `folderPath`, default: `D:\Projects`

When you run the workflow, Lunar Task asks you to fill in the variables. It also remembers your last-used values for convenience.

### 3. Run It

You have three ways to run a workflow:

| Method | How |
|--------|-----|
| **UI Button** | Click "Run" on any workflow. Fill in prompted variables, check "Dry Run" if you want a preview, hit "Execute". |
| **Global Hotkey** | Assign a hotkey (e.g., `Ctrl+Alt+1`) in the workflow's trigger settings. Press it from anywhere in Windows. |
| **Command Line** | `LunarTask.exe --run <workflowId>` — uses default variable values, no UI needed. |

A progress dialog shows each step as it executes. You can cancel at any time.

### 4. Review Logs

After a run, check the **Logs** tab to see:
- Which steps succeeded or failed
- Execution time for each step
- Full output from commands
- Any errors with details

---

## Built-in Templates

Lunar Task ships with 4 ready-to-use workflow templates:

### New Project Setup
Creates a project folder, opens VS Code and File Explorer at that location, and launches browser tabs (Perplexity AI, GitHub, Microsoft Docs).
> **Variables:** `ProjectName`, `RootFolder`

### Open Existing Project
Opens an existing project folder in VS Code and File Explorer, plus useful browser tabs.
> **Variables:** `ProjectPath` (folder picker)

### Study Mode
Creates a notes folder for your course, opens the course URL alongside research tools (Perplexity AI) and study music (YouTube lo-fi), then opens your notes folder in File Explorer.
> **Variables:** `CourseName`, `CourseUrl`, `NotesFolder`

### Publish to GitHub
Initializes a Git repo, makes an initial commit, creates a GitHub repository via the `gh` CLI, and pushes. Requires [GitHub CLI](https://cli.github.com/) to be installed and authenticated.
> **Variables:** `ProjectPath`, `RepoName`, `IsPrivate`

---

## Step Types

| Step | Description | Key Properties |
|------|-------------|----------------|
| **Open Application** | Launch any executable | `AppPath`, `Arguments`, `WorkingDir`, `WindowStyle` |
| **Open File** | Open a file with its default app | `FilePath` |
| **Open URLs** | Open one or more browser tabs | `Urls[]`, `DelayBetweenUrlsMs`, `OpenInNewWindow` |
| **Open Explorer** | Open File Explorer at a folder | `FolderPath` |
| **Open VS Code** | Open a VS Code workspace | `FolderPath`, `NewWindow` |
| **Run Command** | Execute a process safely | `Executable`, `Arguments[]`, `TimeoutSeconds`, `RequiresConfirmation` |
| **Wait / Delay** | Pause between steps | `DurationMs` |
| **Keyboard Shortcut** | Send a key combination | `KeyCombination`, `TargetWindowTitle`, `DelayBeforeSendMs` |
| **Create Folder** | Create a directory (with parents) | `FolderPath`, `CreateParents` |
| **Git Init & Commit** | Initialize repo, stage all, commit | `FolderPath`, `CommitMessage`, `BranchName` |
| **GitHub Repo & Push** | Create GitHub repo and push via `gh` CLI | `FolderPath`, `RepoName`, `IsPrivate` |

Every step also supports:
- **Enable/Disable** — Skip a step without deleting it
- **Continue on Error** — Proceed to the next step even if this one fails

---

## Download & Install

### Option 1: Portable ZIP (Recommended)

1. Download `LunarTask-1.0.0-portable-win-x64.zip` from the [Releases](https://github.com/youruser/LunarTask/releases) page
2. Extract to any folder (e.g., `C:\Tools\LunarTask\`)
3. Run `LunarTask.exe`

No .NET SDK or installation required. Works on Windows 10 and later.

### Option 2: Windows Installer

1. Download `LunarTask-Setup-1.0.0.exe` from [Releases](https://github.com/youruser/LunarTask/releases)
2. Run the installer — it creates Start Menu shortcuts and optionally a Desktop shortcut
3. Launch from Start Menu → **Lunar Task**

---

## Build from Source

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10 or later
- Optional: [Git](https://git-scm.com/), [GitHub CLI](https://cli.github.com/), [VS Code](https://code.visualstudio.com/)

### Build & Run

```bash
git clone https://github.com/youruser/LunarTask.git
cd "Task Automation"

dotnet build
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

Produces a single `LunarTask.exe` that runs on any Windows 10+ machine without the .NET SDK.

### Build the Windows Installer

```powershell
.\installer\build-release.ps1 -Version "1.0.0"
```

Requires [Inno Setup 6](https://jrsoftware.org/isinfo.php) for the installer `.exe`. The portable ZIP is always created regardless.

---

## Settings

Configure Lunar Task through the **Settings** tab:

| Setting | Description | Default |
|---------|-------------|---------|
| Minimize to Tray | Keep running in the system tray when minimized | Off |
| Start Minimized | Launch the app minimized (optionally to tray) | Off |
| Start with Windows | Auto-launch on Windows startup | Off |
| Confirm Before Running Commands | Show a confirmation dialog for "Run Command" steps | On |
| Show Dry Run by Default | Pre-check the dry-run option in the run dialog | Off |
| Max Recent Runs | Number of execution logs to keep | 50 |
| Default Projects Root | Default folder path for new projects | — |

---

## Data Storage

All data is stored locally in `%APPDATA%/LunarTask/`:

```
%APPDATA%/LunarTask/
├── workflows/       # Individual workflow JSON files
├── runs/            # Execution history (timestamped)
└── settings.json    # Application settings
```

Workflows are plain JSON — you can version-control them, copy them between machines, or edit them by hand.

---

## Security

Lunar Task is designed with a security-first approach:

- **No shell concatenation** — All processes use `ProcessStartInfo.ArgumentList`. Arguments are never concatenated into a shell string, preventing injection attacks.
- **Input validation** — Paths are checked for directory traversal (`..`), UNC shares (`\\server\`), and forbidden characters.
- **URL scheme validation** — Only `http://` and `https://` URLs are allowed. No `file://`, `ftp://`, or `javascript:` schemes.
- **Shell metacharacter rejection** — Command arguments cannot contain `;`, `|`, `&`, `` ` ``, or `$`.
- **Confirmation dialogs** — Steps marked as `RequiresConfirmation` or `IsDangerous` require explicit user approval.
- **Dry run mode** — Preview everything before executing.
- **Import isolation** — Imported workflows get new IDs to prevent overwriting existing workflows.
- **No elevated privileges** — Runs as a standard user process.

For a detailed security analysis, see [docs/SECURITY.md](docs/SECURITY.md).

---

## Architecture

```
TaskAutomation.sln
├── src/
│   ├── TaskAutomation.Core/         # Business logic (no UI dependency)
│   │   ├── Models/                   # Workflow, WorkflowStep, WorkflowVariable, etc.
│   │   ├── Steps/                    # 11 step type definitions
│   │   ├── Engine/                   # WorkflowEngine + IStepExecutor implementations
│   │   ├── Services/                 # VariableResolver, WorkflowStore, DependencyChecker,
│   │   │                             #   SequenceRecorder, WorkflowTemplates
│   │   ├── Validation/               # InputValidator (security checks)
│   │   └── Serialization/            # JSON config with .NET 8 polymorphic types
│   │
│   └── TaskAutomation.App/          # WPF application layer
│       ├── ViewModels/               # MVVM ViewModels (CommunityToolkit.Mvvm)
│       ├── Views/                    # XAML views + dialogs
│       ├── Triggers/                 # GlobalHotKeyManager (Win32 P/Invoke)
│       ├── Converters/               # WPF value converters
│       └── Resources/                # Dark theme XAML
│
├── tests/TaskAutomation.Tests/       # xUnit test suite
├── examples/                         # 4 example workflow JSON files
├── docs/                             # ARCHITECTURE.md, SECURITY.md
└── installer/                        # Inno Setup script + build script
```

**Tech Stack:** .NET 8 · WPF · CommunityToolkit.Mvvm · System.Text.Json · Microsoft.Extensions.DependencyInjection · xUnit

For the full architecture guide (including how to add new step types), see [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

---

## Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/my-feature`)
3. Make your changes and add tests
4. Run `dotnet test` to verify everything passes
5. Push and open a Pull Request

---

## License

MIT License — see [LICENSE](LICENSE) for details.
