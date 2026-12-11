using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiGeneralTests(OpenAiFixture fixture) : IClassFixture<OpenAiFixture>
{
    [Theory(DisplayName = "ai-proxy: (access) openai general logs statistics")]
    [InlineData("good")]
    [InlineData("good_multi_modal")]
    public async Task Logs_statistics(string request)
    {
        var mark = fixture.StatsLog.Mark();
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/good", AiFixtures.Chat(request));

        await OpenAiAssertions.GoodChatAsync(response);
        var log = await fixture.StatsLog.NextEntryAsync(mark);
        Assert.Equal("127.0.0.1", log["client_ip"]!.GetValue<string>());
        Assert.True(log["request"]!["size"] is JsonValue);
        Assert.True(log["response"]!["size"] is JsonValue);
        var stats = log["ai"]!.AsObject().First().Value!.AsObject();
        var latency = double.Parse(stats["meta"]!["llm_latency"]!.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture);
        var timePerToken = double.Parse(stats["usage"]!["time_per_token"]!.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(latency >= 0);
        Assert.Equal(Math.Round(latency / 12, 3), Math.Round(timePerToken, 3));
        stats["meta"]!["llm_latency"] = 1;
        stats["usage"]!["time_per_token"] = 1;
        AiJson.Same(OpenAiAssertions.ExpectedChatStats, stats);
    }

    [Fact(DisplayName = "ai-proxy: (access) openai general does not log statistics")]
    public async Task Does_not_log_statistics()
    {
        var mark = fixture.NoStatsLog.Mark();
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/good-without-stats", AiFixtures.Chat("good"));

        await OpenAiAssertions.GoodChatAsync(response);
        var log = await fixture.NoStatsLog.NextEntryAsync(mark);
        Assert.Equal("127.0.0.1", log["client_ip"]!.GetValue<string>());
        Assert.False(log.ContainsKey("ai"));
    }

    [Theory(DisplayName = "ai-proxy: (access) openai general logs payloads")]
    [InlineData("good", "\"content\":\"What is 1 + 1?\"")]
    [InlineData("good_multi_modal", "\"text\":\"What's in this image?\"")]
    public async Task Logs_payloads(string request, string expectedRequest)
    {
        var mark = fixture.PayloadsLog.Mark();
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/good-with-payloads", AiFixtures.Chat(request));

        await OpenAiAssertions.GoodChatAsync(response);
        var log = await fixture.PayloadsLog.NextEntryAsync(mark);
        var message = log["ai"]!.AsObject().First().Value!;
        var requestPayload = message["payload"]!["request"]!.GetValue<string>();
        var responsePayload = message["payload"]!["response"]!.GetValue<string>();
        Assert.Contains(expectedRequest, requestPayload, StringComparison.Ordinal);
        Assert.Contains("\"role\":\"user\"", requestPayload, StringComparison.Ordinal);
        Assert.Contains("\"content\": \"The sum of 1 + 1 is 2.\",", responsePayload, StringComparison.Ordinal);
        Assert.Contains("\"role\": \"assistant\"", responsePayload, StringComparison.Ordinal);
        Assert.Contains("\"id\": \"chatcmpl-8T6YwgvjQVVnGbJ2w8hpOA17SeNy2\"", responsePayload, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "ai-proxy: (access) openai general internal_server_error request")]
    public async Task Passes_upstream_errors_through()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/internal_server_error", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.NotEmpty(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory(DisplayName = "ai-proxy: (access) openai general unauthorized requests")]
    [InlineData("/openai/llm/v1/chat/unauthorized", null)]
    [InlineData("/openai/llm/v1/chat/good", "Bearer wrong")]
    public async Task Rejects_wrong_keys(string path, string? clientAuthorization)
    {
        var headers = clientAuthorization is null ? [] : new[] { ("Authorization", clientAuthorization) };
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Chat("good"), headers);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal("invalid_api_key", body["error"]!["code"]!.GetValue<string>());
    }

    [Theory(DisplayName = "ai-proxy: (access) openai general authorized requests with client header auth")]
    [InlineData("/openai/llm/v1/chat/good", "Bearer openai-key")]
    [InlineData("/openai/llm/v1/chat/good-no-allow-override", "Bearer openai-key")]
    [InlineData("/openai/llm/v1/chat/good-no-allow-override", "Bearer wrong")]
    public async Task Accepts_client_header_auth(string path, string clientAuthorization)
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Chat("good"), ("Authorization", clientAuthorization));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
