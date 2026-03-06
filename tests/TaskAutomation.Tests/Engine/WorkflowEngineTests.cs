using TaskAutomation.Core.Engine;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Steps;

namespace TaskAutomation.Tests.Engine;

/// <summary>
/// A fake step executor for testing the workflow engine independent of real I/O.
/// </summary>
internal sealed class FakeStepExecutor : IStepExecutor
{
    private readonly Func<WorkflowStep, string>? _executeResult;
    private readonly Func<WorkflowStep, IReadOnlyList<string>>? _validateResult;
    private readonly bool _throwOnExecute;
    private readonly string? _exceptionMessage;

    public FakeStepExecutor(
        Func<WorkflowStep, string>? executeResult = null,
        Func<WorkflowStep, IReadOnlyList<string>>? validateResult = null,
        bool throwOnExecute = false,
        string? exceptionMessage = null)
    {
        _executeResult = executeResult;
        _validateResult = validateResult;
        _throwOnExecute = throwOnExecute;
        _exceptionMessage = exceptionMessage;
    }

    public bool CanExecute(WorkflowStep step) => step is CreateFolderStep;

    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables)
    {
        return _validateResult?.Invoke(step) ?? [];
    }

    public Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        if (_throwOnExecute)
            throw new InvalidOperationException(_exceptionMessage ?? "Step failed");

        ct.ThrowIfCancellationRequested();

        var result = _executeResult?.Invoke(step) ?? $"Executed: {step.Name}";
        return Task.FromResult(result);
    }
}

public class WorkflowEngineTests
{
    private static Workflow CreateTestWorkflow(params WorkflowStep[] steps) => new()
    {
        Name = "Test",
        Steps = steps.ToList()
    };

    [Fact]
    public async Task RunAsync_CompletesSuccessfully()
    {
        var executor = new FakeStepExecutor();
        var engine = new WorkflowEngine([executor]);
        var wf = CreateTestWorkflow(
            new CreateFolderStep { Name = "Step1", FolderPath = @"C:\test", Order = 0 }
        );

        var run = await engine.RunAsync(wf, new Dictionary<string, string>());

        Assert.Equal(RunStatus.Completed, run.Status);
        Assert.Single(run.StepResults);
        Assert.Equal(StepStatus.Success, run.StepResults[0].Status);
    }

    [Fact]
    public async Task RunAsync_DryRun_PassesFlag()
    {
        bool receivedDryRun = false;
        var executor = new DryRunCheckExecutor(d => receivedDryRun = d);
        var engine = new WorkflowEngine([executor]);
        var wf = CreateTestWorkflow(
            new CreateFolderStep { Name = "Step1", FolderPath = @"C:\test", Order = 0 }
        );

        var run = await engine.RunAsync(wf, new Dictionary<string, string>(), isDryRun: true);

        Assert.True(run.IsDryRun);
        Assert.True(receivedDryRun);
    }

    [Fact]
    public async Task RunAsync_StepFails_StopsWhenContinueOnErrorIsFalse()
    {
        var executor = new FakeStepExecutor(throwOnExecute: true, exceptionMessage: "Boom");
        var engine = new WorkflowEngine([executor]);
        var wf = CreateTestWorkflow(
            new CreateFolderStep { Name = "Fail", FolderPath = @"C:\test", ContinueOnError = false, Order = 0 },
            new CreateFolderStep { Name = "Never", FolderPath = @"C:\test2", Order = 1 }
        );

        var run = await engine.RunAsync(wf, new Dictionary<string, string>());

        Assert.Equal(RunStatus.Failed, run.Status);
        Assert.Single(run.StepResults); // second step was never started
        Assert.Equal(StepStatus.Failed, run.StepResults[0].Status);
        Assert.Equal("Boom", run.StepResults[0].ErrorMessage);
    }

    [Fact]
    public async Task RunAsync_StepFails_ContinuesWhenContinueOnErrorIsTrue()
    {
        var executor = new FakeStepExecutor(throwOnExecute: true, exceptionMessage: "Recoverable");
        var engine = new WorkflowEngine([executor]);
        var wf = CreateTestWorkflow(
            new CreateFolderStep { Name = "Fail", FolderPath = @"C:\test", ContinueOnError = true, Order = 0 },
            new CreateFolderStep { Name = "Second", FolderPath = @"C:\test2", Order = 1 }
        );

        var run = await engine.RunAsync(wf, new Dictionary<string, string>());

        // Both steps attempted, overall still completes (last step also throws but with ContinueOnError not set, hmm)
        // Actually both steps fail since the executor always throws
        Assert.Equal(RunStatus.Failed, run.Status);
        Assert.Equal(2, run.StepResults.Count);
    }

