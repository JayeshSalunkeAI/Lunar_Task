using System.Text.RegularExpressions;

namespace TaskAutomation.Core.Services;

/// <summary>
/// Resolves {VariableName} placeholders in strings using a dictionary of values.
/// </summary>
public static partial class VariableResolver
{
    private static readonly Regex VariablePattern = CreateVariableRegex();

    [GeneratedRegex(@"\{(\w+)\}", RegexOptions.Compiled)]
    private static partial Regex CreateVariableRegex();

    /// <summary>
    /// Replaces all {VariableName} tokens in the input string with values from the dictionary.
    /// Unresolved variables are left as-is.
    /// </summary>
    public static string Resolve(string input, IReadOnlyDictionary<string, string> variables)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        return VariablePattern.Replace(input, match =>
        {
            var name = match.Groups[1].Value;
            return variables.TryGetValue(name, out var value) ? value : match.Value;
        });
    }

    /// <summary>
    /// Resolves variables in a list of strings.
    /// </summary>
    public static List<string> ResolveList(IEnumerable<string> inputs, IReadOnlyDictionary<string, string> variables)
    {
        return inputs.Select(s => Resolve(s, variables)).ToList();
    }

    /// <summary>
    /// Extracts all variable names referenced in the input string.
    /// </summary>
    public static IReadOnlyList<string> ExtractVariableNames(string input)
    {
        if (string.IsNullOrEmpty(input))
            return [];

        return VariablePattern.Matches(input)
            .Select(m => m.Groups[1].Value)
            .Distinct()
            .ToList();
    }
}
