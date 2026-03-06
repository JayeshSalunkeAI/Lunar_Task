using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Creates a folder at the specified path. Supports variable substitution.
/// </summary>
public sealed class CreateFolderStep : WorkflowStep
{
    public string FolderPath { get; set; } = string.Empty;
    public bool CreateParents { get; set; } = true;

    [JsonIgnore]
    public override string StepTypeName => "Create Folder";
    [JsonIgnore]
    public override string IconHint => "📁";
}
