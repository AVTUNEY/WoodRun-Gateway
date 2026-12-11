using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingApiPostgresTests(PostgresServer server)
{
    [Fact(DisplayName = "Plugin: response-rate-limiting (API) [#postgres] POST errors on empty config")]
    public async Task Errors_on_empty_config()
    {
        await using var gateway = await ResponseRatelimitingPostgresGateway.StartAsync(server);
        var route = await gateway.CreateAsync("/routes", new JsonObject { ["hosts"] = new JsonArray("test1.test") });

        var (status, body) = await gateway.SendAsync(HttpMethod.Post, "/plugins", new JsonObject
        {
            ["name"] = "response-ratelimiting",
            ["route"] = new JsonObject { ["id"] = route["id"]!.GetValue<string>() },
        });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse("""{"code":2,"name":"schema violation","fields":{"config":{"limits":"required field missing"}},"message":"schema violation (config.limits: required field missing)"}"""),
            body));
    }

    [Fact(DisplayName = "Plugin: response-rate-limiting (API) [#postgres] POST accepts proper config and sets local policy by default")]
    public async Task Accepts_proper_config_and_defaults_to_local()
    {
        await using var gateway = await ResponseRatelimitingPostgresGateway.StartAsync(server);
        var route = await gateway.CreateAsync("/routes", new JsonObject { ["hosts"] = new JsonArray("test1.test") });

        var plugin = await gateway.CreateAsync("/plugins", new JsonObject
        {
            ["name"] = "response-ratelimiting",
            ["route"] = new JsonObject { ["id"] = route["id"]!.GetValue<string>() },
            ["config"] = JsonNode.Parse("""{"limits":{"video":{"second":10}}}"""),
        });

        Assert.Equal(10, plugin["config"]!["limits"]!["video"]!["second"]!.GetValue<double>());
        Assert.Equal("local", plugin["config"]!["policy"]!.GetValue<string>());
    }
}
