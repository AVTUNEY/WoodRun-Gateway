using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiCompletionsTests(OpenAiFixture fixture) : IClassFixture<OpenAiFixture>
{
    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/completions good request")]
    public async Task Proxies_a_good_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/completions/good", AiFixtures.Completions("good"));

        await OpenAiAssertions.GoodCompletionAsync(response);
        var upstream = fixture.Upstream.Last("/llm/v1/completions/good")!.Json!;
        Assert.Equal("gpt-3.5-turbo-instruct", upstream["model"]!.GetValue<string>());
        Assert.False(upstream["stream"]!.GetValue<bool>());
        Assert.Equal(256, upstream["max_tokens"]!.GetValue<int>());
    }

    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/completions bad request")]
    public async Task Rejects_a_bad_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/completions/bad_request", AiFixtures.Completions("bad_request"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal("request body doesn't contain valid prompts", json["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) openai preserve mode embeddings")]
    public async Task Preserves_embeddings_requests()
    {
        var body = """{"model":"text-embedding-ada-002","input":"The food was delicious and the waiter","encoding_format":"float"}""";

        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/llm/v1/embeddings/good", body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.NotNull(json["data"]![0]);
        Assert.Equal("text-embedding-3-large", json["model"]!.GetValue<string>());
        Assert.Equal("openai/text-embedding-ada-002", AiRequests.Header(response, "X-WoodRun-LLM-Model"));
        Assert.Equal(body, fixture.Upstream.Last("/llm/v1/embeddings/good")!.Body);
    }
}
