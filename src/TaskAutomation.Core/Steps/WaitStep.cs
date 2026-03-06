using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Pauses execution for a specified duration. Useful between
/// launching apps to let them initialize.
/// </summary>
public sealed class WaitStep : WorkflowStep
{
    /// <summary>
    /// Duration to wait in milliseconds.
    /// </summary>
    public int DurationMs { get; set; } = 1000;

    [JsonIgnore]
    public override string StepTypeName => "Wait / Delay";
    [JsonIgnore]
    public override string IconHint => "⏱️";
}
