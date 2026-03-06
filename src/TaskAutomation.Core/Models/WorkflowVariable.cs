namespace TaskAutomation.Core.Models;

/// <summary>
/// A variable that can be used in workflow steps. Variables are resolved at runtime
/// and can be prompted to the user before execution.
/// </summary>
public sealed class WorkflowVariable
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DefaultValue { get; set; } = string.Empty;
    public string? LastUsedValue { get; set; }
    public bool PromptAtRuntime { get; set; } = true;
    public VariableType Type { get; set; } = VariableType.Text;

    /// <summary>
    /// Returns the effective value: last-used if available, otherwise default.
    /// </summary>
    public string EffectiveDefault => LastUsedValue ?? DefaultValue;
}

public enum VariableType
{
    Text,
    FolderPath,
    FilePath,
    Boolean,
    Choice
}
