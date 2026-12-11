using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class GeminiChatTests(GeminiFixture fixture) : IClassFixture<GeminiFixture>
{
    [Fact(DisplayName = "ai-proxy: (access) gemini llm/v1/chat good request")]
    public async Task Proxies_a_good_request()
    {
        var mark = fixture.PayloadsLog.Mark();
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/gemini/llm/v1/chat/good", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal("gemini-1.5-pro", json["model"]!.GetValue<string>());
        Assert.Equal("chat.completion", json["object"]!.GetValue<string>());
        Assert.Equal("stop", json["choices"]![0]!["finish_reason"]!.GetValue<string>());
        Assert.Equal("Everything is okay.", json["choices"]![0]!["message"]!["content"]!.GetValue<string>());

        var log = await fixture.PayloadsLog.NextEntryAsync(mark);
        Assert.Equal("127.0.0.1", log["client_ip"]!.GetValue<string>());
        Assert.NotNull(log["request"]!["size"]);
        Assert.NotNull(log["response"]!["size"]);
        var stats = log["ai"]!["proxy"]!.AsObject();
        var latency = Number(stats["meta"]!["llm_latency"]);
        var timePerToken = Number(stats["usage"]!["time_per_token"]);
        var request = stats["payload"]!["request"]!.GetValue<string>();
        var answer = stats["payload"]!["response"]!.GetValue<string>();
        stats.Remove("payload");
        stats["meta"]!["llm_latency"] = 1;
        stats["usage"]!["time_per_token"] = 1;
        AiJson.Same(JsonNode.Parse($$$"""
            {"meta":{"plugin_id":"{{{GeminiRoutes.StatsPluginId}}}","provider_name":"gemini","request_model":"gemini-1.5-pro","response_model":"gemini-1.5-pro","llm_latency":1},
             "usage":{"prompt_tokens":2,"completion_tokens":11,"total_tokens":13,"time_per_token":1,"cost":0.000195}}
            """), stats);
        Assert.True(latency >= 0);
        Assert.Equal(Math.Round(latency / 11, 3), Math.Round(timePerToken, 3));
        Assert.Matches(".*contents.*What is 1 \\+ 1.*", request);
        Assert.Matches(".*content.*Everything is okay.*", answer);
    }

    [Fact(DisplayName = "ai-proxy: (access) gemini llm/v1/chat good request with model name from variable")]
    public async Task Takes_the_model_from_a_uri_capture()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/gemini/llm/v1/chat/good/gemni-2.0-flash", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal("gemni-2.0-flash", json["model"]!.GetValue<string>());
    }

    [Fact(DisplayName = "gemini: the upstream request is a generateContent body with identity encoding")]
    public async Task Sends_a_gemini_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/gemini/llm/v1/chat/good", AiFixtures.Chat("good"));
        await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        var upstream = fixture.Upstream.Last(FakeGemini.ChatPath)!;
        Assert.Equal("identity", upstream.Headers["accept-encoding"]);
        Assert.Equal("Bearer gemini-key", upstream.Headers["authorization"]);
        AiJson.Same(JsonNode.Parse("""{"maxOutputTokens":256,"temperature":1.0}"""), upstream.Json!["generationConfig"]);
        Assert.NotNull(upstream.Json["contents"]);
        Assert.Null(AiRequests.Header(response, "Set-Cookie"));
    }

    private static double Number(JsonNode? node) => double.Parse(node!.ToJsonString(), CultureInfo.InvariantCulture);
}
