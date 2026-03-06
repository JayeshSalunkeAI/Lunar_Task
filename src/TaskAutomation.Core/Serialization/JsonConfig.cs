using System.Text.Json;
using System.Text.Json.Serialization;
using TaskAutomation.Core.Models;

namespace TaskAutomation.Core.Serialization;

/// <summary>
/// JSON serialization settings for the application.
/// Handles polymorphic step types and pretty-printing.
/// </summary>
public static class JsonConfig
{
    public static JsonSerializerOptions Default { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };
        return options;
    }
}

/// <summary>
/// Export/import container for sharing workflows.
/// </summary>
public sealed class WorkflowExport
{
    public string ExportVersion { get; set; } = "1.0";
    public DateTime ExportedAt { get; set; } = DateTime.UtcNow;
    public Workflow Workflow { get; set; } = new();
}
