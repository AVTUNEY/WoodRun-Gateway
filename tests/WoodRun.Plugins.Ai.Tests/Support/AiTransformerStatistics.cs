using System.Globalization;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class AiTransformerStatistics
{
    public static void SkipWithoutDriver(string provider)
    {
        if (AiTransformerClients.Services.Drivers.Find(provider) is null)
        {
            Assert.Skip(string.Concat("the ", provider, " driver is not ported yet (ADR-0015 step 7.2)"));
        }
    }

    public static JsonObject Expected(string plugin, string pluginId, string provider, string responseModel, int prompt, int completion, double cost) => new()
    {
        [plugin] = new JsonObject
        {
            ["meta"] = new JsonObject
            {
                ["plugin_id"] = pluginId,
                ["provider_name"] = provider,
                ["request_model"] = "UNSPECIFIED",
                ["response_model"] = responseModel,
                ["llm_latency"] = 1,
            },
            ["usage"] = new JsonObject
            {
                ["prompt_tokens"] = prompt,
                ["completion_tokens"] = completion,
                ["total_tokens"] = prompt + completion,
                ["time_per_token"] = 1,
                ["cost"] = cost,
            },
            ["cache"] = new JsonObject(),
        },
    };

    public static void AssertLogged(JsonObject log, string plugin, JsonObject expected)
    {
        Assert.Equal("127.0.0.1", log["client_ip"]!.GetValue<string>());
        Assert.True(log["request"]!["size"] is JsonValue);
        Assert.True(log["response"]!["size"] is JsonValue);
        var ai = log["ai"]!.AsObject();
        var stats = ai[plugin]!;
        var latency = Number(stats["meta"]!["llm_latency"]);
        var timePerToken = Number(stats["usage"]!["time_per_token"]);
        var completion = Number(stats["usage"]!["completion_tokens"]);
        stats["meta"]!["llm_latency"] = 1;
        stats["usage"]!["time_per_token"] = 1;
        AiJson.Same(expected, ai);
        Assert.True(latency >= 0);
        Assert.Equal(Math.Floor(latency / completion), timePerToken);
    }

    private static double Number(JsonNode? node) => double.Parse(node!.ToJsonString(), CultureInfo.InvariantCulture);
}
