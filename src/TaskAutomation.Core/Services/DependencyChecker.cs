using System.Diagnostics;

namespace TaskAutomation.Core.Services;

/// <summary>
/// Detects availability of external tools (git, gh, code).
/// </summary>
public sealed class DependencyChecker
{
    public sealed class DependencyStatus
    {
        public string Name { get; init; } = string.Empty;
        public bool IsAvailable { get; init; }
        public string? Version { get; init; }
        public string? Path { get; init; }
        public string InstallUrl { get; init; } = string.Empty;
        public string InstallInstructions { get; init; } = string.Empty;
    }

    public async Task<DependencyStatus> CheckGitAsync()
    {
        var (found, path, version) = await CheckToolAsync("git", "--version");
        return new DependencyStatus
        {
            Name = "Git",
            IsAvailable = found,
            Version = version,
            Path = path,
            InstallUrl = "https://git-scm.com/download/win",
            InstallInstructions = "Download and install Git for Windows from the URL above."
        };
    }

    public async Task<DependencyStatus> CheckGhAsync()
    {
        var (found, path, version) = await CheckToolAsync("gh", "--version");
        return new DependencyStatus
        {
            Name = "GitHub CLI",
            IsAvailable = found,
            Version = version,
            Path = path,
            InstallUrl = "https://cli.github.com/",
            InstallInstructions = "Install GitHub CLI, then run 'gh auth login' to authenticate."
        };
    }

    public async Task<DependencyStatus> CheckVSCodeAsync()
    {
        // Try code.cmd first (Windows batch wrapper), then code.exe
        var (found, path, version) = await CheckToolAsync("code.cmd", "--version");
        if (!found)
            (found, path, version) = await CheckToolAsync("code.exe", "--version");
        return new DependencyStatus
        {
            Name = "VS Code",
            IsAvailable = found,
            Version = version,
            Path = path,
            InstallUrl = "https://code.visualstudio.com/",
            InstallInstructions = "Install VS Code, then enable 'code' CLI: Command Palette > 'Shell Command: Install code command in PATH'."
        };
    }

    public async Task<List<DependencyStatus>> CheckAllAsync()
    {
        var tasks = new[]
        {
            CheckGitAsync(),
            CheckGhAsync(),
            CheckVSCodeAsync()
        };

        var results = await Task.WhenAll(tasks);
        return [.. results];
    }

    private static async Task<(bool Found, string? Path, string? Version)> CheckToolAsync(string tool, string versionArg)
    {
        try
        {
            // First find the tool
            var wherePsi = new ProcessStartInfo
            {
                FileName = "where",
                Arguments = tool,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var whereProc = Process.Start(wherePsi);
            var wherePath = (await whereProc!.StandardOutput.ReadToEndAsync()).Trim().Split('\n').FirstOrDefault()?.Trim();
            await whereProc.WaitForExitAsync();

            if (whereProc.ExitCode != 0 || string.IsNullOrWhiteSpace(wherePath))
                return (false, null, null);

            // Now get version
            var versionPsi = new ProcessStartInfo
            {
                FileName = tool,
                Arguments = versionArg,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var versionProc = Process.Start(versionPsi);
            var version = (await versionProc!.StandardOutput.ReadToEndAsync()).Trim().Split('\n').FirstOrDefault()?.Trim();
            await versionProc.WaitForExitAsync();

            return (true, wherePath, version);
        }
        catch
        {
            return (false, null, null);
        }
    }
}
