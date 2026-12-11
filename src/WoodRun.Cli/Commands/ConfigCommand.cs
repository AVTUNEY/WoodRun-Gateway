using WoodRun.Schema.Plugins;

namespace WoodRun.Cli.Commands;

internal sealed class ConfigCommand(PluginSchemaSet plugins) : ICliCommand
{
    private const string ParseSubcommand = "parse";

    public string Name => "config";

    public Task<int> RunAsync(CliArguments arguments, CliOutput output, CancellationToken cancellationToken)
    {
        var subcommand = arguments.Positional(0);
        if (subcommand != ParseSubcommand)
        {
            return Task.FromResult(output.Fail($"unknown command '{subcommand}'"));
        }

        var configuration = ConfigurationFiles.Load(arguments.Option("conf"));
        if (!configuration.IsSuccess)
        {
            return Task.FromResult(output.Fail(ConfigurationFiles.Describe(configuration)));
        }

        return Task.FromResult(Parse(arguments.Positional(1), configuration.Configuration, output));
    }

    private int Parse(string? file, WoodRun.Configuration.WoodRunConfiguration? configuration, CliOutput output)
    {
        if (file is null)
        {
            return output.Fail("expected a declarative configuration file; see `woodrun config --help`");
        }

        var path = Path.GetFullPath(file);
        if (!File.Exists(path))
        {
            return output.Fail($"Failed parsing:\nfile not found: {path}");
        }

        var result = DeclarativeLoaders.For(configuration, plugins).ParseString(File.ReadAllText(path), path);
        if (!result.IsValid)
        {
            return output.Fail("Failed parsing:\n" + result.ErrorText);
        }

        output.Log("parse successful");
        return CliOutput.Success;
    }
}
