using WoodRun.Cli;

namespace WoodRun.Host.Tests;

public sealed class CommandLineTests
{
    [Fact]
    public async Task Version_PrintsProductVersion()
    {
        var (exit, output, _) = await RunAsync("version");

        Assert.Equal(0, exit);
        Assert.Equal(WoodRun.Core.ProductVersion.Current, output.Trim());
    }

    [Fact]
    public async Task UnknownCommand_Fails()
    {
        var (exit, _, error) = await RunAsync("bogus");

        Assert.Equal(1, exit);
        Assert.Equal("Error: No such command: bogus", error.Trim());
    }

    [Fact]
    public async Task ConfigParse_ReportsSuccessAndFailure()
    {
        var directory = Directory.CreateTempSubdirectory("woodrun-cli-tests-").FullName;
        var good = Path.Combine(directory, "good.yml");
        var bad = Path.Combine(directory, "bad.yml");
        await File.WriteAllTextAsync(good, "_format_version: \"3.0\"\nservices:\n- name: a\n  host: a.test\n", TestContext.Current.CancellationToken);
        await File.WriteAllTextAsync(bad, "_format_version: \"3.0\"\nservices:\n- name: a\n", TestContext.Current.CancellationToken);

        var (goodExit, goodOutput, _) = await RunAsync("config", "parse", good);
        var (badExit, _, badError) = await RunAsync("config", "parse", bad);
        Directory.Delete(directory, recursive: true);

        Assert.Equal(0, goodExit);
        Assert.Equal("parse successful", goodOutput.Trim());
        Assert.Equal(1, badExit);
        Assert.StartsWith("Error: Failed parsing:", badError, StringComparison.Ordinal);
    }

    [Fact]
    public void Arguments_ParseOptionsAndFlags()
    {
        var arguments = CliArguments.Parse(["parse", "-c", "woodrun.conf", "--all", "file.yml"]);

        Assert.NotNull(arguments);
        Assert.Equal("woodrun.conf", arguments.Option("conf"));
        Assert.True(arguments.Flag("all"));
        Assert.Equal(["parse", "file.yml"], arguments.Positionals);
    }

    [Theory]
    [InlineData("--unknown")]
    [InlineData("-c")]
    public void Arguments_RejectInvalidOptions(string token) => Assert.Null(CliArguments.Parse([token]));

    private static async Task<(int Exit, string Output, string Error)> RunAsync(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exit = await new CliApplication().RunAsync(args, new CliOutput(output, error), TestContext.Current.CancellationToken);
        return (exit, output.ToString(), error.ToString());
    }
}
