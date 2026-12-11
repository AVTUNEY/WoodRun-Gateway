using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.BotDetection;

public sealed class BotDetectionInvalidationsPostgresTests(PostgresServer server)
{
    private const string Facebook = "facebookexternalhit/1.1";

    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(10);

    [Fact(DisplayName = "Plugin: bot-detection (hooks) [#postgres] blocks a newly entered user-agent")]
    public async Task Blocks_a_newly_entered_user_agent()
    {
        await using var gateway = await BotDetectionPostgresGateway.StartAsync(server);
        var plugin = await SetupAsync(gateway);
        await WaitForStatusAsync(gateway, "helloworld", HttpStatusCode.OK);

        var (status, _) = await gateway.SendAsync(HttpMethod.Patch, "/plugins/" + plugin, new JsonObject { ["config"] = JsonNode.Parse("""{"deny":["helloworld"]}""") });

        Assert.Equal(HttpStatusCode.OK, status);
        await WaitForStatusAsync(gateway, "helloworld", HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "Plugin: bot-detection (hooks) [#postgres] allows a newly entered user-agent")]
    public async Task Allows_a_newly_entered_user_agent()
    {
        await using var gateway = await BotDetectionPostgresGateway.StartAsync(server);
        var plugin = await SetupAsync(gateway);
        await WaitForStatusAsync(gateway, Facebook, HttpStatusCode.Forbidden);

        var (status, _) = await gateway.SendAsync(HttpMethod.Patch, "/plugins/" + plugin, new JsonObject { ["config"] = new JsonObject { ["allow"] = new JsonArray(Facebook) } });

        Assert.Equal(HttpStatusCode.OK, status);
        await WaitForStatusAsync(gateway, Facebook, HttpStatusCode.OK);
    }

    private static async Task<string> SetupAsync(BotDetectionPostgresGateway gateway)
    {
        var service = await gateway.CreateAsync("/services", new JsonObject { ["url"] = "http://127.0.0.1:" + gateway.Admin.BaseAddress!.Port.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        var route = await gateway.CreateAsync("/routes", new JsonObject { ["hosts"] = new JsonArray("bot.test"), ["paths"] = new JsonArray("/status"), ["strip_path"] = false, ["service"] = new JsonObject { ["id"] = service["id"]!.GetValue<string>() } });
        var plugin = await gateway.CreateAsync("/plugins", new JsonObject { ["name"] = "bot-detection", ["config"] = new JsonObject(), ["route"] = new JsonObject { ["id"] = route["id"]!.GetValue<string>() } });
        return plugin["id"]!.GetValue<string>();
    }

    private static async Task WaitForStatusAsync(BotDetectionPostgresGateway gateway, string userAgent, HttpStatusCode expected)
    {
        var deadline = DateTimeOffset.UtcNow + _waitLimit;
        while (true)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/status") { Headers = { Host = "bot.test" } };
            request.Headers.TryAddWithoutValidation("User-Agent", userAgent);
            using var response = await gateway.Proxy.SendAsync(request, TestContext.Current.CancellationToken);
            if (response.StatusCode == expected)
            {
                return;
            }

            Assert.True(DateTimeOffset.UtcNow < deadline, $"expected {(int)expected} but the proxy still answers {(int)response.StatusCode}");
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }
    }
}
