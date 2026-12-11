namespace WoodRun.Cli.Commands;

internal sealed class CheckCommand : ICliCommand
{
    private const string DefaultPath = "/etc/woodrun/woodrun.conf";

    public string Name => "check";

    public Task<int> RunAsync(CliArguments arguments, CliOutput output, CancellationToken cancellationToken)
    {
        var path = arguments.Positional(0) ?? DefaultPath;
        var result = ConfigurationFiles.Load(path);
        if (!result.IsSuccess)
        {
            return Task.FromResult(output.Fail(ConfigurationFiles.Describe(result)));
        }

        output.Log($"configuration at {path} is valid");
        return Task.FromResult(CliOutput.Success);
    }
}
