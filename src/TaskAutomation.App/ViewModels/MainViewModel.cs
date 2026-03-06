using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App.ViewModels;

/// <summary>
/// Main shell ViewModel — manages navigation and the global command bar.
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private readonly WorkflowStore _store;
    private readonly DependencyChecker _dependencyChecker;

    [ObservableProperty] private ObservableObject? _currentView;
    [ObservableProperty] private string _statusMessage = "Ready";
    [ObservableProperty] private bool _isFirstRun;

    public HomeViewModel HomeVM { get; }
    public WorkflowListViewModel WorkflowListVM { get; }
    public SettingsViewModel SettingsVM { get; }
    public LogsViewModel LogsVM { get; }

    public MainViewModel(
        WorkflowStore store,
        DependencyChecker dependencyChecker,
        HomeViewModel homeVm,
        WorkflowListViewModel workflowListVm,
        SettingsViewModel settingsVm,
        LogsViewModel logsVm)
    {
        _store = store;
        _dependencyChecker = dependencyChecker;
        HomeVM = homeVm;
        WorkflowListVM = workflowListVm;
        SettingsVM = settingsVm;
        LogsVM = logsVm;
    }

    public async Task InitializeAsync()
    {
        var workflows = await _store.GetAllWorkflowsAsync();
        IsFirstRun = workflows.Count == 0;

        if (IsFirstRun)
        {
            NavigateToHome();
        }
        else
        {
            NavigateToHome();
        }

        await HomeVM.LoadAsync();
    }

    [RelayCommand]
    private void NavigateToHome()
    {
        CurrentView = HomeVM;
        StatusMessage = "Home";
    }

    [RelayCommand]
    private void NavigateToWorkflows()
    {
        CurrentView = WorkflowListVM;
        StatusMessage = "Workflows";
        _ = WorkflowListVM.LoadAsync();
    }

    [RelayCommand]
    private void NavigateToLogs()
    {
        CurrentView = LogsVM;
        StatusMessage = "Logs";
        _ = LogsVM.LoadAsync();
    }

    [RelayCommand]
    private void NavigateToSettings()
    {
        CurrentView = SettingsVM;
        StatusMessage = "Settings";
        _ = SettingsVM.LoadAsync();
    }

    public void NavigateToEditor(Workflow? workflow = null)
    {
        // Created on-demand so each edit gets a fresh instance
        var editorVm = App.Current?.Services?.GetService(typeof(WorkflowEditorViewModel)) as WorkflowEditorViewModel;
        if (editorVm != null)
        {
            editorVm.Load(workflow);
            CurrentView = editorVm;
            StatusMessage = workflow == null ? "New Workflow" : $"Edit: {workflow.Name}";
        }
    }
}
