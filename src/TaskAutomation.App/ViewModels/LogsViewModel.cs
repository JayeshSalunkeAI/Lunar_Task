using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App.ViewModels;

/// <summary>
/// Logs view: shows recent run histories with details.
/// </summary>
public partial class LogsViewModel : ObservableObject
{
    private readonly WorkflowStore _store;

    [ObservableProperty] private WorkflowRun? _selectedRun;
    [ObservableProperty] private bool _isLoading;

    public ObservableCollection<WorkflowRun> Runs { get; } = [];

    public LogsViewModel(WorkflowStore store)
    {
        _store = store;
    }

    public async Task LoadAsync()
    {
        IsLoading = true;
        try
        {
            var runs = await _store.GetRecentRunsAsync(50);
            Runs.Clear();
            foreach (var run in runs)
                Runs.Add(run);
        }
        finally
        {
            IsLoading = false;
        }
    }
}
