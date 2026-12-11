using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class AzureCompletionsTests(AzureFixture fixture) : IClassFixture<AzureFixture>
{
    [Fact(DisplayName = "ai-proxy: (access) azure llm/v1/completions good request")]
    public async Task Proxies_a_good_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/azure/llm/v1/completions/good", AiFixtures.Completions("good"));

        await OpenAiAssertions.GoodCompletionAsync(response);
        Assert.Equal("azure/gpt-3.5-turbo-instruct", AiRequests.Header(response, "X-WoodRun-LLM-Model"));
    }

    [Fact(DisplayName = "ai-proxy: (access) azure llm/v1/completions bad request")]
    public async Task Rejects_a_bad_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/azure/llm/v1/completions/bad_request", AiFixtures.Completions("bad_request"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal("request body doesn't contain valid prompts", json["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) azure preserve override path from path params")]
    public async Task Overrides_the_path_from_path_params()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/ai/openai/deployments/azure-other-instance/other/operation", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(fixture.Upstream.Last("/openai/deployments/azure-other-instance/other/operation"));
    }

    [Fact(DisplayName = "ai-proxy: (access) azure preserve override path completely")]
    public async Task Overrides_the_path_completely()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/override/path/completely", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact(DisplayName = "ai-proxy: (access) azure preserve override path incorrectly")]
    public async Task Overrides_the_path_incorrectly()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/override/path/incorrectly", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
