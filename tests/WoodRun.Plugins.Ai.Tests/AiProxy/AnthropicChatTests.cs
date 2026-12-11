using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class AnthropicChatTests(AnthropicFixture fixture) : IClassFixture<AnthropicFixture>
{
    private const string ModelHeader = "X-WoodRun-LLM-Model";

    [Fact(DisplayName = "ai-proxy: (access) anthropic general internal_server_error request")]
    public async Task Passes_an_internal_server_error()
    {
        using var response = await SendAsync("/anthropic/llm/v1/chat/internal_server_error");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.NotEmpty(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact(DisplayName = "ai-proxy: (access) anthropic general unauthorized request")]
    public async Task Passes_an_unauthorized_answer()
    {
        using var response = await SendAsync("/anthropic/llm/v1/chat/unauthorized");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("authentication_error", (await ReadJsonAsync(response))["error"]!["type"]!.GetValue<string>());
    }

    [Theory(DisplayName = "ai-proxy: (access) anthropic llm/v1/chat good request")]
    [InlineData("/anthropic/llm/v1/chat/good", null)]
    [InlineData("/anthropic/llm/v1/chat/good", "anthropic-key")]
    [InlineData("/anthropic/llm/v1/chat/good-no-allow-override", "anthropic-key")]
    [InlineData("/anthropic/llm/v1/chat/good-no-allow-override", "wrong")]
    public async Task Proxies_a_good_request(string path, string? clientKey)
    {
        using var response = clientKey is null ? await SendAsync(path) : await SendAsync(path, ("x-api-key", clientKey));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("claude-2.1", json["model"]!.GetValue<string>());
        Assert.Equal("chat.completion", json["object"]!.GetValue<string>());
        Assert.Equal("anthropic/claude-2.1", AiRequests.Header(response, ModelHeader));
        AiJson.Same(JsonNode.Parse("""{"content":"The sum of 1 + 1 is 2.","role":"assistant"}"""), json["choices"]![0]!["message"]);
    }

    [Fact(DisplayName = "ai-proxy: (access) anthropic llm/v1/chat sends the messages API request")]
    public async Task Sends_the_messages_api_request()
    {
        using var response = await SendAsync("/anthropic/llm/v1/chat/good-no-allow-override", ("x-api-key", "wrong"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var upstream = fixture.Upstream.Last("/llm/v1/chat/good")!;
        Assert.Equal("2023-06-01", upstream.Headers["anthropic-version"]);
        Assert.Equal("anthropic-key", upstream.Headers["x-api-key"]);
        AiJson.Same(
            JsonNode.Parse("""{"messages":[{"role":"user","content":"What is 1 + 1?"}],"system":"You are a helpful assistant.","temperature":1,"max_tokens":256,"model":"claude-2.1","stream":false}"""),
            upstream.Json);
    }

    [Fact(DisplayName = "ai-proxy: (access) anthropic llm/v1/chat good request with client wrong header auth")]
    public async Task Keeps_the_client_key_when_overriding_is_allowed()
    {
        using var response = await SendAsync("/anthropic/llm/v1/chat/good", ("x-api-key", "wrong"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("authentication_error", (await ReadJsonAsync(response))["error"]!["type"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) anthropic llm/v1/chat bad upstream response")]
    public async Task Reports_a_bad_upstream_response()
    {
        using var response = await SendAsync("/anthropic/llm/v1/chat/bad_upstream_response");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(
            "transformation failed from type anthropic://llm/v1/chat: 'content' not in anthropic://llm/v1/chat response",
            (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) anthropic llm/v1/chat bad request")]
    public async Task Rejects_a_bad_request()
    {
        using var response = await SendFixtureAsync("/anthropic/llm/v1/chat/bad_request", "bad_request");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("request body doesn't contain valid prompts", (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) anthropic llm/v1/chat no usage response")]
    public async Task Reports_missing_usage()
    {
        using var response = await SendAsync("/anthropic/llm/v1/chat/no_usage_upstream_response");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no usage data returned from upstream", (await ReadJsonAsync(response))["usage"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) anthropic llm/v1/chat malformed usage response")]
    public async Task Reports_malformed_usage()
    {
        using var response = await SendAsync("/anthropic/llm/v1/chat/malformed_usage_upstream_response");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("{}", (await ReadJsonAsync(response))["usage"]!.ToJsonString());
    }

    [Theory(DisplayName = "ai-proxy: (access) anthropic llm/v1/chat tool_choice conversion")]
    [InlineData("tool_choice_auto", """{"type":"auto"}""")]
    [InlineData("tool_choice_none", """{"type":"none"}""")]
    [InlineData("tool_choice_required", """{"type":"any"}""")]
    [InlineData("tool_choice_object_function", """{"type":"tool","name":"my_function"}""")]
    public async Task Converts_tool_choice(string fixtureName, string expected)
    {
        var body = JsonNode.Parse(AiFixtures.Chat(fixtureName))!.AsObject();
        body["model"] = "claude-2.1";

        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/anthropic/llm/v1/chat/tool_choice", body.ToJsonString());
        await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        AiJson.Same(JsonNode.Parse(expected), FakeAnthropicRoutes.ToolChoice(response));
    }

    private Task<HttpResponseMessage> SendAsync(string path, params (string Name, string Value)[] headers) => SendFixtureAsync(path, "good", headers);

    private Task<HttpResponseMessage> SendFixtureAsync(string path, string request, params (string Name, string Value)[] headers) =>
        AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Text($"anthropic/llm-v1-chat/requests/{request}.json"), headers);

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
}
