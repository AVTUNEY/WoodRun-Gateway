using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class AnthropicStreamingTests(AnthropicStreamingFixture fixture) : IClassFixture<AnthropicStreamingFixture>
{
    private static readonly char[] _lineBreaks = ['\r', '\n'];

    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat good stream request anthropic")]
    public async Task Streams_anthropic_events()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/anthropic/llm/v1/chat/good", AiFixtures.Text("anthropic/llm-v1-chat/requests/good-stream.json"));
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var events = body.Split(_lineBreaks, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(8, events.Length);
        Assert.Equal("1 + 1 = 2", string.Concat(events.Select(DeltaContent)));
        Assert.Equal("msg_013NVLwA2ypoPDJAxqC3G7wg", JsonNode.Parse(events[3][6..])!["id"]!.GetValue<string>());
    }

    internal static string DeltaContent(string line)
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
