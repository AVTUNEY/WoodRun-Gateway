using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class CohereStreamingTests(CohereStreamingFixture fixture) : IClassFixture<CohereStreamingFixture>
{
    private static readonly char[] _lineBreaks = ['\r', '\n'];

    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat good stream request cohere")]
    public async Task Streams_cohere_events()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/cohere/llm/v1/chat/good", AiFixtures.Text("cohere/llm-v1-chat/requests/good-stream.json"));
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var events = body.Split(_lineBreaks, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(17, events.Length);
        Assert.Equal("1 + 1 = 2. This is the most basic example of addition.", string.Concat(events.Select(AnthropicStreamingTests.DeltaContent)));
        Assert.Equal("3f41d0ea-0d9c-4ecd-990a-88ba46ede663", JsonNode.Parse(events[3][6..])!["id"]!.GetValue<string>());
    }
}
