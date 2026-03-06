using System.Diagnostics;
using System.Runtime.InteropServices;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Services;
using TaskAutomation.Core.Steps;
using TaskAutomation.Core.Validation;

namespace TaskAutomation.Core.Engine;

/// <summary>
/// Executor for CreateFolderStep.
/// </summary>
public sealed class CreateFolderExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is CreateFolderStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (CreateFolderStep)step;
        var errors = new List<string>();
        var resolved = VariableResolver.Resolve(s.FolderPath, variables);

        var pathError = InputValidator.ValidatePath(resolved, "Folder path");
        if (pathError != null) errors.Add(pathError);

        return errors;
    }

    public Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (CreateFolderStep)step;
        var path = VariableResolver.Resolve(s.FolderPath, variables);

        if (isDryRun)
            return Task.FromResult($"[DRY RUN] Would create folder: {path}");

        Directory.CreateDirectory(path);
        return Task.FromResult($"Created folder: {path}");
    }
}

/// <summary>
/// Executor for OpenExplorerStep.
/// </summary>
public sealed class OpenExplorerExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is OpenExplorerStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (OpenExplorerStep)step;
        var errors = new List<string>();
        var resolved = VariableResolver.Resolve(s.FolderPath, variables);

        var pathError = InputValidator.ValidatePath(resolved, "Explorer path");
        if (pathError != null) errors.Add(pathError);

        return errors;
    }

    public Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (OpenExplorerStep)step;
        var path = VariableResolver.Resolve(s.FolderPath, variables);

        if (isDryRun)
            return Task.FromResult($"[DRY RUN] Would open Explorer at: {path}");

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = path,
            UseShellExecute = true
        });

        return Task.FromResult($"Opened Explorer at: {path}");
    }
}

/// <summary>
/// Executor for OpenVSCodeStep.
/// </summary>
public sealed class OpenVSCodeExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is OpenVSCodeStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (OpenVSCodeStep)step;
        var errors = new List<string>();
        var resolved = VariableResolver.Resolve(s.FolderPath, variables);

        var pathError = InputValidator.ValidatePath(resolved, "VS Code folder path");
        if (pathError != null) errors.Add(pathError);

        return errors;
    }

    public Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (OpenVSCodeStep)step;
        var path = VariableResolver.Resolve(s.FolderPath, variables);

        if (isDryRun)
            return Task.FromResult($"[DRY RUN] Would open VS Code at: {path}");

        var codeExe = FindVSCode();
        if (codeExe == null)
            throw new InvalidOperationException(
                "VS Code CLI 'code' not found on PATH. " +
                "Install VS Code and ensure 'code' is in your PATH " +
                "(VS Code > Command Palette > 'Shell Command: Install code command in PATH').");

        var args = new List<string>();
        if (s.NewWindow) args.Add("--new-window");
        args.Add(path);

        Process.Start(new ProcessStartInfo
        {
            FileName = codeExe,
            Arguments = string.Join(" ", args.Select(a => a.Contains(' ') ? $"\"{a}\"" : a)),
            UseShellExecute = false,
            CreateNoWindow = true
        });

        return Task.FromResult($"Opened VS Code at: {path}");
    }

    private static string? FindVSCode()
    {
        // Try 'code.cmd' on PATH first (Windows batch wrapper), then 'code.exe'
        foreach (var name in new[] { "code.cmd", "code.exe" })
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "where",
                    Arguments = name,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                };
                using var proc = Process.Start(psi);
                var output = proc?.StandardOutput.ReadToEnd().Trim();
                proc?.WaitForExit();
                if (proc?.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                    return output.Split('\n')[0].Trim();
            }
            catch { /* ignore */ }
        }

        // Common install locations
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var candidates = new[]
        {
            Path.Combine(localAppData, @"Programs\Microsoft VS Code\bin\code.cmd"),
            Path.Combine(localAppData, @"Programs\Microsoft VS Code\Code.exe"),
            @"C:\Program Files\Microsoft VS Code\bin\code.cmd",
            @"C:\Program Files\Microsoft VS Code\Code.exe",
            @"C:\Program Files (x86)\Microsoft VS Code\bin\code.cmd",
            @"C:\Program Files (x86)\Microsoft VS Code\Code.exe"
        };

        return candidates.FirstOrDefault(File.Exists);
    }
}

