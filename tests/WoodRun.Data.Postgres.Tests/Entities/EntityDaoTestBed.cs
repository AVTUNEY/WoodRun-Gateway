using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Schema.Entities;

namespace WoodRun.Data.Postgres.Tests.Entities;

internal static class EntityDaoTestBed
{
    public static DaoOptions Nulls { get; } = new() { Nulls = true };

    public static CancellationToken Token => TestContext.Current.CancellationToken;

    public static async Task<DaoRegistry> CreateAsync(PostgresServer server)
    {
        var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync(), Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        return await DaoRegistry.CreateAsync(connector, EntitySchemas.Build(), EntitySchemas.CoreEntityNames, TimeProvider.System, null, Token);
    }

    public static JsonObject Json(string text) => JsonNode.Parse(text)!.AsObject();

    public static JsonObject Key(string id) => new() { ["id"] = id };

    public static string Text(JsonNode? node) => node!.GetValue<string>();
}
