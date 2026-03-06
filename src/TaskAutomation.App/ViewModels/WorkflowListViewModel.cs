using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App.ViewModels;

/// <summary>
/// Workflow list with search, filter, and management actions.
/// </summary>
public partial class WorkflowListViewModel : ObservableObject
{
    private readonly WorkflowStore _store;
    private List<Workflow> _allWorkflows = [];

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private bool _isLoading;

    public ObservableCollection<WorkflowItemViewModel> Workflows { get; } = [];

    public WorkflowListViewModel(WorkflowStore store)
    {
        _store = store;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            _allWorkflows = await _store.GetAllWorkflowsAsync();
            ApplyFilter();
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        Workflows.Clear();
        var filtered = string.IsNullOrWhiteSpace(SearchText)
            ? _allWorkflows
            : _allWorkflows.Where(w =>
                w.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                w.Description.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                w.Tags.Any(t => t.Contains(SearchText, StringComparison.OrdinalIgnoreCase)));

        foreach (var wf in filtered)
            Workflows.Add(new WorkflowItemViewModel(wf));
    }

    [RelayCommand]
    private async Task DeleteWorkflow(string workflowId)
    {
        await _store.DeleteWorkflowAsync(workflowId);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DuplicateWorkflow(string workflowId)
    {
        await _store.DuplicateWorkflowAsync(workflowId);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task TogglePin(string workflowId)
    {
        var wf = await _store.GetWorkflowAsync(workflowId);
        if (wf != null)
        {
            wf.IsPinned = !wf.IsPinned;
            await _store.SaveWorkflowAsync(wf);
            await LoadAsync();
        }
    }

    [RelayCommand]
    private async Task<string?> ExportWorkflow(string workflowId)
    {
        return await _store.ExportWorkflowAsync(workflowId);
    }

    [RelayCommand]
    private async Task ImportWorkflow(string json)
    {
        await _store.ImportWorkflowAsync(json);
        await LoadAsync();
    }
}
