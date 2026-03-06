---
name: Task Automation App
description: Describe what this custom agent does and when to use it.
tools: Read, Grep, Glob, Bash # specify the tools this agent can use. If not set, all enabled tools are allowed.
---
Define what this custom agent does, including its behavior, capabilities, and any specific instructions for its operation.
Below is a single, copy‑paste prompt you can give to Claude Opus. It explains your idea at a high level first, then gives clear build instructions and deliverables, without mentioning anything about “99%”.

***

## Prompt for Claude Opus

You are a senior Windows desktop engineer, system designer, security engineer, UI engineer, QA engineer, and technical writer. I want you to design and implement an open-source Windows app that automates “startup sequences” for different user moods/work modes (coding a new project, opening an existing project, studying, publishing code to GitHub, etc.).

### High-level idea (what the app does)
People repeatedly do the same setup steps when they start working:
- If I’m starting a new coding project: create a project folder, open it in VS Code, open File Explorer at the folder, open Chrome with specific tabs (Perplexity, GitHub, docs), and optionally create a dedicated “Perplexity space” or at minimum open a Perplexity URL relevant to that project.
- If I’m continuing an existing project: open VS Code to that folder, open browser tabs related to that project, open tools needed for that project.
- If I’m in “study mode”: open specific tabs (course/docs), open a notes app, open a playlist link, etc.
- After I make changes: I want an automated sequence that can initialize git (if needed), commit, create a new GitHub repo or use an existing one, and push—triggered from the app with minimal friction.

I want a simple interactive Windows app where a naïve user can:
1) Create a named workflow (a sequence of steps).
2) Save it.
3) Trigger it easily (tray menu + global hotkey + optional desktop shortcut).
4) See what happened (logs), retry failed steps, and edit workflows.

### Product requirements (must-have)
#### Workflows
- Create/edit/delete workflows: name, description, tags, steps, triggers.
- Run workflow manually from the UI.
- Run workflow via triggers: global hotkey + tray menu.
- Import/export workflows as JSON (so users can share templates).
- Variable system: workflow variables like `{ProjectName}`, `{RootFolder}`, `{RepoName}`, `{IsPrivate}` with defaults, and a run-time prompt dialog to fill them. Remember last-used values per workflow.

#### Steps (MVP)
Implement a step system with a clean interface and validation. Include at least these step types:
1) CreateFolderStep: create folder at a path, supports variables.
2) OpenExplorerStep: open File Explorer at a folder path.
3) OpenVSCodeStep: open VS Code at a folder (prefer `code` CLI if available, else locate installation or show a friendly error).
4) OpenUrlsStep: open a list of URLs (option: new window).
5) RunCommandStep (advanced): run a process with arguments and working directory; capture stdout/stderr; show it in logs; support “requires confirmation” and “dangerous” warning.
6) GitInitAndFirstCommitStep: git init (if not already), add, commit, set main branch.
7) GitHubCreateRepoAndPushStep: use GitHub CLI (`gh`) to create a repo and push; support repo name override (default to folder name) and visibility (public/private). Do NOT store GitHub tokens in my app; rely on `gh auth login`.

#### Triggers
- Global hotkey per workflow (RegisterHotKey or equivalent).
- Tray icon: list workflows and run.
- Optional: create a desktop shortcut that runs a workflow via CLI args, like `MyApp.exe --run <workflowId>`.

#### Reliability features
- Execution engine with statuses per step: Pending/Running/Success/Failed/Skipped.
- Cancellation: allow user to cancel a workflow run (best-effort).
- Dry run mode: validate and show the plan without executing.
- Logging: timestamped run log, per-step details, stdout/stderr for command steps.

### Security requirements
- Safe by default: “RunCommandStep” and other potentially risky steps must be opt-in and require explicit user confirmation.
- No “shell string concatenation”: do not build a single command line string with user variables; pass executable + argument list to avoid injection.
- Validate URLs and paths; refuse weird or dangerous inputs by default (and explain why).
- Do not run elevated/admin by default; if a step needs elevation, show a clear message and fail gracefully.
- `--run <workflowId>` must only run a workflow that exists locally; it must not accept arbitrary commands from CLI arguments.
- Optional: If you implement a custom URI protocol handler, keep it disabled by default and validate strictly. (If it’s too risky/complex for MVP, skip it.)

### UX requirements (naïve user)
- On first run: a wizard “Create your first workflow” with templates:
  - New Project Setup
  - Open Existing Project
  - Study Mode
  - Publish to GitHub
- Simple step editor:
  - Left: step list with reorder.
  - Right: step details form.
  - Buttons: Add step, Test run, Save, Export.
- Clear errors with guidance:
  - “Git not found—install Git for Windows”
  - “GitHub CLI not found—install GitHub CLI”
  - “VS Code CLI `code` not found—enable it from VS Code or install”
- Tray icon should be lightweight and not annoying.

### Technical constraints / stack
- Target: Windows 10/11.
- Offline-first, local-only storage.
- Open-source friendly license: MIT.
- No paid dependencies.
- Choose a stack optimized for Windows desktop + installers. Preferred: **C# .NET 8 + WPF** with MVVM (CommunityToolkit.Mvvm OK). If you choose a different stack, justify it clearly.

### Architecture instructions (how to build)
1) Propose a system design:
   - Components: UI, workflow store, runner engine, step plugins, triggers/hotkeys, tray integration, logging subsystem.
   - Data model for workflow/steps/variables/runs.
   - Polymorphic JSON serialization for different step types (type discriminator).
2) Implement the app using MVVM:
   - Views: Home (Run), Workflow list, Workflow editor, Run dialog (variable prompt), Logs view, Settings.
   - ViewModels with commands and observable properties.
3) Implement runner engine:
   - Async step execution with CancellationToken.
   - Step validation before run.
   - Emit events for UI updates (progress, logs).
   - Prevent concurrent runs or provide a queue (choose one, explain).
4) Implement triggers:
   - Register/unregister global hotkeys.
   - Tray icon menu and click behavior.
5) Implement dependency detection:
   - Detect `git`, `gh`, `code` availability.
   - Provide UI messages and links/instructions (don’t auto-download).
6) Implement packaging:
   - Provide steps to build an installer (MSIX or WiX) and also a portable zip build.
7) Add tests:
   - Unit tests for variable substitution, validation, import/export, runner state transitions, safe argument handling.
   - Manual integration test checklist for tray/hotkeys.

### Deliverables (what you must output)
Output everything needed to build and run, in this exact order:

1) Product spec (MVP + roadmap).
2) System design (diagrams described in text are fine).
3) UI/UX spec (screen-by-screen).
4) Full repo layout (tree).
5) Full code for every file (include file paths as headings and full file contents).
6) Build/run instructions for developers.
7) Packaging/release instructions for end users (installer + portable).
8) Testing plan + sample unit tests.
9) Example workflows (JSON exports) matching the scenarios.

### Extra “nice touches” (add if you can without making it complex)
- “Workflow templates gallery” inside the app.
- “Duplicate workflow” button.
- “Pin workflow” to top.
- “Recent runs” list.
- Basic telemetry OFF by default (or skip entirely—privacy first).

Now design and implement the app.

***

If you want, I can tailor that prompt to your exact preferences (WPF vs Tauri/Electron), and to whether you want Chrome-specific behavior (new window vs new profile vs pinned tabs).