using TaskAutomation.Core.Models;
using TaskAutomation.Core.Steps;

namespace TaskAutomation.Core.Services;

/// <summary>
/// Provides built-in workflow templates for the first-run wizard and template gallery.
/// </summary>
public static class WorkflowTemplates
{
    public static IReadOnlyList<Workflow> GetAll() =>
    [
        NewProjectSetup(),
        OpenExistingProject(),
        StudyMode(),
        PublishToGitHub()
    ];

    public static Workflow NewProjectSetup()
    {
        return new Workflow
        {
            TemplateId = "new-project-setup",
            Name = "New Project Setup",
            Description = "Create a new project folder, open it in VS Code, File Explorer, and browser tabs.",
            Tags = ["coding", "new-project"],
            Variables =
            [
                new WorkflowVariable { Name = "ProjectName", Description = "Name of the new project", PromptAtRuntime = true },
                new WorkflowVariable { Name = "RootFolder", Description = "Root folder for projects", DefaultValue = @"D:\Projects", PromptAtRuntime = true }
            ],
            Steps =
            [
                new CreateFolderStep
                {
                    Name = "Create project folder",
                    FolderPath = @"{RootFolder}\{ProjectName}",
                    Order = 0
                },
                new OpenVSCodeStep
                {
                    Name = "Open in VS Code",
                    FolderPath = @"{RootFolder}\{ProjectName}",
                    NewWindow = true,
                    Order = 1
                },
                new OpenExplorerStep
                {
                    Name = "Open in File Explorer",
                    FolderPath = @"{RootFolder}\{ProjectName}",
                    Order = 2
                },
                new OpenUrlsStep
                {
                    Name = "Open browser tabs",
                    Urls =
                    [
                        "https://www.perplexity.ai/",
                        "https://github.com/",
                        "https://docs.microsoft.com/"
                    ],
                    Order = 3
                }
            ]
        };
    }

    public static Workflow OpenExistingProject()
    {
        return new Workflow
        {
            TemplateId = "open-existing-project",
            Name = "Open Existing Project",
            Description = "Open an existing project in VS Code and related tools.",
            Tags = ["coding", "existing-project"],
            Variables =
            [
                new WorkflowVariable { Name = "ProjectPath", Description = "Full path to the project folder", PromptAtRuntime = true, Type = VariableType.FolderPath }
            ],
            Steps =
            [
                new OpenVSCodeStep
                {
                    Name = "Open in VS Code",
                    FolderPath = "{ProjectPath}",
                    NewWindow = true,
                    Order = 0
                },
                new OpenExplorerStep
                {
                    Name = "Open in File Explorer",
                    FolderPath = "{ProjectPath}",
                    Order = 1
                },
                new OpenUrlsStep
                {
                    Name = "Open project resources",
                    Urls =
                    [
                        "https://github.com/",
                        "https://www.perplexity.ai/"
                    ],
                    Order = 2
                }
            ]
        };
    }

    public static Workflow StudyMode()
    {
        return new Workflow
        {
            TemplateId = "study-mode",
            Name = "Study Mode",
            Description = "Open study resources: course materials, notes, and a focus playlist.",
            Tags = ["study", "learning"],
            Variables =
            [
                new WorkflowVariable { Name = "CourseName", Description = "Name of the course/topic", PromptAtRuntime = true },
                new WorkflowVariable { Name = "CourseUrl", Description = "URL to course material", DefaultValue = "https://learn.microsoft.com/", PromptAtRuntime = true },
                new WorkflowVariable { Name = "NotesFolder", Description = "Path to notes folder", DefaultValue = @"D:\Notes", PromptAtRuntime = true, Type = VariableType.FolderPath }
            ],
            Steps =
            [
                new CreateFolderStep
                {
                    Name = "Create notes folder",
                    FolderPath = @"{NotesFolder}\{CourseName}",
                    Order = 0
                },
                new OpenUrlsStep
                {
                    Name = "Open study resources",
                    Urls =
                    [
                        "{CourseUrl}",
                        "https://www.perplexity.ai/",
                        "https://www.youtube.com/results?search_query=lofi+study+music"
                    ],
                    Order = 1
                },
                new OpenExplorerStep
                {
                    Name = "Open notes folder",
                    FolderPath = @"{NotesFolder}\{CourseName}",
                    Order = 2
                }
            ]
        };
    }

    public static Workflow PublishToGitHub()
    {
        return new Workflow
        {
            TemplateId = "publish-to-github",
            Name = "Publish to GitHub",
            Description = "Initialize git, commit changes, create a GitHub repo, and push.",
            Tags = ["git", "github", "publish"],
            Variables =
            [
                new WorkflowVariable { Name = "ProjectPath", Description = "Path to the project", PromptAtRuntime = true, Type = VariableType.FolderPath },
                new WorkflowVariable { Name = "RepoName", Description = "GitHub repo name (leave empty for folder name)", PromptAtRuntime = true },
                new WorkflowVariable { Name = "IsPrivate", Description = "true or false", DefaultValue = "true", PromptAtRuntime = true }
            ],
            Steps =
            [
                new GitInitAndFirstCommitStep
                {
                    Name = "Initialize Git & commit",
                    FolderPath = "{ProjectPath}",
                    CommitMessage = "Initial commit",
                    BranchName = "main",
                    Order = 0
                },
                new GitHubCreateRepoAndPushStep
                {
                    Name = "Create GitHub repo & push",
                    FolderPath = "{ProjectPath}",
                    RepoName = "{RepoName}",
                    IsPrivate = true,
                    Order = 1
                }
            ]
        };
    }
}
