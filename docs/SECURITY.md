# Security Design

Lunar Task is designed to be safe for naïve users while still being powerful. This document explains the security measures in place.

## Threat Model

Since Lunar Task executes processes and manipulates the file system, the primary threats are:

1. **Command injection** — Malicious input in variables or step config leading to arbitrary command execution
2. **Path traversal** — Accessing files outside intended directories
3. **Data exfiltration** — Opening URLs or connecting to unintended network resources
4. **Imported workflow attacks** — Malicious workflows shared as JSON files

## Mitigations

### 1. No Shell Concatenation

All process execution uses `ProcessStartInfo.ArgumentList`, which passes arguments as discrete items to the process. The shell is never invoked as an intermediary:

```csharp
// CORRECT — what Lunar Task does
var psi = new ProcessStartInfo("git");
psi.ArgumentList.Add("commit");
psi.ArgumentList.Add("-m");
psi.ArgumentList.Add(userMessage); // safe even with special chars

// WRONG — what Lunar Task never does
Process.Start("cmd", $"/c git commit -m \"{userMessage}\""); // injection risk!
```

### 2. Input Validation (`InputValidator`)

All user-provided values are validated before use:

| Validation | Rules |
|-----------|-------|
| **Paths** | No `..` traversal, no UNC network paths (`\\server\`), no forbidden characters |
| **URLs** | Must be `http://` or `https://` only (no `file://`, `ftp://`, `javascript:`) |
| **Executables** | No shell metacharacters: `;`, `&`, `\|`, `` ` ``, `$` |
| **Arguments** | Same shell metacharacter check as executables |
| **Repo names** | Alphanumeric, hyphens, underscores, dots only; max 100 chars |

### 3. Dangerous Command Confirmation

Steps of type `RunCommandStep` can be marked with:
- `RequiresConfirmation = true` — Shows a confirmation dialog before executing
- `IsDangerous = true` — Shows a stronger warning with the exact command

The engine passes a `ConfirmationCallback` to the executor, which the UI layer provides as a dialog.

### 4. Dry Run Mode

Every workflow can be executed in dry-run mode, which passes `isDryRun: true` to each executor. In dry-run mode:
- Folders are not created
- Processes are not started
- No file system changes occur
- The user sees a log of what *would* happen

### 5. Variable Isolation

Variables are resolved via simple string replacement (`{VariableName}`). The resolver:
- Only matches word characters (`\w+`) — no complex expressions
- Leaves unresolved variables as-is (does not execute them)
- Does not support nested or recursive resolution

### 6. Import Safety

When importing a workflow JSON file:
- The file is parsed with `System.Text.Json` (memory-safe, no arbitrary deserialization)
- Polymorphic types are limited to the 7 known step types via `[JsonDerivedType]` — unknown types are rejected
- Imported workflows are assigned new IDs to prevent overwriting existing workflows
- All step properties still go through validation when executed

### 7. No Elevated Privileges

Lunar Task runs as a standard user process. It does not:
- Request administrator privileges
- Modify system-wide settings
- Access other users' data
- Run services or scheduled tasks

## Recommendations for Users

1. **Review imported workflows** before running them — especially `RunCommand` steps
2. **Use dry-run mode** the first time running any workflow
3. **Be cautious with `RunCommand` steps** — review the executable and arguments
4. **Keep executables on PATH** rather than using full paths (reduces path injection surface)