/// <summary>
/// Executor for OpenUrlsStep.
/// </summary>
public sealed class OpenUrlsExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is OpenUrlsStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (OpenUrlsStep)step;
        var errors = new List<string>();

        for (int i = 0; i < s.Urls.Count; i++)
        {
            var resolved = VariableResolver.Resolve(s.Urls[i], variables);
            var err = InputValidator.ValidateUrl(resolved, $"URL #{i + 1}");
            if (err != null) errors.Add(err);
        }

        if (s.Urls.Count == 0)
            errors.Add("At least one URL is required.");

        return errors;
    }

    public async Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (OpenUrlsStep)step;
        var resolvedUrls = VariableResolver.ResolveList(s.Urls, variables);
        var results = new List<string>();

        foreach (var url in resolvedUrls)
        {
            ct.ThrowIfCancellationRequested();

            if (isDryRun)
            {
                results.Add($"[DRY RUN] Would open: {url}");
                continue;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });

            results.Add($"Opened: {url}");

            if (s.DelayBetweenUrlsMs > 0 && url != resolvedUrls[^1])
                await Task.Delay(s.DelayBetweenUrlsMs, ct);
        }

        return string.Join(Environment.NewLine, results);
    }
}

/// <summary>
/// Executor for RunCommandStep. Uses Process with argument list (no shell concatenation).
/// </summary>
public sealed class RunCommandExecutor : IStepExecutor
{
    /// <summary>
    /// Callback that the UI layer sets to handle confirmation prompts.
    /// Returns true if user confirms execution.
    /// </summary>
    public Func<RunCommandStep, Task<bool>>? ConfirmationCallback { get; set; }

    public bool CanExecute(WorkflowStep step) => step is RunCommandStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (RunCommandStep)step;
        var errors = new List<string>();

        var exeResolved = VariableResolver.Resolve(s.Executable, variables);
        var exeError = InputValidator.ValidateExecutable(exeResolved);
        if (exeError != null) errors.Add(exeError);

        foreach (var arg in s.Arguments)
        {
            var argResolved = VariableResolver.Resolve(arg, variables);
            var argError = InputValidator.ValidateArgument(argResolved);
            if (argError != null) errors.Add(argError);
        }

        if (!string.IsNullOrWhiteSpace(s.WorkingDirectory))
        {
            var wdResolved = VariableResolver.Resolve(s.WorkingDirectory, variables);
            var pathError = InputValidator.ValidatePath(wdResolved, "Working directory");
            if (pathError != null) errors.Add(pathError);
        }

        return errors;
    }

    public async Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (RunCommandStep)step;
        var exe = VariableResolver.Resolve(s.Executable, variables);
        var args = s.Arguments.Select(a => VariableResolver.Resolve(a, variables)).ToList();
        var wd = VariableResolver.Resolve(s.WorkingDirectory, variables);

        var cmdDisplay = $"{exe} {string.Join(" ", args)}";

        if (isDryRun)
            return $"[DRY RUN] Would execute: {cmdDisplay}\n  Working directory: {wd}";

        // Confirmation check
        if (s.RequiresConfirmation && ConfirmationCallback != null)
        {
            var confirmed = await ConfirmationCallback(s);
            if (!confirmed)
                return $"Command execution cancelled by user: {cmdDisplay}";
        }

        var psi = new ProcessStartInfo
        {
            FileName = exe,
            WorkingDirectory = string.IsNullOrWhiteSpace(wd) ? Directory.GetCurrentDirectory() : wd,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        // Add arguments individually (safe, no shell concatenation)
        foreach (var arg in args)
            psi.ArgumentList.Add(arg);

        using var process = new Process { StartInfo = psi };
        process.Start();

        var stdout = await process.StandardOutput.ReadToEndAsync(ct);
        var stderr = await process.StandardError.ReadToEndAsync(ct);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(s.TimeoutSeconds));

        try
        {
            await process.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            process.Kill(true);
            throw new TimeoutException($"Command timed out after {s.TimeoutSeconds}s: {cmdDisplay}");
        }

        var result = $"Command: {cmdDisplay}\nExit code: {process.ExitCode}";
        if (!string.IsNullOrWhiteSpace(stdout))
            result += $"\n--- stdout ---\n{stdout.TrimEnd()}";
        if (!string.IsNullOrWhiteSpace(stderr))
            result += $"\n--- stderr ---\n{stderr.TrimEnd()}";

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Command failed with exit code {process.ExitCode}.\n{result}");

        return result;
    }
}

