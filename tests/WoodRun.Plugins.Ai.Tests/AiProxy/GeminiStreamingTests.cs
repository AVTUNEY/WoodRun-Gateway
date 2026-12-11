using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class GeminiStreamingTests(GeminiStreamingFixture fixture) : IClassFixture<GeminiStreamingFixture>
{
    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat good stream request gemini with function calls")]
    public async Task Streams_function_calls()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/gemini/llm/v1/chat/functions/good", AiFixtures.Chat("good-stream-with-functions"));
        var body = await CloudStreamReader.BodyAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TransferEncodingChunked);
        string? name = null;
        string? arguments = null;
        foreach (var chunk in CloudStreamReader.Events(body).Where(static chunk => chunk["choices"] is not null))
        {
            name = chunk["choices"]![0]!["delta"]!["tool_calls"]![0]!["function"]!["name"]!.GetValue<string>();
            arguments = chunk["choices"]![0]!["delta"]!["tool_calls"]![0]!["function"]!["arguments"]!.GetValue<string>();
        }

        Assert.Equal("add", name);
        var args = JsonNode.Parse(arguments!)!;
        Assert.Equal(2, args["a"]!.GetValue<int>());
        Assert.Equal(12, args["b"]!.GetValue<int>());
        Assert.Equal("123", fixture.Upstream.Last(FakeGemini.FunctionsPath)!.Headers["x-goog-api-key"]);
    }

    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat good stream request gemini with function calls and native format")]
    public async Task Streams_the_native_format()
    {
        var path = "/gemini-native/llm/v1/chat/functions/good/models/gemini-1.5-flash:streamGenerateContent";
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Text("native/gemini/request/with-functions-and-chatter.json"));
        var body = await CloudStreamReader.BodyAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("gemini/gemini-1.5-flash", AiRequests.Header(response, "X-WoodRun-LLM-Model"));
        Assert.Contains("safetyRatings", body, StringComparison.Ordinal);
        Assert.True(response.Headers.TransferEncodingChunked);
    }
}
