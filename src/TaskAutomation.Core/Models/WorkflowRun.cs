namespace TaskAutomation.Core.Models;

/// <summary>
/// Represents the result of a single workflow run.
/// </summary>
public sealed class WorkflowRun
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string WorkflowId { get; set; } = string.Empty;
    public string WorkflowName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public RunStatus Status { get; set; } = RunStatus.Pending;
    public bool IsDryRun { get; set; }
    public List<StepResult> StepResults { get; set; } = [];
    public Dictionary<string, string> ResolvedVariables { get; set; } = new();
}

/// <summary>
/// Result of executing a single step.
/// </summary>
public sealed class StepResult
{
    public string StepId { get; set; } = string.Empty;
    public string StepName { get; set; } = string.Empty;
    public string StepType { get; set; } = string.Empty;
    public StepStatus Status { get; set; } = StepStatus.Pending;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? Output { get; set; }
    public string? ErrorMessage { get; set; }
    public TimeSpan Duration => (CompletedAt ?? DateTime.UtcNow) - (StartedAt ?? DateTime.UtcNow);
}

public enum RunStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Cancelled
}

public enum StepStatus
{
    Pending,
    Running,
    Success,
    Failed,
    Skipped,
    Cancelled
}
