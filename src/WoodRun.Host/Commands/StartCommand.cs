using WoodRun.Cli;
using WoodRun.Configuration;
using WoodRun.Host.Hosting;

namespace WoodRun.Host.Commands;

internal sealed class StartCommand : ICliCommand
{
    public string Name => "start";

    public async Task<int> RunAsync(CliArguments arguments, CliOutput output, CancellationToken cancellationToken)
    {
        var loaded = ConfigurationFiles.Load(arguments.Option("conf"), ReferenceMode.FailUnresolved);
        if (loaded.Configuration is not { } configuration)
        {
            return output.Fail(ConfigurationFiles.Describe(loaded));
        }

        var created = await GatewayNodeFactory.CreateAsync(configuration, cancellationToken: cancellationToken);
        if (created.Node is not { } node)
        {
            return output.Fail(created.Error!);
        }

        await using var host = await GatewayHost.StartAsync(configuration, node, cancellationToken);
        output.Log("WoodRun started");
        await host.WaitForShutdownAsync(cancellationToken);
        return CliOutput.Success;
    }
}
