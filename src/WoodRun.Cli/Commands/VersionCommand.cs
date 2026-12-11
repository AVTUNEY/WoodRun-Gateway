using WoodRun.Core;

namespace WoodRun.Cli.Commands;

internal sealed class VersionCommand : ICliCommand
{
    public string Name => "version";

    public Task<int> RunAsync(CliArguments arguments, CliOutput output, CancellationToken cancellationToken)
    {
        output.Log(arguments.Flag("all")
            ? $"WoodRun: {ProductVersion.Current}\n.NET: {Environment.Version}"
            : ProductVersion.Current);
        return Task.FromResult(CliOutput.Success);
    }
}
