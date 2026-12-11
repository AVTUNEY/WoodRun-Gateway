using System.IO.Compression;
using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiEncodingTests(OpenAiEncodingFixture fixture) : IClassFixture<OpenAiEncodingFixture>
{
    private const string UserRequest = """{"messages":[{"role":"system","content":"You are a scientist."},{"role":"user","content":"Why can't you divide by zero?"}]}""";

    [Fact(DisplayName = "ai-proxy: (access) returns deflated response to client 200 from LLM")]
    public async Task Deflates_a_good_response()
    {
        var actual = await SendAsync("200", HttpStatusCode.OK);

        AiJson.Same(JsonNode.Parse(FakeOpenAiEncoding.Good), actual);
    }

    [Theory(DisplayName = "ai-proxy: (access) returns deflated errors to client")]
    [InlineData("200_FAULTY", HttpStatusCode.InternalServerError, """{"error":{"message":"transformation failed from type openai://llm/v1/chat: 'choices' not in llm/v1/chat response"}}""")]
    [InlineData("401", HttpStatusCode.Unauthorized, """{"error":{"message":"bad API key"}}""")]
    [InlineData("500", HttpStatusCode.InternalServerError, """{"error":{"message":"some failure"}}""")]
    [InlineData("500_FAULTY", HttpStatusCode.InternalServerError, """{"bad_message":{"bad_error":{"unauthorized":"some failure with weird json"}}}""")]
    public async Task Deflates_errors(string testType, HttpStatusCode status, string expected)
    {
        var actual = await SendAsync(testType, status);

        AiJson.Same(JsonNode.Parse(expected), actual);
    }

    private async Task<JsonNode> SendAsync(string testType, HttpStatusCode status)
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat", UserRequest, ("x-test-type", testType), ("accept-encoding", "gzip, identity"));

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("gzip", AiRequests.Header(response, "Content-Encoding"));
        await using var body = await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
        await using var gzip = new GZipStream(body, CompressionMode.Decompress);
        return (await JsonNode.ParseAsync(gzip, cancellationToken: TestContext.Current.CancellationToken))!;
    }
}
