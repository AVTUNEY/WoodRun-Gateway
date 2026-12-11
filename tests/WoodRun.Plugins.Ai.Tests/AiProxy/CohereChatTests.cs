using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class CohereChatTests(CohereFixture fixture) : IClassFixture<CohereFixture>
{
    private const string ModelHeader = "X-WoodRun-LLM-Model";

    [Fact(DisplayName = "ai-proxy: (access) cohere general internal_server_error request")]
    public async Task Passes_an_internal_server_error()
    {
        using var response = await SendAsync("/cohere/llm/v1/chat/internal_server_error", "good");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.NotEmpty(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact(DisplayName = "ai-proxy: (access) cohere general unauthorized request")]
    public async Task Passes_an_unauthorized_answer()
    {
        using var response = await SendAsync("/cohere/llm/v1/chat/unauthorized", "good");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid api token", (await ReadJsonAsync(response))["message"]!.GetValue<string>());
    }

    [Theory(DisplayName = "ai-proxy: (access) cohere llm/v1/chat good request")]
    [InlineData("/cohere/llm/v1/chat/good", null)]
    [InlineData("/cohere/llm/v1/chat/good", "Bearer cohere-key")]
    [InlineData("/cohere/llm/v1/chat/good-no-allow-override", "Bearer cohere-key")]
    [InlineData("/cohere/llm/v1/chat/good-no-allow-override", "Bearer wrong")]
    public async Task Proxies_a_good_request(string path, string? clientAuth)
    {
        using var response = clientAuth is null ? await SendAsync(path, "good") : await SendAsync(path, "good", ("Authorization", clientAuth));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("command", json["model"]!.GetValue<string>());
        Assert.Equal("chat.completion", json["object"]!.GetValue<string>());
        Assert.Equal("cohere/command", AiRequests.Header(response, ModelHeader));
        AiJson.Same(JsonNode.Parse("""{"content":"The sum of 1 + 1 is 2.","role":"assistant"}"""), json["choices"]![0]!["message"]);
    }

    [Fact(DisplayName = "ai-proxy: (access) cohere llm/v1/chat sends the chat API request")]
    public async Task Sends_the_chat_api_request()
    {
        using var response = await SendAsync("/cohere/llm/v1/chat/good-no-allow-override", "good");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var upstream = fixture.Upstream.Last("/llm/v1/chat/good")!;
        Assert.Equal("Bearer cohere-key", upstream.Headers["authorization"]);
        AiJson.Same(
            JsonNode.Parse("""{"chat_history":[{"role":"USER","message":"You are a helpful assistant."}],"message":"What is 1 + 1?","temperature":1,"max_tokens":256,"model":"command","stream":false}"""),
            upstream.Json);
        AiJson.Same(JsonNode.Parse("""{"completion_tokens":258,"prompt_tokens":81,"total_tokens":339}"""), (await ReadJsonAsync(response))["usage"]);
    }

    [Fact(DisplayName = "ai-proxy: (access) cohere llm/v1/chat good request with wrong client auth")]
    public async Task Keeps_the_client_token_when_overriding_is_allowed()
    {
        using var response = await SendAsync("/cohere/llm/v1/chat/good", "good", ("Authorization", "Bearer wrong"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid api token", (await ReadJsonAsync(response))["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) cohere llm/v1/chat bad upstream response")]
    public async Task Reports_a_bad_upstream_response()
    {
        using var response = await SendAsync("/cohere/llm/v1/chat/bad_upstream_response", "good");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(
            "transformation failed from type cohere://llm/v1/chat: 'text' or 'generations' missing from cohere response body",
            (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) cohere llm/v1/chat bad request")]
    public async Task Rejects_a_bad_request()
    {
        using var response = await SendAsync("/cohere/llm/v1/chat/bad_request", "bad_request");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("request body doesn't contain valid prompts", (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) cohere llm/v1/completions good request")]
    public async Task Proxies_a_good_completions_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/cohere/llm/v1/completions/good", AiFixtures.Text("cohere/llm-v1-completions/requests/good.json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("command", json["model"]!.GetValue<string>());
        Assert.Equal("text_completion", json["object"]!.GetValue<string>());
        Assert.Equal("1 + 1 is 2.", json["choices"]![0]!["text"]!.GetValue<string>());
        AiJson.Same(
            JsonNode.Parse("""{"prompt":"What are you?","temperature":1,"max_tokens":256,"model":"command","stream":false}"""),
            fixture.Upstream.Last("/llm/v1/completions/good")!.Json);
    }

    [Fact(DisplayName = "ai-proxy: (access) cohere llm/v1/completions bad request")]
    public async Task Rejects_a_bad_completions_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/cohere/llm/v1/completions/bad_request", AiFixtures.Text("cohere/llm-v1-completions/requests/bad_request.json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("request body doesn't contain valid prompts", (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    private Task<HttpResponseMessage> SendAsync(string path, string request, params (string Name, string Value)[] headers) =>
        AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Text($"cohere/llm-v1-chat/requests/{request}.json"), headers);

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
}
