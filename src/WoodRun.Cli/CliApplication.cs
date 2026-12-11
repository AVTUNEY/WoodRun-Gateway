using WoodRun.Cli.Commands;
using WoodRun.Schema.Plugins;

namespace WoodRun.Cli;

public sealed class CliApplication
{
    private const string Usage = "Usage: woodrun COMMAND [OPTIONS]\n\nThe available commands are:\n check\n config\n migrations\n start\n vault\n version";

    private readonly Dictionary<string, ICliCommand> _commands = new(StringComparer.Ordinal);

    public CliApplication(params IEnumerable<ICliCommand> extraCommands)
        : this(PluginSchemaSet.Empty, extraCommands)
    {
    }

    public CliApplication(PluginSchemaSet plugins, params IEnumerable<ICliCommand> extraCommands)
    {
        ICliCommand[] builtIn = [new VersionCommand(), new CheckCommand(), new ConfigCommand(plugins), new MigrationsCommand(), new VaultCommand()];
        foreach (var command in builtIn.Concat(extraCommands))
        {
            _commands[command.Name] = command;
        }
    }

    public async Task<int> RunAsync(IReadOnlyList<string> args, CliOutput output, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        if (args.Count == 0)
        {
            output.Log(Usage);
            return CliOutput.Success;
        }

        if (!_commands.TryGetValue(args[0], out var command))
        {
            return output.Fail($"No such command: {args[0]}");
        }

        if (CliArguments.Parse([.. args.Skip(1)]) is not { } arguments)
        {
            return output.Fail($"invalid options for '{args[0]}'");
        }

        return await command.RunAsync(arguments, output, cancellationToken);
    }
}
