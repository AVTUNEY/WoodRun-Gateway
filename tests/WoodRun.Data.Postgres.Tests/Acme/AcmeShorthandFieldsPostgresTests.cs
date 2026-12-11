using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.Acme;

public sealed class AcmeShorthandFieldsPostgresTests(PostgresServer server)
{
    private const string LegacyRedis = """{"host":"localhost","port":6379,"auth":"test","database":1,"timeout":3500,"ssl":true,"ssl_verify":true,"ssl_server_name":"example.test","scan_count":13,"namespace":"namespace2:"}""";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "Plugin: acme (shorthand fields) single plugin tests: POST/PATCH/GET request returns legacy fields")]
    public async Task Post_patch_get_return_legacy_fields()
    {
        await using var gateway = await AcmePostgresGateway.StartAsync(server);
        var pluginId = Guid.NewGuid().ToString();
        var legacy = JsonNode.Parse(LegacyRedis)!;

        using var posted = await gateway.Admin.PostAsJsonAsync("/plugins", new JsonObject { ["id"] = pluginId, ["name"] = "acme", ["config"] = PluginConfig() }, Token);
        AssertLegacy(legacy, await JsonAsync(posted, HttpStatusCode.Created));

        var patch = new JsonObject { ["name"] = "acme", ["config"] = new JsonObject { ["storage_config"] = new JsonObject { ["redis"] = new JsonObject { ["host"] = "testhost" } } } };
        using var patched = await gateway.Admin.PatchAsJsonAsync("/plugins/" + pluginId, patch, Token);
        legacy["host"] = "testhost";
        AssertLegacy(legacy, await JsonAsync(patched, HttpStatusCode.OK));

        using var read = await gateway.Admin.GetAsync("/plugins/" + pluginId, Token);
        AssertLegacy(legacy, await JsonAsync(read, HttpStatusCode.OK));

        using var deleted = await gateway.Admin.DeleteAsync("/plugins/" + pluginId, Token);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact(DisplayName = "Plugin: acme (shorthand fields) single plugin tests: successful PUT request returns legacy fields")]
    public async Task Put_returns_legacy_fields()
    {
        await using var gateway = await AcmePostgresGateway.StartAsync(server);

        using var put = await gateway.Admin.PutAsJsonAsync("/plugins/" + Guid.NewGuid(), new JsonObject { ["name"] = "acme", ["config"] = PluginConfig() }, Token);

        AssertLegacy(JsonNode.Parse(LegacyRedis)!, await JsonAsync(put, HttpStatusCode.OK));
    }

    private static JsonObject PluginConfig() => new()
    {
        ["account_email"] = "test@test.com",
        ["storage"] = "redis",
        ["storage_config"] = new JsonObject { ["redis"] = JsonNode.Parse(LegacyRedis) },
    };

    private static async Task<JsonNode> JsonAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        var body = await response.Content.ReadAsStringAsync(Token);
        Assert.True(status == response.StatusCode, body);
        return JsonNode.Parse(body)!;
    }

    private static void AssertLegacy(JsonNode legacy, JsonNode plugin)
    {
        var received = plugin["config"]!["storage_config"]!["redis"]!;
        Assert.True(JsonNode.DeepEquals(legacy["host"], received["host"]));
        Assert.True(JsonNode.DeepEquals(legacy["port"], received["port"]));
        Assert.True(JsonNode.DeepEquals(legacy["auth"], received["password"]));
        Assert.True(JsonNode.DeepEquals(legacy["database"], received["database"]));
        Assert.True(JsonNode.DeepEquals(legacy["timeout"], received["timeout"]));
        Assert.True(JsonNode.DeepEquals(legacy["ssl"], received["ssl"]));
        Assert.True(JsonNode.DeepEquals(legacy["ssl_verify"], received["ssl_verify"]));
        Assert.True(JsonNode.DeepEquals(legacy["ssl_server_name"], received["server_name"]));
        Assert.True(JsonNode.DeepEquals(legacy["scan_count"], received["extra_options"]!["scan_count"]));
        Assert.True(JsonNode.DeepEquals(legacy["namespace"], received["extra_options"]!["namespace"]));
        Assert.True(JsonNode.DeepEquals(legacy["auth"], received["auth"]));
        Assert.True(JsonNode.DeepEquals(legacy["ssl_server_name"], received["ssl_server_name"]));
        Assert.True(JsonNode.DeepEquals(legacy["scan_count"], received["scan_count"]));
        Assert.True(JsonNode.DeepEquals(legacy["namespace"], received["namespace"]));
    }
}
