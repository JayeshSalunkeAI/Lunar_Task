namespace TaskAutomation.Core.Models;

/// <summary>
/// Application-level settings stored locally.
/// </summary>
public sealed class AppSettings
{
    public bool MinimizeToTray { get; set; }
    public bool StartMinimized { get; set; }
    public bool StartWithWindows { get; set; }
    public bool ConfirmBeforeRunningCommands { get; set; } = true;
    public bool ShowDryRunByDefault { get; set; }
    public int MaxRecentRuns { get; set; } = 50;
    public string DefaultProjectsRoot { get; set; } = string.Empty;
}
