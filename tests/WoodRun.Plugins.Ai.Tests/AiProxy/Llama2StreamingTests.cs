using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class Llama2StreamingTests(Llama2Fixture fixture) : IClassFixture<Llama2Fixture>
{
    private static readonly char[] _lineBreaks = ['\r', '\n'];

    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat good stream request llama2 ollama")]
    public async Task Streams_ollama_frames_as_openai_events()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/ollama/llm/v1/chat/stream", AiFixtures.Text("llama2/ollama/chat-stream.json"));
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var events = body.Split(_lineBreaks, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/event-stream", AiRequests.Header(response, "Content-Type"));
        Assert.Equal("data: [DONE]", events[^1]);
        Assert.Equal("The answer is 2.", string.Concat(events.Select(DeltaContent)));
    }

    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat llama2 ollama counts the final frame's token metadata again at end of stream")]
    public async Task Counts_stream_token_metadata_twice()
    {
        var mark = fixture.StreamLog.Mark();
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/ollama/llm/v1/chat/stream", AiFixtures.Text("llama2/ollama/chat-stream.json"));
        await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        var usage = (await fixture.StreamLog.NextEntryAsync(mark))["ai"]!["proxy"]!["usage"]!;
        Assert.Equal(20, usage["prompt_tokens"]!.GetValue<int>());
        Assert.Equal(6, usage["completion_tokens"]!.GetValue<int>());
        Assert.Equal(26, usage["total_tokens"]!.GetValue<int>());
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
}
