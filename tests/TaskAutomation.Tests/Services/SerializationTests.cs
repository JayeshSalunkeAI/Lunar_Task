using System.Text.Json;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Serialization;
using TaskAutomation.Core.Steps;

namespace TaskAutomation.Tests.Services;

public class SerializationTests
{
    [Fact]
    public void Workflow_RoundTrips_WithPolymorphicSteps()
    {
        var workflow = new Workflow
        {
            Name = "Test Workflow",
            Description = "A test workflow",
            Tags = ["test", "demo"],
            Steps =
            [
                new CreateFolderStep { Name = "Create folder", FolderPath = @"{Root}\test", Order = 0 },
                new OpenVSCodeStep { Name = "Open VS Code", FolderPath = @"{Root}\test", Order = 1 },
                new OpenUrlsStep { Name = "Open URLs", Urls = ["https://example.com"], Order = 2 },
                new RunCommandStep { Name = "Run npm", Executable = "npm", Arguments = ["install"], Order = 3 },
                new GitInitAndFirstCommitStep { Name = "Git init", FolderPath = @"{Root}\test", Order = 4 },
            ],
            Variables =
            [
                new WorkflowVariable { Name = "Root", DefaultValue = @"C:\Projects", PromptAtRuntime = true }
            ]
        };

        var json = JsonSerializer.Serialize(workflow, JsonConfig.Default);
        var deserialized = JsonSerializer.Deserialize<Workflow>(json, JsonConfig.Default)!;

        Assert.Equal(workflow.Name, deserialized.Name);
        Assert.Equal(workflow.Description, deserialized.Description);
        Assert.Equal(workflow.Tags, deserialized.Tags);
        Assert.Equal(workflow.Steps.Count, deserialized.Steps.Count);
        Assert.Equal(workflow.Variables.Count, deserialized.Variables.Count);

        // Verify polymorphic types are preserved
        Assert.IsType<CreateFolderStep>(deserialized.Steps[0]);
        Assert.IsType<OpenVSCodeStep>(deserialized.Steps[1]);
        Assert.IsType<OpenUrlsStep>(deserialized.Steps[2]);
        Assert.IsType<RunCommandStep>(deserialized.Steps[3]);
        Assert.IsType<GitInitAndFirstCommitStep>(deserialized.Steps[4]);

        // Verify step properties preserved
        var createFolder = (CreateFolderStep)deserialized.Steps[0];
        Assert.Equal(@"{Root}\test", createFolder.FolderPath);

        var runCmd = (RunCommandStep)deserialized.Steps[3];
        Assert.Equal("npm", runCmd.Executable);
        Assert.Equal(["install"], runCmd.Arguments);
    }

    [Fact]
    public void WorkflowExport_RoundTrips()
    {
        var export = new WorkflowExport
        {
            Workflow = new Workflow
            {
                Name = "Export Test",
                Steps = [new CreateFolderStep { Name = "create", FolderPath = @"C:\test" }]
            }
        };

        var json = JsonSerializer.Serialize(export, JsonConfig.Default);
        var deserialized = JsonSerializer.Deserialize<WorkflowExport>(json, JsonConfig.Default)!;

        Assert.Equal("1.0", deserialized.ExportVersion);
        Assert.Equal("Export Test", deserialized.Workflow.Name);
        Assert.Single(deserialized.Workflow.Steps);
        Assert.IsType<CreateFolderStep>(deserialized.Workflow.Steps[0]);
    }

    [Fact]
    public void Json_ContainsTypeDiscriminator()
    {
        var step = new CreateFolderStep { Name = "test", FolderPath = @"C:\test" };
        var workflow = new Workflow { Steps = [step] };
        var json = JsonSerializer.Serialize(workflow, JsonConfig.Default);

        Assert.Contains("\"$type\"", json);
        Assert.Contains("\"CreateFolder\"", json);
    }

    [Fact]
    public void Enums_SerializeAsStrings()
    {
        var run = new WorkflowRun
        {
            WorkflowId = "test",
            WorkflowName = "test",
            Status = RunStatus.Completed
        };

        var json = JsonSerializer.Serialize(run, JsonConfig.Default);
        Assert.Contains("\"completed\"", json); // camelCase enum
    }
}
