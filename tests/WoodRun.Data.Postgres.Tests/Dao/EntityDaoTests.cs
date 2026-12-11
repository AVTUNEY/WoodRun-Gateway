using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Data.Postgres.Migrations;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Tests.Dao;

public sealed class EntityDaoTests(PostgresServer server)
{
    private static readonly DaoOptions _nulls = new() { Nulls = true };

    [Fact]
    public async Task Inserts_with_defaults_and_reads_back()
    {
        var (daos, changes) = await CreateAsync();

        var service = await daos["services"].InsertAsync(Json("""{"name":"s1","url":"https://example.test:8443/v1"}"""), _nulls, Token);

        Assert.Null(service.Error);
        var value = service.Value!;
        Assert.Equal("https", value["protocol"]!.GetValue<string>());
        Assert.Equal("8443", value["port"]!.ToJsonString());
        Assert.Equal("/v1", value["path"]!.GetValue<string>());
        Assert.Equal("60000", value["connect_timeout"]!.ToJsonString());
        Assert.True(value.ContainsKey("client_certificate"));
        Assert.Null(value["client_certificate"]);
        Assert.False(value.ContainsKey("ws_id"));
        Assert.Equal(EntityChange.Create, Assert.Single(changes).Operation);

        var read = await daos["services"].SelectByFieldAsync("name", "s1", _nulls, Token);
        Assert.Equal(value.ToJsonString(), read.Value!.ToJsonString());
    }

    [Fact]
    public async Task Resolves_foreign_keys_by_unique_field()
    {
        var (daos, _) = await CreateAsync();
        var service = await daos["services"].InsertAsync(Json("""{"name":"s1","host":"example.test"}"""), _nulls, Token);

        var route = await daos["routes"].InsertAsync(Json("""{"paths":["/x"],"service":{"name":"s1"}}"""), _nulls, Token);
        Assert.Equal(service.Value!["id"]!.GetValue<string>(), route.Value!["service"]!["id"]!.GetValue<string>());

        var missing = await daos["routes"].InsertAsync(Json("""{"paths":["/y"],"service":{"name":"nope"}}"""), _nulls, Token);
        Assert.Equal(DaoErrorCode.ForeignKeysUnresolved, missing.Error!.Code);
        Assert.Equal("foreign key unresolved (service.name: the foreign key cannot be resolved with '{name=\"nope\"}' for an existing 'services' entity)", missing.Error.Message);
    }

    [Fact]
    public async Task Updates_upserts_and_deletes()
    {
        var (daos, changes) = await CreateAsync();
        var services = daos["services"];
        var created = await services.InsertAsync(Json("""{"name":"s1","host":"example.test"}"""), _nulls, Token);
        var key = new JsonObject { ["id"] = created.Value!["id"]!.GetValue<string>() };

        var updated = await services.UpdateAsync(key, Json("""{"port":8080}"""), _nulls, Token);
        Assert.Equal("8080", updated.Value!["port"]!.ToJsonString());
        Assert.Equal("example.test", updated.Value["host"]!.GetValue<string>());

        var invalid = await services.UpdateAsync(key, Json("""{"port":"nope"}"""), _nulls, Token);
        Assert.Equal(DaoErrorCode.SchemaViolation, invalid.Error!.Code);
        Assert.Equal("schema violation (port: expected an integer)", invalid.Error.Message);

        var missing = await services.UpdateAsync(new JsonObject { ["id"] = "00000000-0000-4000-8000-000000000001" }, Json("""{"port":1}"""), _nulls, Token);
        Assert.Equal(DaoErrorCode.NotFound, missing.Error!.Code);

        var upserted = await services.UpsertByFieldAsync("name", "s2", Json("""{"host":"other.test"}"""), _nulls, Token);
        Assert.Equal("s2", upserted.Value!["name"]!.GetValue<string>());

        Assert.True((await services.DeleteByFieldAsync("name", "s2", _nulls, Token)).Value);
        Assert.True((await services.DeleteAsync(key, _nulls, Token)).Value);
        Assert.Null((await services.SelectAsync(key, _nulls, Token)).Value);
        Assert.Equal(["create", "update", "create", "delete", "delete"], changes.Select(static change => change.Operation));
    }

    [Fact]
    public async Task Rejects_duplicates_and_bad_lookups()
    {
        var (daos, _) = await CreateAsync();
        await daos["consumers"].InsertAsync(Json("""{"username":"bob"}"""), _nulls, Token);

        var duplicate = await daos["consumers"].InsertAsync(Json("""{"username":"bob"}"""), _nulls, Token);
        Assert.Equal(DaoErrorCode.UniqueViolation, duplicate.Error!.Code);
        Assert.Equal(409, duplicate.Error.HttpStatus);

        var badId = await daos["consumers"].SelectAsync(new JsonObject { ["id"] = "nope" }, _nulls, Token);
        Assert.Equal(DaoErrorCode.InvalidPrimaryKey, badId.Error!.Code);

        var page = await daos["consumers"].PageAsync(1001, null, _nulls, Token);
        Assert.Equal("size must be an integer between 1 and 1000", page.Error!.Message);
    }

    private async Task<(DaoRegistry Daos, List<EntityChange> Changes)> CreateAsync()
    {
        var connector = await PostgresConnector.ConnectAsync(await server.CreateDatabaseAsync(), Token);
        await new MigrationRunner(connector, MigrationCatalog.All, TimeProvider.System, static _ => { }).BootstrapAsync(null, Token);
        var changes = new List<EntityChange>();
        var daos = await DaoRegistry.CreateAsync(connector, EntitySchemas.Build(), EntitySchemas.CoreEntityNames, TimeProvider.System, changes.Add, Token);
        return (daos, changes);
    }

    private static JsonObject Json(string text) => JsonNode.Parse(text)!.AsObject();

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
