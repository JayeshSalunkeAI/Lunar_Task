using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Opens any application installed on the system. Supports executables,
/// Start Menu shortcuts, UWP/Store apps, and shell-launched programs.
/// </summary>
public sealed class OpenApplicationStep : WorkflowStep
{
    /// <summary>
    /// Path to executable, or a well-known app name (e.g., "notepad", "calc", "msedge").
    /// </summary>
    public string ApplicationPath { get; set; } = string.Empty;

    /// <summary>
    /// Optional command-line arguments.
    /// </summary>
    public List<string> Arguments { get; set; } = [];

    /// <summary>
    /// Optional working directory.
    /// </summary>
    public string WorkingDirectory { get; set; } = string.Empty;

    /// <summary>
    /// Whether to wait for the application to fully start before continuing.
    /// </summary>
    public bool WaitForStart { get; set; }

    /// <summary>
    /// How the window should appear: Normal, Minimized, Maximized.
    /// </summary>
    public string WindowStyle { get; set; } = "Normal";

    [JsonIgnore]
    public override string StepTypeName => "Open Application";
    [JsonIgnore]
    public override string IconHint => "🚀";
}
