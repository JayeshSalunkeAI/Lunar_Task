using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TaskAutomation.Core.Engine;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Services;

namespace TaskAutomation.App.ViewModels;

/// <summary>
/// ViewModel for the "Run Workflow" dialog. Shows variable prompts, progress, and results.
/// </summary>
public partial class RunDialogViewModel : ObservableObject
{
    private readonly WorkflowEngine _engine;
    private readonly WorkflowStore _store;

    [ObservableProperty] private Workflow? _workflow;
    [ObservableProperty] private bool _isDryRun;
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private bool _isComplete;
    [ObservableProperty] private RunStatus _finalStatus;
    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _currentStepName = string.Empty;

    public ObservableCollection<VariablePrompt> VariablePrompts { get; } = [];
    public ObservableCollection<StepProgressItem> StepProgressItems { get; } = [];
    public ObservableCollection<string> LogMessages { get; } = [];

    public WorkflowRun? LastRun { get; private set; }

    public RunDialogViewModel(WorkflowEngine engine, WorkflowStore store)
    {
        _engine = engine;
        _store = store;
    }

    public void PrepareForWorkflow(Workflow workflow)
    {
        Workflow = workflow;
        VariablePrompts.Clear();
        StepProgressItems.Clear();
        LogMessages.Clear();
        IsRunning = false;
        IsComplete = false;
        Progress = 0;

        foreach (var v in workflow.Variables.Where(v => v.PromptAtRuntime))
        {
            VariablePrompts.Add(new VariablePrompt
            {
                Name = v.Name,
                Description = v.Description,
                Value = v.EffectiveDefault,
                Type = v.Type
            });
        }

        // Pre-populate non-prompted variables
        foreach (var v in workflow.Variables.Where(v => !v.PromptAtRuntime))
        {
            VariablePrompts.Add(new VariablePrompt
            {
                Name = v.Name,
                Description = v.Description,
                Value = v.EffectiveDefault,
                Type = v.Type,
                IsHidden = true
            });
        }
    }

    [RelayCommand]
    private async Task Run()
    {
        if (Workflow == null) return;

        IsRunning = true;
        IsComplete = false;
        StepProgressItems.Clear();
        LogMessages.Clear();
        Progress = 0;

        // Build variables dictionary from prompts
        var variables = VariablePrompts.ToDictionary(v => v.Name, v => v.Value);

        // Subscribe to engine events
        _engine.StepProgress += OnStepProgress;
        _engine.Log += OnLog;

        try
        {
            // Validate first
            var errors = _engine.ValidateWorkflow(Workflow, variables);
            if (errors.Count > 0)
            {
                foreach (var err in errors)
                    LogMessages.Add($"⚠ Validation: {err}");
                FinalStatus = RunStatus.Failed;
                IsComplete = true;
                return;
            }

            LastRun = await _engine.RunAsync(Workflow, variables, IsDryRun);
            FinalStatus = LastRun.Status;

            // Save variable last-used values
            foreach (var v in Workflow.Variables)
            {
                if (variables.TryGetValue(v.Name, out var used))
                    v.LastUsedValue = used;
            }
            await _store.SaveWorkflowAsync(Workflow);

            // Save run log
            await _store.SaveRunAsync(LastRun);
        }
        catch (Exception ex)
        {
            LogMessages.Add($"❌ Fatal error: {ex.Message}");
            FinalStatus = RunStatus.Failed;
        }
        finally
        {
            _engine.StepProgress -= OnStepProgress;
            _engine.Log -= OnLog;
            IsRunning = false;
            IsComplete = true;
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        _engine.Cancel();
    }

    private void OnStepProgress(object? sender, StepProgressEventArgs e)
    {
        System.Windows.Application.Current?.Dispatcher?.Invoke(() =>
        {
            var existing = StepProgressItems.FirstOrDefault(x => x.StepId == e.StepId);
            if (existing != null)
            {
                existing.Status = e.Status;
                existing.Message = e.Message ?? string.Empty;
            }
            else
            {
                StepProgressItems.Add(new StepProgressItem
                {
                    StepId = e.StepId,
                    StepName = e.StepName,
                    Status = e.Status,
                    Message = e.Message ?? string.Empty
                });
            }

            Progress = e.TotalSteps > 0 ? (double)(e.StepIndex + 1) / e.TotalSteps * 100 : 0;
            CurrentStepName = e.StepName;
        });
    }

    private void OnLog(object? sender, WorkflowLogEventArgs e)
    {
        System.Windows.Application.Current?.Dispatcher?.Invoke(() =>
        {
            LogMessages.Add($"[{e.Timestamp:HH:mm:ss}] {e.Message}");
        });
    }
}

public partial class VariablePrompt : ObservableObject
{
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _value = string.Empty;
    [ObservableProperty] private VariableType _type = VariableType.Text;
    [ObservableProperty] private bool _isHidden;
}

public partial class StepProgressItem : ObservableObject
{
    [ObservableProperty] private string _stepId = string.Empty;
    [ObservableProperty] private string _stepName = string.Empty;
    [ObservableProperty] private StepStatus _status;
    [ObservableProperty] private string _message = string.Empty;

    public string StatusIcon => Status switch
    {
        StepStatus.Pending => "⏳",
        StepStatus.Running => "▶",
        StepStatus.Success => "✅",
        StepStatus.Failed => "❌",
        StepStatus.Skipped => "⏭",
        StepStatus.Cancelled => "⊘",
        _ => "?"
    };
}
