using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Opens Windows File Explorer at the specified folder.
/// </summary>
public sealed class OpenExplorerStep : WorkflowStep
{
    public string FolderPath { get; set; } = string.Empty;

    [JsonIgnore]
    public override string StepTypeName => "Open Explorer";
    [JsonIgnore]
    public override string IconHint => "🗂️";
}
