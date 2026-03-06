using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Sends a keyboard shortcut or key sequence to the active window.
/// Uses Windows SendKeys/Input API underneath.
/// </summary>
public sealed class KeyboardShortcutStep : WorkflowStep
{
    /// <summary>
    /// Key combination string, e.g. "Ctrl+Shift+N", "Alt+F4", "Win+D".
    /// </summary>
    public string KeyCombination { get; set; } = string.Empty;

    /// <summary>
    /// Optional: target window title substring to activate before sending keys.
    /// If empty, sends to the currently focused window.
    /// </summary>
    public string TargetWindowTitle { get; set; } = string.Empty;

    /// <summary>
    /// Delay in ms before sending the keys (to let a window activate).
    /// </summary>
    public int DelayBeforeSendMs { get; set; } = 200;

    [JsonIgnore]
    public override string StepTypeName => "Keyboard Shortcut";
    [JsonIgnore]
    public override string IconHint => "⌨️";
}
