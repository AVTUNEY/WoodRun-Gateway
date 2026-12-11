using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Strategy;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Tests.Strategy;

public sealed class PostgresStrategyTests(PostgresServer server)
{
    private const string ServiceId = "2a24c6f4-0b4c-4f1a-9d0e-111111111111";
    private const string RouteId = "7b6f3d42-8f46-4a3a-9b5e-222222222222";

    [Fact]
    public async Task Inserts_selects_updates_and_deletes_a_service()
    {
        await using var database = await StrategyDatabase.CreateAsync(server);
        var services = database.For("services");

        var inserted = await services.InsertAsync(Service(ServiceId, "billing", ["a", "b"]), database.Options, Token);
        Assert.Null(inserted.Error);
        Assert.Equal("billing", inserted.Value!["name"]!.GetValue<string>());
        Assert.Equal(1796860000, inserted.Value["created_at"]!.GetValue<long>());
        Assert.Equal(database.WorkspaceId, inserted.Value["ws_id"]!.GetValue<string>());
        Assert.Null(inserted.Value["client_certificate"]);

        var byName = await services.SelectByFieldAsync("name", "billing", database.Options, Token);
        Assert.Equal(ServiceId, byName.Value!["id"]!.GetValue<string>());

        var updated = await services.UpdateAsync(Key(ServiceId), new JsonObject { ["port"] = 8080, ["tags"] = null }, database.Options, Token);
        Assert.Equal(8080, updated.Value!["port"]!.GetValue<long>());
        Assert.Equal("billing", updated.Value["name"]!.GetValue<string>());
        Assert.Null(updated.Value["tags"]);

        Assert.True((await services.DeleteAsync(Key(ServiceId), database.Options, Token)).Value);
        Assert.Null((await services.SelectAsync(Key(ServiceId), database.Options, Token)).Value);
        Assert.False((await services.DeleteAsync(Key(ServiceId), database.Options, Token)).Value);
    }

    [Fact]
    public async Task Maps_constraint_errors_like_the_reference()
    {
        await using var database = await StrategyDatabase.CreateAsync(server);
        var services = database.For("services");
        var routes = database.For("routes");
        await services.InsertAsync(Service(ServiceId, "billing", null), database.Options, Token);

        var duplicateName = await services.InsertAsync(Service("3c35d705-1c5d-4a2b-8e1f-333333333333", "billing", null), database.Options, Token);
        Assert.Equal(DaoErrorCode.UniqueViolation, duplicateName.Error!.Code);
        Assert.Equal("UNIQUE violation detected on '{name=\"billing\"}'", duplicateName.Error.Message);

        var duplicateId = await services.InsertAsync(Service(ServiceId, "other", null), database.Options, Token);
        Assert.Equal(DaoErrorCode.PrimaryKeyViolation, duplicateId.Error!.Code);

        var orphan = await routes.InsertAsync(Route(RouteId, "4d46e816-2d6e-4b3c-9f20-444444444444"), database.Options, Token);
        Assert.Equal(DaoErrorCode.ForeignKeyViolation, orphan.Error!.Code);
        Assert.Equal("the foreign key '{id=\"4d46e816-2d6e-4b3c-9f20-444444444444\"}' does not reference an existing 'services' entity.", orphan.Error.Message);

        Assert.Null((await routes.InsertAsync(Route(RouteId, ServiceId), database.Options, Token)).Error);
        var restricted = await services.DeleteAsync(Key(ServiceId), database.Options, Token);
        Assert.Equal(DaoErrorCode.ForeignKeyViolation, restricted.Error!.Code);
        Assert.Equal("an existing 'routes' entity references this 'services' entity", restricted.Error.Message);
    }

    [Fact]
    public async Task Pages_by_primary_key_tags_and_foreign_key()
    {
        await using var database = await StrategyDatabase.CreateAsync(server);
        var services = database.For("services");
        var routes = database.For("routes");
        for (var index = 0; index < 5; index++)
        {
            await services.InsertAsync(Service($"00000000-0000-4000-8000-00000000000{index}", $"s{index}", index % 2 == 0 ? ["even"] : ["odd"]), database.Options, Token);
        }

        await routes.InsertAsync(Route(RouteId, "00000000-0000-4000-8000-000000000003"), database.Options, Token);

        var first = await services.PageAsync(new PageRequest { Size = 2 }, database.Options, Token);
        Assert.Equal(["s0", "s1"], first.Value!.Rows.Select(static row => row["name"]!.GetValue<string>()));
        var second = await services.PageAsync(new PageRequest { Size = 2, Offset = first.Value.Offset }, database.Options, Token);
        Assert.Equal(["s2", "s3"], second.Value!.Rows.Select(static row => row["name"]!.GetValue<string>()));

        var even = await services.PageAsync(new PageRequest { Tags = ["even"] }, database.Options, Token);
        Assert.Equal(3, even.Value!.Rows.Count);
        var any = await services.PageAsync(new PageRequest { Tags = ["even", "odd"], TagsAny = true }, database.Options, Token);
        Assert.Equal(5, any.Value!.Rows.Count);

        var forService = await routes.PageAsync(new PageRequest { ForeignField = "service", ForeignKey = Key("00000000-0000-4000-8000-000000000003") }, database.Options, Token);
        Assert.Equal(RouteId, Assert.Single(forService.Value!.Rows)["id"]!.GetValue<string>());
        Assert.Equal("00000000-0000-4000-8000-000000000003", forService.Value.Rows[0]["service"]!["id"]!.GetValue<string>());

        var invalid = await services.PageAsync(new PageRequest { Offset = "!!!" }, database.Options, Token);
        Assert.Equal("'!!!' is not a valid offset: bad base64 encoding", invalid.Error!.Message);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static JsonObject Key(string id) => new() { ["id"] = id };

    private static JsonObject Service(string id, string name, string[]? tags) => new()
    {
        ["id"] = id,
        ["created_at"] = 1796860000,
        ["updated_at"] = 1796860000,
        ["name"] = name,
        ["retries"] = 5,
        ["protocol"] = "http",
        ["host"] = "example.test",
        ["port"] = 80,
        ["path"] = null,
        ["connect_timeout"] = 60000,
        ["write_timeout"] = 60000,
        ["read_timeout"] = 60000,
        ["tags"] = tags is null ? null : new JsonArray([.. tags.Select(static tag => (JsonNode?)JsonValue.Create(tag))]),
        ["client_certificate"] = null,
        ["tls_verify"] = null,
        ["tls_verify_depth"] = null,
        ["ca_certificates"] = null,
        ["enabled"] = true,
    };

    private static JsonObject Route(string id, string serviceId) => new()
    {
        ["id"] = id,
        ["created_at"] = 1796860000,
        ["updated_at"] = 1796860000,
        ["protocols"] = new JsonArray("http", "https"),
        ["paths"] = new JsonArray("/x"),
        ["https_redirect_status_code"] = 426,
        ["regex_priority"] = 0,
        ["strip_path"] = true,
        ["path_handling"] = "v0",
        ["preserve_host"] = false,
        ["request_buffering"] = true,
        ["response_buffering"] = true,
        ["service"] = Key(serviceId),
    };
}
