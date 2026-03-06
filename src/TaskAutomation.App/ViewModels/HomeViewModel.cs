using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App.ViewModels;

/// <summary>
/// Home screen: shows pinned/recent workflows and quick actions.
/// </summary>
public partial class HomeViewModel : ObservableObject
{
    private readonly WorkflowStore _store;
    private readonly DependencyChecker _dependencyChecker;

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasWorkflows;

    public ObservableCollection<WorkflowItemViewModel> PinnedWorkflows { get; } = [];
    public ObservableCollection<WorkflowItemViewModel> RecentWorkflows { get; } = [];
    public ObservableCollection<DependencyChecker.DependencyStatus> Dependencies { get; } = [];
    public ObservableCollection<WorkflowRun> RecentRuns { get; } = [];

    public HomeViewModel(WorkflowStore store, DependencyChecker dependencyChecker)
    {
        _store = store;
        _dependencyChecker = dependencyChecker;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var workflows = await _store.GetAllWorkflowsAsync();
            HasWorkflows = workflows.Count > 0;

            PinnedWorkflows.Clear();
            RecentWorkflows.Clear();

            foreach (var wf in workflows.Where(w => w.IsPinned).Take(6))
                PinnedWorkflows.Add(new WorkflowItemViewModel(wf));

            foreach (var wf in workflows.OrderByDescending(w => w.ModifiedAt).Take(10))
                RecentWorkflows.Add(new WorkflowItemViewModel(wf));

            Dependencies.Clear();
            var deps = await _dependencyChecker.CheckAllAsync();
            foreach (var dep in deps) Dependencies.Add(dep);

            RecentRuns.Clear();
            var runs = await _store.GetRecentRunsAsync(5);
            foreach (var run in runs) RecentRuns.Add(run);
        }
        finally
        {
            IsLoading = false;
        }
    }
}

/// <summary>
/// Lightweight wrapper for displaying a workflow in a list.
/// </summary>
public partial class WorkflowItemViewModel : ObservableObject
{
    public Workflow Workflow { get; }
    public string Id => Workflow.Id;
    public string Name => Workflow.Name;
    public string Description => Workflow.Description;
    public bool IsPinned => Workflow.IsPinned;
    public string Tags => string.Join(", ", Workflow.Tags);
    public string StepCount => $"{Workflow.Steps.Count} step{(Workflow.Steps.Count != 1 ? "s" : "")}";
    public string HotKey => Workflow.Trigger.HotKey;
    public DateTime ModifiedAt => Workflow.ModifiedAt;

    public WorkflowItemViewModel(Workflow workflow)
    {
        Workflow = workflow;
    }
}