/// <summary>
/// Executor for GitInitAndFirstCommitStep.
/// </summary>
public sealed class GitInitExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is GitInitAndFirstCommitStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (GitInitAndFirstCommitStep)step;
        var errors = new List<string>();
        var resolved = VariableResolver.Resolve(s.FolderPath, variables);

        var pathError = InputValidator.ValidatePath(resolved, "Git folder path");
        if (pathError != null) errors.Add(pathError);

        if (string.IsNullOrWhiteSpace(s.CommitMessage))
            errors.Add("Commit message cannot be empty.");

        return errors;
    }

    public async Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (GitInitAndFirstCommitStep)step;
        var path = VariableResolver.Resolve(s.FolderPath, variables);
        var commitMsg = VariableResolver.Resolve(s.CommitMessage, variables);

        if (isDryRun)
        {
            return $"[DRY RUN] Would initialize git in: {path}\n" +
                   $"  Branch: {s.BranchName}\n" +
                   $"  Commit message: {commitMsg}";
        }

        var gitPath = FindGit();
        if (gitPath == null)
            throw new InvalidOperationException(
                "Git not found on PATH. Install Git for Windows from https://git-scm.com/download/win");

        var results = new List<string>();

        // git init (if not already)
        if (!Directory.Exists(Path.Combine(path, ".git")))
        {
            results.Add(await RunGit(gitPath, path, ["init"], ct));
            results.Add(await RunGit(gitPath, path, ["branch", "-M", s.BranchName], ct));
        }
        else
        {
            results.Add("Git repository already initialized.");
        }

        // git add .
        results.Add(await RunGit(gitPath, path, ["add", "."], ct));

        // git commit
        results.Add(await RunGit(gitPath, path, ["commit", "-m", commitMsg], ct));

        return string.Join(Environment.NewLine, results);
    }

    private static async Task<string> RunGit(string gitPath, string workDir, string[] args, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = gitPath,
            WorkingDirectory = workDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (var a in args) psi.ArgumentList.Add(a);

        using var proc = Process.Start(psi)!;
        var stdout = await proc.StandardOutput.ReadToEndAsync(ct);
        var stderr = await proc.StandardError.ReadToEndAsync(ct);
        await proc.WaitForExitAsync(ct);

        var cmd = $"git {string.Join(" ", args)}";
        return proc.ExitCode == 0
            ? $"✓ {cmd}\n{stdout.TrimEnd()}"
            : $"✗ {cmd} (exit {proc.ExitCode})\n{stderr.TrimEnd()}";
    }

    private static string? FindGit()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "where",
                Arguments = "git",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            var output = proc?.StandardOutput.ReadToEnd().Trim();
            proc?.WaitForExit();
            if (proc?.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                return output.Split('\n')[0].Trim();
        }
        catch { /* ignore */ }

        var candidates = new[]
        {
            @"C:\Program Files\Git\bin\git.exe",
            @"C:\Program Files (x86)\Git\bin\git.exe"
        };
        return candidates.FirstOrDefault(File.Exists);
    }
}

