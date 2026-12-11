using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingShorthandPostgresTests(PostgresServer server)
{
    private const string PluginId = "4b7a9d0e-6f1c-4e2b-8a3d-5c6e7f8a9b0c";
    private const int RedisBasePort = 55000;
    private const int RouteCount = 100;

    private static readonly string[] _redisFields = ["host", "port", "username", "password", "database", "timeout", "ssl", "ssl_verify", "server_name"];

    [Fact(DisplayName = "Plugin: response-ratelimiting (shorthand fields) [#postgres] single plugin tests POST/PATCH/GET request returns legacy fields")]
    public async Task Post_patch_and_get_return_legacy_fields()
    {
        await using var gateway = await ResponseRatelimitingPostgresGateway.StartAsync(server);
        var route = await gateway.CreateAsync("/routes", new JsonObject { ["hosts"] = new JsonArray("redis.test") });
        var legacy = Legacy("custom-host.example.test", RedisBasePort, "example.test");

        var posted = await gateway.CreateAsync("/plugins", Plugin(legacy, route, PluginId));
        AssertRedisConfigSame(legacy, posted["config"]!);

        var (patchStatus, patched) = await gateway.SendAsync(HttpMethod.Patch, "/plugins/" + PluginId, new JsonObject
        {
            ["name"] = "response-ratelimiting",
            ["config"] = new JsonObject { ["redis_host"] = "testhost" },
        });
        legacy["redis_host"] = "testhost";
        Assert.Equal(HttpStatusCode.OK, patchStatus);
        AssertRedisConfigSame(legacy, patched!["config"]!);

        var (getStatus, fetched) = await gateway.SendAsync(HttpMethod.Get, "/plugins/" + PluginId);
        Assert.Equal(HttpStatusCode.OK, getStatus);
        AssertRedisConfigSame(legacy, fetched!["config"]!);

        Assert.Equal(HttpStatusCode.NoContent, (await gateway.SendAsync(HttpMethod.Delete, "/plugins/" + PluginId)).Status);
    }

    [Fact(DisplayName = "Plugin: response-ratelimiting (shorthand fields) [#postgres] single plugin tests successful PUT request returns legacy fields")]
    public async Task Put_returns_legacy_fields()
    {
        await using var gateway = await ResponseRatelimitingPostgresGateway.StartAsync(server);
        var route = await gateway.CreateAsync("/routes", new JsonObject { ["hosts"] = new JsonArray("redis.test") });
        var legacy = Legacy("custom-host.example.test", RedisBasePort, "example.test");

        var (status, put) = await gateway.SendAsync(HttpMethod.Put, "/plugins/" + PluginId, Plugin(legacy, route, null));

        Assert.Equal(HttpStatusCode.OK, status);
        AssertRedisConfigSame(legacy, put!["config"]!);
        Assert.Equal(HttpStatusCode.NoContent, (await gateway.SendAsync(HttpMethod.Delete, "/plugins/" + PluginId)).Status);
    }

    [Theory(DisplayName = "Plugin: response-ratelimiting (shorthand fields) [#postgres] mutliple instances")]
    [InlineData("/plugins")]
    [InlineData("/plugins?size=50")]
    [InlineData("/routes/route-1/plugins?size=50")]
    public async Task Collections_return_legacy_fields(string path)
    {
        await using var gateway = await ResponseRatelimitingPostgresGateway.StartAsync(server);
        for (var index = 1; index <= RouteCount; index++)
        {
            var name = "route-" + index.ToString(CultureInfo.InvariantCulture);
            var route = await gateway.CreateAsync("/routes", new JsonObject { ["name"] = name, ["hosts"] = new JsonArray($"redis{index}.test") });
            await gateway.CreateAsync("/plugins", Plugin(Legacy($"custom-host{index}.example.test", RedisBasePort + index, $"example{index}.test", 100 + index), route, null));
        }

        var (status, page) = await gateway.SendAsync(HttpMethod.Get, path);

        Assert.Equal(HttpStatusCode.OK, status);
        foreach (var plugin in page!["data"]!.AsArray())
        {
            var index = plugin!["config"]!["redis"]!["port"]!.GetValue<int>() - RedisBasePort;
            AssertRedisConfigSame(Legacy($"custom-host{index}.example.test", RedisBasePort + index, $"example{index}.test"), plugin["config"]!);
        }
    }

    private static JsonObject Legacy(string host, int port, string serverName, int minute = 100) => new()
    {
        ["limits"] = new JsonObject { ["video"] = new JsonObject { ["minute"] = minute } },
        ["policy"] = "redis",
        ["redis_host"] = host,
        ["redis_port"] = port,
        ["redis_username"] = "test1",
        ["redis_password"] = "testX",
        ["redis_database"] = 1,
        ["redis_timeout"] = 1100,
        ["redis_ssl"] = true,
        ["redis_ssl_verify"] = true,
        ["redis_server_name"] = serverName,
    };

    private static JsonObject Plugin(JsonObject config, JsonObject route, string? id)
    {
        var plugin = new JsonObject
        {
            ["name"] = "response-ratelimiting",
            ["route"] = new JsonObject { ["id"] = route["id"]!.GetValue<string>() },
            ["config"] = config.DeepClone(),
        };
        if (id is not null)
        {
            plugin["id"] = id;
        }

        return plugin;
    }

    private static void AssertRedisConfigSame(JsonObject expected, JsonNode received)
    {
        foreach (var field in _redisFields)
        {
            Assert.True(JsonNode.DeepEquals(expected["redis_" + field], received["redis"]![field]), field);
            Assert.True(JsonNode.DeepEquals(expected["redis_" + field], received["redis_" + field]), "redis_" + field);
        }
    }
}
