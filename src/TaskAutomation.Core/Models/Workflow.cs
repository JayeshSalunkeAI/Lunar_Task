namespace TaskAutomation.Core.Models;

/// <summary>
/// Represents a complete automation workflow with its steps, variables, and metadata.
/// </summary>
public sealed class Workflow
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public List<WorkflowStep> Steps { get; set; } = [];
    public List<WorkflowVariable> Variables { get; set; } = [];
    public WorkflowTrigger Trigger { get; set; } = new();
    public bool IsPinned { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ModifiedAt { get; set; } = DateTime.UtcNow;
    public string? TemplateId { get; set; }
}

/// <summary>
/// Trigger configuration for a workflow.
/// </summary>
public sealed class WorkflowTrigger
{
    /// <summary>
    /// Global hotkey string, e.g. "Ctrl+Alt+1". Empty means no hotkey.
    /// </summary>
    public string HotKey { get; set; } = string.Empty;

    /// <summary>
    /// Whether to show this workflow in the tray context menu.
    /// </summary>
    public bool ShowInTray { get; set; } = true;
}
