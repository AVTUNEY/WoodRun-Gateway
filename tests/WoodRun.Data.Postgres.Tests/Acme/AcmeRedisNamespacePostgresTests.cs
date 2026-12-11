using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Traffic.Acme;

namespace WoodRun.Data.Postgres.Tests.Acme;

public sealed class AcmeRedisNamespacePostgresTests(PostgresServer server)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "Plugin: acme (storage.redis) validate redis namespace #postgres: valid namespace and legacy fields")]
    public async Task Creates_plugins_with_valid_namespaces()
    {
        await using var gateway = await AcmePostgresGateway.StartAsync(server);
        var redis = JsonNode.Parse("""{"host":"localhost","port":6379,"password":"test","database":1,"timeout":3500,"ssl":true,"ssl_verify":true,"server_name":"example.test","extra_options":{"scan_count":13,"namespace":"namespace2:"}}""")!;

        using var created = await gateway.Admin.PostAsJsonAsync("/plugins", Plugin(redis), Token);
        var body = await created.Content.ReadAsStringAsync(Token);
        Assert.True(created.StatusCode == HttpStatusCode.Created, body);
        var received = JsonNode.Parse(body)!["config"]!["storage_config"]!["redis"]!;
        foreach (var field in new[] { "host", "port", "password", "database", "timeout", "ssl", "ssl_verify", "server_name", "extra_options" })
        {
            Assert.True(JsonNode.DeepEquals(redis[field], received[field]), field);
        }

        using var deleted = await gateway.Admin.DeleteAsync("/plugins/" + JsonNode.Parse(body)!["id"]!.GetValue<string>(), Token);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact(DisplayName = "Plugin: acme (storage.redis) validate redis namespace #postgres: fail to create acme plugin with invalid namespace")]
    public async Task Rejects_reserved_namespaces()
    {
        await using var gateway = await AcmePostgresGateway.StartAsync(server);
        foreach (var word in AcmeReservedWords.All)
        {
            var redis = new JsonObject { ["host"] = "localhost", ["port"] = 6379, ["extra_options"] = new JsonObject { ["namespace"] = word } };

            using var response = await gateway.Admin.PostAsJsonAsync("/plugins", Plugin(redis), Token);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains("namespace can't be prefixed with reserved word: " + word, await response.Content.ReadAsStringAsync(Token), StringComparison.Ordinal);
        }
    }

    private static JsonObject Plugin(JsonNode redis) => new()
    {
        ["name"] = "acme",
        ["config"] = new JsonObject
        {
            ["account_email"] = "test@test.com",
            ["api_uri"] = "https://api.acme.org",
            ["storage"] = "redis",
            ["preferred_chain"] = "test",
            ["storage_config"] = new JsonObject { ["redis"] = redis.DeepClone() },
        },
    };
}
