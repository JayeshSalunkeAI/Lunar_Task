using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Engine;

/// <summary>
/// Interface for executing a specific step type.
/// </summary>
public interface IStepExecutor
{
    /// <summary>
    /// Returns true if this executor can handle the given step.
    /// </summary>
    bool CanExecute(WorkflowStep step);

    /// <summary>
    /// Validates the step before execution, returning error messages.
    /// </summary>
    IReadOnlyList<string> Validate(WorkflowStep step, IReadOnlyDictionary<string, string> variables);

    /// <summary>
    /// Executes the step. Returns output/log text.
    /// </summary>
    Task<string> ExecuteAsync(
        WorkflowStep step,
        IReadOnlyDictionary<string, string> variables,
        bool isDryRun,
        CancellationToken cancellationToken);
}
