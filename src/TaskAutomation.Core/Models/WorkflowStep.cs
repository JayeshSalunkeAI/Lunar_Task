using System.Text.Json.Serialization;

namespace TaskAutomation.Core.Models;

/// <summary>
/// Base class for all workflow steps. Uses a type discriminator for polymorphic JSON serialization.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(Steps.CreateFolderStep), "CreateFolder")]
[JsonDerivedType(typeof(Steps.OpenExplorerStep), "OpenExplorer")]
[JsonDerivedType(typeof(Steps.OpenVSCodeStep), "OpenVSCode")]
[JsonDerivedType(typeof(Steps.OpenUrlsStep), "OpenUrls")]
[JsonDerivedType(typeof(Steps.RunCommandStep), "RunCommand")]
[JsonDerivedType(typeof(Steps.GitInitAndFirstCommitStep), "GitInitAndFirstCommit")]
[JsonDerivedType(typeof(Steps.GitHubCreateRepoAndPushStep), "GitHubCreateRepoAndPush")]
[JsonDerivedType(typeof(Steps.OpenApplicationStep), "OpenApplication")]
[JsonDerivedType(typeof(Steps.WaitStep), "Wait")]
[JsonDerivedType(typeof(Steps.OpenFileStep), "OpenFile")]
[JsonDerivedType(typeof(Steps.KeyboardShortcutStep), "KeyboardShortcut")]
public abstract class WorkflowStep
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool ContinueOnError { get; set; }
    public int Order { get; set; }

    /// <summary>
    /// Friendly display name for this step type.
    /// </summary>
    [JsonIgnore]
    public abstract string StepTypeName { get; }

    /// <summary>
    /// Icon hint for the UI (e.g., a Material Design icon name or an emoji).
    /// </summary>
    [JsonIgnore]
    public abstract string IconHint { get; }
}
