using System.Globalization;
using Npgsql;
using WoodRun.Configuration;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Migrations;

namespace WoodRun.Cli.Commands;

internal sealed class MigrationsCommand : ICliCommand
{
    private const int NeedsBootstrapExitCode = 3;
    private const int PendingExitCode = 4;
    private const int NewMigrationsExitCode = 5;
    private const double MillisecondsPerSecond = 1000;

    public string Name => "migrations";

    public async Task<int> RunAsync(CliArguments arguments, CliOutput output, CancellationToken cancellationToken)
    {
        var configuration = ConfigurationFiles.Load(arguments.Option("conf"), ReferenceMode.MarkUnresolved);
        if (!configuration.IsSuccess || configuration.Configuration is not { } loaded)
        {
            return output.Fail(ConfigurationFiles.Describe(configuration));
        }

        var log = arguments.Flag("quiet") ? static _ => { } : (Action<string>)output.Log;
        var timeout = Seconds(arguments.Option("db_timeout")) * MillisecondsPerSecond;
        try
        {
            await using var connector = await PostgresConnector.ConnectAsync(PostgresOptionsFactory.From(loaded.Database.Postgres, timeout), cancellationToken);
            var runner = new MigrationRunner(connector, MigrationCatalog.For(loaded.LoadedPlugins), TimeProvider.System, log);
            return await RunAsync(arguments, runner, output, log, cancellationToken);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            return output.Fail(MigrationMessages.StrategyPrefix + exception.Message);
        }
    }

    private static async Task<int> RunAsync(CliArguments arguments, MigrationRunner runner, CliOutput output, Action<string> log, CancellationToken cancellationToken)
    {
        var lockTtl = Seconds(arguments.Option("lock_timeout"));
        switch (arguments.Positional(0))
        {
            case "list":
                return MigrationsListing.Print(await runner.StateAsync(cancellationToken), log);
            case "status":
                output.Log(MigrationsListing.Json(await runner.StateAsync(cancellationToken)));
                return CliOutput.Success;
            case "bootstrap":
                if (arguments.Flag("force"))
                {
                    await runner.ResetAsync(lockTtl, cancellationToken);
                }

                return Finish(await runner.BootstrapAsync(lockTtl, cancellationToken), output);
            case "up":
                return Finish(await runner.UpAsync(lockTtl, cancellationToken), output);
            case "finish":
                return Finish(await runner.FinishAsync(lockTtl, cancellationToken), output);
            case "reset":
                return await ResetAsync(arguments, runner, output, lockTtl, cancellationToken);
            default:
                return output.Fail($"No such command for migrations: {arguments.Positional(0)}");
        }
    }

    private static async Task<int> ResetAsync(CliArguments arguments, MigrationRunner runner, CliOutput output, double? lockTtl, CancellationToken cancellationToken)
    {
        if (!arguments.Flag("yes"))
        {
            return output.Fail("not a tty: invoke 'reset' non-interactively with the --yes flag");
        }

        return await runner.ResetAsync(lockTtl, cancellationToken) ? CliOutput.Success : CliOutput.Failure;
    }

    private static int Finish(MigrationResult result, CliOutput output) =>
        result.Succeeded ? CliOutput.Success : output.Fail(result.Error!);

    private static double? Seconds(string? value) =>
        value is not null && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ? seconds : null;

    internal static int ExitCodeFor(SchemaState state) =>
        state.NeedsBootstrap ? NeedsBootstrapExitCode
        : state.PendingMigrations is not null ? PendingExitCode
        : state.NewMigrations is not null ? NewMigrationsExitCode
        : CliOutput.Success;
}
