# Architecture

## Overview

Lunar Task follows a clean layered architecture with separation between the Core library (no UI) and the WPF application layer.

```
┌──────────────────────────────────────────────────┐
│                  WPF Application                  │
│  ┌──────────┐ ┌──────────┐ ┌──────────────────┐ │
│  │  Views    │ │ ViewModels│ │  App Services    │ │
│  │  (XAML)   │ │ (MVVM)   │ │ (Hotkeys, Tray)  │ │
│  └──────────┘ └──────────┘ └──────────────────┘ │
│                      │                            │
│              DI Container (MSDI)                  │
└──────────────────────┬───────────────────────────┘
                       │
┌──────────────────────┴───────────────────────────┐
│                  Core Library                     │
│  ┌──────────┐ ┌──────────┐ ┌──────────────────┐ │
│  │  Models   │ │  Engine  │ │   Services       │ │
│  │  Steps    │ │ Executors│ │ Store, Resolver  │ │
│  └──────────┘ └──────────┘ └──────────────────┘ │
│  ┌──────────┐ ┌─────────────────────────────────┐│
│  │Validation│ │      Serialization (JSON)       ││
│  └──────────┘ └─────────────────────────────────┘│
└──────────────────────────────────────────────────┘
```

## Core Library (`TaskAutomation.Core`)

### Models

- **`Workflow`** — Top-level container: name, description, tags, steps, variables, trigger config
- **`WorkflowStep`** — Abstract base class with `[JsonPolymorphic]` for 7 derived types
- **`WorkflowVariable`** — Named variable with default value, type, and prompt-at-runtime flag
- **`WorkflowRun`** — Execution result: step results, status, timing, resolved variables
- **`AppSettings`** — Application configuration (tray behavior, defaults)

### Step Types

All step types inherit from `WorkflowStep` and are registered via `[JsonDerivedType]` for polymorphic serialization:

1. `CreateFolderStep` — Creates directories
2. `OpenExplorerStep` — Opens File Explorer
3. `OpenVSCodeStep` — Launches VS Code
4. `OpenUrlsStep` — Opens browser tabs
5. `RunCommandStep` — Executes a process (security-hardened)
6. `GitInitAndFirstCommitStep` — Git init + add + commit
7. `GitHubCreateRepoAndPushStep` — GitHub CLI repo creation + push

### Engine

The **Strategy Pattern** is used for step execution:

- **`IStepExecutor`** — Interface with `CanExecute`, `Validate`, `ExecuteAsync`
- **7 Executor implementations** — One per step type, in `StepExecutors.cs`
- **`WorkflowEngine`** — Orchestrates sequential execution with:
  - `CancellationToken` propagation
  - Progress events (`StepProgress`)
  - Log events (`Log`)
  - Single-runner model (prevents concurrent executions)
  - Dry run support (passed to each executor)

### Services

- **`VariableResolver`** — Regex-based `{VariableName}` substitution
- **`WorkflowStore`** — File-based CRUD for workflows, runs, and settings in `%APPDATA%`
- **`DependencyChecker`** — Probes for git, gh, code on PATH
- **`WorkflowTemplates`** — 4 built-in workflow templates

### Validation & Security

`InputValidator` provides defense-in-depth:
- Path validation (no `..` traversal, no UNC, no forbidden chars)
- URL validation (http/https only)
- Executable validation (no shell metacharacters)
- Argument validation (no shell metacharacters)
- Repository name validation (alphanumeric + hyphens/underscores/dots)

## WPF Application (`TaskAutomation.App`)

### MVVM Pattern

Uses **CommunityToolkit.Mvvm** source generators:
- `[ObservableProperty]` — Auto-generates property change notifications
- `[RelayCommand]` — Auto-generates `ICommand` wrappers for methods

### ViewModels

| ViewModel | Purpose |
|-----------|---------|
| `MainViewModel` | Navigation shell, manages current view |
| `HomeViewModel` | Dashboard: pinned workflows, recent runs, dependencies |
| `WorkflowListViewModel` | Search/filter, CRUD operations |
| `WorkflowEditorViewModel` | Full workflow editor (steps, variables, metadata) |
| `RunDialogViewModel` | Execution dialog with progress, logs, cancellation |
| `LogsViewModel` | Run history browser |
| `SettingsViewModel` | App configuration |

### Views

| View | Type |
|------|------|
| `HomeView` | UserControl — Welcome screen + quick actions |
| `WorkflowListView` | UserControl — Searchable workflow list |
| `WorkflowEditorView` | UserControl — Split-panel editor |
| `LogsView` | UserControl — Run history with details |
| `SettingsView` | UserControl — Settings form |
| `RunDialog` | Window — Modal execution dialog |
| `TemplateGalleryDialog` | Window — Template chooser |

### System Integration

- **System Tray** — `System.Windows.Forms.NotifyIcon` with context menu of tray-enabled workflows
- **Global Hotkeys** — Win32 `RegisterHotKey`/`UnregisterHotKey` via P/Invoke
- **DI Container** — `Microsoft.Extensions.DependencyInjection` wires all services and VMs

## Data Flow

```
User clicks "Run" → RunDialogViewModel.PrepareForWorkflow(workflow)
    → User fills variables → RunDialogViewModel.Run()
        → WorkflowEngine.RunAsync(workflow, variables, isDryRun)
            → For each enabled step (sorted by Order):
                → Find IStepExecutor via CanExecute()
                → Validate(step, variables)
                → ExecuteAsync(step, variables, isDryRun, ct)
                → Emit StepProgress event → UI updates
                → Emit Log event → UI log panel
            → Return WorkflowRun
        → WorkflowStore.SaveRunAsync(run)
```

## Adding a New Step Type

1. Create a new class inheriting `WorkflowStep` in `Core/Steps/`
2. Add `[JsonDerivedType(typeof(YourStep), "YourStep")]` to `WorkflowStep.cs`
3. Create a new `IStepExecutor` implementation in `Core/Engine/StepExecutors.cs`
4. Register the executor in `App.xaml.cs` DI setup
5. Add a `StepTypeOption` entry in `WorkflowEditorViewModel.AvailableStepTypes`
