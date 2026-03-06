using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Services;
using TaskAutomation.Core.Steps;

namespace TaskAutomation.App.ViewModels;

/// <summary>
/// Editor for creating/editing a workflow. Left panel: step list. Right panel: step details.
/// </summary>
public partial class WorkflowEditorViewModel : ObservableObject
{
    private readonly WorkflowStore _store;

    [ObservableProperty] private string _workflowId = string.Empty;
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _tags = string.Empty;
    [ObservableProperty] private string _hotKey = string.Empty;
    [ObservableProperty] private bool _showInTray = true;
    [ObservableProperty] private bool _isPinned;
    [ObservableProperty] private WorkflowStep? _selectedStep;
    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private bool _hasUnsavedChanges;
    [ObservableProperty] private string _validationMessage = string.Empty;

    public ObservableCollection<WorkflowStep> Steps { get; } = [];
    public ObservableCollection<WorkflowVariable> Variables { get; } = [];

    /// <summary>
    /// Available step types for the "Add Step" dropdown.
    /// </summary>
    public IReadOnlyList<StepTypeOption> AvailableStepTypes { get; } =
    [
        new("Open Application", "🚀", typeof(OpenApplicationStep)),
        new("Open File", "📄", typeof(OpenFileStep)),
        new("Open URLs", "🌐", typeof(OpenUrlsStep)),
        new("Open Explorer", "🗂️", typeof(OpenExplorerStep)),
        new("Open VS Code", "💻", typeof(OpenVSCodeStep)),
        new("Run Command", "⚡", typeof(RunCommandStep)),
        new("Wait / Delay", "⏱️", typeof(WaitStep)),
        new("Keyboard Shortcut", "⌨️", typeof(KeyboardShortcutStep)),
        new("Create Folder", "📁", typeof(CreateFolderStep)),
        new("Git Init & Commit", "🔀", typeof(GitInitAndFirstCommitStep)),
        new("GitHub Repo & Push", "🐙", typeof(GitHubCreateRepoAndPushStep))
    ];

    public WorkflowEditorViewModel(WorkflowStore store)
    {
        _store = store;
    }

    public void Load(Workflow? workflow)
    {
        Steps.Clear();
        Variables.Clear();

        if (workflow != null)
        {
            WorkflowId = workflow.Id;
            Name = workflow.Name;
            Description = workflow.Description;
            Tags = string.Join(", ", workflow.Tags);
            HotKey = workflow.Trigger.HotKey;
            ShowInTray = workflow.Trigger.ShowInTray;
            IsPinned = workflow.IsPinned;
            IsEditing = true;

            foreach (var step in workflow.Steps.OrderBy(s => s.Order))
                Steps.Add(step);

            foreach (var variable in workflow.Variables)
                Variables.Add(variable);
        }
        else
        {
            WorkflowId = Guid.NewGuid().ToString("N");
            Name = string.Empty;
            Description = string.Empty;
            Tags = string.Empty;
            HotKey = string.Empty;
            ShowInTray = true;
            IsPinned = false;
            IsEditing = false;
        }

        HasUnsavedChanges = false;
        ValidationMessage = string.Empty;
    }

    [RelayCommand]
    private void AddStep(StepTypeOption option)
    {
        var step = (WorkflowStep)Activator.CreateInstance(option.Type)!;
        step.Name = $"{option.DisplayName} {Steps.Count + 1}";
        step.Order = Steps.Count;
        Steps.Add(step);
        SelectedStep = step;
        HasUnsavedChanges = true;
    }

    /// <summary>
    /// Adds a list of pre-built steps (from recording or snapshot) to this workflow.
    /// </summary>
    public void AddRecordedSteps(IReadOnlyList<WorkflowStep> recordedSteps)
    {
        foreach (var step in recordedSteps)
        {
            step.Order = Steps.Count;
            Steps.Add(step);
        }
        if (recordedSteps.Count > 0)
        {
            SelectedStep = recordedSteps[0];
            HasUnsavedChanges = true;
        }
    }

    [RelayCommand]
    private void RemoveStep(WorkflowStep step)
    {
        Steps.Remove(step);
        ReorderSteps();
        if (SelectedStep == step)
            SelectedStep = Steps.FirstOrDefault();
        HasUnsavedChanges = true;
    }

    [RelayCommand]
    private void MoveStepUp(WorkflowStep step)
    {
        var idx = Steps.IndexOf(step);
        if (idx > 0)
        {
            Steps.Move(idx, idx - 1);
            ReorderSteps();
            HasUnsavedChanges = true;
        }
    }

    [RelayCommand]
    private void MoveStepDown(WorkflowStep step)
    {
        var idx = Steps.IndexOf(step);
        if (idx < Steps.Count - 1)
        {
            Steps.Move(idx, idx + 1);
            ReorderSteps();
            HasUnsavedChanges = true;
        }
    }

    [RelayCommand]
    private void AddVariable()
    {
        var variable = new WorkflowVariable
        {
            Name = $"Variable{Variables.Count + 1}",
            Description = "New variable",
            PromptAtRuntime = true
        };
        Variables.Add(variable);
        HasUnsavedChanges = true;
    }

    [RelayCommand]
    private void RemoveVariable(WorkflowVariable variable)
    {
        Variables.Remove(variable);
        HasUnsavedChanges = true;
    }

    [RelayCommand]
    private async Task Save()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            ValidationMessage = "Workflow name is required.";
            return;
        }

        var workflow = new Workflow
        {
            Id = WorkflowId,
            Name = Name.Trim(),
            Description = Description.Trim(),
            Tags = Tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(),
            IsPinned = IsPinned,
            Steps = [.. Steps],
            Variables = [.. Variables],
            Trigger = new WorkflowTrigger
            {
                HotKey = HotKey.Trim(),
                ShowInTray = ShowInTray
            }
        };

        await _store.SaveWorkflowAsync(workflow);
        HasUnsavedChanges = false;
        IsEditing = true;
        ValidationMessage = "Saved successfully!";
    }

    private void ReorderSteps()
    {
        for (int i = 0; i < Steps.Count; i++)
            Steps[i].Order = i;
    }
}

public sealed record StepTypeOption(string DisplayName, string Icon, Type Type);
