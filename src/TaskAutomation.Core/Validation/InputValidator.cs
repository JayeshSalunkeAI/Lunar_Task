using System.Text.RegularExpressions;

namespace TaskAutomation.Core.Validation;

/// <summary>
/// Validates paths and URLs to prevent injection and unsafe inputs.
/// </summary>
public static partial class InputValidator
{
    // Forbidden path characters beyond what Windows already blocks
    private static readonly char[] ForbiddenPathChars = [.. Path.GetInvalidPathChars(), '|', '<', '>'];

    [GeneratedRegex(@"^https?://[^\s]+$", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SafeUrlRegex();

    [GeneratedRegex(@"[;&|`$]", RegexOptions.Compiled)]
    private static partial Regex ShellMetacharRegex();

    /// <summary>
    /// Validates a folder/file path, returning an error message if invalid.
    /// </summary>
    public static string? ValidatePath(string path, string fieldName = "Path")
    {
        if (string.IsNullOrWhiteSpace(path))
            return $"{fieldName} cannot be empty.";

        // Check for path traversal attempts
        if (path.Contains(".."))
            return $"{fieldName} must not contain '..' (path traversal is not allowed).";

        // Check for UNC paths pointing to remote shares (allow local only)
        if (path.StartsWith(@"\\") && !path.StartsWith(@"\\?\"))
            return $"{fieldName} must not be a UNC network path (local paths only).";

        // Check for forbidden characters
        foreach (var c in path)
        {
            if (ForbiddenPathChars.Contains(c))
                return $"{fieldName} contains an invalid character: '{c}'.";
        }

        return null; // Valid
    }

    /// <summary>
    /// Validates a URL, allowing only http/https schemes.
    /// </summary>
    public static string? ValidateUrl(string url, string fieldName = "URL")
    {
        if (string.IsNullOrWhiteSpace(url))
            return $"{fieldName} cannot be empty.";

        if (!SafeUrlRegex().IsMatch(url))
            return $"{fieldName} must be a valid http or https URL.";

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return $"{fieldName} is not a valid URL format.";

        if (uri.Scheme != "http" && uri.Scheme != "https")
            return $"{fieldName} must use http or https scheme.";

        return null;
    }

    /// <summary>
    /// Validates an executable name/path. Refuses strings with shell metacharacters.
    /// </summary>
    public static string? ValidateExecutable(string executable, string fieldName = "Executable")
    {
        if (string.IsNullOrWhiteSpace(executable))
            return $"{fieldName} cannot be empty.";

        if (ShellMetacharRegex().IsMatch(executable))
            return $"{fieldName} contains shell metacharacters which are not allowed for safety.";

        return null;
    }

    /// <summary>
    /// Validates a single command argument. Refuses shell metacharacters.
    /// </summary>
    public static string? ValidateArgument(string argument, string fieldName = "Argument")
    {
        if (ShellMetacharRegex().IsMatch(argument))
            return $"{fieldName} contains shell metacharacters which are not allowed for safety.";

        return null;
    }

    /// <summary>
    /// Validates a repository name (alphanumeric, hyphens, underscores, dots).
    /// </summary>
    public static string? ValidateRepoName(string name, string fieldName = "Repository name")
    {
        if (string.IsNullOrWhiteSpace(name))
            return $"{fieldName} cannot be empty.";

        if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"^[\w\-\.]+$"))
            return $"{fieldName} can only contain letters, numbers, hyphens, underscores, and dots.";

        if (name.Length > 100)
            return $"{fieldName} must be 100 characters or fewer.";

        return null;
    }
}
