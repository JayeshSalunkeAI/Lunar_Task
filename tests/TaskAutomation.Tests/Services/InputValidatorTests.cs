using TaskAutomation.Core.Validation;

namespace TaskAutomation.Tests.Services;

public class InputValidatorTests
{
    // Path validation
    [Fact]
    public void ValidatePath_ValidPath_ReturnsNull()
    {
        Assert.Null(InputValidator.ValidatePath(@"C:\Projects\MyApp"));
    }

    [Fact]
    public void ValidatePath_PathTraversal_ReturnsError()
    {
        var result = InputValidator.ValidatePath(@"C:\Projects\..\secrets");
        Assert.NotNull(result);
        Assert.Contains("..", result);
    }

    [Fact]
    public void ValidatePath_UncPath_ReturnsError()
    {
        var result = InputValidator.ValidatePath(@"\\server\share\file");
        Assert.NotNull(result);
        Assert.Contains("UNC", result);
    }

    [Fact]
    public void ValidatePath_Empty_ReturnsError()
    {
        Assert.NotNull(InputValidator.ValidatePath(""));
        Assert.NotNull(InputValidator.ValidatePath("  "));
    }

    // URL validation
    [Fact]
    public void ValidateUrl_ValidHttps_ReturnsNull()
    {
        Assert.Null(InputValidator.ValidateUrl("https://github.com/user/repo"));
    }

    [Fact]
    public void ValidateUrl_ValidHttp_ReturnsNull()
    {
        Assert.Null(InputValidator.ValidateUrl("http://example.com"));
    }

    [Fact]
    public void ValidateUrl_FtpScheme_ReturnsError()
    {
        Assert.NotNull(InputValidator.ValidateUrl("ftp://files.example.com"));
    }

    [Fact]
    public void ValidateUrl_Empty_ReturnsError()
    {
        Assert.NotNull(InputValidator.ValidateUrl(""));
    }

    [Fact]
    public void ValidateUrl_FileScheme_ReturnsError()
    {
        Assert.NotNull(InputValidator.ValidateUrl("file:///C:/secret.txt"));
    }

    // Executable validation
    [Fact]
    public void ValidateExecutable_Simple_ReturnsNull()
    {
        Assert.Null(InputValidator.ValidateExecutable("git"));
        Assert.Null(InputValidator.ValidateExecutable("code"));
        Assert.Null(InputValidator.ValidateExecutable("dotnet.exe"));
    }

    [Fact]
    public void ValidateExecutable_ShellMetachars_ReturnsError()
    {
        Assert.NotNull(InputValidator.ValidateExecutable("git; rm -rf /"));
        Assert.NotNull(InputValidator.ValidateExecutable("cmd | evil"));
        Assert.NotNull(InputValidator.ValidateExecutable("echo & del"));
        Assert.NotNull(InputValidator.ValidateExecutable("cmd `whoami`"));
        Assert.NotNull(InputValidator.ValidateExecutable("$evil"));
    }

    [Fact]
    public void ValidateExecutable_Empty_ReturnsError()
    {
        Assert.NotNull(InputValidator.ValidateExecutable(""));
    }

    // Argument validation
    [Fact]
    public void ValidateArgument_Safe_ReturnsNull()
    {
        Assert.Null(InputValidator.ValidateArgument("--flag"));
        Assert.Null(InputValidator.ValidateArgument("value"));
        Assert.Null(InputValidator.ValidateArgument("path/to/file.txt"));
    }

    [Fact]
    public void ValidateArgument_ShellMetachars_ReturnsError()
    {
        Assert.NotNull(InputValidator.ValidateArgument("--flag; evil"));
        Assert.NotNull(InputValidator.ValidateArgument("value | pipe"));
    }

    // Repo name validation
    [Fact]
    public void ValidateRepoName_Valid_ReturnsNull()
    {
        Assert.Null(InputValidator.ValidateRepoName("my-project"));
        Assert.Null(InputValidator.ValidateRepoName("my_project.v2"));
        Assert.Null(InputValidator.ValidateRepoName("simple123"));
    }

    [Fact]
    public void ValidateRepoName_Invalid_ReturnsError()
    {
        Assert.NotNull(InputValidator.ValidateRepoName(""));
        Assert.NotNull(InputValidator.ValidateRepoName("has spaces"));
        Assert.NotNull(InputValidator.ValidateRepoName("special@chars!"));
    }

    [Fact]
    public void ValidateRepoName_TooLong_ReturnsError()
    {
        var longName = new string('a', 101);
        Assert.NotNull(InputValidator.ValidateRepoName(longName));
    }
}
