using TaskAutomation.Core.Services;

namespace TaskAutomation.Tests.Services;

public class VariableResolverTests
{
    [Fact]
    public void Resolve_ReplacesKnownVariables()
    {
        var vars = new Dictionary<string, string>
        {
            ["ProjectName"] = "MyApp",
            ["RootDir"] = @"C:\Projects"
        };

        var result = VariableResolver.Resolve(@"{RootDir}\{ProjectName}", vars);
        Assert.Equal(@"C:\Projects\MyApp", result);
    }

    [Fact]
    public void Resolve_LeavesUnknownVariablesAsIs()
    {
        var vars = new Dictionary<string, string> { ["Known"] = "value" };
        var result = VariableResolver.Resolve("{Known} and {Unknown}", vars);
        Assert.Equal("value and {Unknown}", result);
    }

    [Fact]
    public void Resolve_HandlesEmptyInput()
    {
        var vars = new Dictionary<string, string>();
        Assert.Equal("", VariableResolver.Resolve("", vars));
        Assert.Null(VariableResolver.Resolve(null!, vars));
    }

    [Fact]
    public void Resolve_HandlesNoVariables()
    {
        var vars = new Dictionary<string, string>();
        Assert.Equal("no variables here", VariableResolver.Resolve("no variables here", vars));
    }

    [Fact]
    public void Resolve_MultipleOccurrencesOfSameVariable()
    {
        var vars = new Dictionary<string, string> { ["Name"] = "Test" };
        var result = VariableResolver.Resolve("{Name}-{Name}", vars);
        Assert.Equal("Test-Test", result);
    }

    [Fact]
    public void ResolveList_ResolvesAllItems()
    {
        var vars = new Dictionary<string, string> { ["X"] = "1" };
        var inputs = new[] { "a{X}", "b{X}", "c" };
        var result = VariableResolver.ResolveList(inputs, vars);
        Assert.Equal(["a1", "b1", "c"], result);
    }

    [Fact]
    public void ExtractVariableNames_FindsAllVariables()
    {
        var names = VariableResolver.ExtractVariableNames("{A}_{B}_{A}_{C}");
        Assert.Equal(3, names.Count); // A, B, C (deduplicated)
        Assert.Contains("A", names);
        Assert.Contains("B", names);
        Assert.Contains("C", names);
    }

    [Fact]
    public void ExtractVariableNames_EmptyInput_ReturnsEmpty()
    {
        Assert.Empty(VariableResolver.ExtractVariableNames(""));
        Assert.Empty(VariableResolver.ExtractVariableNames("no vars"));
    }
}
