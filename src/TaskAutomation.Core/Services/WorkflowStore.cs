using System.Text.Json;
using TaskAutomation.Core.Models;
using TaskAutomation.Core.Serialization;

namespace TaskAutomation.Core.Services;

/// <summary>
/// Persists workflows, runs, and settings to the local filesystem.
/// All data is stored in %APPDATA%/LunarTask/.
/// </summary>
public sealed class WorkflowStore
{
    private readonly string _basePath;
    private readonly string _workflowsPath;
    private readonly string _runsPath;
    private readonly string _settingsPath;

    public WorkflowStore(string? basePath = null)
    {
        _basePath = basePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "LunarTask");

        // Migrate from old "TaskAutomation" folder if it exists
        if (basePath == null)
        {
            var legacyPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TaskAutomation");
            if (Directory.Exists(legacyPath) && !Directory.Exists(_basePath))
            {
                try { Directory.Move(legacyPath, _basePath); }
                catch { /* fall through — use new path anyway */ }
            }
        }

        _workflowsPath = Path.Combine(_basePath, "workflows");
        _runsPath = Path.Combine(_basePath, "runs");
        _settingsPath = Path.Combine(_basePath, "settings.json");

        Directory.CreateDirectory(_workflowsPath);
        Directory.CreateDirectory(_runsPath);
    }

    // --- Workflows ---

    public async Task<List<Workflow>> GetAllWorkflowsAsync()
    {
        var workflows = new List<Workflow>();
        var files = Directory.GetFiles(_workflowsPath, "*.json");

        foreach (var file in files)
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var wf = JsonSerializer.Deserialize<Workflow>(json, JsonConfig.Default);
                if (wf != null) workflows.Add(wf);
            }
            catch
            {
                // Skip corrupted files
            }
        }

        return workflows.OrderByDescending(w => w.IsPinned).ThenBy(w => w.Name).ToList();
    }

    public async Task<Workflow?> GetWorkflowAsync(string id)
    {
        var path = GetWorkflowPath(id);
        if (!File.Exists(path)) return null;

        var json = await File.ReadAllTextAsync(path);
        return JsonSerializer.Deserialize<Workflow>(json, JsonConfig.Default);
    }

    public async Task SaveWorkflowAsync(Workflow workflow)
    {
        workflow.ModifiedAt = DateTime.UtcNow;
        var json = JsonSerializer.Serialize(workflow, JsonConfig.Default);
        await File.WriteAllTextAsync(GetWorkflowPath(workflow.Id), json);
    }

    public Task DeleteWorkflowAsync(string id)
    {
        var path = GetWorkflowPath(id);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public async Task<Workflow?> DuplicateWorkflowAsync(string id)
    {
        var original = await GetWorkflowAsync(id);
        if (original == null) return null;

        var clone = JsonSerializer.Deserialize<Workflow>(
            JsonSerializer.Serialize(original, JsonConfig.Default),
            JsonConfig.Default)!;

        clone.Id = Guid.NewGuid().ToString("N");
        clone.Name = $"{original.Name} (Copy)";
        clone.CreatedAt = DateTime.UtcNow;
        clone.ModifiedAt = DateTime.UtcNow;
        clone.Trigger = new WorkflowTrigger(); // Clear triggers on copy

        // Regenerate step IDs
        foreach (var step in clone.Steps)
            step.Id = Guid.NewGuid().ToString("N");

        await SaveWorkflowAsync(clone);
        return clone;
    }

    // --- Import/Export ---

    public async Task<string> ExportWorkflowAsync(string workflowId)
    {
        var workflow = await GetWorkflowAsync(workflowId)
            ?? throw new InvalidOperationException($"Workflow '{workflowId}' not found.");

        var export = new WorkflowExport { Workflow = workflow };
        return JsonSerializer.Serialize(export, JsonConfig.Default);
    }

    public async Task<Workflow> ImportWorkflowAsync(string json)
    {
        var export = JsonSerializer.Deserialize<WorkflowExport>(json, JsonConfig.Default)
            ?? throw new InvalidOperationException("Invalid workflow export format.");

        var workflow = export.Workflow;
        workflow.Id = Guid.NewGuid().ToString("N"); // New ID to avoid conflicts
        workflow.CreatedAt = DateTime.UtcNow;
        workflow.ModifiedAt = DateTime.UtcNow;
        workflow.Trigger = new WorkflowTrigger(); // Clear triggers

        foreach (var step in workflow.Steps)
            step.Id = Guid.NewGuid().ToString("N");

        await SaveWorkflowAsync(workflow);
        return workflow;
    }

    // --- Runs ---

    public async Task SaveRunAsync(WorkflowRun run)
    {
        var json = JsonSerializer.Serialize(run, JsonConfig.Default);
        var fileName = $"{run.StartedAt:yyyyMMdd_HHmmss}_{run.Id}.json";
        await File.WriteAllTextAsync(Path.Combine(_runsPath, fileName), json);
    }

    public async Task<List<WorkflowRun>> GetRecentRunsAsync(int count = 50)
    {
        var runs = new List<WorkflowRun>();
        var files = Directory.GetFiles(_runsPath, "*.json")
            .OrderByDescending(f => f)
            .Take(count);

        foreach (var file in files)
        {
            try
            {
                var json = await File.ReadAllTextAsync(file);
                var run = JsonSerializer.Deserialize<WorkflowRun>(json, JsonConfig.Default);
                if (run != null) runs.Add(run);
            }
            catch { /* Skip corrupted */ }
        }

        return runs;
    }

    // --- Settings ---

    public async Task<AppSettings> GetSettingsAsync()
    {
        if (!File.Exists(_settingsPath))
            return new AppSettings();

        try
        {
            var json = await File.ReadAllTextAsync(_settingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonConfig.Default) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public async Task SaveSettingsAsync(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, JsonConfig.Default);
        await File.WriteAllTextAsync(_settingsPath, json);
    }

    // --- Helpers ---

    private string GetWorkflowPath(string id) => Path.Combine(_workflowsPath, $"{id}.json");
}
