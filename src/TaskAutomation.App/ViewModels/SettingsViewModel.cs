using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App.ViewModels;

/// <summary>
/// Settings view: app preferences and dependency status.
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly WorkflowStore _store;
    private readonly DependencyChecker _checker;

    [ObservableProperty] private bool _minimizeToTray;
    [ObservableProperty] private bool _startMinimized;
    [ObservableProperty] private bool _startWithWindows;
    [ObservableProperty] private bool _confirmBeforeRunningCommands = true;
    [ObservableProperty] private bool _showDryRunByDefault;
    [ObservableProperty] private string _defaultProjectsRoot = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;

    // Dependency statuses
    [ObservableProperty] private string _gitStatus = "Checking...";
    [ObservableProperty] private string _ghStatus = "Checking...";
    [ObservableProperty] private string _codeStatus = "Checking...";

    public SettingsViewModel(WorkflowStore store, DependencyChecker checker)
    {
        _store = store;
        _checker = checker;
    }

    public async Task LoadAsync()
    {
        var settings = await _store.GetSettingsAsync();
        MinimizeToTray = settings.MinimizeToTray;
        StartMinimized = settings.StartMinimized;
        StartWithWindows = settings.StartWithWindows;
        ConfirmBeforeRunningCommands = settings.ConfirmBeforeRunningCommands;
        ShowDryRunByDefault = settings.ShowDryRunByDefault;
        DefaultProjectsRoot = settings.DefaultProjectsRoot;

        await CheckDependenciesAsync();
    }

    [RelayCommand]
    private async Task Save()
    {
        var settings = new AppSettings
        {
            MinimizeToTray = MinimizeToTray,
            StartMinimized = StartMinimized,
            StartWithWindows = StartWithWindows,
            ConfirmBeforeRunningCommands = ConfirmBeforeRunningCommands,
            ShowDryRunByDefault = ShowDryRunByDefault,
            DefaultProjectsRoot = DefaultProjectsRoot
        };

        await _store.SaveSettingsAsync(settings);
        StatusMessage = "Settings saved!";
    }

    [RelayCommand]
    private async Task CheckDependenciesAsync()
    {
        var deps = await _checker.CheckAllAsync();
        foreach (var dep in deps)
        {
            var status = dep.IsAvailable
                ? $"✅ {dep.Name} {dep.Version}"
                : $"❌ Not found — {dep.InstallInstructions}";

            switch (dep.Name)
            {
                case "Git": GitStatus = status; break;
                case "GitHub CLI": GhStatus = status; break;
                case "VS Code": CodeStatus = status; break;
            }
        }
    }
}
