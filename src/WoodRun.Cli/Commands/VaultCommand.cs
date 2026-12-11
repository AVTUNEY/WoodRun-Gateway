using System.Text.Json.Nodes;
using Npgsql;
using WoodRun.Configuration;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Schema.Vaults;

namespace WoodRun.Cli.Commands;

internal sealed class VaultCommand : ICliCommand
{
    private const string GetCommand = "get";
    private const string MissingReference = "the 'get' command needs a <reference> argument \nwoodrun vault get <reference>";
    private const string PostgresDatabase = "postgres";
    private const string VaultSettingPrefix = "vault_";
    private const string DatabaseErrorPrefix = "[PostgreSQL error] ";
    private const string VaultsSql = "SELECT prefix, name, config::text FROM sm_vaults";

    public string Name => "vault";

    public async Task<int> RunAsync(CliArguments arguments, CliOutput output, CancellationToken cancellationToken)
    {
        if (arguments.Positional(0) != GetCommand)
        {
            return CliOutput.Success;
        }

        if (arguments.Positional(1) is not { } reference)
        {
            return output.Fail(MissingReference);
        }

        var loaded = ConfigurationFiles.Load(arguments.Option("conf"));
        if (loaded.Configuration is not { } configuration)
        {
            return output.Fail(ConfigurationFiles.Describe(loaded));
        }

        reference = VaultReferenceParser.IsReference(reference) ? reference : $"{{vault://{reference}}}";
        var (parsed, parseError) = VaultReferenceParser.Parse(reference);
        if (parsed is null)
        {
            return output.Fail(parseError!);
        }

        var setup = Setup(configuration);
        List<JsonObject> entities;
        try
        {
            entities = setup.Backends.ContainsKey(parsed.Name) ? [] : await VaultEntitiesAsync(configuration, cancellationToken);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            return output.Fail(DatabaseErrorPrefix + exception.Message);
        }

        var resolver = VaultResolver.For(setup, entities);
        var (value, error) = resolver.Resolve(reference);
        if (value is null)
        {
            return output.Fail(error ?? "no value found");
        }

        output.Log(value);
        return CliOutput.Success;
    }

    private static VaultSetup Setup(WoodRunConfiguration configuration)
    {
        var settings = configuration.Values
            .Where(static entry => entry.Key.StartsWith(VaultSettingPrefix, StringComparison.Ordinal) && entry.Value is StringValue)
            .ToDictionary(static entry => entry.Key, static entry => ((StringValue)entry.Value).Value, StringComparer.Ordinal);
        return VaultSetup.ForProcess(configuration.LoadedVaults, settings);
    }

    private static async Task<List<JsonObject>> VaultEntitiesAsync(WoodRunConfiguration configuration, CancellationToken cancellationToken)
    {
        var vaults = new List<JsonObject>();
        if (configuration.Database.Database != PostgresDatabase)
        {
            return vaults;
        }

        await using var connector = await PostgresConnector.ConnectAsync(PostgresOptionsFactory.From(configuration.Database.Postgres), cancellationToken);
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(VaultsSql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            vaults.Add(new JsonObject
            {
                ["prefix"] = reader.GetString(0),
                ["name"] = reader.GetString(1),
                ["config"] = reader.IsDBNull(2) ? null : JsonNode.Parse(reader.GetString(2)),
            });
        }

        return vaults;
    }
}
