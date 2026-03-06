using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Steps;

/// <summary>
/// Creates a GitHub repo using the gh CLI and pushes the local repo.
/// Does NOT store GitHub tokens—relies on 'gh auth login'.
/// </summary>
public sealed class GitHubCreateRepoAndPushStep : WorkflowStep
{
    public string FolderPath { get; set; } = string.Empty;
    public string RepoName { get; set; } = string.Empty; // default: folder name
    public bool IsPrivate { get; set; } = true;
    public string RemoteName { get; set; } = "origin";

    [JsonIgnore]
    public override string StepTypeName => "GitHub Repo & Push";
    [JsonIgnore]
    public override string IconHint => "🐙";
}
