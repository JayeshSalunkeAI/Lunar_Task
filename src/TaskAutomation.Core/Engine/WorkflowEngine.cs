using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Engine;

/// <summary>
/// Event args for step progress updates.
/// </summary>
public sealed class StepProgressEventArgs : EventArgs
{
    public required string StepId { get; init; }
    public required string StepName { get; init; }
    public required StepStatus Status { get; init; }
    public string? Message { get; init; }
    public int StepIndex { get; init; }
    public int TotalSteps { get; init; }
}

/// <summary>
/// Event args for workflow log messages.
/// </summary>
public sealed class WorkflowLogEventArgs : EventArgs
{
    public required DateTime Timestamp { get; init; }
    public required string Message { get; init; }
    public LogLevel Level { get; init; } = LogLevel.Info;
}

public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error
}

/// <summary>
/// The core workflow execution engine. Runs steps sequentially with cancellation support.
/// Only one workflow can run at a time (single-runner model to prevent conflicts).
/// </summary>
public sealed class WorkflowEngine
{
    private readonly IReadOnlyList<IStepExecutor> _executors;
    private CancellationTokenSource? _currentCts;
    private bool _isRunning;

    public event EventHandler<StepProgressEventArgs>? StepProgress;
    public event EventHandler<WorkflowLogEventArgs>? Log;

    public bool IsRunning => _isRunning;

    public WorkflowEngine(IEnumerable<IStepExecutor> executors)
    {
        _executors = executors.ToList();
    }

    /// <summary>
    /// Validates all steps in a workflow without executing them.
    /// </summary>
    public IReadOnlyList<string> ValidateWorkflow(Workflow workflow, IReadOnlyDictionary<string, string> variables)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(workflow.Name))
            errors.Add("Workflow name is required.");

        if (workflow.Steps.Count == 0)
            errors.Add("Workflow must have at least one step.");

        foreach (var step in workflow.Steps.Where(s => s.IsEnabled))
        {
            var executor = _executors.FirstOrDefault(e => e.CanExecute(step));
            if (executor == null)
            {
                errors.Add($"Step '{step.Name}': no executor found for type {step.GetType().Name}.");
                continue;
            }

            var stepErrors = executor.Validate(step, variables);
            foreach (var err in stepErrors)
                errors.Add($"Step '{step.Name}': {err}");
        }

        return errors;
    }

    /// <summary>
    /// Runs a workflow. Returns a WorkflowRun with results for each step.
    /// </summary>
    public async Task<WorkflowRun> RunAsync(
        Workflow workflow,
        IReadOnlyDictionary<string, string> variables,
        bool isDryRun = false)
    {
        if (_isRunning)
            throw new InvalidOperationException("A workflow is already running. Please wait or cancel before starting another.");

        _isRunning = true;
        _currentCts = new CancellationTokenSource();
        var ct = _currentCts.Token;

        var run = new WorkflowRun
        {
            WorkflowId = workflow.Id,
            WorkflowName = workflow.Name,
            IsDryRun = isDryRun,
            Status = RunStatus.Running,
            ResolvedVariables = new Dictionary<string, string>(variables)
        };

        EmitLog(isDryRun ? "Starting DRY RUN..." : $"Starting workflow: {workflow.Name}");

        var enabledSteps = workflow.Steps
            .Where(s => s.IsEnabled)
            .OrderBy(s => s.Order)
            .ToList();

        try
        {
            for (int i = 0; i < enabledSteps.Count; i++)
            {
                ct.ThrowIfCancellationRequested();

                var step = enabledSteps[i];
                var result = new StepResult
                {
                    StepId = step.Id,
                    StepName = step.Name,
                    StepType = step.StepTypeName,
                    Status = StepStatus.Running,
                    StartedAt = DateTime.UtcNow
                };
                run.StepResults.Add(result);

                EmitProgress(step, StepStatus.Running, $"Running step {i + 1}/{enabledSteps.Count}: {step.Name}", i, enabledSteps.Count);
                EmitLog($"[{i + 1}/{enabledSteps.Count}] Executing: {step.Name} ({step.StepTypeName})");

                var executor = _executors.FirstOrDefault(e => e.CanExecute(step));
                if (executor == null)
                {
                    result.Status = StepStatus.Failed;
                    result.ErrorMessage = $"No executor found for step type: {step.GetType().Name}";
                    result.CompletedAt = DateTime.UtcNow;
                    EmitLog($"  ✗ {result.ErrorMessage}", LogLevel.Error);
                    EmitProgress(step, StepStatus.Failed, result.ErrorMessage, i, enabledSteps.Count);

                    if (!step.ContinueOnError)
                    {
                        run.Status = RunStatus.Failed;
                        break;
                    }
                    continue;
                }

                try
                {
                    var output = await executor.ExecuteAsync(step, variables, isDryRun, ct);
                    result.Status = StepStatus.Success;
                    result.Output = output;
                    result.CompletedAt = DateTime.UtcNow;
                    EmitLog($"  ✓ {step.Name} completed ({result.Duration.TotalMilliseconds:F0}ms)");
                    EmitProgress(step, StepStatus.Success, output, i, enabledSteps.Count);
                }
                catch (OperationCanceledException)
                {
                    result.Status = StepStatus.Cancelled;
                    result.CompletedAt = DateTime.UtcNow;
                    EmitLog($"  ⊘ {step.Name} cancelled", LogLevel.Warning);
                    EmitProgress(step, StepStatus.Cancelled, "Cancelled", i, enabledSteps.Count);
                    run.Status = RunStatus.Cancelled;
                    break;
                }
                catch (Exception ex)
                {
                    result.Status = StepStatus.Failed;
                    result.ErrorMessage = ex.Message;
                    result.CompletedAt = DateTime.UtcNow;
                    EmitLog($"  ✗ {step.Name} failed: {ex.Message}", LogLevel.Error);
                    EmitProgress(step, StepStatus.Failed, ex.Message, i, enabledSteps.Count);

                    if (!step.ContinueOnError)
                    {
                        run.Status = RunStatus.Failed;
                        break;
                    }
                }
            }

            if (run.Status == RunStatus.Running)
                run.Status = RunStatus.Completed;
        }
        catch (OperationCanceledException)
        {
            run.Status = RunStatus.Cancelled;
            EmitLog("Workflow cancelled by user.", LogLevel.Warning);
        }
        finally
        {
            run.CompletedAt = DateTime.UtcNow;
            _isRunning = false;
            _currentCts?.Dispose();
            _currentCts = null;
        }

        var durationMs = (run.CompletedAt!.Value - run.StartedAt).TotalMilliseconds;
        EmitLog($"Workflow {run.Status} in {durationMs:F0}ms. " +
                $"({run.StepResults.Count(r => r.Status == StepStatus.Success)} succeeded, " +
                $"{run.StepResults.Count(r => r.Status == StepStatus.Failed)} failed)");

        return run;
    }

    /// <summary>
    /// Cancels the currently running workflow.
    /// </summary>
    public void Cancel()
    {
        _currentCts?.Cancel();
    }

    private void EmitProgress(WorkflowStep step, StepStatus status, string? message, int index, int total)
    {
        StepProgress?.Invoke(this, new StepProgressEventArgs
        {
            StepId = step.Id,
            StepName = step.Name,
            Status = status,
            Message = message,
            StepIndex = index,
            TotalSteps = total
        });
    }

    private void EmitLog(string message, LogLevel level = LogLevel.Info)
    {
        Log?.Invoke(this, new WorkflowLogEventArgs
        {
            Timestamp = DateTime.Now,
            Message = message,
            Level = level
        });
    }
}