    [Fact]
    public async Task RunAsync_Cancellation_SetsStatus()
    {
        var executor = new SlowExecutor();
        var engine = new WorkflowEngine([executor]);
        var wf = CreateTestWorkflow(
            new CreateFolderStep { Name = "Slow", FolderPath = @"C:\test", Order = 0 }
        );

        // Start run, then cancel via engine
        var runTask = engine.RunAsync(wf, new Dictionary<string, string>());
        
        // The SlowExecutor will wait for a signal; cancel before it completes
        engine.Cancel();
        
        var run = await runTask;
        Assert.Equal(RunStatus.Cancelled, run.Status);
    }

    [Fact]
    public async Task RunAsync_DisabledSteps_AreSkipped()
    {
        var executor = new FakeStepExecutor();
        var engine = new WorkflowEngine([executor]);
        var wf = CreateTestWorkflow(
            new CreateFolderStep { Name = "Enabled", FolderPath = @"C:\test", IsEnabled = true, Order = 0 },
            new CreateFolderStep { Name = "Disabled", FolderPath = @"C:\test2", IsEnabled = false, Order = 1 }
        );

        var run = await engine.RunAsync(wf, new Dictionary<string, string>());

        Assert.Equal(RunStatus.Completed, run.Status);
        Assert.Single(run.StepResults); // disabled step not run
    }

    [Fact]
    public async Task RunAsync_PreventsConcurrentRuns()
    {
        var tcs = new TaskCompletionSource<string>();
        var executor = new BlockingExecutor(tcs.Task);
        var engine = new WorkflowEngine([executor]);
        var wf = CreateTestWorkflow(
            new CreateFolderStep { Name = "Block", FolderPath = @"C:\test", Order = 0 }
        );

        var firstRun = engine.RunAsync(wf, new Dictionary<string, string>());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => engine.RunAsync(wf, new Dictionary<string, string>()));

        tcs.SetResult("done");
        await firstRun;
    }

    [Fact]
    public void ValidateWorkflow_EmptyName_ReturnsError()
    {
        var engine = new WorkflowEngine([]);
        var wf = new Workflow { Name = "", Steps = [new CreateFolderStep { Name = "s", FolderPath = "p" }] };
        var errors = engine.ValidateWorkflow(wf, new Dictionary<string, string>());
        Assert.Contains(errors, e => e.Contains("name"));
    }

    [Fact]
    public void ValidateWorkflow_NoSteps_ReturnsError()
    {
        var engine = new WorkflowEngine([]);
        var wf = new Workflow { Name = "Test", Steps = [] };
        var errors = engine.ValidateWorkflow(wf, new Dictionary<string, string>());
        Assert.Contains(errors, e => e.Contains("step"));
    }

    [Fact]
    public async Task RunAsync_EmitsProgressEvents()
    {
        var executor = new FakeStepExecutor();
        var engine = new WorkflowEngine([executor]);
        var progressEvents = new List<StepProgressEventArgs>();
        engine.StepProgress += (_, e) => progressEvents.Add(e);

        var wf = CreateTestWorkflow(
            new CreateFolderStep { Name = "Step1", FolderPath = @"C:\test", Order = 0 }
        );

        await engine.RunAsync(wf, new Dictionary<string, string>());

        Assert.True(progressEvents.Count >= 2); // at least Running + Success
    }

    [Fact]
    public async Task RunAsync_EmitsLogEvents()
    {
        var executor = new FakeStepExecutor();
        var engine = new WorkflowEngine([executor]);
        var logEvents = new List<WorkflowLogEventArgs>();
        engine.Log += (_, e) => logEvents.Add(e);

        var wf = CreateTestWorkflow(
            new CreateFolderStep { Name = "Step1", FolderPath = @"C:\test", Order = 0 }
        );

        await engine.RunAsync(wf, new Dictionary<string, string>());

        Assert.NotEmpty(logEvents);
        Assert.Contains(logEvents, e => e.Message.Contains("Step1"));
    }
}

/// <summary>
/// Executor that checks if isDryRun flag is passed through.
/// </summary>
internal sealed class DryRunCheckExecutor(Action<bool> callback) : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is CreateFolderStep;
    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables) => [];
    public Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        callback(isDryRun);
        return Task.FromResult("dry run check");
    }
}

/// <summary>
/// Executor that delays to allow cancellation testing.
/// </summary>
internal sealed class SlowExecutor : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is CreateFolderStep;
    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables) => [];
    public async Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        await Task.Delay(5000, ct); // will throw OperationCanceledException when cancelled
        return "should not reach";
    }
}

/// <summary>
/// Executor that blocks until a task completes (for concurrent run tests).
/// </summary>
internal sealed class BlockingExecutor(Task<string> blocker) : IStepExecutor
{
    public bool CanExecute(WorkflowStep step) => step is CreateFolderStep;
    public IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables) => [];
    public async Task<string> ExecuteAsync(WorkflowStep step, IReadOnlyDictionary<string, string> variables, bool isDryRun, CancellationToken ct)
    {
        return await blocker;
    }
}
