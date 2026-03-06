using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Runs an external process with arguments. Captures stdout/stderr.
/// Security: does NOT use shell string concatenation; passes executable + arg list.
/// </summary>
public sealed class RunCommandStep : WorkflowStep
{
    public string Executable { get; set; } = string.Empty;
    public List<string> Arguments { get; set; } = [];
    public string WorkingDirectory { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 60;
    public bool RequiresConfirmation { get; set; } = true;
    public bool IsDangerous { get; set; }
    public bool CaptureOutput { get; set; } = true;

    [JsonIgnore]
    public override string StepTypeName => "Run Command";
    [JsonIgnore]
    public override string IconHint => "⚡";
}
