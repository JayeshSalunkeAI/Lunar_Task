using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Opens a file with its default associated application (e.g., .docx opens Word,
/// .pdf opens a PDF viewer, .sln opens Visual Studio).
/// </summary>
public sealed class OpenFileStep : WorkflowStep
{
    /// <summary>
    /// Full path to the file to open.
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    [JsonIgnore]
    public override string StepTypeName => "Open File";
    [JsonIgnore]
    public override string IconHint => "📄";
}
