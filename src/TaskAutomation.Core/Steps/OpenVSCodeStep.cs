using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Opens VS Code at the specified folder. Prefers the 'code' CLI if available.
/// </summary>
public sealed class OpenVSCodeStep : WorkflowStep
{
    public string FolderPath { get; set; } = string.Empty;
    public bool NewWindow { get; set; } = true;

    [JsonIgnore]
    public override string StepTypeName => "Open VS Code";
    [JsonIgnore]
    public override string IconHint => "💻";
}