/// <summary>
/// Executor for GitHubCreateRepoAndPushStep using 'gh' CLI.
/// </summary>
public sealed class GitHubRepoExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is GitHubCreateRepoAndPushStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (GitHubCreateRepoAndPushStep)step;
        var errors = new List<string>();
        var resolved = VariableResolver.Resolve(s.FolderPath, variables);

        var pathError = InputValidator.ValidatePath(resolved, "Repo folder path");
        if (pathError != null) errors.Add(pathError);

        if (!string.IsNullOrWhiteSpace(s.RepoName))
        {
            var repoResolved = VariableResolver.Resolve(s.RepoName, variables);
            var repoError = InputValidator.ValidateRepoName(repoResolved);
            if (repoError != null) errors.Add(repoError);
        }

        return errors;
    }

    public async Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (GitHubCreateRepoAndPushStep)step;
        var path = VariableResolver.Resolve(s.FolderPath, variables);
        var repoName = string.IsNullOrWhiteSpace(s.RepoName)
            ? Path.GetFileName(path)
            : VariableResolver.Resolve(s.RepoName, variables);
        var visibility = s.IsPrivate ? "--private" : "--public";

        if (isDryRun)
        {
            return $"[DRY RUN] Would create GitHub repo '{repoName}' ({(s.IsPrivate ? "private" : "public")})\n" +
                   $"  From: {path}\n" +
                   $"  Remote: {s.RemoteName}";
        }

        var ghPath = FindGh();
        if (ghPath == null)
            throw new InvalidOperationException(
                "GitHub CLI 'gh' not found on PATH. " +
                "Install from https://cli.github.com/ and run 'gh auth login'.");

        var results = new List<string>();

        // Check if gh is authenticated
        results.Add(await RunGh(ghPath, path, ["auth", "status"], ct));

        // Create repo
        results.Add(await RunGh(ghPath, path, ["repo", "create", repoName, visibility, "--source", path, "--remote", s.RemoteName, "--push"], ct));

        return string.Join(Environment.NewLine, results);
    }

    private static async Task<string> RunGh(string ghPath, string workDir, string[] args, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = ghPath,
            WorkingDirectory = workDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (var a in args) psi.ArgumentList.Add(a);

        using var proc = Process.Start(psi)!;
        var stdout = await proc.StandardOutput.ReadToEndAsync(ct);
        var stderr = await proc.StandardError.ReadToEndAsync(ct);
        await proc.WaitForExitAsync(ct);

        var cmd = $"gh {string.Join(" ", args)}";
        if (proc.ExitCode != 0)
            throw new InvalidOperationException($"'{cmd}' failed (exit {proc.ExitCode}):\n{stderr.TrimEnd()}");

        return $"✓ {cmd}\n{stdout.TrimEnd()}";
    }

    private static string? FindGh()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "where",
                Arguments = "gh",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            var output = proc?.StandardOutput.ReadToEnd().Trim();
            proc?.WaitForExit();
            if (proc?.ExitCode == 0 && !string.IsNullOrWhiteSpace(output))
                return output.Split('\n')[0].Trim();
        }
        catch { /* ignore */ }

        return null;
    }
}

// ==========================================================================
// New step executors for recording / extended automation
// ==========================================================================

