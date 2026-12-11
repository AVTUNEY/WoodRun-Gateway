using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiStreamingTests(OpenAiStreamingFixture fixture) : IClassFixture<OpenAiStreamingFixture>
{
    private static readonly char[] _lineBreaks = ['\r', '\n'];

    [Theory(DisplayName = "ai-proxy: (access) stream llm/v1/chat good stream request openai")]
    [InlineData("/openai/llm/v1/chat/good")]
    [InlineData("/openai/llm/v1/chat/partial")]
    public async Task Streams_openai_events(string path)
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Chat("good-stream"));
        Assert.True(response.Headers.TransferEncodingChunked);
        var events = await ReadLinesAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", AiRequests.Header(response, "Content-Type"));
        Assert.Equal(8, events.Count);
        Assert.Equal("The answer to 1 + 1 is 2.", string.Concat(events.Select(DeltaContent)));
    }

    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat good stream request openai with partial split chunks logs analytics")]
    public async Task Logs_streaming_analytics()
    {
        var mark = fixture.PayloadsLog.Mark();
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/partial", AiFixtures.Chat("good-stream"));
        await ReadLinesAsync(response);

        var log = await fixture.PayloadsLog.NextEntryAsync(mark);
        Assert.Equal("127.0.0.1", log["client_ip"]!.GetValue<string>());
        var stats = log["ai"]!["proxy"]!.AsObject();
        var latency = Number(stats["meta"]!["llm_latency"]);
        Assert.True(latency >= 0);
        Assert.Equal(Math.Round(latency / Number(stats["usage"]!["completion_tokens"]), 3), Math.Round(Number(stats["usage"]!["time_per_token"]), 3));
        var request = stats["payload"]!["request"]!.GetValue<string>();
        var answer = stats["payload"]!["response"]!.GetValue<string>();
        stats.Remove("payload");
        stats["meta"]!["llm_latency"] = 1;
        stats["usage"]!["time_per_token"] = 1;
        AiJson.Same(JsonNode.Parse("""
            {"meta":{"plugin_id":"6e7c40f6-ce96-48e4-a366-d109c169e444","provider_name":"openai","request_model":"gpt-3.5-turbo","response_model":"gpt-3.5-turbo","llm_latency":1},
             "usage":{"prompt_tokens":18,"completion_tokens":13,"total_tokens":31,"time_per_token":1,"cost":0.00031}}
            """), stats);
        Assert.Matches(".*content.*What is 1 \\+ 1.*", request);
        Assert.Matches(".*content.*The answer.*", answer);
    }

    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat bad request is returned to the client not-streamed")]
    public async Task Returns_upstream_errors_unstreamed()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/bad", AiFixtures.Chat("good-stream"));
        var events = await ReadLinesAsync(response);

        Assert.Single(events);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<List<string>> ReadLinesAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return [.. body.Split(_lineBreaks, StringSplitOptions.RemoveEmptyEntries)];
    }

    private static string DeltaContent(string line)
    {
        try
        {
            return JsonNode.Parse(line[6..])?["choices"]?[0]?["delta"]?["content"]?.GetValue<string>() ?? "";
        }
        catch (JsonException)
        {
            return "";
        }
    }

    private static double Number(JsonNode? node) => double.Parse(node!.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture);
}
