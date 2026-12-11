using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class MistralTests(MistralFixture fixture) : IClassFixture<MistralFixture>
{
    private const string ModelName = "mistralai/Mistral-7B-Instruct-v0.1-instruct";

    [Theory(DisplayName = "ai-proxy: (access) mistral llm/v1/chat good request")]
    [InlineData("/mistral/llm/v1/chat/good", null)]
    [InlineData("/mistral/llm/v1/chat/good", "Bearer mistral-key")]
    [InlineData("/mistral/llm/v1/chat/good-no-allow-override", "Bearer mistral-key")]
    [InlineData("/mistral/llm/v1/chat/good-no-allow-override", "Bearer wrong")]
    public async Task Proxies_a_good_request(string path, string? clientAuthorization)
    {
        var headers = clientAuthorization is null ? [] : new[] { ("Authorization", clientAuthorization) };
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Chat("good"), headers);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("chatcmpl-8T6YwgvjQVVnGbJ2w8hpOA17SeNy2", json["id"]!.GetValue<string>());
        Assert.Equal(ModelName, json["model"]!.GetValue<string>());
        Assert.Equal("chat.completion", json["object"]!.GetValue<string>());
        Assert.Equal("mistral/" + ModelName, AiRequests.Header(response, "X-WoodRun-LLM-Model"));
        AiJson.Same(JsonNode.Parse("""{"content":"The sum of 1 + 1 is 2.","role":"assistant"}"""), json["choices"]![0]!["message"]);
    }

    [Theory(DisplayName = "ai-proxy: (access) mistral llm/v1/chat good request with client wrong auth")]
    [InlineData("/mistral/llm/v1/chat/good", "Bearer wrong")]
    [InlineData("/mistral/llm/v1/chat/unauthorized", null)]
    public async Task Rejects_wrong_keys(string path, string? clientAuthorization)
    {
        var headers = clientAuthorization is null ? [] : new[] { ("Authorization", clientAuthorization) };
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Chat("good"), headers);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid_api_key", (await ReadJsonAsync(response))["error"]!["code"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) mistral llm/v1/completions good request")]
    public async Task Proxies_a_good_completions_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/mistral/llm/v1/completions/good", AiFixtures.Completions("good"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("cmpl-8TBeaJVQIhE9kHEJbk1RnKzgFxIqN", json["id"]!.GetValue<string>());
        Assert.Equal(ModelName, json["model"]!.GetValue<string>());
        Assert.Equal("text_completion", json["object"]!.GetValue<string>());
        Assert.Equal("\n\nI am a language model AI created by OpenAI. I can answer questions", json["choices"]![0]!["text"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) mistral ollama format request and response")]
    public async Task Proxies_the_ollama_format()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/mistral/ollama/llm/v1/chat/good", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("chat.completion", json["object"]!.GetValue<string>());
        AiJson.Same(JsonNode.Parse("""{"role":"assistant","content":"You cannot divide by zero."}"""), json["choices"]![0]!["message"]);
        AiJson.Same(JsonNode.Parse("""{"completion_tokens":100,"prompt_tokens":26,"total_tokens":126}"""), json["usage"]);
        var upstream = fixture.Upstream.Last("/api/chat")!.Json!;
        Assert.Equal(ModelName, upstream["model"]!.GetValue<string>());
        AiJson.Same(JsonNode.Parse("""{"num_predict":256,"temperature":1.0}"""), upstream["options"]);
    }

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
}
