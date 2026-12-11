using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;
using WoodRun.Llm;
using WoodRun.Llm.Client;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class AnthropicCompletionsTests(AnthropicFixture fixture) : IClassFixture<AnthropicFixture>
{
    private static readonly LlmServices _services = new(PluginServices.Default);

    [Fact(DisplayName = "ai-proxy: (access) anthropic llm/v1/completions good request")]
    public async Task Proxies_a_good_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/anthropic/llm/v1/completions/good", AiFixtures.Text("anthropic/llm-v1-completions/requests/good.json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("claude-2.1", json["model"]!.GetValue<string>());
        Assert.Equal("text_completion", json["object"]!.GetValue<string>());
        Assert.Equal(" Hello! My name is Claude.", json["choices"]![0]!["text"]!.GetValue<string>());
        AiJson.Same(
            JsonNode.Parse("""{"prompt":"Human: What are you?\n\nAssistant:","temperature":1,"max_tokens_to_sample":256,"model":"claude-2.1","stream":false}"""),
            fixture.Upstream.Last("/llm/v1/completions/good")!.Json);
    }

    [Fact(DisplayName = "ai-proxy: (access) anthropic llm/v1/completions bad request")]
    public async Task Rejects_a_bad_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/anthropic/llm/v1/completions/bad_request", AiFixtures.Text("anthropic/llm-v1-completions/requests/bad_request.json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("request body doesn't contain valid prompts", (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "llm: anthropic subrequest sends the anthropic-version header")]
    public async Task Introspects_a_body_with_anthropic()
    {
        var config = new LlmConfig
        {
            RouteType = LlmRouteTypes.Chat,
            Auth = new LlmAuthConfig { HeaderName = "x-api-key", HeaderValue = "anthropic-key" },
            Model = new LlmModelConfig
            {
                Name = "claude-2.1",
                Provider = LlmProviders.Anthropic,
                Options = new LlmModelOptions { UpstreamUrl = fixture.Upstream.Url("/llm/v1/chat/good"), AnthropicVersion = "2023-06-01" },
            },
        };
        var client = LlmClient.Create(config, _services, new LlmClientOptions("test-plugin", "plugin-id")).Value!;
        var http = new DefaultHttpContext();
        http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("{}"));

        var result = await client.IntrospectBodyAsync(new PluginContext(http, ConfigSnapshot.Empty, "request", null), "What is 1 + 1?", "You are a calculator.");

        Assert.Equal("The sum of 1 + 1 is 2.", result.Value);
        var sent = fixture.Upstream.Last("/llm/v1/chat/good")!;
        Assert.Equal("2023-06-01", sent.Headers["anthropic-version"]);
        Assert.Equal("You are a calculator.", sent.Json!["system"]!.GetValue<string>());
    }

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
}