/// <summary>
/// Executor for OpenApplicationStep. Launches any installed application.
/// </summary>
public sealed class OpenApplicationExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is OpenApplicationStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (OpenApplicationStep)step;
        var errors = new List<string>();

        var resolved = VariableResolver.Resolve(s.ApplicationPath, variables);
        if (string.IsNullOrWhiteSpace(resolved))
            errors.Add("Application path cannot be empty.");

        return errors;
    }

    public async Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (OpenApplicationStep)step;
        var appPath = VariableResolver.Resolve(s.ApplicationPath, variables);
        var args = s.Arguments.Select(a => VariableResolver.Resolve(a, variables)).ToList();
        var wd = VariableResolver.Resolve(s.WorkingDirectory, variables);

        if (isDryRun)
            return $"[DRY RUN] Would launch: {appPath} {string.Join(" ", args)}";

        var psi = new ProcessStartInfo
        {
            FileName = appPath,
            UseShellExecute = true
        };

        if (args.Count > 0)
            psi.Arguments = string.Join(" ", args.Select(a => a.Contains(' ') ? $"\"{a}\"" : a));

        if (!string.IsNullOrWhiteSpace(wd))
            psi.WorkingDirectory = wd;

        switch (s.WindowStyle.ToLowerInvariant())
        {
            case "minimized": psi.WindowStyle = ProcessWindowStyle.Minimized; break;
            case "maximized": psi.WindowStyle = ProcessWindowStyle.Maximized; break;
            default: psi.WindowStyle = ProcessWindowStyle.Normal; break;
        }

        var proc = Process.Start(psi);

        if (s.WaitForStart && proc != null)
        {
            // Wait up to 10 seconds for the main window to appear
            await Task.Run(() =>
            {
                try { proc.WaitForInputIdle(10_000); }
                catch { /* not all processes support this */ }
            }, ct);
        }

        return $"Launched: {appPath}";
    }
}

/// <summary>
/// Executor for WaitStep. Pauses execution for a specified duration.
/// </summary>
public sealed class WaitExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is WaitStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (WaitStep)step;
        return s.DurationMs < 0
            ? new List<string> { "Wait duration cannot be negative." }
            : Array.Empty<string>();
    }

    public async Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (WaitStep)step;

        if (isDryRun)
            return $"[DRY RUN] Would wait {s.DurationMs}ms";

        await Task.Delay(s.DurationMs, ct);
        return $"Waited {s.DurationMs}ms";
    }
}

/// <summary>
/// Executor for OpenFileStep. Opens a file with its default application.
/// </summary>
public sealed class OpenFileExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is OpenFileStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (OpenFileStep)step;
        var errors = new List<string>();
        var resolved = VariableResolver.Resolve(s.FilePath, variables);

        if (string.IsNullOrWhiteSpace(resolved))
            errors.Add("File path cannot be empty.");
        else
        {
            var pathError = InputValidator.ValidatePath(resolved, "File path");
            if (pathError != null) errors.Add(pathError);
        }

        return errors;
    }

    public Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (OpenFileStep)step;
        var path = VariableResolver.Resolve(s.FilePath, variables);

        if (isDryRun)
            return Task.FromResult($"[DRY RUN] Would open file: {path}");

        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });

        return Task.FromResult($"Opened file: {path}");
    }
}

