using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Opens one or more URLs in the default browser.
/// </summary>
public sealed class OpenUrlsStep : WorkflowStep
{
    public List<string> Urls { get; set; } = [];
    public bool OpenInNewWindow { get; set; }
    public int DelayBetweenUrlsMs { get; set; } = 500;

    [JsonIgnore]
    public override string StepTypeName => "Open URLs";
    [JsonIgnore]
    public override string IconHint => "🌐";
}
