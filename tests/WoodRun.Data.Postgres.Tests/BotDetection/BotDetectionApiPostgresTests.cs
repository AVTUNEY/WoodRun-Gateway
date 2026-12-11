using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.BotDetection;

public sealed class BotDetectionApiPostgresTests(PostgresServer server)
{
    private const string BadRegex = """(https?:\/\/.*""";

    [Theory(DisplayName = "Plugin: bot-detection (API) [#postgres] fails when using a bad regex")]
    [InlineData("allow")]
    [InlineData("deny")]
    public async Task Fails_when_using_a_bad_regex(string list)
    {
        await using var gateway = await BotDetectionPostgresGateway.StartAsync(server);
        var route = await gateway.CreateAsync("/routes", new JsonObject { ["hosts"] = new JsonArray("bot1.test") });

        var (status, body) = await gateway.SendAsync(HttpMethod.Post, "/plugins/", new JsonObject
        {
            ["name"] = "bot-detection",
            ["config"] = new JsonObject { [list] = new JsonArray(BadRegex) },
            ["route"] = new JsonObject { ["id"] = route["id"]!.GetValue<string>() },
        });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("schema violation", body!["name"]!.GetValue<string>());
        Assert.True(JsonNode.DeepEquals(new JsonArray("not a valid regex: " + BadRegex), body["fields"]!["config"]![list]));
    }
}