/// <summary>
/// Executor for KeyboardShortcutStep. Sends keyboard shortcuts via Win32 SendInput.
/// </summary>
public sealed class KeyboardShortcutExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is KeyboardShortcutStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        var s = (KeyboardShortcutStep)step;
        return string.IsNullOrWhiteSpace(s.KeyCombination)
            ? new List<string> { "Key combination cannot be empty." }
            : Array.Empty<string>();
    }

    public async Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        var s = (KeyboardShortcutStep)step;
        var combo = VariableResolver.Resolve(s.KeyCombination, variables);

        if (isDryRun)
            return $"[DRY RUN] Would send keyboard shortcut: {combo}";

        // Activate target window if specified
        if (!string.IsNullOrWhiteSpace(s.TargetWindowTitle))
        {
            var hwnd = FindWindowByTitle(s.TargetWindowTitle);
            if (hwnd != IntPtr.Zero)
            {
                SetForegroundWindow(hwnd);
                await Task.Delay(s.DelayBeforeSendMs, ct);
            }
        }
        else if (s.DelayBeforeSendMs > 0)
        {
            await Task.Delay(s.DelayBeforeSendMs, ct);
        }

        SendKeyCombo(combo);
        return $"Sent keyboard shortcut: {combo}";
    }

    private static void SendKeyCombo(string combo)
    {
        var parts = combo.Split('+').Select(p => p.Trim().ToLowerInvariant()).ToArray();
        var inputs = new List<NativeMethods.INPUT>();

        // Key down (modifiers first)
        foreach (var part in parts)
        {
            var vk = MapKeyName(part);
            if (vk != 0)
                inputs.Add(NativeMethods.CreateKeyInput(vk, false));
        }

        // Key up (reverse order)
        foreach (var part in parts.Reverse())
        {
            var vk = MapKeyName(part);
            if (vk != 0)
                inputs.Add(NativeMethods.CreateKeyInput(vk, true));
        }

        if (inputs.Count > 0)
            NativeMethods.SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<NativeMethods.INPUT>());
    }

    private static ushort MapKeyName(string name) => name switch
    {
        "ctrl" or "control" => 0x11,   // VK_CONTROL
        "alt" => 0x12,                  // VK_MENU
        "shift" => 0x10,               // VK_SHIFT
        "win" or "windows" => 0x5B,    // VK_LWIN
        "tab" => 0x09,
        "enter" or "return" => 0x0D,
        "esc" or "escape" => 0x1B,
        "space" => 0x20,
        "backspace" or "back" => 0x08,
        "delete" or "del" => 0x2E,
        "home" => 0x24,
        "end" => 0x23,
        "pageup" or "pgup" => 0x21,
        "pagedown" or "pgdn" => 0x22,
        "up" => 0x26,
        "down" => 0x28,
        "left" => 0x25,
        "right" => 0x27,
        "f1" => 0x70, "f2" => 0x71, "f3" => 0x72, "f4" => 0x73,
        "f5" => 0x74, "f6" => 0x75, "f7" => 0x76, "f8" => 0x77,
        "f9" => 0x78, "f10" => 0x79, "f11" => 0x7A, "f12" => 0x7B,
        "a" => 0x41, "b" => 0x42, "c" => 0x43, "d" => 0x44,
        "e" => 0x45, "f" => 0x46, "g" => 0x47, "h" => 0x48,
        "i" => 0x49, "j" => 0x4A, "k" => 0x4B, "l" => 0x4C,
        "m" => 0x4D, "n" => 0x4E, "o" => 0x4F, "p" => 0x50,
        "q" => 0x51, "r" => 0x52, "s" => 0x53, "t" => 0x54,
        "u" => 0x55, "v" => 0x56, "w" => 0x57, "x" => 0x58,
        "y" => 0x59, "z" => 0x5A,
        "0" => 0x30, "1" => 0x31, "2" => 0x32, "3" => 0x33,
        "4" => 0x34, "5" => 0x35, "6" => 0x36, "7" => 0x37,
        "8" => 0x38, "9" => 0x39,
        _ => 0
    };

    private static IntPtr FindWindowByTitle(string titleSubstring)
    {
        IntPtr found = IntPtr.Zero;
        NativeMethods.EnumWindows((hwnd, _) =>
        {
            var sb = new System.Text.StringBuilder(256);
            NativeMethods.GetWindowText(hwnd, sb, sb.Capacity);
            if (sb.ToString().Contains(titleSubstring, StringComparison.OrdinalIgnoreCase))
            {
                found = hwnd;
                return false; // stop enumeration
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);
}

/// <summary>
/// Native P/Invoke declarations for keyboard simulation and window enumeration.
/// </summary>
internal static class NativeMethods
{
    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT
    {
        public uint Type;
        public INPUTUNION Union;
    }

    [StructLayout(LayoutKind.Explicit)]
    public struct INPUTUNION
    {
        [FieldOffset(0)] public KEYBDINPUT Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct KEYBDINPUT
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    public static INPUT CreateKeyInput(ushort vk, bool keyUp)
    {
        return new INPUT
        {
            Type = 1, // INPUT_KEYBOARD
            Union = new INPUTUNION
            {
                Keyboard = new KEYBDINPUT
                {
                    VirtualKey = vk,
                    Flags = keyUp ? 2u : 0u // KEYEVENTF_KEYUP = 2
                }
            }
        };
    }
}
