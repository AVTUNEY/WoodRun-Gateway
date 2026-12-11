namespace WoodRun.Cli;

public interface ICliCommand
{
    string Name { get; }

    Task<int> RunAsync(CliArguments arguments, CliOutput output, CancellationToken cancellationToken);
}
