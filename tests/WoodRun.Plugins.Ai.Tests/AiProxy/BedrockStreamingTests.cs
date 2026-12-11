using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class BedrockStreamingTests(BedrockStreamingFixture fixture) : IClassFixture<BedrockStreamingFixture>
{
    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat good stream request bedrock with function calls")]
    public async Task Streams_function_calls()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/bedrock/llm/v1/chat/functions/good", AiFixtures.Chat("good-stream-with-functions"));
        var body = await CloudStreamReader.BodyAsync(response);

        Assert.True(response.Headers.TransferEncodingChunked);
        string? name = null;
        var arguments = new StringBuilder();
        foreach (var chunk in CloudStreamReader.Events(body))
        {
            if (chunk["choices"] is JsonArray { Count: > 0 } choices && choices[0]!["delta"]?["tool_calls"] is JsonArray calls)
            {
                name = calls[0]!["function"]!["name"]?.GetValue<string>() ?? name;
                arguments.Append(calls[0]!["function"]!["arguments"]?.GetValue<string>());
            }
        }

        Assert.Equal("add", name);
        var args = JsonNode.Parse(arguments.ToString())!;
        Assert.Equal(2, args["a"]!.GetValue<int>());
        Assert.Equal(12, args["b"]!.GetValue<int>());
    }

    [Fact(DisplayName = "bedrock: the upstream Converse request is SigV4-signed with the configured keys")]
    public async Task Signs_the_upstream_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/bedrock/llm/v1/chat/functions/good", AiFixtures.Chat("good-stream-with-functions"));
        await CloudStreamReader.BodyAsync(response);

        var upstream = fixture.Upstream.Last(FakeBedrock.FunctionsPath)!;
        Assert.Matches("^AWS4-HMAC-SHA256 Credential=mock-key/\\d{8}/us-east-1/bedrock/aws4_request, SignedHeaders=host;x-amz-date, Signature=[0-9a-f]{64}$", upstream.Headers["authorization"]);
        Assert.Matches("^\\d{8}T\\d{6}Z$", upstream.Headers["x-amz-date"]);
        Assert.Equal("gzip, identity", upstream.Headers["accept-encoding"]);
        Assert.Equal("add", upstream.Json!["toolConfig"]!["tools"]![0]!["toolSpec"]!["name"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) stream llm/v1/chat good stream request bedrock with function calls and native format")]
    public async Task Streams_the_native_format()
    {
        var path = "/bedrock-native/llm/v1/chat/functions/good/model/aws-titan-v1:0/converse-stream";
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Text("native/bedrock/request/with-functions-and-chatter.json"));
        var body = await CloudStreamReader.BodyAsync(response);

        Assert.Equal("bedrock/aws-titan-v1:0", AiRequests.Header(response, "X-WoodRun-LLM-Model"));
        Assert.Contains("contentBlockIndex", body, StringComparison.Ordinal);
        Assert.True(response.Headers.TransferEncodingChunked);
    }
}
