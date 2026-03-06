using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Initializes a git repo (if not already), adds all files, commits, and sets main branch.
/// </summary>
public sealed class GitInitAndFirstCommitStep : WorkflowStep
{
    public string FolderPath { get; set; } = string.Empty;
    public string CommitMessage { get; set; } = "Initial commit";
    public string BranchName { get; set; } = "main";

    [JsonIgnore]
    public override string StepTypeName => "Git Init & Commit";
    [JsonIgnore]
    public override string IconHint => "🔀";
}
